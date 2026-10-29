using EConnect.Utils.Data;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// NOTE: written in C# 5 syntax (no ?. / $"" / nameof) so it compiles on a plain .NET 4.5 website.
//
// Real schema:
//   Exam_Center      : ID, Name, Name_Regional, Code, Course_Category_ID, Course_ID,
//                       Exam_Center_Type_ID, State_ID, District_ID, Is_Enabled, Regional_Center_ID
//   Exam_Venues      : ID, Venue_ID, Venue_Name, Exam_Centre_ID, Exam_Month, Exam_Year, ...,
//                       Pref_Id, RC_IsActive, Is_Finalized, Finalized_Level
//   Exam_Wise_Exam_Center : Exam_ID, exam_center_id
//   EXAM             : id, exam_month, exam_year, Course_Category_ID
// New tables (see 01_OABC_tables.sql): OABC_RC_Access (now with Updated_By_Name), OABC_History
//
// VENUE PRIORITY: inside a city (exam center) venues are ordered by priority.
//   Exam_Venues.Pref_Id stores  <CITY CODE> + 2-digit priority   e.g.  HKEKD01, HKEKD09
//   The page shows only the number part (01, 02 ...).  See 02_Pref_Id_column.sql (Pref_Id must be varchar).
//   Priority is changed by drag & drop or by the Swap box (browser side, see OABC_priority.js),
//   and written to the DB by "Save levels & finalize".
//
// FREEZE LOGIC: a sitting is frozen when OABC_History has a FREEZE_CONFIRM row for that
// month/year. There is no Unfreeze button: to unfreeze, delete ALL FREEZE_CONFIRM rows of that
// month/year from OABC_History directly in the database.
//
// SIGNED CONSENT PDF (uploaded by the ES, see HO\ConsentUploadPanel.ascx.cs):
//   Every venue row shows View / Download of its uploaded PDF and an Accept / Reject choice.
//   Exam_Venues.Is_Finalized:  NULL / 0 = venue added by the RC (nothing uploaded yet),  1 = ES uploaded the consent PDF,
//                              2 = finalized (HO tick box),  3 = consent ACCEPTED,  -3 = consent REJECTED.
//   Is_Finalized must be an INT column (a BIT column cannot hold 3 or -3) - see 03_Is_Finalized_int.sql.
//
// CONSENT FORM button (city header, before "Set Priority"): shows the venues of that city with venue code, ES name /
//   phone / e-mail, venue name, tentative capacity (entered by the RC), first and last upload (date, time and WHO:
//   ES or RC) and the PDF (View / Download) when it was uploaded. Who/when comes from OABC_Consent_Upload_Log
//   (see 04_Consent_Upload_Log.sql); without a log row the file's own date is shown instead.
//
// A CITY and an EXAM CENTER are the same thing on this page. The number of cities under a
// Regional Center is therefore the number of its exam centers (Total_Centers).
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
    // Only then are drag & drop and Swap shown for that city's venues.
    private int PriorityCenter
    {
        get { object o = ViewState["PriorityCenter"]; return o == null ? 0 : (int)o; }
        set { ViewState["PriorityCenter"] = value; }
    }

    // City (exam center) whose "Consent Form" list is switched on (0 = none). Replaces the normal venue table of that city.
    private int ConsentCenter
    {
        get { object o = ViewState["ConsentCenter"]; return o == null ? 0 : (int)o; }
        set { ViewState["ConsentCenter"] = value; }
    }

    // City (exam center) whose capacity "Report" is switched on (0 = none). Replaces the normal venue table of that city.
    private int ReportCenter
    {
        get { object o = ViewState["ReportCenter"]; return o == null ? 0 : (int)o; }
        set { ViewState["ReportCenter"] = value; }
    }

    // Levels ticked by the HO user in the report ("O,A,B,C,T"). null = not chosen yet -> default from
    // HQ_Auth_RC_to_find_Venue_in_Exam_Cycle (all levels when no row).
    private string ReportLevelSel
    {
        get { return (string)ViewState["ReportLevelSel"]; }
        set { ViewState["ReportLevelSel"] = value; }
    }

    // Regional Center whose city-wise capacity report is switched on (0 = none).
    private int RcReport
    {
        get { object o = ViewState["RcReport"]; return o == null ? 0 : (int)o; }
        set { ViewState["RcReport"] = value; }
    }

    // True while the "are you sure" freeze box is on screen (nothing is saved until Confirm)
    private bool FreezePending
    {
        get { object o = ViewState["FreezePending"]; return o != null && (bool)o; }
        set { ViewState["FreezePending"] = value; }
    }

    // Filled while binding, used to draw the RC > Exam Center > Venues flow
    private string _crumbRC = "";
    private string _crumbCenter = "";

    // RC number used for the 1.1 / 1.2 numbering of exam centers under it
    protected int CurrentRcNo = 0;

    // Freeze status of the loaded sitting, read once per request (-1 = not read yet)
    private int _frozenState = -1;
    private string _frozenBy = "";
    private DateTime _frozenOn = DateTime.MinValue;

    // Query window: Jan/July only, from 2017 up to FutureYears years AHEAD of today.
    // (Before, the list stopped at the current year, so the coming exam year - e.g. 2027 - could not be selected.)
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

            // Uncomment when rights are confirmed
            // int currentRoleId = Convert.ToInt32(Session["RoleID"]);
            // if (!UserManager.HasRight(currentRoleId, enmRight.View, "HO/OABC_finalized_venue.aspx"))
            // {
            //     Response.Write("Sorry! You don't have rights to view this page");
            //     Response.End();
            // }

            pnlMsg.Visible = false;   // clear the previous message on every request

            if (!Page.IsPostBack)
            {
                BindMonthYear();
                LoadFromQueryString();   // used after Freeze (redirect) so F5 cannot re-post it
            }
            else if (LoadedMonth > 0 && LoadedYear > 0)
            {
                // Plain HTML buttons (Save levels / Save RC access) post here as a normal form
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

                if (!string.IsNullOrEmpty(Request.Form["saveAccessAll"]))
                {
                    SaveAccess();
                }

                // Capacity report: level tick boxes (O, A, B, C, CHMT) -> passed to the procedure
                if (!string.IsNullOrEmpty(Request.Form["rpApplyLevels"]))
                {
                    List<string> sel = new List<string>();
                    foreach (string lv in new string[] { "O", "A", "B", "C", "T" })
                        if (Request.Form["rpLvl_" + lv] != null) sel.Add(lv);

                    if (sel.Count == 0) ShowMessage("Tick at least one level (O, A, B, C or CHMT) for the report.", "error");
                    else ReportLevelSel = string.Join(",", sel.ToArray());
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

    private void BindMonthYear()
    {
        ddlMonth.Items.Clear();
        ddlYear.Items.Clear();

        // Only January and July are valid exam sittings
        ddlMonth.Items.Add(new ListItem("January", "1"));
        ddlMonth.Items.Add(new ListItem("July", "7"));

        // MinYear (2017) through next years (current year + FutureYears), so 2027 etc. can be chosen
        for (int y = MinYear; y <= MaxYear; y++)
        {
            ddlYear.Items.Add(new ListItem(y.ToString(), y.ToString()));
        }

        ddlMonth.SelectedValue = DateTime.Now.Month <= 6 ? "1" : "7";
        ddlYear.SelectedValue = DateTime.Now.Year.ToString();   // default = this year (list now also has the coming years)
    }

    // After "Confirm all frozen" the page redirects to itself as a normal GET (?m=7&y=2018).
    // A refresh (F5) then only re-loads the page and can NOT repeat the freeze click.
    private void LoadFromQueryString()
    {
        int m, y;
        if (int.TryParse(Request.QueryString["m"], out m) &&
            int.TryParse(Request.QueryString["y"], out y) &&
            (m == 1 || m == 7) && y >= MinYear && y <= MaxYear)
        {
            ddlMonth.SelectedValue = m.ToString();
            ddlYear.SelectedValue = y.ToString();
            LoadedMonth = m;
            LoadedYear = y;

            BindRC();

            object flash = Session["OABC_Flash"];
            if (flash != null)
            {
                Session.Remove("OABC_Flash");
                ShowMessage(Convert.ToString(flash), "success");
            }
        }
    }

    protected void btnLoad_Click(object sender, EventArgs e)
    {
        try
        {
            LoadedMonth = int.Parse(ddlMonth.SelectedValue);
            LoadedYear = int.Parse(ddlYear.SelectedValue);
            SelectedRC = 0;
            SelectedCenter = 0;
            PriorityCenter = 0;
            ConsentCenter = 0;
            ReportCenter = 0;
            RcReport = 0;
            ReportLevelSel = null;   // new sitting -> levels come from the HQ setting again
            FreezePending = false;
            _frozenState = -1;   // sitting changed - re-read its freeze status

            BindRC();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, "error");
        }
    }

    // ============================================================
    // LEVEL 1 : REGIONAL CENTERS  ->  city (exam center) / venue totals for
    //           the chosen exam sitting, plus the View / Edit access
    //           the HO admin has given that RC (and WHO gave it, WHEN).
    //           Total_Centers = number of cities under the RC.
    // ============================================================

    private void BindRC()
    {
        const string sql = @"
            SELECT
                rc.ID,
                rc.Name,
                rc.Code,
                ISNULL(acc.Can_View, 0)                                         AS Can_View,
                ISNULL(acc.Can_Edit, 0)                                         AS Can_Edit,
                acc.Updated_By,
                acc.Updated_By_Name,
                acc.Updated_On,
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
            LEFT JOIN OABC_RC_Access acc
                ON acc.RC_ID = rc.ID
               AND acc.Exam_Month = @Month
               AND acc.Exam_Year = @Year
            WHERE ISNULL(rc.isActive, 1) = 1
            GROUP BY
                rc.ID, rc.Name, rc.Code, acc.Can_View, acc.Can_Edit,
                acc.Updated_By, acc.Updated_By_Name, acc.Updated_On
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
                ". Check the month and year, or confirm cities (exam centers) are linked to this exam.", "error");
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
                ConsentCenter = 0;
                ReportCenter = 0;
                RcReport = 0;

                BindRC();
            }
            else if (e.CommandName == "RcReport")
            {
                int rcId = Convert.ToInt32(e.CommandArgument);

                // City-wise capacity report of this RC. Click again to close it.
                RcReport = (RcReport == rcId) ? 0 : rcId;
                SelectedRC = rcId;
                SelectedCenter = 0;
                PriorityCenter = 0;
                ConsentCenter = 0;
                ReportCenter = 0;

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

        Panel body = (Panel)e.Item.FindControl("pnlCenterBody");
        body.Visible = open;
        if (!open) return;

        CurrentRcNo = e.Item.ItemIndex + 1;   // used by the 1.1 / 1.2 numbering in the .aspx

        _crumbRC = Convert.ToString(row["Name"]) + " (" + Convert.ToString(row["Code"]) + ")";

        // "Capacity Report (all cities)" of this RC
        bool rcRep = rcId == RcReport;
        LinkButton btnRcRep = (LinkButton)e.Item.FindControl("btnRcReport");
        btnRcRep.Text = rcRep ? "Close Capacity Report" : "Capacity Report (all cities)";
        btnRcRep.CssClass = rcRep ? "pri-btn pri-btn-on" : "pri-btn";
        ((Literal)e.Item.FindControl("litRcReport")).Text = rcRep ? BuildRcReport(rcId) : "";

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
                ConsentCenter = 0;
                ReportCenter = 0;

                BindRC();
            }
            else if (e.CommandName == "SetPriority")
            {
                int centerId = Convert.ToInt32(e.CommandArgument);

                // Click again to switch priority mode off. The city's venues are opened automatically.
                PriorityCenter = (PriorityCenter == centerId) ? 0 : centerId;
                ConsentCenter = 0;
                ReportCenter = 0;
                SelectedCenter = centerId;

                BindRC();
            }
            else if (e.CommandName == "Report")
            {
                int centerId = Convert.ToInt32(e.CommandArgument);

                // Capacity report of this city. Click again to close it. The city is opened automatically.
                ReportCenter = (ReportCenter == centerId) ? 0 : centerId;
                ConsentCenter = 0;
                PriorityCenter = 0;
                SelectedCenter = centerId;

                BindRC();
            }
            else if (e.CommandName == "ConsentForm")
            {
                int centerId = Convert.ToInt32(e.CommandArgument);

                // Click again to close the consent list. The city's venues are opened automatically.
                ConsentCenter = (ConsentCenter == centerId) ? 0 : centerId;
                PriorityCenter = 0;
                ReportCenter = 0;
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

        // "Consent Form" button of this city (always shown - viewing / downloading is allowed when frozen too)
        bool consentMode = centerId == ConsentCenter;
        LinkButton btnCons = (LinkButton)e.Item.FindControl("btnConsent");
        btnCons.Text = consentMode ? "Close Consent Form" : "Consent Form";
        btnCons.CssClass = consentMode ? "pri-btn pri-btn-on" : "pri-btn";

        // "Set Priority" button of this city (hidden when the sitting is frozen)
        // "Report" button of this city (always shown, before Consent Form)
        bool reportMode = centerId == ReportCenter && !consentMode;
        LinkButton btnRep = (LinkButton)e.Item.FindControl("btnReport");
        btnRep.Text = reportMode ? "Close Report" : "Report";
        btnRep.CssClass = reportMode ? "pri-btn pri-btn-on" : "pri-btn";

        bool priMode = centerId == PriorityCenter && !IsFrozen() && !consentMode && !reportMode;
        LinkButton btnPri = (LinkButton)e.Item.FindControl("btnSetPri");
        btnPri.Visible = !IsFrozen();
        btnPri.Text = priMode ? "Close Priority" : "Set Priority";
        btnPri.CssClass = priMode ? "pri-btn pri-btn-on" : "pri-btn";

        Panel body = (Panel)e.Item.FindControl("pnlVenueBody");
        body.Visible = open;
        if (!open) return;

        _crumbCenter = Convert.ToString(row["Name"]) + " (" + Convert.ToString(row["Code"]) + ")";

        DataTable dtVenue = GetVenues(centerId);

        if (reportMode)
        {
            // shown even when the city has no venues yet (capacity 0 against the candidates who applied)
            e.Item.FindControl("pnlNoVenue").Visible = false;
            e.Item.FindControl("pnlVenueList").Visible = true;
            ((Literal)e.Item.FindControl("litVenueTable")).Text =
                BuildCityReport(dtVenue, centerId, Convert.ToString(row["Name"]), Convert.ToString(row["Code"]));
            return;
        }

        if (dtVenue == null || dtVenue.Rows.Count == 0)
        {
            e.Item.FindControl("pnlVenueList").Visible = false;
            e.Item.FindControl("pnlNoVenue").Visible = true;
        }
        else if (consentMode)
        {
            ((Literal)e.Item.FindControl("litVenueTable")).Text =
                BuildConsentTable(dtVenue, GetUploadLog(centerId));
        }
        else
        {
            ((Literal)e.Item.FindControl("litVenueTable")).Text =
                BuildVenueTable(dtVenue, centerId, Convert.ToString(row["Code"]), IsFrozen(), priMode);
        }
    }

    // ============================================================
    // LEVEL 3 : VENUES of the selected city (exam center)
    //           (only venues of the chosen month/year that are active)
    //           Sorted by priority in BuildVenueTable (Pref_Id number part).
    // ============================================================

    private DataTable GetVenues(int centerId)
    {
        // Deliberately v.* : we've hit repeated "Invalid column name" errors assuming
        // specific columns that turned out not to exist on the live Exam_Venues table.
        // Exam_Month / Exam_Year keep the list to the sitting chosen at the top.
        // PDF_RC_Name / PDF_City_Code are only used to find the venue's uploaded consent PDF.
        const string sql = @"
            SELECT v.*, rc.Name AS PDF_RC_Name, ec.Code AS PDF_City_Code
            FROM Exam_Venues v
            LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
            LEFT JOIN Exam_Center ec ON ec.ID = v.Exam_Centre_ID
            WHERE v.Exam_Centre_ID = @CenterID
              AND v.Exam_Month = @Month
              AND v.Exam_Year = @Year
              AND ISNULL(v.RC_IsActive, 1) = 1;";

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

    // First / last upload (when + who) of every venue of the city, from OABC_Consent_Upload_Log.
    // Key = Exam_Venues.ID. Returns an empty table when the log table does not exist yet (04_Consent_Upload_Log.sql
    // not run): the Consent Form list then falls back to the PDF file's own dates.
    private DataTable GetUploadLog(int centerId)
    {
        try
        {
            const string sql = @"
                SELECT l.Venue_Row_ID,
                       MIN(l.Uploaded_On) AS First_On,
                       MAX(l.Uploaded_On) AS Last_On,
                       (SELECT TOP 1 x.Uploaded_By_Type + '|' + ISNULL(x.Uploaded_By_Name, '')
                          FROM OABC_Consent_Upload_Log x
                         WHERE x.Venue_Row_ID = l.Venue_Row_ID
                         ORDER BY x.Uploaded_On ASC, x.ID ASC)  AS First_By,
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
            return null;   // log table missing -> file dates are used instead
        }
    }

    // ============================================================
    // SAVE : Level (O/A/B/C/CHMT, multi-select) + Finalized checkbox + Priority (Pref_Id)
    //        per venue, posted from the plain HTML form below.
    //        CHMT is stored as the letter T (A + B + CHMT = "ABT").
    //        Each venue row is found by its own Exam_Venues.ID, which is
    //        part of every checkbox name (lvlO_123, lvlT_123 ...).
    //        Priority: prefNew_<ID> = new position (1,2,3...), origPref_<ID> = Pref_Id as it
    //        was in the DB. New Pref_Id = city code + 2-digit position (HKEKD01).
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

        string[] venueIds = Request.Form.GetValues("venueIds");
        if (venueIds == null || venueIds.Length == 0) return;

        string centerCode = GetCenterCode(centerId);

        int updated = 0;
        foreach (string idText in venueIds)
        {
            int venueId;
            if (!int.TryParse(idText, out venueId)) continue;

            List<string> levels = new List<string>();
            if (Request.Form["lvlO_" + venueId] != null) levels.Add("O");
            if (Request.Form["lvlA_" + venueId] != null) levels.Add("A");
            if (Request.Form["lvlB_" + venueId] != null) levels.Add("B");
            if (Request.Form["lvlC_" + venueId] != null) levels.Add("C");
            if (Request.Form["lvlT_" + venueId] != null) levels.Add("T");   // CHMT is stored as T

            bool finalized = Request.Form["fin_" + venueId] != null;
            string newLevel = string.Join("", levels.ToArray());

            // Skip rows the admin didn't actually touch (every open row posts its hidden
            // venueIds/orig_ fields on every Save click).
            string orig = Request.Form["orig_" + venueId] ?? "|0";
            string[] origParts = orig.Split('|');
            string origLevel = origParts.Length > 0 ? origParts[0] : "";
            bool origFinalized = origParts.Length > 1 && origParts[1] == "1";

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
                // ticked -> 2 (finalized). Unticked -> 1 when the ES has uploaded the PDF, otherwise 0.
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

        if (updated > 0)
            ShowMessage("Saved level/finalize/priority for " + updated + " venue(s).", "success");
    }

    // ============================================================
    // SAVE : RC access (View / Edit) for every RC shown on the page.
    //        View and Edit are independent ticks. Only RCs whose ticks changed
    //        are written and logged. The HO user who made the change
    //        (ID + name) and the time are stored on OABC_RC_Access and
    //        also written to OABC_History.
    // ============================================================

    private void SaveAccess()
    {
        if (IsFrozen())
        {
            ShowMessage("This exam sitting is frozen. No further changes are allowed.", "error");
            return;
        }

        string[] rcIds = Request.Form.GetValues("accRcIds");
        if (rcIds == null || rcIds.Length == 0) return;

        int updated = 0;
        foreach (string idText in rcIds)
        {
            int rcId;
            if (!int.TryParse(idText, out rcId)) continue;

            bool editTick = Request.Form["accEdit_" + rcId] != null;
            bool viewTick = Request.Form["accView_" + rcId] != null;

            string orig = Request.Form["accOrig_" + rcId] ?? "0|0";
            string[] parts = orig.Split('|');
            bool origView = parts.Length > 0 && parts[0] == "1";
            bool origEdit = parts.Length > 1 && parts[1] == "1";

            if (viewTick == origView && editTick == origEdit) continue;

            const string sql = @"
                IF EXISTS (SELECT 1 FROM OABC_RC_Access
                           WHERE RC_ID = @RC AND Exam_Month = @Month AND Exam_Year = @Year)
                    UPDATE OABC_RC_Access
                    SET Can_View = @View, Can_Edit = @Edit,
                        Updated_By = @By, Updated_By_Name = @ByName, Updated_On = GETDATE()
                    WHERE RC_ID = @RC AND Exam_Month = @Month AND Exam_Year = @Year
                ELSE
                    INSERT INTO OABC_RC_Access
                        (RC_ID, Exam_Month, Exam_Year, Can_View, Can_Edit, Updated_By, Updated_By_Name, Updated_On)
                    VALUES
                        (@RC, @Month, @Year, @View, @Edit, @By, @ByName, GETDATE());";

            Execute(sql,
                new SqlParameter("@RC", rcId),
                new SqlParameter("@Month", LoadedMonth),
                new SqlParameter("@Year", LoadedYear),
                new SqlParameter("@View", viewTick),
                new SqlParameter("@Edit", editTick),
                new SqlParameter("@By", CurrentUserId()),
                new SqlParameter("@ByName", CurrentUserName()));

            LogHistory("ACCESS_CHANGE", rcId, 0, 0,
                AccessText(origView, origEdit), AccessText(viewTick, editTick),
                "Access set by " + CurrentUserName() + " (ID " + CurrentUserId() + ")");

            updated++;
        }

        if (updated > 0)
            ShowMessage("Saved RC access for " + updated + " Regional Center(s).", "success");
        else
            ShowMessage("No RC access changes to save.", "info");
    }

    // ============================================================
    // SIGNED CONSENT PDF  (uploaded by the ES - HO\ConsentUploadPanel.ascx.cs)
    //   View / Download : streams the PDF of ONE venue (found again from the database, never from the page)
    //   Accept / Reject : Exam_Venues.Is_Finalized = 3 (accepted) or -3 (rejected)
    // ============================================================

    private const string DefaultConsentRoot = @"\\172.16.60.76\ESConsentForm";

    private static string ConsentRoot()
    {
        string root = ConfigurationManager.AppSettings["ConsentRootPath"];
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
    //   <ConsentRootPath>\<Year>\<Month 01-12>\<RC name>\<City code>\<Venue code>\<Venue code>.pdf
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
        return Path.Combine(folder, code + ".pdf");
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
    //   Freeze button   -> shows the warning box (nothing saved yet)
    //   Confirm         -> writes a FREEZE_CONFIRM history row; everything becomes read-only
    //   Cancel          -> hides the box, nothing changes
    // ============================================================

    protected void btnFreeze_Click(object sender, EventArgs e)
    {
        try
        {
            if (IsFrozen())
            {
                ShowMessage("This exam sitting is already frozen.", "info");
            }
            else
            {
                FreezePending = true;
                Session["OABC_FreezeToken"] = LoadedMonth + "|" + LoadedYear;   // one-time permission to confirm
                                                                                //    LogHistory("FREEZE_REQUEST", 0, 0, 0, null, null, "     requested for " + PeriodText());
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
            // LogHistory("FREEZE_CANCEL", 0, 0, 0, null, null, "Freeze & Finalize cancelled for " + PeriodText());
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

            // The browser's refresh (F5) re-sends the last "Confirm" click. Without this check
            // that would create a new FREEZE_CONFIRM row right after you deleted the old one.
            // The token is created only when the Freeze & Finalize button is pressed and is
            // used up by the first confirm, so a re-sent click is ignored.
            string expected = LoadedMonth + "|" + LoadedYear;
            if (Convert.ToString(Session["OABC_FreezeToken"]) != expected)
            {
                ShowMessage("Freeze was not applied. Press 'Freeze' and confirm again if you want to freeze.", "info");
                BindRC();
                return;
            }
            Session.Remove("OABC_FreezeToken");

            // The FREEZE_CONFIRM history row IS the freeze (who + when). IsFrozen() reads it.
            LogHistory("FREEZE_CONFIRM", 0, 0, 0, "Open", "Frozen",
                "All Regional Centers locked for " + PeriodText());

            _frozenState = -1;   // re-read the new status

            // Post/Redirect/Get: leave the POST so a refresh only reloads the page.
            Session["OABC_Flash"] = "Frozen and finalized for " + PeriodText() + ". No further changes are possible.";
            Response.Redirect(Request.Path + "?m=" + LoadedMonth + "&y=" + LoadedYear, false);
            Context.ApplicationInstance.CompleteRequest();
            return;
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
            "SELECT TOP 1 Edit_User_Name, Created_On FROM OABC_History " +
            "WHERE Action_Type = 'FREEZE_CONFIRM' AND Exam_Month = @Month AND Exam_Year = @Year " +
            "ORDER BY ID DESC;",
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));

        if (dt != null && dt.Rows.Count > 0)
        {
            _frozenState = 1;
            _frozenBy = Txt(dt.Rows[0]["Edit_User_Name"]);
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
        pnlActions.Visible = !frozen;
        pnlFreezeConfirm.Visible = !frozen && FreezePending;
        btnFreeze.Visible = !frozen;   // no point showing "Freeze" while already frozen
        litFreezePeriod.Text = Server.HtmlEncode(PeriodText());

        if (frozen)
        {
            litFrozenInfo.Text = "Frozen &amp; finalized for " + Server.HtmlEncode(PeriodText()) +
                (_frozenBy.Length > 0 ? " by " + Server.HtmlEncode(_frozenBy) : "") +
                (_frozenOn != DateTime.MinValue ? " on " + _frozenOn.ToString("dd-MMM-yyyy HH:mm") : "") +
                ". No further changes are allowed by HO or by the Regional Centers.";
        }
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
        int id;
        object o = Session["UserID"];
        if (o != null && int.TryParse(Convert.ToString(o), out id)) return id;
        return 0;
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

    private static string AccessText(bool view, bool edit)
    {
        if (view && edit) return "View and Edit";
        if (edit) return "Edit";
        if (view) return "View";
        return "None";
    }

    private static string LevelText(string level, bool finalized)
    {
        return (level.Length == 0 ? "-" : level) + (finalized ? " / Finalized" : "");
    }

    // Is_Finalized as a number: 3 = consent accepted, -3 = consent rejected, 2 = finalized (tick), 1 = PDF uploaded by ES,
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

    // View / Edit tick boxes shown in each RC header (independent: View, Edit, or both).
    // A hidden snapshot of the saved state is posted with them so Save only writes changed RCs.
    // Who gave the access, and when, is shown as a hover tooltip on the access box.
    protected string AccessBox(object rcId, object canView, object canEdit,
                               object updatedBy, object updatedByName, object updatedOn)
    {
        int id = Convert.ToInt32(rcId);
        bool edit = Convert.ToBoolean(canEdit);
        bool view = Convert.ToBoolean(canView);
        bool frozen = IsFrozen();

        string byName = Txt(updatedByName);
        if (byName.Length == 0 && Txt(updatedBy).Length > 0)
            byName = "User ID " + Txt(updatedBy);          // rows saved before this feature

        // Not shown on the page any more - only as a hover tooltip on the access box.
        // The full who / when / what trail is still in OABC_History.
        string info;
        if (byName.Length == 0 && Txt(updatedOn).Length == 0)
        {
            info = "Access not set yet";
        }
        else
        {
            info = "Given by " + (byName.Length == 0 ? "-" : byName);
            if (updatedOn != null && updatedOn != DBNull.Value)
                info += " on " + Convert.ToDateTime(updatedOn).ToString("dd-MMM-yyyy HH:mm");
        }

        StringBuilder sb = new StringBuilder();
        sb.Append("<span class=\"access-box\" title=\"" + HttpUtility.HtmlEncode(info) + "\">");
        sb.Append("<span class=\"access-lbl\">RC access</span>");
        sb.Append("<input type=\"hidden\" name=\"accRcIds\" value=\"" + id + "\" />");
        sb.Append("<input type=\"hidden\" name=\"accOrig_" + id + "\" value=\"" +
                  (view ? "1" : "0") + "|" + (edit ? "1" : "0") + "\" />");
        sb.Append(LevelCheckbox("accView_" + id, "View", view, frozen));
        sb.Append(LevelCheckbox("accEdit_" + id, "Edit", edit, frozen));
        sb.Append("</span>");
        return sb.ToString();
    }

    // Only these Exam_Venues columns are shown on the page, in this exact order.
    // The Priority column is added separately. (Exam_Venues.ID is still used internally, just not shown.)
    private static readonly string[] VisibleVenueColumns = new string[]
    {
        "Venue_ID",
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

    private static string BuildVenueTable(DataTable dt, int centerId, string centerCode, bool readOnly, bool priMode)
    {
        if (dt == null || dt.Columns.Count == 0) return "";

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
        sb.Append("<th>Level</th><th class=\"c-fin\">Finalized</th><th>Consent PDF</th><th>Consent decision</th>");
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

            // Levels are saved with no separator ("OA", "ABT"), so read each letter by presence.
            string existingLevel = (hasLevelCol && r["Finalized_Level"] != DBNull.Value) ? Convert.ToString(r["Finalized_Level"]) : "";
            bool hasO = existingLevel.IndexOf("O", StringComparison.OrdinalIgnoreCase) >= 0;
            bool hasA = existingLevel.IndexOf("A", StringComparison.OrdinalIgnoreCase) >= 0;
            bool hasB = existingLevel.IndexOf("B", StringComparison.OrdinalIgnoreCase) >= 0;
            bool hasC = existingLevel.IndexOf("C", StringComparison.OrdinalIgnoreCase) >= 0;
            bool hasT = existingLevel.IndexOf("T", StringComparison.OrdinalIgnoreCase) >= 0;

            // Is_Finalized: 0/NULL = RC added, 1 = ES uploaded PDF, 2 = finalized by the tick box,
            // 3 = consent accepted, -3 = consent rejected.
            // The tick shows "finalized" for 2 and 3 only; 1 (just uploaded) and -3 (rejected) are not ticked.
            int finValue = hasFinalizedCol ? FinalizedValue(r) : 0;
            bool existingFinalized = finValue == 4 || finValue == 3;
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

            sb.Append("<td class=\"level-cell\">");
            if (!readOnly)
            {
                sb.Append("<input type=\"hidden\" name=\"venueIds\" value=\"" + venueId + "\" />");
                // Snapshot of what's already saved, so Save can tell which rows changed.
                sb.Append("<input type=\"hidden\" name=\"orig_" + venueId + "\" value=\"" +
                          HttpUtility.HtmlEncode(existingLevel + "|" + (existingFinalized ? "1" : "0")) + "\" />");
            }
            sb.Append("<div class=\"lvl-grid\">");
            sb.Append(LevelCheckbox("lvlO_" + venueId, "O", hasO, readOnly));
            sb.Append(LevelCheckbox("lvlA_" + venueId, "A", hasA, readOnly));
            sb.Append(LevelCheckbox("lvlB_" + venueId, "B", hasB, readOnly));
            sb.Append(LevelCheckbox("lvlC_" + venueId, "C", hasC, readOnly));
            sb.Append(LevelCheckbox("lvlT_" + venueId, "CHMT-O", hasT, readOnly));
            sb.Append("</div></td>");

            sb.Append("<td class=\"c-fin\">");
            sb.Append(LevelCheckbox("fin_" + venueId, "Finalized", existingFinalized, readOnly));
            sb.Append("</td>");

            // ---- signed consent PDF uploaded by the ES ----
            string pdfPath = BuildConsentPdfPath(ColOrNull(r, "Venue_ID"), ColOrNull(r, "Exam_Year"), ColOrNull(r, "Exam_Month"),
                ColOrNull(r, "PDF_RC_Name"), ColOrNull(r, "PDF_City_Code"), ColOrNull(r, "Venue_Code"));
            bool hasPdf = false;
            string pdfTip = "";
            try
            {
                if (pdfPath.Length > 0 && File.Exists(pdfPath))
                {
                    hasPdf = true;
                    pdfTip = "Uploaded on " + new FileInfo(pdfPath).LastWriteTime.ToString("dd-MMM-yyyy hh:mm tt");
                }
            }
            catch { hasPdf = false; }   // storage not reachable -> shown as "Not uploaded"

            // column "Consent PDF": View (new tab) + Download. Always available, also when the sitting is frozen.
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
            sb.Append("<div class=\"empty-note\">This sitting is frozen - levels, priority and consent decisions are read-only.</div>");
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
                       "\" class=\"btn save-levels-btn\">Save levels, priority &amp; finalize</button>");
            sb.Append("</div>");
        }

        return sb.ToString();
    }

    // ------------------------------------------------------------
    // CONSENT FORM list of one city (button "Consent Form" in the city header).
    // Every venue of the city is listed; the PDF buttons appear only for venues whose PDF was uploaded.
    // View / Download post pdfView / pdfDownload, handled by HandleConsentPdfRequest() (path rebuilt from the DB).
    // ------------------------------------------------------------
    private static string BuildConsentTable(DataTable dt, DataTable log)
    {
        if (dt == null || dt.Rows.Count == 0) return "";

        // log rows by Exam_Venues.ID
        Dictionary<int, DataRow> logBy = new Dictionary<int, DataRow>();
        if (log != null)
            foreach (DataRow lr in log.Rows) logBy[Convert.ToInt32(lr["Venue_Row_ID"])] = lr;

        List<DataRow> rows = new List<DataRow>();
        foreach (DataRow dr in dt.Rows) rows.Add(dr);
        rows.Sort(delegate (DataRow a, DataRow b)
        {
            string ca = Txt(ColOrNull(a, "Venue_Code")), cb = Txt(ColOrNull(b, "Venue_Code"));
            int c = string.Compare(ca, cb, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : Convert.ToInt32(a["ID"]).CompareTo(Convert.ToInt32(b["ID"]));
        });

        StringBuilder body = new StringBuilder();
        int n = 0, uploaded = 0;

        foreach (DataRow r in rows)
        {
            n++;
            int venueId = Convert.ToInt32(r["ID"]);

            string pdfPath = BuildConsentPdfPath(ColOrNull(r, "Venue_ID"), ColOrNull(r, "Exam_Year"), ColOrNull(r, "Exam_Month"),
                ColOrNull(r, "PDF_RC_Name"), ColOrNull(r, "PDF_City_Code"), ColOrNull(r, "Venue_Code"));

            bool hasPdf = false;
            DateTime fileFirst = DateTime.MinValue, fileLast = DateTime.MinValue;
            try
            {
                if (pdfPath.Length > 0 && File.Exists(pdfPath))
                {
                    hasPdf = true;
                    FileInfo fi = new FileInfo(pdfPath);
                    fileFirst = fi.CreationTime;
                    fileLast = fi.LastWriteTime;
                }
            }
            catch { hasPdf = false; }   // storage not reachable -> shown as "Not uploaded"

            if (hasPdf) uploaded++;

            DataRow lg;
            logBy.TryGetValue(venueId, out lg);

            body.Append("<tr>");
            body.Append("<td class=\"c-num\">" + n + "</td>");
            body.Append("<td><b>" + CxCell(ColOrNull(r, "Venue_Code")) + "</b></td>");
            body.Append("<td>" + CxCell(ColOrNull(r, "ES_Name")) + "</td>");
            body.Append("<td class=\"c-es_phone\">" + CxCell(ColOrNull(r, "ES_Phone")) + "</td>");
            body.Append("<td class=\"c-es_mail\">" + CxCell(ColOrNull(r, "ES_Mail")) + "</td>");
            body.Append("<td>" + CxCell(ColOrNull(r, "Venue_Name")) + "</td>");
            body.Append("<td class=\"c-tent_capacity\">" + CxCell(ColOrNull(r, "Tent_Capacity")) + "</td>");

            if (!hasPdf && lg == null)
            {
                body.Append("<td class=\"cx-cell\"><span class=\"cx-na\">&ndash;</span></td>");
                body.Append("<td class=\"cx-cell\"><span class=\"cx-na\">&ndash;</span></td>");
            }
            else if (lg != null)
            {
                body.Append("<td class=\"cx-cell\">" + CxWhen(lg["First_On"], Convert.ToString(lg["First_By"]), false) + "</td>");
                body.Append("<td class=\"cx-cell\">" + CxWhen(lg["Last_On"], Convert.ToString(lg["Last_By"]), false) + "</td>");
            }
            else
            {
                // PDF exists but nothing was logged (uploaded before the log table existed): show the file's own dates
                body.Append("<td class=\"cx-cell\">" + CxWhen(fileFirst, "", true) + "</td>");
                body.Append("<td class=\"cx-cell\">" + CxWhen(fileLast, "", true) + "</td>");
            }

            body.Append("<td class=\"cx-cell\">");
            if (hasPdf)
            {
                string tip = "Last upload " + fileLast.ToString("dd-MMM-yyyy hh:mm tt");
                body.Append("<button type=\"submit\" name=\"pdfView\" value=\"" + venueId + "\" formtarget=\"_blank\" class=\"cx-btn cx-view\" title=\"" +
                            HttpUtility.HtmlEncode(tip) + "\">View</button>");
                body.Append("<button type=\"submit\" name=\"pdfDownload\" value=\"" + venueId + "\" class=\"cx-btn cx-down\" title=\"" +
                            HttpUtility.HtmlEncode(tip) + "\">Download</button>");
            }
            else
            {
                body.Append("<span class=\"cx-na\">Not uploaded</span>");
            }
            body.Append("</td>");
            body.Append("</tr>");
        }

        StringBuilder sb = new StringBuilder();
        sb.Append(ConsentStyle);
        sb.Append("<div class=\"swap-box\"><b>Consent forms:</b> " + uploaded + " of " + rows.Count +
                  " venue(s) have an uploaded PDF.</div>");
        sb.Append("<div class=\"tbl-scroll\"><table class=\"venue-table consent-table\"><tr>" +
                  "<th class=\"c-num\">#</th><th>Venue Code</th><th>ES Name</th><th>ES Phone</th><th>ES Email</th><th>Venue Name</th>" +
                  "<th>Tentative Capacity</th><th>First Upload</th><th>Last Upload</th><th>Consent PDF</th></tr>");
        sb.Append(body.ToString());
        sb.Append("</table></div>");
        return sb.ToString();
    }


    // ============================================================
    // CAPACITY REPORT
    //   Total capacity of a city  = SUM of Exam_Venues.Final_Capacity of its active venues (chosen month / year).
    //   Candidate choice count    = Max_Candidate_Applied_Count from usp_GetMaxApplied_CurrentCycle_EnabledCentres:
    //                               the highest number of candidates who applied for this city in ONE session
    //                               (exam date + session) of the chosen sitting. A venue seats one session at a time,
    //                               so this is the number the city's capacity has to cover.
    //   Status (filled automatically): Fulfilled when capacity >= candidate choice count, else Shortfall.
    //   Levels counted (O, A, B, C, T) = the flags set for that month / year in HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
    //   (all levels when there is no such row).
    // ============================================================

    private class CityDemand
    {
        public int Count;
        public DateTime? Date;
        public int Session;
    }

    private class CityCap
    {
        public int Venues;
        public int WithFinal;
        public long Final;
    }

    private string _reportLevels = "";       // "O,A,B,C"  (passed to the procedure)
    private string _reportLevelsText = "";   // "O, A, B, C"  (shown)
    private string _reportErr = "";
    private int _reportDemandRc = -1;
    private Dictionary<int, CityDemand> _reportDemand = null;

    private const string ReportStyle =
        "<style type=\"text/css\">" +
        ".rp-kpis{display:flex;flex-wrap:wrap;gap:10px;margin:8px 0 12px}" +
        ".rp-kpi{flex:1 1 150px;border:1px solid #c5d5e2;border-radius:4px;padding:8px 12px;background:#f4f8fb}" +
        ".rp-kpi span{display:block;font-size:11.5px;color:#5c7690}" +
        ".rp-kpi b{font-size:18px;color:#14344f}" +
        ".rp-note{margin:6px 0 10px;font-size:12px;color:#5c7690}" +
        ".rp-err{margin:6px 0 10px;padding:7px 10px;border:1px solid #e3a29c;background:#fbe3e1;color:#8f1d16;font-size:12px}" +
        ".rp-total td{font-weight:bold;background:#eef3f7}" +
        ".rp-num{text-align:right}" +
        ".rp-sub{margin:10px 0 4px;font-weight:bold;font-size:12.5px;color:#14344f}" +
        ".rp-lv{display:inline-block;margin:0 3px 2px 0;padding:1px 7px;border-radius:9px;font-size:11px;font-weight:bold;background:#e6eef6;color:#1f4d75;border:1px solid #b7cbe0}" +
        "</style>";

    private static bool FlagOn(object o)
    {
        string s = Txt(o).Trim();
        return s == "1" || s.Equals("True", StringComparison.OrdinalIgnoreCase);
    }

    // "120" / "120.0" -> 120. Empty or not a number -> false (= capacity not entered).
    private static bool ParseCap(object v, out long n)
    {
        n = 0;
        string t = Txt(v).Trim();
        if (t.Length == 0) return false;
        decimal d;
        if (!decimal.TryParse(t, System.Globalization.NumberStyles.Any,
                              System.Globalization.CultureInfo.InvariantCulture, out d)) return false;
        n = (long)Math.Round(d, 0);
        return true;
    }

    private void LoadReportLevels()
    {
        if (_reportLevels.Length > 0) return;

        string chosen = ReportLevelSel;
        if (!string.IsNullOrEmpty(chosen))
        {
            _reportLevels = chosen;
            _reportLevelsText = _reportLevels.Replace(",", ", ").Replace("T", "CHMT");
            return;
        }

        List<string> c = new List<string>();
        try
        {
            DataTable dt = Query(@"
                SELECT TOP 1 O, A, B, C, T
                FROM dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
                WHERE Exam_Month = @m AND Exam_Year = @y
                ORDER BY HQAuthRC DESC, Created_ON DESC;",
                new SqlParameter("@m", LoadedMonth),
                new SqlParameter("@y", LoadedYear));

            if (dt != null && dt.Rows.Count > 0)
            {
                DataRow r = dt.Rows[0];
                if (FlagOn(r["O"])) c.Add("O");
                if (FlagOn(r["A"])) c.Add("A");
                if (FlagOn(r["B"])) c.Add("B");
                if (FlagOn(r["C"])) c.Add("C");
                if (FlagOn(r["T"])) c.Add("T");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("LoadReportLevels: " + ex.Message);
        }

        if (c.Count == 0) { c.Add("O"); c.Add("A"); c.Add("B"); c.Add("C"); c.Add("T"); }   // no row / nothing flagged -> all levels

        _reportLevels = string.Join(",", c.ToArray());
        _reportLevelsText = _reportLevels.Replace(",", ", ").Replace("T", "CHMT");
    }

    // Candidate choice count per city (key = Exam_Center_City_ID) for one Regional Center. Read once per request.
    private Dictionary<int, CityDemand> GetDemand(int rcId)
    {
        if (_reportDemand != null && _reportDemandRc == rcId) return _reportDemand;

        LoadReportLevels();
        Dictionary<int, CityDemand> map = new Dictionary<int, CityDemand>();
        try
        {
            DataTable dt = DbUtility.GetDataTable(
                "usp_GetMaxApplied_CurrentCycle_EnabledCentres",
                new EConnect.Connections.SqlCon(),
                new SqlParameter[]
                {
                    new SqlParameter("@ExamMonth", LoadedMonth),
                    new SqlParameter("@ExamYear", LoadedYear),
                    new SqlParameter("@SelectedColumns", _reportLevels),
                    new SqlParameter("@RegionalCenterID", rcId)
                },
                CommandType.StoredProcedure,
                false);

            if (dt != null)
            {
                foreach (DataRow r in dt.Rows)
                {
                    if (r["Exam_Center_City_ID"] == DBNull.Value) continue;
                    CityDemand d = new CityDemand();
                    d.Count = r["Max_Candidate_Applied_Count"] == DBNull.Value ? 0 : Convert.ToInt32(r["Max_Candidate_Applied_Count"]);
                    if (dt.Columns.Contains("Max_From_Exam_date") && r["Max_From_Exam_date"] != DBNull.Value)
                        d.Date = Convert.ToDateTime(r["Max_From_Exam_date"]);
                    if (dt.Columns.Contains("Max_From_Session") && r["Max_From_Session"] != DBNull.Value)
                        d.Session = Convert.ToInt32(r["Max_From_Session"]);
                    map[Convert.ToInt32(r["Exam_Center_City_ID"])] = d;
                }
            }
        }
        catch (Exception ex)
        {
            _reportErr = "Candidate counts could not be read: " + ex.Message;
        }

        _reportDemand = map;
        _reportDemandRc = rcId;
        return map;
    }

    // Venues + Final / Tentative capacity per city of one RC (active venues of the chosen month / year).
    private Dictionary<int, CityCap> GetRcCapacity(int rcId)
    {
        Dictionary<int, CityCap> map = new Dictionary<int, CityCap>();
        DataTable dt = Query(@"
            SELECT ev.Exam_Centre_ID,
                   COUNT(*)                                                       AS Venues,
                   SUM(CASE WHEN TRY_CONVERT(decimal(18,0), ev.Final_Capacity) IS NOT NULL THEN 1 ELSE 0 END) AS With_Final,
                   SUM(ISNULL(TRY_CONVERT(decimal(18,0), ev.Final_Capacity), 0))  AS Final_Cap
            FROM Exam_Venues ev
            INNER JOIN Exam_Center ec ON ec.ID = ev.Exam_Centre_ID
            WHERE ec.Regional_Center_ID = @RCID
              AND ev.Exam_Month = @Month
              AND ev.Exam_Year = @Year
              AND ISNULL(ev.RC_IsActive, 1) = 1
            GROUP BY ev.Exam_Centre_ID;",
            new SqlParameter("@RCID", rcId),
            new SqlParameter("@Month", LoadedMonth),
            new SqlParameter("@Year", LoadedYear));

        if (dt != null)
        {
            foreach (DataRow r in dt.Rows)
            {
                CityCap c = new CityCap();
                c.Venues = Convert.ToInt32(r["Venues"]);
                c.WithFinal = Convert.ToInt32(r["With_Final"]);
                c.Final = Convert.ToInt64(r["Final_Cap"]);
                map[Convert.ToInt32(r["Exam_Centre_ID"])] = c;
            }
        }
        return map;
    }

    // Fills the status automatically from capacity vs candidates.
    private static void CapacityVerdict(long capacity, long demand, bool capacityEntered,
                                        out string css, out string text, out string diff)
    {
        if (demand <= 0)
        {
            css = "cx-wait"; text = "No applicants yet"; diff = capacity > 0 ? "+" + capacity.ToString("N0") : "0";
            return;
        }
        if (!capacityEntered || capacity <= 0)
        {
            css = "cx-no"; text = "Capacity not entered"; diff = "-" + demand.ToString("N0");
            return;
        }
        if (capacity >= demand)
        {
            css = "cx-ok"; text = "Fulfilled"; diff = capacity == demand ? "0" : "+" + (capacity - demand).ToString("N0");
            return;
        }
        css = "cx-no"; text = "Shortfall"; diff = "-" + (demand - capacity).ToString("N0");
    }

    private static string CoverageText(long capacity, long demand)
    {
        if (demand <= 0) return "&ndash;";
        return Math.Round(capacity * 100.0 / demand, 0).ToString("N0") + "%";
    }

    private static string Badge(string css, string text)
    {
        return "<span class=\"cx-badge " + css + "\">" + HttpUtility.HtmlEncode(text) + "</span>";
    }

    private static string PeakText(CityDemand d)
    {
        if (d == null || d.Count <= 0) return "&ndash;";
        string s = d.Date.HasValue ? d.Date.Value.ToString("dd-MMM-yyyy") : "";
        if (d.Session > 0) s += (s.Length > 0 ? ", " : "") + "Session " + d.Session;
        return s.Length == 0 ? "&ndash;" : HttpUtility.HtmlEncode(s);
    }

    private string ReportNote()
    {
        string html = "";
        if (_reportErr.Length > 0) html += "<div class=\"rp-err\">" + HttpUtility.HtmlEncode(_reportErr) + "</div>";
        html += "<div class=\"rp-note\">Sitting: <b>" + HttpUtility.HtmlEncode(PeriodText()) + "</b> &nbsp;|&nbsp; Levels counted: <b>O, A, B, C</b><br />" +
                "Venue-wise, session-wise report (procedure <b>sp_Venue_Capacity_Report</b>). Candidates are counted from the e_fm table by first-choice city " +
                "and level, then distributed over the city's venues in <b>priority order (Pref_Id)</b>: the first venue is filled up to its <b>Final Capacity</b> " +
                "(per exam date + session) with candidates of the levels it conducts, then the next venue, and so on. " +
                "<b>Fulfilled</b> = Total Candidate is within the Final Capacity. " +
                "Rows marked <b>UNALLOCATED</b> are candidates for whom no venue of the city has the level and a free seat.<br />" +
                "<b>Levels</b> = the Finalized Level of the venue (Exam_Venues). A venue conducts only those levels, so the other level columns show a dash.</div>";
        return html;
    }

    private static string Kpi(string label, string valueHtml)
    {
        return "<div class=\"rp-kpi\"><span>" + HttpUtility.HtmlEncode(label) + "</span><b>" + valueHtml + "</b></div>";
    }

    // ---- Report data: dbo.sp_Venue_Capacity_Report (database doeacc_exam) ----
    // centreId = 0 -> all cities of the Regional Center.
    private DataTable GetVenueSessionReport(int rcId, int centreId)
    {
        return GetVenueSessionReport(rcId, centreId, false);
    }

    // summary = true -> one row per city with DISTINCT candidates by level (O/A/B/C)
    private DataTable GetVenueSessionReport(int rcId, int centreId, bool summary)
    {
        try
        {
            return DbUtility.GetDataTable(
                "doeacc_exam.dbo.sp_Venue_Capacity_Report",
                new EConnect.Connections.SqlCon(),
                new SqlParameter[]
                {
                    new SqlParameter("@Exam_Month", LoadedMonth),
                    new SqlParameter("@Exam_Year", LoadedYear),
                    new SqlParameter("@Rc_ID", rcId),
                    new SqlParameter("@Exam_Centre_ID", centreId > 0 ? (object)centreId : DBNull.Value),
                    new SqlParameter("@Summary", summary ? 1 : 0)
                },
                CommandType.StoredProcedure,
                false);
        }
        catch (Exception ex)
        {
            _reportErr = "Report could not be read: " + ex.Message;
            return null;
        }
    }

    private static long Num(DataRow r, string col)
    {
        if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
        return Convert.ToInt64(r[col]);
    }

    private static string Str(DataRow r, string col)
    {
        if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return "";
        return Convert.ToString(r[col]);
    }

    // ---- Finalized levels of the venues (Exam_Venues.Finalized_Level) ----
    // Venue_Code -> "OAB" / "AB" ...   and   city (Exam_Centre_ID) -> union of the levels of all its venues.
    private class VenueLevelInfo
    {
        public Dictionary<string, string> ByVenue = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<int, string> ByCity = new Dictionary<int, string>();
    }

    private VenueLevelInfo GetVenueLevels(int rcId, int centreId)
    {
        VenueLevelInfo info = new VenueLevelInfo();
        try
        {
            DataTable dt = Query(@"
                SELECT ev.Exam_Centre_ID, ev.Venue_Code, ev.Finalized_Level
                FROM Exam_Venues ev
                INNER JOIN Exam_Center ec ON ec.ID = ev.Exam_Centre_ID
                WHERE ec.Regional_Center_ID = @RCID
                  AND (@CentreID = 0 OR ev.Exam_Centre_ID = @CentreID)
                  AND ev.Exam_Month = @Month
                  AND ev.Exam_Year = @Year
                  AND ISNULL(ev.RC_IsActive, 1) = 1;",
                new SqlParameter("@RCID", rcId),
                new SqlParameter("@CentreID", centreId),
                new SqlParameter("@Month", LoadedMonth),
                new SqlParameter("@Year", LoadedYear));

            if (dt != null)
            {
                foreach (DataRow r in dt.Rows)
                {
                    string lv = Txt(r["Finalized_Level"]).Trim().ToUpperInvariant();
                    string code = Txt(r["Venue_Code"]).Trim();
                    if (code.Length > 0) info.ByVenue[code] = lv;

                    int cid = Convert.ToInt32(r["Exam_Centre_ID"]);
                    string u;
                    info.ByCity.TryGetValue(cid, out u);
                    u = u ?? "";
                    foreach (char ch in lv) if (u.IndexOf(ch) < 0) u += ch;
                    info.ByCity[cid] = u;
                }
            }
        }
        catch (Exception ex)
        {
            _reportErr = "Venue levels could not be read: " + ex.Message;
        }
        return info;
    }

    private static bool HasLevel(string levels, string letter)
    {
        return (levels ?? "").IndexOf(letter, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // "OAB" -> badges O A B ; "" -> "not set"
    private static string LevelBadges(string levels)
    {
        StringBuilder sb = new StringBuilder();
        foreach (string l in new string[] { "O", "A", "B", "C" })
            if (HasLevel(levels, l)) sb.Append("<span class=\"rp-lv\">" + l + "</span>");
        if (HasLevel(levels, "T")) sb.Append("<span class=\"rp-lv\">CHMT</span>");
        return sb.Length == 0 ? "<span class=\"cx-na\">not set</span>" : sb.ToString();
    }

    // ---- City-wise candidate count per level, taken from the rows of sp_Venue_Capacity_Report ----
    // A candidate belongs to a city when cntr_cd1 = the city code (not yet given a venue / leftover)
    // OR cntr_cd1 = the Venue_Code of one of that city's venues (already allotted).
    // Only candidates whose exam_dt is in the chosen month / year are counted.
    private class CityLevelCount
    {
        public int CityID;
        public string Name = "";
        public string Code = "";
        public long[] AtCity = new long[4];    // O, A, B, C  with cntr_cd1 = city code
        public long[] AtVenue = new long[4];   // O, A, B, C  with cntr_cd1 = venue code
    }

    private static int LevelIndex(string lvl)
    {
        switch ((lvl ?? "").Trim().ToUpperInvariant())
        {
            case "O": return 0;
            case "A": return 1;
            case "B": return 2;
            case "C": return 3;
        }
        return -1;
    }

    private string BuildCityLevelSummary(VenueLevelInfo vl, DataTable sum)
    {
        if (sum == null || sum.Rows.Count == 0) return "";

        string[] letters = new string[] { "O", "A", "B", "C" };
        StringBuilder sb = new StringBuilder();
        sb.Append("<div class=\"rp-sub\">Candidates by level (distinct candidates who filled the form, first-choice city)</div>");
        sb.Append("<div class=\"tbl-scroll\"><table class=\"venue-table\"><tr><th class=\"c-num\">#</th><th>City</th><th>Code</th>" +
                  "<th>Venues</th><th>Seats per session</th><th>Levels conducted by its venues</th>" +
                  "<th>O</th><th>A</th><th>B</th><th>C</th><th>Total</th><th>Given a venue</th><th>Unallocated</th></tr>");

        int n = 0;
        long gTot = 0, gLeft = 0, gVen = 0, gCap = 0;
        foreach (DataRow r in sum.Rows)
        {
            long tot = Num(r, "Total_Candidates"), left = Num(r, "Left_Candidates");
            long ven = Num(r, "Venue_Count"), cap = Num(r, "Total_Capacity");
            if (tot == 0 && ven == 0) continue;     // city with nothing to show

            n++;
            gTot += tot; gLeft += left; gVen += ven; gCap += cap;

            int cid = Convert.ToInt32(r["Exam_Centre_ID"]);
            string lv;
            vl.ByCity.TryGetValue(cid, out lv);
            lv = lv ?? "";

            sb.Append("<tr><td class=\"c-num\">" + n + "</td><td>" + CxCell(Str(r, "City")) + "</td><td><b>" + CxCell(Str(r, "City_Code")) + "</b></td>");
            sb.Append("<td class=\"rp-num\">" + ven.ToString("N0") + "</td><td class=\"rp-num\">" + cap.ToString("N0") + "</td>");
            sb.Append("<td>" + LevelBadges(lv) + "</td>");
            for (int i = 0; i < 4; i++)
            {
                long v = Num(r, letters[i]);
                if (v > 0 && !HasLevel(lv, letters[i]))
                    sb.Append("<td class=\"rp-num\"><span class=\"cx-badge cx-no\" title=\"No venue of this city is finalized for level " +
                              letters[i] + "\">" + v.ToString("N0") + "</span></td>");
                else
                    sb.Append("<td class=\"rp-num\">" + v.ToString("N0") + "</td>");
            }
            sb.Append("<td class=\"rp-num\"><b>" + tot.ToString("N0") + "</b></td>");
            sb.Append("<td class=\"rp-num\">" + (tot - left).ToString("N0") + "</td>");
            sb.Append("<td class=\"rp-num\">" + left.ToString("N0") + "</td></tr>");
        }

        if (n == 0) return "";
        if (n > 1)
            sb.Append("<tr class=\"rp-total\"><td></td><td colspan=\"2\">All cities</td><td class=\"rp-num\">" + gVen.ToString("N0") +
                      "</td><td class=\"rp-num\">" + gCap.ToString("N0") + "</td><td colspan=\"5\"></td><td class=\"rp-num\">" + gTot.ToString("N0") +
                      "</td><td class=\"rp-num\">" + (gTot - gLeft).ToString("N0") + "</td><td class=\"rp-num\">" + gLeft.ToString("N0") + "</td></tr>");

        sb.Append("</table></div>");
        sb.Append("<div class=\"rp-note\">Each candidate is counted once per level (not once per paper). " +
                  "A red count means candidates applied for a level that none of the city's venues is finalized for.</div>");
        return sb.ToString();
    }

    // O / A / B / C cell of one report row: shows the count only when the venue conducts that level.
    private static string LevelCell(long v, string venueLevels, bool levelsKnown, string letter, ref int hidden)
    {
        if (!levelsKnown || HasLevel(venueLevels, letter))
            return "<td class=\"rp-num\">" + v.ToString("N0") + "</td>";

        if (v > 0) hidden++;   // candidates sit at a venue that is not finalized for this level
        return "<td class=\"rp-num\"><span class=\"cx-na\" title=\"This venue does not conduct level " + letter + "\">&ndash;</span></td>";
    }

    // Venue / date / session table. showCity = true for the all-cities report of an RC.
    private string BuildSessionReport(DataTable dt, bool showCity, string title, int rcId, int centreId)
    {
        // levels of every venue + city-wise O/A/B/C counts are read first, so any error shows in the note
        VenueLevelInfo vl = GetVenueLevels(rcId, centreId);
        string citySummary = BuildCityLevelSummary(vl, GetVenueSessionReport(rcId, centreId, true));

        StringBuilder sb = new StringBuilder();
        sb.Append(ConsentStyle);
        sb.Append(ReportStyle);
        sb.Append("<div class=\"swap-box\"><b>Capacity report &mdash; " + HttpUtility.HtmlEncode(title) + "</b></div>");
        sb.Append(ReportNote());
        sb.Append(citySummary);

        if (dt == null) return sb.ToString();

        StringBuilder body = new StringBuilder();
        int n = 0, okCount = 0, noCount = 0;
        long sumCand = 0, sumLeft = 0, sumO = 0, sumA = 0, sumB = 0, sumC = 0;
        int hiddenMismatch = 0;

        foreach (DataRow r in dt.Rows)
        {
            n++;
            string venueCode = Str(r, "Venue_Code");
            bool unalloc = venueCode == "UNALLOCATED";
            long cap = Num(r, "Final_Capacity");
            long tot = Num(r, "Total_Candidate");
            long o = Num(r, "O"), a = Num(r, "A"), b = Num(r, "B"), c = Num(r, "C");
            bool ok = Str(r, "Status") == "Fulfilled";

            sumCand += tot; sumO += o; sumA += a; sumB += b; sumC += c;
            if (unalloc) sumLeft += tot;
            if (ok) okCount++; else noCount++;

            // Levels this venue is finalized for (Exam_Venues.Finalized_Level). UNALLOCATED rows show every level.
            string venueLevels = "";
            bool levelsKnown = !unalloc && vl.ByVenue.TryGetValue(venueCode.Trim(), out venueLevels);

            string dateText = "&ndash;";
            if (r["Exam_Date"] != DBNull.Value)
                dateText = Convert.ToDateTime(r["Exam_Date"]).ToString("dd-MMM-yyyy");

            body.Append(unalloc ? "<tr class=\"inactive-row\">" : "<tr>");
            body.Append("<td class=\"c-num\">" + n + "</td>");
            if (showCity) body.Append("<td>" + CxCell(Str(r, "City")) + "</td>");
            body.Append("<td><b>" + CxCell(venueCode) + "</b></td>");
            body.Append("<td>" + CxCell(Str(r, "Venue_Name")) + "</td>");
            body.Append("<td>" + (levelsKnown ? LevelBadges(venueLevels) : "<span class=\"cx-na\">&ndash;</span>") + "</td>");
            body.Append("<td>" + dateText + "</td>");
            body.Append("<td>" + CxCell(Str(r, "Session")) + "</td>");
            body.Append("<td class=\"rp-num\"><b>" + cap.ToString("N0") + "</b></td>");
            body.Append("<td class=\"rp-num\"><b>" + tot.ToString("N0") + "</b></td>");
            body.Append(LevelCell(o, venueLevels, levelsKnown, "O", ref hiddenMismatch));
            body.Append(LevelCell(a, venueLevels, levelsKnown, "A", ref hiddenMismatch));
            body.Append(LevelCell(b, venueLevels, levelsKnown, "B", ref hiddenMismatch));
            body.Append(LevelCell(c, venueLevels, levelsKnown, "C", ref hiddenMismatch));
            body.Append("<td>" + Badge(ok ? "cx-ok" : "cx-no", ok ? "Fulfilled" : "Not Fulfilled") + "</td>");
            body.Append("</tr>");
        }

        sb.Append("<div class=\"rp-kpis\">");
        sb.Append(Kpi("Rows (venue / date / session)", n.ToString("N0")));
        sb.Append(Kpi("Fulfilled", okCount.ToString("N0")));
        sb.Append(Kpi("Not Fulfilled", noCount.ToString("N0")));
        sb.Append(Kpi("Unallocated candidates (all sessions)", sumLeft.ToString("N0")));
        sb.Append("</div>");

        if (n == 0)
        {
            sb.Append("<div class=\"empty-note\">No venues or candidates found for this selection.</div>");
            return sb.ToString();
        }

        sb.Append("<div class=\"tbl-scroll\"><table class=\"venue-table\"><tr><th class=\"c-num\">#</th>");
        if (showCity) sb.Append("<th>City</th>");
        sb.Append("<th>Venue Code</th><th>Venue Name</th><th>Levels</th><th>Exam Date</th><th>Session</th>" +
                  "<th>Final Capacity</th><th>Total Candidate</th><th>O</th><th>A</th><th>B</th><th>C</th><th>Status</th></tr>");
        sb.Append(body.ToString());
        sb.Append("</table></div>");

        if (hiddenMismatch > 0)
            sb.Append("<div class=\"rp-err\">" + hiddenMismatch + " cell(s) hold candidates of a level that the venue is NOT finalized for " +
                      "(hidden above). Re-run the allocation so candidates are placed only in venues that conduct their level.</div>");
        return sb.ToString();
    }

    // ---- one city ----
    private string BuildCityReport(DataTable dtVenue, int centerId, string cityName, string cityCode)
    {
        DataTable dt = GetVenueSessionReport(SelectedRC, centerId);
        return BuildSessionReport(dt, false, cityName + " (" + cityCode + ")", SelectedRC, centerId);
    }

    // ---- one RC: every city ----
    private string BuildRcReport(int rcId)
    {
        DataTable dt = GetVenueSessionReport(rcId, 0);
        return BuildSessionReport(dt, true, "all cities of " + _crumbRC, rcId, 0);
    }

    // Column titles shown to the user (clear and short).
    private static string FriendlyHead(string col)
    {
        switch (col.ToLowerInvariant())
        {
            case "es_name": return "ES Name";
            case "es_phone": return "ES Phone";
            case "es_mail": return "ES Email";
            case "tent_capacity": return "Tent Capacity";
            default: return col.Replace("_", " ");
        }
    }

    private static string CxCell(object v)
    {
        string t = Txt(v).Trim();
        return t.Length == 0 ? "&ndash;" : HttpUtility.HtmlEncode(t);
    }

    // "13-Oct-2026 10:42 AM" + "by ES (name)" / "by RC (name)". byInfo = "ES|Name" from the log.
    // fromFile = true: no log row, the date is the PDF file's date and nobody is named.
    private static string CxWhen(object when, string byInfo, bool fromFile)
    {
        if (when == null || when == DBNull.Value) return "<span class=\"cx-na\">&ndash;</span>";
        DateTime d = Convert.ToDateTime(when);
        if (d == DateTime.MinValue) return "<span class=\"cx-na\">&ndash;</span>";

        string html = HttpUtility.HtmlEncode(d.ToString("dd-MMM-yyyy hh:mm tt"));

        if (fromFile)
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
