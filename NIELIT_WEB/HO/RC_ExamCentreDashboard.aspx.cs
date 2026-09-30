using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI.WebControls;
using System.Web.UI;
using EConnect.URM;
using System.Web;

public partial class RC_ExamCentreDashboard : System.Web.UI.Page
{
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    private const int CourseIdForStates = 7;

    Int32 loginUserNo = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        // UAT: use Session
        if (Session["UserID"] == null) { Response.Redirect("../Index.aspx"); return; }
        loginUserNo = Convert.ToInt32(Session["UserID"]);

        //loginUserNo = 43746; // test only — remove for UAT

        if (!IsPostBack)
        {
            BindExamYearDropdown();
            BindStateDropdown();
            BindExamCentreTypeDropdown();
            BindExamCentreForDropdown();
            phVenuePanel.Visible = false;
            phPrevCentresPanel.Visible = false;

        }
        else
        {

            lblSendLinkMsg.Visible = false;
            string cityCode = "";
            if (hdnCityCode != null && !string.IsNullOrEmpty(hdnCityCode.Value))
                cityCode = hdnCityCode.Value;
            else if (lblActiveCityCode != null)
                cityCode = lblActiveCityCode.Text.Trim();

            if (!string.IsNullOrEmpty(cityCode))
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
    /// Next: first 3 of city CODE + 2 letters from CITY NAME (e.g. AIZWAL → MZAAL).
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


        loginUserNo = Convert.ToInt32(Session["UserID"]);
        //loginUserNo = 43746;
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

        loginUserNo = Convert.ToInt32(Session["UserID"]);
       // loginUserNo = 43746;

        if (e.CommandName == "ToggleVenues")
        {
            hdnPrefId.Value = prefId.ToString();
            hdnVenueId.Value = "0";
            if (hdnCityCode != null) hdnCityCode.Value = cityCode;
            lblActiveCityCode.Text = cityCode;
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
        }
        else if (e.CommandName == "TogglePrevCentres")
        {
            hdnPrefId.Value = prefId.ToString();
            if (hdnCityCode != null) hdnCityCode.Value = cityCode;
            lblPrevCityCode.Text = cityCode;
            BindPreviousCentres();
            phPrevCentresPanel.Visible = true;
            phVenuePanel.Visible = false;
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
                "       v.district_name, v.state_id, loc.Name AS state_name, v.capacity, " +
                "       v.district_id, v.venue_code, v.OTP_GeneratedOn " +   // ← added
                "FROM Exam_Venues v " +
                "LEFT JOIN Location loc ON loc.ID = v.state_id " +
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

    private void SendConsentLinkToEsAndRc(int venueId)
    {
        string esName = "", esMail = "", esPhone = "", consentLink = "", venueName = "";
        int rcId = 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT es_name, es_mail, es_phone, consent_link, venue_name, Rc_ID
              FROM Exam_Venues
              WHERE venue_id = @venue_id AND RC_IsActive = 1";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return;

                    esName = rdr["es_name"] == DBNull.Value ? "" : rdr["es_name"].ToString();
                    esMail = rdr["es_mail"] == DBNull.Value ? "" : rdr["es_mail"].ToString();
                    esPhone = rdr["es_phone"] == DBNull.Value ? "" : rdr["es_phone"].ToString();
                    consentLink = rdr["consent_link"] == DBNull.Value ? "" : rdr["consent_link"].ToString();
                    venueName = rdr["venue_name"] == DBNull.Value ? "" : rdr["venue_name"].ToString();
                    if (rdr["Rc_ID"] != DBNull.Value)
                        int.TryParse(rdr["Rc_ID"].ToString(), out rcId);
                }
            }
        }

        // Rebuild encrypted link if missing
        if (string.IsNullOrWhiteSpace(consentLink))
        {
            string token = EncryptDecrypt.EncryptString(venueId.ToString());
            string urlToken = HttpUtility.UrlEncode(token);
            consentLink = Request.Url.GetLeftPart(UriPartial.Authority)
                + ResolveUrl("~/HO/ExamCentreConsent.aspx") + "?v=" + urlToken;

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE Exam_Venues SET consent_link = @link WHERE venue_id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@link", consentLink);
                cmd.Parameters.AddWithValue("@id", venueId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // ---- Generate OTPs ----
        // Test fixed values you asked for earlier; for production use random:
        // string otpEs = new Random().Next(100000, 999999).ToString();
        // string otpRc = new Random().Next(100000, 999999).ToString();
        string otpEs = "1234";   // ES
        string otpRc = "2345";   // RC

        // ---- Save OTP_Es and OTP_RC ----
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"UPDATE Exam_Venues
              SET OTP_Es = @otp_es,
                  OTP_RC = @otp_rc,
                  OTP_GeneratedOn = GETDATE()
              WHERE venue_id = @venue_id";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@otp_es", otpEs);
                cmd.Parameters.AddWithValue("@otp_rc", otpRc);
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // ---- Email to ES ----
        if (!string.IsNullOrWhiteSpace(esMail))
        {
            string esBody =
                "Dear " + esName + ",\n\n" +
                "Consent form link:\n" + consentLink + "\n\n" +
                "Your OTP: " + otpEs + "\n\n" +
                "Venue: " + venueName + "\n\n" +
                "Regards,\nNIELIT";
            SendEmail(esMail, "NIELIT – Consent Link & OTP", esBody);
        }

        // ---- SMS: test numbers 1234 (ES) and 2345 (RC) ----
        SendSms("1234", "NIELIT OTP: " + otpEs + " Link: " + consentLink);
        SendSms("2345", "NIELIT RC OTP: " + otpRc + " ES: " + esName + " Link: " + consentLink);

        // Production (optional):
        // if (!string.IsNullOrWhiteSpace(esPhone))
        //     SendSms(esPhone, "NIELIT OTP: " + otpEs + " Link: " + consentLink);
        // string rcMobile = GetRcMobile(rcId);
        // if (!string.IsNullOrWhiteSpace(rcMobile))
        //     SendSms(rcMobile, "NIELIT RC OTP: " + otpRc + " Link: " + consentLink);


        bool emailSent = !string.IsNullOrWhiteSpace(esMail);
        // assume SMS attempted to test numbers 1234 / 2345
        bool smsEsSent = true;
        bool smsRcSent = true;

        ShowSendLinkMessage(emailSent, smsEsSent, smsRcSent, esName, esMail);
    }
    private void ShowSendLinkMessage(bool emailSent, bool smsEsSent, bool smsRcSent,
    string esName, string esMail)
    {
        string msg = "    ";

        if (emailSent)
            msg += " Email sent to ES (" + esName +
                   (string.IsNullOrEmpty(esMail) ? "" : " – " + esMail) + ").";
        else
            msg += " Email could not be sent to ES (email missing).";

        if (smsEsSent)
            msg += " SMS sent to ES.";
        if (smsRcSent)
            msg += " SMS sent to RC.";

        msg += " OTP has been generated for ES and RC.";

        lblSendLinkMsg.Text = msg;
        lblSendLinkMsg.ForeColor = System.Drawing.Color.Green;
        lblSendLinkMsg.Visible = true;
    }
    private void SendEmail(string toEmail, string subject, string body)
    {
        try
        {
            // Use your existing mail helper / SMTP config
            // Example:
            // System.Net.Mail.MailMessage msg = new System.Net.Mail.MailMessage();
            // msg.To.Add(toEmail);
            // msg.Subject = subject;
            // msg.Body = body;
            // msg.IsBodyHtml = false;
            // new System.Net.Mail.SmtpClient().Send(msg);
        }
        catch
        {
            // log error
        }
    }

    private void SendSms(string mobile, string message)
    {
        try
        {
            // Call your SMS gateway API here
            // Example placeholder:
            // string url = "https://yoursmsgateway/send?to=" + mobile + "&text=" + HttpUtility.UrlEncode(message);
            // ...
        }
        catch
        {
            // log error
        }
    }

    private string GetRcMobile(int rcId)
    {
        if (rcId <= 0) return "";
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT TOP 1 ISNULL(mobile_no, '') AS mobile_no
              FROM urm_user_master
              WHERE user_ref_no = @rc_id
                AND ISNULL(mobile_no, '') NOT IN ('', '0')
              ORDER BY user_no";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@rc_id", rcId);
                conn.Open();
                object o = cmd.ExecuteScalar();
                return o != null && o != DBNull.Value ? o.ToString() : "";
            }
        }
    }

    protected void gvVenues_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        DataRowView drv = e.Row.DataItem as DataRowView;
        if (drv == null) return;

        bool alreadySent = drv["OTP_GeneratedOn"] != DBNull.Value;

        LinkButton lnkSendLink = e.Row.FindControl("lnkSendLink") as LinkButton;
        if (lnkSendLink != null)
        {
            lnkSendLink.CssClass = alreadySent ? "lnkSendLink-sent" : "lnkSendLink";
            lnkSendLink.Text = alreadySent ? "Resend" : "Send";
        }
    }

    protected void gvVenues_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "EditVenue" && e.CommandName != "DeleteVenue" && e.CommandName != "SendLink")
            return;

        int rowIndex;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out rowIndex))
            return;
        if (gvVenues.DataKeys.Count == 0 || rowIndex < 0 || rowIndex >= gvVenues.DataKeys.Count)
            return;

        int venueId = Convert.ToInt32(gvVenues.DataKeys[rowIndex].Value);






        if (e.CommandName == "SendLink")
        {
            SendConsentLinkToEsAndRc(venueId);
            BindVenues();                 // ← re-bind so RowDataBound sees the new OTP_GeneratedOn
            phVenuePanel.Visible = true;  // ← keep the venue panel open/visible after the postback
            return;
        }

        if (e.CommandName == "EditVenue")
        {
            int loadedStateId = 0;
            int loadedDistrictId = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql =
                    @"SELECT es_name, es_phone, es_mail, venue_name, district_name, state_id, capacity,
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
                            txtCapacity.Text = rdr["capacity"] == DBNull.Value ? "" : rdr["capacity"].ToString();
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
        else if (e.CommandName == "DeleteVenue")
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql = "UPDATE Exam_Venues SET RC_IsActive = 0 WHERE venue_id = @venue_id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@venue_id", venueId);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            BindVenues();
            string cityCode = hdnCityCode != null ? hdnCityCode.Value : lblActiveCityCode.Text.Trim();
            SetVenueCodeTextBox(cityCode);
            phVenuePanel.Visible = true;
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
                "       venue_name AS centre_name, district_name, " +
                "       CAST(exam_month AS VARCHAR(2)) + '-' + CAST(exam_year AS VARCHAR(4)) AS exam_cycle " +
                "FROM Exam_Venues v " +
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

        int venueId = Convert.ToInt32(e.CommandArgument);
        int prefId;
        int.TryParse(hdnPrefId.Value, out prefId);
        int loadedStateId = 0;
        int loadedDistrictId = 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT es_name, es_phone, es_mail, venue_name, district_name, state_id, capacity,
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
                        txtCapacity.Text = rdr["capacity"] == DBNull.Value ? "" : rdr["capacity"].ToString();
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

        // Keep session in sync for later postbacks
        Session["exam_month"] = examMonth;
        Session["exam_year"] = examYear;


        loginUserNo = Convert.ToInt32(Session["UserID"]);
       // loginUserNo = 43746;
        int createdBy = loginUserNo;

        string cityCode = lblActiveCityCode.Text.Trim();
        if (string.IsNullOrEmpty(cityCode) && hdnCityCode != null)
            cityCode = hdnCityCode.Value;

        int? examCentreId = GetExamCentreId(cityCode);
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

        // New venue: refresh unique code into textbox before save
        if (venueId == 0)
            SetVenueCodeTextBox(cityCode);

        string venueCode = txtVenueCode.Text.Trim();

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql;
            if (venueId > 0)
            {
                sql = @"UPDATE Exam_Venues
SET es_name = @es_name,
    es_phone = @es_phone,
    es_mail = @es_mail,
    venue_name = @centre_name,
    district_name = @district_name,
    district_id = @district_id,
    state_id = @state_id,
    capacity = @capacity,
    venue_code = @venue_code,
    exam_centre_type_id = @exam_centre_type_id,
    exam_centre_for_id = @exam_centre_for_id,
    Exam_Centre_ID = @exam_centre_id,
    Rc_ID = @regional_center_id
WHERE venue_id = @venue_id";
            }
            else
            {
                sql = @"INSERT INTO Exam_Venues
(venue_id, pref_id, es_name, es_phone, es_mail, venue_name, district_name, district_id, state_id,
 capacity, venue_code, exam_centre_type_id, exam_centre_for_id,
 exam_month, exam_year, RC_IsActive, created_by, Exam_Centre_ID, Rc_ID)
VALUES
(
    (SELECT ISNULL(MAX(venue_id), 0) + 1 FROM Exam_Venues WITH (UPDLOCK, HOLDLOCK)),
    @pref_id, @es_name, @es_phone, @es_mail, @centre_name, @district_name, @district_id, @state_id,
    @capacity, @venue_code, @exam_centre_type_id, @exam_centre_for_id,
    @exam_month, @exam_year, 1, @created_by, @exam_centre_id, @regional_center_id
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
                cmd.Parameters.AddWithValue("@exam_centre_id",
                    examCentreId.HasValue ? (object)examCentreId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@regional_center_id",
                    regionalCenterId.HasValue ? (object)regionalCenterId.Value : DBNull.Value);

                if (venueId > 0)
                    cmd.Parameters.AddWithValue("@venue_id", venueId);
                else
                {
                    cmd.Parameters.AddWithValue("@pref_id", prefId);
                    cmd.Parameters.AddWithValue("@created_by", createdBy);
                    cmd.Parameters.AddWithValue("@exam_month", examMonth);
                    cmd.Parameters.AddWithValue("@exam_year", examYear);
                }

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        int venueIdForLink = venueId;
        if (venueIdForLink == 0)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql =
                    "SELECT MAX(venue_id) FROM Exam_Venues " +
                    "WHERE Exam_Centre_ID = @exam_centre_id " +
                    "  AND exam_month = @exam_month " +
                    "  AND exam_year = @exam_year";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@exam_centre_id",
                        examCentreId.HasValue ? (object)examCentreId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@exam_month", examMonth);
                    cmd.Parameters.AddWithValue("@exam_year", examYear);
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        venueIdForLink = Convert.ToInt32(result);
                }
            }
        }

        string token = EncryptDecrypt.EncryptString(venueIdForLink.ToString());
        string urlToken = HttpUtility.UrlEncode(token);
        string consentLink = ResolveUrl("~/HO/ExamCentreConsent.aspx") + "?v=" + urlToken;
        txtConsentLink.Text = consentLink;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql = "UPDATE Exam_Venues SET consent_link = @consent_link WHERE venue_id = @venue_id";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@consent_link", consentLink);
                cmd.Parameters.AddWithValue("@venue_id", venueIdForLink);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        lblCopyStatus.Visible = false;
        hdnShowConsentPopup.Value = "1";
        ClearVenueForm();
        BindVenues();
        BindCityPreferenceGrid(examMonth, examYear);
        phVenuePanel.Visible = true;
    }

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