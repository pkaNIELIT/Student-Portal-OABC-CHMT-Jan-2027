        // new rc dashboard code for flag method to feeze the venue
using EConnect.Utils.Data;
using Org.BouncyCastle.Asn1.Ocsp;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.DataVisualization.Charting;
using System.Web.UI.WebControls;
using EConnect.URM;

// NOTE: written in C# 5 syntax (no ?. / $"" / nameof) so it compiles on a plain .NET 4.5 website.
//
// EXAM SITTING: month / year are NOT chosen by the user. They are read from
//   HQ_Auth_RC_to_find_Venue_in_Exam_Cycle  WHERE HQAuthRC = 1   (exactly one row must have the flag).
//   The dropdowns only show that cycle and are disabled. The PDF report link also uses the same cycle.
//
// Real schema:
//   Exam_Center      : ID, Name, Name_Regional, Code, Course_Category_ID, Course_ID,
//                       Exam_Center_Type_ID, State_ID, District_ID, Is_Enabled, Regional_Center_ID
//   Exam_Venues      : ID, Venue_ID, Venue_Name, Exam_Centre_ID, Exam_Month, Exam_Year, ...,
//                       Pref_Id, RC_IsActive, Is_Finalized, Finalized_Level
//   Exam_Wise_Exam_Center : Exam_ID, exam_center_id
//   EXAM             : id, exam_month, exam_year, Course_Category_ID
//
// VENUE PRIORITY: Exam_Venues.Pref_Id = <CITY CODE> + 2-digit priority (HKEKD01). Page shows only the number part.
//   Changed by drag & drop / Swap box (browser side) and written by "Save levels, priority & finalize".
//
// LEVEL: page shows "Levels allowed by RC" (Exam_Venues.RC_Allowed_Level). When HO ticks Finalized and the venue has no
//   Finalized_Level yet, it is copied from RC_Allowed_Level. If both are empty, finalizing that venue is blocked.
//
// FREEZE LOGIC: a sitting is frozen when OABC_History has a FREEZE_CONFIRM row for that month/year.
//   To unfreeze, delete ALL FREEZE_CONFIRM rows of that month/year from OABC_History directly in the database.
//
// RC FREEZE (per Regional Center): flag Exam_Venues.Freeze_Status (1 = frozen, 0 = open) of ALL venues of that RC for the sitting;
//   who / when is in OABC_Freeze_Log; HO freeze is also stored in OABC_RC_Freeze. Procedure: sp_OABC_Freeze_Rc.
//   The RC can freeze itself (By_Role = 'RC'); only HO can unfreeze. "Final Freeze" is enabled only when EVERY Regional Center is frozen.
//
// SIGNED CONSENT PDF (uploaded by the ES, see HO\ConsentUploadPanel.ascx.cs):
//   Exam_Venues.Is_Finalized:  NULL / 0 = venue added by the RC,  1 = ES uploaded the consent PDF,
//                              2 = RC pressed "Send to HQ",  3 = consent ACCEPTED,  -3 = consent REJECTED,  4 = HO finalized + saved.
//   THIS PAGE LISTS ONLY VENUES WITH Is_Finalized NOT IN (0, 1). Is_Finalized must be an INT column.
//
// A CITY and an EXAM CENTER are the same thing on this page.
public partial class OABC_finalized_venue : BasePage
{
    // ============================================================
    // STATE (kept in ViewState so it survives partial postbacks)
    // ============================================================

    private int LoadedMonth
    {
        get { object o = ViewState["LoadedMonth"]; return o == null ? 0 : (int)o; }
        set { ViewState["LoadedMonth"] = value; }
    }

    private int LoadedYear
    {
        get { object o = ViewState["LoadedYear"]; return o == null ? 0 : (int)o; }
        set { ViewState["LoadedYear"] = value; }
    }

    // Currently expanded Regional Center (0 = none)
    private int SelectedRC
    {
        get { object o = ViewState["SelectedRC"]; return o == null ? 0 : (int)o; }
        set { ViewState["SelectedRC"] = value; }
    }

    // Currently expanded Exam Center (0 = none)
    private int SelectedCenter
    {
        get { object o = ViewState["SelectedCenter"]; return o == null ? 0 : (int)o; }
        set { ViewState["SelectedCenter"] = value; }
    }

    // City (exam center) whose "Set Priority" mode is switched on (0 = none).
    private int PriorityCenter
    {
        get { object o = ViewState["PriorityCenter"]; return o == null ? 0 : (int)o; }
        set { ViewState["PriorityCenter"] = value; }
    }

    // True while the "are you sure" freeze box is on screen (nothing is saved until Confirm)
    private bool FreezePending
    {
        get { object o = ViewState["FreezePending"]; return o != null && (bool)o; }
        set { ViewState["FreezePending"] = value; }
    }

    // RC freeze / unfreeze "are you sure" box: mode "F" = freeze, "U" = unfreeze, "" = no box. Ids = RC ids (comma separated).
    private string RcFreezeMode
    {
        get { object o = ViewState["RcFreezeMode"]; return o == null ? "" : (string)o; }
        set { ViewState["RcFreezeMode"] = value; }
    }

    private string RcFreezeIds
    {
        get { object o = ViewState["RcFreezeIds"]; return o == null ? "" : (string)o; }
        set { ViewState["RcFreezeIds"] = value; }
    }

    // True while the "allocate candidate venues" confirm box is on screen
    private bool AllocPending
    {
        get { object o = ViewState["AllocPending"]; return o != null && (bool)o; }
        set { ViewState["AllocPending"] = value; }
    }

    // Filled while binding, used to draw the RC > Exam Center > Venues flow
    private string _crumbRC = "";
    private string _crumbCenter = "";

    // RC number used for the 1.1 / 1.2 numbering of exam centers under it
    protected int CurrentRcNo = 0;

    // Freeze status of the loaded sitting, read once per request (-1 = not read yet)
    private int _frozenState = -1;
    private string _frozenBy = "";
    private int _frozenById = 0;
    private DateTime _frozenOn = DateTime.MinValue;
    Int32 currentRoleId = 0;
    Int32 loginUserNo = 0;

    // Per-RC freeze state of the loaded sitting, read once per request (null = not read yet)
    private class RcFreezeInfo
    {
        public bool Frozen;
        public string By = "";
        public string ByType = "";   // 'HO' or 'RC' (the Regional Center froze itself on its dashboard)
        public int ById;
        public DateTime On = DateTime.MinValue;
    }
    private Dictionary<int, RcFreezeInfo> _rcFreeze = null;

    // Regional Centers listed on the page (same rule as BindRC: at least one enabled city in the chosen exam)
    private List<int> _listedRcIds = null;
    private Dictionary<int, string> _listedRcNames = null;

    // Sanity window for the HQ exam cycle: Jan/July only, from 2017 up to FutureYears years ahead of today.
    private const int MinYear = 2017;
    private const int FutureYears = 2;
    private static int MaxYear { get { return DateTime.Now.Year + FutureYears; } }

    // Exposed for the .aspx intro text ("... 2017 onward")
    public static string MinYearText { get { return MinYear.ToString(); } }

    // ============================================================
    // PAGE LOAD
    // ============================================================

    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            if (!IsSessionAlive())
            {
                Response.Redirect("~/index.aspx");
                return;
            }

            //uncomment when rights are confirmed
            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);

            if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
                return;
            }
            // >>> NEW START
            // Bulk City Change data: sent directly, so the web.config JSON limit does not apply
            if (Request.QueryString["bulkdata"] == "1")
            {
                System.Web.Script.Serialization.JavaScriptSerializer js =
                    new System.Web.Script.Serialization.JavaScriptSerializer();
                js.MaxJsonLength = int.MaxValue;
                CcToken();   // records that the View right was checked
                string json = js.Serialize(HqBulkData(Request.Headers["X-Tok"]));

                Response.Clear();
                Response.ContentType = "application/json";
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Write(json);
                Response.Flush();
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            // <<< NEW END

            pnlMsg.Visible = false;   // clear the previous message on every request

            if (!Page.IsPostBack)

            pnlMsg.Visible = false;   // clear the previous message on every request



            if (!Page.IsPostBack)
            {
                // Month / year come only from the HQ setting (HQAuthRC = 1). The user cannot change them.
                int m, y;
                string err;
                if (!GetAuthorizedCycle(out m, out y, out err))
                {
                    pnlResults.Visible = false;
                    ShowMessage(err, "error");
                    return;
                }

                BindMonthYear(m, y);
                LoadedMonth = m;
                LoadedYear = y;

                // Venue transfer report PDF (link shown after Final Freeze): ?report=1
                if (Request.QueryString["report"] == "1" && SendSyncReportPdf()) return;
                // all Bulk City Change log entries as PDF: ?bulklogpdf=1
                if (Request.QueryString["bulklogpdf"] == "1" && SendBulkLogPdf()) return;
                // Bulk change PDF (downloaded automatically after a successful bulk move): ?bulkpdf=<id>
                if (!string.IsNullOrEmpty(Request.QueryString["bulkpdf"]) && SendBulkPdf(Request.QueryString["bulkpdf"])) return;

                BindRC();

                object flash = Session["OABC_Flash"];
                if (flash != null)
                {
                    Session.Remove("OABC_Flash");
                    ShowMessage(Convert.ToString(flash), "success");
                }
            }
            else if (LoadedMonth > 0 && LoadedYear > 0)
            {
                // Plain HTML buttons (Save levels) post here as a normal form
                // submit, and are handled BEFORE BindRC() below re-queries the DB and rebuilds
                // the repeaters, so the page redraws with the freshly saved values.
                if (!string.IsNullOrEmpty(Request.Form["saveLevelsFor"]))
                {
                    int centerId;
                    if (int.TryParse(Request.Form["saveLevelsFor"], out centerId))
                    {
                        SaveLevels(centerId);
                        SelectedCenter = centerId;   // keep that center's venues expanded after saving
                    }
                }

                // Signed consent PDF: Accept / Reject save the decision; View / Download stream the file
                // (the request ends there, so the page is not redrawn).
                HandleConsentDecision();
                if (HandleConsentPdfRequest()) return;

                // Repeater controls do not rebuild their rows from ViewState, so the tree must be
                // rebuilt on every postback or the Toggle RC / Toggle Center clicks do nothing.
                BindRC();
            }
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    // The exam cycle enabled by HQ: the ONE row of HQ_Auth_RC_to_find_Venue_in_Exam_Cycle with HQAuthRC = 1.
    private bool GetAuthorizedCycle(out int month, out int year, out string err)
    {
        month = 0; year = 0; err = "";

        DataTable dt = Query(
            "SELECT Exam_Month, Exam_Year FROM dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle WHERE HQAuthRC = 1;");

        if (dt == null || dt.Rows.Count == 0)
        {
            err = "No exam cycle is enabled by HQ. Please contact HQ.";
            return false;
        }
        if (dt.Rows.Count > 1)
        {
            err = "Configuration error: more than one exam cycle is enabled by HQ (HQAuthRC = 1). Please contact HQ.";
            return false;
        }

        int.TryParse(Txt(dt.Rows[0]["Exam_Month"]), out month);
        int.TryParse(Txt(dt.Rows[0]["Exam_Year"]), out year);

        if ((month != 1 && month != 7) || year < MinYear || year > MaxYear)
        {
            err = "HQ has enabled an invalid exam month/year. Please contact HQ.";
            month = 0; year = 0;
            return false;
        }
        return true;
    }

    // Shows only the HQ cycle in the (disabled) dropdowns
    private void BindMonthYear(int month, int year)
    {
        ddlMonth.Items.Clear();
        ddlYear.Items.Clear();

        ddlMonth.Items.Add(new ListItem(month == 1 ? "January" : "July", month.ToString()));
        ddlYear.Items.Add(new ListItem(year.ToString(), year.ToString()));

        ddlMonth.Enabled = false;
        ddlYear.Enabled = false;
    }

    // ============================================================
    // LEVEL 1 : REGIONAL CENTERS  ->  city (exam center) / venue totals for
    //           the chosen exam sitting.
    //           Total_Centers = number of cities under the RC.
    // ============================================================

    private void BindRC()
    {
        const string sql = @"
            SELECT
                rc.ID,
                rc.Name,
                rc.Code,
                COUNT(DISTINCT ec.ID)                                           AS Total_Centers,
                COUNT(DISTINCT CASE WHEN ec.Is_Enabled = 1 THEN ec.ID END)      AS Enabled_Centers,
                COUNT(DISTINCT ev.ID)                                           AS Total_Venues
            FROM Regional_Center rc
            INNER JOIN Exam_Center ec
                ON ec.Regional_Center_ID = rc.ID
               AND ec.Is_Enabled = 1
               AND ec.ID IN (
                    SELECT DISTINCT ewec.exam_center_id
                    FROM Exam_Wise_Exam_Center ewec
                    WHERE ewec.Exam_ID IN (
                        SELECT id FROM EXAM
                        WHERE exam_month = @Month
                          AND exam_year = @Year
                          AND Course_Category_ID = 1
                    )
               )
            LEFT JOIN Exam_Venues ev
                ON ev.Exam_Centre_ID = ec.ID
               AND ev.Exam_Month = @Month
               AND ev.Exam_Year = @Year
               AND ISNULL(ev.RC_IsActive, 1) = 1
               AND ISNULL(ev.Is_Finalized, 0) NOT IN (0, 1)   -- only venues the RC sent to HQ (2, 3, -3, 4)
             WHERE ISNULL(rc.isActive, 1) in (0, 1) 
            GROUP BY
                rc.ID, rc.Name, rc.Code
            ORDER BY
                rc.Name;";

        DataTable dt = Query(sql,
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));

        // Totals for the summary strip
        int rcCount = 0;
        long centerCount = 0, venueCount = 0;   // centerCount = number of cities (a city IS an exam center)

        if (dt != null)
        {
            foreach (DataRow r in dt.Rows)
            {
                int c = Convert.ToInt32(r["Total_Centers"]);
                if (c > 0) rcCount++;
                centerCount += c;
                venueCount += Convert.ToInt32(r["Total_Venues"]);
            }
        }

        if (centerCount == 0)
        {
            pnlResults.Visible = false;
            ShowMessage("No data present for " + PeriodText() +
                ". Confirm cities (exam centers) are linked to this exam.", "error");
            return;
        }

        pnlResults.Visible = true;
        lblPeriod.Text = Server.HtmlEncode(PeriodText());
        lblStatRC.Text = rcCount.ToString("N0");
        lblStatCity.Text = centerCount.ToString("N0");
        lblStatVenue.Text = venueCount.ToString("N0");

        _crumbRC = "";
        _crumbCenter = "";

        rptRC.DataSource = dt;
        rptRC.DataBind();          // fills _crumbRC / _crumbCenter while binding

        litFlow.Text = BuildFlow();

        ApplyFreezeUi();
    }

    protected void rptRC_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        try
        {
            if (e.CommandName == "ToggleRC")
            {
                int rcId = Convert.ToInt32(e.CommandArgument);

                // Click the open RC again to collapse it
                SelectedRC = (SelectedRC == rcId) ? 0 : rcId;
                SelectedCenter = 0;
                PriorityCenter = 0;

                BindRC();
            }
            else if (e.CommandName == "RcFreeze" || e.CommandName == "RcUnfreeze")
            {
                int rcId = Convert.ToInt32(e.CommandArgument);

                // The RC's own "Select" tick box must be ticked, otherwise nothing is frozen / unfrozen.
                if (!ReadTickedRcs().Contains(rcId))
                {
                    ShowMessage("Tick the 'Select' box of this Regional Center first, then press " +
                                (e.CommandName == "RcFreeze" ? "Freeze" : "Unfreeze") + ".", "error");
                    BindRC();
                    return;
                }

                // red Freeze / Unfreeze button of ONE Regional Center -> confirm popup first
                AskRcFreeze(e.CommandName == "RcFreeze" ? "F" : "U", new List<int>(new int[] { rcId }));
                BindRC();
            }
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    protected void rptRC_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        DataRowView row = (DataRowView)e.Item.DataItem;

        int rcId = Convert.ToInt32(row["ID"]);
        bool hasData = Convert.ToInt32(row["Total_Centers"]) > 0;   // always true now (INNER JOIN), kept as a safety net
        bool open = hasData && rcId == SelectedRC;

        Panel card = (Panel)e.Item.FindControl("pnlRCCard");
        string css = "rc-card";
        if (!hasData) css += " nodata";
        if (open) css += " open";
        card.CssClass = css;

        ((LinkButton)e.Item.FindControl("lnkRC")).Enabled = hasData;

        // Freeze (red) / Unfreeze button of this Regional Center. Hidden once the whole sitting is frozen.
        bool rcIsFrozen = IsRcFrozen(rcId);
        bool sittingFrozen = IsFrozen();
        LinkButton btnRcF = (LinkButton)e.Item.FindControl("btnRcFreeze");
        LinkButton btnRcU = (LinkButton)e.Item.FindControl("btnRcUnfreeze");
        btnRcF.Visible = hasData && !sittingFrozen && !rcIsFrozen;
        btnRcU.Visible = hasData && !sittingFrozen && rcIsFrozen;

        Panel body = (Panel)e.Item.FindControl("pnlCenterBody");
        body.Visible = open;
        if (!open) return;

        CurrentRcNo = e.Item.ItemIndex + 1;   // used by the 1.1 / 1.2 numbering in the .aspx

        _crumbRC = Convert.ToString(row["Name"]) + " (" + Convert.ToString(row["Code"]) + ")";

        DataTable dtCenter = GetCenters(rcId);
        Repeater rptCenter = (Repeater)e.Item.FindControl("rptCenter");

        if (dtCenter == null || dtCenter.Rows.Count == 0)
        {
            rptCenter.Visible = false;
            e.Item.FindControl("pnlNoCenter").Visible = true;
        }
        else
        {
            rptCenter.DataSource = dtCenter;
            rptCenter.DataBind();
        }
    }

    // ============================================================
    // LEVEL 2 : CITIES (EXAM CENTERS) of the selected RC
    //           (only Is_Enabled = 1 centers are returned at all)
    // ============================================================

    private DataTable GetCenters(int rcId)
    {
        const string sql = @"
            SELECT
                ec.ID,
                ec.Name,
                ec.Code,
                ec.Is_Enabled,
                COUNT(ev.ID)                         AS Total_Venues
            FROM Exam_Center ec
            LEFT JOIN Exam_Venues ev
                ON ev.Exam_Centre_ID = ec.ID
               AND ev.Exam_Month = @Month
               AND ev.Exam_Year = @Year
               AND ISNULL(ev.RC_IsActive, 1) = 1
               AND ISNULL(ev.Is_Finalized, 0) NOT IN (0, 1)   -- only venues the RC sent to HQ (2, 3, -3, 4)
            WHERE ec.Regional_Center_ID = @RCID
              AND ec.Is_Enabled = 1
              AND ec.ID IN (
                    SELECT DISTINCT ewec.exam_center_id
                    FROM Exam_Wise_Exam_Center ewec
                    WHERE ewec.Exam_ID IN (
                        SELECT id FROM EXAM
                        WHERE exam_month = @Month
                          AND exam_year = @Year
                          AND Course_Category_ID = 1
                    )
              )
            GROUP BY
                ec.ID, ec.Name, ec.Code, ec.Is_Enabled
            ORDER BY
                ec.Name;";

        return Query(sql,
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear),
            new SqlParameter("@RCID", rcId));
    }

    protected void rptCenter_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        try
        {
            if (e.CommandName == "ToggleCenter")
            {
                int centerId = Convert.ToInt32(e.CommandArgument);

                // Click the open center again to collapse it
                SelectedCenter = (SelectedCenter == centerId) ? 0 : centerId;
                PriorityCenter = 0;

                BindRC();
            }
            else if (e.CommandName == "SetPriority")
            {
                int centerId = Convert.ToInt32(e.CommandArgument);

                // Click again to switch priority mode off. The city's venues are opened automatically.
                PriorityCenter = (PriorityCenter == centerId) ? 0 : centerId;
                SelectedCenter = centerId;

                BindRC();
            }
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    protected void rptCenter_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        DataRowView row = (DataRowView)e.Item.DataItem;

        int centerId = Convert.ToInt32(row["ID"]);
        bool isEnabled = Convert.ToBoolean(row["Is_Enabled"]);   // always true now (query filters it), kept as a safety net
        bool open = centerId == SelectedCenter;

        Panel card = (Panel)e.Item.FindControl("pnlCenterCard");
        string css = "center-card";
        if (!isEnabled) css += " disabled";
        if (open) css += " open";
        card.CssClass = css;

        // locked = whole sitting frozen OR this Regional Center frozen by HO (SelectedRC is the open RC of this city list)
        bool locked = IsFrozen() || IsRcFrozenByHo(SelectedRC);

        // "Set Priority" button of this city (hidden when locked)
        bool priMode = centerId == PriorityCenter && !locked;
        LinkButton btnPri = (LinkButton)e.Item.FindControl("btnSetPri");
        btnPri.Visible = !locked;
        btnPri.Text = priMode ? "Close Priority" : "Set Priority";
        btnPri.CssClass = priMode ? "pri-btn pri-btn-on" : "pri-btn";

        Panel body = (Panel)e.Item.FindControl("pnlVenueBody");
        body.Visible = open;
        if (!open) return;

        _crumbCenter = Convert.ToString(row["Name"]) + " (" + Convert.ToString(row["Code"]) + ")";

        DataTable dtVenue = GetVenues(centerId);

        if (dtVenue == null || dtVenue.Rows.Count == 0)
        {
            e.Item.FindControl("pnlVenueList").Visible = false;
            e.Item.FindControl("pnlNoVenue").Visible = true;
        }
        else
        {
            // one table: venue + ES details, levels allowed by RC, last upload, PDF and decision
            ((Literal)e.Item.FindControl("litVenueTable")).Text =
                BuildVenueTable(dtVenue, GetUploadLog(centerId), GetUploaderFallback(centerId), centerId, Convert.ToString(row["Code"]), locked, priMode);
        }
    }

    // ============================================================
    // LEVEL 3 : VENUES of the selected city (exam center)
    //           Sorted by priority in BuildVenueTable (Pref_Id number part).
    // ============================================================

    private DataTable GetVenues(int centerId)
    {
        // Deliberately v.* : the live Exam_Venues table has had missing-column surprises before.
        // PDF_RC_Name / PDF_City_Code are only used to find the venue's uploaded consent PDF.
        const string sql = @"
            SELECT v.*, rc.Name AS PDF_RC_Name, ec.Code AS PDF_City_Code
            FROM Exam_Venues v
            LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
            LEFT JOIN Exam_Center ec ON ec.ID = v.Exam_Centre_ID
            WHERE v.Exam_Centre_ID = @CenterID
              AND v.Exam_Month = @Month
              AND v.Exam_Year = @Year
              AND ISNULL(v.RC_IsActive, 1) = 1
              AND ISNULL(v.Is_Finalized, 0) NOT IN (0, 1);";   // HO sees a venue only after the RC pressed "Send to HQ" (2) - then 3 / -3 / 4

        return Query(sql,
            new SqlParameter("@CenterID", centerId),
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));
    }

    private string GetCenterCode(int centerId)
    {
        DataTable dt = Query("SELECT Code FROM Exam_Center WHERE ID = @ID;",
            new SqlParameter("@ID", centerId));
        if (dt != null && dt.Rows.Count > 0) return Txt(dt.Rows[0]["Code"]).Trim();
        return "";
    }

    // FALLBACK for "Last Upload" (when + by) - used only when OABC_Consent_Upload_Log has no row for the venue.
    // WHEN : Exam_Venue_Consent_Submit.Signed_Uploaded_On (written at the moment of upload by RecordSigned). Empty -> PDF file date.
    // WHO  : the Venue_ES_Acceptance row of the form version that was SIGNED (version_no = Signed_Version, newest ID);
    //        no such row -> newest acceptance row of the venue (matched by the unique Venue_ID).
    //          filled_by_type = RC -> Regional_Center.Name of Exam_Venues.Rc_ID
    //          filled_by_type = ES, or blank/NULL -> Exam_Venues.ES_Name (then the acceptance row's filled_by_name)
    // Key = Exam_Venues.ID. Columns: Venue_Row_ID, By_Type, By_Name, Upload_On (may be NULL).
    // Two tiers: if Exam_Venue_Consent_Submit is missing, the simple query (no date) is used. Never throws; null = nothing known.
    private DataTable GetUploaderFallback(int centerId)
    {
        const string withSubmit = @"
            SELECT v.ID AS Venue_Row_ID,
                   CASE WHEN UPPER(LTRIM(RTRIM(a.filled_by_type))) = 'RC' THEN 'RC' ELSE 'ES' END AS By_Type,
                   CASE WHEN UPPER(LTRIM(RTRIM(a.filled_by_type))) = 'RC' THEN rc.Name
                        ELSE ISNULL(NULLIF(LTRIM(RTRIM(v.ES_Name)), ''), a.filled_by_name) END AS By_Name,
                   ISNULL(cs.Signed_Uploaded_On, cs.Upload_On) AS Upload_On
            FROM Exam_Venues v
            LEFT JOIN dbo.Exam_Venue_Consent_Submit cs ON cs.Venue_ID = v.Venue_ID
            OUTER APPLY (SELECT TOP 1 x.ID, x.filled_by_type, x.filled_by_name
                           FROM dbo.Venue_ES_Acceptance x
                          WHERE x.venue_id = v.Venue_ID
                          ORDER BY CASE WHEN cs.Signed_Version > 0 AND x.version_no = cs.Signed_Version THEN 0 ELSE 1 END, x.ID DESC) a
            LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
            WHERE v.Exam_Centre_ID = @CenterID AND v.Exam_Month = @Month AND v.Exam_Year = @Year
              AND a.ID IS NOT NULL;";

        const string simple = @"
            SELECT v.ID AS Venue_Row_ID,
                   CASE WHEN UPPER(LTRIM(RTRIM(a.filled_by_type))) = 'RC' THEN 'RC' ELSE 'ES' END AS By_Type,
                   CASE WHEN UPPER(LTRIM(RTRIM(a.filled_by_type))) = 'RC' THEN rc.Name
                        ELSE ISNULL(NULLIF(LTRIM(RTRIM(v.ES_Name)), ''), a.filled_by_name) END AS By_Name,
                   CAST(NULL AS datetime) AS Upload_On
            FROM Exam_Venues v
            OUTER APPLY (SELECT TOP 1 x.ID, x.filled_by_type, x.filled_by_name FROM dbo.Venue_ES_Acceptance x
                          WHERE x.venue_id = v.Venue_ID ORDER BY x.ID DESC) a
            LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
            WHERE v.Exam_Centre_ID = @CenterID AND v.Exam_Month = @Month AND v.Exam_Year = @Year
              AND a.ID IS NOT NULL;";

        foreach (string sql in new string[] { withSubmit, simple })
        {
            try
            {
                DataTable dt = Query(sql,
                    new SqlParameter("@CenterID", centerId),
                    new SqlParameter("@Month", LoadedMonth),
                    new SqlParameter("@Year", LoadedYear));
                if (dt != null) return dt;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("GetUploaderFallback: " + ex.Message);
            }
        }
        return null;
    }

    // Last upload (when + who) of every venue of the city, from OABC_Consent_Upload_Log.
    // Key = Exam_Venues.ID. Returns null when the log table does not exist yet: the venue table then falls back to the PDF file's own date.
    private DataTable GetUploadLog(int centerId)
    {
        try
        {
            const string sql = @"
                SELECT l.Venue_Row_ID,
                       MAX(l.Uploaded_On) AS Last_On,
                       (SELECT TOP 1 x.Uploaded_By_Type + '|' + ISNULL(x.Uploaded_By_Name, '')
                          FROM OABC_Consent_Upload_Log x
                         WHERE x.Venue_Row_ID = l.Venue_Row_ID
                         ORDER BY x.Uploaded_On DESC, x.ID DESC) AS Last_By
                FROM OABC_Consent_Upload_Log l
                WHERE l.Venue_Row_ID IN (
                        SELECT v.ID FROM Exam_Venues v
                        WHERE v.Exam_Centre_ID = @CenterID
                          AND v.Exam_Month = @Month
                          AND v.Exam_Year = @Year)
                GROUP BY l.Venue_Row_ID;";

            return Query(sql,
                new SqlParameter("@CenterID", centerId),
                new SqlParameter("@Month", LoadedMonth),
                new SqlParameter("@Year", LoadedYear));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("GetUploadLog: " + ex.Message);
            return null;   // log table missing -> file date is used instead
        }
    }

    // ============================================================
    // SAVE : Finalized checkbox + Priority (Pref_Id) per venue, posted from the plain HTML form.
    //        When HO ticks Finalized and no level is saved yet, it is copied from the level the RC allowed (rcLvl_<ID>).
    //        Each venue row is found by its own Exam_Venues.ID, which is part of every field name (fin_123 ...).
    //        Priority: prefNew_<ID> = new position, origPref_<ID> = Pref_Id as it was in the DB.
    //        New Pref_Id = city code + 2-digit position (HKEKD01).
    //        Is_Finalized is written ONLY when the Finalized tick was changed, so a consent
    //        decision (3 = accepted, -3 = rejected) is never overwritten by a levels / priority save.
    // ============================================================

    private void SaveLevels(int centerId)
    {

        if (IsFrozen())
        {
            ShowMessage("This exam sitting is frozen. No further changes are allowed.", "error");
            return;
        }

        //if (IsRcFrozen(RcOfCenter(centerId)))
        //{
        //    ShowMessage("This Regional Center is frozen. Unfreeze it first to change levels, priority or finalize.", "error");
        //    return;
        //}
        if (IsRcFrozenByHo(RcOfCenter(centerId)))
        {
            ShowMessage("This Regional Center is frozen. Unfreeze it first to change levels, priority or finalize.", "error");
            return;
        }

        string[] venueIds = Request.Form.GetValues("venueIds");
        if (venueIds == null || venueIds.Length == 0) return;

        string centerCode = GetCenterCode(centerId);

        int updated = 0;
        int blockedFinalize = 0;

        List<string> blockedVenueIds = new List<string>();
        foreach (string idText in venueIds)
        {
            int venueId;
            if (!int.TryParse(idText, out venueId)) continue;

            bool finalized = Request.Form["fin_" + venueId] != null;

            // Snapshot of what was saved when the page loaded ("level|finalized")
            string orig = Request.Form["orig_" + venueId] ?? "|0";
            string[] origParts = orig.Split('|');
            string origLevel = origParts.Length > 0 ? origParts[0] : "";
            bool origFinalized = origParts.Length > 1 && origParts[1] == "1";

            // Keep the saved level. If it is empty and HO ticks Finalized, take the level the RC allowed.
            string newLevel = origLevel;
            if (finalized && string.IsNullOrWhiteSpace(newLevel))
                newLevel = (Request.Form["rcLvl_" + venueId] ?? "").Trim().ToUpperInvariant();

            // Prevent HO from finalizing a venue that has no level at all.
            if (finalized && string.IsNullOrWhiteSpace(newLevel))
            {
                blockedFinalize++;
                blockedVenueIds.Add(venueId.ToString());
                continue;
            }

            bool finalizedChanged = finalized != origFinalized;
            bool levelChanged = !string.Equals(newLevel, origLevel, StringComparison.OrdinalIgnoreCase)
                                || finalizedChanged;

            // Priority -> Pref_Id (city code + 2 digits)
            string origPref = (Request.Form["origPref_" + venueId] ?? "").Trim();
            string newPref = origPref;
            int newPos;
            if (int.TryParse(Request.Form["prefNew_" + venueId], out newPos) && newPos > 0 && centerCode.Length > 0)
                newPref = centerCode + newPos.ToString("00");

            bool prefChanged = !string.Equals(newPref, origPref, StringComparison.OrdinalIgnoreCase);

            if (!levelChanged && !prefChanged) continue;

            // Is_Finalized is part of the UPDATE only when the tick was changed (keeps 3 / -3 otherwise)
            string sql =
                "UPDATE Exam_Venues " +
                "SET Finalized_Level = @Level, " +
                (finalizedChanged ? "Is_Finalized = @Finalized, " : "") +
                "    Pref_Id = @Pref " +
                "WHERE ID = @ID;";

            List<SqlParameter> ps = new List<SqlParameter>();
            ps.Add(new SqlParameter("@Level", newLevel));
            if (finalizedChanged)
            {
                // ticked -> 4 (finalized). Unticked -> 1 when the ES has uploaded the PDF, otherwise 0.
                int unticked = 0;
                string pdfPathTmp, pdfNameTmp;
                if (!finalized && TryGetVenuePdf(venueId, out pdfPathTmp, out pdfNameTmp)) unticked = 1;
                ps.Add(new SqlParameter("@Finalized", finalized ? 4 : unticked));
            }
            ps.Add(new SqlParameter("@Pref", newPref.Length == 0 ? (object)DBNull.Value : newPref));
            ps.Add(new SqlParameter("@ID", venueId));

            Execute(sql, ps.ToArray());

            if (levelChanged)
                LogHistory("LEVEL_CHANGE", SelectedRC, centerId, venueId,
                    LevelText(origLevel, origFinalized), LevelText(newLevel, finalized), null);

            if (prefChanged)
                LogHistory("PRIORITY_CHANGE", SelectedRC, centerId, venueId,
                    origPref.Length == 0 ? "-" : origPref, newPref, "Venue priority changed");

            updated++;
        }

        if (blockedFinalize > 0)
        {
            string msg =
                "Finalization blocked for " + blockedFinalize +
                " venue(s): no level is saved and the RC did not allow any level. " +
                "Venue Row IDs: " +
                string.Join(", ", blockedVenueIds.ToArray());

            if (updated > 0)
                msg += " Other valid venue changes were saved.";

            ShowMessage(msg, "error");
        }
        else if (updated > 0)
        {
            ShowMessage(
                "Saved finalization and priority for " +
                updated + " venue(s).",
                "success");
        }
    }

    // ============================================================
    // SIGNED CONSENT PDF  (uploaded by the ES - HO\ConsentUploadPanel.ascx.cs)
    //   View / Download : streams the PDF of ONE venue (found again from the database, never from the page)
    //   Accept / Reject : Exam_Venues.Is_Finalized = 3 (accepted) or -3 (rejected)
    // ============================================================

    private const string DefaultConsentRoot = @"E:\NIELIT_Live_Application\NIELIT_WEB_2012\NIELIT_WEB\download\ESConsentForm";
    //private const string DefaultConsentRoot = @"E:\StudentPortalPayment\NIELIT_WEB\download\ESConsentForm";

    private static string ConsentRoot()
    {
        string root = @"E:\NIELIT_Live_Application\NIELIT_WEB_2012\NIELIT_WEB\download\ESConsentForm";
        //string root = @"E:\StudentPortalPayment\NIELIT_WEB\download\ESConsentForm";
        return string.IsNullOrWhiteSpace(root) ? DefaultConsentRoot : root.Trim();
    }

    private static string CleanName(string s, string fallback)
    {
        s = (s ?? "").Trim();
        foreach (char ch in Path.GetInvalidFileNameChars())
            s = s.Replace(ch.ToString(), "");
        s = s.Replace("..", "").Trim().TrimEnd('.', ' ');
        return s.Length == 0 ? fallback : s;
    }

    // IMPORTANT: same path rule as HO\ConsentUploadPanel.ascx.cs and RC_ExamCentreDashboard.aspx.cs:
    //   <ConsentRootPath>\<Year>\<Month 01-12>\<RC name>\<City code>\<Venue code>\<Venue code>_v<N>_<ddMMyyyy>.pdf  (newest version is used)
    // Returns "" when the year / month of the venue is not valid.
    private static string BuildConsentPdfPath(object venueIdObj, object yearObj, object monthObj,
        object rcNameObj, object cityCodeObj, object venueCodeObj)
    {
        int year, month;
        if (!int.TryParse(Convert.ToString(yearObj), out year) || !int.TryParse(Convert.ToString(monthObj), out month))
            return "";
        if (year <= 0 || month < 1 || month > 12) return "";

        string code = CleanName(Convert.ToString(venueCodeObj), "VENUE-" + Convert.ToString(venueIdObj));
        string folder = Path.Combine(ConsentRoot(), year.ToString(), month.ToString("00"),
            CleanName(Convert.ToString(rcNameObj), "RC"),
            CleanName(Convert.ToString(cityCodeObj), "CITY"),
            code);
        return LatestConsentPdf(folder, code);
    }

    // Newest uploaded PDF of the venue: [code]_v[N]_[ddMMyyyy].pdf with the highest N (every upload is kept as a new version).
    // Falls back to the old un-versioned [code].pdf. Returns a path even when nothing exists (callers check File.Exists).
    //private static string LatestConsentPdf(string folder, string code)
    //{
    //    string legacy = Path.Combine(folder, code + ".pdf");
    //    try
    //    {
    //        if (!Directory.Exists(folder)) return legacy;
    //        string prefix = code + "_v";
    //        int best = 0; string bestPath = "";
    //        foreach (string f in Directory.GetFiles(folder, code + "_v*_*.pdf"))
    //        {
    //            string name = Path.GetFileNameWithoutExtension(f);
    //            if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
    //            string rest = name.Substring(prefix.Length);
    //            int us = rest.IndexOf('_');
    //            if (us <= 0) continue;
    //            int n;
    //            if (int.TryParse(rest.Substring(0, us), out n) && n > best) { best = n; bestPath = f; }
    //        }
    //        if (best > 0) return bestPath;
    //    }
    //    catch { }
    //    return legacy;
    //}

    private static string LatestConsentPdf(string folder, string code)
    {
        // The upload panel keeps <code>.pdf as a copy of the NEWEST upload (RC dashboard reads this one).
        string latest = Path.Combine(folder, code + ".pdf");
        if (File.Exists(latest)) return latest;

        // Fallback: highest version of <code>_v<N>.pdf (or older <code>_v<N>_<date>.pdf)
        try
        {
            if (Directory.Exists(folder))
            {
                string prefix = code + "_v";
                int best = 0; string bestPath = "";
                foreach (string f in Directory.GetFiles(folder, code + "_v*.pdf"))
                {
                    string rest = Path.GetFileNameWithoutExtension(f).Substring(prefix.Length);
                    int us = rest.IndexOf('_');
                    string num = us > 0 ? rest.Substring(0, us) : rest;
                    int n;
                    if (int.TryParse(num, out n) && n > best) { best = n; bestPath = f; }
                }
                if (bestPath.Length > 0) return bestPath;
            }
        }
        catch { }
        return latest;
    }
    // Finds the uploaded PDF of one venue row (Exam_Venues.ID) of the loaded sitting. False when there is none.
    private bool TryGetVenuePdf(int venueRowId, out string path, out string fileName)
    {
        path = ""; fileName = "";
        try
        {
            DataTable dt = Query(
                @"SELECT TOP 1 v.Venue_ID, v.venue_code, v.Exam_Year, v.Exam_Month, rc.Name AS rc_name, ec.Code AS city_code
                  FROM Exam_Venues v
                  LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
                  LEFT JOIN Exam_Center ec ON ec.ID = v.Exam_Centre_ID
                  WHERE v.ID = @ID
                    AND v.Exam_Month = @Month
                    AND v.Exam_Year = @Year
                    AND ISNULL(v.RC_IsActive, 1) = 1;",
                new SqlParameter("@ID", venueRowId),
                new SqlParameter("@Month", LoadedMonth),
                new SqlParameter("@Year", LoadedYear));

            if (dt == null || dt.Rows.Count == 0) return false;

            DataRow r = dt.Rows[0];
            path = BuildConsentPdfPath(r["Venue_ID"], r["Exam_Year"], r["Exam_Month"], r["rc_name"], r["city_code"], r["venue_code"]);
            fileName = CleanName(Convert.ToString(r["venue_code"]), "VENUE-" + Convert.ToString(r["Venue_ID"])) + "_ConsentForm.pdf";
            return path.Length > 0 && File.Exists(path);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("TryGetVenuePdf: " + ex.Message);
            return false;   // storage not reachable
        }
    }

    // "View" opens the PDF in a new tab, "Download" saves it. Returns true when the PDF was sent
    // (the request is finished, nothing else must be written to the response).
    private bool HandleConsentPdfRequest()
    {
        string viewId = Request.Form["pdfView"];
        string downloadId = Request.Form["pdfDownload"];
        bool isView = !string.IsNullOrEmpty(viewId);
        string idText = isView ? viewId : downloadId;

        int rowId;
        if (string.IsNullOrEmpty(idText) || !int.TryParse(idText, out rowId)) return false;

        string path, fileName;
        if (!TryGetVenuePdf(rowId, out path, out fileName))
        {
            ShowMessage("The signed consent PDF is not available for this venue.", "error");
            return false;
        }

        Response.Clear();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", (isView ? "inline" : "attachment") + "; filename=\"" + fileName + "\"");
        Response.AddHeader("Content-Length", new FileInfo(path).Length.ToString());
        Response.TransmitFile(path);
        Response.Flush();
        Response.SuppressContent = true;
        Context.ApplicationInstance.CompleteRequest();
        return true;
    }

    // Accept -> Is_Finalized = 3, Reject -> Is_Finalized = -3 (only for a venue that has an uploaded PDF).
    private void HandleConsentDecision()
    {
        string acceptId = Request.Form["consentAccept"];
        string rejectId = Request.Form["consentReject"];
        bool isAccept = !string.IsNullOrEmpty(acceptId);
        string idText = isAccept ? acceptId : rejectId;

        int rowId;
        if (string.IsNullOrEmpty(idText) || !int.TryParse(idText, out rowId)) return;

        if (IsFrozen())
        {
            ShowMessage("This exam sitting is frozen. No further changes are allowed.", "error");
            return;
        }

        string path, fileName;
        if (!TryGetVenuePdf(rowId, out path, out fileName))
        {
            ShowMessage("There is no uploaded consent PDF for this venue, so it cannot be accepted or rejected.", "error");
            return;
        }

        DataTable cur = Query("SELECT TOP 1 Exam_Centre_ID, Is_Finalized FROM Exam_Venues WHERE ID = @ID;",
            new SqlParameter("@ID", rowId));
        if (cur == null || cur.Rows.Count == 0) return;

        int centerId = 0;
        if (cur.Rows[0]["Exam_Centre_ID"] != DBNull.Value) int.TryParse(Convert.ToString(cur.Rows[0]["Exam_Centre_ID"]), out centerId);
        int oldVal = FinalizedValue(cur.Rows[0]);
        int newVal = isAccept ? 3 : -3;

        if (centerId > 0 && IsRcFrozenByHo(RcOfCenter(centerId)))
        {
            SelectedCenter = centerId;
            ShowMessage("This Regional Center is frozen. Unfreeze it first to accept or reject a consent form.", "error");
            return;
        }

        Execute("UPDATE Exam_Venues SET Is_Finalized = @Val WHERE ID = @ID;",
            new SqlParameter("@Val", newVal),
            new SqlParameter("@ID", rowId));

        if (centerId > 0) SelectedCenter = centerId;   // keep that city's venues open

        // A BIT column turns 3 and -3 into 1: tell the admin instead of pretending it worked.
        DataTable chk = Query("SELECT TOP 1 Is_Finalized FROM Exam_Venues WHERE ID = @ID;", new SqlParameter("@ID", rowId));
        if (chk == null || chk.Rows.Count == 0 || FinalizedValue(chk.Rows[0]) != newVal)
        {
            ShowMessage("The decision could not be saved: the Is_Finalized column cannot hold " + newVal +
                " (it is probably a BIT column). Run 03_Is_Finalized_int.sql once and try again.", "error");
            return;
        }

        try
        {
            LogHistory(isAccept ? "CONSENT_ACCEPT" : "CONSENT_REJECT", SelectedRC, centerId, rowId,
                ConsentText(oldVal), ConsentText(newVal),
                "Signed consent PDF " + (isAccept ? "accepted" : "rejected") + " by " + CurrentUserName());
        }
        catch { /* history must never block the decision */ }

        ShowMessage("Consent form " + (isAccept ? "ACCEPTED (Is_Finalized = 3)." : "REJECTED (Is_Finalized = -3)."), isAccept ? "success" : "info");
    }

    // ============================================================
    // FREEZE & FINALIZE  (per exam sitting)
    //   Final Freeze button -> shows the warning box (nothing saved yet)
    //   Confirm             -> transfers venues to DOEACC, writes a FREEZE_CONFIRM history row; everything becomes read-only
    //   Cancel              -> hides the box, nothing changes
    // ============================================================
    // HO page par dikhne wale venues jo HO ne finalize nahi kiye (Is_Finalized 2, 3, -3)
    private DataTable GetNotFinalizedVenues()
    {
        const string sql = @"
        SELECT rc.Name AS RC_Name, ec.Name AS City_Name, v.Venue_Code, v.Venue_Name
        FROM Exam_Venues v
        INNER JOIN Exam_Center ec ON ec.ID = v.Exam_Centre_ID AND ec.Is_Enabled = 1
        INNER JOIN Regional_Center rc ON rc.ID = ec.Regional_Center_ID
        WHERE v.Exam_Month = @Month AND v.Exam_Year = @Year
          AND ISNULL(v.RC_IsActive, 1) = 1
          AND ISNULL(v.Is_Finalized, 0) NOT IN (0, 1, 4)
          AND ec.ID IN (
                SELECT DISTINCT ewec.exam_center_id
                FROM Exam_Wise_Exam_Center ewec
                WHERE ewec.Exam_ID IN (
                    SELECT id FROM EXAM
                    WHERE exam_month = @Month AND exam_year = @Year AND Course_Category_ID = 1))
        ORDER BY rc.Name, ec.Name, v.Venue_Code;";

        return Query(sql,
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));
    }

    // true = Final Freeze roka gaya (popup + message dikha diya)
    private bool BlockFreezeIfNotFinalized()
    {
        DataTable dt = GetNotFinalizedVenues();
        if (dt == null || dt.Rows.Count == 0) return false;

        StringBuilder sb = new StringBuilder();
        sb.Append("Final Freeze cannot be done. " + dt.Rows.Count + " venue(s) are not finalized by HO:\n\n");
        int i = 0;
        foreach (DataRow r in dt.Rows)
        {
            if (++i > 20) { sb.Append("... and " + (dt.Rows.Count - 20) + " more\n"); break; }
            sb.Append(i + ". " + Txt(r["RC_Name"]) + " / " + Txt(r["City_Name"]) + " - " +
                      Txt(r["Venue_Code"]) + " " + Txt(r["Venue_Name"]) + "\n");
        }
        sb.Append("\nTick Finalized for these venues, click Save, then try Final Freeze again.");

        ClientScript.RegisterStartupScript(GetType(), "notFinalized",
            "alert('" + HttpUtility.JavaScriptStringEncode(sb.ToString()) + "');", true);
        ShowMessage("Final Freeze blocked: " + dt.Rows.Count + " venue(s) are not finalized by HO.", "error");
        return true;
    }
    protected void btnFreeze_Click(object sender, EventArgs e)
    {
        try
        {
            int rcTot, rcFro;
            if (IsFrozen())
            {
                ShowMessage("This exam sitting is already frozen.", "info");
            }
            else if (!AllRcsFrozen(out rcTot, out rcFro))
            {
                ShowMessage("Final Freeze is possible only when every Regional Center is frozen (" + rcFro + " of " + rcTot +
                            " frozen). Freeze the remaining Regional Centers first.", "error");
            }

            else if (BlockFreezeIfNotFinalized())
            {
            }
            else
            {
                FreezePending = true;
                Session["OABC_FreezeToken"] = LoadedMonth + "|" + LoadedYear;   // one-time permission to confirm
            }
            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    protected void btnCancelFreeze_Click(object sender, EventArgs e)
    {
        try
        {
            FreezePending = false;
            Session.Remove("OABC_FreezeToken");
            ShowMessage("Freeze cancelled. Nothing was changed.", "info");
            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    protected void btnConfirmFreeze_Click(object sender, EventArgs e)
    {
        try
        {
            FreezePending = false;

            if (IsFrozen())
            {
                ShowMessage("This exam sitting is already frozen.", "info");
                BindRC();
                return;
            }

            int rcTot2, rcFro2;
            if (!AllRcsFrozen(out rcTot2, out rcFro2))
            {
                ShowMessage("Final Freeze was not applied: " + rcFro2 + " of " + rcTot2 + " Regional Centers are frozen. Freeze every Regional Center first.", "error");
                BindRC();
                return;
            }
            if (BlockFreezeIfNotFinalized())
            {
                BindRC();
                return;
            }

            // The browser's refresh (F5) re-sends the last "Confirm" click. The token is created only when the
            // Final Freeze button is pressed and is used up by the first confirm, so a re-sent click is ignored.
            string expected = LoadedMonth + "|" + LoadedYear;
            if (Convert.ToString(Session["OABC_FreezeToken"]) != expected)
            {
                ShowMessage("Freeze was not applied. Press 'Final Freeze' and confirm again if you want to freeze.", "info");
                BindRC();
                return;
            }
            Session.Remove("OABC_FreezeToken");

            // STEP 1: transfer the venues to DOEACC_EXAM (one transaction inside the procedure:
            // if it fails everything is rolled back and nothing is frozen).
            DataTable preSnap = SnapshotVenuesToTransfer();   // which venues will be added / updated (for the report)
            SyncResult sync = RunVenueSync();
            string who = CurrentUserName() + " (ID " + CurrentUserId() + ")";

            if (!sync.Ok)
            {
                SaveSyncReport(sync);
                try
                {
                    LogHistory("FREEZE_FAILED", 0, 0, 0, "Open", "Open",
                        "Freeze FAILED for " + PeriodText() + " - tried by " + who + ". Error: " + Cut(sync.Error, 800));
                }
                catch { /* history must never hide the real error */ }

                _frozenState = -1;
                ShowMessage("Freeze FAILED for " + PeriodText() + ". No venue data was transferred and the sitting is NOT frozen. Error: " + sync.Error, "error");
                BindRC();
                return;
            }

            // STEP 2: the FREEZE_CONFIRM history row IS the freeze (who + when). IsFrozen() reads it.
            int reportId = SaveSyncReport(sync);
            SaveSyncDetails(reportId, preSnap);
            // Every venue of the sitting gets Freeze_Status = 1 (consent links close, RC dashboards become view only).
            // The flag is written BEFORE the FREEZE_CONFIRM row, so a failure here never leaves open links behind a frozen sitting.
            Query("EXEC dbo.sp_OABC_Freeze_Sitting @Exam_Month = @Month, @Exam_Year = @Year, @By_User_ID = @Uid, @By_User_Name = @Uname, @Remark = @Remark;",
                new SqlParameter("@Month", LoadedMonth),
                new SqlParameter("@Year", LoadedYear),
                new SqlParameter("@Uid", CurrentUserId()),
                new SqlParameter("@Uname", CurrentUserName()),
                new SqlParameter("@Remark", "Final Freeze for " + PeriodText() + " by " + who));

            LogHistory("FREEZE_CONFIRM", 0, 0, 0, "Open", "Frozen",
                "All Regional Centers locked for " + PeriodText() + " - frozen by " + who + ". " +
                "Venue transfer to DOEACC: " + sync.Total + " records (" +
                sync.CentresIns + " centres added, " +
                sync.MasIns + " venues added, " + sync.MasUpd + " venues updated, " +
                sync.EvIns + " exam venues added, " + sync.EvUpd + " exam venues updated, " +
                sync.Skipped + " skipped).");

            _frozenState = -1;   // re-read the new status

            // Post/Redirect/Get: leave the POST so a refresh only reloads the page.
            Session["OABC_Flash"] = "Frozen and finalized for " + PeriodText() + ". Venue data transferred to DOEACC successfully: " +
                sync.Total + " records (" + sync.CentresIns + " centres added, " +
                sync.MasIns + " venues added, " + sync.MasUpd + " venues updated, " +
                sync.EvIns + " exam venues added, " + sync.EvUpd + " exam venues updated). " +
                "Download the report below. No further changes are possible.";
            Response.Redirect(Request.Path, false);
            Context.ApplicationInstance.CompleteRequest();
            return;
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    // ============================================================
    // RC FREEZE / UNFREEZE  (Regional Centers whose "Select" box is ticked)
    //   Freeze / Unfreeze button -> popup (nothing saved yet)   Confirm -> sp_OABC_Freeze_Rc (Exam_Venues.Freeze_Status + OABC_Freeze_Log)
    //   A frozen RC cannot change anything (RC dashboard is read-only, HO cannot save levels / priority / consent for it).
    // ============================================================

    // Regional Centers listed on the page (same rule as BindRC), read once per request
    private void LoadListedRcs()
    {
        if (_listedRcIds != null) return;
        _listedRcIds = new List<int>();
        _listedRcNames = new Dictionary<int, string>();
        if (LoadedMonth <= 0 || LoadedYear <= 0) return;

        const string sql = @"
            SELECT DISTINCT rc.ID, rc.Name
            FROM Regional_Center rc
            INNER JOIN Exam_Center ec
                ON ec.Regional_Center_ID = rc.ID
               AND ec.Is_Enabled = 1
               AND ec.ID IN (
                    SELECT DISTINCT ewec.exam_center_id
                    FROM Exam_Wise_Exam_Center ewec
                    WHERE ewec.Exam_ID IN (
                        SELECT id FROM EXAM
                        WHERE exam_month = @Month
                          AND exam_year = @Year
                          AND Course_Category_ID = 1
                    )
               )
            WHERE ISNULL(rc.isActive, 1) = 1
            ORDER BY rc.Name;";

        DataTable dt = Query(sql,
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));

        if (dt == null) return;
        foreach (DataRow r in dt.Rows)
        {
            int id = Convert.ToInt32(r["ID"]);
            if (_listedRcNames.ContainsKey(id)) continue;
            _listedRcIds.Add(id);
            _listedRcNames[id] = Txt(r["Name"]);
        }
    }

    // Frozen RC = a venue flag is 1 (HO or RC freeze) OR OABC_RC_Freeze says frozen (works with zero venues)
    private void LoadRcFreeze()
    {
        if (_rcFreeze != null) return;
        _rcFreeze = new Dictionary<int, RcFreezeInfo>();
        if (LoadedMonth <= 0 || LoadedYear <= 0) return;

        const string sql = @"
            SELECT v.Rc_ID,
                   CASE WHEN h.Rc_ID IS NOT NULL THEN 'HO' ELSE l.By_Role END                  AS By_Role,
                   CASE WHEN h.Rc_ID IS NOT NULL THEN h.By_User_ID ELSE l.By_User_ID END       AS By_User_ID,
                   CASE WHEN h.Rc_ID IS NOT NULL THEN h.By_User_Name ELSE l.By_User_Name END   AS By_User_Name,
                   CASE WHEN h.Rc_ID IS NOT NULL THEN h.Action_On ELSE l.Action_On END         AS Action_On
            FROM (SELECT Rc_ID FROM Exam_Venues
                  WHERE Exam_Month = @Month AND Exam_Year = @Year AND Rc_ID IS NOT NULL
                  GROUP BY Rc_ID
                  HAVING MAX(CAST(ISNULL(Freeze_Status, 0) AS INT)) = 1
                  UNION
                  SELECT Rc_ID FROM OABC_RC_Freeze
                  WHERE Exam_Month = @Month AND Exam_Year = @Year AND Is_Frozen = 1) v
            LEFT JOIN OABC_RC_Freeze h
                   ON h.Rc_ID = v.Rc_ID AND h.Exam_Month = @Month AND h.Exam_Year = @Year AND h.Is_Frozen = 1
            OUTER APPLY (SELECT TOP 1 x.By_Role, x.By_User_ID, x.By_User_Name, x.Action_On
                         FROM OABC_Freeze_Log x
                         WHERE (x.Rc_ID = v.Rc_ID OR x.Rc_ID IS NULL)
                           AND x.Exam_Month = @Month AND x.Exam_Year = @Year AND x.Action = 'FREEZE'
                         ORDER BY x.ID DESC) l;";

        DataTable dt = Query(sql,
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));

        if (dt == null) return;
        foreach (DataRow r in dt.Rows)
        {
            int rcId;
            if (!int.TryParse(Txt(r["Rc_ID"]), out rcId)) continue;

            RcFreezeInfo info = new RcFreezeInfo();
            info.Frozen = true;
            info.By = Txt(r["By_User_Name"]);
            info.ByType = Txt(r["By_Role"]).Trim();
            int.TryParse(Txt(r["By_User_ID"]), out info.ById);
            if (r["Action_On"] != DBNull.Value) info.On = Convert.ToDateTime(r["Action_On"]);
            _rcFreeze[rcId] = info;
        }
    }

    private bool IsRcFrozen(int rcId)
    {
        if (rcId <= 0) return false;
        LoadRcFreeze();
        RcFreezeInfo info;
        return _rcFreeze.TryGetValue(rcId, out info) && info.Frozen;
    }

    // true = RC frozen hai AUR freeze HO ne kiya hai. RC ka self-freeze HO ko nahi rokta.
    private bool IsRcFrozenByHo(int rcId)
    {
        if (!IsRcFrozen(rcId)) return false;
        return !string.Equals(_rcFreeze[rcId].ByType, "RC", StringComparison.OrdinalIgnoreCase);
    }

    // true = every Regional Center listed on the page is frozen (needed for Final Freeze)
    private bool AllRcsFrozen(out int total, out int frozen)
    {
        LoadListedRcs();
        total = _listedRcIds.Count;
        frozen = 0;
        foreach (int id in _listedRcIds)
            if (IsRcFrozen(id)) frozen++;
        return total > 0 && frozen == total;
    }

    private int RcOfCenter(int centerId)
    {
        DataTable dt = Query("SELECT Regional_Center_ID FROM Exam_Center WHERE ID = @ID;",
            new SqlParameter("@ID", centerId));
        int rcId = 0;
        if (dt != null && dt.Rows.Count > 0) int.TryParse(Txt(dt.Rows[0]["Regional_Center_ID"]), out rcId);
        return rcId;
    }

    // "Frozen" badge shown in the RC header (who + when in the tooltip)
    protected string RcFreezeTag(object rcId)
    {
        int id = Convert.ToInt32(rcId);
        if (!IsRcFrozen(id)) return "";

        RcFreezeInfo info = _rcFreeze[id];
        // a Regional Center that pressed "Freeze my venues" on its own dashboard is marked "Frozen by RC"
        bool byRc = string.Equals(info.ByType, "RC", StringComparison.OrdinalIgnoreCase);
        string tip = (byRc ? "Frozen by the Regional Center itself" : "Frozen") +
                     (info.By.Length > 0 ? " - " + info.By + " (ID " + info.ById + ")" : "") +
                     (info.On != DateTime.MinValue ? " on " + info.On.ToString("dd-MMM-yyyy HH:mm") : "") +
                     (byRc ? ". Only HO can unfreeze it (Unfreeze button)." : "");
        return "<span class=\"rc-frozen-tag\" title=\"" + HttpUtility.HtmlEncode(tip) + "\">&#128274; " +
               (byRc ? "Frozen by RC" : "Frozen") + "</span>";
    }

    // Tick box of the RC header (posted as rcSel). Not shown once the whole sitting is frozen.
    // The RC's own Freeze / Unfreeze button works only when this box is ticked.
    protected string RcSelBox(object rcId)
    {
        if (IsFrozen()) return "";
        int id = Convert.ToInt32(rcId);
        return "<label class=\"chk-label rc-sel\" title=\"Tick this box first, then press Freeze / Unfreeze (or tick several and use Freeze selected)\">" +
               "<input type=\"checkbox\" name=\"rcSel\" value=\"" + id + "\" /> Select</label>";
    }

    // Opens the confirm popup. Only RCs of the page whose state would really change are kept.
    private void AskRcFreeze(string mode, List<int> ids)
    {
        RcFreezeMode = "";
        RcFreezeIds = "";
        Session.Remove("OABC_RcFreezeToken");

        if (IsFrozen())
        {
            ShowMessage("This exam sitting is already frozen.", "info");
            return;
        }

        LoadListedRcs();
        StringBuilder sb = new StringBuilder();
        int n = 0;
        foreach (int id in ids)
        {
            if (!_listedRcNames.ContainsKey(id)) continue;                  // not an RC of this page
            if (IsRcFrozen(id) != (mode == "U")) continue;                  // freeze: skip frozen ones, unfreeze: skip open ones
            if (n > 0) sb.Append(",");
            sb.Append(id);
            n++;
        }

        if (n == 0)
        {
            ShowMessage(mode == "F" ? "The selected Regional Center(s) are already frozen." : "The selected Regional Center(s) are not frozen.", "info");
            return;
        }

        RcFreezeMode = mode;
        RcFreezeIds = sb.ToString();
        // one-time permission to confirm: a browser refresh (F5) re-sending the Confirm click is ignored
        Session["OABC_RcFreezeToken"] = LoadedMonth + "|" + LoadedYear + "|" + mode + "|" + RcFreezeIds;
    }

    private List<int> ReadTickedRcs()
    {
        List<int> ids = new List<int>();
        string[] sel = Request.Form.GetValues("rcSel");
        if (sel == null) return ids;
        foreach (string s in sel)
        {
            int id;
            if (int.TryParse(s, out id) && !ids.Contains(id)) ids.Add(id);
        }
        return ids;
    }

    protected void btnFreezeSelected_Click(object sender, EventArgs e)
    {
        try
        {
            List<int> ids = ReadTickedRcs();
            if (ids.Count == 0) ShowMessage("Tick at least one Regional Center (or Select all) first.", "error");
            else AskRcFreeze("F", ids);
            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    protected void btnUnfreezeSelected_Click(object sender, EventArgs e)
    {
        try
        {
            List<int> ids = ReadTickedRcs();
            if (ids.Count == 0) ShowMessage("Tick at least one Regional Center (or Select all) first.", "error");
            else AskRcFreeze("U", ids);
            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    protected void btnCancelRcFreeze_Click(object sender, EventArgs e)
    {
        try
        {
            RcFreezeMode = "";
            RcFreezeIds = "";
            Session.Remove("OABC_RcFreezeToken");
            ShowMessage("Nothing was changed.", "info");
            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    protected void btnConfirmRcFreeze_Click(object sender, EventArgs e)
    {
        try
        {
            string mode = RcFreezeMode;
            string idsText = RcFreezeIds;
            RcFreezeMode = "";
            RcFreezeIds = "";

            string expected = LoadedMonth + "|" + LoadedYear + "|" + mode + "|" + idsText;
            if (mode.Length == 0 || idsText.Length == 0 || Convert.ToString(Session["OABC_RcFreezeToken"]) != expected)
            {
                ShowMessage("Nothing was changed. Press Freeze / Unfreeze and confirm again.", "info");
                BindRC();
                return;
            }
            Session.Remove("OABC_RcFreezeToken");

            if (IsFrozen())
            {
                ShowMessage("This exam sitting is already frozen.", "info");
                BindRC();
                return;
            }

            LoadListedRcs();
            bool freeze = mode == "F";
            string who = CurrentUserName() + " (ID " + CurrentUserId() + ")";
            List<int> tried = new List<int>();
            Dictionary<int, string> errors = new Dictionary<int, string>();

            foreach (string t in idsText.Split(','))
            {
                int rcId;
                if (!int.TryParse(t, out rcId) || !_listedRcNames.ContainsKey(rcId)) continue;
                if (IsRcFrozen(rcId) == freeze) continue;   // already in the requested state

                tried.Add(rcId);
                try   // one RC failing must not stop the others
                {
                    string remark = "Regional Center " + _listedRcNames[rcId] + (freeze ? " frozen" : " unfrozen") +
                                    " for " + PeriodText() + " by " + who + ".";
                    RunRcFreeze(rcId, freeze ? "FREEZE" : "UNFREEZE", remark);   // 0 venues changed is NOT a failure
                    SaveRcFreezeState(rcId, freeze);
                }
                catch (Exception ex)
                {
                    errors[rcId] = ex.Message;
                }
            }

            _rcFreeze = null;   // read the real state back from the database

            List<string> done = new List<string>();
            List<string> failed = new List<string>();
            foreach (int rcId in tried)
            {
                if (!errors.ContainsKey(rcId) && IsRcFrozen(rcId) == freeze)
                    done.Add(_listedRcNames[rcId]);
                else
                    failed.Add(_listedRcNames[rcId] +
                               (errors.ContainsKey(rcId) ? " (" + Cut(errors[rcId], 150) + ")" : " (state did not change)"));
            }

            if (tried.Count == 0)
                ShowMessage("Nothing changed (the state was already as requested).", "info");
            else
            {
                string msg = (freeze ? "Frozen " : "Unfrozen ") + done.Count + " of " + tried.Count + " Regional Center(s)";
                if (done.Count > 0) msg += ": " + string.Join(", ", done.ToArray());
                msg += ".";
                if (failed.Count > 0) msg += " FAILED: " + string.Join("; ", failed.ToArray());
                ShowMessage(msg, failed.Count > 0 ? "error" : "success");
            }

            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    // Freeze / Unfreeze every venue of one Regional Center for the loaded sitting. The procedure sets Exam_Venues.Freeze_Status and writes
    // OABC_Freeze_Log in one transaction. Returns how many venue rows were switched (0 = nothing to change).
    private int RunRcFreeze(int rcId, string action, string remark)
    {
        DataTable dt = Query(
            "EXEC dbo.sp_OABC_Freeze_Rc @Rc_ID = @Rc, @Exam_Month = @Month, @Exam_Year = @Year, @Action = @Action, @By_Role = 'HO', " +
            "@By_User_ID = @Uid, @By_User_Name = @Uname, @Remark = @Remark;",
            new SqlParameter("@Rc", rcId),
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear),
            new SqlParameter("@Action", action),
            new SqlParameter("@Uid", CurrentUserId()),
            new SqlParameter("@Uname", CurrentUserName()),
            new SqlParameter("@Remark", remark));
        int n = 0;
        if (dt != null && dt.Rows.Count > 0) int.TryParse(Txt(dt.Rows[0]["Venues_Changed"]), out n);
        return n;
    }

    // Saves the RC level state and sets the flag on every venue of the RC (also venues with empty Rc_ID)
    private void SaveRcFreezeState(int rcId, bool freeze)
    {
        const string sql = @"
            UPDATE OABC_RC_Freeze
               SET Is_Frozen = @Flag, By_User_ID = @Uid, By_User_Name = @Uname, Action_On = GETDATE()
             WHERE Rc_ID = @Rc AND Exam_Month = @Month AND Exam_Year = @Year;

            IF @@ROWCOUNT = 0
                INSERT INTO OABC_RC_Freeze (Rc_ID, Exam_Month, Exam_Year, Is_Frozen, By_User_ID, By_User_Name, Action_On)
                VALUES (@Rc, @Month, @Year, @Flag, @Uid, @Uname, GETDATE());

            UPDATE v
               SET v.Freeze_Status = @Flag
              FROM Exam_Venues v
              LEFT JOIN Exam_Center ec ON ec.ID = v.Exam_Centre_ID
             WHERE v.Exam_Month = @Month AND v.Exam_Year = @Year
               AND (v.Rc_ID = @Rc OR (v.Rc_ID IS NULL AND ec.Regional_Center_ID = @Rc));";

        Execute(sql,
            new SqlParameter("@Flag", freeze ? 1 : 0),
            new SqlParameter("@Uid", CurrentUserId()),
            new SqlParameter("@Uname", CurrentUserName()),
            new SqlParameter("@Rc", rcId),
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));
    }

    // Texts of the RC freeze / unfreeze popup
    private void FillRcFreezePopup()
    {
        bool freeze = RcFreezeMode == "F";
        LoadListedRcs();

        List<string> names = new List<string>();
        foreach (string t in RcFreezeIds.Split(','))
        {
            int id;
            if (int.TryParse(t, out id) && _listedRcNames.ContainsKey(id))
                names.Add(HttpUtility.HtmlEncode(_listedRcNames[id]));
        }

        litRcFreezeTitle.Text = freeze ? "Freeze Regional Center" : "Unfreeze Regional Center";
        litRcFreezeNames.Text = string.Join(", ", names.ToArray());
        litRcFreezePeriod.Text = Server.HtmlEncode(PeriodText());

        if (freeze)
        {
            litRcFreezeMsg.Text = "After you confirm, this Regional Center cannot change anything for this sitting: " +
                "the Regional Center can only view its dashboard, and levels, priority and consent decisions can no longer be saved here. " +
                "The consent links already sent to the ES and RC of its venues also stop working and show an \"expired\" message. " +
                "You can press <b>Unfreeze</b> later to open it again.";
            btnConfirmRcFreeze.Text = "Confirm freeze";
            btnConfirmRcFreeze.Attributes["style"] =
                "background:#c62828 !important; background-image:none !important; color:#ffffff !important; border:1px solid #a01f1f !important; border-radius:3px !important;";
        }
        else
        {
            litRcFreezeMsg.Text = "After you confirm, this Regional Center can change its venues again on its dashboard, " +
                "levels, priority and consent decisions can be saved here again, and the consent links sent to its ES and RC work again.";
            btnConfirmRcFreeze.Text = "Confirm unfreeze";
            btnConfirmRcFreeze.Attributes["style"] =
                "background:#154a75 !important; background-image:none !important; color:#ffffff !important; border:1px solid #103a5c !important; border-radius:3px !important;";
        }
    }

    // ============================================================
    // ALLOCATE CANDIDATE VENUES (after a successful venue transfer to DOEACC)
    //   Runs doeacc_exam.dbo.sp_Allocate_Venue_FM once for EVERY Regional Center shown on this page and
    //   EVERY exam centre (city) of that Regional Center (the same RC / city list as the page).
    // ============================================================

    // Every (Rc_ID, Exam_Centre_ID) of the page. HasVenue = 0: the city has no finalized venue with capacity + level,
    // the procedure would only raise "No venues ..." for it, so it is skipped.
    private DataTable GetAllocationTargets()
    {
        const string sql = @"
            SELECT rc.ID AS Rc_ID, rc.Name AS Rc_Name, ec.ID AS Exam_Centre_ID, ec.Name AS City_Name,
                   CASE WHEN EXISTS (
                        SELECT 1 FROM Exam_Venues ev
                        WHERE ev.Rc_ID = rc.ID AND ev.Exam_Centre_ID = ec.ID
                          AND ev.Exam_Month = @Month AND ev.Exam_Year = @Year
                          AND ISNULL(ev.Final_Capacity, 0) > 0
                          AND LEN(ISNULL(ev.Finalized_Level, '')) > 0
                          AND ISNULL(ev.Is_Finalized, 0) = 4) THEN 1 ELSE 0 END AS HasVenue
            FROM Regional_Center rc
            INNER JOIN Exam_Center ec
                ON ec.Regional_Center_ID = rc.ID
               AND ec.Is_Enabled = 1
               AND ec.ID IN (
                    SELECT DISTINCT ewec.exam_center_id
                    FROM Exam_Wise_Exam_Center ewec
                    WHERE ewec.Exam_ID IN (
                        SELECT id FROM EXAM
                        WHERE exam_month = @Month
                          AND exam_year = @Year
                          AND Course_Category_ID = 1))
            WHERE ISNULL(rc.isActive, 1) = 1
            ORDER BY rc.Name, ec.Name;";
        return Query(sql,
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));
    }

    protected void btnAllocate_Click(object sender, EventArgs e)
    {
        try
        {
            if (!IsFrozen() || LoadSyncReport() == null)
                ShowMessage("Venues must be transferred to DOEACC (Final Freeze) before candidates can be allocated.", "error");
            else
            {
                AllocPending = true;
                Session["OABC_AllocToken"] = LoadedMonth + "|" + LoadedYear;   // one-time permission to confirm
            }
            BindRC();
        }
        catch (Exception ex) { ShowMessage(ex.Message, "error"); }
    }

    protected void btnCancelAlloc_Click(object sender, EventArgs e)
    {
        try
        {
            AllocPending = false;
            Session.Remove("OABC_AllocToken");
            ShowMessage("Allocation cancelled. Nothing was changed.", "info");
            BindRC();
        }
        catch (Exception ex) { ShowMessage(ex.Message, "error"); }
    }

    protected void btnConfirmAlloc_Click(object sender, EventArgs e)
    {
        try
        {
            AllocPending = false;

            if (!IsFrozen() || LoadSyncReport() == null)
            {
                ShowMessage("Venues must be transferred to DOEACC (Final Freeze) before candidates can be allocated.", "error");
                BindRC();
                return;
            }

            // a browser refresh (F5) re-sends the Confirm click: the token is used up by the first one
            string expected = LoadedMonth + "|" + LoadedYear;
            if (Convert.ToString(Session["OABC_AllocToken"]) != expected)
            {
                ShowMessage("Allocation was not run. Press 'Allocate candidate venues' and confirm again if you want to run it.", "info");
                BindRC();
                return;
            }
            Session.Remove("OABC_AllocToken");

            DataTable targets = GetAllocationTargets();
            if (targets == null || targets.Rows.Count == 0)
            {
                ShowMessage("No Regional Center / city found for " + PeriodText() + ".", "error");
                BindRC();
                return;
            }

            Guid runId = Guid.NewGuid();   // same id for every city of this click -> E_FM_Alloc_Log.Run_ID
            string runBy = CurrentUserName() + " (ID " + CurrentUserId() + ")";
            int ok = 0, noVenue = 0, failed = 0, rcs = 0, left = 0, allocated = 0, updatedRows = 0, check = 0;
            // venue code -> candidates allocated to it (all cities together)
            SortedDictionary<string, int> perVenue = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int lastRc = -1;
            StringBuilder errs = new StringBuilder();

            foreach (DataRow t in targets.Rows)
            {
                int rcId = Convert.ToInt32(t["Rc_ID"]);
                int centreId = Convert.ToInt32(t["Exam_Centre_ID"]);
                if (rcId != lastRc) { rcs++; lastRc = rcId; }

                if (Convert.ToInt32(t["HasVenue"]) == 0) { noVenue++; continue; }

                try
                {
                    // the procedure returns one row per venue code (Alloc_Status A) + one row for the candidates left (L)
                    DataTable res = DbUtility.GetDataTable(
                        "doeacc_exam.dbo.sp_Allocate_Venue_FM",
                        new EConnect.Connections.SqlCon(),
                        new SqlParameter[]
                        {
                            new SqlParameter("@Rc_ID", rcId),
                            new SqlParameter("@Exam_Centre_ID", centreId),
                            new SqlParameter("@Exam_Month", LoadedMonth),
                            new SqlParameter("@Exam_Year", LoadedYear),
                            new SqlParameter("@Run_ID", runId),
                            new SqlParameter("@Run_By", runBy)
                        },
                        CommandType.StoredProcedure,
                        false);
                    ok++;
                    if (res != null && res.Rows.Count > 0)
                    {
                        updatedRows += SyncNum(res.Rows[0], "Rows_Updated");
                        if (!Txt(res.Rows[0]["Msg"]).StartsWith("SUCCESS", StringComparison.OrdinalIgnoreCase)) check++;
                        foreach (DataRow rr in res.Rows)
                        {
                            int n = SyncNum(rr, "Candidates");
                            if (Txt(rr["Alloc_Status"]) == "A")
                            {
                                allocated += n;
                                string vc = Txt(rr["Venue_Code"]);
                                int cur; perVenue.TryGetValue(vc, out cur); perVenue[vc] = cur + n;
                            }
                            else left += n;
                        }
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    if (errs.Length < 600)
                        errs.Append(" [").Append(Txt(t["Rc_Name"])).Append(" / ").Append(Txt(t["City_Name"])).Append(": ")
                            .Append(Cut(ex.Message, 120)).Append("]");
                }
            }

            string summary = "Candidate venue allocation for " + PeriodText() + ": " + ok + " cities allocated (" + rcs +
                " Regional Centers checked), " + noVenue + " cities skipped (no finalized venue - Is_Finalized = 4 - with capacity and level), " +
                failed + " failed. Candidates: " + (allocated + left) + " (allocated " + allocated + " to " + perVenue.Count +
                " venue codes, left without a venue " + left + "). Candidate rows updated: " + updatedRows + "." +
                (check > 0 ? " CHECK: " + check + " cities updated a different number of rows than candidates." : "") +
                " Run id: " + runId + " (old / new cntr_cd1 are in DOEACC_EXAM.dbo.E_FM_Alloc_Log).";
            StringBuilder vcs = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in perVenue)
                vcs.Append(vcs.Length > 0 ? ", " : "").Append(kv.Key).Append(" = ").Append(kv.Value);
            string vcText = vcs.Length > 0 ? " Venue codes: " + vcs : "";
            try
            {
                LogHistory("ALLOCATE_VENUES", 0, 0, 0, null, null,
                    Cut(summary + vcText + " Run by " + CurrentUserName() + " (ID " + CurrentUserId() + ")." + errs, 1000));
            }
            catch { }

            ShowMessage(summary + vcText + (failed > 0 ? " Errors:" + errs : ""), (failed > 0 || check > 0) ? "error" : "success");
            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    // Frozen = a FREEZE_CONFIRM row exists in OABC_History for this month/year.
    // Delete that row (all of them for the sitting) from the table to unfreeze.
    private bool IsFrozen()
    {
        if (_frozenState >= 0) return _frozenState == 1;

        _frozenState = 0;
        if (LoadedMonth <= 0 || LoadedYear <= 0) return false;

        DataTable dt = Query(
            "SELECT TOP 1 Edit_User_ID, Edit_User_Name, Created_On FROM OABC_History " +
            "WHERE Action_Type = 'FREEZE_CONFIRM' AND Exam_Month = @Month AND Exam_Year = @Year " +
            "ORDER BY ID DESC;",
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));

        if (dt != null && dt.Rows.Count > 0)
        {
            _frozenState = 1;
            _frozenBy = Txt(dt.Rows[0]["Edit_User_Name"]);
            int.TryParse(Txt(dt.Rows[0]["Edit_User_ID"]), out _frozenById);
            if (dt.Rows[0]["Created_On"] != DBNull.Value)
                _frozenOn = Convert.ToDateTime(dt.Rows[0]["Created_On"]);
        }

        return _frozenState == 1;
    }

    // Shows / hides the frozen banner, the action buttons and the warning box
    private void ApplyFreezeUi()
    {
        bool frozen = IsFrozen();

        pnlFrozenBanner.Visible = frozen;
        pnlFreezeConfirm.Visible = !frozen && FreezePending;
        btnFreeze.Visible = !frozen;   // no point showing "Final Freeze" while already frozen

        // Per-RC freeze: bar with Select all / Freeze selected, and the Final Freeze gate
        int rcTotal, rcFrozen;
        bool allRcFrozen = AllRcsFrozen(out rcTotal, out rcFrozen);
        pnlRcFreezeBar.Visible = !frozen;
        litRcFreezeCount.Text = rcFrozen + " of " + rcTotal + " Regional Centers frozen";

        btnFreeze.Text = "Final Freeze";
        btnFreeze.Enabled = allRcFrozen;
        if (allRcFrozen)
        {
            btnFreeze.ToolTip = "All Regional Centers are frozen. Final Freeze transfers the venues to DOEACC and locks the sitting.";
        }
        else
        {
            btnFreeze.ToolTip = "Disabled: freeze every Regional Center first (" + rcFrozen + " of " + rcTotal + " frozen).";
            btnFreeze.Style["opacity"] = "0.45";
            btnFreeze.Style["cursor"] = "not-allowed";
        }

        pnlRcFreezeConfirm.Visible = !frozen && RcFreezeMode.Length > 0 && RcFreezeIds.Length > 0;
        if (pnlRcFreezeConfirm.Visible) FillRcFreezePopup();

        // "Allocate candidate venues": only after the venues were transferred to DOEACC successfully
        bool synced = frozen && LoadSyncReport() != null;
        btnAllocate.Visible = synced;
        pnlAllocConfirm.Visible = synced && AllocPending;
        litAllocPeriod.Text = Server.HtmlEncode(PeriodText());
        if (pnlAllocConfirm.Visible)
        {
            int nc = 0;
            DataTable pairs = GetAllocationTargets();
            if (pairs != null) nc = pairs.Rows.Count;
            litAllocCount.Text = nc + " cities";
        }
        litFreezePeriod.Text = Server.HtmlEncode(PeriodText());

        if (frozen)
        {
            litFrozenInfo.Text = "Frozen &amp; finalized for " + Server.HtmlEncode(PeriodText()) +
                (_frozenBy.Length > 0 ? " by " + Server.HtmlEncode(_frozenBy) + " (ID " + _frozenById + ")" : "") +
                (_frozenOn != DateTime.MinValue ? " on " + _frozenOn.ToString("dd-MMM-yyyy HH:mm") : "") +
                ". No further changes are allowed by HO or by the Regional Centers.";
        }

        ApplySyncReportUi(frozen);
    }

    // ============================================================
    // VENUE TRANSFER TO DOEACC (runs when Final Freeze is confirmed)
    //   dbo.sp_Sync_Venues_To_DOEACC copies OABC venues into DOEACC_EXAM and returns 1 row of counts.
    //   Every attempt (SUCCESS or FAILED) is saved in OABC_Freeze_Sync_Report (see 05_Freeze_Sync_Report.sql);
    //   the PDF report is built from that table.
    // ============================================================

    private class SyncResult
    {
        public bool Ok;
        public int CentresIns, MasIns, MasUpd, EvIns, EvUpd, Skipped;
        public string Error = "";
        public int Total { get { return CentresIns + MasIns + MasUpd + EvIns + EvUpd; } }
    }

    private SyncResult RunVenueSync()
    {
        SyncResult r = new SyncResult();
        try
        {
            DataTable dt = DbUtility.GetDataTable(
                "dbo.sp_Sync_Venues_To_DOEACC",
                new EConnect.Connections.SqlCon(),
                new SqlParameter[0],
                CommandType.StoredProcedure,
                false);

            if (dt == null || dt.Rows.Count == 0)
            {
                r.Error = "The procedure returned no result, so the transfer could not be confirmed.";
                return r;
            }

            DataRow d = dt.Rows[0];
            r.CentresIns = SyncNum(d, "e_exam_centres_inserted");
            r.MasIns = SyncNum(d, "e_venues_mas_inserted");
            r.MasUpd = SyncNum(d, "e_venues_mas_updated");
            r.EvIns = SyncNum(d, "e_exam_venues_inserted");
            r.EvUpd = SyncNum(d, "e_exam_venues_updated");
            r.Skipped = SyncNum(d, "skipped_centre_not_in_master");
            r.Ok = true;
        }
        catch (Exception ex)
        {
            r.Error = ex.Message;
        }
        return r;
    }

    private static int SyncNum(DataRow r, string col)
    {
        if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
        try { return Convert.ToInt32(r[col]); }
        catch { return 0; }
    }

    private static string Cut(string s, int max)
    {
        if (s == null) return "";
        return s.Length <= max ? s : s.Substring(0, max);
    }

    private int SaveSyncReport(SyncResult r)
    {
        try
        {
            DataTable ins = Query(@"
    INSERT INTO OABC_Freeze_Sync_Report
        (Exam_Month, Exam_Year, Status, Centres_Inserted, Venues_Mas_Inserted, Venues_Mas_Updated,
         Exam_Venues_Inserted, Exam_Venues_Updated, Skipped_Centres, Total_Transferred, Error_Message,
         Freeze_User_ID, Freeze_User_Name, Created_On)
    VALUES
        (@Month, @Year, @Status, @C, @MI, @MU, @EI, @EU, @Sk, @Total, @Err, @UserID, @UserName, GETDATE());
    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new SqlParameter("@Month", LoadedMonth),
                new SqlParameter("@Year", LoadedYear),
                new SqlParameter("@Status", r.Ok ? "SUCCESS" : "FAILED"),
                new SqlParameter("@C", r.CentresIns),
                new SqlParameter("@MI", r.MasIns),
                new SqlParameter("@MU", r.MasUpd),
                new SqlParameter("@EI", r.EvIns),
                new SqlParameter("@EU", r.EvUpd),
                new SqlParameter("@Sk", r.Skipped),
                new SqlParameter("@Total", r.Total),
                new SqlParameter("@Err", r.Ok ? (object)DBNull.Value : Cut(r.Error, 2000)),
                new SqlParameter("@UserID", CurrentUserId()),
                new SqlParameter("@UserName", CurrentUserName()));

            if (ins != null && ins.Rows.Count > 0) return Convert.ToInt32(ins.Rows[0][0]);
        }
        catch { /* the report must never block the freeze */ }
        return 0;
    }

    // BEFORE the procedure runs: list the venues of the sitting that it is going to ADD or UPDATE in DOEACC
    // (same source table, same centre matching and same "has anything changed" rules as the procedure),
    // with their Regional Center and city. Used for the RC-wise / city-wise part of the PDF report.
    private DataTable SnapshotVenuesToTransfer()
    {
        const string sql = @"
        ;WITH raw AS (
            SELECT v.ID, ec.Regional_Center_ID AS rc_id, ec.Name AS city_name, ec.Code AS city_code,
                   m.centre_numeric,
                   LTRIM(RTRIM(v.Venue_Name)) AS venue_name,
                   LEFT(LTRIM(RTRIM(v.Venue_Name)), 50) AS add1,
                   LEFT(LTRIM(RTRIM(COALESCE(NULLIF(LTRIM(RTRIM(v.City)), ''), ec.Name, m.centre_name))), 50) AS city,
                   LEFT(CAST(m.centre_state_code AS VARCHAR(10)), 2) AS state_cd,
                   CASE WHEN TRY_CAST(v.Final_Capacity AS INT) BETWEEN 0 AND 9999
                        THEN CAST(v.Final_Capacity AS NUMERIC(4,0)) END AS cap,
                   CASE WHEN CAST(v.RC_IsActive AS VARCHAR(5)) IN ('1','Y','y','true','True') THEN 'Y' ELSE 'N' END AS active,
                   CASE WHEN CAST(v.Is_Finalized AS VARCHAR(5)) IN ('1','Y','y','true','True') THEN 'Y' ELSE 'N' END AS finalized,
                   LEFT(NULLIF(LTRIM(RTRIM(CAST(v.Finalized_Level AS VARCHAR(20)))), ''), 10) AS fin_level,
                   LEFT(NULLIF(LTRIM(RTRIM(CAST(v.Venue_Code AS VARCHAR(20)))), ''), 20)      AS cvc,
                   LEFT(NULLIF(LTRIM(RTRIM(ec.Code)), ''), 10)                                AS city_code2
            FROM dbo.exam_venues v
            JOIN dbo.Exam_Center ec
              ON ec.ID = v.Exam_Centre_ID AND ec.Course_Category_ID = 1 AND ec.Is_Enabled = 1
            OUTER APPLY (
                SELECT TOP (1) c.centre_numeric, c.centre_name, c.centre_state_code
                FROM DOEACC_EXAM.dbo.e_exam_centre_mas c
                WHERE c.centre_code = ec.Code COLLATE DATABASE_DEFAULT
                ORDER BY CASE WHEN c.centre_type = 'P' THEN 0 ELSE 1 END, c.centre_numeric
            ) m
            WHERE NULLIF(LTRIM(RTRIM(v.Venue_Name)), '') IS NOT NULL
              AND TRY_CAST(v.Exam_Month AS INT) = @Month
              AND TRY_CAST(v.Exam_Year  AS INT) = @Year
        ),
        ranked AS (
            SELECT *, ROW_NUMBER() OVER (PARTITION BY ISNULL(centre_numeric, -1), add1 ORDER BY ID DESC) AS rn
            FROM raw
        )
        SELECT x.RC_Name, x.City_Name, x.City_Code, x.Venue_Name, x.Venue_Code, x.Capacity, x.Levels, x.Action_Type
        FROM (
            SELECT ISNULL(rc.Name, 'Unknown RC') AS RC_Name, s.city_name AS City_Name, s.city_code AS City_Code,
                   s.venue_name AS Venue_Name, s.cvc AS Venue_Code, s.cap AS Capacity, s.fin_level AS Levels,
                   CASE
                     WHEN mas.venue_code IS NULL OR ev.centre_numeric IS NULL THEN 'ADDED'
                     WHEN ISNULL(mas.venue_city, '')  <> ISNULL(s.city, '')     COLLATE DATABASE_DEFAULT
                       OR ISNULL(mas.venue_state, '') <> ISNULL(s.state_cd, '') COLLATE DATABASE_DEFAULT
                       OR ISNULL(mas.venue_seating_capacity, -1) <> ISNULL(s.cap, ISNULL(mas.venue_seating_capacity, -1))
                       OR mas.whether_active <> s.active COLLATE DATABASE_DEFAULT
                       OR ev.whether_finalized <> s.finalized COLLATE DATABASE_DEFAULT
                       OR ISNULL(CAST(ev.levels_finalized AS VARCHAR(20)), '') <> ISNULL(s.fin_level, ISNULL(CAST(ev.levels_finalized AS VARCHAR(20)), '')) COLLATE DATABASE_DEFAULT
                       OR ISNULL(CAST(ev.centre_venue_code AS VARCHAR(20)), '') <> ISNULL(s.cvc, ISNULL(CAST(ev.centre_venue_code AS VARCHAR(20)), '')) COLLATE DATABASE_DEFAULT
                       OR ISNULL(CAST(ev.city_code AS VARCHAR(20)), '') <> ISNULL(s.city_code2, ISNULL(CAST(ev.city_code AS VARCHAR(20)), '')) COLLATE DATABASE_DEFAULT
                       OR ISNULL(ev.capacity, -1) <> ISNULL(s.cap, ISNULL(ev.capacity, -1))
                     THEN 'UPDATED'
                   END AS Action_Type
            FROM ranked s
            LEFT JOIN Regional_Center rc ON rc.ID = s.rc_id
            OUTER APPLY (
                SELECT TOP (1) t.venue_code, t.venue_city, t.venue_state, t.venue_seating_capacity, t.whether_active
                FROM DOEACC_EXAM.dbo.e_venues_mas t
                WHERE t.centre_numeric = s.centre_numeric AND t.venue_add1 = s.add1 COLLATE DATABASE_DEFAULT
                ORDER BY t.venue_code DESC
            ) mas
            OUTER APPLY (
                SELECT TOP (1) e.centre_numeric, e.whether_finalized, e.levels_finalized, e.centre_venue_code, e.city_code, e.capacity
                FROM DOEACC_EXAM.dbo.e_exam_venues e
                WHERE e.centre_numeric = s.centre_numeric AND e.venue_code = mas.venue_code
                  AND e.exam_month = @Month AND e.exam_year = @Year
            ) ev
            WHERE s.rn = 1 AND s.centre_numeric IS NOT NULL
        ) x
        WHERE x.Action_Type IS NOT NULL
        ORDER BY x.RC_Name, x.City_Name, x.Venue_Name;";
        try
        {
            return Query(sql, new SqlParameter("@Month", LoadedMonth), new SqlParameter("@Year", LoadedYear));
        }
        catch { return null; }   // the report detail must never block the freeze
    }

    private void SaveSyncDetails(int reportId, DataTable snap)
    {
        if (reportId <= 0 || snap == null) return;
        foreach (DataRow d in snap.Rows)
        {
            try
            {
                Execute(@"
    INSERT INTO OABC_Freeze_Sync_Detail
        (Report_ID, RC_Name, City_Name, City_Code, Venue_Name, Venue_Code, Capacity, Levels, Action_Type)
    VALUES (@R, @RC, @City, @CCode, @Venue, @VCode, @Cap, @Lv, @Act);",
                    new SqlParameter("@R", reportId),
                    new SqlParameter("@RC", Cut(Txt(d["RC_Name"]), 200)),
                    new SqlParameter("@City", Cut(Txt(d["City_Name"]), 200)),
                    new SqlParameter("@CCode", Cut(Txt(d["City_Code"]), 20)),
                    new SqlParameter("@Venue", Cut(Txt(d["Venue_Name"]), 500)),
                    new SqlParameter("@VCode", Cut(Txt(d["Venue_Code"]), 50)),
                    new SqlParameter("@Cap", Cut(Txt(d["Capacity"]), 10)),
                    new SqlParameter("@Lv", Cut(Txt(d["Levels"]), 20)),
                    new SqlParameter("@Act", Txt(d["Action_Type"])));
            }
            catch { }
        }
    }

    private DataTable LoadSyncDetails(int reportId)
    {
        try
        {
            return Query("SELECT RC_Name, City_Name, City_Code, Venue_Name, Venue_Code, Capacity, Levels, Action_Type " +
                         "FROM OABC_Freeze_Sync_Detail WHERE Report_ID = @R ORDER BY RC_Name, City_Name, Venue_Name;",
                         new SqlParameter("@R", reportId));
        }
        catch { return null; }
    }

    // Latest SUCCESS transfer report of the loaded sitting (null = none)
    private DataRow LoadSyncReport()
    {
        try
        {
            DataTable dt = Query(
                "SELECT TOP 1 * FROM OABC_Freeze_Sync_Report " +
                "WHERE Status = 'SUCCESS' AND Exam_Month = @Month AND Exam_Year = @Year ORDER BY ID DESC;",
                new SqlParameter("@Month", LoadedMonth),
                new SqlParameter("@Year", LoadedYear));
            if (dt != null && dt.Rows.Count > 0) return dt.Rows[0];
        }
        catch { }
        return null;
    }

    // Counts box under the frozen banner, with the Download PDF link
    private void ApplySyncReportUi(bool frozen)
    {
        pnlSyncReport.Visible = false;
        if (!frozen) return;

        DataRow r = LoadSyncReport();
        if (r == null) return;

        StringBuilder sb = new StringBuilder();
        sb.Append("<div style=\"font-weight:bold;margin-bottom:6px;\">Venue transfer to DOEACC &mdash; ")
          .Append(Server.HtmlEncode(PeriodText())).Append("</div>");
        sb.Append("<table style=\"border-collapse:collapse;font-size:13px;\">");
        SyncRow(sb, "New centres added (e_exam_centres)", SyncNum(r, "Centres_Inserted"), false);
        SyncRow(sb, "New venues added (e_venues_mas)", SyncNum(r, "Venues_Mas_Inserted"), false);
        SyncRow(sb, "Existing venues updated (e_venues_mas)", SyncNum(r, "Venues_Mas_Updated"), false);
        SyncRow(sb, "New exam venues added (e_exam_venues)", SyncNum(r, "Exam_Venues_Inserted"), false);
        SyncRow(sb, "Existing exam venues updated (e_exam_venues)", SyncNum(r, "Exam_Venues_Updated"), false);
        SyncRow(sb, "Total records transferred", SyncNum(r, "Total_Transferred"), true);
        SyncRow(sb, "Skipped (centre not in DOEACC master)", SyncNum(r, "Skipped_Centres"), false);
        sb.Append("</table>");
        sb.Append("<div style=\"margin-top:8px;\"><a href=\"")
          .Append(Server.HtmlEncode(Request.Path + "?report=1"))
          .Append("\" style=\"display:inline-block;padding:6px 14px;background:#1565c0;color:#fff;text-decoration:none;border-radius:3px;font-weight:bold;\">Download report (PDF)</a></div>");

        litSyncReport.Text = sb.ToString();
        pnlSyncReport.Visible = true;
    }

    private static void SyncRow(StringBuilder sb, string label, int n, bool bold)
    {
        string st = "padding:3px 14px 3px 0;" + (bold ? "font-weight:bold;border-top:1px solid #999;" : "");
        sb.Append("<tr><td style=\"").Append(st).Append("\">").Append(label)
          .Append("</td><td style=\"").Append(st).Append("text-align:right;\">").Append(n).Append("</td></tr>");
    }

    // ---- PDF report (no external library: a small hand-written PDF) ----
    // Always for the exam cycle enabled by HQ (LoadedMonth / LoadedYear were set from it in Page_Load).

    private bool SendSyncReportPdf()
    {
        int m = LoadedMonth, y = LoadedYear;
        if (m <= 0 || y <= 0) return false;

        DataRow r = LoadSyncReport();
        if (r == null) return false;   // page loads normally; nothing to download

        string by = Txt(r["Freeze_User_Name"]) + " (ID " + Txt(r["Freeze_User_ID"]) + ")";
        string on = r["Created_On"] == DBNull.Value ? "" : Convert.ToDateTime(r["Created_On"]).ToString("dd-MMM-yyyy HH:mm:ss");

        StringBuilder c = new StringBuilder();
        PdfText(c, 50, 790, 16, true, "NIELIT - OABC Venue Transfer Report");
        PdfText(c, 50, 771, 10, false, "Final Freeze: venues transferred from NIELIT to DOEACC_EXAM");
        PdfLine(c, 50, 762, 545, 762);

        PdfText(c, 50, 738, 11, true, "Exam sitting"); PdfText(c, 200, 738, 11, false, PeriodText());
        PdfText(c, 50, 718, 11, true, "Status"); PdfText(c, 200, 718, 11, false, "SUCCESS - venue data transferred and sitting frozen");
        PdfText(c, 50, 698, 11, true, "Frozen by (HO admin)"); PdfText(c, 200, 698, 11, false, by);
        PdfText(c, 50, 678, 11, true, "Date and time"); PdfText(c, 200, 678, 11, false, on);

        PdfText(c, 50, 640, 11, true, "Table / action");
        PdfText(c, 470, 640, 11, true, "Records");
        PdfLine(c, 50, 634, 545, 634);

        string[] labels = {
            "e_exam_centres  - new centres added",
            "e_venues_mas    - new venues added",
            "e_venues_mas    - existing venues updated",
            "e_exam_venues   - new exam venues added",
            "e_exam_venues   - existing exam venues updated" };
        string[] cols = { "Centres_Inserted", "Venues_Mas_Inserted", "Venues_Mas_Updated", "Exam_Venues_Inserted", "Exam_Venues_Updated" };

        double yy = 614;
        for (int i = 0; i < labels.Length; i++)
        {
            PdfText(c, 50, yy, 11, false, labels[i]);
            PdfText(c, 480, yy, 11, false, SyncNum(r, cols[i]).ToString());
            yy -= 20;
        }
        PdfLine(c, 50, yy + 12, 545, yy + 12);
        yy -= 6;
        PdfText(c, 50, yy, 11, true, "Total records transferred");
        PdfText(c, 480, yy, 11, true, SyncNum(r, "Total_Transferred").ToString());
        yy -= 24;
        PdfText(c, 50, yy, 11, false, "Skipped (centre not found in DOEACC master)");
        PdfText(c, 480, yy, 11, false, SyncNum(r, "Skipped_Centres").ToString());

        PdfText(c, 50, 60, 8, false, "Generated on " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm:ss") + " by " + CurrentUserName() + " (ID " + CurrentUserId() + ")");

        // ---- RC-wise / city-wise list of the venues added or updated ----
        List<string> pages = new List<string>();
        PdfFlow fl = new PdfFlow();
        fl.Pages = pages;
        fl.Cur = c;
        fl.Y = yy - 40;

        int reportId = 0;
        int.TryParse(Txt(r["ID"]), out reportId);
        DataTable det = LoadSyncDetails(reportId);

        fl.Need(40);
        PdfText(fl.Cur, 50, fl.Y, 12, true, "Venues transferred - RC wise and city wise");
        fl.Y -= 8;
        PdfLine(fl.Cur, 50, fl.Y, 545, fl.Y);
        fl.Y -= 16;

        if (det == null || det.Rows.Count == 0)
        {
            PdfText(fl.Cur, 50, fl.Y, 10, false, "No venue-level detail was recorded for this transfer.");
        }
        else
        {
            Dictionary<string, int> rcCount = new Dictionary<string, int>();
            Dictionary<string, int> cityCount = new Dictionary<string, int>();
            foreach (DataRow d in det.Rows)
            {
                string k1 = Txt(d["RC_Name"]);
                string k2 = k1 + "|" + Txt(d["City_Name"]);
                rcCount[k1] = (rcCount.ContainsKey(k1) ? rcCount[k1] : 0) + 1;
                cityCount[k2] = (cityCount.ContainsKey(k2) ? cityCount[k2] : 0) + 1;
            }

            string lastRc = null, lastCity = null;
            int rcNo = 0, cityNo = 0, venueNo = 0;
            foreach (DataRow d in det.Rows)
            {
                string rcName = Txt(d["RC_Name"]);
                string cityName = Txt(d["City_Name"]);
                string cityKey = rcName + "|" + cityName;

                if (rcName != lastRc)
                {
                    rcNo++; cityNo = 0; lastCity = null;
                    fl.Need(60);
                    fl.Y -= 6;
                    PdfText(fl.Cur, 50, fl.Y, 11, true, rcNo + ". " + Cut(rcName, 60) + "   (" + rcCount[rcName] + " venues)");
                    fl.Y -= 16;
                    lastRc = rcName;
                }
                if (cityKey != lastCity)
                {
                    cityNo++; venueNo = 0;
                    fl.Need(52);
                    PdfText(fl.Cur, 60, fl.Y, 10, true, rcNo + "." + cityNo + " " + Cut(cityName, 40) +
                        (Txt(d["City_Code"]).Length > 0 ? " [" + Txt(d["City_Code"]) + "]" : "") + "   (" + cityCount[cityKey] + " venues)");
                    fl.Y -= 13;
                    PdfText(fl.Cur, 75, fl.Y, 8, true, "Venue name");
                    PdfText(fl.Cur, 340, fl.Y, 8, true, "Code");
                    PdfText(fl.Cur, 400, fl.Y, 8, true, "Capacity");
                    PdfText(fl.Cur, 450, fl.Y, 8, true, "Levels");
                    PdfText(fl.Cur, 495, fl.Y, 8, true, "Action");
                    fl.Y -= 11;
                    lastCity = cityKey;
                }

                fl.Need(14);
                venueNo++;
                PdfText(fl.Cur, 75, fl.Y, 8, false, venueNo + ". " + Cut(Txt(d["Venue_Name"]), 62));
                PdfText(fl.Cur, 340, fl.Y, 8, false, Cut(Txt(d["Venue_Code"]), 10));
                PdfText(fl.Cur, 400, fl.Y, 8, false, Cut(Txt(d["Capacity"]), 6));
                PdfText(fl.Cur, 450, fl.Y, 8, false, Cut(Txt(d["Levels"]), 8));
                PdfText(fl.Cur, 495, fl.Y, 8, false, Txt(d["Action_Type"]) == "ADDED" ? "Added" : "Updated");
                fl.Y -= 11;
            }

            fl.Need(30);
            fl.Y -= 8;
            PdfLine(fl.Cur, 50, fl.Y + 10, 545, fl.Y + 10);
            PdfText(fl.Cur, 50, fl.Y - 4, 10, true, "Venues listed: " + det.Rows.Count + "  (Regional Centers: " + rcCount.Count + ", Cities: " + cityCount.Count + ")");
        }
        pages.Add(fl.Cur.ToString());

        byte[] bytes = BuildPdf(pages);
        string file = "OABC_Venue_Transfer_Report_" + (m == 1 ? "Jan" : "Jul") + y + ".pdf";

        Response.Clear();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", "attachment; filename=" + file);
        Response.AddHeader("Content-Length", bytes.Length.ToString());
        Response.BinaryWrite(bytes);
        Response.Flush();
        Response.SuppressContent = true;   // stop the page HTML from being added after the PDF
        Context.ApplicationInstance.CompleteRequest();
        return true;
    }

    private static string PdfEsc(string s)
    {
        StringBuilder b = new StringBuilder();
        foreach (char ch in (s ?? ""))
        {
            if (ch == '\\' || ch == '(' || ch == ')') { b.Append('\\').Append(ch); }
            else if (ch < 32 || ch > 126) { b.Append('?'); }
            else { b.Append(ch); }
        }
        return b.ToString();
    }

    private static void PdfText(StringBuilder c, double x, double y, int size, bool bold, string text)
    {
        System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        c.Append("BT /").Append(bold ? "F2" : "F1").Append(" ").Append(size).Append(" Tf ")
         .Append(x.ToString("0.##", ci)).Append(" ").Append(y.ToString("0.##", ci))
         .Append(" Td (").Append(PdfEsc(text)).Append(") Tj ET\n");
    }

    private static void PdfLine(StringBuilder c, double x1, double y1, double x2, double y2)
    {
        System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        c.Append("0.5 w ").Append(x1.ToString("0.##", ci)).Append(" ").Append(y1.ToString("0.##", ci)).Append(" m ")
         .Append(x2.ToString("0.##", ci)).Append(" ").Append(y2.ToString("0.##", ci)).Append(" l S\n");
    }

    // Page-flow helper for the PDF: Need(h) starts a new page when fewer than h points are left.
    private class PdfFlow
    {
        public List<string> Pages;
        public StringBuilder Cur;
        public double Y;
        public void Need(double h)
        {
            if (Y - h < 55)
            {
                Pages.Add(Cur.ToString());
                Cur = new StringBuilder();
                Y = 800;
            }
        }
    }

    // A4 pages, Helvetica / Helvetica-Bold. Page content must be plain ASCII (PdfEsc guarantees it).
    private static byte[] BuildPdf(List<string> pageContents)
    {
        int n = pageContents.Count;
        List<string> objs = new List<string>();
        objs.Add("<< /Type /Catalog /Pages 2 0 R >>");                       // 1
        StringBuilder kids = new StringBuilder();
        for (int p = 0; p < n; p++) kids.Append(5 + 2 * p).Append(" 0 R ");
        objs.Add("<< /Type /Pages /Kids [" + kids.ToString() + "] /Count " + n + " >>");   // 2
        objs.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");        // 3 = F1
        objs.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");   // 4 = F2
        for (int p = 0; p < n; p++)
        {
            string content = pageContents[p];
            objs.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents " + (6 + 2 * p) + " 0 R >>");
            objs.Add("<< /Length " + content.Length + " >>\nstream\n" + content + "endstream");
        }

        StringBuilder sb = new StringBuilder("%PDF-1.4\n");
        int[] offs = new int[objs.Count];
        for (int i = 0; i < objs.Count; i++)
        {
            offs[i] = sb.Length;
            sb.Append(i + 1).Append(" 0 obj\n").Append(objs[i]).Append("\nendobj\n");
        }

        int xref = sb.Length;
        sb.Append("xref\n0 ").Append(objs.Count + 1).Append("\n0000000000 65535 f \n");
        for (int i = 0; i < objs.Count; i++)
            sb.Append(offs[i].ToString("0000000000")).Append(" 00000 n \n");
        sb.Append("trailer\n<< /Size ").Append(objs.Count + 1).Append(" /Root 1 0 R >>\nstartxref\n").Append(xref).Append("\n%%EOF");

        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    // ============================================================
    // HISTORY
    // ============================================================

    private void LogHistory(string actionType, int rcId, int centreId, int venueRowId,
                            string oldVal, string newVal, string remarks)
    {
        const string sql = @"
    INSERT INTO OABC_History
        (Action_Type, Edit_User_Type, Edit_User_ID, Edit_User_Name, RC_ID, Exam_Centre_ID, Venue_Row_ID,
         Exam_Month, Exam_Year, Old_Value, New_Value, Remarks, Created_On)
    VALUES
        (@Action, 'HO', @EditUserID, @EditUserName, @RC, @Centre, @Venue,
         @Month, @Year, @Old, @New, @Remarks, GETDATE());";
        Execute(sql,
            new SqlParameter("@Action", actionType),
            new SqlParameter("@EditUserID", CurrentUserId()),
            new SqlParameter("@EditUserName", CurrentUserName()),
            new SqlParameter("@RC", ZeroToNull(rcId)),
            new SqlParameter("@Centre", ZeroToNull(centreId)),
            new SqlParameter("@Venue", ZeroToNull(venueRowId)),
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear),
            new SqlParameter("@Old", (object)oldVal ?? DBNull.Value),
            new SqlParameter("@New", (object)newVal ?? DBNull.Value),
            new SqlParameter("@Remarks", (object)remarks ?? DBNull.Value));
    }

    // ============================================================
    // HQ REPORTS (two print-ready reports, opened from the buttons above the RC freeze bar)
    //   Report 1 "Candidate Demand"   : same numbers as the RC dashboard "View Detail" (last N exams, current, module-wise).
    //   Report 2 "Venue Capacity"     : same check as usp_RC_Freeze_My_Venues_Check_A14_A510 for ALL Regional Centers
    //                                   + venue list (with venue code) + signed consent PDF status.
    // Nothing is written to the database. The report is drawn in a full-screen box with a Print button.
    // ============================================================

    protected void btnRptCand_Click(object sender, EventArgs e)
    {
        try { ShowReport(BuildCandidateReport()); }
        catch (Exception ex) { ShowMessage("Could not build the Candidate Demand report: " + ex.Message, "error"); }
    }

    protected void btnRptCap_Click(object sender, EventArgs e)
    {
        try { ShowReport(BuildCapacityReport()); }
        catch (Exception ex) { ShowMessage("Could not build the Venue Capacity report: " + ex.Message, "error"); }
    }

    private void ShowReport(string html)
    {
        litReport.Text = html;
        pnlReport.Visible = true;
    }

    private static string RH(object o) { return HttpUtility.HtmlEncode(o == null ? "" : Convert.ToString(o)); }

    private static int RI(object o)
    {
        int v;
        if (o == null || o == DBNull.Value) return 0;
        return int.TryParse(Convert.ToString(o), out v) ? v : 0;
    }

    private static bool RFlag(object o)
    {
        if (o == null || o == DBNull.Value) return false;
        string s = Convert.ToString(o);
        return s == "1" || s.Equals("True", StringComparison.OrdinalIgnoreCase);
    }

    private static string ReportConnStr()
    {
        return ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    }

    // Levels: O, A (1-4), A (5-10), B, C, CHMT. Order = index of the arrays below.
    private static readonly string[] RptName = { "O Level", "A Level (papers 1-4)", "A Level (papers 5-10)", "B Level", "C Level", "CHMT 'O' Level" };
    private static readonly string[] RptPivot = { "O", "a14", "a510", "B", "C", "CHMTO" };
    private static readonly string[] RptDashCol = { "O Level", "A14( A level First 4 papers)", "A510( A level 5 to 10 papers)", "B Level", "C Level", "CHMTO Level" };

    // Same flags as the RC dashboard (HQ setting of the cycle). No row = all levels, last 3 exams.
    private void ReportSettings(out bool[] show, out int lastCycles)
    {
        show = new bool[] { true, true, true, true, true, true };
        lastCycles = 3;
        DataTable dt = Query(
            "SELECT TOP 1 O, A, B, C, Last_Cycle_Count FROM dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle " +
            "WHERE Exam_Month = @m AND Exam_Year = @y ORDER BY HQAuthRC DESC, Created_ON DESC;",
            new SqlParameter("@m", LoadedMonth), new SqlParameter("@y", LoadedYear));
        if (dt == null || dt.Rows.Count == 0) return;
        DataRow r = dt.Rows[0];
        show[0] = RFlag(r["O"]);
        show[1] = RFlag(r["A"]);
        show[2] = RFlag(r["A"]);
        show[3] = RFlag(r["B"]);
        show[4] = RFlag(r["C"]);
        int n = RI(r["Last_Cycle_Count"]);
        if (n > 0) lastCycles = n;
    }

    // All enabled cities of the exam, with their Regional Center (same rule as the page itself)
    private DataTable ReportCities()
    {
        const string sql = @"
            SELECT rc.ID AS Rc_ID, rc.Name AS Rc_Name, ec.ID AS City_ID, ec.Name AS City_Name, ec.Code AS City_Code
            FROM Regional_Center rc
            INNER JOIN Exam_Center ec
                ON ec.Regional_Center_ID = rc.ID
               AND ec.Is_Enabled = 1
               AND ec.ID IN (
                    SELECT DISTINCT ewec.exam_center_id
                    FROM Exam_Wise_Exam_Center ewec
                    WHERE ewec.Exam_ID IN (
                        SELECT id FROM EXAM
                        WHERE exam_month = @Month AND exam_year = @Year AND Course_Category_ID = 1))
            WHERE ISNULL(rc.isActive, 1) = 1
            ORDER BY rc.Name, ec.Name;";
        return Query(sql, new SqlParameter("@Month", LoadedMonth), new SqlParameter("@Year", LoadedYear));
    }

    private static string ReportHead(string title, string subtitle, string period, string by)
    {
        return "<div class=\"rp-head\"><div class=\"rp-org\">NIELIT &middot; Head Office &middot; Exam Venue Management</div>" +
               "<h1>" + RH(title) + "</h1><div class=\"rp-sub\">" + RH(subtitle) + "</div>" +
               "<div class=\"rp-meta\"><span>Exam cycle: <b>" + RH(period) + "</b></span>" +
               "<span>Printed on: <b>" + DateTime.Now.ToString("dd-MMM-yyyy HH:mm") + "</b></span>" +
               "<span>By: <b>" + RH(by) + "</b></span></div></div>";
    }

    // ------------------------------------------------------------
    // REPORT 1 : CANDIDATE DEMAND (what RC dashboard "View Detail" shows, for every RC / city / level)
    // ------------------------------------------------------------
    private static void ReportReadDash(SqlConnection conn, int examYear, int examMonth, int rcId, string mode, int lastCycles, Dictionary<string, int[]> into)
    {
        using (SqlCommand cmd = new SqlCommand("usp_RC_Dashboard_ExamCenterLevelCounts", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandTimeout = 300;
            cmd.Parameters.AddWithValue("@ExamYear", examYear);
            cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
            cmd.Parameters.AddWithValue("@Mode", mode);
            if (mode == "LAST") cmd.Parameters.AddWithValue("@TopCycles", lastCycles);
            cmd.Parameters.AddWithValue("@RegionalCenterID", rcId);
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read())
                {
                    object co = r["Candidate First City Choice Code"];
                    if (co == null || co == DBNull.Value) continue;
                    string code = Convert.ToString(co).Trim();
                    if (code.Length == 0) continue;
                    int[] v;
                    if (!into.TryGetValue(code, out v)) { v = new int[6]; into[code] = v; }
                    for (int i = 0; i < 6; i++) v[i] = Math.Max(v[i], RI(r[RptDashCol[i]]));
                }
        }
    }

    // usp_GetModuleCountDynamicPivot for ALL centres at once (@cntr_cd1 = NULL): centre code -> list of (module, count)
    private static Dictionary<string, List<KeyValuePair<string, int>>> ReportPivot(SqlConnection conn, DateTime examDate, string levelParam)
    {
        Dictionary<string, List<KeyValuePair<string, int>>> res =
            new Dictionary<string, List<KeyValuePair<string, int>>>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using (SqlCommand cmd = new SqlCommand("usp_GetModuleCountDynamicPivot", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 300;
                cmd.Parameters.Add("@exam_dt", SqlDbType.Date).Value = examDate.Date;
                cmd.Parameters.Add("@cntr_cd1", SqlDbType.VarChar, 50).Value = DBNull.Value;
                cmd.Parameters.Add("@level_code_re", SqlDbType.VarChar, 10).Value = levelParam;
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        string code = Convert.ToString(r["cntr_cd1"]).Trim();
                        List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
                        for (int i = 0; i < r.FieldCount; i++)
                        {
                            string n = r.GetName(i);
                            if (n.Equals("cntr_cd1", StringComparison.OrdinalIgnoreCase) ||
                                n.Equals("Total_Count", StringComparison.OrdinalIgnoreCase)) continue;
                            int c = RI(r[i]);
                            if (c > 0) list.Add(new KeyValuePair<string, int>(n, c));
                        }
                        res[code] = list;
                    }
            }
        }
        catch (SqlException ex)
        {
            System.Diagnostics.Trace.TraceWarning("Report pivot " + levelParam + ": " + ex.Message);
        }
        return res;
    }

    private static string ModuleTable(List<KeyValuePair<string, int>> mods)
    {
        int total = 0, max = 0, maxAt = -1;
        for (int i = 0; i < mods.Count; i++)
        {
            total += mods[i].Value;
            if (mods[i].Value > max) { max = mods[i].Value; maxAt = i; }
        }
        StringBuilder h = new StringBuilder(), d = new StringBuilder();
        for (int i = 0; i < mods.Count; i++)
        {
            string cls = i == maxAt ? " class=\"rp-hi\"" : "";
            h.Append("<th").Append(cls).Append(">").Append(RH(mods[i].Key)).Append("</th>");
            d.Append("<td").Append(cls).Append(">").Append(mods[i].Value).Append("</td>");
        }
        return "<table class=\"rp-mod\"><tr>" + h + "</tr><tr>" + d + "</tr></table>" +
               "<div class=\"rp-note2\">Busiest module: <b>" + RH(mods[maxAt >= 0 ? maxAt : 0].Key) + " (" + max + ")</b>" +
               " &middot; All modules added together: <b>" + total + "</b></div>";
    }

    private string BuildCandidateReport()
    {
        bool[] show; int lastCycles;
        ReportSettings(out show, out lastCycles);
        DataTable cities = ReportCities();
        if (cities == null || cities.Rows.Count == 0) return "<div class=\"rp-empty\">No cities found for this exam cycle.</div>";

        DateTime sel = new DateTime(LoadedYear, LoadedMonth, 1);
        List<string> warn = new List<string>();

        // RC order + ids
        List<int> rcIds = new List<int>();
        Dictionary<int, string> rcNames = new Dictionary<int, string>();
        foreach (DataRow r in cities.Rows)
        {
            int id = RI(r["Rc_ID"]);
            if (!rcNames.ContainsKey(id)) { rcIds.Add(id); rcNames[id] = Txt(r["Rc_Name"]); }
        }

        Dictionary<int, Dictionary<string, int[]>> last = new Dictionary<int, Dictionary<string, int[]>>();
        Dictionary<int, Dictionary<string, int[]>> cur = new Dictionary<int, Dictionary<string, int[]>>();
        Dictionary<string, List<KeyValuePair<string, int>>>[] piv = new Dictionary<string, List<KeyValuePair<string, int>>>[6];

        using (SqlConnection conn = new SqlConnection(ReportConnStr()))
        {
            conn.Open();
            foreach (int rc in rcIds)
            {
                Dictionary<string, int[]> l = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, int[]> c = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    ReportReadDash(conn, LoadedYear, LoadedMonth, rc, "LAST", lastCycles, l);
                    ReportReadDash(conn, LoadedYear, LoadedMonth, rc, "CURRENT", lastCycles, c);
                }
                catch (Exception ex) { warn.Add(rcNames[rc] + ": " + ex.Message); }
                last[rc] = l;
                cur[rc] = c;
            }
            for (int i = 0; i < 6; i++)
                piv[i] = show[i] ? ReportPivot(conn, sel, RptPivot[i]) : new Dictionary<string, List<KeyValuePair<string, int>>>(StringComparer.OrdinalIgnoreCase);
        }

        StringBuilder body = new StringBuilder();
        StringBuilder summary = new StringBuilder();
        int totCities = 0, totWith = 0;

        int p = 0;
        while (p < cities.Rows.Count)
        {
            int rcId = RI(cities.Rows[p]["Rc_ID"]);
            StringBuilder rcBody = new StringBuilder();
            int nCity = 0, nWith = 0, busiest = 0; string busiestName = "-";
            int q = p;
            while (q < cities.Rows.Count && RI(cities.Rows[q]["Rc_ID"]) == rcId)
            {
                DataRow cr = cities.Rows[q];
                string code = Txt(cr["City_Code"]).Trim();
                int[] la, cu;
                if (!last[rcId].TryGetValue(code, out la)) la = new int[6];
                if (!cur[rcId].TryGetValue(code, out cu)) cu = new int[6];

                StringBuilder rows = new StringBuilder();
                StringBuilder empty = new StringBuilder();
                int peak = 0;
                for (int i = 0; i < 6; i++)
                {
                    if (!show[i]) continue;
                    List<KeyValuePair<string, int>> mods = null;
                    piv[i].TryGetValue(code, out mods);
                    if (la[i] == 0 && cu[i] == 0 && (mods == null || mods.Count == 0))
                    {
                        if (empty.Length > 0) empty.Append(", ");
                        empty.Append(RH(RptName[i]));
                        continue;
                    }
                    peak = Math.Max(peak, cu[i]);
                    string change = cu[i] > la[i] ? "<span class=\"rp-bad\">&#9650; " + (cu[i] - la[i]) + " more than before</span>"
                                  : cu[i] < la[i] ? "<span class=\"rp-ok\">&#9660; " + (la[i] - cu[i]) + " less than before</span>"
                                  : "<span class=\"rp-mute\">Same as before</span>";
                    rows.Append("<tr><td class=\"rp-lv\">").Append(RH(RptName[i])).Append("</td>")
                        .Append("<td class=\"rp-n\">").Append(la[i]).Append("</td>")
                        .Append("<td class=\"rp-n rp-b\">").Append(cu[i]).Append("</td>")
                        .Append("<td>").Append(change).Append("</td>")
                        .Append("<td>").Append(mods != null && mods.Count > 0 ? ModuleTable(mods) : "<span class=\"rp-mute\">-</span>").Append("</td></tr>");
                }

                nCity++;
                if (peak > 0) { nWith++; if (peak > busiest) { busiest = peak; busiestName = Txt(cr["City_Name"]); } }

                rcBody.Append("<div class=\"rp-city\"><div class=\"rp-cityh\">City: <b>").Append(RH(cr["City_Name"])).Append("</b> (").Append(RH(code)).Append(")</div>");
                if (rows.Length == 0)
                    rcBody.Append("<div class=\"rp-mute rp-pad\">No candidates have applied in this city for the selected levels.</div>");
                else
                {
                    rcBody.Append("<table class=\"rp-t\"><tr><th>Level</th><th>Last ").Append(lastCycles)
                          .Append(" exams<br/>(highest)</th><th>This exam<br/>(max seats needed)</th><th>Compared with before</th><th>Module-wise candidates (this exam)</th></tr>")
                          .Append(rows).Append("</table>");
                    if (empty.Length > 0) rcBody.Append("<div class=\"rp-note2\">No candidates: ").Append(empty).Append("</div>");
                }
                rcBody.Append("</div>");
                q++;
            }

            totCities += nCity; totWith += nWith;
            summary.Append("<tr><td>").Append(RH(rcNames[rcId])).Append("</td><td class=\"rp-n\">").Append(nCity)
                   .Append("</td><td class=\"rp-n\">").Append(nWith).Append("</td><td>")
                   .Append(busiest > 0 ? RH(busiestName) + " &ndash; <b>" + busiest + "</b> seats" : "-").Append("</td></tr>");
            body.Append("<div class=\"rp-rc\"><div class=\"rp-rch\">Regional Center: ").Append(RH(rcNames[rcId]))
                .Append("<span>").Append(nCity).Append(" cities &middot; ").Append(nWith).Append(" with candidates</span></div>")
                .Append(rcBody).Append("</div>");
            p = q;
        }

        StringBuilder sb = new StringBuilder();
        sb.Append(ReportHead("Candidate Demand Report (Seats Needed per Level)",
            "Same figures as \"View Detail\" on every Regional Center dashboard, for all Regional Centers, cities and levels.",
            PeriodText(), CurrentUserName()));
        foreach (string w in warn) sb.Append("<div class=\"rp-warn\">Could not read the counts for ").Append(RH(w)).Append("</div>");

        sb.Append("<div class=\"rp-how\"><b>How to read this report</b><ol>")
          .Append("<li>The report goes <b>Regional Center &rarr; City &rarr; Level</b>. Each city shows one line per level that has candidates.</li>")
          .Append("<li><b>Last ").Append(lastCycles).Append(" exams (highest)</b> = the highest number of candidates in one session in the previous ").Append(lastCycles).Append(" exams.</li>")
          .Append("<li><b>This exam (max seats needed)</b> = the same number the Regional Center sees on its dashboard. Venues of the city must be able to seat at least this many candidates.</li>")
          .Append("<li><b>Module-wise table</b> = candidates who applied for each module in this exam. The <b>highlighted module is the busiest one</b>.</li>")
          .Append("<li><b>Why the maximum, not the total?</b> Modules of a level are held on <u>different dates</u>, so the same seats are used again and again. Seats needed = the <b>busiest module</b>. ")
          .Append("If <u>all modules of a level are held on the same date and session</u>, seats needed = <b>all modules added together</b> (shown below each table).</li>")
          .Append("</ol></div>");

        sb.Append("<h2 class=\"rp-h2\">Summary: Regional Center wise</h2><table class=\"rp-t rp-sum\"><tr><th>Regional Center</th><th>Cities</th><th>Cities with candidates</th><th>Busiest city (this exam)</th></tr>")
          .Append(summary)
          .Append("<tr class=\"rp-tot\"><td>Total</td><td class=\"rp-n\">").Append(totCities).Append("</td><td class=\"rp-n\">").Append(totWith).Append("</td><td></td></tr></table>");
        sb.Append(body);
        sb.Append("<div class=\"rp-foot\">End of report. Candidate counts are read live from the examination database at the time of printing.</div>");
        return sb.ToString();
    }

    // ------------------------------------------------------------
    // REPORT 2 : VENUE CAPACITY & FREEZE READINESS (all Regional Centers)
    // ------------------------------------------------------------
    private class RptCity
    {
        public int RcId, CityId, NeedVenue;
        public string Name = "", Code = "";
        public List<DataRow> Short = new List<DataRow>();
        public List<DataRow> Venues = new List<DataRow>();
        public int Capacity;
        public int PdfMissing;
    }

    private static DataTable RT(DataSet ds, int i)
    {
        return ds != null && ds.Tables.Count > i ? ds.Tables[i] : new DataTable();
    }

    private string BuildCapacityReport()
    {
        // 1) the freeze check procedure for ALL Regional Centers (changes nothing)
        DataSet ds = new DataSet();
        bool allOk = true;
        using (SqlConnection conn = new SqlConnection(ReportConnStr()))
        using (SqlCommand cmd = new SqlCommand("dbo.usp_RC_Freeze_My_Venues_Check_A14_A510", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandTimeout = 300;
            cmd.Parameters.Add("@Rc_ID", SqlDbType.Int).Value = DBNull.Value;
            cmd.Parameters.Add("@Exam_Month", SqlDbType.Int).Value = LoadedMonth;
            cmd.Parameters.Add("@Exam_Year", SqlDbType.Int).Value = LoadedYear;
            SqlParameter ok = cmd.Parameters.Add("@Is_OK", SqlDbType.Bit);
            ok.Direction = ParameterDirection.Output;
            using (SqlDataAdapter da = new SqlDataAdapter(cmd)) da.Fill(ds);
            allOk = ok.Value != DBNull.Value && Convert.ToBoolean(ok.Value);
        }
        DataTable tCity = RT(ds, 0), tLevel = RT(ds, 1), tMod = RT(ds, 2);

        // 2) venues (with venue code) - same rule as the procedure: active, not rejected
        DataTable venues = Query(@"
            SELECT v.Rc_ID, v.Exam_Centre_ID AS City_ID, ec.Name AS City_Name, ec.Code AS City_Code,
                   v.Venue_Code, v.Venue_Name,
                   COALESCE(v.Final_Capacity, v.Tent_Capacity, 0) AS Capacity,
                   CAST(v.RC_Allowed_Level AS NVARCHAR(50)) AS Level_Text,
                   PU.Pdf_Upload_Count
            FROM dbo.Exam_Venues v
            LEFT JOIN dbo.Exam_Center ec ON ec.ID = v.Exam_Centre_ID
            OUTER APPLY (SELECT ISNULL(MAX(s.Upload_Count), 0) AS Pdf_Upload_Count
                         FROM dbo.Exam_Venue_Consent_Submit s WHERE s.Venue_ID = v.Venue_ID) PU
            WHERE v.Exam_Month = @Month AND v.Exam_Year = @Year
              AND ISNULL(v.RC_IsActive, 0) = 1 AND v.Venue_ID IS NOT NULL
              AND ISNULL(v.Is_Finalized, 0) <> -3
            ORDER BY v.Rc_ID, ec.Name, v.Venue_Code;",
            new SqlParameter("@Month", LoadedMonth), new SqlParameter("@Year", LoadedYear));

        DataTable cities = ReportCities();
        LoadListedRcs();

        // 3) group everything: RC -> city
        Dictionary<int, Dictionary<int, RptCity>> map = new Dictionary<int, Dictionary<int, RptCity>>();
        Dictionary<int, string> rcNames = new Dictionary<int, string>(_listedRcNames);

        Func<int, int, string, string, RptCity> getCity = delegate (int rc, int cityId, string name, string code)
        {
            Dictionary<int, RptCity> d;
            if (!map.TryGetValue(rc, out d)) { d = new Dictionary<int, RptCity>(); map[rc] = d; }
            RptCity c;
            if (!d.TryGetValue(cityId, out c))
            {
                c = new RptCity(); c.RcId = rc; c.CityId = cityId; c.Name = name; c.Code = code; d[cityId] = c;
            }
            if (c.Name.Length == 0) c.Name = name;
            if (c.Code.Length == 0) c.Code = code;
            if (!rcNames.ContainsKey(rc)) rcNames[rc] = "RC " + rc;
            return c;
        };

        if (cities != null)
            foreach (DataRow r in cities.Rows)
            {
                int rc = RI(r["Rc_ID"]);
                if (!rcNames.ContainsKey(rc)) rcNames[rc] = Txt(r["Rc_Name"]);
                getCity(rc, RI(r["City_ID"]), Txt(r["City_Name"]), Txt(r["City_Code"]));
            }

        foreach (DataRow r in tLevel.Rows)
        {
            string cityTxt = Txt(r["City"]);
            RptCity c = getCity(RI(r["Rc_ID"]), RI(r["City_ID"]), cityTxt, "");
            c.Short.Add(r);
        }
        foreach (DataRow r in tCity.Rows)
            getCity(RI(r["Rc_ID"]), RI(r["City_ID"]), Txt(r["City"]), "").NeedVenue = RI(r["Suggested_Venue_Capacity"]);

        if (venues != null)
            foreach (DataRow r in venues.Rows)
            {
                RptCity c = getCity(RI(r["Rc_ID"]), RI(r["City_ID"]), Txt(r["City_Name"]), Txt(r["City_Code"]));
                c.Venues.Add(r);
                c.Capacity += RI(r["Capacity"]);
                if (RI(r["Pdf_Upload_Count"]) < 1) c.PdfMissing++;
            }

        // module-wise students of the short levels:  "cityId|Level name" -> "Module: n; ..."
        Dictionary<string, string> modText = new Dictionary<string, string>();
        foreach (DataRow r in tMod.Rows)
        {
            string key = RI(r["Rc_ID"]) + "|" + Txt(r["City"]) + "|" + Txt(r["Level_Name"]);
            string add = "<span class=\"rp-chip\">" + RH(r["Module_Name"]) + ": <b>" + RI(r["Students_Applied"]) + "</b></span>";
            string old;
            modText[key] = modText.TryGetValue(key, out old) ? old + add : add;
        }

        List<int> rcOrder = new List<int>(map.Keys);
        rcOrder.Sort(delegate (int a, int b) { return string.Compare(rcNames[a], rcNames[b], StringComparison.OrdinalIgnoreCase); });

        // 4) totals per RC
        StringBuilder sumRows = new StringBuilder(), body = new StringBuilder();
        int gRc = 0, gReady = 0, gCities = 0, gVenues = 0, gCap = 0, gShortCities = 0, gSeats = 0, gPdf = 0;

        foreach (int rc in rcOrder)
        {
            List<RptCity> list = new List<RptCity>(map[rc].Values);
            list.Sort(delegate (RptCity a, RptCity b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });

            int nCity = list.Count, nVenues = 0, nWithVenue = 0, cap = 0, shortCities = 0, seats = 0, pdf = 0;
            foreach (RptCity c in list)
            {
                nVenues += c.Venues.Count; if (c.Venues.Count > 0) nWithVenue++;
                cap += c.Capacity; pdf += c.PdfMissing;
                if (c.Short.Count > 0) { shortCities++; seats += c.NeedVenue; }
            }
            bool ready = shortCities == 0 && pdf == 0;
            bool frozen = IsRcFrozen(rc);
            gRc++; if (ready) gReady++;
            gCities += nCity; gVenues += nVenues; gCap += cap; gShortCities += shortCities; gSeats += seats; gPdf += pdf;

            sumRows.Append("<tr><td>").Append(RH(rcNames[rc])).Append("</td>")
                   .Append("<td class=\"rp-n\">").Append(nCity).Append("</td>")
                   .Append("<td class=\"rp-n\">").Append(nVenues).Append("</td>")
                   .Append("<td class=\"rp-n\">").Append(nWithVenue).Append(" / ").Append(nCity).Append("</td>")
                   .Append("<td class=\"rp-n\">").Append(cap).Append("</td>")
                   .Append("<td class=\"rp-n").Append(shortCities > 0 ? " rp-badtxt" : "").Append("\">").Append(shortCities).Append("</td>")
                   .Append("<td class=\"rp-n").Append(seats > 0 ? " rp-badtxt" : "").Append("\">").Append(seats).Append("</td>")
                   .Append("<td class=\"rp-n").Append(pdf > 0 ? " rp-badtxt" : "").Append("\">").Append(pdf).Append("</td>")
                   .Append("<td>").Append(frozen ? "<span class=\"rp-chip rp-c-mute\">Frozen</span>" : "<span class=\"rp-mute\">Not frozen</span>").Append("</td>")
                   .Append("<td>").Append(ready ? "<span class=\"rp-chip rp-c-ok\">READY</span>" : "<span class=\"rp-chip rp-c-bad\">NOT READY</span>").Append("</td></tr>");

            // RC section
            StringBuilder reasons = new StringBuilder();
            if (shortCities > 0) reasons.Append(shortCities + " city(ies) need more venue capacity. ");
            if (pdf > 0) reasons.Append(pdf + " venue(s) have no signed consent PDF. ");
            body.Append("<div class=\"rp-rc\"><div class=\"rp-rch\">Regional Center: ").Append(RH(rcNames[rc]))
                .Append("<span>").Append(ready ? "READY TO FREEZE" : "NOT READY: " + RH(reasons.ToString().Trim())).Append("</span></div>");

            foreach (RptCity c in list)
            {
                bool short1 = c.Short.Count > 0;
                string chip = short1 ? (c.Venues.Count == 0 ? "<span class=\"rp-chip rp-c-bad\">NO VENUE CREATED</span>" : "<span class=\"rp-chip rp-c-bad\">CAPACITY SHORT</span>")
                            : c.PdfMissing > 0 ? "<span class=\"rp-chip rp-c-warn\">PDF PENDING</span>"
                            : "<span class=\"rp-chip rp-c-ok\">OK</span>";
                string title = c.Code.Length > 0 ? RH(c.Name) + "</b> (" + RH(c.Code) + ")" : RH(c.Name) + "</b>";
                body.Append("<div class=\"rp-city\"><div class=\"rp-cityh\">City: <b>").Append(title).Append(" ").Append(chip)
                    .Append("<span class=\"rp-cityr\">").Append(c.Venues.Count).Append(" venue(s) &middot; total capacity ").Append(c.Capacity).Append("</span></div>");

                if (short1)
                {
                    body.Append("<div class=\"rp-sub2\">A. More capacity is needed</div>")
                        .Append("<table class=\"rp-t\"><tr><th>Level</th><th>Candidates applied<br/>(busiest module)</th><th>Busiest module</th><th>Seats available<br/>in venues</th><th>Venues counted</th><th>Seats still short</th><th>Module-wise candidates</th></tr>");
                    foreach (DataRow r in c.Short)
                    {
                        string mk = RI(r["Rc_ID"]) + "|" + Txt(r["City"]) + "|" + Txt(r["Level_Name"]);
                        string mt; if (!modText.TryGetValue(mk, out mt)) mt = "-";
                        body.Append("<tr><td class=\"rp-lv\">").Append(RH(r["Level_Name"])).Append("</td>")
                            .Append("<td class=\"rp-n\">").Append(RI(r["Students_Applied_Max"])).Append("</td>")
                            .Append("<td>").Append(RH(r["Busiest_Module"])).Append("</td>")
                            .Append("<td class=\"rp-n\">").Append(RI(r["Capacity_Available"])).Append("</td>")
                            .Append("<td class=\"rp-n\">").Append(RI(r["Venues_Counted"])).Append("</td>")
                            .Append("<td class=\"rp-n rp-b rp-badtxt\">").Append(RI(r["Students_Pending"])).Append("</td>")
                            .Append("<td>").Append(mt).Append("</td></tr>");
                    }
                    body.Append("</table><div class=\"rp-action\"><b>Action:</b> create a new venue in ").Append(RH(c.Name))
                        .Append(" with a capacity of at least <b>").Append(c.NeedVenue).Append("</b>, allowed for the level(s) listed above.</div>");
                }

                body.Append("<div class=\"rp-sub2\">").Append(short1 ? "B" : "A").Append(". Venues of this city</div>");
                if (c.Venues.Count == 0)
                    body.Append("<div class=\"rp-mute rp-pad\">No venue has been created for this city.</div>");
                else
                {
                    body.Append("<table class=\"rp-t\"><tr><th>#</th><th>Venue code</th><th>Venue name</th><th>Levels allowed</th><th>Capacity</th><th>Signed consent PDF</th></tr>");
                    int k = 0;
                    foreach (DataRow r in c.Venues)
                    {
                        k++;
                        bool up = RI(r["Pdf_Upload_Count"]) >= 1;
                        body.Append("<tr><td class=\"rp-n\">").Append(k).Append("</td><td><b>").Append(RH(r["Venue_Code"])).Append("</b></td><td>")
                            .Append(RH(r["Venue_Name"])).Append("</td><td>").Append(RcLevelBadges(Txt(r["Level_Text"]))).Append("</td><td class=\"rp-n\">")
                            .Append(RI(r["Capacity"])).Append("</td><td>")
                            .Append(up ? "<span class=\"rp-chip rp-c-ok\">Uploaded</span>" : "<span class=\"rp-chip rp-c-bad\">NOT uploaded</span>").Append("</td></tr>");
                    }
                    body.Append("<tr class=\"rp-tot\"><td></td><td colspan=\"3\">Total</td><td class=\"rp-n\">").Append(c.Capacity).Append("</td><td></td></tr></table>");
                    if (c.PdfMissing > 0)
                        body.Append("<div class=\"rp-action\"><b>Action:</b> ask the Exam Superintendent / RC to upload the signed consent PDF for the venue(s) marked NOT uploaded. The city cannot be frozen until then.</div>");
                }
                body.Append("</div>");
            }
            body.Append("</div>");
        }

        // 5) page
        StringBuilder sb = new StringBuilder();
        sb.Append(ReportHead("Venue Capacity & Freeze Readiness Report",
            "Shows, for every Regional Center and city, how many venues exist, how many candidates are still without seats, and what must be done before freezing.",
            PeriodText(), CurrentUserName()));

        sb.Append("<div class=\"rp-cards\">")
          .Append(Card(gReady + " of " + gRc, "Regional Centers ready to freeze", gReady == gRc ? "ok" : "bad"))
          .Append(Card(gCities.ToString(), "Cities", ""))
          .Append(Card(gVenues.ToString(), "Venues created", ""))
          .Append(Card(gShortCities.ToString(), "Cities short of capacity", gShortCities > 0 ? "bad" : "ok"))
          .Append(Card(gSeats.ToString(), "New venue seats still needed", gSeats > 0 ? "bad" : "ok"))
          .Append(Card(gPdf.ToString(), "Venues without signed PDF", gPdf > 0 ? "bad" : "ok"))
          .Append("</div>");

        sb.Append("<div class=\"rp-how\"><b>How to read this report</b><ol>")
          .Append("<li><b>READY</b> = every city has enough seats for the candidates <u>and</u> every venue has its signed consent PDF uploaded. Only then can the Regional Center freeze.</li>")
          .Append("<li><b>Seats needed</b> for a level = candidates of its <b>busiest module</b>, because modules are held on <u>different dates</u> and the same seats are reused. ")
          .Append("If <u>all modules of a level fall on the same date and session</u>, seats needed = <b>all modules added together</b> (see Report 1).</li>")
          .Append("<li><b>Seats still short</b> = candidates applied &minus; seats available in venues allowed for that level. The new venue must have at least that capacity.</li>")
          .Append("<li>Each city lists its venues with <b>venue code</b>, allowed levels, capacity and the signed PDF status.</li>")
          .Append("</ol></div>");

        sb.Append("<h2 class=\"rp-h2\">Summary: Regional Center wise</h2><table class=\"rp-t rp-sum\"><tr><th>Regional Center</th><th>Cities</th><th>Venues created</th><th>Cities having venues</th><th>Total seats in venues</th><th>Cities short</th><th>New venue seats needed</th><th>Venues without PDF</th><th>RC status</th><th>Freeze readiness</th></tr>")
          .Append(sumRows)
          .Append("<tr class=\"rp-tot\"><td>Total</td><td class=\"rp-n\">").Append(gCities).Append("</td><td class=\"rp-n\">").Append(gVenues)
          .Append("</td><td></td><td class=\"rp-n\">").Append(gCap).Append("</td><td class=\"rp-n\">").Append(gShortCities)
          .Append("</td><td class=\"rp-n\">").Append(gSeats).Append("</td><td class=\"rp-n\">").Append(gPdf).Append("</td><td></td><td>")
          .Append(allOk ? "All ready" : gReady + " of " + gRc + " ready").Append("</td></tr></table>");
        sb.Append(body);
        sb.Append("<div class=\"rp-foot\">End of report. Figures are read live from the examination database at the time of printing; nothing was changed.</div>");
        return sb.ToString();
    }

    private static string Card(string num, string label, string tone)
    {
        return "<div class=\"rp-card" + (tone.Length > 0 ? " rp-card-" + tone : "") + "\"><span class=\"rp-cn\">" + RH(num) + "</span><span class=\"rp-cl\">" + RH(label) + "</span></div>";
    }

    // ============================================================
    // CITY CHANGE REQUEST  (students an RC transferred to HQ because their level is not held in any city of that RC)
    //   * every Regional Center header gets a button "City Change Request (n pending to move)"   -> CityChangeBtn()
    //   * the button opens a popup (browser side, see the script at the bottom of the .aspx) that reads the list with the page
    //     method HqCcList and moves / reverts students with HqCcMove / HqCcRevert (AJAX, the page is not reloaded)
    //   * procedures: usp_HQ_CityChange_Counts / _List / _Move / _Revert (03_HQ_City_Change_Request.sql)
    //   * the exam cycle is NOT sent by the browser: the procedures read the cycle enabled by HQ (HQAuthRC = 1)
    // ============================================================

    private Dictionary<int, int[]> _ccCounts = null;     // RC id -> { pending, moved }

    private Dictionary<int, int[]> CcCounts()
    {
        if (_ccCounts != null) return _ccCounts;
        _ccCounts = new Dictionary<int, int[]>();
        try
        {
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_HQ_FreezeCase_Counts", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 60;
                cmd.Parameters.AddWithValue("@Exam_Month", LoadedMonth);
                cmd.Parameters.AddWithValue("@Exam_Year", LoadedYear);
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        _ccCounts[Convert.ToInt32(r["Rc_ID"])] = new int[] { Convert.ToInt32(r["Pending_Count"]), Convert.ToInt32(r["Moved_Count"]) };
                }
            }
        }
        catch (Exception ex)
        {
            // the page must still open if the procedure is not installed yet: the button then shows 0 pending
            System.Diagnostics.Trace.TraceError("CcCounts: " + ex);
        }
        return _ccCounts;
    }

    // Token of this login session; the AJAX methods refuse a request without it.
    protected string CcToken()
    {
        // Page_Load has already checked enmRight.View for this page. The AJAX call (page method) cannot repeat that check:
        // UserManager.HasRight works out the page from the request, and a page-method request is a different URL. So the result is kept here.
        Session["HqCcRightOk"] = true;
        string t = Session["HqCcTok"] as string;
        if (string.IsNullOrEmpty(t)) { t = Guid.NewGuid().ToString("N"); Session["HqCcTok"] = t; }
        return t;
    }

    // "City Change Request (4 pending to move)" button of a Regional Center header. Shown for EVERY Regional Center.
    protected string CityChangeBtn(object rcId, object rcName)
    {
        int id = Convert.ToInt32(rcId);
        int[] c;
        int pending = CcCounts().TryGetValue(id, out c) ? c[0] : 0;
        int moved = c != null ? c[1] : 0;
        string tip = pending + " student(s) of this Regional Center are waiting for HQ to move them to a city" +
                     (moved > 0 ? "; " + moved + " already moved by HQ" : "") + ".";
        return "<button type=\"button\" class=\"pri-btn cc-btn" + (pending > 0 ? " cc-has" : "") + "\" id=\"hqCcBtn_" + id + "\" " +
               "data-name=\"" + HttpUtility.HtmlAttributeEncode(Txt(rcName)) + "\" " +
               "title=\"" + HttpUtility.HtmlAttributeEncode(tip) + "\" " +
               "onclick=\"hqCcOpen(" + id + ", this.getAttribute('data-name')); return false;\">" +
               "Pending Freeze Cases <span class=\"cc-n\" id=\"hqCcN_" + id + "\">(" + pending + " pending to move)</span></button>";
    }

    // ============================================================
    // BULK CITY / VENUE CHANGE  (popup on this page: button "Bulk City Change" next to "City Change")
    //   * exam cycle = the row of HQ_Auth_RC_to_find_Venue_in_Exam_Cycle with HQAuthRC = 1
    //   * HqBulkData : cities, venues (capacity, levels) and module wise student counts -> usp_HQ_Bulk_Move_Data (06_HQ_Bulk_Move_Data.sql)
    //   * HqBulkMove : mode "city"  = every student with cntr_cd1 = source CITY code   -> destination city code
    //                  mode "venue" = every student with cntr_cd1 = source VENUE code  -> destination venue code
    //                  Only inside ONE Regional Center, the destination must hold every level of the moved students.
    //                  Not enough seats is only warned about (HQ may still send students, like in City Change Request).
    //                  One transaction; the changed rows come back with OUTPUT, a PDF is built and kept in the session.
    //   * the browser then opens  ?bulkpdf=<id>  in a hidden frame -> SendBulkPdf streams the PDF (auto download)
    // ============================================================
    public class HqBCity { public string C; public string N; public string R; public int RcId; public int St; public int Un; public string SL; public string VL; }
    public class HqBVen { public string C; public string I; public string K; public string N; public string P; public string L; public int Cap; public int St; }
    public class HqBMod { public string C; public string K; public string V; public string M; public int N; }
    public class HqBulkReply
    {
        public bool Ok; public string Msg; public string PdfId;
        public HqBCity[] Cities = new HqBCity[0];
        public HqBVen[] Vens = new HqBVen[0];
        public HqBMod[] Mods = new HqBMod[0];
    }

    private class HqBData
    {
        public List<HqBCity> Cities = new List<HqBCity>();
        public List<HqBVen> Vens = new List<HqBVen>();
        public List<HqBMod> Mods = new List<HqBMod>();
    }

    private static bool HqBulkCycle(out int m, out int y)
    {
        m = 0; y = 0;
        int n = 0;
        using (SqlConnection conn = new SqlConnection(ReportConnStr()))
        using (SqlCommand cmd = new SqlCommand("SELECT Exam_Month, Exam_Year FROM dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle WHERE HQAuthRC = 1;", conn))
        {
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) { n++; m = CcI(r[0]); y = CcI(r[1]); }
        }
        if (n != 1 || (m != 1 && m != 7) || y < 2000 || y > 2100) { m = 0; y = 0; return false; }
        return true;
    }

    private static HqBData HqBulkLoad(SqlConnection conn)
    {
        HqBData d = new HqBData();
        using (SqlCommand cmd = new SqlCommand("dbo.usp_HQ_Bulk_Move_Data", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandTimeout = 300;
            cmd.Parameters.Add("@Exam_Month", SqlDbType.Int).Value = DBNull.Value;   // NULL = the cycle enabled by HQ
            cmd.Parameters.Add("@Exam_Year", SqlDbType.Int).Value = DBNull.Value;
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    HqBCity c = new HqBCity();
                    c.C = CcS(r["City_Code"]).Trim(); c.N = CcS(r["City_Name"]).Trim(); c.R = CcS(r["Rc_Name"]).Trim();
                    c.RcId = CcI(r["Rc_ID"]); c.St = CcI(r["Students"]); c.Un = CcI(r["Unallocated"]);
                    c.SL = CcS(r["Student_Levels"]); c.VL = CcS(r["Venue_Levels"]);
                    d.Cities.Add(c);
                }
                r.NextResult();
                while (r.Read())
                {
                    HqBVen v = new HqBVen();
                    v.C = CcS(r["City_Code"]).Trim(); v.I = CcS(r["Venue_Row_ID"]); v.K = CcS(r["Venue_Code"]).Trim();
                    v.N = CcS(r["Venue_Name"]).Trim(); v.P = CcS(r["Pref_Id"]).Trim(); v.L = CcS(r["Levels"]);
                    v.Cap = CcI(r["Capacity"]); v.St = CcI(r["Students"]);
                    d.Vens.Add(v);
                }
                r.NextResult();
                while (r.Read())
                {
                    HqBMod m = new HqBMod();
                    m.C = CcS(r["City_Code"]).Trim(); m.K = CcS(r["Venue_Code"]).Trim(); m.V = CcS(r["Level_Key"]);
                    m.M = CcS(r["Module_Name"]); m.N = CcI(r["Cnt"]);
                    d.Mods.Add(m);
                }
            }
        }
        return d;
    }

    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqBulkReply HqBulkData(string tok)
    {
        HqBulkReply rep = new HqBulkReply();
        int uid; string by, err;
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) { rep.Msg = err; return rep; }
            int m, y;
            if (!HqBulkCycle(out m, out y)) { rep.Msg = "No valid exam cycle is enabled by HQ."; return rep; }
            HqBData d;
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            {
                conn.Open();
                d = HqBulkLoad(conn);
            }
            rep.Cities = d.Cities.ToArray(); rep.Vens = d.Vens.ToArray(); rep.Mods = d.Mods.ToArray();
            rep.Ok = true;
            return rep;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqBulkData: " + ex);
            rep.Ok = false; rep.Msg = "Could not read the cities and venues right now. Please try again.";
            return rep;
        }
    }

    private static HashSet<string> HqBSplit(string s)
    {
        HashSet<string> h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string p in (s ?? "").Split('|')) if (p.Length > 0) h.Add(p);
        return h;
    }

    private static string HqBLvlName(string k)
    {
        return k == "A14" ? "A (1-4)" : (k == "A510" ? "A (5-10)" : k);
    }

    // seats: for every level of the moved students, capacity of the destination - (busiest module after the move). Text only when short.
    private static string HqBShort(HqBData d, List<HqBMod> mv, string dstCity, string dstVen)
    {
        StringBuilder sb = new StringBuilder();
        Dictionary<string, bool> done = new Dictionary<string, bool>();
        foreach (HqBMod x in mv)
        {
            if (done.ContainsKey(x.V)) continue;
            done[x.V] = true;
            int cap = 0;
            foreach (HqBVen v in d.Vens)
            {
                if (!HqBSplit(v.L).Contains(x.V)) continue;
                if (dstVen != null) { if (string.Equals(v.K, dstVen, StringComparison.OrdinalIgnoreCase)) cap += v.Cap; }
                else if (string.Equals(v.C, dstCity, StringComparison.OrdinalIgnoreCase)) cap += v.Cap;
            }
            Dictionary<string, int> mods = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (HqBMod a in d.Mods)
            {
                if (a.V != x.V || !string.Equals(a.C, dstCity, StringComparison.OrdinalIgnoreCase)) continue;
                if (dstVen != null && !string.Equals(a.K, dstVen, StringComparison.OrdinalIgnoreCase)) continue;
                int cur; mods.TryGetValue(a.M, out cur); mods[a.M] = cur + a.N;
            }
            foreach (HqBMod a in mv)
            {
                if (a.V != x.V) continue;
                int cur; mods.TryGetValue(a.M, out cur); mods[a.M] = cur + a.N;
            }
            int need = 0; foreach (int q in mods.Values) if (q > need) need = q;
            if (need > cap) sb.Append(sb.Length > 0 ? ", " : "").Append(HqBLvlName(x.V)).Append(" short by ").Append(need - cap);
        }
        return sb.ToString();
    }

    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqBulkReply HqBulkMove(string tok, string mode, string src, string dst)
    {
        HqBulkReply rep = new HqBulkReply();
        int uid; string by, err;
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) { rep.Msg = err; return rep; }
            mode = (mode ?? "").Trim().ToLowerInvariant();
            src = (src ?? "").Trim(); dst = (dst ?? "").Trim();
            System.Text.RegularExpressions.Regex ok = new System.Text.RegularExpressions.Regex(@"^[0-9A-Za-z_\-]{1,30}$");
            if ((mode != "city" && mode != "venue") || !ok.IsMatch(src) || !ok.IsMatch(dst)) { rep.Msg = "Select the source and the destination."; return rep; }
            if (string.Equals(src, dst, StringComparison.OrdinalIgnoreCase)) { rep.Msg = "Source and destination are the same."; return rep; }
            int m, y;
            if (!HqBulkCycle(out m, out y)) { rep.Msg = "No valid exam cycle is enabled by HQ."; return rep; }
            DateTime cycle = new DateTime(y, m, 1);
            bool cityMode = mode == "city";

            List<string[]> rows = new List<string[]>();    // reg_no, name, form_no, level, home city
            string srcT, dstT, shortTxt;
            List<string> srcCodes = new List<string>();
            bool unfrozen = false;
            string fromName = "", toName = "";

            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            {
                conn.Open();
                HqBData d = HqBulkLoad(conn);
                HqBCity cs, cd; string srcCode, dstCode; List<HqBMod> mv;

                if (cityMode)
                {
                    cs = d.Cities.Find(delegate (HqBCity c) { return string.Equals(c.C, src, StringComparison.OrdinalIgnoreCase); });
                    cd = d.Cities.Find(delegate (HqBCity c) { return string.Equals(c.C, dst, StringComparison.OrdinalIgnoreCase); });
                    if (cs == null || cd == null) { rep.Msg = "The selected city was not found for this exam cycle. Nothing was changed."; return rep; }
                    if (cs.RcId <= 0 || cs.RcId != cd.RcId) { rep.Msg = "Students can only be moved inside the same Regional Center. Nothing was changed."; return rep; }
                    if (cs.St <= 0) { rep.Msg = "No students found in the source city. Nothing was changed."; return rep; }
                    srcCode = cs.C; dstCode = cd.C;
                    string sc = cs.C;
                    mv = d.Mods.FindAll(delegate (HqBMod a) { return string.Equals(a.C, sc, StringComparison.OrdinalIgnoreCase); });
                    HashSet<string> held = HqBSplit(cd.VL);
                    StringBuilder miss = new StringBuilder(); HashSet<string> seen = new HashSet<string>();
                    foreach (HqBMod a in mv) if (seen.Add(a.V) && !held.Contains(a.V)) miss.Append(miss.Length > 0 ? ", " : "").Append(HqBLvlName(a.V));
                    shortTxt = HqBShort(d, mv, cd.C, null);
                    if (miss.Length > 0) shortTxt = (shortTxt.Length > 0 ? shortTxt + "; " : "") + "no venue for level " + miss;
                    // every code a student of the source city can carry in cntr_cd1: the city code and its venue codes
                    srcCodes.Add(cs.C);
                    foreach (HqBVen v in d.Vens)
                        if (v.K.Length > 0 && string.Equals(v.C, sc, StringComparison.OrdinalIgnoreCase) && !srcCodes.Contains(v.K) &&
                            d.Cities.Find(delegate (HqBCity c) { return c.C != sc && string.Equals(c.C, v.K, StringComparison.OrdinalIgnoreCase); }) == null)
                            srcCodes.Add(v.K);
                    shortTxt = "";   // city to city: capacity and levels are not checked
                    srcT = cs.C + " - " + cs.N; dstT = cd.C + " - " + cd.N + " (RC " + cd.R + ")";
                }
                else
                {
                    HqBVen vs = d.Vens.Find(delegate (HqBVen v) { return v.K.Length > 0 && string.Equals(v.K, src, StringComparison.OrdinalIgnoreCase); });
                    HqBVen vd = d.Vens.Find(delegate (HqBVen v) { return v.K.Length > 0 && string.Equals(v.K, dst, StringComparison.OrdinalIgnoreCase); });
                    if (vs == null || vd == null) { rep.Msg = "The selected venue was not found for this exam cycle. Nothing was changed."; return rep; }
                    cs = d.Cities.Find(delegate (HqBCity c) { return string.Equals(c.C, vs.C, StringComparison.OrdinalIgnoreCase); });
                    cd = d.Cities.Find(delegate (HqBCity c) { return string.Equals(c.C, vd.C, StringComparison.OrdinalIgnoreCase); });
                    if (cs == null || cd == null || cs.RcId <= 0 || cs.RcId != cd.RcId) { rep.Msg = "Students can only be moved inside the same Regional Center. Nothing was changed."; return rep; }
                    if (vs.St <= 0) { rep.Msg = "No students found in the source venue. Nothing was changed."; return rep; }
                    srcCode = vs.K; dstCode = vd.K;
                    string sk = vs.K;
                    mv = d.Mods.FindAll(delegate (HqBMod a) { return string.Equals(a.K, sk, StringComparison.OrdinalIgnoreCase); });
                    HashSet<string> held = HqBSplit(vd.L);
                    StringBuilder miss = new StringBuilder(); HashSet<string> seen = new HashSet<string>();
                    foreach (HqBMod a in mv) if (seen.Add(a.V) && !held.Contains(a.V)) miss.Append(miss.Length > 0 ? ", " : "").Append(HqBLvlName(a.V));
                    if (miss.Length > 0) { rep.Msg = "The destination venue does not hold level " + miss + ". Nothing was changed."; return rep; }
                    shortTxt = HqBShort(d, mv, vd.C, vd.K);
                    srcT = vs.K + " - " + vs.N + " (" + cs.N + ")"; dstT = vd.K + " - " + vd.N + " (" + cd.N + ", RC " + cd.R + ")";
                }

                if (!cityMode) srcCodes.Add(srcCode);
                fromName = cs.N; toName = cd.N;
                string refuse = HqBUnfreeze(conn, cd.RcId, m, y, uid, by, out unfrozen);
                if (refuse != null) { rep.Msg = refuse; return rep; }

                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    const string sql = @"
                        DECLARE @t TABLE (reg_no NVARCHAR(100), name NVARCHAR(300), form_no NVARCHAR(100), lvl NVARCHAR(50), city NVARCHAR(200));
                        UPDATE b SET b.cntr_cd1 = @dst
                        OUTPUT inserted.reg_no, inserted.name, inserted.form_no, inserted.lvl, inserted.city INTO @t
                        FROM doeacc_exam.dbo.e_fm b
                        WHERE b.exam_dt = @d AND LTRIM(RTRIM(b.cntr_cd1)) IN (SELECT LTRIM(RTRIM(value)) FROM STRING_SPLIT(@src, ','));
                        SELECT reg_no, name, form_no, lvl, city FROM @t ORDER BY name, reg_no;";
                    using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.Add("@d", SqlDbType.Date).Value = cycle;
                        cmd.Parameters.AddWithValue("@src", string.Join(",", srcCodes.ToArray()));
                        cmd.Parameters.AddWithValue("@dst", dstCode);
                        using (SqlDataReader r = cmd.ExecuteReader())
                            while (r.Read())
                                rows.Add(new string[] { CcS(r["reg_no"]).Trim(), CcS(r["name"]).Trim(), CcS(r["form_no"]).Trim(), CcS(r["lvl"]).Trim(), CcS(r["city"]).Trim() });
                    }
                    if (rows.Count == 0) { tx.Rollback(); rep.Msg = "No students found in the source. Nothing was changed."; return rep; }
                    tx.Commit();
                }
                src = srcCode; dst = dstCode;
            }

            HashSet<string> regs = new HashSet<string>();
            foreach (string[] rw in rows) regs.Add(rw[0]);

            // history (best effort: the move itself is already saved)
            try
            {
                using (SqlConnection hc = new SqlConnection(ReportConnStr()))
                using (SqlCommand hm = new SqlCommand(@"
                    INSERT INTO OABC_History (Action_Type, Edit_User_Type, Edit_User_ID, Edit_User_Name, Exam_Month, Exam_Year, Old_Value, New_Value, Remarks, Created_On)
                    VALUES ('BULK_CITY_CHANGE', 'HO', @u, @n, @m, @y, @o, @nw, @r, GETDATE());", hc))
                {
                    hm.Parameters.AddWithValue("@u", uid); hm.Parameters.AddWithValue("@n", by);
                    hm.Parameters.AddWithValue("@m", m); hm.Parameters.AddWithValue("@y", y);
                    hm.Parameters.AddWithValue("@o", src); hm.Parameters.AddWithValue("@nw", dst);
                    SqlParameter pr = hm.Parameters.Add("@r", SqlDbType.NVarChar, 400);
                    hc.Open();
                    HashSet<string> logged = new HashSet<string>();
                    foreach (string[] rw in rows)   // one line per student: reg_no = rw[0], name = rw[1] (from e_fm)
                    {
                        if (!logged.Add(rw[0])) continue;
                        pr.Value = "Student " + rw[1] + " (Reg. No. " + rw[0] + ") was moved from " + fromName + " to " + toName + " by " + by + ".";
                        hm.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception hx) { System.Diagnostics.Trace.TraceError("HqBulkMove history: " + hx); }

            rep.Ok = true;
            rep.Msg = "Moved " + regs.Count + " student(s) (" + rows.Count + " row(s)) from " + src + " to " + dst + "."
                    + (shortTxt.Length > 0 ? " WARNING: the destination is short of seats (" + shortTxt + ")." : "")
                    + (unfrozen ? " The Regional Center was frozen, so it has been unfrozen." : "");
            try
            {
                byte[] pdf = BuildBulkPdf(rows, regs.Count, cityMode ? "City to city" : "Venue to venue", fromName, toName, m, y, by, shortTxt);
                string id = Guid.NewGuid().ToString("N");
                System.Web.HttpContext.Current.Session["HqBulkPdf_" + id] = pdf;
                System.Web.HttpContext.Current.Session["HqBulkPdfName_" + id] = "Bulk_" + mode + "_change_" + src + "_to_" + dst + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pdf";
                rep.PdfId = id;
            }
            catch (Exception px)
            {
                System.Diagnostics.Trace.TraceError("HqBulkMove pdf: " + px);
                rep.Msg += " The students are moved, but the PDF could not be built.";
            }
            return rep;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqBulkMove: " + ex);
            rep.Ok = false; rep.Msg = "Could not move the students right now. Nothing was changed - please try again.";
            return rep;
        }
    }

    // Unfreezes the Regional Center (same steps as the Unfreeze button). Returns a message when the move must not continue.
    private static string HqBUnfreeze(SqlConnection conn, int rcId, int m, int y, int uid, string by, out bool unfrozen)
    {
        unfrozen = false;
        using (SqlCommand cmd = new SqlCommand(@"
            SELECT CASE
              WHEN EXISTS (SELECT 1 FROM OABC_History WHERE Action_Type = 'FREEZE_CONFIRM' AND Exam_Month = @m AND Exam_Year = @y) THEN 2
              WHEN EXISTS (SELECT 1 FROM OABC_RC_Freeze WHERE Rc_ID = @rc AND Exam_Month = @m AND Exam_Year = @y AND Is_Frozen = 1)
                OR EXISTS (SELECT 1 FROM Exam_Venues v LEFT JOIN Exam_Center ec ON ec.ID = v.Exam_Centre_ID
                           WHERE v.Exam_Month = @m AND v.Exam_Year = @y AND v.Freeze_Status = 1
                             AND (v.Rc_ID = @rc OR (v.Rc_ID IS NULL AND ec.Regional_Center_ID = @rc))) THEN 1
              ELSE 0 END", conn))
        {
            cmd.Parameters.AddWithValue("@rc", rcId);
            cmd.Parameters.AddWithValue("@m", m);
            cmd.Parameters.AddWithValue("@y", y);
            int state = Convert.ToInt32(cmd.ExecuteScalar());
            if (state == 2) return "Final Freeze is already done for this exam. Nothing was changed.";
            if (state == 0) return null;
        }
        using (SqlCommand cmd = new SqlCommand(@"
            EXEC dbo.sp_OABC_Freeze_Rc @Rc_ID = @rc, @Exam_Month = @m, @Exam_Year = @y, @Action = 'UNFREEZE', @By_Role = 'HO',
                 @By_User_ID = @u, @By_User_Name = @n, @Remark = 'Unfrozen automatically for a Bulk City Change.';
            UPDATE OABC_RC_Freeze SET Is_Frozen = 0, By_User_ID = @u, By_User_Name = @n, Action_On = GETDATE()
             WHERE Rc_ID = @rc AND Exam_Month = @m AND Exam_Year = @y;
            UPDATE v SET v.Freeze_Status = 0 FROM Exam_Venues v LEFT JOIN Exam_Center ec ON ec.ID = v.Exam_Centre_ID
             WHERE v.Exam_Month = @m AND v.Exam_Year = @y AND (v.Rc_ID = @rc OR (v.Rc_ID IS NULL AND ec.Regional_Center_ID = @rc));", conn))
        {
            cmd.Parameters.AddWithValue("@rc", rcId);
            cmd.Parameters.AddWithValue("@m", m);
            cmd.Parameters.AddWithValue("@y", y);
            cmd.Parameters.AddWithValue("@u", uid);
            cmd.Parameters.AddWithValue("@n", by);
            cmd.ExecuteNonQuery();
        }
        unfrozen = true;
        return null;
    }

    // every entry of the Bulk Change Log as one PDF
    private bool SendBulkLogPdf()
    {
        HqLogReply log = HqBulkLog(CcToken());
        if (!log.Ok) return false;

        List<string> pages = new List<string>();
        StringBuilder cur = new StringBuilder();
        PdfText(cur, 40, 800, 14, true, "Bulk City Change Log");
        PdfText(cur, 40, 784, 9, false, "Entries: " + log.Rows.Count + "    Printed on: " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm"));

        double yy = 764;
        Action header = delegate
        {
            PdfText(cur, 40, yy, 9, true, "Sr");
            PdfText(cur, 68, yy, 9, true, "Date & time");
            PdfText(cur, 160, yy, 9, true, "Remarks");
            PdfLine(cur, 40, yy - 4, 555, yy - 4);
            yy -= 16;
        };
        header();

        int sr = 0;
        foreach (string[] row in log.Rows)   // date, done by, from, to, remarks
        {
            // wrap the remarks at word ends
            List<string> lines = new List<string>();
            string rest = row[4] ?? "";
            while (rest.Length > 85)
            {
                int cut = rest.LastIndexOf(' ', 85);
                if (cut <= 0) cut = 85;
                lines.Add(rest.Substring(0, cut));
                rest = rest.Substring(cut).TrimStart();
            }
            lines.Add(rest);

            if (yy - lines.Count * 11 < 45)
            {
                PdfText(cur, 40, 30, 8, false, "Page " + (pages.Count + 1));
                pages.Add(cur.ToString());
                cur = new StringBuilder();
                yy = 800;
                header();
            }
            sr++;
            PdfText(cur, 40, yy, 8, false, sr.ToString());
            PdfText(cur, 68, yy, 8, false, row[0]);
            foreach (string line in lines) { PdfText(cur, 160, yy, 8, false, line); yy -= 11; }
            yy -= 3;
        }
        PdfText(cur, 40, 30, 8, false, "Page " + (pages.Count + 1));
        pages.Add(cur.ToString());

        byte[] bytes = BuildPdf(pages);
        Response.Clear();
        Response.ClearHeaders();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", "attachment; filename=\"Bulk_City_Change_Log_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".pdf\"");
        Response.BinaryWrite(bytes);
        Response.End();   // ends the request here: nothing else is added to the PDF
        return true;
    }

    private static string PdfCut(string s, int n)
    {
        s = s ?? "";
        return s.Length <= n ? s : s.Substring(0, n);
    }

    // A4 PDF: header on every page, then one line per shifted student row
    private static byte[] BuildBulkPdf(List<string[]> rows, int students, string modeText, string srcT, string dstT,
                                       int month, int year, string by, string shortTxt)
    {
        List<string> pages = new List<string>();
        StringBuilder cur = new StringBuilder();

        PdfText(cur, 40, 800, 14, true, "Students moved from " + PdfCut(srcT, 30) + " to " + PdfCut(dstT, 30));
        PdfText(cur, 40, 782, 9, false, "Total: " + students + " student(s)    Date: " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm") + "    By: " + PdfCut(by, 50));

        Action<StringBuilder, double> header = delegate (StringBuilder sb, double hy)
        {
            PdfText(sb, 40, hy, 9, true, "Sr");
            PdfText(sb, 68, hy, 9, true, "Reg. No.");
            PdfText(sb, 140, hy, 9, true, "Student name");
            PdfText(sb, 340, hy, 9, true, "From");
            PdfText(sb, 450, hy, 9, true, "To");
            PdfLine(sb, 40, hy - 4, 555, hy - 4);
        };
        double yy = 760;
        header(cur, yy); yy -= 16;

        int sr = 0;
        HashSet<string> done = new HashSet<string>();
        foreach (string[] rw in rows)
        {
            if (!done.Add(rw[0])) continue;   // one line per student
            if (yy < 50)
            {
                PdfText(cur, 40, 30, 8, false, "Page " + (pages.Count + 1));
                pages.Add(cur.ToString());
                cur = new StringBuilder();
                yy = 800;
                header(cur, yy); yy -= 16;
            }
            sr++;
            PdfText(cur, 40, yy, 8, false, sr.ToString());
            PdfText(cur, 68, yy, 8, false, PdfCut(rw[0], 14));
            PdfText(cur, 140, yy, 8, false, PdfCut(rw[1], 40));
            PdfText(cur, 340, yy, 8, false, PdfCut(srcT, 22));
            PdfText(cur, 450, yy, 8, false, PdfCut(dstT, 22));
            yy -= 13;
        }
        PdfText(cur, 40, 30, 8, false, "Page " + (pages.Count + 1));
        pages.Add(cur.ToString());
        return BuildPdf(pages);
    }

    // ?bulkpdf=<id> : streams the PDF kept in the session by HqBulkMove (once), as a download
    private bool SendBulkPdf(string id)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(id ?? "", @"^[0-9a-f]{32}$")) return false;
        byte[] bytes = Session["HqBulkPdf_" + id] as byte[];
        string name = Session["HqBulkPdfName_" + id] as string;
        if (bytes == null) return false;
        Session.Remove("HqBulkPdf_" + id);
        Session.Remove("HqBulkPdfName_" + id);
        if (string.IsNullOrEmpty(name)) name = "Bulk_Change.pdf";

        Response.Clear();
        Response.ClearHeaders();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", "attachment; filename=\"" + name + "\"");
        Response.BinaryWrite(bytes);
        Response.End();   // ends the request here: nothing else is added to the PDF
        return true;
    }

    // ---------------- AJAX page methods ----------------
    public class HqCcItem { public int NotifId; public bool Ok; public string Msg; public string From; public string To; }
    // one level of a venue / city: K = level key (O, A14, A510, B, C), Cap = capacity, Left = seats left (can be 0 or less = no capacity left)
    public class HqCcLvl { public string K; public int Cap; public int Left; }
    // one venue of a city: I = venue row id, C = venue code, N = venue name, L = the levels it holds with seats left
    public class HqCcVen { public string I; public string C; public string N; public List<HqCcLvl> L = new List<HqCcLvl>(); }
    // one city of the drop down: C = city code, N = city name, R = RC name, K = levels the city holds ('A510|B'),
    // V = its venues (with seats left per level), S = seats left of the whole city per level
    public class HqCcCity { public string C; public string N; public string R; public string K; public List<HqCcVen> V = new List<HqCcVen>(); public List<HqCcLvl> S = new List<HqCcLvl>(); }
    public class HqCcReply
    {
        public bool Ok; public string Msg; public string Html;
        public string Sent; public string Error;
        public int Pending; public int Done;
        public HqCcItem[] Items = new HqCcItem[0];
        public HqCcCity[] Cities = new HqCcCity[0];
    }

    private static HqCcReply HqCcFail(string msg)
    {
        HqCcReply r = new HqCcReply(); r.Ok = false; r.Msg = msg; return r;
    }

    private static string CcS(object o)
    {
        return (o == null || o == DBNull.Value) ? "" : Convert.ToString(o);
    }

    private static int CcI(object o)
    {
        int v; return (o == null || o == DBNull.Value || !int.TryParse(Convert.ToString(o), out v)) ? 0 : v;
    }

    // login + page token + the user must be an HQ user (not a Regional Center user)
    private static bool HqCcCtx(string tok, out int userId, out string byName, out string err)
    {
        userId = 0; byName = ""; err = "";
        System.Web.HttpContext ctx = System.Web.HttpContext.Current;
        if (ctx == null || ctx.Session == null || ctx.Session["UserID"] == null)
        {
            err = "Your session has expired. Please log in again."; return false;
        }
        string expect = ctx.Session["HqCcTok"] as string;
        if (string.IsNullOrEmpty(expect) || !string.Equals(expect, tok, StringComparison.Ordinal))
        {
            err = "This page is out of date. Please reload the page."; return false;
        }
        int.TryParse(Convert.ToString(ctx.Session["UserID"]), out userId);
        if (userId <= 0) { err = "Your session has expired. Please log in again."; return false; }

        // the View right was checked in Page_Load (it is stored in the session when the page builds the token)
        if (!(ctx.Session["HqCcRightOk"] is bool) || !(bool)ctx.Session["HqCcRightOk"]) { err = "You do not have rights to use this page."; return false; }

        using (SqlConnection conn = new SqlConnection(ReportConnStr()))
        using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 USER_TYPE FROM urm_user_master WHERE user_no = @u", conn))
        {
            cmd.Parameters.AddWithValue("@u", userId);
            conn.Open();
            object t = cmd.ExecuteScalar();
            if (t != null && t != DBNull.Value && Convert.ToString(t) == "5")   // USER_TYPE 5 = Regional Center user
            {
                err = "Only HQ can change the city of a student."; return false;
            }
        }
        string un = Convert.ToString(ctx.Session["UserName"]);
        byName = (string.IsNullOrEmpty(un) ? "HQ user" : un) + " (HQ User " + userId + ")";
        return true;
    }

    private static string CcH(string s) { return HttpUtility.HtmlEncode(s ?? ""); }

    // the students of one Regional Center (pending + already moved) as the same kind of report the RC sees
    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqCcReply HqCcList(string tok, int rcId)
    {
        int uid; string by, err;
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) return HqCcFail(err);
            if (rcId <= 0) return HqCcFail("Regional Center not found.");

            int pending = 0, done = 0;
            DataTable head = new DataTable(), rows = new DataTable();
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_HQ_FreezeCase_List", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.AddWithValue("@Rc_ID", rcId);
                cmd.Parameters.Add("@Exam_Month", SqlDbType.Int).Value = DBNull.Value;   // NULL = the cycle enabled by HQ
                cmd.Parameters.Add("@Exam_Year", SqlDbType.Int).Value = DBNull.Value;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    // DataTable.Load moves the reader on to the next result set by itself
                    head.Load(r);
                    if (!r.IsClosed) rows.Load(r);
                }
            }
            if (head.Rows.Count > 0) { pending = CcI(head.Rows[0]["Pending_Count"]); done = CcI(head.Rows[0]["Moved_Count"]); }

            StringBuilder sb = new StringBuilder();
            sb.Append("<div style='margin:2px 0 8px;'>These students are enrolled for a level that is <b>not held in any city of this Regional Center</b>. " +
                      "The Regional Center sent them to HQ. <b>Case 1</b>: destination is fixed to the 2nd choice. <b>Case 2</b>: pick from the listed cities. <b>Case 3</b>: pick from the 2nd choice cities of this exam. Click <b>Choose city</b>, look at the venues and the <b>seats left</b> shown under every city, pick the city and press the green <b>Move</b> button: " +
                      "city choice 1 of the student is changed. The red <b>Revert</b> button brings him back to his original city. " +
                      "Only venues that hold a level of the student are shown. <span style='color:#1b5e20;font-weight:bold;'>Green</span> = seats available, " +
                      "<span style='color:#b71c1c;font-weight:bold;'>red</span> = less than 5 seats or no capacity left. HQ may still send a student to any city.</div>");
            sb.Append("<div class='cc-tool'><span>Search: <input type='text' id='hqSearch' onkeyup='hqCcFilter();' placeholder='reg. no / name / city' style='width:200px;padding:3px;' /></span>");
            sb.Append("<span>Pending to move: <b id='hqCntP' style='color:#b71c1c;'>" + pending + "</b> &nbsp; Moved: <b id='hqCntD' style='color:#1b5e20;'>" + done + "</b></span>");
            sb.Append("<span id='hqNote' style='font-weight:bold;'></span></div>");

            if (rows.Rows.Count == 0)
            {
                sb.Append("<div style='margin:14px 0;'>No student of this Regional Center is waiting for a city change.</div>");
            }
            else
            {
                sb.Append("<div class='cc-wrap'><table class='cc-tbl'><thead><tr>");
                sb.Append("<th style='width:26px;text-align:center;'><input type='checkbox' title='Select all' onclick=\"hqCcSelAll(this.checked);\" /></th>");
                sb.Append("<th>Case</th><th>Reg. No.</th><th>Student name / email / phone</th><th>First choice (current city)</th><th>2nd choice</th>");
                sb.Append("<th>Level exam enrolled for</th><th>Not held in his RC</th><th>Held in (other cities)</th><th>Status</th><th>Move to city (RC) &amp; action</th>");
                sb.Append("</tr></thead><tbody>");
                foreach (DataRow r in rows.Rows)
                {
                    int id = CcI(r["Notif_ID"]);
                    string st = CcS(r["Status"]);
                    bool isDone = st == "HQ_MOVED";
                    string fromCode = CcS(r["From_City_Code"]).Trim();
                    string fromText = CcS(r["From_City_Name"]) + " (" + fromCode + ")";
                    string c2Code = CcS(r["Cntr_Cd2_Code"]).Trim();
                    string c2Text = c2Code.Length == 0 ? "not given" : (CcS(r["Cntr_Cd2_Name"]).Length > 0 ? CcS(r["Cntr_Cd2_Name"]) + " " : "") + "(" + c2Code + ")";
                    string need = CcS(r["Need_Keys"]);
                    string toText = CcS(r["To_City_Name"]) + " (" + CcS(r["To_City_Code"]).Trim() + ")" +
                                    (CcS(r["To_Rc_Name"]).Length > 0 ? " - RC " + CcS(r["To_Rc_Name"]) : "");
                    string statusText = isDone ? "Moved to " + toText : "Pending";
                    string search = (CcS(r["Reg_No"]) + " " + CcS(r["Cand_Name"]) + " " + fromText + " " + CcS(r["Level_Names"])).ToLowerInvariant();

                    sb.Append("<tr class='hqrow" + (isDone ? " hqdone" : "") + "' id='hqR_" + id + "' data-done='" + (isDone ? "1" : "0") + "' data-need='" +
                              HttpUtility.HtmlAttributeEncode(need) + "' data-from='" + HttpUtility.HtmlAttributeEncode(fromCode) +
                              "' data-s='" + HttpUtility.HtmlAttributeEncode(search) + "'>");
                    sb.Append("<td style='text-align:center;'><input type='checkbox' class='hqcb' id='hqCb_" + id + "' value='" + id + "'" + (isDone ? " disabled='disabled'" : "") + " /></td>");
                    int caseNo = CcI(r["Case_No"]);
                    bool fixedDest = caseNo == 1 && !isDone;
                    sb.Append("<td>" + Math.Min(caseNo, 3) + "</td><td><b>" + CcH(CcS(r["Reg_No"])) + "</b></td><td>" + CcH(CcS(r["Cand_Name"])) +
                              "<br /><small>" + CcH(CcS(r["Email"])) + "<br />" + CcH(CcS(r["Phone"])) + "</small></td>");
                    sb.Append("<td>" + CcH(fromText) + "</td><td>" + CcH(c2Text) + "</td>");
                    sb.Append("<td>" + CcH(CcS(r["Level_Names"])) + "</td>");
                    sb.Append("<td style='color:#b71c1c;font-weight:bold;'>" + CcH(CcS(r["Missing_Names"])) + "</td>");
                    sb.Append("<td id='hqH_" + id + "' style='font-size:12px;'></td>");
                    sb.Append("<td id='hqS_" + id + "' style='" + (isDone ? "color:#1b5e20;font-weight:bold;" : "") + "'>" + CcH(statusText) + "</td>");
                    sb.Append("<td style='white-space:nowrap;'>");
                    // custom drop down (city + venues + seats left). hqSel_<id> is a hidden field that holds the chosen city code.
                    sb.Append("<input type='hidden' id='hqSel_" + id + "' value='" + (fixedDest ? HttpUtility.HtmlAttributeEncode(c2Code) : "") + "' data-h='' />");
                    sb.Append("<button type='button' class='ccd-btn' id='hqDB_" + id + "' data-need='" + HttpUtility.HtmlAttributeEncode(need) + "' data-from='" + HttpUtility.HtmlAttributeEncode(fromCode) +
                              "' data-allow='" + HttpUtility.HtmlAttributeEncode(CcS(r["Allowed_Cities"])) + "'" + (isDone || fixedDest ? " disabled='disabled'" : "") + " onclick=\"hqCcDd(" + id + ");\">" +
                              (isDone ? CcH(toText) : fixedDest ? CcH(c2Text) + " (fixed)" : "-- Choose city --") + "</button> ");
                    sb.Append("<button type='button' class='shbtn shmove' id='hqM_" + id + "' data-st='" + (isDone ? "D" : "P") + "'" + (isDone ? " disabled='disabled'" : "") +
                              " onclick=\"hqCcMove(" + id + ");\">" + (isDone ? "Moved" : "Move") + "</button> ");
                    sb.Append("<button type='button' class='shbtn shrev' id='hqV_" + id + "' style='display:" + (isDone ? "inline-block" : "none") +
                              ";' onclick=\"hqCcRevert(" + id + ");\">Revert</button>");
                    sb.Append("</td></tr>");
                }
                sb.Append("</tbody></table></div>");
                sb.Append("<div class='cc-bar'><button type='button' class='shbtn shmove' style='padding:5px 16px;' onclick=\"hqCcMoveSel();\">Move ticked students to the selected cities</button>");
                sb.Append("<span>Choose a city in each row (the row gets ticked), then press Move beside it - or move all ticked rows together.</span></div>");
                if (rows.Rows.Count >= 1000)
                    sb.Append("<div style='margin-top:6px;color:#7a1f1f;'>Only the first 1000 students are shown.</div>");
            }

            HqCcReply rep = new HqCcReply();
            rep.Ok = true; rep.Html = sb.ToString(); rep.Pending = pending; rep.Done = done;   // the cities come from HqCcCities (own call)
            return rep;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqCcList: " + ex);
            string m = (ex is SqlException && ex.Message != null && ex.Message.IndexOf("e_fm", StringComparison.OrdinalIgnoreCase) >= 0) ? ex.Message : "Could not read the City Change Request list right now. Please try again.";
            return HqCcFail(m);
        }
    }

    // the drop down: ALL cities with their venues and the seats left (usp_HQ_CityChange_CityVenueDropdown).
    // Called when the popup opens and again after every Move / Revert, so the seats left go down as students are moved in.
    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqCcReply HqCcCities(string tok)
    {
        int uid; string by, err;
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) return HqCcFail(err);
            DataTable tCity = new DataTable(), tVen = new DataTable(), tLvl = new DataTable();
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_HQ_CityChange_CityVenueDropdown", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 300;
                cmd.Parameters.Add("@Exam_Month", SqlDbType.Int).Value = DBNull.Value;   // NULL = the cycle enabled by HQ
                cmd.Parameters.Add("@Exam_Year", SqlDbType.Int).Value = DBNull.Value;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    tCity.Load(r);                       // 1 cities
                    if (!r.IsClosed) tVen.Load(r);       // 2 venue x level
                    if (!r.IsClosed) tLvl.Load(r);       // 3 city x level
                }
            }
            Dictionary<string, HqCcCity> map = new Dictionary<string, HqCcCity>(StringComparer.OrdinalIgnoreCase);
            List<HqCcCity> list = new List<HqCcCity>();
            foreach (DataRow cr in tCity.Rows)
            {
                HqCcCity c = new HqCcCity();
                c.C = CcS(cr["City_Code"]).Trim(); c.N = CcS(cr["City_Name"]); c.R = CcS(cr["Rc_Name"]); c.K = CcS(cr["Level_Keys"]);
                if (c.C.Length == 0 || map.ContainsKey(c.C)) continue;
                map[c.C] = c; list.Add(c);
            }
            Dictionary<string, HqCcVen> vmap = new Dictionary<string, HqCcVen>();
            foreach (DataRow vr in tVen.Rows)
            {
                HqCcCity c; if (!map.TryGetValue(CcS(vr["City_Code"]).Trim(), out c)) continue;
                string vid = CcS(vr["Venue_Row_ID"]); string key = c.C + "|" + vid;
                HqCcVen v; if (!vmap.TryGetValue(key, out v)) { v = new HqCcVen(); v.I = vid; v.C = CcS(vr["Venue_Code"]); v.N = CcS(vr["Venue_Name"]); vmap[key] = v; c.V.Add(v); }
                HqCcLvl l = new HqCcLvl(); l.K = CcS(vr["Level_Key"]); l.Cap = CcI(vr["Capacity"]); l.Left = CcI(vr["Seats_Left"]);
                v.L.Add(l);
            }
            foreach (DataRow lr in tLvl.Rows)
            {
                HqCcCity c; if (!map.TryGetValue(CcS(lr["City_Code"]).Trim(), out c)) continue;
                HqCcLvl l = new HqCcLvl(); l.K = CcS(lr["Level_Key"]); l.Cap = CcI(lr["Total_Capacity"]); l.Left = CcI(lr["Seats_Left"]);
                c.S.Add(l);
            }
            HqCcReply rep = new HqCcReply(); rep.Ok = true; rep.Cities = list.ToArray();
            return rep;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqCcCities: " + ex);
            return HqCcFail("Could not read the cities and the seats left right now. Please press Refresh.");
        }
    }

    public class HqLogReply { public bool Ok; public string Msg; public List<string[]> Rows = new List<string[]>(); }

    // previous Bulk City Change entries of OABC_History, newest first
    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqLogReply HqBulkLog(string tok)
    {
        int uid; string by, err;
        HqLogReply rep = new HqLogReply();
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) { rep.Msg = err; return rep; }
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            using (SqlCommand cmd = new SqlCommand(
                // old entries ("Bulk city change: 1 student(s), ...") are reworded here; the stored row is not changed
                "SELECT TOP 5000 CONVERT(VARCHAR(19), h.Created_On, 120), h.Edit_User_Name, ISNULL(f.Name, h.Old_Value), ISNULL(d.Name, h.New_Value), " +
                "CASE WHEN h.Remarks LIKE 'Bulk city change: % student(s)%' THEN CONCAT(" +
                "  SUBSTRING(h.Remarks, 19, CHARINDEX(' student(s)', h.Remarks) - 19), ' student(s) moved from ', ISNULL(f.Name, h.Old_Value), " +
                "  ' to ', ISNULL(d.Name, h.New_Value), ' by ', h.Edit_User_Name, '.') ELSE h.Remarks END " +
                "FROM OABC_History h " +
                "OUTER APPLY (SELECT TOP 1 e.Name FROM Exam_Center e WHERE e.Code = h.Old_Value AND e.Course_Category_ID = 1) f " +
                "OUTER APPLY (SELECT TOP 1 e.Name FROM Exam_Center e WHERE e.Code = h.New_Value AND e.Course_Category_ID = 1) d " +
                "WHERE h.Action_Type = 'BULK_CITY_CHANGE' ORDER BY h.Created_On DESC", conn))
            {
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        string[] row = new string[r.FieldCount];
                        for (int i = 0; i < row.Length; i++) row[i] = Convert.ToString(r.GetValue(i));
                        rep.Rows.Add(row);
                    }
            }
            rep.Ok = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqBulkLog: " + ex);
            rep.Msg = "Could not read the logs right now. Please try again.";
        }
        return rep;
    }

    // every send / move / revert of Pending Freeze Cases, newest first
    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqLogReply HqMoveLog(string tok)
    {
        int uid; string by, err;
        HqLogReply rep = new HqLogReply();
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) { rep.Msg = err; return rep; }
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TOP 5000 CONVERT(VARCHAR(19), g.Done_On, 120), g.Action, g.Done_By_Name, ISNULL(c.Done_By_Name, ''), " +
                "CONCAT(g.Exam_Month, '/', g.Exam_Year), CASE WHEN g.Case_No > 3 THEN 3 ELSE g.Case_No END, g.Reg_No, g.Cand_Name, g.Phone, g.Email, g.Level_Names, " +
                "CONCAT(g.From_City_Name, ' (', g.From_City_Code, ')'), CASE WHEN g.To_City_Code IS NULL THEN '' ELSE CONCAT(g.To_City_Name, ' (', g.To_City_Code, ')') END " +
                "FROM dbo.RC_HQ_Move_Log g " +
                "OUTER APPLY (SELECT TOP 1 s.Done_By_Name FROM dbo.RC_HQ_Move_Log s WHERE s.Notif_ID = g.Notif_ID AND s.Action = 'SENT_TO_HQ' ORDER BY s.Log_ID DESC) c " +
                "ORDER BY g.Log_ID DESC", conn))
            {
                cmd.CommandTimeout = 120;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        string[] row = new string[r.FieldCount];
                        for (int i = 0; i < row.Length; i++) row[i] = Convert.ToString(r.GetValue(i));
                        rep.Rows.Add(row);
                    }
            }
            rep.Ok = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqMoveLog: " + ex);
            rep.Msg = "Could not read the log right now. Please try again.";
        }
        return rep;
    }

    // green Move (one student) or Move ticked (many): "NotifID~CityCode,..."
    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqCcReply HqCcMove(string tok, string moves)
    {
        int uid; string by, err;
        string sent = "";
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) return HqCcFail(err);
            moves = (moves ?? "").Trim();
            if (moves.Length == 0 || moves.Length > 40000 || !System.Text.RegularExpressions.Regex.IsMatch(moves, @"^[0-9A-Za-z~,_\-]+$"))
                return HqCcFail("No student was selected. Nothing was changed.");

            sent = "@Moves = '" + moves + "'";
            List<HqCcItem> items = new List<HqCcItem>();
            string globalMsg = null;
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_HQ_FreezeCase_Move", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 300;
                cmd.Parameters.Add("@Exam_Month", SqlDbType.Int).Value = DBNull.Value;   // NULL = the cycle enabled by HQ
                cmd.Parameters.Add("@Exam_Year", SqlDbType.Int).Value = DBNull.Value;
                cmd.Parameters.AddWithValue("@Moves", moves);
                cmd.Parameters.AddWithValue("@By_User_ID", uid);
                cmd.Parameters.AddWithValue("@By_User_Name", by);
                SqlParameter pm = cmd.Parameters.Add("@Students_Moved", SqlDbType.Int); pm.Direction = ParameterDirection.Output;
                SqlParameter pr = cmd.Parameters.Add("@Result_Msg", SqlDbType.NVarChar, 400); pr.Direction = ParameterDirection.Output;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        HqCcItem it = new HqCcItem();
                        it.NotifId = CcI(r["Notif_ID"]);
                        it.Ok = Convert.ToBoolean(r["Is_Ok"]);
                        it.Msg = CcS(r["Msg"]); it.From = CcS(r["From_City"]); it.To = CcS(r["To_City"]);
                        if (it.NotifId > 0) items.Add(it);
                    }
                }
                if (pr.Value != DBNull.Value) globalMsg = Convert.ToString(pr.Value);
            }
            HqCcReply rep = new HqCcReply();
            rep.Items = items.ToArray();
            rep.Ok = items.Count > 0;
            rep.Msg = globalMsg;
            rep.Sent = sent;
            return rep;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqCcMove: " + ex);
            string detail = ex.GetType().Name + ": " + ex.Message;
            SqlException sx = ex as SqlException;
            if (sx != null)
            {
                detail = "";
                foreach (SqlError se in sx.Errors)
                    detail += "SQL error " + se.Number + ", procedure " + se.Procedure +
                              ", line " + se.LineNumber + ": " + se.Message + "\n";
            }
            HqCcReply fail = HqCcFail("Could not move the students right now.");
            fail.Error = detail;
            fail.Sent = sent;
            return fail;
        }
    }

    // red Revert
    [System.Web.Services.WebMethod(EnableSession = true)]
    public static HqCcReply HqCcRevert(string tok, int notifId)
    {
        int uid; string by, err;
        try
        {
            if (!HqCcCtx(tok, out uid, out by, out err)) return HqCcFail(err);
            if (notifId <= 0) return HqCcFail("No student was selected.");
            string msg; bool ok;
            using (SqlConnection conn = new SqlConnection(ReportConnStr()))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_HQ_FreezeCase_Revert", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.Add("@Exam_Month", SqlDbType.Int).Value = DBNull.Value;
                cmd.Parameters.Add("@Exam_Year", SqlDbType.Int).Value = DBNull.Value;
                cmd.Parameters.AddWithValue("@Notif_ID", notifId);
                cmd.Parameters.AddWithValue("@By_User_ID", uid);
                cmd.Parameters.AddWithValue("@By_User_Name", by);
                SqlParameter pm = cmd.Parameters.Add("@Result_Msg", SqlDbType.NVarChar, 400); pm.Direction = ParameterDirection.Output;
                SqlParameter pk = cmd.Parameters.Add("@Is_Ok", SqlDbType.Bit); pk.Direction = ParameterDirection.Output;
                conn.Open();
                cmd.ExecuteNonQuery();
                msg = pm.Value == DBNull.Value ? "" : Convert.ToString(pm.Value);
                ok = pk.Value != DBNull.Value && Convert.ToBoolean(pk.Value);
            }
            HqCcReply rep = new HqCcReply(); rep.Ok = ok; rep.Msg = msg;
            HqCcItem it = new HqCcItem(); it.NotifId = notifId; it.Ok = ok; it.Msg = msg;
            rep.Items = new HqCcItem[] { it };
            return rep;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqCcRevert: " + ex);
            return HqCcFail("Could not revert right now. Please try again.");
        }
    }

    // ============================================================
    // HELPERS
    // ============================================================

    private DataTable Query(string sql, params SqlParameter[] param)
    {
        return DbUtility.GetDataTable(
            sql,
            new EConnect.Connections.SqlCon(),
            param,
            CommandType.Text,
            false
        );
    }

    private void Execute(string sql, params SqlParameter[] param)
    {
        DbUtility.ExecuteNonQuery(
            sql,
            new EConnect.Connections.SqlCon(),
            param,
            CommandType.Text,
            false
        );
    }

    // Who is logged in. CHECK these two Session key names match your login code.
    private int CurrentUserId()
    {
        //int id;
        //object o = Session["UserID"];
        //if (o != null && int.TryParse(Convert.ToString(o), out id)) return id;
        return loginUserNo;
    }

    private string CurrentUserName()
    {
        object o = Session["UserName"];
        return (o == null || Convert.ToString(o).Length == 0) ? "HO user" : Convert.ToString(o);
    }

    private static object ZeroToNull(int value)
    {
        if (value == 0) return DBNull.Value;
        return value;
    }

    private static string Txt(object o)
    {
        return (o == null || o == DBNull.Value) ? "" : Convert.ToString(o);
    }

    private static string LevelText(string level, bool finalized)
    {
        return (level.Length == 0 ? "-" : level) + (finalized ? " / Finalized" : "");
    }

    // Is_Finalized as a number: 3 = consent accepted, -3 = consent rejected, 4 = finalized (tick), 1 = PDF uploaded by ES,
    // 0 = RC added the venue (NULL is read as 0).
    // Works for an INT column and for an old BIT column (true -> 1).
    private static int FinalizedValue(DataRow r)
    {
        if (r == null || !r.Table.Columns.Contains("Is_Finalized") || r["Is_Finalized"] == DBNull.Value) return 0;
        try { return Convert.ToInt32(r["Is_Finalized"]); }
        catch { return 0; }
    }

    private static string ConsentText(int isFinalized)
    {
        if (isFinalized == 3) return "Accepted (3)";
        if (isFinalized == -3) return "Rejected (-3)";
        if (isFinalized == 4) return "Finalized (4)";
        if (isFinalized == 1) return "Consent PDF uploaded (1)";
        return "Not uploaded (0)";
    }

    private string PeriodText()
    {
        return new DateTime(2000, LoadedMonth, 1).ToString("MMMM") + " " + LoadedYear;
    }

    private void ShowMessage(string text, string kind)   // kind: error | success | info
    {
        pnlMsg.Visible = true;
        pnlMsg.CssClass = "oabc-alert " + kind;
        lblMsg.Text = Server.HtmlEncode(text);
    }

    // Step 1 (Regional center) > Step 2 (City = exam center) > Step 3 (Venues)
    private string BuildFlow()
    {
        bool rc = _crumbRC.Length > 0;
        bool center = rc && _crumbCenter.Length > 0;

        string s1 = rc ? "done" : "active";
        string s2 = !rc ? "" : (center ? "done" : "active");
        string s3 = center ? "active" : "";

        StringBuilder sb = new StringBuilder();
        sb.Append("<div class=\"flow\">");
        sb.Append(Step(1, "Regional center" + (rc ? ": " + _crumbRC : ""), s1));
        sb.Append("<span class=\"arrow\">&rarr;</span>");
        sb.Append(Step(2, "City" + (center ? ": " + _crumbCenter : ""), s2));
        sb.Append("<span class=\"arrow\">&rarr;</span>");
        sb.Append(Step(3, "Venues", s3));
        sb.Append("</div>");
        return sb.ToString();
    }

    private string Step(int number, string text, string state)
    {
        return "<span class=\"step " + state + "\"><b>" + number + "</b>" + HttpUtility.HtmlEncode(text) + "</span>";
    }

    // ---- used from the .aspx data-binding expressions ----

    protected static string CenterTags(object isEnabled, object totalVenues)
    {
        string html = "";
        if (!Convert.ToBoolean(isEnabled)) html += "<em class=\"tag\">Disabled</em>";
        if (Convert.ToInt32(totalVenues) == 0) html += "<em class=\"tag\">No venues</em>";
        return html;
    }

    // Only these Exam_Venues columns are shown on the page, in this exact order.
    // The Priority column is added separately. (Exam_Venues.ID is still used internally, just not shown.)
    private static readonly string[] VisibleVenueColumns = new string[]
    {
        "Venue_code",
        "ES_Name",
        "ES_Phone",
        "ES_Mail",
        "Venue_Name",
        "District_Name",
        "Tent_Capacity",
        "Final_Capacity",
        "Address"
    };

    // Small style block for the Consent PDF / Consent decision columns (written once with each venue table).
    private const string ConsentStyle =
        "<style type=\"text/css\">" +
        ".cx-cell{white-space:nowrap}" +
        ".cx-btn{display:inline-block;margin:1px 2px;padding:3px 9px;border:1px solid transparent;border-radius:4px;font-size:11.5px;font-weight:bold;line-height:1.2;color:#fff;cursor:pointer;white-space:nowrap}" +
        ".cx-btn:hover{filter:brightness(1.1)}" +
        ".cx-btn[disabled]{opacity:.45;cursor:default;filter:none}" +
        ".cx-view{background:#2a5d86;border-color:#1f4d75}" +
        ".cx-down{background:#5b6f82;border-color:#44566a}" +
        ".cx-accept{background:#2e7d32;border-color:#1e6a24}" +
        ".cx-reject{background:#b3261e;border-color:#8f1d16}" +
        ".cx-badge{display:inline-block;margin:0 4px 3px 0;padding:2px 8px;border-radius:10px;font-size:11px;font-weight:bold}" +
        ".cx-ok{background:#e3f4e4;color:#1e6a24;border:1px solid #9fd3a3}" +
        ".cx-no{background:#fbe3e1;color:#8f1d16;border:1px solid #e3a29c}" +
        ".cx-wait{background:#fff4d6;color:#8a6200;border:1px solid #ecd28b}" +
        ".cx-na{color:#8a96a3;font-size:11.5px}" +
        "</style>";

    // Pref_Id "HKEKD07" (city code HKEKD) -> 7.
    // Empty, or not starting with the city code (e.g. an old numeric pref id) -> int.MaxValue = "no priority yet".
    private static int ParsePriority(string prefId, string cityCode)
    {
        if (string.IsNullOrEmpty(prefId) || string.IsNullOrEmpty(cityCode)) return int.MaxValue;
        string p = prefId.Trim();
        if (!p.StartsWith(cityCode, StringComparison.OrdinalIgnoreCase)) return int.MaxValue;
        int n;
        return int.TryParse(p.Substring(cityCode.Length), out n) ? n : int.MaxValue;
    }

    private static object ColOrNull(DataRow r, string name)
    {
        return r.Table.Columns.Contains(name) ? r[name] : null;
    }

    // Levels the RC selected (Exam_Venues.RC_Allowed_Level). "A" = both A parts, "A14" = only A (1-4), "A510" = only A (5-10).
    private static string RcLevelBadges(string value)
    {
        string v = (value ?? "").Trim().ToUpperInvariant();
        if (v.Length == 0) return "<span class=\"cx-na\">&ndash;</span>";

        bool a14 = v.IndexOf("A14", StringComparison.Ordinal) >= 0;
        bool a510 = v.IndexOf("A510", StringComparison.Ordinal) >= 0;
        bool aBoth = v.IndexOf("A", StringComparison.Ordinal) >= 0 && !a14 && !a510;

        StringBuilder sb = new StringBuilder();
        if (v.IndexOf("O", StringComparison.Ordinal) >= 0) sb.Append(RcLv("O"));
        if (aBoth || a14) sb.Append(RcLv("A (1-4)"));
        if (aBoth || a510) sb.Append(RcLv("A (5-10)"));
        if (v.IndexOf("B", StringComparison.Ordinal) >= 0) sb.Append(RcLv("B"));
        if (v.IndexOf("C", StringComparison.Ordinal) >= 0) sb.Append(RcLv("C"));
        if (v.IndexOf("T", StringComparison.Ordinal) >= 0) sb.Append(RcLv("CHMT-O"));
        return sb.Length == 0 ? "<span class=\"cx-na\">&ndash;</span>" : sb.ToString();
    }

    private static string RcLv(string text)
    {
        return "<span style=\"display:inline-block;margin:1px 2px;padding:1px 8px;border-radius:10px;font-size:11px;font-weight:bold;" +
               "background:#e6eef6;color:#1f4d75;border:1px solid #b7cbe0;white-space:nowrap;\">" + HttpUtility.HtmlEncode(text) + "</span>";
    }

    private static string BuildVenueTable(DataTable dt, DataTable log, DataTable who, int centerId, string centerCode, bool readOnly, bool priMode)
    {
        if (dt == null || dt.Columns.Count == 0) return "";

        // upload log rows by Exam_Venues.ID (last upload: when + who)
        Dictionary<int, DataRow> logBy = new Dictionary<int, DataRow>();
        if (log != null)
            foreach (DataRow lr in log.Rows) logBy[Convert.ToInt32(lr["Venue_Row_ID"])] = lr;

        // fallback "by" (ES / RC + name) from Venue_ES_Acceptance, by Exam_Venues.ID
        Dictionary<int, DataRow> whoBy = new Dictionary<int, DataRow>();
        if (who != null)
            foreach (DataRow wr in who.Rows) whoBy[Convert.ToInt32(wr["Venue_Row_ID"])] = wr;

        List<DataColumn> cols = new List<DataColumn>();
        string activeColumn = null;

        foreach (string n in VisibleVenueColumns)
        {
            if (!dt.Columns.Contains(n)) continue;

            if (activeColumn == null &&
                (string.Equals(n, "RC_IsActive", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(n, "Is_Enabled", StringComparison.OrdinalIgnoreCase)))
            {
                activeColumn = n;
            }

            cols.Add(dt.Columns[n]);
        }

        bool hasLevelCol = dt.Columns.Contains("Finalized_Level");
        bool hasFinalizedCol = dt.Columns.Contains("Is_Finalized");
        bool hasPrefCol = dt.Columns.Contains("Pref_Id");

        // Order venues by saved priority (lowest first); no priority yet -> last, then by row ID.
        List<DataRow> sorted = new List<DataRow>();
        foreach (DataRow dr in dt.Rows) sorted.Add(dr);
        sorted.Sort(delegate (DataRow a, DataRow b)
        {
            int pa = hasPrefCol ? ParsePriority(Txt(a["Pref_Id"]), centerCode) : int.MaxValue;
            int pb = hasPrefCol ? ParsePriority(Txt(b["Pref_Id"]), centerCode) : int.MaxValue;
            if (pa != pb) return pa.CompareTo(pb);
            return Convert.ToInt32(a["ID"]).CompareTo(Convert.ToInt32(b["ID"]));
        });

        StringBuilder sb = new StringBuilder();
        sb.Append(ConsentStyle);
        sb.Append("<div class=\"tbl-scroll\"><table class=\"venue-table" + (priMode ? " pri-table" : "") + "\"><tr><th class=\"c-num\">#</th><th class=\"c-pri\">Priority</th>");
        foreach (DataColumn c in cols)
            sb.Append("<th class=\"c-" + c.ColumnName.ToLowerInvariant() + "\">" + HttpUtility.HtmlEncode(FriendlyHead(c.ColumnName)) + "</th>");
        sb.Append("<th>Levels allowed by RC</th><th class=\"c-fin\">Finalized</th><th>Last Upload</th><th>Consent PDF</th><th>Consent decision</th>");
        sb.Append("</tr>");

        int rowNum = 0;
        foreach (DataRow r in sorted)
        {
            rowNum++;
            bool active = true;   // always true now (query filters it), kept as a safety net
            if (activeColumn != null && r[activeColumn] != DBNull.Value)
                active = Convert.ToBoolean(r[activeColumn]);

            // The row's own database ID - this is what ties every tick to the right venue row
            int venueId = Convert.ToInt32(r["ID"]);

            // Saved level of the venue (kept as it is; only used for the hidden "orig_" snapshot)
            string existingLevel = (hasLevelCol && r["Finalized_Level"] != DBNull.Value) ? Convert.ToString(r["Finalized_Level"]) : "";

            // Is_Finalized: 0/NULL = RC added, 1 = ES uploaded PDF, 2 = RC sent to HQ,
            // 3 = consent accepted, -3 = consent rejected, 4 = finalized by the tick box.
            // The tick shows "finalized" for 4 and 3 only; 1 (just uploaded) and -3 (rejected) are not ticked.
            int finValue = hasFinalizedCol ? FinalizedValue(r) : 0;
            bool existingFinalized = finValue == 4;
            string existingPref = hasPrefCol ? Txt(r["Pref_Id"]).Trim() : "";

            // data-orig = the position the row had when the page loaded (used by the drag & drop colours).
            // drag-row / draggable only exist while "Set Priority" is switched on for this city.
            string trClass = ((priMode ? "drag-row" : "") + (active ? "" : " inactive-row")).Trim();
            sb.Append("<tr" + (trClass.Length > 0 ? " class=\"" + trClass + "\"" : "") +
                      (priMode ? " data-orig=\"" + rowNum + "\" draggable=\"true\"" : "") + ">");
            sb.Append("<td class=\"rownum c-num\">" + rowNum + "</td>");

            // Priority cell. Normal view: saved priority (01, 02 ...) or a dash if none saved yet.
            // Set Priority mode: handle + live position + hidden new value.
            int savedPri = hasPrefCol ? ParsePriority(existingPref, centerCode) : int.MaxValue;
            sb.Append("<td class=\"pri-cell c-pri\">");
            if (!readOnly)
            {
                // always posted, so a Save of levels alone never touches Pref_Id
                sb.Append("<input type=\"hidden\" name=\"origPref_" + venueId + "\" value=\"" +
                          HttpUtility.HtmlEncode(existingPref) + "\" />");
            }
            if (priMode)
            {
                sb.Append("<span class=\"drag-handle\" title=\"Drag to change priority\">&#9776;</span> ");
                sb.Append("<input type=\"hidden\" class=\"pri-new\" name=\"prefNew_" + venueId + "\" value=\"" + rowNum + "\" />");
                sb.Append("<b class=\"pri-num\">" + rowNum.ToString("00") + "</b>");
            }
            else
            {
                sb.Append("<b class=\"pri-num\">" + (savedPri == int.MaxValue ? "&ndash;" : savedPri.ToString("00")) + "</b>");
            }
            sb.Append("</td>");

            foreach (DataColumn c in cols)
            {
                object val = r[c];
                string text = (val == null || val == DBNull.Value)
                    ? "&ndash;"
                    : HttpUtility.HtmlEncode(Convert.ToString(val));
                sb.Append("<td class=\"c-" + c.ColumnName.ToLowerInvariant() + "\">" + text + "</td>");
            }

            // Levels the RC allowed (read only badges)
            sb.Append("<td style=\"min-width:120px;text-align:center;\">" + RcLevelBadges(Txt(ColOrNull(r, "RC_Allowed_Level"))) + "</td>");

            // Finalized tick. The hidden fields below tell Save what was saved when the page loaded and which level
            // the RC allowed (used when HO ticks Finalized and no level is saved yet).
            sb.Append("<td class=\"c-fin\">");
            if (!readOnly)
            {
                sb.Append("<input type=\"hidden\" name=\"venueIds\" value=\"" + venueId + "\" />");
                sb.Append("<input type=\"hidden\" name=\"orig_" + venueId + "\" value=\"" +
                          HttpUtility.HtmlEncode(existingLevel + "|" + (existingFinalized ? "1" : "0")) + "\" />");
                sb.Append("<input type=\"hidden\" name=\"rcLvl_" + venueId + "\" value=\"" +
                          HttpUtility.HtmlEncode(Txt(ColOrNull(r, "RC_Allowed_Level"))) + "\" />");
            }
            sb.Append(LevelCheckbox("fin_" + venueId, "Finalized", existingFinalized, readOnly));
            sb.Append("</td>");

            // ---- signed consent PDF uploaded by the ES ----
            string pdfPath = BuildConsentPdfPath(ColOrNull(r, "Venue_ID"), ColOrNull(r, "Exam_Year"), ColOrNull(r, "Exam_Month"),
                ColOrNull(r, "PDF_RC_Name"), ColOrNull(r, "PDF_City_Code"), ColOrNull(r, "Venue_Code"));
            bool hasPdf = false;
            string pdfTip = "";
            DateTime fileLast = DateTime.MinValue;
            try
            {
                if (pdfPath.Length > 0 && File.Exists(pdfPath))
                {
                    hasPdf = true;
                    FileInfo fi = new FileInfo(pdfPath);
                    fileLast = fi.LastWriteTime;
                    pdfTip = "Last upload " + fileLast.ToString("dd-MMM-yyyy hh:mm tt");
                }
            }
            catch { hasPdf = false; }   // storage not reachable -> shown as "Not uploaded"

            // column "Last Upload": from the upload log (when + ES / RC);
            // no log row but a PDF exists -> the file's own date; nothing uploaded -> dash
            DataRow lg;
            logBy.TryGetValue(venueId, out lg);
            if (lg != null)
                sb.Append("<td class=\"cx-cell\">" + CxWhen(lg["Last_On"], Convert.ToString(lg["Last_By"]), false) + "</td>");
            else if (hasPdf)
            {
                // no log row: date = upload record (Exam_Venue_Consent_Submit) if present, else the PDF file date;
                // who = acceptance form that was signed (ES_Name / RC name)
                DataRow fb;
                whoBy.TryGetValue(venueId, out fb);
                object when = fileLast;
                bool fromFile = true;
                string fbWho = "";
                if (fb != null)
                {
                    fbWho = Convert.ToString(fb["By_Type"]) + "|" + Convert.ToString(fb["By_Name"]);
                    if (fb["Upload_On"] != DBNull.Value) { when = fb["Upload_On"]; fromFile = false; }
                }
                sb.Append("<td class=\"cx-cell\">" + CxWhen(when, fbWho, fromFile) + "</td>");
            }
            else
                sb.Append("<td class=\"cx-cell\"><span class=\"cx-na\">&ndash;</span></td>");

            // column "Consent PDF": View (new tab) + Download. Always available, also when frozen.
            sb.Append("<td class=\"cx-cell\">");
            if (hasPdf)
            {
                sb.Append("<button type=\"submit\" name=\"pdfView\" value=\"" + venueId + "\" formtarget=\"_blank\" class=\"cx-btn cx-view\" title=\"" +
                          HttpUtility.HtmlEncode(pdfTip) + "\">View</button>");
                sb.Append("<button type=\"submit\" name=\"pdfDownload\" value=\"" + venueId + "\" class=\"cx-btn cx-down\" title=\"" +
                          HttpUtility.HtmlEncode(pdfTip) + "\">Download</button>");
            }
            else
            {
                sb.Append("<span class=\"cx-na\">Not uploaded</span>");
            }
            sb.Append("</td>");

            // column "Consent decision": Accepted (3) / Rejected (-3) / Pending + Accept / Reject buttons
            sb.Append("<td class=\"cx-cell\">");
            if (!hasPdf)
            {
                sb.Append("<span class=\"cx-na\">&ndash;</span>");
            }
            else
            {
                if (finValue == 3) sb.Append("<span class=\"cx-badge cx-ok\">Accepted</span>");
                else if (finValue == -3) sb.Append("<span class=\"cx-badge cx-no\">Rejected</span>");
                else sb.Append("<span class=\"cx-badge cx-wait\">Pending</span>");

                if (!readOnly)
                {
                    sb.Append("<button type=\"submit\" name=\"consentAccept\" value=\"" + venueId + "\" class=\"cx-btn cx-accept\"" +
                              (finValue == 3 ? " disabled=\"disabled\"" : "") +
                              " onclick=\"return confirm('Accept this signed consent form?');\">Accept</button>");
                    sb.Append("<button type=\"submit\" name=\"consentReject\" value=\"" + venueId + "\" class=\"cx-btn cx-reject\"" +
                              (finValue == -3 ? " disabled=\"disabled\"" : "") +
                              " onclick=\"return confirm('Reject this signed consent form?');\">Reject</button>");
                }
            }
            sb.Append("</td>");

            sb.Append("</tr>");
        }

        sb.Append("</table></div>");

        if (readOnly)
        {
            sb.Append("<div class=\"empty-note\">Frozen - finalize, priority and consent decisions are read-only. The consent links sent to the ES and RC of these venues are closed (they show an expired message). HO must unfreeze this Regional Center (or the sitting) to change anything or to open them again.</div>");
        }
        else
        {
            if (priMode)
            {
                // Swap box: works on priority numbers inside this city (browser side, then press Save)
                sb.Append("<div class=\"swap-box\">");
                sb.Append("<b>Swap priority</b> ");
                sb.Append("<input type=\"number\" min=\"1\" max=\"" + rowNum + "\" class=\"swap-a\" placeholder=\"1\" /> ");
                sb.Append("<span>with</span> ");
                sb.Append("<input type=\"number\" min=\"1\" max=\"" + rowNum + "\" class=\"swap-b\" placeholder=\"8\" /> ");
                sb.Append("<button type=\"button\" class=\"btn swap-btn\">Swap</button> ");
                sb.Append("<span class=\"pri-legend\"><i class=\"lg lg-mover\"></i> moved by you &nbsp; <i class=\"lg lg-moved\"></i> shifted</span>");
                sb.Append("</div>");

            }

            sb.Append("<div class=\"save-levels-wrap\">");
            sb.Append("<button type=\"submit\" name=\"saveLevelsFor\" value=\"" + centerId +
                       "\" class=\"btn save-levels-btn\">Save Priority &amp; Finalize</button>");
            sb.Append("</div>");
        }

        return sb.ToString();
    }

    // Column titles shown to the user (clear and short).
    private static string FriendlyHead(string col)
    {
        switch (col.ToLowerInvariant())
        {
            case "es_name": return "ES Name";
            case "es_phone": return "ES Phone";
            case "es_mail": return "ES Email";
            case "tent_capacity": return "Tentative Capacity by RC";
            default: return col.Replace("_", " ");
        }
    }

    // "13-Oct-2026 10:42 AM" + "by ES (name)" / "by RC (name)". byInfo = "ES|Name" from the log.
    // fromFile = true: no log row, the date is the PDF file's date and nobody is named.
    private static string CxWhen(object when, string byInfo, bool fromFile)
    {
        if (when == null || when == DBNull.Value) return "<span class=\"cx-na\">&ndash;</span>";
        DateTime d = Convert.ToDateTime(when);
        if (d == DateTime.MinValue) return "<span class=\"cx-na\">&ndash;</span>";

        string html = HttpUtility.HtmlEncode(d.ToString("dd-MMM-yyyy hh:mm tt"));

        // date came from the PDF file (no upload-log row): "who" comes from the acceptance form when known
        if (fromFile && string.IsNullOrEmpty(byInfo))
            return html + "<br /><span class=\"cx-na\" title=\"Not recorded: date of the PDF file\">by &ndash;</span>";

        string type = "", name = "";
        if (!string.IsNullOrEmpty(byInfo))
        {
            int bar = byInfo.IndexOf('|');
            type = (bar < 0 ? byInfo : byInfo.Substring(0, bar)).Trim().ToUpperInvariant();
            name = bar < 0 ? "" : byInfo.Substring(bar + 1).Trim();
        }
        string badge = type == "RC" ? "cx-wait" : "cx-ok";
        string who = type.Length == 0 ? "&ndash;" : HttpUtility.HtmlEncode(type);
        return html + "<br /><span class=\"cx-badge " + badge + "\">" + who + "</span>" +
               (name.Length > 0 ? "<span class=\"cx-na\">" + HttpUtility.HtmlEncode(name) + "</span>" : "");
    }

    private static string LevelCheckbox(string name, string label, bool isChecked, bool disabled)
    {
        return "<label class=\"chk-label\"><input type=\"checkbox\" name=\"" + HttpUtility.HtmlEncode(name) +
               "\" value=\"1\"" + (isChecked ? " checked=\"checked\"" : "") +
               (disabled ? " disabled=\"disabled\"" : "") + " />" +
               HttpUtility.HtmlEncode(label) + "</label>";
    }
}
