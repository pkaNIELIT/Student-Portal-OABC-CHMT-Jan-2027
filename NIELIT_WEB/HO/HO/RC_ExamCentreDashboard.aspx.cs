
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

    Int32 loginUserNo = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        // UAT: use Session
        //if (Session["UserID"] == null) { Response.Redirect("../Index.aspx"); return; }
        //loginUserNo = Convert.ToInt32(Session["UserID"]);

        loginUserNo = 43746; // test only   remove for UAT

        if (!IsPostBack)
        {
            BindExamYearDropdown();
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

            if (!string.IsNullOrEmpty(cityCode) && !phPriorityPanel.Visible)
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
                  WHERE RC_IsActive = 1
                    AND exam_month = @exam_month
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
        int examMonth = Convert.ToInt32(ddlExamMonth.SelectedValue);
        int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
        if (examMonth == 0 || examYear == 0)
        {
            lblNoData.Text = "Please select Exam Month and Exam Year.";
            lblNoData.Visible = true;
            divGrid.Visible = false;
            return;
        }
        Session["exam_month"] = examMonth;
        Session["exam_year"] = examYear;
        phVenuePanel.Visible = false;
        phPrevCentresPanel.Visible = false;
        phPriorityPanel.Visible = false;
        hdnPrefId.Value = "";
        hdnVenueId.Value = "0";
        if (hdnCityCode != null) hdnCityCode.Value = "";
        ClearVenueForm();
        BindCityPreferenceGrid(examMonth, examYear);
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
        // loginUserNo = Convert.ToInt32(Session["UserID"]);
        loginUserNo = 43746;
        string rcCode = GetRcCodeByUserId(loginUserNo);
        if (string.IsNullOrEmpty(rcCode))
        {
            lblNoData.Text = "Regional Centre not set for this user.";
            lblNoData.Visible = true;
            divGrid.Visible = false;
            return;
        }

        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            using (SqlCommand cmd = new SqlCommand("USP_Get_City_Session_Capacity", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@RC_Code", rcCode);
                cmd.Parameters.AddWithValue("@v_Exam_Month", examMonth);
                cmd.Parameters.AddWithValue("@v_Exam_Year", examYear);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }

        if (dt.Rows.Count > 0)
        {
            divGrid.Visible = true;
            lblNoData.Visible = false;
            gvCityPreference.DataSource = dt;
            gvCityPreference.DataBind();
        }
        else
        {
            divGrid.Visible = false;
            lblNoData.Text = "No city preference data found for this RC.";
            lblNoData.Visible = true;
        }
    }

    protected void gvCityPreference_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string[] args = e.CommandArgument.ToString().Split('|');
        int prefId = Convert.ToInt32(args[0]);
        string cityCode = args[1];

        //loginUserNo = Convert.ToInt32(Session["UserID"]);
        loginUserNo = 43746;
        string cityName = GetCityNameByCode(cityCode);
        if (e.CommandName == "ToggleVenues")
        {
            hdnPrefId.Value = prefId.ToString();
            hdnVenueId.Value = "0";
            if (hdnCityCode != null) hdnCityCode.Value = cityCode;
            lblActiveCityCode.Text = cityName;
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
        }
        else if (e.CommandName == "SetPriority")
        {
            lblPriorityMsg.Visible = false;
            ShowPriorityPanel(cityCode);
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
    "       v.RC_IsActive AS is_active, ISNULL(v.Is_Finalized, 0) AS is_finalized " +
    "FROM Exam_Venues v " +
    "LEFT JOIN Location loc ON loc.ID = v.state_id " +
    "LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID " +
    "LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID " +
    "WHERE 1 = 1 " +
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

        if (dt.Rows.Count > 0)
        {
            gvVenues.Visible = true;
            lblNoVenues.Visible = false;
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

        // ---- SMS to ES: the registered OTP wording with the registered DLT ID ----
        // The SMS cannot carry the link (the DLT template has no link), so the link goes by email.
        bool smsEsSent = false;
        if (!string.IsNullOrWhiteSpace(esMobile))
        {
            try
            {
                int otp = Convert.ToInt32(EConnect.CommonFunctions.GenerateRandomNumber(6));
                Int64 otpRefNo = CreateOtpRecord("ES" + venueId, otp);
                string smsText = BuildOtpSmsText(esName, otp, otpRefNo);
                smsEsSent = SendSms(esMobile, smsText);
            }
            catch (Exception ex)
            {
                _sendErr += " [OTP: " + ex.Message + "]";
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

        // RC gets email only (no SMS): the only SMS template available is the login OTP one.

        // (No "sent" flag is stored: Exam_Venues has no OTP_GeneratedOn column.)

        ShowSendLinkMessage(emailSent, smsEsSent, emailRcSent, esName, esMail);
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

    private void ShowSendLinkMessage(bool emailSent, bool smsEsSent, bool emailRcSent,
        string esName, string esMail)
    {
        string msg = "";

        if (emailSent)
            msg += " Email sent to ES (" + esName +
                   (string.IsNullOrEmpty(esMail) ? "" : " - " + esMail) + ").";
        else
            msg += " Email could not be sent to ES (email missing or sending failed).";

        msg += smsEsSent ? " OTP SMS sent to ES." : " SMS could not be sent to ES.";
        msg += emailRcSent ? " Email sent to RC." : " Email could not be sent to RC.";

        // Real reasons collected from SendEmail / SendSms
        if (_sendErr.Length > 0)
            msg += " Details:" + _sendErr;

        lblSendLinkMsg.Text = Server.HtmlEncode(msg);
        lblSendLinkMsg.ForeColor = (emailSent || smsEsSent || emailRcSent)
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
                message, digits, SmsTemplateId, SmsServiceType.SignleSMS, false);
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
              WHERE v.venue_id = @venue_id AND v.RC_IsActive = 1", conn))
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

    #region Grid helpers, Active/Inactive toggle, final submit (Is_Finalized = 2)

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

    private void SetVenueActive(int venueId, int value)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("UPDATE Exam_Venues SET RC_IsActive = @v WHERE Venue_ID = @id", conn))
        {
            cmd.Parameters.AddWithValue("@v", value);
            cmd.Parameters.AddWithValue("@id", venueId);
            conn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    // Active -> Inactive, or Inactive -> Active (blocked if the venue code is now used by another active venue).
    private bool ToggleVenueStatus(int venueId, out string msg)
    {
        msg = "";
        int active, fin;
        if (!GetVenueState(venueId, out active, out fin)) { msg = "Venue not found."; return false; }
        if (fin >= 2) { msg = "This venue is already submitted and cannot be changed."; return false; }

        if (active == 1)
        {
            SetVenueActive(venueId, 0);
            try { LogVenueAction("VENUE_INACTIVE", venueId, "Active", "Inactive", "Venue made inactive by RC"); } catch { }
            msg = "Venue marked Inactive.";
            return true;
        }

        int clash;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT COUNT(1) FROM Exam_Venues a
              INNER JOIN Exam_Venues b
                 ON b.Exam_Centre_ID = a.Exam_Centre_ID AND b.exam_month = a.exam_month AND b.exam_year = a.exam_year
                AND b.venue_code = a.venue_code AND b.Venue_ID <> a.Venue_ID AND b.RC_IsActive = 1
              WHERE a.Venue_ID = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            conn.Open();
            clash = Convert.ToInt32(cmd.ExecuteScalar());
        }
        if (clash > 0)
        {
            msg = "Cannot activate: this venue code is already used by another active venue of this city.";
            return false;
        }

        SetVenueActive(venueId, 1);
        try { LogVenueAction("VENUE_ACTIVE", venueId, "Inactive", "Active", "Venue made active by RC"); } catch { }
        msg = "Venue marked Active.";
        return true;
    }

    // RC has downloaded the ES-signed form and clicks Submit -> Is_Finalized = 2.
    private bool SubmitVenueFinal(int venueId, out string msg)
    {
        msg = "";
        int active, fin;
        if (!GetVenueState(venueId, out active, out fin)) { msg = "Venue not found."; return false; }
        if (active != 1) { msg = "An inactive venue cannot be submitted."; return false; }
        if (fin >= 2) { msg = "This venue is already submitted."; return false; }

        string path, name;
        bool exists = false;
        try { exists = TryGetConsentPdf(venueId, out path, out name) && System.IO.File.Exists(path); }
        catch { exists = false; }
        if (!exists) { msg = "The signed consent PDF is not available, so the venue cannot be submitted."; return false; }

        int rows;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "UPDATE Exam_Venues SET Is_Finalized = 2 " +
            "WHERE Venue_ID = @id AND RC_IsActive = 1 AND ISNULL(Is_Finalized, 0) < 2", conn))
        {
            cmd.Parameters.AddWithValue("@id", venueId);
            conn.Open();
            rows = cmd.ExecuteNonQuery();
        }
        if (rows == 0) { msg = "Venue could not be submitted."; return false; }

        Session.Remove("dl_" + venueId);
        try { LogVenueAction("RC_SUBMIT", venueId, fin.ToString(), "2", "Consent form submitted (finalised) by RC"); } catch { }
        msg = "Consent form submitted. This venue is now final.";
        return true;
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
        bool isActive = ToInt(drv["is_active"]) == 1;
        int finalized = ToInt(drv["is_finalized"]);   // 0 = not uploaded, 1 = ES uploaded, 2 = RC submitted
        bool locked = finalized >= 2;

        if (!isActive) e.Row.CssClass = (e.Row.CssClass + " row-inactive").Trim();

        // ---- Edit / Send: only for active, not-yet-submitted venues ----
        LinkButton lnkEdit = e.Row.FindControl("lnkEdit") as LinkButton;
        if (lnkEdit != null) lnkEdit.Visible = isActive && !locked;
        LinkButton lnkSendLink = e.Row.FindControl("lnkSendLink") as LinkButton;
        if (lnkSendLink != null) lnkSendLink.Visible = isActive && !locked;

        // ---- Status: pill shows the state, the button does the opposite action ----
        //Label lblState = e.Row.FindControl("lblState") as Label;
        //if (lblState != null)
        //{
        //    lblState.Text = isActive ? "Active" : "Inactive";
        //    lblState.CssClass = "st-pill " + (isActive ? "st-pill-on" : "st-pill-off");
        //}
        LinkButton lnkStatus = e.Row.FindControl("lnkStatus") as LinkButton;
        if (lnkStatus != null)
        {
            if (locked)
            {
                lnkStatus.Visible = false;
            }
            else
            {
                lnkStatus.Text = isActive ? "Inactive" : "Active";
                lnkStatus.CssClass = "btn-st " + (isActive ? "btn-st-off" : "btn-st-on");
                lnkStatus.ToolTip = isActive ? "Make this venue Inactive" : "Make this venue Active again";
                lnkStatus.OnClientClick = "return confirm('" +
                    (isActive ? "Make this venue Inactive?" : "Make this venue Active again?") + "');";
            }
        }

        // ---- PDF Download + Submit ----
        LinkButton lnkPdf = e.Row.FindControl("lnkPdf") as LinkButton;
        ImageButton imgPdf = e.Row.FindControl("imgPdf") as ImageButton;
        Label lblPdfNA = e.Row.FindControl("lblPdfNA") as Label;
        LinkButton lnkSubmit = e.Row.FindControl("lnkSubmitFinal") as LinkButton;
        Label lblSubmitted = e.Row.FindControl("lblSubmitted") as Label;

        bool hasPdf = false;
        if (isActive)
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

        // Submit: appears once the RC has downloaded the form (button is revealed by JS on click,
        // and stays visible after a postback because of the session flag).
        if (lnkSubmit != null)
        {
            bool canSubmit = hasPdf && finalized < 2;
            lnkSubmit.Visible = canSubmit;
            if (canSubmit && Session["dl_" + venueId] == null)
                lnkSubmit.Style["display"] = "none";
        }
        if (lblSubmitted != null) lblSubmitted.Visible = locked;
    }

    protected void gvVenues_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "EditVenue" && e.CommandName != "ToggleStatus" && e.CommandName != "SendLink" &&
            e.CommandName != "DownloadPdf" && e.CommandName != "SubmitFinal")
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

        if (e.CommandName == "SubmitFinal")
        {
            string submitMsg;
            bool submitOk = SubmitVenueFinal(venueId, out submitMsg);
            BindVenues();
            phVenuePanel.Visible = true;
            ShowRowMessage(submitMsg, submitOk);
            return;
        }

        if (e.CommandName == "SendLink")
        {
            int sendActive, sendFin;
            GetVenueState(venueId, out sendActive, out sendFin);
            if (sendActive != 1 || sendFin >= 2)
            {
                BindVenues();
                phVenuePanel.Visible = true;
                ShowRowMessage("The consent link cannot be sent for an inactive or already submitted venue.", false);
                return;
            }
            SendConsentLinkToEsAndRc(venueId);
            BindVenues();                 // re-bind so RowDataBound sees the new OTP_GeneratedOn
            phVenuePanel.Visible = true;  // keep the venue panel open after the postback
            return;
        }

        if (e.CommandName == "EditVenue")
        {
            int editActive, editFin;
            GetVenueState(venueId, out editActive, out editFin);
            if (editActive != 1 || editFin >= 2)
            {
                BindVenues();
                phVenuePanel.Visible = true;
                ShowRowMessage("An inactive or already submitted venue cannot be edited.", false);
                return;
            }
            int loadedStateId = 0;
            int loadedDistrictId = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql =
                    @"SELECT es_name, es_phone, es_mail, venue_name, district_name, state_id, Tent_Capacity,
                             district_id, venue_code, exam_centre_type_id, exam_centre_for_id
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
        else if (e.CommandName == "ToggleStatus")
        {
            string toggleMsg;
            bool toggleOk = ToggleVenueStatus(venueId, out toggleMsg);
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
        SetVenueCodeTextBox(lblPrevCityCode.Text.Trim());
        BindVenues();
        phPrevCentresPanel.Visible = false;
        phVenuePanel.Visible = true;
    }

    protected void btnSaveVenue_Click(object sender, EventArgs e)
    {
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

        loginUserNo = 43746; // UAT: Convert.ToInt32(Session["UserID"]);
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
                 exam_month, exam_year, RC_IsActive, created_by, Exam_Centre_ID, Rc_ID, City)
                VALUES
                (
                    (SELECT ISNULL(MAX(venue_id), 0) + 1 FROM Exam_Venues WITH (UPDLOCK, HOLDLOCK)),
                    @pref_id, @es_name, @es_phone, @es_mail, @centre_name, @district_name, @district_id, @state_id,
                    @capacity, @venue_code, @exam_centre_type_id, @exam_centre_for_id,
                    @exam_month, @exam_year, 1, @created_by, @exam_centre_id, @regional_center_id, @city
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
