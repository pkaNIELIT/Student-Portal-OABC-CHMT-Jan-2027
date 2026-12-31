using DocumentFormat.OpenXml.Wordprocessing;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
//using EncryptDecryptPG;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
//using System.Web.Hosting;
using System.Web.UI;
using System.Web.UI.WebControls;
// The project also references DocumentFormat.OpenXml, which has its own "ListItem" and "TableCell": tell the compiler which ones this page means.
using ListItem = System.Web.UI.WebControls.ListItem;
using TableCell = System.Web.UI.WebControls.TableCell;
using CheckBox = System.Web.UI.WebControls.CheckBox;

public partial class RC_ExamCentreDashboard : System.Web.UI.Page
{
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    private const int CourseIdForStates = 7;

    // Collects the real error text from SendEmail / SendSms so it can be shown on the page.
    private string _sendErr = "";

    // Short reason (no technical detail) of the last SMS that failed, shown next to "SMS could not be sent".
    private string _lastSmsWhy = "";

    // Course levels enabled (flag = 1) for the HQ-authorised cycle, e.g. "O Level 'IT', A Level (IT)"
    private string _levelsText = "";

    Int32 loginUserNo = 0;

    // CSRF: ties the ViewState / event validation of this page copy to the logged-in session
    protected void Page_Init(object sender, EventArgs e)
    {
        if (Session["UserID"] != null) ViewStateUserKey = Session.SessionID;
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        // security headers: the page may only be framed by the portal itself (clickjacking)
        Response.AddHeader("X-Frame-Options", "SAMEORIGIN");
        Response.AddHeader("X-Content-Type-Options", "nosniff");

        // not logged in, or the login is not a Regional Center user -> back to the login page
        if (Session["UserID"] == null) { Response.Redirect("../Index.aspx"); return; }
        loginUserNo = Convert.ToInt32(Session["UserID"]);
        if (loginUserNo <= 0 || MyRcId() <= 0) { Response.Redirect("../Index.aspx"); return; }

        //if (loginUserNo != 904604 && loginUserNo != 904605)
        //{
        //    Response.Redirect("../Index.aspx");
        //    return;
        //}
        // one-time token of this page copy: a browser refresh (F5) re-sends the old Save POST with the old token, which is then refused
        if (ViewState["SaveTok"] == null) ViewState["SaveTok"] = Guid.NewGuid().ToString("N");

        if (!IsPostBack)
        {
            BindExamYearDropdown();
            ApplyAuthorizedCycle();
            BindStateDropdown();
            BindExamCentreTypeDropdown();
            phVenuePanel.Visible = false;
            string rcCode = GetRcCodeByUserId(loginUserNo);
            string rcName = GetRegionalCenterName(rcCode);

            litRCName.Text = "NIELIT " + (string.IsNullOrEmpty(rcName) ? "RC Login" : rcName);
        }
        else
        {
            lblSendLinkMsg.Visible = false;
            string cityCode = "";
            if (hdnCityCode != null && !string.IsNullOrEmpty(hdnCityCode.Value))
                cityCode = hdnCityCode.Value;
            else if (lblActiveCityCode != null)
                cityCode = lblActiveCityCode.Text.Trim();

            // the city code travels in a hidden field the browser can change: it must belong to THIS Regional Center
            if (!string.IsNullOrEmpty(cityCode) && !CityAllowed(cityCode))
            {
                if (hdnCityCode != null) hdnCityCode.Value = "";
                lblActiveCityCode.Text = "";
                hdnVenueId.Value = "0";
                cityCode = "";
            }

            if (!string.IsNullOrEmpty(cityCode) && !phPriorityPanel.Visible && !phDeletedPanel.Visible)
            {
                int m, y;
                if (TryGetExamSession(out m, out y))
                {
                    BindVenues();
                    phVenuePanel.Visible = true;
                }
            }
        }
    }
    #region HQ authorised exam cycle

    // Reads HQ_Auth_RC_to_find_Venue_in_Exam_Cycle. Returns true only when exactly ONE row has HQAuthRC = 1.
    private bool GetAuthorizedCycle(out int month, out int year, out string err)
    {
        month = 0; year = 0; err = "";
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT Exam_Month, Exam_Year, HQAuthRC, O, A, B, C FROM dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle", conn))
        {
            new SqlDataAdapter(cmd).Fill(dt);
        }

        List<DataRow> authRows = new List<DataRow>();
        foreach (DataRow r in dt.Rows)
            if (ToInt(r["HQAuthRC"]) == 1) authRows.Add(r);

        if (authRows.Count > 1)
        {
            err = "Configuration error: more than one exam cycle is enabled by HQ (HQAuthRC = 1). Please contact HQ.";
            return false;
        }
        if (authRows.Count == 0)
        {
            err = "Please contact HQ to enable the process.";
            return false;
        }

        month = ToInt(authRows[0]["Exam_Month"]);
        year = ToInt(authRows[0]["Exam_Year"]);
        if (month < 1 || month > 12 || year < 1900)
        {
            err = "HQ has enabled an invalid exam month/year. Please contact HQ.";
            return false;
        }

        // Levels with flag = 1 for this cycle; names come from CourseLevelDuration.QualFileCourseName
        DataRow ar = authRows[0];
        Dictionary<string, string> levelName = GetLevelNames();
        List<string> lv = new List<string>();
        if (ToInt(ar["O"]) == 1) lv.Add(levelName["O"]);
        if (ToInt(ar["A"]) == 1) lv.Add(levelName["A"]);
        if (ToInt(ar["B"]) == 1) lv.Add(levelName["B"]);
        if (ToInt(ar["C"]) == 1) lv.Add(levelName["C"]);
        _levelsText = string.Join(", ", lv.ToArray());
        return true;
    }

    // Level letter -> Course_ID in CourseLevelDuration
    private static readonly Dictionary<string, int> LevelCourseIds = new Dictionary<string, int>
    {
        { "O", 1 }, { "A", 2 }, { "B", 3 }, { "C", 4 }
    };

    // Latest QualFileCourseName (highest ID) for each level, in one query.
    // If the lookup fails or a course has no row, the old short labels are used, so the page never breaks.
    private Dictionary<string, string> GetLevelNames()
    {
        Dictionary<string, string> names = new Dictionary<string, string>
        {
            { "O", "O Level" }, { "A", "A Level" }, { "B", "B Level" }, { "C", "C Level" }
        };
        try
        {
            Dictionary<int, string> byCourse = new Dictionary<int, string>();
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT Course_ID, QualFileCourseName
                  FROM (SELECT Course_ID, QualFileCourseName,
                               ROW_NUMBER() OVER (PARTITION BY Course_ID ORDER BY ID DESC) AS rn
                        FROM CourseLevelDuration
                        WHERE Course_ID IN (1, 2, 3, 4, 1213)) x
                  WHERE rn = 1", conn))
            {
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read())
                        if (!r.IsDBNull(1)) byCourse[Convert.ToInt32(r[0])] = r.GetString(1).Trim();
            }
            foreach (KeyValuePair<string, int> kv in LevelCourseIds)
            {
                string n;
                if (byCourse.TryGetValue(kv.Value, out n) && n.Length > 0) names[kv.Key] = n;
            }
        }
        catch { /* keep the fallback labels */ }
        return names;
    }

    // Pre-fills + locks the dropdowns, enables/disables the Show button.
    private void ApplyAuthorizedCycle()
    {
        int m, y; string err;
        bool ok;
        try { ok = GetAuthorizedCycle(out m, out y, out err); }
        catch (Exception ex) { ok = false; m = 0; y = 0; err = "Could not read the HQ authorisation right now. Please try again or contact HQ."; System.Diagnostics.Trace.TraceError("ApplyAuthorizedCycle: " + ex); }

        if (ok)
        {
            ListItem mi = ddlExamMonth.Items.FindByValue(m.ToString());
            if (mi == null) { mi = new ListItem(GetExamCycleLabel(m), m.ToString()); ddlExamMonth.Items.Add(mi); }
            ddlExamMonth.ClearSelection(); mi.Selected = true;

            ListItem yi = ddlExamYear.Items.FindByValue(y.ToString());
            if (yi == null) { yi = new ListItem(y.ToString(), y.ToString()); ddlExamYear.Items.Add(yi); }
            ddlExamYear.ClearSelection(); yi.Selected = true;

            lblCourseLevel.Text = Server.HtmlEncode(_levelsText);
            lblCycleBanner.Text = "Course Level: <b>" + Server.HtmlEncode(_levelsText) + "</b> &nbsp;|&nbsp; Exam Cycle: <b>"
                                + GetExamCycleLabel(m) + " " + y + "</b>";
            lblCycleBanner.Visible = true;
            lblNoData.Visible = false;
        }
        else
        {
            lblCourseLevel.Text = "";
            lblCycleBanner.Visible = false;
            lblNoData.Text = Server.HtmlEncode(err);
            lblNoData.ForeColor = System.Drawing.Color.Red;
            lblNoData.Visible = true;
            divGrid.Visible = false;
        }

        ddlExamMonth.Enabled = false;
        ddlExamYear.Enabled = false;
        btnLoad.Enabled = ok;
    }

    #endregion

    #region Lookups

    private int _rcIdCached = -1;   // -1 = not read yet in this request, 0 = this login is not an RC user

    // Regional Center of the logged-in user (0 = none)
    private int MyRcId()
    {
        if (_rcIdCached < 0)
        {
            int? id = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
            _rcIdCached = id.HasValue ? id.Value : 0;
        }
        return _rcIdCached;
    }

    // true = this exam city belongs to the logged-in RC. Every city code that comes from the browser goes through this.
    private bool CityAllowed(string cityCode)
    {
        int rc = MyRcId();
        return rc > 0 && !string.IsNullOrWhiteSpace(cityCode) && CityBelongsToRc(cityCode.Trim(), rc);
    }

    // true = this venue sits in a city of the logged-in RC (a venue id from the browser must never be trusted alone)
    private bool VenueOwnedByMe(int venueId)
    {
        int rc = MyRcId();
        if (venueId <= 0 || rc <= 0) return false;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT COUNT(1) FROM Exam_Venues v
              INNER JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID
              WHERE v.Venue_ID = @id AND ec.Regional_Center_ID = @rc", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            cmd.Parameters.AddWithValue("@rc", rc);
            conn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    // Base address of consent links: web.config key ConsentBaseUrl (https only). Never taken from the request,
    // so a forged Host header can not put a foreign address into the link. "" = not configured.
    private string GetBaseUrl()
    {
        string cfg = (ConfigurationManager.AppSettings["ConsentBaseUrl"] ?? "").Trim().TrimEnd('/');
        return cfg.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? cfg : "";
    }

    // Full consent link of one venue (stored link, or built the same way as Save / Send). "" = cannot be built.
    private string VenueConsentLink(int venueId, string stored)
    {
        string baseUrl = GetBaseUrl();
        string link = (stored ?? "").Trim();
        if (link.Length == 0)
        {
            if (baseUrl.Length == 0 || venueId <= 0) return "";
            return baseUrl + ResolveUrl("~/HO/ExamCentreConsent.aspx") + "?v=" +
                   HttpUtility.UrlEncode(EncryptDecrypt.EncryptString(venueId.ToString()));
        }
        if (!link.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            link = baseUrl.Length > 0 ? baseUrl + link : "";
        return link;
    }

    // true = the RC clicked Finalize on this venue at least once (then it can never be deleted, even after Unfinalize)
    private bool WasEverFinalized(int venueId)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT ISNULL(RC_Ever_Finalized, 0) FROM Exam_Venues WHERE Venue_ID = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            conn.Open();
            return ToInt(cmd.ExecuteScalar()) == 1;
        }
    }

    private string GetRcCodeByUserId(int userId)
    {
        if (userId <= 0) return "";
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                "SELECT rc.Code FROM Regional_Center rc " +
                "INNER JOIN urm_user_master u ON u.user_ref_no = rc.ID " +
                "WHERE u.user_no = @UserID AND u.USER_TYPE = @ut";   // only a real RC login (USER_TYPE 5), not any user whose ref no matches
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@UserID", userId);
                cmd.Parameters.AddWithValue("@ut", UserTypeRC);
                conn.Open();
                object result = cmd.ExecuteScalar();
                return result != null && result != DBNull.Value ? result.ToString() : "";
            }
        }
    }

    private int? GetRegionalCenterId(string rcCode)
    {
        if (string.IsNullOrEmpty(rcCode)) return null;
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "SELECT ID FROM Regional_Center WHERE Code = @rc_code";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@rc_code", rcCode);
                conn.Open();
                object result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    return Convert.ToInt32(result);
            }
        }
        return null;
    }
    private string GetRegionalCenterName(string rcCode)
    {
        if (string.IsNullOrEmpty(rcCode)) return null;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "SELECT Name FROM Regional_Center WHERE Code = @rc_code";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@rc_code", rcCode);
                conn.Open();
                object result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    return result.ToString();
            }
        }
        return null;
    }
    private int? GetExamCentreId(string cityCode)
    {
        if (string.IsNullOrEmpty(cityCode)) return null;
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "SELECT id FROM Exam_Center WHERE Code = @city_code";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@city_code", cityCode);
                conn.Open();
                object result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    return Convert.ToInt32(result);
            }
        }
        return null;
    }

    private int? GetStateIdByCityCode(string cityCode)
    {
        if (string.IsNullOrEmpty(cityCode)) return null;
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "SELECT State_ID FROM Exam_Center WHERE Code = @city_code";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@city_code", cityCode);
                conn.Open();
                object result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    return Convert.ToInt32(result);
            }
        }
        return null;
    }

    private string GetCityNameByCode(string cityCode)
    {
        if (string.IsNullOrWhiteSpace(cityCode)) return "";
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "SELECT Name FROM Exam_Center WHERE Code = @city_code";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@city_code", cityCode.Trim());
                conn.Open();
                object result = cmd.ExecuteScalar();
                return result != null && result != DBNull.Value
                    ? result.ToString().Trim().ToUpperInvariant()
                    : "";
            }
        }
    }

    // true = this exam city (code) belongs to the given Regional Center. The city code of a button comes from the browser, so it is checked here.
    private bool CityBelongsToRc(string cityCode, int rcId)
    {
        if (string.IsNullOrWhiteSpace(cityCode) || rcId <= 0) return false;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT COUNT(1) FROM Exam_Center WHERE Code = @code AND Regional_Center_ID = @rc", conn))
        {
            cmd.Parameters.AddWithValue("@code", cityCode.Trim());
            cmd.Parameters.AddWithValue("@rc", rcId);
            conn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    #endregion

    #region Dropdowns

    private void BindExamYearDropdown()
    {
        ddlExamYear.Items.Clear();
        ddlExamYear.Items.Add(new ListItem("-- Select --", "0"));
        int currentYear = DateTime.Now.Year;
        for (int y = currentYear + 1; y >= currentYear - 10; y--)
            ddlExamYear.Items.Add(new ListItem(y.ToString(), y.ToString()));
    }

    private void BindExamCentreTypeDropdown()
    {
        ddlExamCentreType.Items.Clear();
        ddlExamCentreType.Items.Add(new ListItem("-- Select --", "0"));
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "SELECT ID, Name FROM Exam_Centre_Type ORDER BY ID";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                        ddlExamCentreType.Items.Add(
                            new ListItem(rdr["Name"].ToString(), rdr["ID"].ToString()));
                }
            }
        }
    }

    // ---- Exam Centre for (Levels): rule of each level comes from Exam_Centre_Type (columns O, A14, A510, B, C) ----
    //   1    = ticked and locked (RC can only see it)
    //   0    = RC can tick / untick it
    //   NULL = locked and unticked (RC can only see it)
    // Returned as: 1, 0, or -1 for NULL. Order: O, A14, A510, B, C.
    private int[] GetLevelRules(int typeId)
    {
        int[] r = { -1, -1, -1, -1, -1, -1 };
        if (typeId <= 0) return r;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("SELECT O, A14, A510, B, C, T FROM Exam_Centre_Type WHERE ID = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", typeId);
            conn.Open();
            using (SqlDataReader rdr = cmd.ExecuteReader())
            {
                if (rdr.Read())
                    for (int i = 0; i < 6; i++)
                        r[i] = rdr.IsDBNull(i) ? -1 : ToInt(rdr[i]);
            }
        }
        return r;
    }

    // The five level boxes in the order: O, A (1-4), A (5-10), B, C
    private CheckBox[] LevelBoxes()
    {
        return new CheckBox[] { chkLevelO, chkLevelA14, chkLevelA510, chkLevelB, chkLevelC, chkLevelT };
    }

    // Which Exam_Centre_Type rule (index of GetLevelRules: O, A14, A510, B, C) each of the 5 boxes follows.
    // Every box has its own column now.
    private static readonly int[] BoxRule = { 0, 1, 2, 3, 4, 5 };

    // Ticks / locks the five level boxes for the given type and shows / hides the whole "Exam Centre for (Levels)" block.
    // keepTicks = true: a box that was already free keeps the RC's tick (used when only the type changes).
    private void ApplyLevelRules(int typeId, bool keepTicks)
    {
        CheckBox[] boxes = LevelBoxes();
        bool[] wasFree = new bool[boxes.Length];
        for (int i = 0; i < boxes.Length; i++) wasFree[i] = boxes[i].Enabled;

        int[] rule = GetLevelRules(typeId);
        for (int i = 0; i < boxes.Length; i++)
        {
            int rl = rule[BoxRule[i]];
            if (rl == 1) { boxes[i].Checked = true; boxes[i].Enabled = false; }
            else if (rl == 0) { boxes[i].Checked = keepTicks && wasFree[i] && boxes[i].Checked; boxes[i].Enabled = true; }
            else { boxes[i].Checked = false; boxes[i].Enabled = false; }

            // every level is always shown; NULL in Exam_Centre_Type = shown disabled and unticked (RC cannot change it)
            boxes[i].Visible = true;
        }

        // the Levels block appears only after an Exam Centre Type is chosen
        pnlLevels.Style["display"] = typeId > 0 ? "block" : "none";
        lblNoLevels.Visible = false;
    }

    protected void ddlExamCentreType_SelectedIndexChanged(object sender, EventArgs e)
    {
        int t;
        int.TryParse(ddlExamCentreType.SelectedValue, out t);
        ApplyLevelRules(t, true);
        BindVenues();
        phVenuePanel.Visible = true;
    }

    private void BindStateDropdown()
    {
        ddlState.Items.Clear();
        ddlState.Items.Add(new ListItem("-- Select --", "0"));

        int? rcId = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
        if (!rcId.HasValue)
        {
            ddlState.Enabled = true;
            BindDistrictDropdown(0);
            return;
        }

        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT L.ID, L.Name
                  FROM Location L
                  WHERE L.Location_Type_ID = 2
                    AND L.ID IN (
                        SELECT cws.State_id
                        FROM course_wise_state cws
                        WHERE cws.course_id = @course_id
                          AND cws.regional_center_id = @rc_id
                    )
                  ORDER BY L.Name";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@course_id", CourseIdForStates);
                cmd.Parameters.AddWithValue("@rc_id", rcId.Value);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }

        foreach (DataRow row in dt.Rows)
            ddlState.Items.Add(new ListItem(row["Name"].ToString(), row["ID"].ToString()));

        if (dt.Rows.Count == 1)
        {
            ddlState.SelectedValue = dt.Rows[0]["ID"].ToString();
            ddlState.Enabled = false;
            BindDistrictDropdown(Convert.ToInt32(dt.Rows[0]["ID"]));
        }
        else
        {
            ddlState.Enabled = true;
            BindDistrictDropdown(0);
        }
    }

    private void BindDistrictDropdown(int stateId)
    {
        ddlDistrict.Items.Clear();
        ddlDistrict.Items.Add(new ListItem("-- Select --", "0"));
        if (stateId <= 0) return;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT L.ID, L.Name
                  FROM Location L
                  WHERE L.Location_Type_ID = 4
                    AND L.Parent_ID = @state_id
                  ORDER BY L.Name";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@state_id", stateId);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                        ddlDistrict.Items.Add(
                            new ListItem(rdr["Name"].ToString(), rdr["ID"].ToString()));
                }
            }
        }
    }

    protected void ddlState_SelectedIndexChanged(object sender, EventArgs e)
    {
        int stateId;
        if (int.TryParse(ddlState.SelectedValue, out stateId) && stateId > 0)
            BindDistrictDropdown(stateId);
        else
            BindDistrictDropdown(0);
    }

    #endregion

    #region Venue code

    private static readonly Random _rnd = new Random();

    // Identity of a "city" inside Exam_Venues = Rc_ID + State_Id + City name (NOT Exam_Centre_ID).
    private void GetVenueScope(string cityCode, out int? rcId, out int? stateId, out string cityName)
    {
        rcId = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
        stateId = GetStateIdByCityCode(cityCode);
        cityName = GetCityNameByCode(cityCode);
    }

    // Row (identity ID) of an OLD venue (is_old = 1, earlier exam cycle) of this Rc_ID + State_Id + City that owns venueCode. 0 = none.
    private int FindOldVenueRowId(string venueCode, string cityCode, int examCentreId, int examMonth, int examYear)
    {
        int? rcId, stateId; string cityName;
        GetVenueScope(cityCode, out rcId, out stateId, out cityName);
        if (!rcId.HasValue || !stateId.HasValue || string.IsNullOrEmpty(cityName)) return 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
                    @"SELECT TOP 1 v.ID FROM Exam_Venues v
              WHERE v.is_old = 1 AND v.Rc_ID = @rc AND v.State_Id = @st
                AND UPPER(LTRIM(RTRIM(v.City))) IN (@city, @cityFull)
                AND LTRIM(RTRIM(v.Venue_Code)) = @code
                AND (v.Venue_ID IS NULL OR ISNULL(v.Exam_Month, 0) <> @m OR ISNULL(v.Exam_Year, 0) <> @y)
              ORDER BY v.ID DESC", conn))
        {
            cmd.Parameters.AddWithValue("@rc", rcId.Value);
            cmd.Parameters.AddWithValue("@st", stateId.Value);
            cmd.Parameters.AddWithValue("@city", cityName.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@cityFull", (cityName.Trim() + " (" + cityCode.Trim() + ")").ToUpperInvariant());
            cmd.Parameters.AddWithValue("@code", venueCode.Trim());
            cmd.Parameters.AddWithValue("@m", examMonth);
            cmd.Parameters.AddWithValue("@y", examYear);
            conn.Open();
            object o = cmd.ExecuteScalar();
            return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
        }
    }

    /// <summary>
    /// Venue code for a NEW venue. A "city" is identified by Rc_ID + State_Id + City name of Exam_Venues
    /// (Exam_Centre_ID is NOT used). Order:
    ///   1) FIRST venue: venue_code of the row with is_old = 1 AND FirstFill = 1
    ///   2) next venues: RANDOM venue_code of the other rows with is_old = 1 (FirstFill = 0, not yet used in this cycle)
    ///   3) no old code left: 5 letters = first 3 letters of the CITY CODE + 2 RANDOM letters picked from the CITY NAME
    ///      (AIZWAL / MZAAL -> MZAAW). A generated code never repeats ANY code of Exam_Venues.
    /// "Used" = a venue of this Rc_ID + State_Id + City already has that code in the current exam month + year (active or deleted).
    /// preferred = code already shown on the form; kept if it is still free (so the saved code = the shown code).
    /// </summary>
    private string GenerateVenueCode(string cityCode, int? examCentreId, int examMonth, int examYear, string preferred = null)
    {
        if (string.IsNullOrWhiteSpace(cityCode))
            return "";

        cityCode = cityCode.Trim().ToUpperInvariant();

        int? rcId, stateId; string cityName;
        GetVenueScope(cityCode, out rcId, out stateId, out cityName);

        var nameLetters = new List<char>();
        if (!string.IsNullOrEmpty(cityName))
            foreach (char c in cityName)
                if (char.IsLetter(c)) nameLetters.Add(char.ToUpperInvariant(c));

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // used by this Rc_ID + State_Id + City in THIS exam cycle
        var oldCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // old pool: is_old = 1 of this Rc_ID + State_Id + City
        var allCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // every code of the table (any city / cycle)
        string firstFill = "";
        string prefix = cityCode.Length >= 3 ? cityCode.Substring(0, 3) : cityCode.PadRight(3, 'X');
        bool hasScope = rcId.HasValue && stateId.HasValue && !string.IsNullOrEmpty(cityName);

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();

            if (hasScope)
            {
                // codes already used by this city in the current exam cycle (active or deleted)
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT DISTINCT LTRIM(RTRIM(venue_code)) FROM Exam_Venues
                                          WHERE Rc_ID = @rc AND State_Id = @st AND UPPER(LTRIM(RTRIM(City))) IN (@city, @cityFull)
                        AND exam_month = @m AND exam_year = @y AND Venue_ID IS NOT NULL
                        AND ISNULL(LTRIM(RTRIM(venue_code)), '') <> ''", conn))
                {
                    cmd.Parameters.AddWithValue("@rc", rcId.Value);
                    cmd.Parameters.AddWithValue("@st", stateId.Value);
                    cmd.Parameters.AddWithValue("@city", cityName.Trim().ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@cityFull", (cityName.Trim() + " (" + cityCode + ")").ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@m", examMonth);
                    cmd.Parameters.AddWithValue("@y", examYear);
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read()) existing.Add(r.GetString(0));
                }

                // old pool of this city: is_old = 1 ; FirstFill = 1 marks the first code
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT LTRIM(RTRIM(Venue_Code)), ISNULL(FirstFill, 0) FROM Exam_Venues
                        WHERE is_old = 1 AND Rc_ID = @rc AND State_Id = @st AND UPPER(LTRIM(RTRIM(City))) IN (@city, @cityFull)
                        AND ISNULL(LTRIM(RTRIM(Venue_Code)), '') <> ''
                      ORDER BY ID", conn))
                {
                    cmd.Parameters.AddWithValue("@rc", rcId.Value);
                    cmd.Parameters.AddWithValue("@st", stateId.Value);
                    cmd.Parameters.AddWithValue("@city", cityName.Trim().ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@cityFull", (cityName.Trim() + " (" + cityCode + ")").ToUpperInvariant());
                   
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read())
                        {
                            string code = r.GetString(0);
                            oldCodes.Add(code);
                            if (firstFill.Length == 0 && ToInt(r[1]) == 1) firstFill = code;
                        }
                }
            }

            // all codes of the table - used only by step 3, so a generated code is unique everywhere
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT DISTINCT LTRIM(RTRIM(venue_code)) FROM Exam_Venues
                  WHERE ISNULL(LTRIM(RTRIM(venue_code)), '') <> ''", conn))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) allCodes.Add(r.GetString(0));
        }

        // keep the code already shown on the form if it is still valid
        string pf = string.IsNullOrWhiteSpace(preferred) ? "" : preferred.Trim();

        // 1) first venue -> old code with FirstFill = 1
        if (firstFill.Length > 0 && !existing.Contains(firstFill))
        {
            return firstFill;
        }

        // 2) next venues -> random unused old code (is_old = 1, FirstFill = 0) of this city
        if (pf.Length > 0 && oldCodes.Contains(pf) && !existing.Contains(pf)) return pf;
        var free = new List<string>();
        foreach (string c in oldCodes)
            if (!existing.Contains(c) && !c.Equals(firstFill, StringComparison.OrdinalIgnoreCase)) free.Add(c);
        if (free.Count > 0)
        {
            lock (_rnd) { return free[_rnd.Next(free.Count)]; }
        }

        // 3) no old code left -> GenerateVenueCode: 3 letters of city code + 2 random letters of city name (5 letters)
        existing.UnionWith(oldCodes);
        existing.UnionWith(allCodes);

        if (cityCode.Length == 5 && !existing.Contains(cityCode))
            return cityCode;

        if (pf.Length == 5 && pf.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !existing.Contains(pf))
            return pf;   // a step-3 code shown earlier that is still unused

        if (nameLetters.Count > 0)
        {
            // random picks from the city name
            for (int i = 0; i < 500; i++)
            {
                char a, b;
                lock (_rnd) { a = nameLetters[_rnd.Next(nameLetters.Count)]; b = nameLetters[_rnd.Next(nameLetters.Count)]; }
                string candidate = prefix + a + b;
                if (!existing.Contains(candidate)) return candidate;
            }
            // random picks kept colliding: walk every pair of city-name letters
            foreach (char a in nameLetters)
                foreach (char b in nameLetters)
                {
                    string candidate = prefix + a + b;
                    if (!existing.Contains(candidate)) return candidate;
                }
        }

        // city name exhausted: any A-Z pair
        for (char a = 'A'; a <= 'Z'; a++)
            for (char b = 'A'; b <= 'Z'; b++)
            {
                string candidate = prefix + a + b;
                if (!existing.Contains(candidate)) return candidate;
            }

        string last;
        do { last = prefix + DateTime.Now.ToString("mmss"); } while (existing.Contains(last));
        return last;
    }

    private void SetVenueCodeTextBox(string cityCode)
    {
        SetVenueCodeTextBox(cityCode, null);
    }

    private void SetVenueCodeTextBox(string cityCode, string preferred)
    {
        txtVenueCode.Enabled = false;
        // safety: "AURANGABAD (MHAUR)" -> "MHAUR"
        if (!string.IsNullOrEmpty(cityCode))
        {
            int o = cityCode.LastIndexOf('('), c = cityCode.LastIndexOf(')');
            if (o >= 0 && c > o) cityCode = cityCode.Substring(o + 1, c - o - 1);
        }
        if (string.IsNullOrWhiteSpace(cityCode))
        {
            txtVenueCode.Text = "";
            return;
        }

        int examMonth, examYear;
        if (!TryGetExamSession(out examMonth, out examYear))
        {
            txtVenueCode.Text = cityCode.Trim().ToUpperInvariant();
            return;
        }

        // The code shown is only a PREVIEW. It is remembered in the session per city + exam cycle, so clicking
        // View / Add Venues, Add Venue, Show etc. again shows the SAME code. It changes only after a venue is really saved.
        string cacheKey = VenueCodeCacheKey(cityCode, examMonth, examYear);
        if (string.IsNullOrWhiteSpace(preferred))
            preferred = Session[cacheKey] as string;

        int? examCentreId = GetExamCentreId(cityCode);
        string code = GenerateVenueCode(cityCode, examCentreId, examMonth, examYear, preferred);
        txtVenueCode.Text = code;
        Session[cacheKey] = code;
    }

    private string VenueCodeCacheKey(string cityCode, int examMonth, int examYear)
    {
        return "VenueCodePreview|" + loginUserNo + "|" + cityCode.Trim().ToUpperInvariant() + "|" + examMonth + "|" + examYear;
    }

    // Called after a venue is really saved: the next Add Venue then gets the next code.
    private void ClearVenueCodePreview(string cityCode)
    {
        int m, y;
        if (string.IsNullOrWhiteSpace(cityCode) || !TryGetExamSession(out m, out y)) return;
        Session.Remove(VenueCodeCacheKey(cityCode, m, y));
    }

    #endregion

    protected void btnLoad_Click(object sender, EventArgs e)
    {
        // Always re-check HQ authorisation on the server (a disabled button can be bypassed)
        int examMonth, examYear; string authErr;
        if (!GetAuthorizedCycle(out examMonth, out examYear, out authErr))
        {
            ApplyAuthorizedCycle();      // shows the error + disables Show
            return;
        }
        Session["exam_month"] = examMonth;
        Session["exam_year"] = examYear;
        _frozenFlag = -1;   // sitting may have changed - re-read the HO freeze status
        _frozenByRcFlag = -1;
        lblFreezeMsg.Visible = false;
        phVenuePanel.Visible = false;
        phPriorityPanel.Visible = false;
        phDeletedPanel.Visible = false;
        hdnPrefId.Value = "";
        hdnVenueId.Value = "0";
        if (hdnCityCode != null) hdnCityCode.Value = "";
        ClearVenueForm();
        BindCityPreferenceGrid(examMonth, examYear);
    }

    // Stored procedures that return the centres ENABLED for the selected exam cycle (for one RC)
    // together with the max applied count per session.
    private const string SpLastCyclesEnabled = "usp_GetMaxApplied_LastCycles_EnabledCentres";
    private const string SpCurrentCycleEnabled = "usp_GetMaxApplied_CurrentCycle_EnabledCentres";

    // O, A (1-4), A (5-10), B, C and CHMTO come from ONE procedure, in two calls:
    //   @Mode = 'LAST'    : max over the N exam cycles before the selected cycle (N = Last_Cycle_Count of the HQ setting)
    //   @Mode = 'CURRENT' : the selected cycle itself (current filled)
    private const string SpDashboardLevels = "usp_RC_Dashboard_ExamCenterLevelCounts";

    // Module-wise candidate detail (button "View Complete Candidate Detail"): one row per centre, one column per module.
    private const string SpModulePivot = "usp_GetModuleCountDynamicPivot";

    // Column names returned by SpDashboardLevels, in the order of LevelPart.Idx (0..4) + CHMTO (index 5)
    private static readonly string[] DashLevelCols =
    {
        "O Level", "A14( A level First 4 papers)", "A510( A level 5 to 10 papers)", "B Level", "C Level",
        "CHMTO Level"
    };

    // One line of the level table. Flag = the HQ flag column (O, A, B, C) that switches it on; A is shown as two parts.
    // Pivot = value of @level_code_re of usp_GetModuleCountDynamicPivot (O, a14, a510, B, C).
    private sealed class LevelPart
    {
        public string Key, ShortLabel, LongLabel, Flag, Pivot;
        public int Idx;
        public LevelPart(string key, string shortLabel, string longLabel, string flag, int idx, string pivot)
        {
            Key = key; ShortLabel = shortLabel; LongLabel = longLabel; Flag = flag; Idx = idx; Pivot = pivot;
        }
    }

    private static readonly LevelPart[] LevelParts =
    {
        new LevelPart("O",    "O",        "O Level",                     "O", 0, "O"),
        new LevelPart("A14",  "A (1-4)",  "A Level - first 4 papers",    "A", 1, "a14"),
        new LevelPart("A510", "A (5-10)", "A Level - papers 5 to 10",    "A", 2, "a510"),
        new LevelPart("B",    "B",        "B Level",                     "B", 3, "B"),
        new LevelPart("C",    "C",        "C Level",                     "C", 4, "C"),
        new LevelPart("CHMTO", "CHMT",    "CHMT 'O' Level",              "", 5, "CHMTO")
    };

    // Reads usp_RC_Dashboard_ExamCenterLevelCounts: centre code -> { O, A14, A510, B, C, CHMTO }
    private static void ReadDashboardLevels(SqlCommand cmd, Dictionary<string, int[]> into)
    {
        using (SqlDataReader r = cmd.ExecuteReader())
            while (r.Read())
            {
                object codeObj = r["Candidate First City Choice Code"];
                if (codeObj == null || codeObj == DBNull.Value) continue;
                string code = Convert.ToString(codeObj).Trim();
                if (code.Length == 0) continue;

                int[] v;
                if (!into.TryGetValue(code, out v)) { v = new int[DashLevelCols.Length]; into[code] = v; }
                for (int i = 0; i < DashLevelCols.Length; i++)
                    v[i] = Math.Max(v[i], ToInt(r[DashLevelCols[i]]));
            }
    }

    private static void AppendLevelRow(StringBuilder sb, string label, int last, int cur, string detailHtml)
    {
        sb.Append("<tr class='lt-row'><td class='lvl-name'>").Append(HttpUtility.HtmlEncode(label))
          .Append("</td><td>").Append(last)
          .Append(cur > last ? "</td><td class='lvl-over'>" : "</td><td>").Append(cur)
          .Append("</td><td>").Append(detailHtml).Append("</td></tr>");
    }

    // last / cur = 6 values: O, A (1-4), A (5-10), B, C, CHMT
    private static string BuildLevelHtml(string levelColumns, int lastCycles, int[] last, int[] cur, string cityCode, string cycleText)
    {
        if (last == null) last = new int[6];
        if (cur == null) cur = new int[6];

        StringBuilder sb = new StringBuilder();
        sb.Append("<table class='lvl-tbl'><tr><th>Level</th><th>Last ").Append(lastCycles)
          .Append(" Exams (Max Capacity)</th><th>Current Per Session Max Capacity<br/>" + HttpUtility.HtmlEncode(cycleText) + "</th><th>Detail</th></tr>");
        foreach (LevelPart p in LevelParts)
        {
            if (p.Pivot == "CHMTO") continue;   // CHMT is added below, it is always shown
            if (("," + levelColumns + ",").IndexOf("," + p.Flag + ",", StringComparison.Ordinal) < 0) continue;
            string det = "<a href='#' class='lvl-detail' title='View Complete Candidate Detail' onclick=\"return openCandDetail('" +
                HttpUtility.HtmlAttributeEncode(HttpUtility.JavaScriptStringEncode(cityCode)) + "','" + p.Pivot + "');\">View Detail</a>";
            AppendLevelRow(sb, p.ShortLabel, last[p.Idx], cur[p.Idx], det);
        }
        LevelPart chm = LevelParts[5];
        string chmDet = "<a href='#' class='lvl-detail' title='View Complete Candidate Detail' onclick=\"return openCandDetail('" +
            HttpUtility.HtmlAttributeEncode(HttpUtility.JavaScriptStringEncode(cityCode)) + "','" + chm.Pivot + "');\">View Detail</a>";
        AppendLevelRow(sb, chm.ShortLabel, last[5], cur[5], chmDet);
        return sb.Append("</table>").ToString();
    }

    // Defaults for "Per Session (Max)", used only when HQ_Auth_RC_to_find_Venue_in_Exam_Cycle has no row for the month/year.
    private const string DefaultPerSessionMaxColumns = "A,B,C,O";
    private const int DefaultPerSessionMaxLastExams = 3;

    /// <summary>
    /// Reads the settings for the given exam month + year from HQ_Auth_RC_to_find_Venue_in_Exam_Cycle:
    ///   columns    = the levels whose flag (O, A, B, C, T) is 1, e.g. "O,A,B,C"
    ///   lastCycles = Last_Cycle_Count
    /// Row not found -> defaults. Row found but no level flagged -> columns = "" (nothing to count).
    /// </summary>
    private void GetPerSessionMaxSettings(int examMonth, int examYear, out string columns, out int lastCycles)
    {
        columns = DefaultPerSessionMaxColumns;
        lastCycles = DefaultPerSessionMaxLastExams;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT TOP 1 O, A, B, C,  Last_Cycle_Count
              FROM dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
              WHERE Exam_Month = @m AND Exam_Year = @y
              ORDER BY HQAuthRC DESC, Created_ON DESC", conn))
        {
            cmd.Parameters.AddWithValue("@m", examMonth);
            cmd.Parameters.AddWithValue("@y", examYear);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) return;   // no row for this cycle -> defaults

                List<string> cols = new List<string>();
                if (ToInt(r["O"]) == 1) cols.Add("O");
                if (ToInt(r["A"]) == 1) cols.Add("A");
                if (ToInt(r["B"]) == 1) cols.Add("B");
                if (ToInt(r["C"]) == 1) cols.Add("C");
                columns = string.Join(",", cols.ToArray());

                int n = r["Last_Cycle_Count"] == DBNull.Value ? 0 : ToInt(r["Last_Cycle_Count"]);
                lastCycles = n > 0 ? n : DefaultPerSessionMaxLastExams;
            }
        }
    }

    private void BindCityPreferenceGrid(int examMonth, int examYear)
    {
        if (examMonth < 1 || examMonth > 12 || examYear < 1900)
        {
            divGrid.Visible = false;
            lblNoData.Text = "Please select a valid Exam Month and Exam Year.";
            lblNoData.Visible = true;
            return;
        }
        loginUserNo = ToInt(Session["UserID"]);
        string rcCode = GetRcCodeByUserId(loginUserNo);
        int? rcId = GetRegionalCenterId(rcCode);
        if (string.IsNullOrEmpty(rcCode) || !rcId.HasValue)
        {
            lblNoData.Text = "Regional Centre not set for this user.";
            lblNoData.Visible = true;
            divGrid.Visible = false;
            return;
        }

        DataTable dt = BuildCityPreferenceTable(rcId.Value, examMonth, examYear);

        if (dt.Rows.Count > 0)
        {
            divGrid.Visible = true;
            lblNoData.Visible = false;
            gvCityPreference.AllowPaging = false;
            gvCityPreference.DataSource = dt;
            gvCityPreference.DataBind();
        }
        else
        {
            divGrid.Visible = false;
            lblNoData.Text = "No exam centres are enabled for this RC for the selected exam cycle.";
            lblNoData.Visible = true;
        }
    }

    /// <summary>
    /// One row per exam centre (city) enabled for this RC and exam cycle:
    /// pref_id, city_id, city_code, city_name, PerSessionMaxLast3, PerSessionMaxCurrent, LevelHtml.
    /// </summary>
    private DataTable BuildCityPreferenceTable(int regionalCenterId, int examMonth, int examYear)
    {
        DataTable dt = new DataTable();
        dt.Columns.Add("pref_id", typeof(int));
        dt.Columns.Add("city_id", typeof(int));
        dt.Columns.Add("city_code", typeof(string));
        dt.Columns.Add("city_name", typeof(string));
        dt.Columns.Add("PerSessionMaxLast3", typeof(int));
        dt.Columns.Add("PerSessionMaxCurrent", typeof(int));
        dt.Columns.Add("LevelHtml", typeof(string));

        // Levels (flag = 1) and Last_Cycle_Count for THIS exam month + year
        string levelColumns; int lastCycles;
        GetPerSessionMaxSettings(examMonth, examYear, out levelColumns, out lastCycles);

        // No level flagged -> the procedures still list the enabled centres (called with all levels), but counts show 0
        bool noLevels = levelColumns.Length == 0;
        string callColumns = noLevels ? DefaultPerSessionMaxColumns : levelColumns;

        Dictionary<int, int> last3 = new Dictionary<int, int>();
        Dictionary<int, int> current = new Dictionary<int, int>();
        Dictionary<int, string> codeById = new Dictionary<int, string>();
        Dictionary<int, string> nameById = new Dictionary<int, string>();
        Dictionary<string, int[]> dashLast = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);   // O, A14, A510, B, C, CHMTO
        Dictionary<string, int[]> dashCur = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();

            using (SqlCommand cmd = new SqlCommand(SpLastCyclesEnabled, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                cmd.Parameters.AddWithValue("@ExamYear", examYear);
                cmd.Parameters.AddWithValue("@SelectedColumns", callColumns);
                cmd.Parameters.AddWithValue("@TopCycles", lastCycles);
                cmd.Parameters.AddWithValue("@RegionalCenterID", regionalCenterId);
                ReadEnabledCentres(cmd, last3, codeById);
            }

            using (SqlCommand cmd = new SqlCommand(SpCurrentCycleEnabled, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                cmd.Parameters.AddWithValue("@ExamYear", examYear);
                cmd.Parameters.AddWithValue("@SelectedColumns", callColumns);
                cmd.Parameters.AddWithValue("@RegionalCenterID", regionalCenterId);
                ReadEnabledCentres(cmd, current, codeById);
            }

            // O, A (1-4), A (5-10), B, C, CHMTO : last N cycles (N = Last_Cycle_Count of the HQ setting) and the current cycle
            using (SqlCommand cmd = new SqlCommand(SpDashboardLevels, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.AddWithValue("@ExamYear", examYear);
                cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                cmd.Parameters.AddWithValue("@Mode", "LAST");
                cmd.Parameters.AddWithValue("@TopCycles", lastCycles);
                cmd.Parameters.AddWithValue("@RegionalCenterID", regionalCenterId);
                ReadDashboardLevels(cmd, dashLast);
            }

            using (SqlCommand cmd = new SqlCommand(SpDashboardLevels, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.AddWithValue("@ExamYear", examYear);
                cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                cmd.Parameters.AddWithValue("@Mode", "CURRENT");
                cmd.Parameters.AddWithValue("@RegionalCenterID", regionalCenterId);
                ReadDashboardLevels(cmd, dashCur);
            }

            // city names for the grid ("NAME (CODE)")
            using (SqlCommand cmd = new SqlCommand("SELECT id, Name FROM Exam_Center", conn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                    if (!r.IsDBNull(1)) nameById[Convert.ToInt32(r[0])] = r.GetString(1).Trim().ToUpperInvariant();
            }
        }

        // both procedures list the same enabled centres; union is just a safety net
        HashSet<int> cityIds = new HashSet<int>(last3.Keys);
        cityIds.UnionWith(current.Keys);

        foreach (int cityId in cityIds)
        {
            string code;
            if (!codeById.TryGetValue(cityId, out code) || string.IsNullOrWhiteSpace(code)) continue;
            string name;
            if (!nameById.TryGetValue(cityId, out name)) name = code;
            int v3, vc;
            int[] x;

            // 6 values per city: O, A (1-4), A (5-10), B, C, CHMTO (all from usp_RC_Dashboard_ExamCenterLevelCounts)
            int[] la = new int[6];
            int[] cu = new int[6];
            if (dashLast.TryGetValue(code.Trim(), out x)) Array.Copy(x, la, 6);
            if (dashCur.TryGetValue(code.Trim(), out x)) Array.Copy(x, cu, 6);

            DataRow row = dt.NewRow();
            row["pref_id"] = cityId;                 // grid key; real priority is set later via Set Priority
            row["city_id"] = cityId;
            row["city_code"] = code.Trim();
            row["city_name"] = name;
            row["PerSessionMaxLast3"] = !noLevels && last3.TryGetValue(cityId, out v3) ? v3 : 0;
            row["PerSessionMaxCurrent"] = !noLevels && current.TryGetValue(cityId, out vc) ? vc : 0;
            row["LevelHtml"] = BuildLevelHtml(levelColumns, lastCycles, la, cu, code.Trim(), ShortCycle(new DateTime(examYear, examMonth, 1)));
            dt.Rows.Add(row);
        }

        DataView dv = dt.DefaultView;
        dv.Sort = "city_name ASC, city_code ASC";
        return dv.ToTable();
    }

    // Reads Exam_Center_City_ID / City_Code / Max_Candidate_Applied_Count from the *_EnabledCentres procedures.
    private static void ReadEnabledCentres(SqlCommand cmd, Dictionary<int, int> counts, Dictionary<int, string> codeById)
    {
        using (SqlDataReader r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                if (r["Exam_Center_City_ID"] == DBNull.Value) continue;
                int cityId = Convert.ToInt32(r["Exam_Center_City_ID"]);
                counts[cityId] = r["Max_Candidate_Applied_Count"] == DBNull.Value
                    ? 0 : Convert.ToInt32(r["Max_Candidate_Applied_Count"]);
                if (r["City_Code"] != DBNull.Value) codeById[cityId] = Convert.ToString(r["City_Code"]);
            }
        }
    }

    #region View Complete Candidate Detail (module-wise, usp_GetModuleCountDynamicPivot)

    // Runs usp_GetModuleCountDynamicPivot for ONE exam date + centre code + level part (O, a14, a510, B, C)
    // and returns module short name -> candidate count. The procedure builds its columns from the data, so it
    // throws when there is no candidate at all for that date / centre / level: that is treated as "no data".
    private static Dictionary<string, int> RunModulePivot(SqlConnection conn, DateTime examDate, string cityCode, string levelParam)
    {
        Dictionary<string, int> res = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using (SqlCommand cmd = new SqlCommand(SpModulePivot, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.Add("@exam_dt", SqlDbType.Date).Value = examDate.Date;
                cmd.Parameters.Add("@cntr_cd1", SqlDbType.VarChar, 50).Value = cityCode;
                cmd.Parameters.Add("@level_code_re", SqlDbType.VarChar, 10).Value = levelParam;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                        for (int i = 0; i < r.FieldCount; i++)
                        {
                            string n = r.GetName(i);
                            if (n.Equals("cntr_cd1", StringComparison.OrdinalIgnoreCase) ||
                                n.Equals("Total_Count", StringComparison.OrdinalIgnoreCase)) continue;
                            res[n] = ToInt(r[i]);
                        }
                }
            }
        }
        catch (SqlException ex)
        {
            System.Diagnostics.Trace.TraceWarning("Module pivot " + examDate.ToString("yyyy-MM-dd") + " / " + cityCode + " / " + levelParam + ": " + ex.Message);
        }
        return res;
    }

    private static string ShortCycle(DateTime d)
    {
        return (d.Month == 1 ? "Jan" : d.Month == 7 ? "Jul" : d.ToString("MMM")) + " " + d.Year;
    }

    // Opens a pop-up with the module-wise counts of one city: for each level part (O, A 1-4, A 5-10, B, C) the last N cycles
    // (one column per cycle + the max) and the current cycle.
    private void ShowCandidateDetail(string cityCode, string levelParam)
    {
        int m, y;
        if (!TryGetExamSession(out m, out y))
        {
            ShowRowMessage("Please click Show and select Exam Month / Year first.", false);
            return;
        }

        int? rcId = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
        if (!rcId.HasValue || !CityBelongsToRc(cityCode, rcId.Value))
        {
            ShowRowMessage("This exam city does not belong to your Regional Center.", false);
            return;
        }
        cityCode = cityCode.Trim();

        // the level comes from the browser: accept only a known level part (O, a14, a510, B, C)
        LevelPart part = null;
        foreach (LevelPart p in LevelParts)
            if (string.Equals(p.Pivot, levelParam, StringComparison.Ordinal)) { part = p; break; }
        if (part == null)
        {
            ShowRowMessage("Invalid level.", false);
            return;
        }

        // CURRENT cycle only - exactly what usp_GetModuleCountDynamicPivot returns for this exam date + centre + level
        DateTime sel = new DateTime(y, m, 1);
        Dictionary<string, int> cur;
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            cur = RunModulePivot(conn, sel, cityCode, part.Pivot);
        }

        string cell = "border:1px solid #c3d0db;padding:4px 8px;";
        StringBuilder sb = new StringBuilder();
        sb.Append("<div style=\"background:#fff;margin:auto;max-width:560px;max-height:100%;overflow:auto;border-radius:6px;padding:16px 18px;box-shadow:0 4px 18px rgba(0,0,0,.35);font-family:Arial,Helvetica,sans-serif;font-size:13px;color:#222;\">"); sb.Append("<div style=\"display:flex;justify-content:space-between;align-items:center;border-bottom:2px solid #2c5d86;padding-bottom:8px;margin-bottom:10px;\">");
        sb.Append("<div><b style=\"font-size:15px;\">Complete Candidate Detail - ").Append(HttpUtility.HtmlEncode(GetCityNameByCode(cityCode)))
          .Append(" (").Append(HttpUtility.HtmlEncode(cityCode)).Append(")</b><br/>")
          .Append("<span style=\"color:#555;\">").Append(HttpUtility.HtmlEncode(part.LongLabel)).Append(" &nbsp;|&nbsp; Exam cycle ").Append(ShortCycle(sel)).Append("</span></div>");
        sb.Append("<input type=\"button\" value=\"Close\" style=\"padding:5px 16px;cursor:pointer;\" onclick=\"var o=document.getElementById('candDetailOverlay');if(o){if(window.rcCloseOverlay)rcCloseOverlay(o);o.parentNode.removeChild(o);}\" />");
        sb.Append("</div>");

        if (cur.Count == 0)
        {
            sb.Append("<div style=\"color:#777;padding:4px 0 8px;\">No candidates for this level in the current cycle.</div>");
        }
        else
        {
            sb.Append("<table style=\"border-collapse:collapse;width:100%;\">");
            sb.Append("<tr style=\"background:#e6eef5;\"><th style=\"" + cell + "text-align:left;\">Module</th>")
              .Append("<th style=\"" + cell + "\">Current applied count<br/>").Append(ShortCycle(sel)).Append("</th></tr>");

            int total = 0;
            foreach (KeyValuePair<string, int> kv in cur)      // same module order as the procedure returns
            {
                total += kv.Value;
                sb.Append("<tr><td style=\"" + cell + "\">").Append(HttpUtility.HtmlEncode(kv.Key)).Append("</td>")
                  .Append("<td style=\"" + cell + "text-align:center;font-weight:bold;\">").Append(kv.Value).Append("</td></tr>");
            }
            sb.Append("<tr style=\"background:#f3f6f9;font-weight:bold;\"><td style=\"" + cell + "\">Total</td>")
              .Append("<td style=\"" + cell + "text-align:center;\">").Append(total).Append("</td></tr></table>");
        }

        sb.Append("</div>");

        string js =
            "(function(){var old=document.getElementById('candDetailOverlay');" +
            "if(old){if(window.rcCloseOverlay)rcCloseOverlay(old);old.parentNode.removeChild(old);}" +
            "var o=document.createElement('div');o.id='candDetailOverlay';" +
            "o.innerHTML='" + HttpUtility.JavaScriptStringEncode(sb.ToString()) + "';" +
            "document.body.appendChild(o);" +
            "function go(){if(window.rcOpenOverlay)rcOpenOverlay(o);}" +
            "if(document.readyState==='complete')go();else window.addEventListener('load',go);})();";
        ScriptManager.RegisterStartupScript(this, GetType(), "candDetail", js, true);
    }

    #endregion

    protected void btnCandDetailHidden_Click(object sender, EventArgs e)
    {
        string[] parts = (hdnDetailCity.Value ?? "").Split('|');     // "<cityCode>|<level>"
        hdnDetailCity.Value = "";
        if (parts.Length == 2 && parts[0].Trim().Length > 0)
            ShowCandidateDetail(parts[0].Trim(), parts[1].Trim());   // RC ownership + level are checked inside
    }

    protected void gvCityPreference_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string[] args = e.CommandArgument.ToString().Split('|');
        int prefId = Convert.ToInt32(args[0]);
        string cityCode = args[1];

        loginUserNo = ToInt(Session["UserID"]);
        if (!CityAllowed(cityCode)) return;   // never trust the city of a posted command
        string cityName = GetCityNameByCode(cityCode);
        if (e.CommandName == "ToggleVenues" && phVenuePanel.Visible && hdnCityCode != null && hdnCityCode.Value == cityCode)
        {
            // dropdown behaviour: View / Add Venues of the city that is already open closes it again
            phVenuePanel.Visible = false;
            hdnCityCode.Value = "";
            hdnVenueId.Value = "0";
            lblActiveCityCode.Text = "";
        }
        else if (e.CommandName == "ToggleVenues")
        {
            hdnPrefId.Value = prefId.ToString();
            hdnVenueId.Value = "0";
            if (hdnCityCode != null) hdnCityCode.Value = cityCode;
            lblActiveCityCode.Text = cityName + " (" + cityCode + ")";
            litFormTitle.Text = "Add Venue";
            ClearVenueForm();
            BindVenues();
            BindStateDropdown();

            int? cityStateId = GetStateIdByCityCode(cityCode);
            if (cityStateId.HasValue)
            {
                ListItem st = ddlState.Items.FindByValue(cityStateId.Value.ToString());
                if (st != null)
                {
                    ddlState.ClearSelection();
                    st.Selected = true;
                    BindDistrictDropdown(cityStateId.Value);
                }
            }

            SetVenueCodeTextBox(cityCode);

            phVenuePanel.Visible = true;
            phPriorityPanel.Visible = false;
            phDeletedPanel.Visible = false;
        }
        else if (e.CommandName == "SetPriority")
        {
            lblPriorityMsg.Visible = false;
            ShowPriorityPanel(cityCode);
        }
        else if (e.CommandName == "DeletedVenues")
        {
            hdnPrefId.Value = prefId.ToString();
            if (hdnCityCode != null) hdnCityCode.Value = cityCode;
            ShowDeletedPanel(cityCode, "", true);
        }
    }

    protected void btnCancelVenue_Click(object sender, EventArgs e)
    {
        phVenuePanel.Visible = false;
    }

    private bool TryGetExamSession(out int examMonth, out int examYear)
    {
        examMonth = 0;
        examYear = 0;
        if (Session["exam_month"] == null || Session["exam_year"] == null) return false;
        if (!int.TryParse(Session["exam_month"].ToString(), out examMonth)) return false;
        if (!int.TryParse(Session["exam_year"].ToString(), out examYear)) return false;
        return examMonth >= 1 && examMonth <= 12 && examYear >= 1900;
    }

    private void BindVenues()
    {
        DataTable dt = new DataTable();
        int examMonth, examYear;
        if (!TryGetExamSession(out examMonth, out examYear))
        {
            gvVenues.Visible = false;
            lblNoVenues.Visible = true;
            return;
        }

        string cityCode = "";
        if (hdnCityCode != null && !string.IsNullOrEmpty(hdnCityCode.Value))
            cityCode = hdnCityCode.Value;
        if (string.IsNullOrEmpty(cityCode))
            cityCode = lblActiveCityCode.Text.Trim();
        if (string.IsNullOrEmpty(cityCode))
        {
            gvVenues.Visible = false;
            lblNoVenues.Visible = true;
            return;
        }

        int? examCentreId = GetExamCentreId(cityCode);
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                "SELECT v.venue_id, v.es_name, v.es_phone, v.es_mail, v.venue_name AS centre_name, " +
                "       v.district_name, v.state_id, loc.Name AS state_name, v.Tent_Capacity, v.Final_Capacity, " +
                "       v.district_id, v.venue_code, v.pref_id, v.RC_Allowed_Level, " +
                "       v.Exam_Year AS pdf_year, v.Exam_Month AS pdf_month, " +
                "       ec.Code AS pdf_city_code, rc.Name AS pdf_rc_name, " +
                "       ISNULL(v.Is_Finalized, 0) AS is_finalized, " +
                "       v.Consent_Link AS consent_link, ISNULL(v.RC_Ever_Finalized, 0) AS rc_ever_finalized, " +
                "       ISNULL(v.Link_Sent_Count, 0) AS link_sent_count, v.Link_Last_Sent_On AS link_last_sent_on, " +
                "       dr.Status AS delreq_status, dr.HO_Remark AS delreq_remark, " +
                "       ISNULL(cs.Last_Acceptance_ID, (SELECT MAX(a.ID) FROM dbo.Venue_ES_Acceptance a WHERE a.venue_id = v.venue_id)) AS acc_id, " +
                "       ISNULL(cs.Form_Version, 0) AS form_ver, ISNULL(cs.Signed_Version, 0) AS signed_ver, cs.Signed_Uploaded_On AS signed_on " +
                "FROM Exam_Venues v " +
                "OUTER APPLY (SELECT TOP 1 s.Last_Acceptance_ID, s.Form_Version, s.Signed_Version, s.Signed_Uploaded_On " +
                "             FROM dbo.Exam_Venue_Consent_Submit s WHERE s.Venue_ID = v.venue_id ORDER BY s.Last_Submit_On DESC) cs " +
                "OUTER APPLY (SELECT TOP 1 q.Status, q.HO_Remark FROM dbo.OABC_Venue_Delete_Request q " +
                "             WHERE q.Venue_ID = v.venue_id AND q.Exam_Month = v.Exam_Month AND q.Exam_Year = v.Exam_Year ORDER BY q.ID DESC) dr " +
                "LEFT JOIN Location loc ON loc.ID = v.state_id " +
                "LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID " +
                "LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID " +
                "WHERE v.RC_IsActive = 1 AND v.Venue_ID IS NOT NULL " +           // deleted venues (RC_IsActive = 0) are shown under \"Deleted Venues\", not here
                "  AND v.exam_month = @exam_month " +
                "  AND v.exam_year = @exam_year " +
                "  AND v.Exam_Centre_ID = @exam_centre_id " +
                "ORDER BY v.venue_id";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@exam_month", examMonth);
                cmd.Parameters.AddWithValue("@exam_year", examYear);
                cmd.Parameters.AddWithValue("@city_code", cityCode);
                cmd.Parameters.AddWithValue("@exam_centre_id",
                    examCentreId.HasValue ? (object)examCentreId.Value : DBNull.Value);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }

        // Show venues in the priority saved by "Set Priority" (no priority yet -> last, by venue_id)
        dt = SortByPriority(dt, cityCode);

        // Priority box of the Add Venue form: allowed 1 .. (venues + 1); empty = last
        int newMax = dt.Rows.Count + 1;
        rvPriority.MaximumValue = newMax.ToString();
        rvPriority.ErrorMessage = "Enter a whole number from 1 to " + newMax + ", or leave it empty to put this venue last.";
        lblPriHint.Text = "Optional: 1 to " + newMax + ". Empty = last (" + newMax.ToString("00") + ").";

        if (dt.Rows.Count > 0)
        {
            gvVenues.Visible = true;
            lblNoVenues.Visible = false;
            gvVenues.AllowPaging = false;   // a theme skin may turn paging on (PageSize 10) - show every venue
            gvVenues.DataSource = dt;
            gvVenues.DataBind();
        }
        else
        {
            gvVenues.Visible = false;
            lblNoVenues.Visible = true;
        }
    }

    #region Send consent link (Email to ES + RC, OTP SMS to ES)

    private void SendConsentLinkToEsAndRc(int venueId)
    {
        _sendErr = "";

        string esName = "", esMobile = "", esMail = "", consentLink = "", venueName = "";
        int examMonth = 0, examYear = 0, rcId = 0, rcLoginUserNo = 0;

        // ---- Read venue + Consent_Link from Exam_Venues for the clicked venue_id ----
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT ES_Name, ES_Phone, ES_Mail, Consent_Link, Venue_Name,
                         Exam_Month, Exam_Year, Rc_ID, RC_Login_User_No
                  FROM Exam_Venues
                  WHERE Venue_ID = @venue_id AND RC_IsActive = 1";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return; // venue not found / inactive

                    esName = rdr["ES_Name"] == DBNull.Value ? "" : rdr["ES_Name"].ToString();
                    esMobile = rdr["ES_Phone"] == DBNull.Value ? "" : rdr["ES_Phone"].ToString();
                    esMail = rdr["ES_Mail"] == DBNull.Value ? "" : rdr["ES_Mail"].ToString();
                    consentLink = rdr["Consent_Link"] == DBNull.Value ? "" : rdr["Consent_Link"].ToString();
                    venueName = rdr["Venue_Name"] == DBNull.Value ? "" : rdr["Venue_Name"].ToString();
                    if (rdr["Exam_Month"] != DBNull.Value) int.TryParse(rdr["Exam_Month"].ToString(), out examMonth);
                    if (rdr["Exam_Year"] != DBNull.Value) int.TryParse(rdr["Exam_Year"].ToString(), out examYear);
                    if (rdr["Rc_ID"] != DBNull.Value) int.TryParse(rdr["Rc_ID"].ToString(), out rcId);
                    if (rdr["RC_Login_User_No"] != DBNull.Value) int.TryParse(rdr["RC_Login_User_No"].ToString(), out rcLoginUserNo);
                }
            }
        }

        // ---- Make sure link exists and is absolute ----
        string baseUrl = GetBaseUrl();
        if (baseUrl.Length == 0)
        {
            System.Diagnostics.Trace.TraceError("ConsentBaseUrl is missing or not https in web.config appSettings.");
            ShowRowMessage("The consent link could not be sent. Please contact the administrator.", false);
            return;
        }
        if (string.IsNullOrWhiteSpace(consentLink))
        {
            string token = EncryptDecrypt.EncryptString(venueId.ToString());
            consentLink = baseUrl + ResolveUrl("~/HO/ExamCentreConsent.aspx") + "?v=" + HttpUtility.UrlEncode(token);

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE Exam_Venues SET Consent_Link = @link WHERE Venue_ID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@link", consentLink);
                cmd.Parameters.AddWithValue("@id", venueId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        else if (!consentLink.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            consentLink = baseUrl + consentLink;
        }

        string examCycle = GetExamCycleLabel(examMonth) + " " + examYear;

        // ---- Email to ES (carries the consent link) ----
        bool emailSent = false;
        if (!string.IsNullOrWhiteSpace(esMail))
        {
            string esEmailBody =
                "Dear " + HttpUtility.HtmlEncode(esName) + ",<br/><br/>" +
                "Examination for OABC for the exam cycle " + examCycle +
                " is going to conduct on time, kindly provide your consent by filling the form given in the link:<br/>" +
                "<a href='" + HttpUtility.HtmlAttributeEncode(consentLink) + "'>" + HttpUtility.HtmlEncode(consentLink) + "</a><br/><br/>" +
                "Venue: " + HttpUtility.HtmlEncode(venueName) + "<br/><br/>" +
                "Regards,<br/>NIELIT";
            emailSent = SendEmail(esMail, "NIELIT OABC Exam Centre Consent - " + examCycle, esEmailBody);
        }
        else
        {
            _sendErr += " [ES email is empty]";
        }

        // ---- SMS with the consent link (ES and RC): DLT template id and text come from web.config (SmsLinkTemplateId / SmsLinkText) ----
        string smsLinkTemplateId = ConfigurationManager.AppSettings["SmsLinkTemplateId"];
        string smsLinkText = ConfigurationManager.AppSettings["SmsLinkText"];
        bool linkSmsReady = !string.IsNullOrWhiteSpace(smsLinkTemplateId) && !string.IsNullOrWhiteSpace(smsLinkText);
        string smsEsWhy = "", smsRcWhy = "";
        if (!linkSmsReady)
        {
            _sendErr += " [SMS link template not set in web.config (SmsLinkTemplateId / SmsLinkText)]";
            smsEsWhy = smsRcWhy = "SMS is not configured on the server, please contact the IT team";
        }

        // ---- SMS to ES ----
        bool smsEsSent = false;
        if (!string.IsNullOrWhiteSpace(esMobile))
        {
            if (linkSmsReady)
            {
                smsEsSent = SendSms(esMobile,
                    BuildLinkSmsText(smsLinkText, esName, venueName, examCycle, consentLink), smsLinkTemplateId.Trim());
                if (!smsEsSent) smsEsWhy = _lastSmsWhy;
            }
        }
        else
        {
            _sendErr += " [ES mobile is empty]";
            smsEsWhy = "ES mobile number is missing";
        }

        // ---- RC details from URM_USER_MASTER (USER_TYPE = 5, USER_REF_NO = Rc_ID) ----
        // If the venue has no Rc_ID, fall back to the logged-in user's RC.
        if (rcId <= 0)
        {
            int? loginRcId = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
            if (loginRcId.HasValue) rcId = loginRcId.Value;
        }

        string rcName, rcMobile, rcMail;
        bool rcFound = GetRcContact(rcId, rcLoginUserNo, out rcName, out rcMobile, out rcMail);

        // ---- Email to RC (copy) ----
        bool emailRcSent = false;
        if (rcFound && !string.IsNullOrWhiteSpace(rcMail))
        {
            string rcEmailBody =
                "Dear " + HttpUtility.HtmlEncode(rcName) + ",<br/><br/>" +
                "Consent link has been sent to ES (" + HttpUtility.HtmlEncode(esName) + ") for venue " + HttpUtility.HtmlEncode(venueName) +
                ", exam cycle " + examCycle + ".<br/>" +
                "Consent form link:<br/>" +
                "<a href='" + HttpUtility.HtmlAttributeEncode(consentLink) + "'>" + HttpUtility.HtmlEncode(consentLink) + "</a><br/><br/>" +
                "Regards,<br/>NIELIT";
            emailRcSent = SendEmail(rcMail, "NIELIT OABC Exam Centre Consent (RC copy) - " + examCycle, rcEmailBody);
        }

        // ---- SMS to RC (same link SMS as the ES) ----
        bool smsRcSent = false;
        if (rcFound && !string.IsNullOrWhiteSpace(rcMobile))
        {
            if (linkSmsReady)
            {
                smsRcSent = SendSms(rcMobile,
                    BuildLinkSmsText(smsLinkText, rcName, venueName, examCycle, consentLink), smsLinkTemplateId.Trim());
                if (!smsRcSent) smsRcWhy = _lastSmsWhy;
            }
        }
        else
        {
            _sendErr += " [RC mobile is empty]";
            smsRcWhy = rcFound ? "RC mobile number is missing" : "RC contact was not found";
        }

        // (No "sent" flag is stored: Exam_Venues has no OTP_GeneratedOn column.)

        // The link counts as sent when the ES got it by email or SMS: Exam_Venues.Link_Sent_Count / Link_Last_Sent_On are updated
        // and a RC_LINK_SENT row is added to OABC_History (audit trail).
        if (emailSent || smsEsSent)
        {
            RecordLinkSent(venueId);
            try
            {
                LogVenueAction("RC_LINK_SENT", venueId, "", "",
                    "Consent link sent (ES email " + (emailSent ? "yes" : "no") + ", ES SMS " + (smsEsSent ? "yes" : "no") +
                    ", RC email " + (emailRcSent ? "yes" : "no") + ", RC SMS " + (smsRcSent ? "yes" : "no") + ")");
            }
            catch (Exception logEx)
            {
                System.Diagnostics.Trace.TraceError("RC_LINK_SENT history: " + logEx);
            }
        }

        ShowSendLinkMessage(emailSent, smsEsSent, emailRcSent, smsRcSent, esName, esMail, smsEsWhy, smsRcWhy);
    }

    private string GetExamCycleLabel(int month)
    {
        return month == 1 ? "January" : month == 7 ? "July" : month.ToString();
    }

    // +1 on the send counter and the time of the last send, kept in Exam_Venues. Never stops the send flow.
    private void RecordLinkSent(int venueId)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE Exam_Venues SET Link_Sent_Count = ISNULL(Link_Sent_Count, 0) + 1, Link_Last_Sent_On = GETDATE() WHERE Venue_ID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", venueId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("RecordLinkSent: " + ex);
        }
    }

    private static string BuildLinkSmsText(string pattern, string name, string venue, string cycle, string link)
    {
        return pattern.Replace("{name}", name ?? "").Replace("{venue}", venue ?? "")
                      .Replace("{cycle}", cycle ?? "").Replace("{link}", link ?? "");
    }

    private void ShowSendLinkMessage(bool emailSent, bool smsEsSent, bool emailRcSent, bool smsRcSent,
        string esName, string esMail, string smsEsWhy, string smsRcWhy)
    {
        string msg = "";

        if (emailSent)
            msg += " Email sent to ES (" + esName +
                   (string.IsNullOrEmpty(esMail) ? "" : " - " + esMail) + ").";
        else
            msg += " Email could not be sent to ES (email missing or sending failed).";

        msg += smsEsSent ? " SMS sent to ES." : " SMS could not be sent to ES" + (string.IsNullOrEmpty(smsEsWhy) ? "." : " (" + smsEsWhy + ").");
        msg += emailRcSent ? " Email sent to RC." : " Email could not be sent to RC.";
        msg += smsRcSent ? " SMS sent to RC." : " SMS could not be sent to RC" + (string.IsNullOrEmpty(smsRcWhy) ? "." : " (" + smsRcWhy + ").");

        // technical reasons are written to the server trace only, never shown on the page
        if (_sendErr.Length > 0)
            System.Diagnostics.Trace.TraceWarning("SendConsentLink: " + _sendErr);

        lblSendLinkMsg.Text = Server.HtmlEncode(msg);
        lblSendLinkMsg.ForeColor = (emailSent || smsEsSent || emailRcSent || smsRcSent)
            ? System.Drawing.Color.Green
            : System.Drawing.Color.Red;
        lblSendLinkMsg.Visible = true;
    }

    private bool SendEmail(string toEmail, string subject, string body)
    {
        try
        {
            EConnect.NIELIT.Email mail = new EConnect.NIELIT.Email(subject, body, toEmail);
            mail.Send();
            return true;
        }
        catch (Exception ex)
        {
            _sendErr += " [Email to " + toEmail + ": " + ex.Message + "]";
            return false;
        }
    }

    private bool SendSms(string mobile, string message, string templateId)
    {
        _lastSmsWhy = "";
        try
        {
            // Keep digits only, use the last 10 (removes spaces, +91, 0 prefix)
            string digits = "";
            foreach (char c in mobile)
                if (char.IsDigit(c)) digits += c;
            if (digits.Length > 10) digits = digits.Substring(digits.Length - 10);

            if (digits.Length != 10)
            {
                _sendErr += " [SMS: invalid mobile number '" + mobile + "']";
                _lastSmsWhy = "mobile number is not valid";
                return false;
            }

            EConnect.NIELIT.SMS sms = new EConnect.NIELIT.SMS(
                message, digits, templateId, SmsServiceType.SignleSMS, false);
            int sentCount;
            sms.sendOTPMSG(out sentCount);

            if (sentCount <= 0)
            {
                _sendErr += " [SMS: gateway sent 0 - text does not match DLT template?]";
                _lastSmsWhy = "SMS gateway did not accept the message (the text must match the registered template)";
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            _sendErr += " [SMS: " + ex.Message + "]";
            _lastSmsWhy = "SMS service error";
            return false;
        }
    }

    private const int UserTypeRC = 5; // URM_USER_MASTER.USER_TYPE = 5 means RC user

    /// <summary>
    /// Reads the RC user's EMAIL_ID and Mobile_no from URM_USER_MASTER
    /// where USER_TYPE = 5 (RC) and USER_REF_NO = rcId.
    /// If several RC users exist, the one having both email and mobile is preferred (then lowest USER_NO).
    /// Returns false if no RC user exists for that id.
    /// </summary>
    private bool GetRcContact(int rcId, int rcLoginUserNo, out string rcName, out string rcMobile, out string rcMail)
    {
        rcName = ""; rcMobile = ""; rcMail = "";
        if (rcId <= 0) return false;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();

            // NEW: the RC login user who created / saved the venue (Exam_Venues.RC_Login_User_No) - used first when present.
            // USER_REF_NO = @rc_id keeps it safe: the user must belong to the same RC.
            if (rcLoginUserNo > 0)
            {
                string sqlNew =
                    @"SELECT TOP 1 USER_NAME, EMAIL_ID, Mobile_no
                      FROM URM_USER_MASTER
                      WHERE USER_NO = @user_no
                        AND USER_TYPE = @user_type
                        AND USER_REF_NO = @rc_id";
                using (SqlCommand cmd = new SqlCommand(sqlNew, conn))
                {
                    cmd.Parameters.AddWithValue("@user_no", rcLoginUserNo);
                    cmd.Parameters.AddWithValue("@user_type", UserTypeRC);
                    cmd.Parameters.AddWithValue("@rc_id", rcId);
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            rcName = rdr["USER_NAME"] == DBNull.Value ? "" : rdr["USER_NAME"].ToString().Trim();
                            rcMail = rdr["EMAIL_ID"] == DBNull.Value ? "" : rdr["EMAIL_ID"].ToString().Trim();
                            rcMobile = rdr["Mobile_no"] == DBNull.Value ? "" : rdr["Mobile_no"].ToString().Trim();
                            if (rcMobile == "0") rcMobile = "";
                            return true;
                        }
                    }
                }
            }

            // OLD: RC_Login_User_No is NULL / user not found -> the original query, unchanged
            string sql =
                @"SELECT TOP 1 USER_NAME, EMAIL_ID, Mobile_no
                  FROM URM_USER_MASTER
                  WHERE USER_TYPE = @user_type
                    AND USER_REF_NO = @rc_id
                  ORDER BY CASE WHEN ISNULL(LTRIM(RTRIM(EMAIL_ID)), '') <> ''
                                 AND ISNULL(LTRIM(RTRIM(Mobile_no)), '') NOT IN ('', '0')
                                THEN 0 ELSE 1 END,
                           USER_NO";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@user_type", UserTypeRC);
                cmd.Parameters.AddWithValue("@rc_id", rcId);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return false;

                    rcName = rdr["USER_NAME"] == DBNull.Value ? "" : rdr["USER_NAME"].ToString().Trim();
                    rcMail = rdr["EMAIL_ID"] == DBNull.Value ? "" : rdr["EMAIL_ID"].ToString().Trim();
                    rcMobile = rdr["Mobile_no"] == DBNull.Value ? "" : rdr["Mobile_no"].ToString().Trim();
                    if (rcMobile == "0") rcMobile = "";
                    return true;
                }
            }
        }
    }

    #endregion

    #region Signed consent PDF (uploaded by the ES on the consent page)

    // IMPORTANT: this path rule must stay the same as in HO\ConsentUploadPanel.ascx.cs (TryGetTarget):
    //   <ConsentRootPath>\<Year>\<Month 01-12>\<RC name>\<City code>\<Venue code>\<Venue code>.pdf
    //   private static string ConsentRoot()
    // {
    //   string root = ConfigurationManager.AppSettings["ConsentRootPath"];
    //string root = ConfigurationManager.AppSettings["ConsentRootPath"];
    //   return string.IsNullOrWhiteSpace(root) ? "" : root.Trim();
    // }


    private static string ConsentRoot()
    {

        //string root = @"E:\NIELIT_Live_Application\NIELIT_WEB_2012\NIELIT_WEB\download\ESConsentForm";
        string root = @"E:\NIELIT_Live_Application\NIELIT_WEB_2012\NIELIT_WEB\download\ESConsentForm";
        return string.IsNullOrWhiteSpace(root) ? "" : root.Trim();

    }
    private static string CleanName(string s, string fallback)
    {
        s = (s ?? "").Trim();
        foreach (char ch in System.IO.Path.GetInvalidFileNameChars())
            s = s.Replace(ch.ToString(), "");
        s = s.Replace("..", "").Trim().TrimEnd('.', ' ');
        return s.Length == 0 ? fallback : s;
    }

    // Returns the full PDF path, or "" when the year / month of the venue is not valid.
    private static string BuildConsentPdfPath(object yearObj, object monthObj, object rcNameObj,
        object cityCodeObj, object venueCodeObj, int venueId)
    {
        int year, month;
        if (!int.TryParse(Convert.ToString(yearObj), out year) || !int.TryParse(Convert.ToString(monthObj), out month))
            return "";
        if (year <= 0 || month < 1 || month > 12) return "";

        string code = CleanName(Convert.ToString(venueCodeObj), "VENUE-" + venueId);
        string root = ConsentRoot();
        if (root.Length == 0) return "";
        string folder = System.IO.Path.Combine(root, year.ToString(), month.ToString("00"),
            CleanName(Convert.ToString(rcNameObj), "RC"),
            CleanName(Convert.ToString(cityCodeObj), "CITY"),
            code);
        return System.IO.Path.Combine(folder, code + ".pdf");
    }

    // Looks the venue up again (so the file is always found from the database values, not from the page).
    private bool TryGetConsentPdf(int venueId, out string path, out string downloadName)
    {
        path = ""; downloadName = "";
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT TOP 1 v.Exam_Year, v.Exam_Month, v.venue_code, ec.Code AS city_code, rc.Name AS rc_name
              FROM Exam_Venues v
              LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID
              LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
              WHERE v.venue_id = @venue_id", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", venueId);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) return false;
                path = BuildConsentPdfPath(r["Exam_Year"], r["Exam_Month"], r["rc_name"], r["city_code"], r["venue_code"], venueId);
                downloadName = CleanName(Convert.ToString(r["venue_code"]), "VENUE-" + venueId) + "_ConsentForm.pdf";
            }
        }
        return path != "";
    }

    // System generated (unsigned) PDF of the last saved form. The venue was already checked with VenueOwnedByMe();
    // the grant below lets ExamSuperintendentAcceptance_Pdf.aspx open exactly this form for this session.
    private void OpenSystemPdf(int venueId)
    {
        int accId, latestVer, signedVer;
        ConsentUploadPanel.GetConsentInfo(venueId, out accId, out latestVer, out signedVer);
        if (accId > 0)
        {
            Session["PdfGrant_" + accId] = "1";
            Response.Redirect("~/HO/ExamSuperintendentAcceptance_Pdf.aspx?id=" +
                HttpUtility.UrlEncode(EncryptDecrypt.EncryptString(accId.ToString())) + "&mode=download", false);
            Context.ApplicationInstance.CompleteRequest();
            return;
        }

        BindVenues();
        phVenuePanel.Visible = true;
        lblSendLinkMsg.Text = "The system generated PDF is not available for this venue yet.";
        lblSendLinkMsg.ForeColor = System.Drawing.Color.Red;
        lblSendLinkMsg.Visible = true;
    }

    private void DownloadConsentPdf(int venueId)
    {
        string path, name;
        bool ok = false;
        try
        {
            ok = TryGetConsentPdf(venueId, out path, out name) && System.IO.File.Exists(path);
            if (ok)
            {
                Session["dl_" + venueId] = "1";   // lets the Submit button show after the next postback
                HttpResponse r = Response;
                r.Clear();
                r.ContentType = "application/pdf";
                r.AddHeader("Content-Disposition", "attachment; filename=\"" + name + "\"");
                r.AddHeader("Content-Length", new System.IO.FileInfo(path).Length.ToString());
                r.TransmitFile(path);
                r.Flush();
                r.SuppressContent = true;
                HttpContext.Current.ApplicationInstance.CompleteRequest();
                return;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("DownloadConsentPdf: " + ex);
        }

        // not found / storage not reachable
        BindVenues();
        phVenuePanel.Visible = true;
        lblSendLinkMsg.Text = "The signed consent PDF is not available for this venue.";
        lblSendLinkMsg.ForeColor = System.Drawing.Color.Red;
        lblSendLinkMsg.Visible = true;
    }

    #endregion

    #region Grid helpers, Delete / Restore, Send to HQ (Is_Finalized = 2)

    private static int ToInt(object o)
    {
        if (o == null || o == DBNull.Value) return 0;
        if (o is bool) return (bool)o ? 1 : 0;
        int n;
        return int.TryParse(Convert.ToString(o), out n) ? n : 0;
    }

    // Header row -> <thead>; each data cell gets data-label (column name) so the table turns into cards on phones.
    private static void PrepareGridRow(GridView gv, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.Header)
        {
            e.Row.TableSection = TableRowSection.TableHeader;
        }
        else if (e.Row.RowType == DataControlRowType.DataRow)
        {
            for (int i = 0; i < e.Row.Cells.Count && i < gv.Columns.Count; i++)
                e.Row.Cells[i].Attributes["data-label"] = gv.Columns[i].HeaderText;
        }
    }

    // Marks the cells of the city grid (also when the grid is rebuilt from ViewState) so the button CSS only touches this grid
    // and never the venue grid that opens inside the city row.
    // Also adds the "View Complete Candidate Detail" button right after "Deleted Venues". It is created here (not in RowDataBound)
    // so it exists again after a postback, when the grid is rebuilt from ViewState and its click can reach RowCommand.
    protected void gvCityPreference_RowCreated(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        foreach (TableCell c in e.Row.Cells)
            c.CssClass = (c.CssClass + " cty-cell").Trim();
        if (e.Row.Cells.Count > 0)
            e.Row.Cells[e.Row.Cells.Count - 1].CssClass += " cty-venues";
    }

    protected void gvCityPreference_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        PrepareGridRow(gvCityPreference, e);
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        DataRowView drv = e.Row.DataItem as DataRowView;
        LinkButton btnDeleted = e.Row.FindControl("btnDeleted") as LinkButton;
        if (drv != null && btnDeleted != null)
            btnDeleted.Text = "Deleted Venues (" + DeletedCountFor(ToInt(drv["city_id"])) + ")";

        LinkButton btnToggleV = e.Row.FindControl("btnToggle") as LinkButton;
        if (drv != null && btnToggleV != null)
            btnToggleV.Text = "View / Add Venues (" + ActiveCountFor(ToInt(drv["city_id"])) + ")";

    }

    private void ShowRowMessage(string text, bool ok)
    {
        lblSendLinkMsg.Text = Server.HtmlEncode(text);
        lblSendLinkMsg.ForeColor = ok ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        lblSendLinkMsg.Visible = true;
    }

    private bool GetVenueState(int venueId, out int isActive, out int finalized)
    {
        isActive = 0; finalized = 0;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT RC_IsActive, ISNULL(Is_Finalized, 0) FROM Exam_Venues WHERE Venue_ID = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) return false;
                isActive = ToInt(r[0]);
                finalized = ToInt(r[1]);
                return true;
            }
        }
    }

    // "HQ Status" button = Send to HQ / Withdraw (Exam_Venues.Is_Finalized):
    //   0 or 1 (Not sent)  -> Send to HQ -> 2 (Sent, HQ can see it)
    //   2      (Sent)      -> Withdraw   -> back to 1 if the signed PDF exists, otherwise 0 (Not sent)
    //   3 / 4  (HO already accepted / finalized) and -3 (HO rejected) -> RC cannot change it here.
    private bool SendToHq(int venueId, out string msg)
    {
        msg = "";
        int active, fin;
        if (!GetVenueState(venueId, out active, out fin)) { msg = "Venue not found."; return false; }
        if (active != 1) { msg = "This venue is deleted. Restore it from Deleted Venues first."; return false; }

        if (fin >= 3) { msg = "HO has already accepted / finalized this venue, so its status cannot be changed."; return false; }
        if (fin < 0) { msg = "HO rejected the consent form. The ES must upload a new signed PDF first."; return false; }

        int rows;
        if (fin == 2)
        {
            // ---- Sent -> Withdraw ----
            bool pdfExists = false;
            try { string pp, pn; pdfExists = TryGetConsentPdf(venueId, out pp, out pn) && System.IO.File.Exists(pp); }
            catch { pdfExists = false; }
            int backTo = pdfExists ? 1 : 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE Exam_Venues SET Is_Finalized = @to " +
                "WHERE Venue_ID = @id AND RC_IsActive = 1 AND ISNULL(Is_Finalized, 0) = 2", conn))
            {
                cmd.Parameters.AddWithValue("@to", backTo);
                cmd.Parameters.AddWithValue("@id", venueId);
                conn.Open();
                rows = cmd.ExecuteNonQuery();
            }
            if (rows == 0) { msg = "Venue could not be updated (its status changed in the meantime)."; return false; }

            // read the value back: what is really stored in Exam_Venues.Is_Finalized
            int chkActive, chkFin;
            GetVenueState(venueId, out chkActive, out chkFin);
            if (chkFin != backTo)
            {
                System.Diagnostics.Trace.TraceError("SendToHq withdraw: Is_Finalized holds " + chkFin + " instead of " + backTo);
                msg = "The status could not be updated. Please contact the IT team.";
                return false;
            }

            try { LogVenueAction("RC_HQ_INACTIVE", venueId, "2", backTo.ToString(), "RC unfinalized the venue (HQ can no longer see it)"); }
            catch { }
            msg = "Venue unfinalized. HQ can no longer see it. (It still cannot be deleted, because it was finalized once.)";
            return true;
        }



        // ---- Finalize is allowed only when Consent Status = "Complete" (signed PDF exists and is not outdated) ----
        bool consentComplete = false;
        try
        {
            string cPath, cName;
            if (TryGetConsentPdf(venueId, out cPath, out cName) && System.IO.File.Exists(cPath))
            {
                int accId, latestVer, signedVer;
                ConsentUploadPanel.GetConsentInfo(venueId, out accId, out latestVer, out signedVer);
                consentComplete = !ConsentUploadPanel.IsOutdated(latestVer, signedVer);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("SendToHq consent check: " + ex);
        }
        if (!consentComplete)
        {
            msg = "This venue cannot be finalized. Consent Status must be \"Complete\".";
            return false;
        }

        // ---- Unfinalized (0 or 1) -> Finalize (also sets RC_Ever_Finalized = 1 for ever: venue can never be deleted) ----
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "UPDATE Exam_Venues SET Is_Finalized = 2, RC_Ever_Finalized = 1 " +
            "WHERE Venue_ID = @id AND RC_IsActive = 1 AND ISNULL(Is_Finalized, 0) IN (0, 1)", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            conn.Open();
            rows = cmd.ExecuteNonQuery();
        }
        if (rows == 0) { msg = "Venue could not be updated (its status changed in the meantime)."; return false; }

        // read the value back: what is really stored in Exam_Venues.Is_Finalized
        int chkActive2, chkFin2;
        GetVenueState(venueId, out chkActive2, out chkFin2);
        if (chkFin2 != 2)
        {
            System.Diagnostics.Trace.TraceError("SendToHq: Is_Finalized holds " + chkFin2 + " instead of 2");
            msg = "The status could not be updated. Please contact the IT team.";
            return false;
        }

        try { LogVenueAction("RC_VIEW_BY_HQ", venueId, fin.ToString(), "2", "RC finalized the venue (HQ can now see it)"); }
        catch { }
        msg = "Venue finalized. HQ can now see it. This venue can no longer be deleted.";
        return true;
    }

    // ===================== Delete / Restore venue =====================
    // Soft delete: only Exam_Venues.RC_IsActive changes (1 = shown, 0 = deleted). Nothing is removed from the table.
    // The deleted venue keeps its Pref_Id (city code + old priority, e.g. HKEKD03), so Restore can put it back at the same position.

    // Deleted venues per exam centre (city) for the current exam month + year (used on the "Deleted Venues (n)" button).
    private Dictionary<int, int> _deletedCounts;

    private int DeletedCountFor(int examCentreId)
    {
        if (_deletedCounts == null)
        {
            _deletedCounts = new Dictionary<int, int>();
            int m, y;
            if (TryGetExamSession(out m, out y))
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT Exam_Centre_ID, COUNT(*) FROM Exam_Venues " +
                    "WHERE ISNULL(RC_IsActive, 0) = 0 AND Venue_ID IS NOT NULL AND exam_month = @m AND exam_year = @y AND Exam_Centre_ID IS NOT NULL " +
                    "GROUP BY Exam_Centre_ID", conn))
                {
                    cmd.Parameters.AddWithValue("@m", m);
                    cmd.Parameters.AddWithValue("@y", y);
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                            _deletedCounts[ToInt(r[0])] = ToInt(r[1]);
                    }
                }
            }
        }
        int n;
        return _deletedCounts.TryGetValue(examCentreId, out n) ? n : 0;
    }

    // Active (not deleted) venues per exam centre (city) for the current exam month + year (used on the "View / Add Venues (n)" button).
    private Dictionary<int, int> _activeCounts;

    private int ActiveCountFor(int examCentreId)
    {
        if (_activeCounts == null)
        {
            _activeCounts = new Dictionary<int, int>();
            int m, y;
            if (TryGetExamSession(out m, out y))
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT Exam_Centre_ID, COUNT(*) FROM Exam_Venues " +
                    "WHERE ISNULL(RC_IsActive, 0) = 1 AND Venue_ID IS NOT NULL AND exam_month = @m AND exam_year = @y AND Exam_Centre_ID IS NOT NULL " +
                    "GROUP BY Exam_Centre_ID", conn))
                {
                    cmd.Parameters.AddWithValue("@m", m);
                    cmd.Parameters.AddWithValue("@y", y);
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                            _activeCounts[ToInt(r[0])] = ToInt(r[1]);
                    }
                }
            }
        }
        int n;
        return _activeCounts.TryGetValue(examCentreId, out n) ? n : 0;
    }

    // Updates the "Deleted Venues (n)" text of every city row without re-running the city procedures.
    private void RefreshDeletedCounts()
    {
        _deletedCounts = null;
        _activeCounts = null;
        foreach (GridViewRow r in gvCityPreference.Rows)
        {
            if (r.RowType != DataControlRowType.DataRow) continue;
            LinkButton btn = r.FindControl("btnDeleted") as LinkButton;
            if (btn == null) continue;
            btn.Text = "Deleted Venues (" + DeletedCountFor(ToInt(gvCityPreference.DataKeys[r.RowIndex].Value)) + ")";
            LinkButton btnT = r.FindControl("btnToggle") as LinkButton;
            if (btnT != null)
                btnT.Text = "View / Add Venues (" + ActiveCountFor(ToInt(gvCityPreference.DataKeys[r.RowIndex].Value)) + ")";
        }
    }

    // Loads a venue only if it belongs to this city + exam cycle (the venue id comes from the browser, so it is checked here).
    private bool LoadVenueForChange(int venueId, string cityCode, out int examCentreId, out int examMonth, out int examYear,
                                    out int active, out int fin, out string pref, out string msg)
    {
        examCentreId = 0; examMonth = 0; examYear = 0; active = 0; fin = 0; pref = ""; msg = "";

        if (venueId <= 0) { msg = "Please select a venue."; return false; }
        if (!TryGetExamSession(out examMonth, out examYear)) { msg = "Please click Show and select Exam Month / Year first."; return false; }

        if (!CityAllowed(cityCode)) { msg = "This exam city does not belong to your Regional Center."; return false; }
        int? centre = GetExamCentreId(cityCode);
        if (!centre.HasValue) { msg = "Exam centre not found for the selected city."; return false; }
        examCentreId = centre.Value;

        if (IsSittingFrozen(examMonth, examYear))
        {
            msg = "This exam sitting is frozen by HO, so venues cannot be deleted or restored.";
            return false;
        }

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT RC_IsActive, ISNULL(Is_Finalized, 0), Pref_Id FROM Exam_Venues " +
            "WHERE Venue_ID = @id AND Exam_Centre_ID = @centre AND exam_month = @m AND exam_year = @y", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            cmd.Parameters.AddWithValue("@centre", examCentreId);
            cmd.Parameters.AddWithValue("@m", examMonth);
            cmd.Parameters.AddWithValue("@y", examYear);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) { msg = "Venue not found in this city for the selected exam cycle."; return false; }
                active = ToInt(r[0]);
                fin = ToInt(r[1]);
                pref = r[2] == DBNull.Value ? "" : Convert.ToString(r[2]).Trim();
            }
        }
        return true;
    }

    // Delete = RC_IsActive 1 -> 0. The remaining venues of the city are renumbered 01, 02, 03 ... (no gap).
    private bool DeleteVenue(int venueId, string cityCode, out string msg)
    {
        int centre, m, y, active, fin; string pref;
        if (!LoadVenueForChange(venueId, cityCode, out centre, out m, out y, out active, out fin, out pref, out msg)) return false;

        if (active != 1) { msg = "This venue is already deleted."; return false; }
        if (fin >= 3) { msg = "HO has already accepted / finalized this venue, so it cannot be deleted."; return false; }
        if (fin == 2) { msg = "This venue is finalized, so it can never be deleted."; return false; }
        if (WasEverFinalized(venueId)) { msg = "This venue was finalized once, so it can never be deleted (even after Unfinalize)."; return false; }

        int rows;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            // Venue_Code is NOT changed on delete: the venue keeps its code (also after Restore)
            "UPDATE Exam_Venues SET RC_IsActive = 0 " +
            "WHERE Venue_ID = @id AND Exam_Centre_ID = @centre AND exam_month = @m AND exam_year = @y " +
            "  AND RC_IsActive = 1 AND ISNULL(Is_Finalized, 0) < 2 AND ISNULL(RC_Ever_Finalized, 0) = 0", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            cmd.Parameters.AddWithValue("@centre", centre);
            cmd.Parameters.AddWithValue("@m", m);
            cmd.Parameters.AddWithValue("@y", y);
            conn.Open();
            rows = cmd.ExecuteNonQuery();
        }
        if (rows == 0) { msg = "Venue could not be deleted (its status changed in the meantime)."; return false; }

        try { LogVenueAction("VENUE_INACTIVE", venueId, "1", "0", "RC deleted the venue (moved to Deleted Venues)"); }
        catch { }

        // close the gap in the priority of the city; the deleted venue keeps its old Pref_Id
        try { ApplyNewVenuePriority(cityCode, centre, m, y, 0, 0); }
        catch { }

        msg = "Venue deleted. You can restore it from \"Deleted Venues\" of this city.";
        return true;
    }

    // Restore = RC_IsActive 0 -> 1. The venue goes back to its own city and to its old priority number
    // (taken from its Pref_Id); the other venues of the city are renumbered. No old priority -> last.
    private bool RestoreVenue(int venueId, string cityCode, out string msg)
    {
        int centre, m, y, active, fin; string pref;
        if (!LoadVenueForChange(venueId, cityCode, out centre, out m, out y, out active, out fin, out pref, out msg)) return false;

        if (active == 1) { msg = "This venue is already active."; return false; }

        int oldPos = ParsePriority(pref, cityCode);
        int reqPos = oldPos == int.MaxValue ? 0 : oldPos;

        // a deleted venue has no code (cleared on delete) -> give it a fresh one on restore
        string curCode = "";
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("SELECT Venue_Code FROM Exam_Venues WHERE Venue_ID = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            conn.Open();
            object o = cmd.ExecuteScalar();
            if (o != null && o != DBNull.Value) curCode = Convert.ToString(o).Trim();
        }
        string newCode = curCode;
        if (newCode.Length == 0)
        {
            try { newCode = GenerateVenueCode(cityCode, centre, m, y); }
            catch { newCode = ""; }   // restore must still work; the venue then stays without a code
        }

        int rows;
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE Exam_Venues SET RC_IsActive = 1, Venue_Code = @code " +
                "WHERE Venue_ID = @id AND Exam_Centre_ID = @centre AND exam_month = @m AND exam_year = @y " +
                "  AND ISNULL(RC_IsActive, 0) = 0", conn))
            {
                cmd.Parameters.AddWithValue("@code", string.IsNullOrEmpty(newCode) ? (object)DBNull.Value : newCode);
                cmd.Parameters.AddWithValue("@id", venueId);
                cmd.Parameters.AddWithValue("@centre", centre);
                cmd.Parameters.AddWithValue("@m", m);
                cmd.Parameters.AddWithValue("@y", y);
                conn.Open();
                rows = cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("RestoreVenue: " + ex);
            msg = "The venue could not be restored right now. Please try again.";
            return false;
        }
        if (rows == 0) { msg = "Venue could not be restored (its status changed in the meantime)."; return false; }

        try { LogVenueAction("VENUE_ACTIVE", venueId, "0", "1", "RC restored the venue from Deleted Venues"); }
        catch { }

        int newPos = 0;
        try { newPos = ApplyNewVenuePriority(cityCode, centre, m, y, venueId, reqPos); }
        catch { newPos = 0; }

        msg = newPos > 0 ? "Venue restored to priority " + newPos.ToString("00") + "." : "Venue restored.";
        return true;
    }

    // Delete button of the popup (the grid icon only opens the popup; the venue id is in hdnDeleteVenueId)
    protected void btnConfirmDelete_Click(object sender, EventArgs e)
    {
        if (RefuseIfFrozen()) return;

        int venueId;
        int.TryParse(hdnDeleteVenueId.Value, out venueId);
        hdnDeleteVenueId.Value = "0";

        string cityCode = hdnCityCode != null ? hdnCityCode.Value : lblActiveCityCode.Text.Trim();

        string msg;
        bool ok = DeleteVenue(venueId, cityCode, out msg);

        // the venue that was open in the Edit form is gone - clear the form
        if (ok && hdnVenueId.Value == venueId.ToString()) ClearVenueForm();

        BindVenues();
        SetVenueCodeTextBox(cityCode);
        RefreshDeletedCounts();
        phVenuePanel.Visible = true;
        phDeletedPanel.Visible = false;
        ShowRowMessage(msg, ok);
    }

    // ===================== Delete request to HO (finalized venues) =====================
    // Saved in OABC_Venue_Delete_Request (Status 0 = pending). The venue stays active until HO accepts.
    private bool SendDeleteRequest(int venueId, string cityCode, string reason, out string msg)
    {
        int centre, m, y, active, fin; string pref;
        // also checks: venue belongs to this RC's city + exam cycle, and the sitting / RC is not frozen
        if (!LoadVenueForChange(venueId, cityCode, out centre, out m, out y, out active, out fin, out pref, out msg)) return false;

        if (active != 1) { msg = "This venue is already deleted."; return false; }
        if (fin < 2 && !WasEverFinalized(venueId)) { msg = "This venue was never finalized, so you can delete it directly."; return false; }

        reason = (reason ?? "").Trim();
        if (reason.Length == 0) { msg = "Please enter the reason for deleting this venue."; return false; }
        if (reason.Length > 500) reason = reason.Substring(0, 500);

        string rcName = GetRegionalCenterName(GetRcCodeByUserId(loginUserNo));

        int rows;
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "INSERT INTO dbo.OABC_Venue_Delete_Request " +
                "  (Venue_ID, Rc_ID, Exam_Centre_ID, Exam_Month, Exam_Year, RC_Reason, Requested_By, Requested_By_Name) " +
                "SELECT @venue, @rc, @centre, @m, @y, @reason, @uid, @uname " +
                "WHERE NOT EXISTS (SELECT 1 FROM dbo.OABC_Venue_Delete_Request WHERE Venue_ID = @venue AND Status = 0)", conn))
            {
                cmd.Parameters.AddWithValue("@venue", venueId);
                cmd.Parameters.AddWithValue("@rc", MyRcId());
                cmd.Parameters.AddWithValue("@centre", centre);
                cmd.Parameters.AddWithValue("@m", m);
                cmd.Parameters.AddWithValue("@y", y);
                cmd.Parameters.AddWithValue("@reason", reason);
                cmd.Parameters.AddWithValue("@uid", loginUserNo);
                cmd.Parameters.AddWithValue("@uname", string.IsNullOrEmpty(rcName) ? "RC user" : rcName);
                conn.Open();
                rows = cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("SendDeleteRequest: " + ex);
            msg = "The request could not be sent right now. Please try again.";
            return false;
        }
        if (rows == 0) { msg = "A delete request for this venue is already pending at HO."; return false; }

        try { LogVenueAction("DELREQ_SENT", venueId, "1", "1", "RC sent a delete request to HO"); }
        catch { }

        msg = "Delete request sent to HO. The venue will be deleted only after HO accepts it.";
        return true;
    }

    protected void btnSendDeleteRequest_Click(object sender, EventArgs e)
    {
        if (RefuseIfFrozen()) return;

        int venueId;
        int.TryParse(hdnReqVenueId.Value, out venueId);
        string reason = hdnReqReason.Value;
        hdnReqVenueId.Value = "0";
        hdnReqReason.Value = "";

        string cityCode = hdnCityCode != null ? hdnCityCode.Value : lblActiveCityCode.Text.Trim();

        string msg;
        bool ok = SendDeleteRequest(venueId, cityCode, reason, out msg);

        BindVenues();
        phVenuePanel.Visible = true;
        phDeletedPanel.Visible = false;
        ShowRowMessage(msg, ok);
    }

    private void ShowDeletedPanel(string cityCode, string msg, bool ok)
    {
        lblDeletedCityCode.Text = GetCityNameByCode(cityCode) + " (" + cityCode + ")";
        BindDeletedVenues(cityCode);
        RefreshDeletedCounts();

        if (string.IsNullOrEmpty(msg))
        {
            lblDeletedMsg.Visible = false;
        }
        else
        {
            lblDeletedMsg.Text = Server.HtmlEncode(msg);
            lblDeletedMsg.ForeColor = ok ? System.Drawing.Color.Green : System.Drawing.Color.Red;
            lblDeletedMsg.Visible = true;
        }

        phDeletedPanel.Visible = true;
        phVenuePanel.Visible = false;
        phPriorityPanel.Visible = false;
    }

    // Deleted venues of the city, ordered by city and then by their old priority, with Deleted / Active / Total counts.
    private void BindDeletedVenues(string cityCode)
    {
        gvDeleted.AllowPaging = false;
        lblDeletedSummary.Text = "";

        int m, y;
        int? centre = string.IsNullOrEmpty(cityCode) ? null : GetExamCentreId(cityCode);
        if (!TryGetExamSession(out m, out y) || !centre.HasValue)
        {
            gvDeleted.Visible = false;
            lblNoDeleted.Visible = true;
            return;
        }

        DataTable dt = new DataTable();
        int deleted = 0, active = 0;
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();

            using (SqlCommand cmd = new SqlCommand(
                "SELECT v.venue_id, v.venue_code, v.es_name, v.es_phone, v.venue_name AS centre_name, v.Tent_Capacity, v.pref_id, " +
                "       ISNULL(ec.Name, '') + ' (' + ISNULL(ec.Code, '') + ')' AS city_name, " +
                "       CASE WHEN dr.Status = 1 THEN 'HO approved on ' + CONVERT(varchar(11), dr.Decided_On, 106) + ' - ' + dr.RC_Reason " +
                "            ELSE 'Deleted by RC' END AS delreq_text " +
                "FROM Exam_Venues v " +
                "LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID " +
                "OUTER APPLY (SELECT TOP 1 q.Status, q.Decided_On, q.RC_Reason FROM dbo.OABC_Venue_Delete_Request q " +
                "             WHERE q.Venue_ID = v.venue_id AND q.Exam_Month = v.exam_month AND q.Exam_Year = v.exam_year ORDER BY q.ID DESC) dr " +
                "WHERE ISNULL(v.RC_IsActive, 0) = 0 AND v.Venue_ID IS NOT NULL " +
                "  AND v.exam_month = @m AND v.exam_year = @y AND v.Exam_Centre_ID = @centre " +
                "ORDER BY ec.Name, v.venue_id", conn))
            {
                cmd.Parameters.AddWithValue("@m", m);
                cmd.Parameters.AddWithValue("@y", y);
                cmd.Parameters.AddWithValue("@centre", centre.Value);
                new SqlDataAdapter(cmd).Fill(dt);
            }

            using (SqlCommand cmd = new SqlCommand(
                "SELECT SUM(CASE WHEN ISNULL(RC_IsActive, 0) = 0 THEN 1 ELSE 0 END), " +
                "       SUM(CASE WHEN ISNULL(RC_IsActive, 0) = 1 THEN 1 ELSE 0 END) " +
                "FROM Exam_Venues WHERE Venue_ID IS NOT NULL AND exam_month = @m AND exam_year = @y AND Exam_Centre_ID = @centre", conn))
            {
                cmd.Parameters.AddWithValue("@m", m);
                cmd.Parameters.AddWithValue("@y", y);
                cmd.Parameters.AddWithValue("@centre", centre.Value);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read()) { deleted = ToInt(r[0]); active = ToInt(r[1]); }
                }
            }
        }

        lblDeletedSummary.Text = "Deleted venues: " + deleted + " &nbsp;|&nbsp; Active venues: " + active +
                                 " &nbsp;|&nbsp; Total: " + (deleted + active);

        if (dt.Rows.Count > 0)
        {
            gvDeleted.Visible = true;
            lblNoDeleted.Visible = false;
            gvDeleted.DataSource = SortByPriority(dt, cityCode);   // adds pri_text = old priority
            gvDeleted.DataBind();
        }
        else
        {
            gvDeleted.Visible = false;
            lblNoDeleted.Visible = true;
        }
    }

    protected void gvDeleted_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        PrepareGridRow(gvDeleted, e);
        if (e.Row.RowType == DataControlRowType.DataRow && string.IsNullOrWhiteSpace(e.Row.Cells[1].Text.Replace("&nbsp;", "")))
            e.Row.Cells[1].Text = "&ndash;";   // venue had no priority
    }

    protected void gvDeleted_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "RestoreVenue") return;

        if (IsCurrentSittingFrozen())
        {
            ShowDeletedPanel(hdnCityCode != null ? hdnCityCode.Value : "", FrozenText(), false);
            return;
        }

        int venueId;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out venueId) || venueId <= 0) return;

        string cityCode = hdnCityCode != null ? hdnCityCode.Value : "";
        string msg;
        bool ok = RestoreVenue(venueId, cityCode, out msg);
        ShowDeletedPanel(cityCode, msg, ok);
    }

    protected void btnCloseDeleted_Click(object sender, EventArgs e)
    {
        phDeletedPanel.Visible = false;
        lblDeletedMsg.Visible = false;
    }

    // Writes to the same OABC_History table as the priority log. Never blocks the main action.
    private void LogVenueAction(string actionType, int venueId, string oldVal, string newVal, string remarks)
    {
        string rcCode = GetRcCodeByUserId(loginUserNo);
        int? rcId = GetRegionalCenterId(rcCode);
        string rcName = GetRegionalCenterName(rcCode);
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"INSERT INTO OABC_History
                (Action_Type, Edit_User_Type, Edit_User_ID, Edit_User_Name, RC_ID, Exam_Centre_ID, Venue_Row_ID,
                 Exam_Month, Exam_Year, Old_Value, New_Value, Remarks, Created_On)
              SELECT @action, 'RC', @uid, @uname, @rc, v.Exam_Centre_ID, v.ID, v.Exam_Month, v.Exam_Year,
                     @old, @new, @rem, GETDATE()
              FROM Exam_Venues v WHERE v.Venue_ID = @venue", conn))
        {
            cmd.Parameters.AddWithValue("@action", actionType);
            cmd.Parameters.AddWithValue("@uid", loginUserNo);
            cmd.Parameters.AddWithValue("@uname", string.IsNullOrEmpty(rcName) ? "RC user" : rcName);
            cmd.Parameters.AddWithValue("@rc", rcId.HasValue ? (object)rcId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@old", oldVal);
            cmd.Parameters.AddWithValue("@new", newVal);
            cmd.Parameters.AddWithValue("@rem", remarks);
            cmd.Parameters.AddWithValue("@venue", venueId);
            conn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    #endregion

    // RC_Allowed_Level -> badges. "A" = both A parts (also every old venue), "A14" = only A (1-4), "A510" = only A (5-10).
    private static string RcLevelBadges(string value)
    {
        string v = (value ?? "").Trim().ToUpperInvariant();
        if (v.Length == 0) return "<span class=\"lv-none\">&ndash;</span>";

        bool a14 = v.IndexOf("A14", StringComparison.Ordinal) >= 0;
        bool a510 = v.IndexOf("A510", StringComparison.Ordinal) >= 0;
        bool aBoth = v.IndexOf("A", StringComparison.Ordinal) >= 0 && !a14 && !a510;

        StringBuilder sb = new StringBuilder();
        if (v.IndexOf("O", StringComparison.Ordinal) >= 0) sb.Append("<span class=\"lv-badge\">O</span>");
        if (aBoth || a14) sb.Append("<span class=\"lv-badge\">A (1-4)</span>");
        if (aBoth || a510) sb.Append("<span class=\"lv-badge\">A (5-10)</span>");
        if (v.IndexOf("B", StringComparison.Ordinal) >= 0) sb.Append("<span class=\"lv-badge\">B</span>");
        if (v.IndexOf("C", StringComparison.Ordinal) >= 0) sb.Append("<span class=\"lv-badge\">C</span>");
        if (v.IndexOf("T", StringComparison.Ordinal) >= 0) sb.Append("<span class=\"lv-badge\">T (CHMT)</span>");
        return sb.Length == 0 ? "<span class=\"lv-none\">&ndash;</span>" : sb.ToString();
    }

    protected void gvVenues_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        PrepareGridRow(gvVenues, e);
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        DataRowView drv = e.Row.DataItem as DataRowView;
        if (drv == null) return;

        // levels the RC selected for this venue (view only)
        Literal litRcLevels = e.Row.FindControl("litRcLevels") as Literal;
        if (litRcLevels != null)
            litRcLevels.Text = RcLevelBadges(drv["RC_Allowed_Level"] == DBNull.Value ? "" : Convert.ToString(drv["RC_Allowed_Level"]));

        int venueId = ToInt(drv["venue_id"]);
        int finalized = ToInt(drv["is_finalized"]);   // 0 = not uploaded, 1 = ES uploaded, 2 = Finalized by RC, 3 / 4 = HO accepted, -3 = HO rejected
        bool everFinalized = ToInt(drv["rc_ever_finalized"]) == 1;   // RC clicked Finalize at least once -> never deletable

        // Only active venues (RC_IsActive = 1) are listed here; deleted ones are under "Deleted Venues".
        // Row colour: light green once the venue is sent to HQ (Is_Finalized 2, 3 or 4), otherwise the normal colour.
        // The colour is also written on each cell itself (inline !important), so the site theme / master page CSS cannot override it.
        // A venue rejected by HO (Is_Finalized = -3) gets a light red row so the RC sees it at once.
        string rowColor = finalized >= 2 ? "#e8f5e9" : (finalized < 0 ? "#fdecea" : "");
        if (rowColor.Length > 0)
        {
            e.Row.CssClass = (e.Row.CssClass + (finalized < 0 ? " row-rejected" : " row-sent")).Trim();
            foreach (TableCell tc in e.Row.Cells)
            {
                string st = tc.Attributes["style"];
                tc.Attributes["style"] = (string.IsNullOrEmpty(st) ? "" : st.TrimEnd().TrimEnd(';') + ";") +
                                         "background-color:" + rowColor + " !important;";
            }
        }

        // ---- Delete icon: opens the "Are you sure?" popup. Not allowed once the venue is sent to HQ / accepted by HO. ----
        ImageButton imgDelete = e.Row.FindControl("imgDelete") as ImageButton;
        if (imgDelete != null)
        {
            string vCode = Convert.ToString(drv["venue_code"]);
            string vName = Convert.ToString(drv["centre_name"]);
            string vText = (vCode.Length > 0 && vName.Length > 0) ? vCode + " - " + vName : vCode + vName;
            imgDelete.OnClientClick = "return openDeleteModal(" + venueId + ", '" + HttpUtility.JavaScriptStringEncode(vText) + "');";

            if (finalized >= 3)
            {
                imgDelete.Enabled = false;
                imgDelete.ToolTip = "HO has already accepted this venue, so it cannot be deleted";
            }
            else if (finalized == 2)
            {
                imgDelete.Enabled = false;
                imgDelete.ToolTip = "This venue is finalized, so it can never be deleted";
            }
            else if (everFinalized)
            {
                imgDelete.Enabled = false;
                imgDelete.ToolTip = "This venue was finalized once, so it can never be deleted";
            }
        }

        // ---- Venue that cannot be deleted directly (finalized once) -> "Request Delete" to HO ----
        Literal litDelReq = e.Row.FindControl("litDelReq") as Literal;
        if (litDelReq != null && (finalized >= 2 || everFinalized))
        {
            if (imgDelete != null) imgDelete.Visible = false;

            int reqStatus = drv["delreq_status"] == DBNull.Value ? -1 : Convert.ToInt32(drv["delreq_status"]);   // 0 pending, 1 accepted, 2 rejected
            string html = "";
            if (reqStatus == 0)
                html = "<span class=\"delreq-wait\">Request pending at HO</span>";
            else
            {
                if (reqStatus == 2)
                    html = "<span class=\"delreq-no\">HO rejected: " + HttpUtility.HtmlEncode(Convert.ToString(drv["delreq_remark"])) + "</span>";
                if (!IsCurrentSittingFrozen())
                {
                    string name = Convert.ToString(drv["venue_code"]) + " - " + Convert.ToString(drv["centre_name"]);
                    html += "<button type=\"button\" class=\"delreq-btn\" data-id=\"" + venueId + "\" data-name=\"" +
                            HttpUtility.HtmlAttributeEncode(name) + "\" onclick=\"openDelReqModal(this);\">&#128465; Request Delete</button>";
                }
                else html += "<span class=\"delreq-no\">Frozen</span>";
            }
            litDelReq.Text = html;
        }

        // ---- Edit / Send: always shown ----
        LinkButton lnkEdit = e.Row.FindControl("lnkEdit") as LinkButton;
        if (lnkEdit != null) lnkEdit.Visible = true;          // always shown, Active or Inactive
        LinkButton lnkSendLink = e.Row.FindControl("lnkSendLink") as LinkButton;
        if (lnkSendLink != null) lnkSendLink.Visible = true;  // always shown, Active or Inactive

        // ---- sent before? -> tick + "Re-send link" and the time of the last send below the button ----
        Label lblLastSent = e.Row.FindControl("lblLastSent") as Label;
        int sentCount = drv["link_sent_count"] == DBNull.Value ? 0 : Convert.ToInt32(drv["link_sent_count"]);
        DateTime? lastSent = drv["link_last_sent_on"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(drv["link_last_sent_on"]);
        if (sentCount > 0 && !lastSent.HasValue) lastSent = DateTime.MinValue;
        if (lnkSendLink != null)
        {
            lnkSendLink.Text = lastSent.HasValue ? "&#10004; Re-send link (SMS/Email)" : "Send link (SMS/Email)";
            lnkSendLink.ToolTip = lastSent.HasValue
                ? "The link was already sent. Click to send it again to the ES and RC"
                : "Send the consent form link to the ES and RC by email and SMS";
        }
        if (lblLastSent != null)
        {
            // only the date and time of the last send (no "Sent N times")
            bool showLast = lastSent.HasValue && lastSent.Value != DateTime.MinValue;
            lblLastSent.Visible = showLast;
            if (showLast)
                lblLastSent.Text = "Last sent: " + lastSent.Value.ToString("dd-MMM-yyyy hh:mm tt");
        }

        // ---- Copy / Open consent link of this venue (works in the browser, no postback) ----
        Literal litLinkTools = e.Row.FindControl("litLinkTools") as Literal;
        if (litLinkTools != null)
        {
            string vLink = VenueConsentLink(venueId, drv["consent_link"] == DBNull.Value ? "" : Convert.ToString(drv["consent_link"]));
            if (IsCurrentSittingFrozen())
                litLinkTools.Text = "<span class=\"lnk-closed\" title=\"Venues are frozen - the consent link is closed\">Link closed</span>";
            else if (vLink.Length == 0)
                litLinkTools.Text = "";
            else
            {
                string a = HttpUtility.HtmlAttributeEncode(vLink);
                litLinkTools.Text =
                    "<div class=\"lnk-tools\">" +
                    "<button type=\"button\" class=\"lnk-btn\" data-link=\"" + a + "\" title=\"Copy the consent form link\" onclick=\"return copyVenueLink(this);\">&#128203; Copy</button>" +
                    "<button type=\"button\" class=\"lnk-btn\" data-link=\"" + a + "\" title=\"Open the consent form in a new tab\" onclick=\"return openVenueLink(this);\">&#8599; Open</button>" +
                    "</div>";
            }
        }

        // ---- PDF Download ----
        LinkButton lnkPdf = e.Row.FindControl("lnkPdf") as LinkButton;
        ImageButton imgPdf = e.Row.FindControl("imgPdf") as ImageButton;
        Label lblPdfNA = e.Row.FindControl("lblPdfNA") as Label;

        bool hasPdf = false;
        DateTime signedFileTime = DateTime.MinValue;   // fallback date for signed PDFs uploaded before Signed_Uploaded_On existed
        {
            string pdfPath = BuildConsentPdfPath(
                drv["pdf_year"], drv["pdf_month"], drv["pdf_rc_name"], drv["pdf_city_code"],
                drv["venue_code"], venueId);
            try
            {
                if (pdfPath != "" && System.IO.File.Exists(pdfPath))
                {
                    hasPdf = true;
                    signedFileTime = new System.IO.FileInfo(pdfPath).LastWriteTime;
                    string tip = "Uploaded on " + signedFileTime.ToString("dd-MMM-yyyy hh:mm tt");
                    if (lnkPdf != null) lnkPdf.ToolTip = tip;
                    if (imgPdf != null) imgPdf.ToolTip = "Download signed consent PDF - " + tip;
                }
            }
            catch { hasPdf = false; }       // storage not reachable -> "Not available"
        }
        if (lnkPdf != null) lnkPdf.Visible = hasPdf;
        if (imgPdf != null) imgPdf.Visible = hasPdf;
        if (lblPdfNA != null) lblPdfNA.Visible = !hasPdf;

        // ---- Consent form versions: read in BindVenues (one query for all rows, no extra DB call per row) ----
        //   acc_id     : latest saved form of the ES (for the System PDF), 0 = form not filled
        //   form_ver   : Exam_Venue_Consent_Submit.Form_Version   (+1 on every changed Submit)
        //   signed_ver : Exam_Venue_Consent_Submit.Signed_Version (form version of the uploaded signed PDF, 0 = unknown / old)
        int sysAccId = ToInt(drv["acc_id"]);
        int sysLatestVer = ToInt(drv["form_ver"]);
        int sysSignedVer = ToInt(drv["signed_ver"]);
        bool signedOutdated = hasPdf && ConsentUploadPanel.IsOutdated(sysLatestVer, sysSignedVer);

        // ---- system generated (unsigned) PDF + "Re-upload needed" when the form changed after the signed PDF ----
        LinkButton lnkSysPdf = e.Row.FindControl("lnkSysPdf") as LinkButton;
        Label lblSysPdfNA = e.Row.FindControl("lblSysPdfNA") as Label;
        Label lblSignedNote = e.Row.FindControl("lblSignedNote") as Label;
        if (lnkSysPdf != null)
        {
            lnkSysPdf.Visible = sysAccId > 0;
            lnkSysPdf.ToolTip = "Download the system generated (unsigned) PDF" + (sysLatestVer > 0 ? " - version " + sysLatestVer : "");
        }
        if (lblSysPdfNA != null) lblSysPdfNA.Visible = sysAccId <= 0;
        if (lblSignedNote != null) lblSignedNote.Visible = false;   // shown in the Consent Status column now

        // ---- form version under System PDF (e.g. "Form v3") ----
        Label lblSysVer = e.Row.FindControl("lblSysVer") as Label;
        if (lblSysVer != null)
        {
            lblSysVer.Visible = sysAccId > 0 && sysLatestVer > 0;
            lblSysVer.Text = "Form v" + sysLatestVer;
        }

        // ---- upload date + version under Signed PDF (e.g. "27-Nov-2026 (v2)") ----
        Label lblSignedInfo = e.Row.FindControl("lblSignedInfo") as Label;
        if (lblSignedInfo != null)
        {
            DateTime signedOn = drv["signed_on"] == DBNull.Value ? signedFileTime : Convert.ToDateTime(drv["signed_on"]);
            lblSignedInfo.Visible = hasPdf && signedOn != DateTime.MinValue;
            lblSignedInfo.Text = signedOn.ToString("dd-MMM-yyyy") + (sysSignedVer > 0 ? " (v" + sysSignedVer + ")" : "");
            lblSignedInfo.CssClass = "pdf-ver" + (signedOutdated ? " pdf-ver-old" : "");
        }

        // ---- Consent Status column ----
        Label lblConsentState = e.Row.FindControl("lblConsentState") as Label;
        if (lblConsentState != null)
        {
            string csText, csCss, csTip;
            if (sysAccId <= 0 && !hasPdf)
            {
                csText = "Form not filled"; csCss = "st-pill-na"; csTip = "The ES has not filled the consent form yet";
            }
            else if (finalized < 0)
            {
                csText = "Re-upload needed"; csCss = "st-pill-idle"; csTip = "HO rejected the signed PDF. The ES must upload a new signed PDF";
            }
            else if (!hasPdf)
            {
                csText = "Signed copy pending"; csCss = "st-pill-off"; csTip = "Form filled, but the ES has not uploaded the signed PDF yet";
            }
            else if (signedOutdated)
            {
                csText = "Re-upload needed"; csCss = "st-pill-idle";
                csTip = "The ES changed the form (now v" + sysLatestVer + ") after uploading the signed PDF (v" +
                        (sysSignedVer > 0 ? sysSignedVer : 1) + "). A new signed PDF is needed";
            }
            else
            {
                csText = "Complete"; csCss = "st-pill-on"; csTip = "The signed PDF matches the latest form" + (sysLatestVer > 0 ? " (v" + sysLatestVer + ")" : "");
            }
            lblConsentState.Text = csText;
            lblConsentState.CssClass = "st-pill " + csCss;
            lblConsentState.ToolTip = csTip;
        }

        // ---- HO froze the sitting: view only -> hide Edit / Send Link, disable Delete ----
        if (IsCurrentSittingFrozen())
        {
            if (lnkEdit != null) lnkEdit.Visible = false;
            if (lnkSendLink != null) lnkSendLink.Visible = false;
            if (imgDelete != null) { imgDelete.Enabled = false; imgDelete.ToolTip = "Frozen by HO - no changes allowed"; }
        }

        // ---- HQ Status: a clear status badge + one action button ----
        //   Is_Finalized 0 / 1 : "Not sent to HQ"  -> [Send to HQ]
        //   Is_Finalized 2     : "Sent to HQ"      -> [Withdraw]
        //   Is_Finalized 3     : "Accepted by HO"  - locked, no button
        //   Is_Finalized 4     : "Finalized by HO" - HO finalized + saved the venue, locked, no button
        //   Is_Finalized -3    : "Rejected by HO"  - locked, the ES must upload a new PDF
        Label lblHqState = e.Row.FindControl("lblHqState") as Label;
        LinkButton lnkStatus = e.Row.FindControl("lnkStatus") as LinkButton;

        string pillText, pillCss, pillTip;
        if (finalized >= 4)
        {
            pillText = "Finalized by HO"; pillCss = "st-pill-on"; pillTip = "HO has finalized and saved this venue (Is_Finalized = 4)";
        }
        else if (finalized == 3)
        {
            pillText = "Accepted by HO"; pillCss = "st-pill-on"; pillTip = "HO has accepted the consent form of this venue (Is_Finalized = 3)";
        }
        else if (finalized == 2)
        {
            pillText = "Finalized"; pillCss = "st-pill-on"; pillTip = "Finalized by RC - HQ can see this venue";
        }
        else if (finalized < 0)
        {
            pillText = "Rejected by HO"; pillCss = "st-pill-off"; pillTip = "HO rejected the consent form (Is_Finalized = -3). The ES must upload a new signed PDF";
        }
        else
        {
            pillText = "Unfinalized"; pillCss = "st-pill-idle";
            pillTip = everFinalized
                ? "Unfinalized - HQ cannot see this venue. It was finalized once, so it can never be deleted"
                : (hasPdf ? "Signed PDF received from the ES. Review it, then click Finalize" : "Click Finalize when this venue is ready");
        }
        if (lblHqState != null)
        {
            lblHqState.Text = pillText;
            lblHqState.CssClass = "hq-pill st-pill " + pillCss;
            lblHqState.ToolTip = pillTip;
        }

        if (lnkStatus != null)
        {
            if (finalized >= 3 || finalized < 0 || IsCurrentSittingFrozen())
            {
                lnkStatus.Visible = false;
            }
            else if (finalized == 2)
            {
                lnkStatus.Text = "Unfinalize";
                lnkStatus.CssClass = "btn-act btn-act-light";
                lnkStatus.ToolTip = "Unfinalize this venue (HQ will no longer see it)";
                lnkStatus.OnClientClick = "return confirmBusy('Unfinalize this venue?\\n\\nHQ will no longer see it.\\nNote: this venue still can NOT be deleted, because it was finalized once.', 'Updating status, please wait...');";
            }
            //else
            //{
            //    string never = everFinalized
            //        ? ""
            //        : "\\n\\nIMPORTANT: once you click Finalize, this venue can NEVER be deleted - not even after you Unfinalize it.";
            //    lnkStatus.Text = "Finalize";
            //    lnkStatus.CssClass = "btn-act";
            //    lnkStatus.ToolTip = "Finalize this venue (HQ can then see it)";
            //    lnkStatus.OnClientClick = signedOutdated
            //        ? "return confirmBusy('WARNING: the signed PDF is OUT OF DATE - the ES changed the form after signing it. Ask the ES to upload a new signed PDF." + never + "\\n\\nFinalize anyway?', 'Updating status, please wait...');"
            //        : hasPdf
            //        ? "return confirmBusy('Have you downloaded and reviewed the signed PDF?" + never + "\\n\\nClick OK to Finalize.', 'Updating status, please wait...');"
            //        : "return confirmBusy('The signed consent PDF is not uploaded yet." + never + "\\n\\nFinalize anyway?', 'Updating status, please wait...');";
            //}

            else
            {
                // same rule as the "Complete" badge of the Consent Status column
                bool consentComplete = hasPdf && !signedOutdated;

                string never = everFinalized
                    ? ""
                    : "\\n\\nIMPORTANT: once you click Finalize, this venue can NEVER be deleted - not even after you Unfinalize it.";
                lnkStatus.Text = "Finalize";
                lnkStatus.CssClass = "btn-act";

                if (consentComplete)
                {
                    lnkStatus.ToolTip = "Finalize this venue (HQ can then see it)";
                    lnkStatus.OnClientClick = "return confirmBusy('Have you downloaded and reviewed the signed PDF?" + never + "\\n\\nClick OK to Finalize.', 'Updating status, please wait...');";
                }
                else
                {
                    lnkStatus.Enabled = false;
                    lnkStatus.ToolTip = "Finalize is allowed only when Consent Status is Complete";
                    lnkStatus.OnClientClick = "return false;";
                    lnkStatus.Style["opacity"] = "0.5";
                    lnkStatus.Style["cursor"] = "not-allowed";
                }
            }
        }
    }

    protected void gvVenues_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "EditVenue" && e.CommandName != "ViewByHQ" && e.CommandName != "SendLink" &&
            e.CommandName != "DownloadPdf" && e.CommandName != "DownloadSysPdf")
            return;

        int rowIndex;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out rowIndex))
            return;
        if (gvVenues.DataKeys.Count == 0 || rowIndex < 0 || rowIndex >= gvVenues.DataKeys.Count)
            return;

        int venueId = Convert.ToInt32(gvVenues.DataKeys[rowIndex].Value);

        if (!VenueOwnedByMe(venueId))
        {
            BindVenues();
            phVenuePanel.Visible = true;
            ShowRowMessage("This venue does not belong to your Regional Center.", false);
            return;
        }

        if (e.CommandName == "DownloadPdf")
        {
            DownloadConsentPdf(venueId);
            return;
        }

        if (e.CommandName == "DownloadSysPdf")
        {
            OpenSystemPdf(venueId);
            return;
        }

        if (RefuseIfFrozen()) return;   // frozen by HO: Edit, Send Link, Send to HQ / Withdraw are all stopped

        if (e.CommandName == "SendLink")
        {
            int sendActive, sendFin;
            GetVenueState(venueId, out sendActive, out sendFin);
            if (sendActive != 1)
            {
                BindVenues();
                phVenuePanel.Visible = true;
                ShowRowMessage("The consent link cannot be sent for a deleted venue. Restore it from Deleted Venues first.", false);
                return;
            }
            // anti-abuse: the same venue can be sent only once a minute (stops e-mail / SMS flooding)
            string thKey = "SendLinkAt_" + venueId;
            if (Session[thKey] is DateTime && (DateTime.Now - (DateTime)Session[thKey]).TotalSeconds < 60)
            {
                BindVenues();
                phVenuePanel.Visible = true;
                ShowRowMessage("The consent link was sent a moment ago. Please wait one minute before sending it again.", false);
                return;
            }
            Session[thKey] = DateTime.Now;
            SendConsentLinkToEsAndRc(venueId);
            BindVenues();                 // re-bind so the row shows "Re-send link" and the new last-sent time
            phVenuePanel.Visible = true;  // keep the venue panel open after the postback
            return;
        }

        if (e.CommandName == "EditVenue")
        {
            int loadedStateId = 0;
            int loadedDistrictId = 0;
            bool[] savedLevels = new bool[6];   // O, A (1-4), A (5-10), B, C as saved on the venue

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql =
                    @"SELECT es_name, es_phone, es_mail, venue_name, district_name, state_id, Tent_Capacity,
                             district_id, venue_code, exam_centre_type_id, pref_id,
                             RC_Allowed_Level
                      FROM Exam_Venues WHERE venue_id = @venue_id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@venue_id", venueId);
                    conn.Open();
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            txtEsName.Text = rdr["es_name"].ToString();
                            txtEsPhone.Text = rdr["es_phone"].ToString();
                            txtEsMail.Text = rdr["es_mail"].ToString();
                            txtEsPhoneConfirm.Text = txtEsPhone.Text;
                            txtEsMailConfirm.Text = txtEsMail.Text;
                            txtCentreName.Text = rdr["venue_name"].ToString();
                            txtCapacity.Text = rdr["Tent_Capacity"] == DBNull.Value ? "" : rdr["Tent_Capacity"].ToString();
                            txtVenueCode.Text = rdr["venue_code"] == DBNull.Value ? "" : rdr["venue_code"].ToString();
                            txtVenueCode.Enabled = false;
                            hdnVenueId.Value = venueId.ToString();
                            litFormTitle.Text = "Edit Venue";
                            // priority of an existing venue is changed with "Set Priority", so it is only shown here
                            int curPri = ParsePriority(rdr["pref_id"] == DBNull.Value ? "" : rdr["pref_id"].ToString(),
                                hdnCityCode != null ? hdnCityCode.Value : "");
                            txtPriority.Text = curPri == int.MaxValue ? "" : curPri.ToString();
                            txtPriority.Enabled = false;

                            if (rdr["state_id"] != DBNull.Value)
                                int.TryParse(rdr["state_id"].ToString(), out loadedStateId);
                            if (rdr["district_id"] != DBNull.Value)
                                int.TryParse(rdr["district_id"].ToString(), out loadedDistrictId);

                            if (rdr["exam_centre_type_id"] != DBNull.Value)
                            {
                                ListItem t = ddlExamCentreType.Items.FindByValue(rdr["exam_centre_type_id"].ToString());
                                if (t != null) { ddlExamCentreType.ClearSelection(); t.Selected = true; }
                            }
                            string allowed = rdr["RC_Allowed_Level"] == DBNull.Value ? "" : rdr["RC_Allowed_Level"].ToString().ToUpperInvariant();
                            // RC_Allowed_Level: "A" = both A parts (also every old venue), "A14" = only 1-4, "A510" = only 5-10
                            bool onlyA14 = allowed.Contains("A14");
                            bool onlyA510 = allowed.Contains("A510");
                            bool bothA = allowed.Contains("A") && !onlyA14 && !onlyA510;
                            savedLevels[0] = allowed.Contains("O");
                            savedLevels[1] = bothA || onlyA14;
                            savedLevels[2] = bothA || onlyA510;
                            savedLevels[3] = allowed.Contains("B");
                            savedLevels[4] = allowed.Contains("C");
                            savedLevels[5] = allowed.Contains("T");
                        }
                    }
                }
            }

            // lock / tick the level boxes by the Exam_Centre_Type rule, then show the saved tick on the boxes the RC may change
            int editTypeId;
            int.TryParse(ddlExamCentreType.SelectedValue, out editTypeId);
            ApplyLevelRules(editTypeId, false);
            CheckBox[] editBoxes = LevelBoxes();
            for (int i = 0; i < editBoxes.Length; i++)
                if (editBoxes[i].Enabled) editBoxes[i].Checked = savedLevels[i];

            BindStateDropdown();
            if (loadedStateId > 0)
            {
                ListItem st = ddlState.Items.FindByValue(loadedStateId.ToString());
                if (st != null) { ddlState.ClearSelection(); st.Selected = true; }
                BindDistrictDropdown(loadedStateId);
            }
            if (loadedDistrictId > 0)
            {
                ListItem d = ddlDistrict.Items.FindByValue(loadedDistrictId.ToString());
                if (d != null) { ddlDistrict.ClearSelection(); d.Selected = true; }
            }

            phVenuePanel.Visible = true;
        }
        else if (e.CommandName == "ViewByHQ")
        {
            string toggleMsg;
            bool toggleOk = SendToHq(venueId, out toggleMsg);
            BindVenues();
            string cityCode = hdnCityCode != null ? hdnCityCode.Value : lblActiveCityCode.Text.Trim();
            SetVenueCodeTextBox(cityCode);
            phVenuePanel.Visible = true;
            ShowRowMessage(toggleMsg, toggleOk);
        }
    }

    protected void btnSaveVenue_Click(object sender, EventArgs e)
    {
        if (RefuseIfFrozen()) return;

        if (!Page.IsValid)
        {
            BindVenues();
            phVenuePanel.Visible = true;
            return;
        }

        // Page refresh (F5) after a save re-sends the same Save POST -> would add one more venue each time. Refuse it.
        string saveTok = ViewState["SaveTok"] as string;
        HashSet<string> usedToks = Session["UsedSaveToks"] as HashSet<string>;
        if (usedToks == null) { usedToks = new HashSet<string>(); Session["UsedSaveToks"] = usedToks; }
        if (saveTok != null && usedToks.Contains(saveTok))
        {
            ClearVenueForm();
            BindVenues();
            phVenuePanel.Visible = true;
            ShowRowMessage("This venue was already saved. The page refresh was ignored - nothing was added.", false);
            return;
        }
        int prefId;
        if (!int.TryParse(hdnPrefId.Value, out prefId)) return;

        int venueId;
        int.TryParse(hdnVenueId.Value, out venueId);

        // hdnVenueId is a hidden field: an edit is allowed only on a venue of this RC
        if (venueId > 0 && !VenueOwnedByMe(venueId))
        {
            ClearVenueForm();
            BindVenues();
            phVenuePanel.Visible = true;
            ShowRowMessage("This venue does not belong to your Regional Center.", false);
            return;
        }

        if (txtEsName.Text.Trim() == "")
        {
            BindVenues();
            phVenuePanel.Visible = true;
            return;
        }

        // the browser checks are not enough: validate everything again on the server
        string inputErr = ValidateVenueInput();
        if (inputErr.Length > 0)
        {
            BindVenues();
            phVenuePanel.Visible = true;
            ShowRowMessage(inputErr, false);
            return;
        }

        int examMonth, examYear;
        if (!TryGetExamSession(out examMonth, out examYear))
        {
            int.TryParse(ddlExamMonth.SelectedValue, out examMonth);
            int.TryParse(ddlExamYear.SelectedValue, out examYear);
        }
        if (examMonth < 1 || examMonth > 12 || examYear < 1900)
        {
            lblNoData.Text = "Please click Show and select Exam Month / Year first.";
            lblNoData.Visible = true;
            phVenuePanel.Visible = true;
            return;
        }

        Session["exam_month"] = examMonth;
        Session["exam_year"] = examYear;

        if (GetBaseUrl().Length == 0)
        {
            System.Diagnostics.Trace.TraceError("ConsentBaseUrl is missing or not https in web.config appSettings.");
            lblNoData.Text = "The venue could not be saved. Please contact the administrator.";
            lblNoData.Visible = true;
            phVenuePanel.Visible = true;
            return;
        }

        int createdBy = loginUserNo;

        string cityCode = "";
        if (hdnCityCode != null && !string.IsNullOrEmpty(hdnCityCode.Value))
            cityCode = hdnCityCode.Value.Trim();

        string cityName = "";
        // if (lblActiveCityCode != null && !string.IsNullOrEmpty(lblActiveCityCode.Text))
        //    cityName = lblActiveCityCode.Text.Trim();
        // if (string.IsNullOrEmpty(cityName) && !string.IsNullOrEmpty(cityCode))
        //    cityName = GetCityNameByCode(cityCode);

         cityName = string.IsNullOrEmpty(cityCode) ? "" : GetCityNameByCode(cityCode);

        if (string.IsNullOrEmpty(cityCode))
        {
            lblNoData.Text = "Exam city is missing. Please open venues from the city list again.";
            lblNoData.Visible = true;
            phVenuePanel.Visible = true;
            return;
        }

        if (!CityAllowed(cityCode))
        {
            lblNoData.Text = "This exam city does not belong to your Regional Center.";
            lblNoData.Visible = true;
            phVenuePanel.Visible = true;
            return;
        }

        int? examCentreId = GetExamCentreId(cityCode);
        if (!examCentreId.HasValue)
        {
            lblNoData.Text = "Exam centre not found for the selected city.";
            lblNoData.Visible = true;
            phVenuePanel.Visible = true;
            return;
        }

        // ---- Priority typed by the RC (new venue only). Empty = last priority. ----
        int reqPriority = 0;
        if (venueId == 0)
        {
            string priText = txtPriority.Text.Trim();
            if (priText.Length > 0)
            {
                int maxPos = GetPriorityVenues(cityCode, examMonth, examYear).Rows.Count + 1;
                string priErr = "";
                if (!int.TryParse(priText, out reqPriority) || reqPriority < 1)
                    priErr = "Priority must be a whole number of 1 or more. Leave it empty to put the venue last.";
                else if (reqPriority > maxPos)
                    priErr = "Priority can be from 1 to " + maxPos + ". Leave it empty to put the venue last.";
                else if (IsSittingFrozen(examMonth, examYear))
                    priErr = "This exam sitting is frozen by HO, so a priority cannot be set. Leave the Priority box empty.";
                if (priErr.Length > 0)
                {
                    BindVenues();
                    phVenuePanel.Visible = true;
                    ShowRowMessage(priErr, false);
                    return;
                }
            }
        }

        string rcCode = GetRcCodeByUserId(loginUserNo);
        int? regionalCenterId = GetRegionalCenterId(rcCode);

        object capacityValue = DBNull.Value;
        if (!string.IsNullOrWhiteSpace(txtCapacity.Text))
        {
            int cap;
            if (int.TryParse(txtCapacity.Text.Trim(), out cap))
                capacityValue = cap;
        }

        int stateIdVal = 0;
        if (!int.TryParse(ddlState.SelectedValue, out stateIdVal) || stateIdVal == 0)
        {
            if (ddlState.Items.Count == 2)
                int.TryParse(ddlState.Items[1].Value, out stateIdVal);
        }

        int districtIdVal = 0;
        int.TryParse(ddlDistrict.SelectedValue, out districtIdVal);
        string districtName = (ddlDistrict.SelectedItem != null && districtIdVal > 0)
            ? ddlDistrict.SelectedItem.Text : "";

        int examCentreTypeId = 0;
        int.TryParse(ddlExamCentreType.SelectedValue, out examCentreTypeId);

        // Levels: decided by the Exam_Centre_Type table, NOT by the posted check boxes (a disabled box is never posted).
        //   rule 1 = always on, rule 0 = what the RC ticked, NULL = off
        // Five boxes: O, A (1-4), A (5-10), B, C - each follows its own column of Exam_Centre_Type (O, A14, A510, B, C).
        int[] levelRule = GetLevelRules(examCentreTypeId);
        CheckBox[] levelBoxes = LevelBoxes();
        bool[] lv = new bool[6];
        for (int i = 0; i < 6; i++)
        {
            int rl = levelRule[BoxRule[i]];
            lv[i] = rl == 1 || (rl == 0 && levelBoxes[i].Checked);
        }

        // stored like Finalized_Level: letters in the fixed order O, A, B, C  (e.g. "OAB", "OA")
        // A part is written inside the same value:  both parts = "A" (same as before), only 1-4 = "A14", only 5-10 = "A510".
        // Every value still contains the letter A, so pages that test Contains("A") keep working.
        // Store A (1-4) and A (5-10) separately.
        // Do not combine both into "A".

        string aText =
            (lv[1] ? "A14" : "") +
            (lv[2] ? "A510" : "");

        string allowedLevel =
            (lv[0] ? "O" : "") +
            aText +
            (lv[3] ? "B" : "") +
            (lv[4] ? "C" : "") +
            (lv[5] ? "T" : "");
        if (allowedLevel.Length == 0)
        {
            BindVenues();
            phVenuePanel.Visible = true;
            ShowRowMessage("Please select at least one level (O / A (1-4) / A (5-10) / B / C / T).", false);
            return;
        }

        if (venueId == 0)
            SetVenueCodeTextBox(cityCode, txtVenueCode.Text.Trim());   // keeps the code shown on the form if it is still free

        string venueCode = txtVenueCode.Text.Trim();

        // Old venue code (is_old = 1, earlier exam cycle): update that venue row with the new details instead of inserting a new row
        int takeoverId = 0;
        if (venueId == 0 && venueCode.Length > 0)
            takeoverId = FindOldVenueRowId(venueCode, cityCode, examCentreId.Value, examMonth, examYear);

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql;
                if (venueId > 0)
                {
                    sql = @"UPDATE Exam_Venues SET
                    es_name = @es_name,
                    es_phone = @es_phone,
                    es_mail = @es_mail,
                    venue_name = @centre_name,
                    district_name = @district_name,
                    district_id = @district_id,
                    state_id = @state_id,
                    Tent_Capacity = @capacity,
                    venue_code = @venue_code,
                    exam_centre_type_id = @exam_centre_type_id,
                    RC_Allowed_Level = @allowed,
                    Finalized_Level = @allowed,
                    Exam_Centre_ID = @exam_centre_id,
                    Rc_ID = @regional_center_id,
                    City = @city,
                    RC_Login_User_No = ISNULL(RC_Login_User_No, @rc_login_user_no)
                WHERE venue_id = @venue_id
                  AND Exam_Centre_ID IN (SELECT id FROM Exam_Center WHERE Regional_Center_ID = @regional_center_id)";
                }
                else if (takeoverId > 0)
                {
                    // old venue code reused in this cycle: venue_code / is_old / FirstFill stay as they are
                    sql = @"UPDATE Exam_Venues SET
                    es_name = @es_name,
                    es_phone = @es_phone,
                    es_mail = @es_mail,
                    venue_name = @centre_name,
                    district_name = @district_name,
                    district_id = @district_id,
                    state_id = @state_id,
                    Tent_Capacity = @capacity,
                    exam_centre_type_id = @exam_centre_type_id,
                    RC_Allowed_Level = @allowed,
                    Exam_Centre_ID = @exam_centre_id,
                    Rc_ID = @regional_center_id,
                    City = @city,
                    Venue_ID = ISNULL(Venue_ID, (SELECT ISNULL(MAX(venue_id), 0) + 1 FROM Exam_Venues WITH (UPDLOCK, HOLDLOCK))),
                    Pref_Id = @pref_id,
                    Exam_Month = @exam_month,
                    Exam_Year = @exam_year,
                    RC_IsActive = 1,
                    Freeze_Status = 0,
                    Created_By = @created_by,
                    RC_Login_User_No = @rc_login_user_no,
                    Is_Finalized = 0,
                    RC_Ever_Finalized = 0,
                    Link_Sent_Count = 0,
                    Link_Last_Sent_On = NULL,
                    Finalized_Level = @allowed,
                    Final_Capacity = NULL,
                    Consent_Link = NULL
                WHERE ID = @venue_id AND is_old = 1
                  AND (Venue_ID IS NULL OR ISNULL(Exam_Month, 0) <> @exam_month OR ISNULL(Exam_Year, 0) <> @exam_year)";
                }
                else
                {
                    sql = @"INSERT INTO Exam_Venues
                (venue_id, pref_id, es_name, es_phone, es_mail, venue_name, district_name, district_id, state_id,
                 Tent_Capacity, venue_code, exam_centre_type_id, RC_Allowed_Level, Finalized_Level,
                 exam_month, exam_year, RC_IsActive, created_by, Exam_Centre_ID, Rc_ID, City, Is_Finalized,
                 RC_Login_User_No)
                VALUES
                (
                    (SELECT ISNULL(MAX(venue_id), 0) + 1 FROM Exam_Venues WITH (UPDLOCK, HOLDLOCK)),
                    @pref_id, @es_name, @es_phone, @es_mail, @centre_name, @district_name, @district_id, @state_id,
                    @capacity, @venue_code, @exam_centre_type_id, @allowed, @allowed,
                    @exam_month, @exam_year, 1, @created_by, @exam_centre_id, @regional_center_id, @city, 0,
                    @rc_login_user_no
                )";
                }

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@es_name", txtEsName.Text.Trim());
                    cmd.Parameters.AddWithValue("@es_phone",
                        string.IsNullOrWhiteSpace(txtEsPhone.Text) ? (object)DBNull.Value : txtEsPhone.Text.Trim());
                    cmd.Parameters.AddWithValue("@es_mail",
                        string.IsNullOrWhiteSpace(txtEsMail.Text) ? (object)DBNull.Value : txtEsMail.Text.Trim());
                    cmd.Parameters.AddWithValue("@centre_name",
                        string.IsNullOrWhiteSpace(txtCentreName.Text) ? (object)DBNull.Value : txtCentreName.Text.Trim());
                    cmd.Parameters.AddWithValue("@district_name",
                        string.IsNullOrWhiteSpace(districtName) ? (object)DBNull.Value : districtName);
                    cmd.Parameters.AddWithValue("@district_id",
                        districtIdVal > 0 ? (object)districtIdVal : DBNull.Value);
                    cmd.Parameters.AddWithValue("@state_id",
                        stateIdVal > 0 ? (object)stateIdVal : DBNull.Value);
                    cmd.Parameters.AddWithValue("@capacity", capacityValue);
                    cmd.Parameters.AddWithValue("@venue_code",
                        string.IsNullOrWhiteSpace(venueCode) ? (object)DBNull.Value : venueCode);
                    cmd.Parameters.AddWithValue("@exam_centre_type_id",
                        examCentreTypeId > 0 ? (object)examCentreTypeId : DBNull.Value);
                    cmd.Parameters.AddWithValue("@allowed", allowedLevel);
                    cmd.Parameters.AddWithValue("@exam_centre_id", examCentreId.Value);
                    cmd.Parameters.AddWithValue("@regional_center_id",
                        regionalCenterId.HasValue ? (object)regionalCenterId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@city",
                        string.IsNullOrWhiteSpace(cityName) ? (object)DBNull.Value : cityName);
                    cmd.Parameters.AddWithValue("@rc_login_user_no", loginUserNo);   // RC login user who saved this venue

                    if (venueId > 0)
                    {
                        cmd.Parameters.AddWithValue("@venue_id", venueId);
                    }
                    else
                    {
                        if (takeoverId > 0) cmd.Parameters.AddWithValue("@venue_id", takeoverId);
                        cmd.Parameters.AddWithValue("@pref_id", prefId);
                        cmd.Parameters.AddWithValue("@created_by", createdBy);
                        cmd.Parameters.AddWithValue("@exam_month", examMonth);
                        cmd.Parameters.AddWithValue("@exam_year", examYear);
                        // do not add @created_on unless the column is in the INSERT list
                    }

                    conn.Open();
                    int savedRows = cmd.ExecuteNonQuery();
                    if (takeoverId > 0 && savedRows == 0)
                        throw new InvalidOperationException("VENUE_CODE_TAKEN");
                    if (venueId > 0 && savedRows == 0)
                        throw new InvalidOperationException("VENUE_NOT_ALLOWED");
                }
            }
        }
        catch (Exception ex)
        {
            string shown = "The venue could not be saved. Please check the details and try again.";
            if (ex.Message == "VENUE_CODE_TAKEN")
                shown = "This venue code was just taken by another user. Please try again.";
            else
            {
                SqlException sx = ex as SqlException;
                // 2628 / 8152 = text longer than the column (e.g. RC_Allowed_Level too short for the selected levels)
                if (sx != null && (sx.Number == 2628 || sx.Number == 8152))
                    shown = "The venue could not be saved: the selected levels (" + allowedLevel + ") are longer than the RC_Allowed_Level column. Please ask the administrator to widen that column.";
                else if (sx != null && sx.Number >= 50002 && sx.Number <= 50006)      // NEW
                    shown = sx.Message;   // trigger messages are written for the user      // NEW
                else if (sx != null)
                    shown = "The venue could not be saved (database error " + sx.Number + "). Please contact the administrator.";
            }
            System.Diagnostics.Trace.TraceError("btnSaveVenue: " + ex);
            BindVenues();
            phVenuePanel.Visible = true;
            ShowRowMessage(shown, false);   // shown inside the venue panel, next to the form
            return;
        }

        // saved: this token is used up; the page gets a new one for the next Save
        if (saveTok != null) usedToks.Add(saveTok);
        ViewState["SaveTok"] = Guid.NewGuid().ToString("N");

        // Resolve new venue_id
        int venueIdForLink = venueId;
        if (venueId == 0 && takeoverId > 0)
        {
            // old row reused: takeoverId is its identity ID; the Venue_ID was just assigned by the update
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("SELECT Venue_ID FROM Exam_Venues WHERE ID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", takeoverId);
                conn.Open();
                venueIdForLink = ToInt(cmd.ExecuteScalar());
            }
        }
        if (venueIdForLink == 0)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql =
                    @"SELECT MAX(venue_id) FROM Exam_Venues
                  WHERE Exam_Centre_ID = @exam_centre_id
                    AND exam_month = @exam_month
                    AND exam_year = @exam_year
                    AND created_by = @created_by";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@exam_centre_id", examCentreId.Value);
                    cmd.Parameters.AddWithValue("@exam_month", examMonth);
                    cmd.Parameters.AddWithValue("@exam_year", examYear);
                    cmd.Parameters.AddWithValue("@created_by", createdBy);
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        venueIdForLink = Convert.ToInt32(result);
                }
            }
        }

        // Place the new venue at the typed priority (empty = last) and renumber the other venues of this city.
        int finalPriority = 0;
        if (venueId == 0 && venueIdForLink > 0)
        {
            try { finalPriority = ApplyNewVenuePriority(cityCode, examCentreId.Value, examMonth, examYear, venueIdForLink, reqPriority); }
            catch { finalPriority = 0; }
        }

        string token = EncryptDecrypt.EncryptString(venueIdForLink.ToString());
        string urlToken = HttpUtility.UrlEncode(token);
        string consentLink = GetBaseUrl()
            + ResolveUrl("~/HO/ExamCentreConsent.aspx") + "?v=" + urlToken;
        txtConsentLink.Text = consentLink;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "UPDATE Exam_Venues SET consent_link = @consent_link WHERE venue_id = @venue_id", conn))
        {
            cmd.Parameters.AddWithValue("@consent_link", consentLink);
            cmd.Parameters.AddWithValue("@venue_id", venueIdForLink);
            conn.Open();
            cmd.ExecuteNonQuery();
        }

        lblCopyStatus.Visible = false;
        hdnShowConsentPopup.Value = "1";
        if (venueId == 0) ClearVenueCodePreview(cityCode);   // a new venue was really added: next one gets a new code
        ClearVenueForm();
        BindVenues();
        BindCityPreferenceGrid(examMonth, examYear);
        phVenuePanel.Visible = true;
        if (finalPriority > 0)
            ShowRowMessage("Venue saved. Priority " + finalPriority.ToString("00") + " is set.", true);
    }

    #region Venue priority (Exam_Venues.Pref_Id = city code + 2-digit priority, e.g. HKEKD01)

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

    // Returns the venues ordered by priority (Pref_Id number part) and adds a "pri_text" column (01, 02 ...).
    private DataTable SortByPriority(DataTable dt, string cityCode)
    {
        List<DataRow> rows = new List<DataRow>();
        foreach (DataRow dr in dt.Rows) rows.Add(dr);
        rows.Sort(delegate (DataRow x, DataRow y)
        {
            int px = ParsePriority(Convert.ToString(x["pref_id"]), cityCode);
            int py = ParsePriority(Convert.ToString(y["pref_id"]), cityCode);
            if (px != py) return px.CompareTo(py);
            return Convert.ToInt32(x["venue_id"]).CompareTo(Convert.ToInt32(y["venue_id"]));
        });

        DataTable res = dt.Clone();
        res.Columns.Add("pri_text", typeof(string));
        foreach (DataRow dr in rows)
        {
            DataRow nr = res.NewRow();
            foreach (DataColumn col in dt.Columns) nr[col.ColumnName] = dr[col];
            int p = ParsePriority(Convert.ToString(dr["pref_id"]), cityCode);
            nr["pri_text"] = p == int.MaxValue ? "" : p.ToString("00");
            res.Rows.Add(nr);
        }
        return res;
    }

    // Puts the new (or restored) venue at position reqPos (0 or too big = last) among the active venues of the city
    // and renumbers all of them: Pref_Id = city code + 2-digit priority. Returns the final position (0 = nothing done).
    // newVenueId = 0: nobody is moved, the active venues are just renumbered 01, 02, 03 ... (used after a delete).
    private int ApplyNewVenuePriority(string cityCode, int examCentreId, int examMonth, int examYear, int newVenueId, int reqPos)
    {
        if (IsSittingFrozen(examMonth, examYear)) return 0;

        DataTable dt = GetPriorityVenues(cityCode, examMonth, examYear);   // active venues of this city + sitting
        List<DataRow> rows = new List<DataRow>();
        foreach (DataRow dr in dt.Rows) rows.Add(dr);
        rows.Sort(delegate (DataRow x, DataRow y)
        {
            int px = ParsePriority(Convert.ToString(x["pref_id"]), cityCode);
            int py = ParsePriority(Convert.ToString(y["pref_id"]), cityCode);
            if (px != py) return px.CompareTo(py);
            return Convert.ToInt32(x["venue_id"]).CompareTo(Convert.ToInt32(y["venue_id"]));
        });

        int index = rows.Count - 1;
        if (newVenueId > 0)
        {
            DataRow newRow = null;
            foreach (DataRow r in rows)
                if (Convert.ToInt32(r["venue_id"]) == newVenueId) { newRow = r; break; }
            if (newRow == null) return 0;

            rows.Remove(newRow);
            index = (reqPos < 1 || reqPos > rows.Count + 1) ? rows.Count : reqPos - 1;   // empty -> last
            rows.Insert(index, newRow);
        }

        List<string[]> changes = new List<string[]>();   // venueId, old, new
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            for (int i = 0; i < rows.Count; i++)
            {
                string oldPref = Convert.ToString(rows[i]["pref_id"]).Trim();
                string newPref = cityCode + (i + 1).ToString("00");
                if (string.Equals(oldPref, newPref, StringComparison.OrdinalIgnoreCase)) continue;

                using (SqlCommand cmd = new SqlCommand(
                    "UPDATE Exam_Venues SET Pref_Id = @pref " +
                    "WHERE venue_id = @venue_id AND Exam_Centre_ID = @centre " +
                    "  AND exam_month = @m AND exam_year = @y AND RC_IsActive = 1", conn))
                {
                    cmd.Parameters.AddWithValue("@pref", newPref);
                    cmd.Parameters.AddWithValue("@venue_id", Convert.ToInt32(rows[i]["venue_id"]));
                    cmd.Parameters.AddWithValue("@centre", examCentreId);
                    cmd.Parameters.AddWithValue("@m", examMonth);
                    cmd.Parameters.AddWithValue("@y", examYear);
                    if (cmd.ExecuteNonQuery() > 0)
                        changes.Add(new string[] { Convert.ToString(rows[i]["venue_id"]), oldPref.Length == 0 ? "-" : oldPref, newPref });
                }
            }
        }

        foreach (string[] ch in changes)
        {
            try { LogPriorityHistory(int.Parse(ch[0]), ch[1], ch[2], examCentreId, examMonth, examYear); }
            catch { /* history must never block saving */ }
        }
        return index + 1;
    }

    // ---- RC FREEZE BUTTON: the RC freezes ITS OWN venues for the shown exam ----
    // It runs sp_OABC_Freeze_Rc with By_Role = 'RC': Exam_Venues.Freeze_Status = 1 for ALL venues of this Regional Center (all cities) for the shown exam,
    // and one OABC_Freeze_Log row (who, when). Everything follows from the flag: this page becomes view only, the HO page shows the Regional Center as
    // frozen (badge "Frozen by RC") and the consent links of its venues close. Only HO can unfreeze (Unfreeze button on the HO page); the procedure refuses an UNFREEZE from RC.
    protected void btnFreezeRc_Click(object sender, EventArgs e)
    {
        int m, y;
        if (!TryGetExamSession(out m, out y))
        {
            ShowFreezeMsg("Please select the exam and click Show first.", false);
            return;
        }

        _frozenFlag = -1; _frozenByRcFlag = -1;
        if (IsSittingFrozen(m, y))
        {
            ShowFreezeMsg("Your venues are already frozen for this exam.", false);
            return;
        }

        string rcCode = GetRcCodeByUserId(loginUserNo);
        int? rcId = GetRegionalCenterId(rcCode);
        if (!rcId.HasValue)
        {
            ShowFreezeMsg("Your Regional Center could not be found. Please contact HO.", false);
            return;
        }
        string rcName = GetRegionalCenterName(rcCode);
        string period = (m == 1 ? "January" : m == 7 ? "July" : m.ToString()) + " " + y;
        // Find the exception students first: this saves them as PENDING, which the capacity check and the case list read
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_RC_Shift_Detect", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.AddWithValue("@Rc_ID", rcId.Value);
                cmd.Parameters.AddWithValue("@Exam_Month", m);
                cmd.Parameters.AddWithValue("@Exam_Year", y);
                cmd.Parameters.AddWithValue("@By_User_ID", loginUserNo);
                cmd.Parameters.AddWithValue("@By_User_Name", string.IsNullOrEmpty(rcName) ? "RC user" : rcName);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("usp_RC_Shift_Detect: " + ex);
            ShowFreezeMsg("Could not find the exception students. Nothing was frozen. Please contact HQ.", false);
            return;
        }
        // stop the freeze while a city still needs a venue (short message + "See details" popup with every city / level)
        bool checkOk;
        StringBuilder detailRows = new StringBuilder();
        HashSet<string> pendingCities = new HashSet<string>();
        int pendingTotal = 0;
        StringBuilder venueRows = new StringBuilder();   // PDF not uploaded / not finalized
        int venueIssues = 0;
        const string tdStyle = "border:1px solid #c3d0db;padding:4px 8px;";
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_RC_Freeze_My_Venues_Check_A14_A510", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.AddWithValue("@Rc_ID", rcId.Value);
                cmd.Parameters.AddWithValue("@Exam_Month", m);
                cmd.Parameters.AddWithValue("@Exam_Year", y);
                SqlParameter ok = cmd.Parameters.Add("@Is_OK", SqlDbType.Bit);
                ok.Direction = ParameterDirection.Output;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    r.NextResult();   // skip result set 1 (one row per city), use result set 2 (level wise)
                    while (r.Read())
                    {
                        pendingTotal++;
                        string cityTxt = Convert.ToString(r["City"]);
                        pendingCities.Add(cityTxt);
                        int pend = ToInt(r["Students_Pending"]);
                        detailRows.Append("<tr>")
                            .Append("<td style='" + tdStyle + "'>").Append(HttpUtility.HtmlEncode(cityTxt)).Append("</td>")
                            .Append("<td style='" + tdStyle + "'>").Append(HttpUtility.HtmlEncode(Convert.ToString(r["Level_Name"]))).Append("</td>")
                            .Append("<td style='" + tdStyle + "text-align:center;'>").Append(ToInt(r["Students_Applied_Max"])).Append("</td>")
                            .Append("<td style='" + tdStyle + "'>").Append(HttpUtility.HtmlEncode(Convert.ToString(r["Busiest_Module"]))).Append("</td>")
                            .Append("<td style='" + tdStyle + "text-align:center;'>").Append(ToInt(r["Capacity_Available"])).Append("</td>")
                            .Append("<td style='" + tdStyle + "text-align:center;font-weight:bold;color:#b71c1c;'>").Append(pend).Append("</td>")
                            .Append("</tr>");
                    }
                    r.NextResult(); r.NextResult();   // skip result sets 3 and 4
                    foreach (string problem in new[] { "Signed PDF not uploaded", "Not finalized" })   // result sets 5 and 6
                    {
                        if (!r.NextResult()) break;
                        while (r.Read())
                        {
                            venueIssues++;
                            venueRows.Append("<tr>");
                            foreach (string v in new[] { Convert.ToString(r["City"]), Convert.ToString(r["Venue_Code"]), Convert.ToString(r["Venue_Name"]), problem })
                                venueRows.Append("<td style='" + tdStyle + "'>").Append(HttpUtility.HtmlEncode(v)).Append("</td>");
                            venueRows.Append("</tr>");
                        }
                    }
                }   // the reader must be closed before the output parameter can be read
                checkOk = ok.Value != DBNull.Value && Convert.ToBoolean(ok.Value);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Freeze check: " + ex);
            ShowFreezeMsg("Could not check the venue capacity right now. Nothing was frozen. Please try again.", false);
            return;
        }
        int caseCount = 0;
        if (!checkOk)
        {
            try { caseCount = ShowFreezeCases(rcId.Value, m, y); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ShowFreezeCases: " + ex);
                ShowFreezeMsg("Could not check the exception cases. Nothing was frozen. Please try again.", false);
                return;
            }
            if (caseCount > 0 && pendingCities.Count == 0 && venueIssues == 0)
            {
                ShowFreezeMsg("Cannot freeze yet: " + caseCount + " exceptional case(s) must be sent to HQ.", false);
                return;
            }

            string openJs = "document.getElementById('freezeDetailBox').style.display='block';return false;";
            string closeJs = "document.getElementById('freezeDetailBox').style.display='none';return false;";

            StringBuilder sbMsg = new StringBuilder();
            sbMsg.Append("Cannot freeze yet: ").Append(pendingCities.Count)
                 .Append(" city(ies) need more venue capacity, ").Append(venueIssues).Append(" venue issue(s) (PDF / finalize)");
            if (caseCount > 0) sbMsg.Append(", ").Append(caseCount).Append(" case(s) to send to HQ");
            else sbMsg.Append(", no exception case found for HQ"); 
            sbMsg.Append(". ");
            sbMsg.Append("<a href='#' onclick=\"" + openJs + "\" style='color:#0b4f8a;font-weight:bold;text-decoration:underline;'>See details</a>");

            // popup (hidden until "See details" is clicked)
            sbMsg.Append("<div id='freezeDetailBox' style='display:none;position:fixed;top:0;left:0;right:0;bottom:0;z-index:99999;background:rgba(0,0,0,.55);padding:20px;overflow:auto;'>");
            sbMsg.Append("<div style='background:#fff;color:#222;max-width:860px;margin:20px auto;padding:16px 18px;border-radius:6px;font-family:Arial,Helvetica,sans-serif;font-size:13px;font-weight:normal;box-shadow:0 4px 18px rgba(0,0,0,.35);'>");
            sbMsg.Append("<div style='display:flex;justify-content:space-between;align-items:center;border-bottom:2px solid #2c5d86;padding-bottom:8px;margin-bottom:10px;'>");
            sbMsg.Append("<b style='font-size:15px;'>Pending before freezing (").Append(pendingTotal).Append(" capacity, ").Append(venueIssues).Append(" venue issue(s))</b>");
            if (caseCount > 0)   // opens the Pending freeze cases popup, which has the Send to HQ button
                sbMsg.Append("<input type='button' value='Send to HQ (" + caseCount + ")' style='margin-left:auto;margin-right:8px;padding:5px 16px;cursor:pointer;background:#1565c0;color:#fff;border:1px solid #0d47a1;font-weight:bold;' " +
                             "onclick=\"document.getElementById('freezeDetailBox').style.display='none';document.getElementById('" + pnlCases.ClientID + "').style.display='block';return false;\" />");
            sbMsg.Append("<input type='button' value='Close' style='padding:5px 16px;cursor:pointer;' onclick=\"" + closeJs + "\" /></div>");
            int tablesStart = sbMsg.Length;
            sbMsg.Append("<table style='border-collapse:collapse;width:100%;'>");
            sbMsg.Append("<tr style='background:#e6eef5;'>")
                 .Append("<th style='" + tdStyle + "text-align:left;'>City</th>")
                 .Append("<th style='" + tdStyle + "text-align:left;'>Level</th>")
                 .Append("<th style='" + tdStyle + "'>Students applied (max)</th>")
                 .Append("<th style='" + tdStyle + "text-align:left;'>Busiest module</th>")
                 .Append("<th style='" + tdStyle + "'>Capacity available</th>")
                 .Append("<th style='" + tdStyle + "'>Add venue of at least</th></tr>");
            sbMsg.Append(detailRows.ToString());
            sbMsg.Append("</table>");
            if (venueIssues > 0)
            {
                sbMsg.Append("<div style='margin:14px 0 6px;font-weight:bold;'>Venues to complete before freezing</div>");
                sbMsg.Append("<table style='border-collapse:collapse;width:100%;'><tr style='background:#e6eef5;'>");
                foreach (string h in new[] { "City", "Venue code", "Venue", "Problem" })
                    sbMsg.Append("<th style='" + tdStyle + "text-align:left;'>" + h + "</th>");
                sbMsg.Append("</tr>").Append(venueRows.ToString()).Append("</table>");
            }
            if (caseCount > 0)   // one popup: show the same tables under the cases, above Close / Send to HQ
                litCases.Text += "<div style='margin:18px 0 6px;font-weight:bold;'>Also pending before freezing</div>" +
                                 sbMsg.ToString(tablesStart, sbMsg.Length - tablesStart);
            sbMsg.Append("</div></div>");

            lblFreezeMsg.Text = sbMsg.ToString();
            lblFreezeMsg.ForeColor = System.Drawing.Color.Red;
            lblFreezeMsg.Visible = true;
            return;
        }
        int waiting, moved, toSend;
        try { HqCaseCounts(rcId.Value, m, y, out waiting, out moved, out toSend); }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("HqCaseCounts: " + ex);
            ShowFreezeMsg("Could not check the cases sent to HQ. Nothing was frozen. Please try again.", false);
            return;
        }
        if (waiting > 0)
        {
            ShowFreezeMsg("Please wait. HQ has not yet resolved " + waiting + " exception case(s), so you can not freeze.", false);
            return;
        }

        int changed = 0;
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("dbo.sp_OABC_Freeze_Rc", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Rc_ID", rcId.Value);          // taken from the login on the server, never from the browser
                cmd.Parameters.AddWithValue("@Exam_Month", m);
                cmd.Parameters.AddWithValue("@Exam_Year", y);
                cmd.Parameters.AddWithValue("@Action", "FREEZE");
                cmd.Parameters.AddWithValue("@By_Role", "RC");              // an RC can only FREEZE; unfreeze is HO only (checked inside the procedure)
                cmd.Parameters.AddWithValue("@By_User_ID", loginUserNo);
                cmd.Parameters.AddWithValue("@By_User_Name", string.IsNullOrEmpty(rcName) ? "RC user" : rcName);
                cmd.Parameters.AddWithValue("@Remark", "Regional Center " + rcName + " froze its own venues for " + period +
                    " (RC user ID " + loginUserNo + "). All its cities and venues are frozen until HO unfreezes them.");
                conn.Open();
                object o = cmd.ExecuteScalar();                             // Venues_Changed
                changed = (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("btnFreezeRc_Click: " + ex);
            ShowFreezeMsg("Could not freeze right now. Nothing was changed. Please try again.", false);
            return;
        }

        if (changed == 0)
        {
            ShowFreezeMsg("Nothing was frozen: you have no venues for this exam, or they are already frozen.", false);
            return;
        }

        _frozenFlag = -1; _frozenByRcFlag = -1;   // re-read: the page is view only from now on

        // redraw what is on the screen so the Edit / Send Link / Delete icons disappear at once
        BindCityPreferenceGrid(m, y);
        if (phVenuePanel.Visible) BindVenues();

        ShowFreezeMsg("Your venues are frozen for " + period + ". You can only view the data now. HO has been informed (it shows on the HO page) and the consent links of your venues are closed.", true);
    }

    // ---- EXCEPTIONAL CASES: view only for the RC; only HQ can move a student ----
    protected void pnlCases_Load(object sender, EventArgs e)
    {
        pnlCases.Visible = false;   // shown again only by the Freeze button
    }

    private int ShowFreezeCases(int rcId, int m, int y)
    {
        DataTable t = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("dbo.usp_RC_FreezeCase_List", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Rc_ID", rcId);
            cmd.Parameters.AddWithValue("@Exam_Month", m);
            cmd.Parameters.AddWithValue("@Exam_Year", y);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader()) t.Load(r);
        }
        if (t.Rows.Count == 0) return 0;

        string[] titles = { "Case 1: can go to the 2nd choice city", "Case 2: can go to another city of your RC", "Case 3: needs a city outside your RC" };
        const string td = "<td style='border:1px solid #c3d0db;padding:4px 8px;'>";
        StringBuilder sb = new StringBuilder();
        int shown = 0;
        foreach (DataRow r in t.Rows)
        {
            int c = Math.Max(1, Math.Min(3, Convert.ToInt32(r["Case_No"])));
            if (c != shown)
            {
                if (shown > 0) sb.Append("</table>");
                shown = c;
                sb.Append("<div style='margin-top:12px;color:#b71c1c;font-weight:bold;'>You do not have the right to move these students. Please send them to HQ.</div>");
                sb.Append("<div style='font-weight:bold;'>" + titles[c - 1] + "</div><table style='border-collapse:collapse;width:100%;'>");
                sb.Append("<tr style='background:#e6eef5;'>" + td + "Reg. No.</td>" + td + "Student</td>" + td + "Level</td>" + td + "Current city</td>" + td + "2nd choice</td>" + td + "Action</td></tr>");
            }
            sb.Append("<tr>");
            foreach (string v in new[] { Convert.ToString(r["Reg_No"]), Convert.ToString(r["Cand_Name"]), Convert.ToString(r["Level_Names"]),
                                         Convert.ToString(r["From_City_Name"]), Convert.ToString(r["Cntr_Cd2_Name"]) })
                sb.Append(td + HttpUtility.HtmlEncode(v) + "</td>");
            sb.Append(td + "<button type='button' disabled='disabled' title='You do not have the right to move students'>Move</button></td></tr>");
        }
        sb.Append("</table>");
        litCases.Text = sb.ToString();
        pnlCases.Visible = true;
        return t.Rows.Count;
    }

    protected void btnSendHq_Click(object sender, EventArgs e)
    {
        int m, y;
        if (!TryGetExamSession(out m, out y)) { ShowFreezeMsg("Please select the exam and click Show first.", false); return; }
        if (IsSittingFrozen(m, y)) { ShowFreezeMsg(FrozenText(), false); return; }
        string rcCode = GetRcCodeByUserId(loginUserNo);
        int? rcId = GetRegionalCenterId(rcCode);
        if (!rcId.HasValue) { ShowFreezeMsg("Your Regional Center could not be found. Please contact HO.", false); return; }
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_RC_FreezeCase_Send", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.AddWithValue("@Rc_ID", rcId.Value);
                cmd.Parameters.AddWithValue("@Exam_Month", m);
                cmd.Parameters.AddWithValue("@Exam_Year", y);
                cmd.Parameters.AddWithValue("@By_User_ID", loginUserNo);
                cmd.Parameters.AddWithValue("@By_User_Name", GetRegionalCenterName(rcCode) ?? "RC user");
                conn.Open();
                int sent = Convert.ToInt32(cmd.ExecuteScalar());
                ShowFreezeMsg(sent + " case(s) sent to HQ. Please wait until HQ resolves them.", true);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("btnSendHq_Click: " + ex);
            ShowFreezeMsg("Could not send to HQ right now. Nothing was sent. Please try again.", false);
        }
    }

    // waiting = sent to HQ and not moved yet, moved = resolved by HQ, toSend = still with the RC
    private void HqCaseCounts(int rcId, int m, int y, out int waiting, out int moved, out int toSend)
    {
        waiting = 0; moved = 0; toSend = 0;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT Status, COUNT(*) FROM dbo.RC_Student_Shift_Notification " +
            "WHERE Rc_ID = @rc AND Exam_Month = @m AND Exam_Year = @y GROUP BY Status", conn))
        {
            cmd.Parameters.AddWithValue("@rc", rcId);
            cmd.Parameters.AddWithValue("@m", m);
            cmd.Parameters.AddWithValue("@y", y);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read())
                {
                    string st = Convert.ToString(r[0]).Trim();
                    int n = Convert.ToInt32(r[1]);
                    if (st == "HQ_TRANSFER") waiting = n;
                    else if (st == "HQ_MOVED") moved = n;
                    else if (st == "PENDING") toSend = n;
                }
        }
    }

    // banner under the Freeze button: "please wait" / "ready to freeze"
    private void ShowHqStatus()
    {
        lblHqStatus.Visible = false;
        int m, y;
        if (!TryGetExamSession(out m, out y) || IsCurrentSittingFrozen()) return;
        try
        {
            string rcCode = GetRcCodeByUserId(loginUserNo);
            int? rcId = GetRegionalCenterId(rcCode);
            if (!rcId.HasValue) return;
            int waiting, moved, toSend;
            HqCaseCounts(rcId.Value, m, y, out waiting, out moved, out toSend);
            if (waiting > 0)
            {
                lblHqStatus.Text = Server.HtmlEncode("Please wait: HQ has not yet resolved " + waiting + " exception case(s). You can freeze after HQ resolves all of them.");
                lblHqStatus.ForeColor = System.Drawing.Color.DarkOrange;
            }
            else if (moved > 0 && toSend == 0)
            {
                lblHqStatus.Text = Server.HtmlEncode(GetRegionalCenterName(rcCode) + ": HQ has resolved all exception cases. You are ready to click Freeze now.");
                lblHqStatus.ForeColor = System.Drawing.Color.Green;
            }
            else return;
            lblHqStatus.Visible = true;
        }
        catch (Exception ex) { System.Diagnostics.Trace.TraceError("ShowHqStatus: " + ex); }
    }

    // ---- HO MOVED CANDIDATES: every move / revert by HO (Pending Freeze Cases and Bulk City Change), read from RC_HQ_Move_Log.
    // Shown to the RC that lost the candidate and to the RC that received him.
    private void ShowHoMovedMsg()
    {
        lblHoMoved.Visible = false;
        int m, y;
        if (!TryGetExamSession(out m, out y)) return;

        // REVERTED: the candidate is removed from the city of his last MOVED row and goes back to To_City
        const string sql = @"
            SELECT TOP 200 g.Done_On, g.Action, g.Source, g.Reg_No, g.Cand_Name,
                   x.From_Name, x.From_Code, g.To_City_Name, g.To_City_Code,
                   CASE WHEN f.Rc = @rc THEN 1 ELSE 0 END AS Is_Out,
                   CASE WHEN t.Rc = @rc THEN 1 ELSE 0 END AS Is_In
            FROM dbo.RC_HQ_Move_Log g
            OUTER APPLY (SELECT TOP 1 p.To_City_Code, p.To_City_Name FROM dbo.RC_HQ_Move_Log p
                          WHERE g.Action = 'REVERTED' AND p.Notif_ID = g.Notif_ID AND p.Action = 'MOVED' AND p.Log_ID < g.Log_ID
                          ORDER BY p.Log_ID DESC) p
            CROSS APPLY (SELECT CASE WHEN g.Action = 'REVERTED' THEN p.To_City_Code ELSE g.From_City_Code END AS From_Code,
                                CASE WHEN g.Action = 'REVERTED' THEN p.To_City_Name ELSE g.From_City_Name END AS From_Name) x
            OUTER APPLY (SELECT TOP 1 e.Regional_Center_ID AS Rc FROM dbo.Exam_Center e
                          WHERE e.Code = x.From_Code COLLATE DATABASE_DEFAULT AND e.Course_Category_ID = 1 ORDER BY e.ID) f
            OUTER APPLY (SELECT TOP 1 e.Regional_Center_ID AS Rc FROM dbo.Exam_Center e
                          WHERE e.Code = g.To_City_Code COLLATE DATABASE_DEFAULT AND e.Course_Category_ID = 1 ORDER BY e.ID) t
            WHERE g.Exam_Month = @m AND g.Exam_Year = @y AND g.Action IN ('MOVED', 'REVERTED')
              AND (f.Rc = @rc OR t.Rc = @rc)
            ORDER BY g.Log_ID DESC;";

        try
        {
            int? rc = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
            if (!rc.HasValue) return;

            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@rc", rc.Value);
                cmd.Parameters.AddWithValue("@m", m);
                cmd.Parameters.AddWithValue("@y", y);
                new SqlDataAdapter(cmd).Fill(dt);
            }
            if (dt.Rows.Count == 0) return;

            const string td = "<td style='border:1px solid #c3d0db;padding:3px 8px;'>";
            StringBuilder rows = new StringBuilder();
            foreach (DataRow r in dt.Rows)
            {
                bool isOut = Convert.ToInt32(r["Is_Out"]) == 1, isIn = Convert.ToInt32(r["Is_In"]) == 1;
                string what = Convert.ToString(r["Action"]) == "REVERTED" ? "Move reverted"
                            : isOut && isIn ? "Moved within your RC"
                            : isOut ? "Removed from your RC" : "Added to your RC";
                rows.Append("<tr>");
                foreach (string v in new[] {
                    Convert.ToDateTime(r["Done_On"]).ToString("dd-MMM-yyyy HH:mm"), what,
                    Convert.ToString(r["Reg_No"]), Convert.ToString(r["Cand_Name"]),
                    Convert.ToString(r["From_Name"]) + " (" + Convert.ToString(r["From_Code"]) + ")",
                    Convert.ToString(r["To_City_Name"]) + " (" + Convert.ToString(r["To_City_Code"]) + ")",
                    Convert.ToString(r["Source"]) })
                    rows.Append(td).Append(Server.HtmlEncode(v)).Append("</td>");
                rows.Append("</tr>");
            }

            StringBuilder html = new StringBuilder("<b>HO has changed the city of candidates of your Regional Center.</b>");
            html.Append("<div style='max-height:220px;overflow:auto;margin:6px 0;'><table style='border-collapse:collapse;width:100%;font-weight:normal;'><tr style='background:#e6eef5;'>");
            foreach (string h in new[] { "Date & time", "Change", "Reg. No.", "Student", "From", "To", "By button" })
                html.Append(td).Append("<b>").Append(Server.HtmlEncode(h)).Append("</b></td>");
            html.Append("</tr>").Append(rows.ToString()).Append("</table></div>");
            if (dt.Rows.Count == 200) html.Append("Only the latest 200 changes are shown. ");
            if (!IsCurrentSittingFrozen()) html.Append("Please check your venues and capacity before you click Freeze.");

            lblHoMoved.Text = html.ToString();
            lblHoMoved.Visible = true;
        }
        catch (Exception ex) { System.Diagnostics.Trace.TraceError("ShowHoMovedMsg: " + ex); }
    }

    private void ShowFreezeMsg(string text, bool ok)
    {
        lblFreezeMsg.Text = Server.HtmlEncode(text);
        lblFreezeMsg.ForeColor = ok ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        lblFreezeMsg.Visible = true;
    }

    // ---- HO FREEZE: when HO has frozen the sitting the RC can only VIEW (and download PDFs) ----
    // (HO can freeze the whole sitting, or only this Regional Center - see IsMyRcFrozenByHo)
    private const string FrozenMsg = "Venues are frozen by HO. You cannot make any further changes. You can only view the data. The consent links already sent to the ES and RC are closed until HO unfreezes. Contact HO if a change is needed.";
    private int _frozenFlag = -1;   // -1 = not read yet in this request

    // Text for the case "the RC froze its OWN venues with the Freeze button of this page"
    private const string FrozenByRcMsg = "You have frozen your venues for this exam. You cannot make any further changes, you can only view the data. Only HO can unfreeze them. Contact HO if a change is needed.";

    // The message that fits the situation: frozen by the RC itself, or frozen by HO (RC or whole sitting)
    private string FrozenText()
    {
        return IsFrozenByRcItself() ? FrozenByRcMsg : FrozenMsg;
    }

    private int _frozenByRcFlag = -1;   // -1 = not read yet in this request

    // true = the latest FREEZE of this RC in OABC_Freeze_Log was done by the RC itself (By_Role = 'RC'); a Final Freeze or a freeze by HO gives false
    private bool IsFrozenByRcItself()
    {
        if (_frozenByRcFlag >= 0) return _frozenByRcFlag == 1;
        _frozenByRcFlag = 0;
        int m, y;
        if (!TryGetExamSession(out m, out y)) return false;
        try
        {
            int? rc = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
            if (!rc.HasValue) return false;
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TOP 1 By_Role FROM OABC_Freeze_Log " +
                "WHERE (Rc_ID = @rc OR Rc_ID IS NULL) AND Exam_Month = @m AND Exam_Year = @y AND Action = 'FREEZE' " +
                "ORDER BY ID DESC", conn))
            {
                cmd.Parameters.AddWithValue("@rc", rc.Value);
                cmd.Parameters.AddWithValue("@m", m);
                cmd.Parameters.AddWithValue("@y", y);
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                    if (r.Read())
                        _frozenByRcFlag =
                            string.Equals(Convert.ToString(r["By_Role"]).Trim(), "RC", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            }
        }
        catch { _frozenByRcFlag = 0; }
        return _frozenByRcFlag == 1;
    }

    private bool IsCurrentSittingFrozen()
    {
        if (_frozenFlag >= 0) return _frozenFlag == 1;
        int m, y;
        _frozenFlag = 0;
        if (!TryGetExamSession(out m, out y)) return false;
        try { _frozenFlag = IsSittingFrozen(m, y) ? 1 : 0; }
        catch { _frozenFlag = 0; }
        return _frozenFlag == 1;
    }

    // Server-side stop (hiding buttons alone can be bypassed). Returns true = the action must NOT continue.
    private bool RefuseIfFrozen()
    {
        if (!IsCurrentSittingFrozen()) return false;
        BindVenues();
        phVenuePanel.Visible = true;
        ShowRowMessage(FrozenText(), false);
        return true;
    }

    // Top-of-page message + read-only form while the sitting is frozen
    protected void Page_PreRender(object sender, EventArgs e)
    {
        // "Freeze my venues" button: only after Show (exam chosen) and only while nothing is frozen yet
        int pm, py;
        btnFreezeRc.Visible = TryGetExamSession(out pm, out py) && !IsCurrentSittingFrozen() &&
                              GetRegionalCenterId(GetRcCodeByUserId(loginUserNo)).HasValue;

        ShowHqStatus();
        ShowHoMovedMsg();

        if (!IsCurrentSittingFrozen()) return;

        btnSaveVenue.Visible = false;
        txtEsName.Enabled = false; txtEsPhone.Enabled = false; txtEsMail.Enabled = false; txtEsPhoneConfirm.Enabled = false; txtEsMailConfirm.Enabled = false;
        txtCentreName.Enabled = false; txtCapacity.Enabled = false; txtPriority.Enabled = false;
        ddlState.Enabled = false; ddlDistrict.Enabled = false;
        ddlExamCentreType.Enabled = false;
        chkLevelO.Enabled = false; chkLevelA14.Enabled = false; chkLevelA510.Enabled = false; chkLevelB.Enabled = false; chkLevelC.Enabled = false; chkLevelT.Enabled = false;

        string js =
            "(function(){if(document.getElementById('hoFrozenBanner'))return;" +
            "var d=document.createElement('div');d.id='hoFrozenBanner';" +
            "d.style.cssText='margin:8px 0;padding:10px 14px;background:#fdecea;border:1px solid #c62828;color:#b71c1c;font-weight:bold;border-radius:3px;';" +
            "d.appendChild(document.createTextNode('" + HttpUtility.JavaScriptStringEncode(FrozenText()) + "'));" +
            "var m=document.getElementById('" + ddlExamMonth.ClientID + "');var t=m?(m.closest('table')||(m.parentNode&&m.parentNode.parentNode)):null;if(t&&t.parentNode){t.parentNode.insertBefore(d,t);}else{var f=document.forms[0]||document.body;f.insertBefore(d,f.firstChild);}})();";
        ScriptManager.RegisterStartupScript(this, GetType(), "hoFrozenBanner", js, true);
    }

    // Same rule as the HO page: frozen when OABC_History has a FREEZE_CONFIRM row for the sitting (HO "Final Freeze"),
    // OR when HO has frozen THIS Regional Center (red Freeze button of the RC on the HO page).
    // Every existing "frozen" check of this page goes through here, so a frozen RC is read-only everywhere.
    private bool IsSittingFrozen(int examMonth, int examYear)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT COUNT(1) FROM OABC_History WHERE Action_Type = 'FREEZE_CONFIRM' " +
            "AND Exam_Month = @m AND Exam_Year = @y", conn))
        {
            cmd.Parameters.AddWithValue("@m", examMonth);
            cmd.Parameters.AddWithValue("@y", examYear);
            conn.Open();
            if (Convert.ToInt32(cmd.ExecuteScalar()) > 0) return true;
        }
        return IsMyRcFrozenByHo(examMonth, examYear);
    }

    private int _myRcIdCache = -1;   // -1 = not read yet in this request, 0 = no RC for this login

    // Per-RC freeze = the flag Exam_Venues.Freeze_Status. When RC or HO freezes this Regional Center, ALL its venues (all cities) get 1.
    // Unfreeze by HO sets them back to 0 and the RC can add / edit again at once. (The name is kept so every existing check still works.)
    private bool IsMyRcFrozenByHo(int examMonth, int examYear)
    {
        if (_myRcIdCache < 0)
        {
            int? rc = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
            _myRcIdCache = rc.HasValue ? rc.Value : 0;
        }
        if (_myRcIdCache == 0) return false;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT (SELECT COUNT(1) FROM Exam_Venues " +
  "        WHERE Rc_ID = @rc AND Exam_Month = @m AND Exam_Year = @y AND Freeze_Status = 1) " +
  "     + (SELECT COUNT(1) FROM OABC_RC_Freeze " +
  "        WHERE Rc_ID = @rc AND Exam_Month = @m AND Exam_Year = @y AND Is_Frozen = 1)", conn))
        {
            cmd.Parameters.AddWithValue("@rc", _myRcIdCache);
            cmd.Parameters.AddWithValue("@m", examMonth);
            cmd.Parameters.AddWithValue("@y", examYear);
            conn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    private DataTable GetPriorityVenues(string cityCode, int examMonth, int examYear)
    {
        DataTable dt = new DataTable();
        int? examCentreId = GetExamCentreId(cityCode);
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                "SELECT v.venue_id, v.venue_code, v.es_name, v.es_phone, v.venue_name AS centre_name, " +
                "       v.district_name, v.Tent_Capacity, v.pref_id " +
                "FROM Exam_Venues v " +
                "WHERE v.RC_IsActive = 1 " +
                "  AND v.exam_month = @exam_month " +
                "  AND v.exam_year = @exam_year " +
                "  AND ( " +
                "        (@exam_centre_id IS NOT NULL AND v.Exam_Centre_ID = @exam_centre_id) " +
                "     OR (@exam_centre_id IS NULL AND EXISTS ( " +
                "            SELECT 1 FROM Exam_Center ec " +
                "            WHERE ec.id = v.Exam_Centre_ID AND ec.Code = @city_code)) " +
                "      ) " +
                "ORDER BY v.venue_id";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@exam_month", examMonth);
                cmd.Parameters.AddWithValue("@exam_year", examYear);
                cmd.Parameters.AddWithValue("@city_code", cityCode);
                cmd.Parameters.AddWithValue("@exam_centre_id",
                    examCentreId.HasValue ? (object)examCentreId.Value : DBNull.Value);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }
        return dt;
    }

    private void ShowPriorityPanel(string cityCode)
    {
        int examMonth, examYear;
        if (!TryGetExamSession(out examMonth, out examYear))
        {
            lblNoData.Text = "Please click Show and select Exam Month / Year first.";
            lblNoData.Visible = true;
            return;
        }

        hdnPriCityCode.Value = cityCode;
        lblPriorityCity.Text = GetCityNameByCode(cityCode);

        bool frozen = IsSittingFrozen(examMonth, examYear);
        DataTable dt = GetPriorityVenues(cityCode, examMonth, examYear);

        if (dt.Rows.Count == 0)
            litPriorityTable.Text = "<div class=\"pri-hint\">No venues added yet for this city code.</div>";
        else
            litPriorityTable.Text = BuildPriorityTable(dt, cityCode, frozen);

        btnSavePriority.Visible = !frozen && dt.Rows.Count > 0;

        phPriorityPanel.Visible = true;
        phVenuePanel.Visible = false;
        phDeletedPanel.Visible = false;
    }

    private string BuildPriorityTable(DataTable dt, string cityCode, bool readOnly)
    {
        List<DataRow> sorted = new List<DataRow>();
        foreach (DataRow dr in dt.Rows) sorted.Add(dr);
        sorted.Sort(delegate (DataRow x, DataRow y)
        {
            int px = ParsePriority(Convert.ToString(x["pref_id"]), cityCode);
            int py = ParsePriority(Convert.ToString(y["pref_id"]), cityCode);
            if (px != py) return px.CompareTo(py);
            return Convert.ToInt32(x["venue_id"]).CompareTo(Convert.ToInt32(y["venue_id"]));
        });

        StringBuilder sb = new StringBuilder();
        sb.Append("<div class=\"pri-wrap\">");

        if (readOnly)
            sb.Append("<div class=\"pri-hint\"><b>This exam sitting is frozen by HO - priority is read-only.</b></div>");
        else
            sb.Append("<div class=\"pri-hint\">Drag a row (&#9776;) to a new position, or use <b>Swap</b>, then press <b>Save Priority</b>. " +
                      "Priority 01 is the first venue.</div>");

        sb.Append("<table class=\"sample2 pri-table\" width=\"100%\" cellpadding=\"4\" cellspacing=\"0\">");
        sb.Append("<tr><th>#</th><th>Priority</th><th>Venue ID</th><th>Venue Code</th><th>ES Name</th>" +
                  "<th>Phone</th><th>Venue Name</th><th>District</th><th>Capacity</th></tr>");

        int n = 0;
        foreach (DataRow r in sorted)
        {
            n++;
            string venueId = Convert.ToString(r["venue_id"]);
            string origPref = Convert.ToString(r["pref_id"]).Trim();

            sb.Append(readOnly
                ? "<tr>"
                : "<tr class=\"drag-row\" data-orig=\"" + n + "\" draggable=\"true\">");
            sb.Append("<td class=\"rownum\">" + n + "</td>");

            sb.Append("<td class=\"pri-cell\">");
            if (!readOnly)
            {
                sb.Append("<span class=\"drag-handle\" title=\"Drag to change priority\">&#9776;</span> ");
                sb.Append("<input type=\"hidden\" name=\"priVenueIds\" value=\"" + HttpUtility.HtmlEncode(venueId) + "\" />");
                sb.Append("<input type=\"hidden\" class=\"pri-new\" name=\"prefNew_" + HttpUtility.HtmlEncode(venueId) + "\" value=\"" + n + "\" />");
                sb.Append("<input type=\"hidden\" name=\"origPref_" + HttpUtility.HtmlEncode(venueId) + "\" value=\"" + HttpUtility.HtmlEncode(origPref) + "\" />");
            }
            sb.Append("<b class=\"pri-num\">" + n.ToString("00") + "</b></td>");

            string[] cols = { "venue_id", "venue_code", "es_name", "es_phone", "centre_name", "district_name", "Tent_Capacity" };
            foreach (string c in cols)
            {
                object v = r[c];
                sb.Append("<td>" + (v == null || v == DBNull.Value ? "&ndash;" : HttpUtility.HtmlEncode(Convert.ToString(v))) + "</td>");
            }
            sb.Append("</tr>");
        }
        sb.Append("</table>");

        if (!readOnly)
        {
            sb.Append("<div class=\"swap-box\"><b>Swap priority</b> ");
            sb.Append("<input type=\"number\" min=\"1\" max=\"" + n + "\" class=\"swap-a\" placeholder=\"1\" /> <span>with</span> ");
            sb.Append("<input type=\"number\" min=\"1\" max=\"" + n + "\" class=\"swap-b\" placeholder=\"8\" /> ");
            sb.Append("<input type=\"button\" class=\"swap-btn\" value=\"Swap\" /> ");
            sb.Append("<span class=\"pri-legend\"><i class=\"lg lg-mover\"></i> moved by you &nbsp; <i class=\"lg lg-moved\"></i> shifted</span>");
            sb.Append("</div>");
        }

        sb.Append("</div>");
        return sb.ToString();
    }

    protected void btnClosePriority_Click(object sender, EventArgs e)
    {
        phPriorityPanel.Visible = false;
        lblPriorityMsg.Visible = false;
    }

    protected void btnSavePriority_Click(object sender, EventArgs e)
    {
        string cityCode = (hdnPriCityCode.Value ?? "").Trim();
        int examMonth, examYear;
        if (string.IsNullOrEmpty(cityCode) || !CityAllowed(cityCode) || !TryGetExamSession(out examMonth, out examYear)) return;

        if (IsSittingFrozen(examMonth, examYear))
        {
            SetPriorityMessage("This exam sitting is frozen. No further changes are allowed.", false);
            ShowPriorityPanel(cityCode);
            return;
        }

        int? examCentreId = GetExamCentreId(cityCode);
        string[] ids = Request.Form.GetValues("priVenueIds");
        if (!examCentreId.HasValue || ids == null || ids.Length == 0) return;

        // positions must be 1..n, each used once
        Dictionary<int, int> newPos = new Dictionary<int, int>();
        HashSet<int> used = new HashSet<int>();
        foreach (string idText in ids)
        {
            int venueId, pos;
            if (!int.TryParse(idText, out venueId)) continue;
            if (!int.TryParse(Request.Form["prefNew_" + venueId], out pos) || pos < 1 || pos > ids.Length || !used.Add(pos))
            {
                SetPriorityMessage("Priority numbers are not valid (each venue needs a different number). Nothing was saved.", false);
                ShowPriorityPanel(cityCode);
                return;
            }
            newPos[venueId] = pos;
        }

        List<string[]> changes = new List<string[]>();   // venueId, old, new
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            foreach (KeyValuePair<int, int> kv in newPos)
            {
                string origPref = (Request.Form["origPref_" + kv.Key] ?? "").Trim();
                string newPref = cityCode + kv.Value.ToString("00");
                if (string.Equals(origPref, newPref, StringComparison.OrdinalIgnoreCase)) continue;

                using (SqlCommand cmd = new SqlCommand(
                    "UPDATE Exam_Venues SET Pref_Id = @pref " +
                    "WHERE venue_id = @venue_id AND Exam_Centre_ID = @centre " +
                    "  AND exam_month = @m AND exam_year = @y AND RC_IsActive = 1", conn))
                {
                    cmd.Parameters.AddWithValue("@pref", newPref);
                    cmd.Parameters.AddWithValue("@venue_id", kv.Key);
                    cmd.Parameters.AddWithValue("@centre", examCentreId.Value);
                    cmd.Parameters.AddWithValue("@m", examMonth);
                    cmd.Parameters.AddWithValue("@y", examYear);
                    if (cmd.ExecuteNonQuery() > 0)
                        changes.Add(new string[] { kv.Key.ToString(), origPref.Length == 0 ? "-" : origPref, newPref });
                }
            }
        }

        foreach (string[] ch in changes)
        {
            try { LogPriorityHistory(int.Parse(ch[0]), ch[1], ch[2], examCentreId.Value, examMonth, examYear); }
            catch { /* history must never block saving the priority */ }
        }

        SetPriorityMessage(changes.Count > 0
            ? "Priority saved for " + changes.Count + " venue(s)."
            : "No priority changes to save.", changes.Count > 0);
        ShowPriorityPanel(cityCode);
    }

    private void SetPriorityMessage(string text, bool ok)
    {
        lblPriorityMsg.Text = Server.HtmlEncode(text);
        lblPriorityMsg.ForeColor = ok ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        lblPriorityMsg.Visible = true;
    }

    // Same OABC_History table the HO page writes to, so HO can see RC changes too.
    private void LogPriorityHistory(int venueId, string oldVal, string newVal, int centreId, int examMonth, int examYear)
    {
        int? rcId = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
        string rcName = GetRegionalCenterName(GetRcCodeByUserId(loginUserNo));
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"INSERT INTO OABC_History
                (Action_Type, Edit_User_Type, Edit_User_ID, Edit_User_Name, RC_ID, Exam_Centre_ID, Venue_Row_ID,
                 Exam_Month, Exam_Year, Old_Value, New_Value, Remarks, Created_On)
              VALUES
                ('PRIORITY_CHANGE', 'RC', @uid, @uname, @rc, @centre,
                 (SELECT TOP 1 ID FROM Exam_Venues  WHERE Venue_ID = @venue),
                 @m, @y, @old, @new, 'Venue priority changed by RC', GETDATE())", conn))
        {
            cmd.Parameters.AddWithValue("@uid", loginUserNo);
            cmd.Parameters.AddWithValue("@uname", string.IsNullOrEmpty(rcName) ? "RC user" : rcName);
            cmd.Parameters.AddWithValue("@rc", rcId.HasValue ? (object)rcId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@centre", centreId);
            cmd.Parameters.AddWithValue("@venue", venueId);
            cmd.Parameters.AddWithValue("@m", examMonth);
            cmd.Parameters.AddWithValue("@y", examYear);
            cmd.Parameters.AddWithValue("@old", oldVal);
            cmd.Parameters.AddWithValue("@new", newVal);
            conn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    #endregion

    // Server side check of the venue form (the validators on the page can be bypassed)
    private string ValidateVenueInput()
    {
        string name = txtEsName.Text.Trim(), phone = txtEsPhone.Text.Trim(), mail = txtEsMail.Text.Trim();
        string centre = txtCentreName.Text.Trim(), cap = txtCapacity.Text.Trim();

        if (name.Length == 0 || name.Length > 200) return "ES name is required (maximum 200 characters).";
        if (!Regex.IsMatch(phone, @"^[6-9]\d{9}$")) return "Enter a valid 10-digit mobile number.";
        if (phone != txtEsPhoneConfirm.Text.Trim()) return "Phone numbers do not match.";
        if (mail.Length == 0 || mail.Length > 150 ||
            !Regex.IsMatch(mail, @"^[\w\.\-]+@[a-zA-Z\d\-]+(\.[a-zA-Z\d\-]+)*\.[a-zA-Z]{2,}$"))
            return "Enter a valid email like name@example.com.";
        if (!string.Equals(mail, txtEsMailConfirm.Text.Trim(), StringComparison.OrdinalIgnoreCase)) return "Email addresses do not match.";
        if (centre.Length == 0 || centre.Length > 300) return "Venue name is required (maximum 300 characters).";
        int capacity;
        if (!int.TryParse(cap, out capacity) || capacity < 1 || capacity > 100000) return "Enter the tentative capacity as a whole number.";
        return "";
    }

    private void ClearVenueForm()
    {
        txtEsName.Text = "";
        txtEsPhone.Text = "";
        txtEsMail.Text = "";
        txtEsPhoneConfirm.Text = "";
        txtEsMailConfirm.Text = "";
        txtCentreName.Text = "";
        txtCapacity.Text = "";
        txtPriority.Text = "";
        txtPriority.Enabled = true;
        hdnVenueId.Value = "0";
        litFormTitle.Text = "Add Venue";

        if (ddlExamCentreType.Items.FindByValue("0") != null)
            ddlExamCentreType.SelectedValue = "0";
        ApplyLevelRules(0, false);   // no type chosen: all five level boxes locked and unticked, Levels block hidden

        BindStateDropdown();

        // the city CODE is in the hidden field; the label holds "NAME (CODE)"
        string cityCode = hdnCityCode != null ? hdnCityCode.Value.Trim() : "";
        if (string.IsNullOrEmpty(cityCode) && lblActiveCityCode != null)
            cityCode = lblActiveCityCode.Text.Trim();
        SetVenueCodeTextBox(cityCode);
    }
}