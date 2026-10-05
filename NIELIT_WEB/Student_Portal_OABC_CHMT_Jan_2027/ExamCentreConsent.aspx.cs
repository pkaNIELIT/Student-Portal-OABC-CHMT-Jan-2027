using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using EConnect.NIELIT;
using EConnect.URM;

public partial class ExamCentreConsent : System.Web.UI.Page
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    // DLT template ID of the login OTP message. The SMS text sent with this ID MUST be the
    // registered OTP wording (see BuildOtpSmsText). Any other text is rejected by the gateway.
    private const string OtpSmsTemplateId = "1007885424031416341";

    // Collects the real error text from SendOtpEmail / SendOtpSms / OTP log methods.
    private string _sendErr = "";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            int venueId = 0;
            string token = Request.QueryString["v"];
            if (string.IsNullOrEmpty(token))
                token = Request.QueryString["venue_id"];

            if (!string.IsNullOrEmpty(token))
            {
                if (!int.TryParse(token, out venueId))
                {
                    string plain = EncryptDecrypt.DecryptString(token);
                    int.TryParse(plain, out venueId);
                }
            }

            if (venueId > 0)
            {
                hdnVenueId.Value = venueId.ToString();
                LoadVenueAndRcContact(venueId);
            }
            else
            {
                hdnVenueId.Value = "0";
                lblVerifyMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
                pnlVerify.Visible = false;
            }
        }

        if (hdnOtpSent.Value == "1")
        {
            pnlSendOtp.Visible = false;
            pnlOtpEntry.Visible = true;
        }
        else
        {
            pnlSendOtp.Visible = true;
            pnlOtpEntry.Visible = false;
        }
    }

    #region Load venue + RC note

    private void LoadVenueAndRcContact(int venueId)
    {
        string esName = "", esMail = "", esPhone = "";
        int rcId = 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT es_name, es_mail, es_phone, Rc_ID
                  FROM Exam_Venues
                  WHERE venue_id = @venue_id AND RC_IsActive = 1";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read())
                    {
                        lblVerifyMessage.Text = "Venue not found or inactive.";
                        pnlVerify.Visible = false;
                        return;
                    }
                    esName = rdr["es_name"] == DBNull.Value ? "" : rdr["es_name"].ToString().Trim();
                    esMail = rdr["es_mail"] == DBNull.Value ? "" : rdr["es_mail"].ToString().Trim();
                    esPhone = rdr["es_phone"] == DBNull.Value ? "" : rdr["es_phone"].ToString().Trim();
                    if (rdr["Rc_ID"] != DBNull.Value)
                        int.TryParse(rdr["Rc_ID"].ToString(), out rcId);
                }
            }
        }

        // Prefilled verify fields — read-only
        txtVerifyName.Text = esName;
        txtVerifyEmail.Text = esMail;
        txtVerifyMobile.Text = esPhone;
        txtVerifyName.ReadOnly = true;
        txtVerifyEmail.ReadOnly = true;
        txtVerifyMobile.ReadOnly = true;

        // OTP must stay editable
        if (txtOtp != null)
        {
            txtOtp.ReadOnly = false;
            txtOtp.Enabled = true;
        }
        //if (btnSendOtpEmail != null) btnSendOtpEmail.Enabled = true;
        //if (btnSendOtpMobile != null) btnSendOtpMobile.Enabled = true;

        string rcName = "Regional Centre";
        string personName = "";
        string personMobile = "";

        if (rcId > 0)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sqlRc = "SELECT Name FROM Regional_Center WHERE ID = @rc_id";
                using (SqlCommand cmd = new SqlCommand(sqlRc, conn))
                {
                    cmd.Parameters.AddWithValue("@rc_id", rcId);
                    conn.Open();
                    object o = cmd.ExecuteScalar();
                    if (o != null && o != DBNull.Value && !string.IsNullOrWhiteSpace(o.ToString()))
                        rcName = o.ToString().Trim();
                }
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sqlUser =
                    @"SELECT TOP 1
                           ISNULL(USER_NAME, '') AS user_name,
                           ISNULL(mobile_no, '') AS mobile_no,
                           ISNULL(email_id, '') AS email_id
                      FROM urm_user_master
                      WHERE user_ref_no = @rc_id
                      ORDER BY user_no";
                using (SqlCommand cmd = new SqlCommand(sqlUser, conn))
                {
                    cmd.Parameters.AddWithValue("@rc_id", rcId);
                    conn.Open();
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            personName = rdr["user_name"].ToString().Trim();
                            personMobile = rdr["mobile_no"].ToString().Trim();
                            if (personMobile == "0" || personMobile == "00" || string.IsNullOrWhiteSpace(personMobile))
                                personMobile = "";
                        }
                    }
                }
            }
        }

        if (lblCorrectionNote != null)
        {
            lblCorrectionNote.Text =
                "If any correction is required in the below details, please contact NIELIT " + rcName +
                (string.IsNullOrEmpty(personName) ? "" : " and person " + personName) +
                (string.IsNullOrEmpty(personMobile) ? "" : " and mobile " + personMobile) +
                ".";
        }

        ViewState["EsEmail"] = esMail;
        ViewState["EsMobile"] = esPhone;
        ViewState["RcName"] = rcName;
    }

    #endregion

    #region OTP send (optional buttons)

    protected void btnSendOtpEmail_Click(object sender, EventArgs e)
    {
        // OTP already sent from RC "Send Link"; this can resend reminder only
        lblVerifyMessage.ForeColor = System.Drawing.Color.Green;
        lblVerifyMessage.Text = "Please use the OTP sent to your email/SMS by the Regional Centre.";
        if (txtOtp != null) { txtOtp.Enabled = true; txtOtp.ReadOnly = false; txtOtp.Focus(); }
    }

    protected void btnSendOtpMobile_Click(object sender, EventArgs e)
    {
        lblVerifyMessage.ForeColor = System.Drawing.Color.Green;
        lblVerifyMessage.Text = "Please use the OTP sent to your mobile by the Regional Centre.";
        if (txtOtp != null) { txtOtp.Enabled = true; txtOtp.ReadOnly = false; txtOtp.Focus(); }
    }

    /// <summary>
    /// Checks the entered OTP against the LATEST row of Exam_Venue_OTP_Log for this venue
    /// (OTP_ES = ES OTP, OTP_RC = RC OTP). OTPs are stored ONLY in that table.
    /// Returns "ES" or "RC" for the person whose OTP matched, or "" if invalid / expired.
    /// logId = the Log_ID row that matched (0 if none).
    /// </summary>
    private string ValidateOtpAgainstDb(int venueId, string enteredOtp, out int logId)
    {
        logId = 0;
        if (string.IsNullOrWhiteSpace(enteredOtp))
            return "";

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT TOP 1 l.Log_ID, l.OTP_ES, l.OTP_RC, l.OTP_Generated_On
                  FROM Exam_Venue_OTP_Log l
                  INNER JOIN Exam_Venues v ON v.Venue_ID = l.Venue_ID AND v.RC_IsActive = 1
                  WHERE l.Venue_ID = @venue_id
                  ORDER BY l.Log_ID DESC";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return "";

                    int thisLog = Convert.ToInt32(rdr["Log_ID"]);
                    string dbOtpEs = rdr["OTP_ES"] == DBNull.Value ? "" : rdr["OTP_ES"].ToString().Trim();
                    string dbOtpRc = rdr["OTP_RC"] == DBNull.Value ? "" : rdr["OTP_RC"].ToString().Trim();
                    DateTime? genOn = rdr["OTP_Generated_On"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(rdr["OTP_Generated_On"]);

                    if (genOn.HasValue && DateTime.Now.Subtract(genOn.Value).TotalMinutes > 600)
                        return "";

                    string entered = enteredOtp.Trim();
                    if (dbOtpEs != "" && string.Equals(entered, dbOtpEs, StringComparison.Ordinal)) { logId = thisLog; return "ES"; }
                    if (dbOtpRc != "" && string.Equals(entered, dbOtpRc, StringComparison.Ordinal)) { logId = thisLog; return "RC"; }
                    return "";
                }
            }
        }
    }


    protected void btnSendOtp_Click(object sender, EventArgs e)
    {
        lblVerifyMessage.Text = "";
        int venueId;
        if (!int.TryParse(hdnVenueId.Value, out venueId) || venueId <= 0)
        {
            lblVerifyMessage.ForeColor = System.Drawing.Color.Red;
            lblVerifyMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
            return;
        }
        GenerateAndSendOtp(venueId, isResend: false);
    }

    protected void btnResendOtp_Click(object sender, EventArgs e)
    {
        lblVerifyMessage.Text = "";
        int venueId;
        if (!int.TryParse(hdnVenueId.Value, out venueId) || venueId <= 0)
        {
            lblVerifyMessage.ForeColor = System.Drawing.Color.Red;
            lblVerifyMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
            return;
        }
        GenerateAndSendOtp(venueId, isResend: true);
    }

    private void GenerateAndSendOtp(int venueId, bool isResend)
    {
        _sendErr = "";
        string esName = "", esMail = "", esMobile = "";

        // ---- Two DIFFERENT OTPs: one for ES, one for RC ----
        // Each OTP is sent on BOTH email and SMS (same OTP on both channels for that person).
        string otpEs = GenerateOtp();
        string otpRc = GenerateOtp();
        while (otpRc == otpEs) otpRc = GenerateOtp();

        // ---- Read venue row: ES id, RC id, venue name, consent link, exam cycle ----
        int esRowId = 0, rcId = 0, examMonth = 0, examYear = 0;
        string venueName = "", consentLink = "";
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT ID, Rc_ID, venue_name, Consent_Link, Exam_Month, Exam_Year,
                     es_name, es_mail, es_phone
              FROM Exam_Venues WHERE venue_id = @venue_id AND RC_IsActive = 1", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", venueId);
            conn.Open();
            using (SqlDataReader rdr = cmd.ExecuteReader())
            {
                if (rdr.Read())
                {
                    if (rdr["ID"] != DBNull.Value) int.TryParse(rdr["ID"].ToString(), out esRowId);
                    if (rdr["Rc_ID"] != DBNull.Value) int.TryParse(rdr["Rc_ID"].ToString(), out rcId);
                    if (rdr["Exam_Month"] != DBNull.Value) int.TryParse(rdr["Exam_Month"].ToString(), out examMonth);
                    if (rdr["Exam_Year"] != DBNull.Value) int.TryParse(rdr["Exam_Year"].ToString(), out examYear);
                    venueName = rdr["venue_name"] == DBNull.Value ? "" : rdr["venue_name"].ToString().Trim();
                    consentLink = rdr["Consent_Link"] == DBNull.Value ? "" : rdr["Consent_Link"].ToString().Trim();
                    esName = rdr["es_name"] == DBNull.Value ? "" : rdr["es_name"].ToString().Trim();
                    esMail = rdr["es_mail"] == DBNull.Value ? "" : rdr["es_mail"].ToString().Trim();
                    esMobile = rdr["es_phone"] == DBNull.Value ? "" : rdr["es_phone"].ToString().Trim();
                }
            }
        }
        if (consentLink != "" && !consentLink.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            consentLink = Request.Url.GetLeftPart(UriPartial.Authority) + consentLink;

        // ---- RC details from URM_USER_MASTER (USER_TYPE = 5, USER_REF_NO = Rc_ID) ----
        string rcName, rcMobile, rcMail;
        int rcUserNo;
        bool rcFound = GetRcContact(rcId, out rcUserNo, out rcName, out rcMobile, out rcMail);

        // ---- Save the OTPs ONLY in Exam_Venue_OTP_Log (this row is also the tracking row) ----
        int logId = InsertOtpLog(venueId, consentLink, examMonth, examYear,
            esRowId, esName, esMail, esMobile,
            rcId, rcFound ? rcUserNo : 0, rcName, rcMail, rcMobile,
            otpEs, otpRc, isResend);

        // No log row = no stored OTP = nobody could verify. Do not send anything in that case.
        if (logId <= 0)
        {
            System.Diagnostics.Trace.TraceError("Exam_Venue_OTP_Log insert failed:" + _sendErr);
            lblVerifyMessage.ForeColor = System.Drawing.Color.Red;
            lblVerifyMessage.Text = "Could not generate the OTP. Please try again, or contact your Regional Centre.";
            return;
        }

        // Reference number printed in the SMS (Exam_Venue_OTP_Log.Log_ID)
        long otpRef = logId;

        // ---- ES: email + SMS with the ES OTP (to the ES's own email and mobile) ----
        bool esEmailSent = false;
        if (!string.IsNullOrWhiteSpace(esMail))
        {
            string body = "Dear " + esName + ",<br/><br/>" +
                          "Your OTP for the Exam Centre Consent form is: <b>" + otpEs + "</b><br/><br/>" +
                          "Regards,<br/>NIELIT";
            esEmailSent = SendOtpEmail(esMail, "NIELIT - Consent Form OTP", body);
        }
        else
        {
            _sendErr += " [ES email is empty]";
        }

        bool esSmsSent = false;
        if (!string.IsNullOrWhiteSpace(esMobile))
            esSmsSent = SendOtpSms(esMobile, BuildOtpSmsText(esName, otpEs, otpRef));
        else
            _sendErr += " [ES mobile is empty]";

        // ---- RC: email + SMS with the RC OTP (different from the ES OTP, to the RC's own contact) ----
        bool rcEmailSent = false, rcSmsSent = false;
        if (rcFound)
        {
            if (!string.IsNullOrWhiteSpace(rcMail))
            {
                string rcBody = "Dear " + rcName + ",<br/><br/>" +
                                "Your OTP for the Exam Centre Consent form (Venue: " + venueName +
                                ", ES: " + esName + ") is: <b>" + otpRc + "</b><br/><br/>" +
                                "Regards,<br/>NIELIT";
                rcEmailSent = SendOtpEmail(rcMail, "NIELIT - Consent Form OTP (RC)", rcBody);
            }
            else
            {
                _sendErr += " [RC email is empty]";
            }

            if (!string.IsNullOrWhiteSpace(rcMobile))
                rcSmsSent = SendOtpSms(rcMobile, BuildOtpSmsText(rcName, otpRc, otpRef));
            else
                _sendErr += " [RC mobile is empty]";
        }
        else
        {
            _sendErr += " [RC user not found for this venue]";
        }

        UpdateOtpLogDelivery(logId, esEmailSent, esSmsSent, rcEmailSent, rcSmsSent);

        hdnOtpSent.Value = "1";
        pnlSendOtp.Visible = false;
        pnlOtpEntry.Visible = true;
        txtOtp.Text = "";

        lblVerifyMessage.ForeColor = System.Drawing.Color.Green;
        if (!esEmailSent && !esSmsSent)
        {
            lblVerifyMessage.ForeColor = System.Drawing.Color.Red;
            lblVerifyMessage.Text = "Could not send OTP to email or mobile. Please contact your Regional Centre.";
        }
        else
        {
            string via = esEmailSent && esSmsSent ? "email and mobile" : esEmailSent ? "email" : "mobile";
            lblVerifyMessage.Text = (isResend ? "OTP resent to your " : "OTP sent to your ") + via + ".";
        }
    }

    // 6-digit random OTP (100000 - 999999), cryptographically random.
    // (new Random() is not used: two calls in the same millisecond would give the SAME number.)
    private string GenerateOtp()
    {
        byte[] b = new byte[4];
        using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
            rng.GetBytes(b);
        uint v = BitConverter.ToUInt32(b, 0);
        return (100000 + (v % 900000)).ToString();
    }

    private const int UserTypeRC = 5; // URM_USER_MASTER.USER_TYPE = 5 means RC user

    /// <summary>
    /// RC user_no, name, email and mobile from URM_USER_MASTER where USER_TYPE = 5 and USER_REF_NO = rcId.
    /// If several RC users exist, one having both email and mobile is preferred (then lowest USER_NO).
    /// </summary>
    private bool GetRcContact(int rcId, out int rcUserNo, out string rcName, out string rcMobile, out string rcMail)
    {
        rcUserNo = 0; rcName = ""; rcMobile = ""; rcMail = "";
        if (rcId <= 0) return false;

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT TOP 1 USER_NO, USER_NAME, EMAIL_ID, Mobile_no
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

                    if (rdr["USER_NO"] != DBNull.Value) int.TryParse(rdr["USER_NO"].ToString(), out rcUserNo);
                    rcName = rdr["USER_NAME"] == DBNull.Value ? "" : rdr["USER_NAME"].ToString().Trim();
                    rcMail = rdr["EMAIL_ID"] == DBNull.Value ? "" : rdr["EMAIL_ID"].ToString().Trim();
                    rcMobile = rdr["Mobile_no"] == DBNull.Value ? "" : rdr["Mobile_no"].ToString().Trim();
                    if (rcMobile == "0") rcMobile = "";
                    return true;
                }
            }
        }
    }

    #region OTP tracking (Exam_Venue_OTP_Log)

    // Text value cut to the column length (so a long value can never make the INSERT fail)
    private static object DbVal(string v, int max)
    {
        if (string.IsNullOrWhiteSpace(v)) return DBNull.Value;
        v = v.Trim();
        return v.Length > max ? v.Substring(0, max) : v;
    }

    private static object DbVal(int v)
    {
        return v > 0 ? (object)v : DBNull.Value;
    }

    /// <summary>One row per Send/Resend OTP click. Returns Log_ID (0 if logging failed).</summary>
    private int InsertOtpLog(int venueId, string consentLink, int examMonth, int examYear,
        int esId, string esName, string esMail, string esMobile,
        int rcId, int rcUserNo, string rcName, string rcMail, string rcMobile,
        string otpEs, string otpRc, bool isResend)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"INSERT INTO Exam_Venue_OTP_Log
                  (Venue_ID, Consent_Link, Exam_Month, Exam_Year,
                   ES_ID, ES_Name, ES_Email, ES_Mobile,
                   RC_ID, RC_User_No, RC_Name, RC_Email, RC_Mobile,
                   OTP_ES, OTP_RC, OTP_Generated_On, Is_Resend)
                  VALUES
                  (@venue_id, @link, @m, @y,
                   @es_id, @es_name, @es_mail, @es_mobile,
                   @rc_id, @rc_user, @rc_name, @rc_mail, @rc_mobile,
                   @otp_es, @otp_rc, GETDATE(), @resend);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                cmd.Parameters.AddWithValue("@link", DbVal(consentLink, 500));
                cmd.Parameters.AddWithValue("@m", DbVal(examMonth));
                cmd.Parameters.AddWithValue("@y", DbVal(examYear));
                cmd.Parameters.AddWithValue("@es_id", DbVal(esId));
                cmd.Parameters.AddWithValue("@es_name", DbVal(esName, 200));
                cmd.Parameters.AddWithValue("@es_mail", DbVal(esMail, 200));
                cmd.Parameters.AddWithValue("@es_mobile", DbVal(esMobile, 20));
                cmd.Parameters.AddWithValue("@rc_id", DbVal(rcId));
                cmd.Parameters.AddWithValue("@rc_user", DbVal(rcUserNo));
                cmd.Parameters.AddWithValue("@rc_name", DbVal(rcName, 200));
                cmd.Parameters.AddWithValue("@rc_mail", DbVal(rcMail, 200));
                cmd.Parameters.AddWithValue("@rc_mobile", DbVal(rcMobile, 20));
                cmd.Parameters.AddWithValue("@otp_es", int.Parse(otpEs));
                cmd.Parameters.AddWithValue("@otp_rc", int.Parse(otpRc));
                cmd.Parameters.AddWithValue("@resend", isResend);
                conn.Open();
                object o = cmd.ExecuteScalar();
                return o != null && o != DBNull.Value ? Convert.ToInt32(o) : 0;
            }
        }
        catch (Exception ex)
        {
            // tracking must never block the OTP flow, but show WHY it failed
            _sendErr += " [OTP log insert failed: " + ex.Message + "]";
            return 0;
        }
    }

    private void UpdateOtpLogDelivery(int logId, bool esEmail, bool esSms, bool rcEmail, bool rcSms)
    {
        if (logId <= 0) return;
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"UPDATE Exam_Venue_OTP_Log
                  SET ES_Email_Sent = @a, ES_SMS_Sent = @b, RC_Email_Sent = @c, RC_SMS_Sent = @d
                  WHERE Log_ID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@a", esEmail);
                cmd.Parameters.AddWithValue("@b", esSms);
                cmd.Parameters.AddWithValue("@c", rcEmail);
                cmd.Parameters.AddWithValue("@d", rcSms);
                cmd.Parameters.AddWithValue("@id", logId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            _sendErr += " [OTP log delivery update failed: " + ex.Message + "]";
        }
    }

    /// <summary>
    /// Called when a valid OTP was entered. by = "ES" or "RC". Updates that exact log row
    /// and remembers Log_ID / who in Session (the Acceptance page uses them).
    /// </summary>
    private void RecordOtpVerification(int logId, string by)
    {
        Session["OtpLogId"] = logId;
        Session["OtpVerifiedBy"] = by;
        if (logId <= 0) return;
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"IF @by = 'ES'
                      UPDATE Exam_Venue_OTP_Log
                      SET ES_Verify_Count = ES_Verify_Count + 1,
                          ES_Verified_On  = ISNULL(ES_Verified_On, GETDATE()),
                          Last_Verified_By = 'ES', Last_Verified_On = GETDATE()
                      WHERE Log_ID = @log;
                  ELSE
                      UPDATE Exam_Venue_OTP_Log
                      SET RC_Verify_Count = RC_Verify_Count + 1,
                          RC_Verified_On  = ISNULL(RC_Verified_On, GETDATE()),
                          Last_Verified_By = 'RC', Last_Verified_On = GETDATE()
                      WHERE Log_ID = @log;", conn))
            {
                cmd.Parameters.AddWithValue("@by", by);
                cmd.Parameters.AddWithValue("@log", logId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    #endregion

    private bool SendOtpEmail(string toEmail, string subject, string body)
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

    /// <summary>
    /// Must match the text registered on DLT for OtpSmsTemplateId, character for character.
    /// (\\ in C# source = ONE backslash in the SMS, exactly as in the login page.)
    /// </summary>
    private string BuildOtpSmsText(string name, string otp, long otpRef)
    {
        if (string.IsNullOrWhiteSpace(name)) name = "User";
        return "Dear " + name.Trim() + ", " + otp +
               " is One Time Password for login in https:\\student.nielit.gov.in. OTP Reference Number: " + otpRef;
    }

    private bool SendOtpSms(string mobile, string message)
    {
        try
        {
            // Keep digits only and use the last 10 (removes spaces, +91, leading 0)
            string digits = "";
            foreach (char c in (mobile ?? ""))
                if (char.IsDigit(c)) digits += c;
            if (digits.Length > 10) digits = digits.Substring(digits.Length - 10);

            if (digits.Length != 10)
            {
                _sendErr += " [SMS: invalid mobile number '" + mobile + "']";
                return false;
            }

            EConnect.NIELIT.SMS sms = new EConnect.NIELIT.SMS(message, digits, OtpSmsTemplateId, SmsServiceType.SignleSMS, false);
            int sentMessageCount;
            sms.sendOTPMSG(out sentMessageCount);

            if (sentMessageCount <= 0)
            {
                _sendErr += " [SMS to " + digits + ": gateway sent 0 - text does not match the DLT template?]";
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            _sendErr += " [SMS " + ex.GetType().Name + ": " + ex.Message + " | at " + ErrWhere(ex) + "]";
            return false;
        }
    }

    // First two stack frames of an exception - shows which method inside the SMS library threw.
    private static string ErrWhere(Exception ex)
    {
        if (ex == null || string.IsNullOrEmpty(ex.StackTrace)) return "n/a";
        string[] lines = ex.StackTrace.Split('\n');
        string s = lines[0].Trim();
        if (lines.Length > 1) s += " <- " + lines[1].Trim();
        return s;
    }


    #endregion

    #region Verify

    protected void btnVerify_Click(object sender, EventArgs e)
    {
        lblVerifyMessage.Text = "";
        if (!Page.IsValid) return;

        try
        {
            int venueId;
            if (!int.TryParse(hdnVenueId.Value, out venueId) || venueId <= 0)
            {
                lblVerifyMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
                return;
            }

            // OTP is checked against Exam_Venue_OTP_Log -> "ES", "RC" or ""
            string enteredOtp = txtOtp != null ? txtOtp.Text.Trim() : "";
            int logId;
            string otpBy = ValidateOtpAgainstDb(venueId, enteredOtp, out logId);
            if (otpBy == "")
            {
                lblVerifyMessage.Text = "Invalid or expired OTP.";
                return;
            }

            // Name + email must match this venue's ES record
            string matchedCentreCode = "";
            string esName = txtVerifyName.Text.Trim();
            string esEmail = txtVerifyEmail.Text.Trim();
            string esMobile = txtVerifyMobile.Text.Trim();
            bool isMatched = false;

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT v.es_name, v.es_mail, v.es_phone, ec.Code AS centre_code
                  FROM Exam_Venues v
                  LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID
                  WHERE v.venue_id = @venue_id
                    AND v.RC_IsActive = 1
                    AND LOWER(LTRIM(RTRIM(v.es_name))) = LOWER(LTRIM(RTRIM(@Name)))
                    AND LOWER(LTRIM(RTRIM(v.es_mail))) = LOWER(LTRIM(RTRIM(@Email)))", conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                cmd.Parameters.AddWithValue("@Name", esName);
                cmd.Parameters.AddWithValue("@Email", esEmail);
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        isMatched = true;
                        matchedCentreCode = reader["centre_code"] == DBNull.Value ? "" : reader["centre_code"].ToString();
                        // values for the next page come from the database, not from the page
                        esName = reader["es_name"] == DBNull.Value ? esName : reader["es_name"].ToString().Trim();
                        esEmail = reader["es_mail"] == DBNull.Value ? esEmail : reader["es_mail"].ToString().Trim();
                        esMobile = reader["es_phone"] == DBNull.Value ? esMobile : reader["es_phone"].ToString().Trim();
                    }
                }
            }

            if (!isMatched)
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand("USP_VerifyCentreContact", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Name", esName);
                    cmd.Parameters.AddWithValue("@Email", esEmail);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            isMatched = true;
                            matchedCentreCode = reader["CentreCode"].ToString();
                        }
                    }
                }
            }

            if (!isMatched)
            {
                lblVerifyMessage.Text = "The name and email you entered do not match our records for this venue. Access denied.";
                return;
            }

            Session["VerifiedCentreCode"] = string.IsNullOrEmpty(matchedCentreCode)
                ? "VENUE-" + venueId
                : matchedCentreCode;
            Session["VerifiedVenueId"] = venueId;

            // Track which person (ES or RC) entered the OTP and opened the next form
            RecordOtpVerification(logId, otpBy);

            // Open the Exam Superintendent Acceptance form
            string redirectToken = EncryptDecrypt.EncryptString(venueId.ToString());
            string redirectUrl = ResolveUrl("~/Student_Portal_OABC_CHMT_Jan_2027/ExamSuperintendentAcceptance.aspx")
                + "?v=" + HttpUtility.UrlEncode(redirectToken)
                + "&name=" + HttpUtility.UrlEncode(esName)
                + "&email=" + HttpUtility.UrlEncode(esEmail)
                + "&mobile=" + HttpUtility.UrlEncode(esMobile);

            Response.Redirect(redirectUrl, false);
            Context.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            lblVerifyMessage.Text = "An error occurred during verification: " + ex.Message;
        }
    }

    #endregion
}
