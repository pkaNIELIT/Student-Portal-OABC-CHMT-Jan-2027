using DocumentFormat.OpenXml.Wordprocessing;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EncryptDecryptPG;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
// The project also references DocumentFormat.OpenXml, which has its own "ListItem" and "TableCell": tell the compiler which ones this page means.
using ListItem = System.Web.UI.WebControls.ListItem;
using TableCell = System.Web.UI.WebControls.TableCell;

public partial class RC_ExamCentreDashboard : System.Web.UI.Page
{
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    private const int CourseIdForStates = 7;

    // DLT template ID of the login OTP message. The SMS text sent with this ID
    // MUST be the registered OTP wording (see BuildOtpSmsText). Do not send any other text with it.
    private const string SmsTemplateId = "1007885424031416341";

    // ---- SMTP: host / port / SmtpEmail / SmtpPassword are read from web.config <appSettings> inside SendEmail ----
    private const string SmtpFromName = "NIELIT";

    // Collects the real error text from SendEmail / SendSms so it can be shown on the page.
    private string _sendErr = "";

    // Course levels enabled (flag = 1) for the HQ-authorised cycle, e.g. "O Level 'IT', A Level (IT)"
    private string _levelsText = "";

    Int32 loginUserNo = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        // UAT: use Session
        //if (Session["UserID"] == null) { Response.Redirect("../Index.aspx"); return; }
        loginUserNo = Convert.ToInt32(Session["UserID"]);

        // loginUserNo = 43746; // test only   remove for UAT
        //  loginUserNo = 43757;
        if (!IsPostBack)
        {
            BindExamYearDropdown();
            ApplyAuthorizedCycle();
            BindStateDropdown();
            BindExamCentreTypeDropdown();
            BindExamCentreForDropdown();
            phVenuePanel.Visible = false;
            phPrevCentresPanel.Visible = false;
            string rcCode = GetRcCodeByUserId(loginUserNo);   // ? change to wherever you store it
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
       // if (ToInt(ar["T"]) == 1) lv.Add(levelName["T"]);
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
        catch (Exception ex) { ok = false; m = 0; y = 0; err = "Could not read HQ authorisation: " + ex.Message; }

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

    private string GetRcCodeByUserId(int userId)
    {
        if (userId <= 0) return "";
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                "SELECT rc.Code FROM Regional_Center rc " +
                "INNER JOIN urm_user_master u ON u.user_ref_no = rc.ID " +
                "WHERE u.user_no = @UserID";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@UserID", userId);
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
            string sql = "SELECT id, name FROM exam_centre_type ORDER BY name";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                        ddlExamCentreType.Items.Add(
                            new ListItem(rdr["name"].ToString(), rdr["id"].ToString()));
                }
            }
        }
    }

    private void BindExamCentreForDropdown()
    {
        ddlExamCentreFor.Items.Clear();
        ddlExamCentreFor.Items.Add(new ListItem("-- Select --", "0"));
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "SELECT id, name FROM exam_centre_for ORDER BY name";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                        ddlExamCentreFor.Items.Add(
                            new ListItem(rdr["name"].ToString(), rdr["id"].ToString()));
                }
            }
        }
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

    /// <summary>
    /// 1st: full city code (e.g. MZAZW).
    /// Next: first 3 of city CODE + 2 letters from CITY NAME (e.g. AIZWAL -> MZAAL).
    /// Unique for Exam_Centre_ID + exam_month + exam_year.
    /// </summary>
    private string GenerateVenueCode(string cityCode, int? examCentreId, int examMonth, int examYear)
    {
        if (string.IsNullOrWhiteSpace(cityCode))
            return "";

        cityCode = cityCode.Trim().ToUpperInvariant();
        string cityName = GetCityNameByCode(cityCode);

        var nameLetters = new List<char>();
        if (!string.IsNullOrEmpty(cityName))
        {
            foreach (char c in cityName)
            {
                if (char.IsLetter(c))
                    nameLetters.Add(char.ToUpperInvariant(c));
            }
        }

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT ISNULL(LTRIM(RTRIM(venue_code)), '') AS venue_code
                  FROM Exam_Venues
                  WHERE exam_month = @exam_month        -- inactive venues (RC_IsActive = 0) keep their code
                    AND exam_year  = @exam_year
                    AND Exam_Centre_ID = @exam_centre_id
                    AND ISNULL(venue_code, '') <> ''";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@exam_month", examMonth);
                cmd.Parameters.AddWithValue("@exam_year", examYear);
                cmd.Parameters.AddWithValue("@exam_centre_id",
                    examCentreId.HasValue ? (object)examCentreId.Value : DBNull.Value);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        string c = rdr["venue_code"].ToString();
                        if (!string.IsNullOrEmpty(c))
                            existing.Add(c);
                    }
                }
            }
        }

        if (!existing.Contains(cityCode))
            return cityCode;

        string prefix = cityCode.Length >= 3
            ? cityCode.Substring(0, 3)
            : cityCode.PadRight(3, 'X');

        if (nameLetters.Count > 0)
        {
            foreach (char a in nameLetters)
            {
                foreach (char b in nameLetters)
                {
                    string candidate = prefix + a + b;
                    if (!existing.Contains(candidate))
                        return candidate;
                }
            }
        }

        for (char a = 'A'; a <= 'Z'; a++)
        {
            for (char b = 'A'; b <= 'Z'; b++)
            {
                string candidate = prefix + a + b;
                if (!existing.Contains(candidate))
                    return candidate;
            }
        }

        return prefix + DateTime.Now.ToString("mmss");
    }

    private void SetVenueCodeTextBox(string cityCode)
    {
        txtVenueCode.Enabled = false;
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

        int? examCentreId = GetExamCentreId(cityCode);
        txtVenueCode.Text = GenerateVenueCode(cityCode, examCentreId, examMonth, examYear);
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
        phVenuePanel.Visible = false;
        phPrevCentresPanel.Visible = false;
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
               // if (ToInt(r["T"]) == 1) cols.Add("T");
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
        loginUserNo = Convert.ToInt32(Session["UserID"]);
        // loginUserNo = 43746;   // test only   remove for UAT
        //loginUserNo = 43757;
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
    /// pref_id, city_id, city_code, city_name, PerSessionMaxLast3, PerSessionMaxCurrent.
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

        // Levels (flag = 1) and Last_Cycle_Count for THIS exam month + year
        string levelColumns; int lastCycles;
        GetPerSessionMaxSettings(examMonth, examYear, out levelColumns, out lastCycles);
        gvCityPreference.Columns[1].HeaderText = "Per Session (Max) - Last " + lastCycles + " Exams";

        // No level flagged -> the procedures still list the enabled centres (called with all levels), but counts show 0
        bool noLevels = levelColumns.Length == 0;
        string callColumns = noLevels ? DefaultPerSessionMaxColumns : levelColumns;

        Dictionary<int, int> last3 = new Dictionary<int, int>();
        Dictionary<int, int> current = new Dictionary<int, int>();
        Dictionary<int, string> codeById = new Dictionary<int, string>();
        Dictionary<int, string> nameById = new Dictionary<int, string>();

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

            DataRow row = dt.NewRow();
            row["pref_id"] = cityId;                 // grid key; real priority is set later via Set Priority
            row["city_id"] = cityId;
            row["city_code"] = code.Trim();
            row["city_name"] = name;
            row["PerSessionMaxLast3"] = !noLevels && last3.TryGetValue(cityId, out v3) ? v3 : 0;
            row["PerSessionMaxCurrent"] = !noLevels && current.TryGetValue(cityId, out vc) ? vc : 0;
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

    protected void gvCityPreference_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string[] args = e.CommandArgument.ToString().Split('|');
        int prefId = Convert.ToInt32(args[0]);
        string cityCode = args[1];

        loginUserNo = Convert.ToInt32(Session["UserID"]);
        //  loginUserNo = 43757;
        //loginUserNo = 43746;
        string cityName = GetCityNameByCode(cityCode);
        if (e.CommandName == "ToggleVenues")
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
            phPrevCentresPanel.Visible = false;
            phPriorityPanel.Visible = false;
            phDeletedPanel.Visible = false;
        }
        else if (e.CommandName == "TogglePrevCentres")
        {
            hdnPrefId.Value = prefId.ToString();
            if (hdnCityCode != null) hdnCityCode.Value = cityCode;
            lblPrevCityCode.Text = cityCode;
            BindPreviousCentres();
            phPrevCentresPanel.Visible = true;
            phVenuePanel.Visible = false;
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
                //"SELECT v.venue_id, v.es_name, v.es_phone, v.es_mail, v.venue_name AS centre_name, " +
                //"       v.district_name, v.state_id, loc.Name AS state_name, v.Tent_Capacity, " +
                //"       v.district_id, v.venue_code, v.pref_id " +
                //"FROM Exam_Venues v " +
                //"LEFT JOIN Location loc ON loc.ID = v.state_id " +
                //"WHERE v.RC_IsActive = 1 " +
                //"  AND v.exam_month = @exam_month " +
                //"  AND v.exam_year = @exam_year " +
                //"  AND ( " +
                //"        (@exam_centre_id IS NOT NULL AND v.Exam_Centre_ID = @exam_centre_id) " +
                //"     OR (@exam_centre_id IS NULL AND EXISTS ( " +
                //"            SELECT 1 FROM Exam_Center ec " +
                //"            WHERE ec.id = v.Exam_Centre_ID AND ec.Code = @city_code)) " +
                //"      ) " +
                //"ORDER BY v.venue_id";

                "SELECT v.venue_id, v.es_name, v.es_phone, v.es_mail, v.venue_name AS centre_name, " +
    "       v.district_name, v.state_id, loc.Name AS state_name, v.Tent_Capacity, " +
    "       v.district_id, v.venue_code, v.pref_id, " +
    "       v.Exam_Year AS pdf_year, v.Exam_Month AS pdf_month, " +
    "       ec.Code AS pdf_city_code, rc.Name AS pdf_rc_name, " +
    "       ISNULL(v.Is_Finalized, 0) AS is_finalized " +
    "FROM Exam_Venues v " +
    "LEFT JOIN Location loc ON loc.ID = v.state_id " +
    "LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID " +
    "LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID " +
    "WHERE v.RC_IsActive = 1 " +               // deleted venues (RC_IsActive = 0) are shown under \"Deleted Venues\", not here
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

    //private void BindVenues()
    //{
    //    DataTable dt = new DataTable();
    //    int examMonth, examYear;
    //    if (!TryGetExamSession(out examMonth, out examYear))
    //    {
    //        gvVenues.Visible = false;
    //        lblNoVenues.Visible = true;
    //        return;
    //    }

    //    // City CODE (from hidden)   for Exam_Centre_ID / GenerateVenueCode
    //    string cityCode = "";
    //    if (hdnCityCode != null && !string.IsNullOrEmpty(hdnCityCode.Value))
    //        cityCode = hdnCityCode.Value.Trim();

    //    // Exam CITY NAME   for display + bind filter
    //    string cityName = "";
    //    if (!string.IsNullOrEmpty(cityCode))
    //        cityName = GetCityNameByCode(cityCode);
    //    if (string.IsNullOrEmpty(cityName) && lblActiveCityCode != null)
    //        cityName = lblActiveCityCode.Text.Trim();

    //    if (string.IsNullOrEmpty(cityName) && string.IsNullOrEmpty(cityCode))
    //    {
    //        gvVenues.Visible = false;
    //        lblNoVenues.Visible = true;
    //        return;
    //    }

    //    int? examCentreId = GetExamCentreId(cityCode);

    //    using (SqlConnection conn = new SqlConnection(connStr))
    //    {
    //        string sql =
    //            @"SELECT v.venue_id, v.es_name, v.es_phone, v.es_mail,
    //                 v.venue_name AS centre_name,
    //                 v.district_name, v.state_id, loc.Name AS state_name,
    //                 v.Tent_Capacity,
    //                 v.district_id, v.venue_code, v.pref_id,
    //                  v.City
    //          FROM Exam_Venues v
    //          LEFT JOIN Location loc ON loc.ID = v.state_id
    //          WHERE v.RC_IsActive = 1
    //            AND v.exam_month = @exam_month
    //            AND v.exam_year  = @exam_year
    //            AND (
    //                  -- preferred: same exam centre
    //                  (@exam_centre_id IS NOT NULL AND v.Exam_Centre_ID = @exam_centre_id)
    //                  -- or match saved City name
    //               OR (@city_name <> '' AND LTRIM(RTRIM(ISNULL(v.City, ''))) = @city_name)
    //                  -- or match Exam_Center.Name
    //               OR (@city_name <> '' AND EXISTS (
    //                      SELECT 1 FROM Exam_Center ec
    //                      WHERE ec.id = v.Exam_Centre_ID
    //                        AND LTRIM(RTRIM(ec.Name)) = @city_name))
    //                  -- fallback: code
    //               OR (@city_code <> '' AND EXISTS (
    //                      SELECT 1 FROM Exam_Center ec
    //                      WHERE ec.id = v.Exam_Centre_ID
    //                        AND ec.Code = @city_code))
    //            )
    //          ORDER BY v.venue_id";

    //        using (SqlCommand cmd = new SqlCommand(sql, conn))
    //        {
    //            cmd.Parameters.AddWithValue("@exam_month", examMonth);
    //            cmd.Parameters.AddWithValue("@exam_year", examYear);
    //            cmd.Parameters.AddWithValue("@city_name",
    //                string.IsNullOrEmpty(cityName) ? "" : cityName);
    //            cmd.Parameters.AddWithValue("@city_code",
    //                string.IsNullOrEmpty(cityCode) ? "" : cityCode);
    //            cmd.Parameters.AddWithValue("@exam_centre_id",
    //                examCentreId.HasValue ? (object)examCentreId.Value : DBNull.Value);

    //            SqlDataAdapter da = new SqlDataAdapter(cmd);
    //            da.Fill(dt);
    //        }
    //    }

    //    // Sort by priority if you use SortByPriority
    //    if (!string.IsNullOrEmpty(cityCode) && dt.Rows.Count > 0)
    //        dt = SortByPriority(dt, cityCode);

    //    if (dt.Rows.Count > 0)
    //    {
    //        gvVenues.Visible = true;
    //        lblNoVenues.Visible = false;
    //        gvVenues.DataSource = dt;
    //        gvVenues.DataBind();
    //    }
    //    else
    //    {
    //        gvVenues.Visible = false;
    //        lblNoVenues.Visible = true;
    //    }
    //}
    #region Send consent link (Email to ES + RC, OTP SMS to ES)

    private void SendConsentLinkToEsAndRc(int venueId)
    {
        _sendErr = "";

        string esName = "", esMobile = "", esMail = "", consentLink = "", venueName = "";
        int examMonth = 0, examYear = 0, rcId = 0;

        // ---- Read venue + Consent_Link from Exam_Venues for the clicked venue_id ----
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT ES_Name, ES_Phone, ES_Mail, Consent_Link, Venue_Name,
                         Exam_Month, Exam_Year, Rc_ID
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
                }
            }
        }

        // ---- Make sure link exists and is absolute ----
        string baseUrl = Request.Url.GetLeftPart(UriPartial.Authority);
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
                "<a href='" + consentLink + "'>" + consentLink + "</a><br/><br/>" +
                "Venue: " + HttpUtility.HtmlEncode(venueName) + "<br/><br/>" +
                "Regards,<br/>NIELIT";
            emailSent = SendEmail(esMail, "NIELIT OABC Exam Centre Consent - " + examCycle, esEmailBody);
        }
        else
        {
            _sendErr += " [ES email is empty]";
        }

        // ---- SMS with the consent link (ES and RC) ----
        // Needs a DLT template that contains the link. Put its ID and exact text in web.config:
        //   <add key="SmsLinkTemplateId" value="..." />
        //   <add key="SmsLinkText" value="Dear {name}, consent link for NIELIT OABC exam centre {venue}, exam cycle {cycle}: {link}. NIELIT" />
        // {name} {venue} {cycle} {link} are replaced here. The text must match the DLT template character for character.
        string smsLinkTemplateId = ConfigurationManager.AppSettings["SmsLinkTemplateId"];
        string smsLinkText = ConfigurationManager.AppSettings["SmsLinkText"];
        bool linkSmsReady = !string.IsNullOrWhiteSpace(smsLinkTemplateId) && !string.IsNullOrWhiteSpace(smsLinkText);
        if (!linkSmsReady)
            _sendErr += " [SMS link template not set in web.config (SmsLinkTemplateId / SmsLinkText)]";

        // ---- SMS to ES ----
        bool smsEsSent = false;
        if (!string.IsNullOrWhiteSpace(esMobile))
        {
            if (linkSmsReady)
            {
                smsEsSent = SendSms(esMobile,
                    BuildLinkSmsText(smsLinkText, esName, venueName, examCycle, consentLink), smsLinkTemplateId.Trim());
            }
            else
            {
                // no link template yet: keep the old OTP SMS (it cannot carry the link)
                try
                {
                    int otp = Convert.ToInt32(EConnect.CommonFunctions.GenerateRandomNumber(6));
                    Int64 otpRefNo = CreateOtpRecord("ES" + venueId, otp);
                    smsEsSent = SendSms(esMobile, BuildOtpSmsText(esName, otp, otpRefNo));
                }
                catch (Exception ex)
                {
                    _sendErr += " [OTP: " + ex.Message + "]";
                }
            }
        }
        else
        {
            _sendErr += " [ES mobile is empty]";
        }

        // ---- RC details from URM_USER_MASTER (USER_TYPE = 5, USER_REF_NO = Rc_ID) ----
        // If the venue has no Rc_ID, fall back to the logged-in user's RC.
        if (rcId <= 0)
        {
            int? loginRcId = GetRegionalCenterId(GetRcCodeByUserId(loginUserNo));
            if (loginRcId.HasValue) rcId = loginRcId.Value;
        }

        string rcName, rcMobile, rcMail;
        bool rcFound = GetRcContact(rcId, out rcName, out rcMobile, out rcMail);

        // ---- Email to RC (copy) ----
        bool emailRcSent = false;
        if (rcFound && !string.IsNullOrWhiteSpace(rcMail))
        {
            string rcEmailBody =
                "Dear " + HttpUtility.HtmlEncode(rcName) + ",<br/><br/>" +
                "Consent link has been sent to ES (" + HttpUtility.HtmlEncode(esName) + ") for venue " + HttpUtility.HtmlEncode(venueName) +
                ", exam cycle " + examCycle + ".<br/>" +
                "Consent form link:<br/>" +
                "<a href='" + consentLink + "'>" + consentLink + "</a><br/><br/>" +
                "Regards,<br/>NIELIT";
            emailRcSent = SendEmail(rcMail, "NIELIT OABC Exam Centre Consent (RC copy) - " + examCycle, rcEmailBody);
        }

        // ---- SMS to RC (same link SMS as the ES) ----
        bool smsRcSent = false;
        if (rcFound && !string.IsNullOrWhiteSpace(rcMobile))
        {
            if (linkSmsReady)
                smsRcSent = SendSms(rcMobile,
                    BuildLinkSmsText(smsLinkText, rcName, venueName, examCycle, consentLink), smsLinkTemplateId.Trim());
        }
        else
        {
            _sendErr += " [RC mobile is empty]";
        }

        // (No "sent" flag is stored: Exam_Venues has no OTP_GeneratedOn column.)

        ShowSendLinkMessage(emailSent, smsEsSent, emailRcSent, smsRcSent, esName, esMail);
    }

    /// <summary>
    /// Stores the OTP exactly like the login page does (UserLoginOtpDetails) and returns its reference number.
    /// </summary>
    private Int64 CreateOtpRecord(string loginId, int otp)
    {
        using (EConnectContext context = new EConnectContext())
        {
            UserLoginOtpDetail rec = new UserLoginOtpDetail();
            rec.LoginID = loginId;
            rec.UserTypeID = 0;
            rec.OtpNumber = otp;
            rec.CreatedOn = DateTime.Now;
            context.UserLoginOtpDetails.Add(rec);
            context.SaveChanges();
            return rec.Id;
        }
    }

    /// <summary>
    /// Must match the text registered on DLT for SmsTemplateId, character for character.
    /// (\\\\ in C# = \\ in the SMS, same as the login page.)
    /// </summary>
    private string BuildOtpSmsText(string name, int otp, Int64 otpRefNo)
    {
        return "Dear " + name + ", " + otp +
               " is One Time Password for login in https:\\\\student.nielit.gov.in. OTP Reference Number: " + otpRefNo;
    }

    private string GetExamCycleLabel(int month)
    {
        return month == 1 ? "January" : month == 7 ? "July" : month.ToString();
    }

    private static string BuildLinkSmsText(string pattern, string name, string venue, string cycle, string link)
    {
        return pattern.Replace("{name}", name ?? "").Replace("{venue}", venue ?? "")
                      .Replace("{cycle}", cycle ?? "").Replace("{link}", link ?? "");
    }

    private void ShowSendLinkMessage(bool emailSent, bool smsEsSent, bool emailRcSent, bool smsRcSent,
        string esName, string esMail)
    {
        string msg = "";

        if (emailSent)
            msg += " Email sent to ES (" + esName +
                   (string.IsNullOrEmpty(esMail) ? "" : " - " + esMail) + ").";
        else
            msg += " Email could not be sent to ES (email missing or sending failed).";

        msg += smsEsSent ? " SMS sent to ES." : " SMS could not be sent to ES.";
        msg += emailRcSent ? " Email sent to RC." : " Email could not be sent to RC.";
        msg += smsRcSent ? " SMS sent to RC." : " SMS could not be sent to RC.";

        // Real reasons collected from SendEmail / SendSms
        if (_sendErr.Length > 0)
            msg += " Details:" + _sendErr;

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
            string smtpHost = ConfigurationManager.AppSettings["SmtpHost"];
            string smtpPortText = ConfigurationManager.AppSettings["SmtpPort"];
            string smtpEmail = ConfigurationManager.AppSettings["SmtpEmail"];
            string smtpPassword = ConfigurationManager.AppSettings["SmtpPassword"];

            int smtpPort;
            if (string.IsNullOrWhiteSpace(smtpHost) || string.IsNullOrWhiteSpace(smtpEmail) ||
                string.IsNullOrWhiteSpace(smtpPassword) || !int.TryParse(smtpPortText, out smtpPort))
            {
                _sendErr += " [Email: SMTP settings missing or invalid in web.config]";
                return false;
            }

            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;

            using (System.Net.Mail.MailMessage msg = new System.Net.Mail.MailMessage())
            {
                msg.From = new System.Net.Mail.MailAddress(smtpEmail, SmtpFromName);
                msg.To.Add(toEmail);
                msg.Subject = subject;
                msg.Body = body;
                msg.IsBodyHtml = true;

                using (System.Net.Mail.SmtpClient client = new System.Net.Mail.SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = true;
                    client.DeliveryMethod = System.Net.Mail.SmtpDeliveryMethod.Network;
                    client.UseDefaultCredentials = false;
                    client.Credentials = new System.Net.NetworkCredential(smtpEmail, smtpPassword);
                    client.Timeout = 30000;
                    client.Send(msg);
                }
            }
            return true;
        }
        catch (Exception ex)
        {
            _sendErr += " [Email to " + toEmail + ": " + ex.Message + "]";
            return false;
        }
    }

    private bool SendSms(string mobile, string message)
    {
        return SendSms(mobile, message, SmsTemplateId);
    }

    private bool SendSms(string mobile, string message, string templateId)
    {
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
                return false;
            }

            EConnect.NIELIT.SMS sms = new EConnect.NIELIT.SMS(
                message, digits, templateId, SmsServiceType.SignleSMS, false);
            int sentCount;
            sms.sendOTPMSG(out sentCount);

            if (sentCount <= 0)
            {
                _sendErr += " [SMS: gateway sent 0 - text does not match DLT template?]";
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            _sendErr += " [SMS: " + ex.Message + "]";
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
    private bool GetRcContact(int rcId, out string rcName, out string rcMobile, out string rcMail)
    {
        rcName = ""; rcMobile = ""; rcMail = "";
        if (rcId <= 0) return false;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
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
                conn.Open();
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
    private const string DefaultConsentRoot = @"\\172.16.60.76\ES consent form";

    private static string ConsentRoot()
    {
        string root = ConfigurationManager.AppSettings["ConsentRootPath"];
        return string.IsNullOrWhiteSpace(root) ? DefaultConsentRoot : root.Trim();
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

    protected void gvCityPreference_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        PrepareGridRow(gvCityPreference, e);
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        DataRowView drv = e.Row.DataItem as DataRowView;
        LinkButton btnDeleted = e.Row.FindControl("btnDeleted") as LinkButton;
        if (drv != null && btnDeleted != null)
            btnDeleted.Text = "Deleted Venues (" + DeletedCountFor(ToInt(drv["city_id"])) + ")";
    }

    protected void gvPrevCentres_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        PrepareGridRow(gvPrevCentres, e);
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
                msg = "The update ran, but Exam_Venues.Is_Finalized now holds " + chkFin + " instead of " + backTo +
                      ". Check the column (it must be INT): run SQL\\05_Is_Finalized_int.sql.";
                return false;
            }

            try { LogVenueAction("RC_HQ_INACTIVE", venueId, "2", backTo.ToString(), "RC made the venue Inactive for HQ view"); } catch { }
            msg = "Venue withdrawn from HQ. HQ can no longer see it.";
            return true;
        }

        // ---- Not sent (0 or 1) -> Send to HQ ----
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "UPDATE Exam_Venues SET Is_Finalized = 2 " +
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
            msg = "The update ran, but Exam_Venues.Is_Finalized now holds " + chkFin2 + " instead of 2. " +
                  "The column is probably still BIT (a BIT cannot hold 2): run SQL\\05_Is_Finalized_int.sql.";
            return false;
        }

        try { LogVenueAction("RC_VIEW_BY_HQ", venueId, fin.ToString(), "2", "RC made the venue Active for HQ view"); } catch { }
        msg = "Venue sent to HQ. HQ can now see it.";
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
                    "WHERE ISNULL(RC_IsActive, 0) = 0 AND exam_month = @m AND exam_year = @y AND Exam_Centre_ID IS NOT NULL " +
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

    // Updates the "Deleted Venues (n)" text of every city row without re-running the city procedures.
    private void RefreshDeletedCounts()
    {
        _deletedCounts = null;
        foreach (GridViewRow r in gvCityPreference.Rows)
        {
            if (r.RowType != DataControlRowType.DataRow) continue;
            LinkButton btn = r.FindControl("btnDeleted") as LinkButton;
            if (btn == null) continue;
            btn.Text = "Deleted Venues (" + DeletedCountFor(ToInt(gvCityPreference.DataKeys[r.RowIndex].Value)) + ")";
        }
    }

    // Loads a venue only if it belongs to this city + exam cycle (the venue id comes from the browser, so it is checked here).
    private bool LoadVenueForChange(int venueId, string cityCode, out int examCentreId, out int examMonth, out int examYear,
                                    out int active, out int fin, out string pref, out string msg)
    {
        examCentreId = 0; examMonth = 0; examYear = 0; active = 0; fin = 0; pref = ""; msg = "";

        if (venueId <= 0) { msg = "Please select a venue."; return false; }
        if (!TryGetExamSession(out examMonth, out examYear)) { msg = "Please click Show and select Exam Month / Year first."; return false; }

        int? centre = GetExamCentreId(cityCode);
        if (!centre.HasValue) { msg = "Exam centre not found for city code: " + cityCode; return false; }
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
        if (fin == 2) { msg = "This venue is sent to HQ. Withdraw it from HQ first, then delete it."; return false; }

        int rows;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "UPDATE Exam_Venues SET RC_IsActive = 0 " +
            "WHERE Venue_ID = @id AND Exam_Centre_ID = @centre AND exam_month = @m AND exam_year = @y " +
            "  AND RC_IsActive = 1 AND ISNULL(Is_Finalized, 0) < 2", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            cmd.Parameters.AddWithValue("@centre", centre);
            cmd.Parameters.AddWithValue("@m", m);
            cmd.Parameters.AddWithValue("@y", y);
            conn.Open();
            rows = cmd.ExecuteNonQuery();
        }
        if (rows == 0) { msg = "Venue could not be deleted (its status changed in the meantime)."; return false; }

        try { LogVenueAction("VENUE_INACTIVE", venueId, "1", "0", "RC deleted the venue (moved to Deleted Venues)"); } catch { }

        // close the gap in the priority of the city; the deleted venue keeps its old Pref_Id
        try { ApplyNewVenuePriority(cityCode, centre, m, y, 0, 0); } catch { }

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

        int rows;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "UPDATE Exam_Venues SET RC_IsActive = 1 " +
            "WHERE Venue_ID = @id AND Exam_Centre_ID = @centre AND exam_month = @m AND exam_year = @y " +
            "  AND ISNULL(RC_IsActive, 0) = 0", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            cmd.Parameters.AddWithValue("@centre", centre);
            cmd.Parameters.AddWithValue("@m", m);
            cmd.Parameters.AddWithValue("@y", y);
            conn.Open();
            rows = cmd.ExecuteNonQuery();
        }
        if (rows == 0) { msg = "Venue could not be restored (its status changed in the meantime)."; return false; }

        try { LogVenueAction("VENUE_ACTIVE", venueId, "0", "1", "RC restored the venue from Deleted Venues"); } catch { }

        int newPos = 0;
        try { newPos = ApplyNewVenuePriority(cityCode, centre, m, y, venueId, reqPos); } catch { newPos = 0; }

        msg = newPos > 0 ? "Venue restored to priority " + newPos.ToString("00") + "." : "Venue restored.";
        return true;
    }

    // Delete button of the popup (the grid icon only opens the popup; the venue id is in hdnDeleteVenueId)
    protected void btnConfirmDelete_Click(object sender, EventArgs e)
    {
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
        phPrevCentresPanel.Visible = false;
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
                "       ISNULL(ec.Name, '') + ' (' + ISNULL(ec.Code, '') + ')' AS city_name " +
                "FROM Exam_Venues v " +
                "LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID " +
                "WHERE ISNULL(v.RC_IsActive, 0) = 0 " +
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
                "FROM Exam_Venues WHERE exam_month = @m AND exam_year = @y AND Exam_Centre_ID = @centre", conn))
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

    protected void gvVenues_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        PrepareGridRow(gvVenues, e);
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        DataRowView drv = e.Row.DataItem as DataRowView;
        if (drv == null) return;

        int venueId = Convert.ToInt32(drv["venue_id"]);
        int finalized = ToInt(drv["is_finalized"]);   // 0 = not uploaded, 1 = ES uploaded, 2 = sent to HQ, 3 / 4 = HO accepted, -3 = HO rejected

        // Only active venues (RC_IsActive = 1) are listed here; deleted ones are under "Deleted Venues".
        // Row colour: light green once the venue is sent to HQ (Is_Finalized 2, 3 or 4), otherwise the normal colour.
        // The colour is also written on each cell itself (inline !important), so the site theme / master page CSS cannot override it.
        string rowColor = finalized >= 2 ? "#e8f5e9" : "";
        if (rowColor.Length > 0)
        {
            e.Row.CssClass = (e.Row.CssClass + " row-sent").Trim();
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
                imgDelete.ToolTip = "This venue is sent to HQ. Withdraw it first to delete it";
            }
        }

        // ---- Edit / Send: always shown ----
        LinkButton lnkEdit = e.Row.FindControl("lnkEdit") as LinkButton;
        if (lnkEdit != null) lnkEdit.Visible = true;          // always shown, Active or Inactive
        LinkButton lnkSendLink = e.Row.FindControl("lnkSendLink") as LinkButton;
        if (lnkSendLink != null) lnkSendLink.Visible = true;  // always shown, Active or Inactive

        // ---- PDF Download ----
        LinkButton lnkPdf = e.Row.FindControl("lnkPdf") as LinkButton;
        ImageButton imgPdf = e.Row.FindControl("imgPdf") as ImageButton;
        Label lblPdfNA = e.Row.FindControl("lblPdfNA") as Label;

        bool hasPdf = false;
        {
            string pdfPath = BuildConsentPdfPath(
                drv["pdf_year"], drv["pdf_month"], drv["pdf_rc_name"], drv["pdf_city_code"],
                drv["venue_code"], venueId);
            try
            {
                if (pdfPath != "" && System.IO.File.Exists(pdfPath))
                {
                    hasPdf = true;
                    string tip = "Uploaded on " +
                        new System.IO.FileInfo(pdfPath).LastWriteTime.ToString("dd-MMM-yyyy hh:mm tt");
                    if (lnkPdf != null) lnkPdf.ToolTip = tip;
                    if (imgPdf != null) imgPdf.ToolTip = "Download signed consent PDF - " + tip;
                }
            }
            catch { hasPdf = false; }       // storage not reachable -> "Not available"
        }
        if (lnkPdf != null) lnkPdf.Visible = hasPdf;
        if (imgPdf != null) imgPdf.Visible = hasPdf;
        if (lblPdfNA != null) lblPdfNA.Visible = !hasPdf;

        // ---- HQ Status: a clear status badge + one action button ----
        //   Is_Finalized 0 / 1 : "Not sent to HQ"  -> [Send to HQ]
        //   Is_Finalized 2     : "Sent to HQ"      -> [Withdraw]
        //   Is_Finalized 3 / 4 : "Accepted by HO"  - locked, no button
        //   Is_Finalized -3    : "Rejected by HO"  - locked, the ES must upload a new PDF
        Label lblHqState = e.Row.FindControl("lblHqState") as Label;
        LinkButton lnkStatus = e.Row.FindControl("lnkStatus") as LinkButton;

        string pillText, pillCss, pillTip;
        if (finalized >= 3)
        {
            pillText = "Accepted by HO"; pillCss = "st-pill-on"; pillTip = "HO has already accepted / finalized this venue";
        }
        else if (finalized == 2)
        {
            pillText = "Sent to HQ"; pillCss = "st-pill-on"; pillTip = "HQ can see this venue";
        }
        else if (finalized < 0)
        {
            pillText = "Rejected by HO"; pillCss = "st-pill-off"; pillTip = "HO rejected the consent form. The ES must upload a new signed PDF";
        }
        else
        {
            pillText = "Not sent to HQ"; pillCss = "st-pill-idle";
            pillTip = hasPdf ? "Signed PDF received from the ES. Review it, then click Send to HQ" : "Click Send to HQ when this venue is ready";
        }
        if (lblHqState != null)
        {
            lblHqState.Text = pillText;
            lblHqState.CssClass = "hq-pill st-pill " + pillCss;
            lblHqState.ToolTip = pillTip;
        }

        if (lnkStatus != null)
        {
            if (finalized >= 3 || finalized < 0)
            {
                lnkStatus.Visible = false;
            }
            else if (finalized == 2)
            {
                lnkStatus.Text = "Withdraw";
                lnkStatus.CssClass = "btn-act btn-act-light";
                lnkStatus.ToolTip = "Take this venue back from HQ";
                lnkStatus.OnClientClick = "return confirmBusy('Withdraw this venue from HQ? HQ will no longer see it.', 'Updating HQ status, please wait...');";
            }
            else
            {
                lnkStatus.Text = "Send to HQ";
                lnkStatus.CssClass = "btn-act";
                lnkStatus.ToolTip = "Make this venue visible to HQ";
                lnkStatus.OnClientClick = hasPdf
                    ? "return confirmBusy('Have you downloaded and reviewed the signed PDF? Click OK to send this venue to HQ.', 'Updating HQ status, please wait...');"
                    : "return confirmBusy('The signed consent PDF is not uploaded yet. Send this venue to HQ anyway?', 'Updating HQ status, please wait...');";
            }
        }
    }

    protected void gvVenues_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "EditVenue" && e.CommandName != "ViewByHQ" && e.CommandName != "SendLink" &&
            e.CommandName != "DownloadPdf")
            return;

        int rowIndex;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out rowIndex))
            return;
        if (gvVenues.DataKeys.Count == 0 || rowIndex < 0 || rowIndex >= gvVenues.DataKeys.Count)
            return;

        int venueId = Convert.ToInt32(gvVenues.DataKeys[rowIndex].Value);

        if (e.CommandName == "DownloadPdf")
        {
            DownloadConsentPdf(venueId);
            return;
        }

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
            SendConsentLinkToEsAndRc(venueId);
            BindVenues();                 // re-bind so RowDataBound sees the new OTP_GeneratedOn
            phVenuePanel.Visible = true;  // keep the venue panel open after the postback
            return;
        }

        if (e.CommandName == "EditVenue")
        {
            int loadedStateId = 0;
            int loadedDistrictId = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql =
                    @"SELECT es_name, es_phone, es_mail, venue_name, district_name, state_id, Tent_Capacity,
                             district_id, venue_code, exam_centre_type_id, exam_centre_for_id, pref_id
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
                            if (rdr["exam_centre_for_id"] != DBNull.Value)
                            {
                                ListItem f = ddlExamCentreFor.Items.FindByValue(rdr["exam_centre_for_id"].ToString());
                                if (f != null) { ddlExamCentreFor.ClearSelection(); f.Selected = true; }
                            }
                        }
                    }
                }
            }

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

    private void BindPreviousCentres()
    {
        DataTable dt = new DataTable();
        int examMonth = Convert.ToInt32(Session["exam_month"]);
        int examYear = Convert.ToInt32(Session["exam_year"]);
        string cityCode = "";
        if (hdnCityCode != null && !string.IsNullOrEmpty(hdnCityCode.Value))
            cityCode = hdnCityCode.Value;
        if (string.IsNullOrEmpty(cityCode))
            cityCode = lblPrevCityCode.Text.Trim();

        int? examCentreId = GetExamCentreId(cityCode);
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                "SELECT venue_id, es_name, es_phone, es_mail, " +
                "       venue_name AS centre_name, district_name, loc.Name AS state_name, " +
                "       CAST(exam_month AS VARCHAR(2)) + '-' + CAST(exam_year AS VARCHAR(4)) AS exam_cycle " +
                "FROM Exam_Venues v " +
                "LEFT JOIN Location loc ON loc.ID = v.state_id " +
                "WHERE v.RC_IsActive = 1 " +
                "  AND (v.exam_year < @exam_year " +
                "       OR (v.exam_year = @exam_year AND v.exam_month < @exam_month)) " +
                "  AND ( " +
                "        (@exam_centre_id IS NOT NULL AND v.Exam_Centre_ID = @exam_centre_id) " +
                "     OR (@exam_centre_id IS NULL AND EXISTS ( " +
                "            SELECT 1 FROM Exam_Center ec " +
                "            WHERE ec.id = v.Exam_Centre_ID AND ec.Code = @city_code)) " +
                "      ) " +
                "ORDER BY v.exam_year DESC, v.exam_month DESC, v.venue_id";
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

        if (dt.Rows.Count > 0)
        {
            gvPrevCentres.Visible = true;
            lblNoPrevCentres.Visible = false;
            gvPrevCentres.AllowPaging = false;
            gvPrevCentres.DataSource = dt;
            gvPrevCentres.DataBind();
        }
        else
        {
            gvPrevCentres.Visible = false;
            lblNoPrevCentres.Visible = true;
        }
    }

    protected void btnClosePrevCentres_Click(object sender, EventArgs e)
    {
        phPrevCentresPanel.Visible = false;
    }

    protected void gvPrevCentres_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "UsePrevCentre") return;

        int venueId;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out venueId) || venueId <= 0)
        {
            // Optional: show message to user
            // lblMessage.Text = "Invalid venue selected.";
            return;
        }
        int prefId;
        int.TryParse(hdnPrefId.Value, out prefId);
        int loadedStateId = 0;
        int loadedDistrictId = 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT es_name, es_phone, es_mail, venue_name, district_name, state_id, Tent_Capacity,
                         district_id, exam_centre_type_id, exam_centre_for_id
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
                        txtCentreName.Text = rdr["venue_name"].ToString();
                        txtCapacity.Text = rdr["Tent_Capacity"] == DBNull.Value ? "" : rdr["Tent_Capacity"].ToString();
                        lblActiveCityCode.Text = lblPrevCityCode.Text;
                        if (hdnCityCode != null) hdnCityCode.Value = lblPrevCityCode.Text;

                        if (rdr["state_id"] != DBNull.Value)
                            int.TryParse(rdr["state_id"].ToString(), out loadedStateId);
                        if (rdr["district_id"] != DBNull.Value)
                            int.TryParse(rdr["district_id"].ToString(), out loadedDistrictId);

                        if (rdr["exam_centre_type_id"] != DBNull.Value)
                        {
                            ListItem t = ddlExamCentreType.Items.FindByValue(rdr["exam_centre_type_id"].ToString());
                            if (t != null) { ddlExamCentreType.ClearSelection(); t.Selected = true; }
                        }
                        if (rdr["exam_centre_for_id"] != DBNull.Value)
                        {
                            ListItem f = ddlExamCentreFor.Items.FindByValue(rdr["exam_centre_for_id"].ToString());
                            if (f != null) { ddlExamCentreFor.ClearSelection(); f.Selected = true; }
                        }
                    }
                }
            }
        }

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

        hdnPrefId.Value = prefId.ToString();
        hdnVenueId.Value = "0";
        litFormTitle.Text = "Add Venue";
        txtPriority.Text = "";
        txtPriority.Enabled = true;
        SetVenueCodeTextBox(lblPrevCityCode.Text.Trim());
        BindVenues();
        phPrevCentresPanel.Visible = false;
        phVenuePanel.Visible = true;
    }

    protected void btnSaveVenue_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
        {
            BindVenues();
            phVenuePanel.Visible = true;
            return;
        }
        int prefId;
        if (!int.TryParse(hdnPrefId.Value, out prefId)) return;

        int venueId;
        int.TryParse(hdnVenueId.Value, out venueId);

        if (txtEsName.Text.Trim() == "")
        {
            BindVenues();
            phVenuePanel.Visible = true;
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

        //loginUserNo = 43746; 
        Convert.ToInt32(Session["UserID"]);
        //loginUserNo = 43757;
        int createdBy = loginUserNo;

        // **** FIX: code from hidden, name from label / lookup ****
        string cityCode = "";
        if (hdnCityCode != null && !string.IsNullOrEmpty(hdnCityCode.Value))
            cityCode = hdnCityCode.Value.Trim();

        string cityName = "";
        if (lblActiveCityCode != null && !string.IsNullOrEmpty(lblActiveCityCode.Text))
            cityName = lblActiveCityCode.Text.Trim();
        if (string.IsNullOrEmpty(cityName) && !string.IsNullOrEmpty(cityCode))
            cityName = GetCityNameByCode(cityCode);

        if (string.IsNullOrEmpty(cityCode))
        {
            lblNoData.Text = "Exam city is missing. Please open venues from the city list again.";
            lblNoData.Visible = true;
            phVenuePanel.Visible = true;
            return;
        }

        int? examCentreId = GetExamCentreId(cityCode);
        if (!examCentreId.HasValue)
        {
            lblNoData.Text = "Exam centre not found for city code: " + cityCode;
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

        int examCentreForId = 0;
        int.TryParse(ddlExamCentreFor.SelectedValue, out examCentreForId);

        if (venueId == 0)
            SetVenueCodeTextBox(cityCode);   // uses real CODE

        string venueCode = txtVenueCode.Text.Trim();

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
                    exam_centre_for_id = @exam_centre_for_id,
                    Exam_Centre_ID = @exam_centre_id,
                    Rc_ID = @regional_center_id,
                    City = @city
                WHERE venue_id = @venue_id";
                }
                else
                {
                    sql = @"INSERT INTO Exam_Venues
                (venue_id, pref_id, es_name, es_phone, es_mail, venue_name, district_name, district_id, state_id,
                 Tent_Capacity, venue_code, exam_centre_type_id, exam_centre_for_id,
                 exam_month, exam_year, RC_IsActive, created_by, Exam_Centre_ID, Rc_ID, City, Is_Finalized)
                VALUES
                (
                    (SELECT ISNULL(MAX(venue_id), 0) + 1 FROM Exam_Venues WITH (UPDLOCK, HOLDLOCK)),
                    @pref_id, @es_name, @es_phone, @es_mail, @centre_name, @district_name, @district_id, @state_id,
                    @capacity, @venue_code, @exam_centre_type_id, @exam_centre_for_id,
                    @exam_month, @exam_year, 1, @created_by, @exam_centre_id, @regional_center_id, @city, 0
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
                    cmd.Parameters.AddWithValue("@exam_centre_for_id",
                        examCentreForId > 0 ? (object)examCentreForId : DBNull.Value);
                    cmd.Parameters.AddWithValue("@exam_centre_id", examCentreId.Value);
                    cmd.Parameters.AddWithValue("@regional_center_id",
                        regionalCenterId.HasValue ? (object)regionalCenterId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@city",
                        string.IsNullOrWhiteSpace(cityName) ? (object)DBNull.Value : cityName);

                    if (venueId > 0)
                    {
                        cmd.Parameters.AddWithValue("@venue_id", venueId);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@pref_id", prefId);
                        cmd.Parameters.AddWithValue("@created_by", createdBy);
                        cmd.Parameters.AddWithValue("@exam_month", examMonth);
                        cmd.Parameters.AddWithValue("@exam_year", examYear);
                        // do not add @created_on unless the column is in the INSERT list
                    }

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            lblNoData.Text = "Save failed: " + ex.Message;
            lblNoData.Visible = true;
            phVenuePanel.Visible = true;
            return;
        }

        // Resolve new venue_id
        int venueIdForLink = venueId;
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
        string consentLink = Request.Url.GetLeftPart(UriPartial.Authority)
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

    // Same rule as the HO page: frozen when OABC_History has a FREEZE_CONFIRM row for the sitting.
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
        phPrevCentresPanel.Visible = false;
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
        if (string.IsNullOrEmpty(cityCode) || !TryGetExamSession(out examMonth, out examYear)) return;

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
            if (!int.TryParse(Request.Form["prefNew_" + venueId], out pos) || pos < 1 || !used.Add(pos))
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
                 (SELECT TOP 1 ID FROM Exam_Venues WHERE Venue_ID = @venue),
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

    private void ClearVenueForm()
    {
        txtEsName.Text = "";
        txtEsPhone.Text = "";
        txtEsMail.Text = "";
        txtCentreName.Text = "";
        txtCapacity.Text = "";
        txtPriority.Text = "";
        txtPriority.Enabled = true;
        hdnVenueId.Value = "0";
        litFormTitle.Text = "Add Venue";

        if (ddlExamCentreType.Items.FindByValue("0") != null)
            ddlExamCentreType.SelectedValue = "0";
        if (ddlExamCentreFor.Items.FindByValue("0") != null)
            ddlExamCentreFor.SelectedValue = "0";

        BindStateDropdown();

        string cityCode = lblActiveCityCode != null ? lblActiveCityCode.Text.Trim() : "";
        if (string.IsNullOrEmpty(cityCode) && hdnCityCode != null)
            cityCode = hdnCityCode.Value;
        SetVenueCodeTextBox(cityCode);
    }
}
