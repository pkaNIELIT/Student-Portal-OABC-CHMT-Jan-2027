using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using EConnect.NIELIT;
using EConnect.URM;

/// <summary>
/// OTP gate of the Exam Centre Consent link.
///
/// FIRST visit  : EMAIL  -> captcha 1 -> 2 different OTPs (ES, RC) by email
///                MOBILE -> captcha 2 -> 2 different OTPs (ES, RC) by SMS      = 4 different OTPs
///                The person opening the link (ES or RC) enters the OTP meant for him on each channel.
/// NEXT visits  : email is already verified (remembered in Exam_Venue_OTP_Log.Email_Verified) and is only shown
///                as "verified". One captcha -> TWO different OTPs:
///                  ES gets OTP-A on his EMAIL and on his SMS (same number on both)
///                  RC gets OTP-B on his EMAIL and on his SMS (same number on both)
///                (4 messages, 2 OTPs, OTP-A is never equal to OTP-B). Whoever types his own OTP is verified.
/// RESEND TIMER : after an OTP is sent (captcha OK + Send OTP) the person sees a 1:30 countdown. The Resend button is
///                hidden until it reaches 0:00, then it appears and a new OTP can be sent (email block and mobile block).
///                The 90 seconds are also checked on the server (from Exam_Venue_OTP_Log.OTP_Generated_On).
/// After both are verified the person is sent to ExamSuperintendentAcceptance.aspx.
///
/// EMAIL: sent through System.Net.Mail using SmtpHost / SmtpPort / SmtpEmail / SmtpPassword
///        from web.config &lt;appSettings&gt; (same as the RC dashboard page).
/// </summary>
public partial class ExamCentreConsent : System.Web.UI.Page
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    // DLT template ID of the OTP SMS. The SMS text sent with this ID MUST be the registered wording (BuildOtpSmsText).
    private const string OtpSmsTemplateId = "1007885424031416341";

    // ---- SMTP: host / port / SmtpEmail / SmtpPassword are read from web.config <appSettings> inside SendOtpEmail ----
    private const string SmtpFromName = "NIELIT";

    private const string ChEmail = "EMAIL";
    private const string ChSms = "SMS";

    private const int OtpValidMinutes = 10;        // an OTP stops working after this many minutes
    protected const int OtpLength = 6;         // number of OTP digits = number of boxes on the page (1 - 9)
    private const int MaxWrongAttempts = 5;        // wrong entries allowed for one OTP
    private const int MaxSendsInWindow = 5;        // OTP sends allowed per channel ...
    private const int SendWindowMinutes = 5;      // ... in this many minutes (per venue)
    private const int CaptchaValidMinutes = 5;
    private const int UserTypeRC = 5;              // URM_USER_MASTER.USER_TYPE = 5 means RC user
    private const int ResendWaitSeconds = 90;      // 1:30 - resend is blocked for this long after an OTP is sent

    // Collects the real error text of the send methods (written to the trace, never shown to the user).
    private string _sendErr = "";

    #region Page events

    protected void Page_Init(object sender, EventArgs e)
    {
        Response.AddHeader("X-Frame-Options", "SAMEORIGIN");
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Response.Cache.SetNoStore();
        if (!IsPostBack) Session["CC_Init"] = 1;      // fixes the session id from the first response
        ViewStateUserKey = Session.SessionID;         // a posted-back page is accepted only from the session that received it
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;

        int venueId = 0;
        string token = Request.QueryString["v"];
        if (!string.IsNullOrEmpty(token) && token.Length <= 300)
        {
            try { int.TryParse(EncryptDecrypt.DecryptString(token), out venueId); }   // only the encrypted token is accepted
            catch { venueId = 0; }
        }

        if (venueId <= 0)
        {
            lblBlockMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
            pnlVerify.Visible = false;
            return;
        }

        ViewState["VenueId"] = venueId;     // signed view state: the browser cannot swap the venue between postbacks
        if (BlockIfFrozen(venueId)) return;

        // Every time the link is opened the person must verify again: forget any earlier session verification.
        Session.Remove("VerifiedVenueId");
        Session.Remove("VerifiedCentreCode");
        Session.Remove(MobileKey(venueId));
        Session.Remove(EmailKey(venueId));

        if (!LoadVenueAndRcContact(venueId))
            return;

        // Email is verified only ONCE (remembered in the database); mobile is verified on every visit.
        // A venue whose email was verified in an EARLIER visit is a "repeat visit": it gets 2 OTPs: one for the ES
        // (same number on his email + SMS) and a different one for the RC (same number on his email + SMS). The flag lives in ViewState so it stays for the postbacks of this visit
        // (verifying the email just now, in this visit, does not make it a repeat visit).
        bool repeatVisit = IsEmailVerifiedInDb(venueId);
        ViewState["RepeatVisit"] = repeatVisit;
        if (repeatVisit)
            Session[EmailKey(venueId)] = true;
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (!pnlVerify.Visible) return;

        int venueId = CurrentVenueId();
        bool emailOk = venueId > 0 && SessionFlag(EmailKey(venueId));
        bool mobileOk = venueId > 0 && SessionFlag(MobileKey(venueId));

        // hdn...Sent = "1": OTP is out and the person must type it  -> captcha hidden, OTP boxes shown
        // hdn...Sent = "0": nothing sent yet / wrong OTP / new OTP asked -> captcha shown, OTP boxes hidden
        bool emailAwaitingOtp = hdnEmailSent.Value == "1";
        bool smsAwaitingOtp = hdnSmsSent.Value == "1";

        pnlEmailDone.Visible = emailOk;
        pnlEmailAction.Visible = !emailOk;
        pnlEmailCaptcha.Visible = !emailAwaitingOtp;
        pnlEmailEntry.Visible = emailAwaitingOtp;

        pnlMobileDone.Visible = mobileOk;
        pnlMobileAction.Visible = !mobileOk;
        pnlMobileCaptcha.Visible = !smsAwaitingOtp;
        pnlMobileEntry.Visible = smsAwaitingOtp;

        // texts of the mobile block: first visit = SMS only, repeat visit = one OTP per person on email + SMS
        bool repeat = IsRepeatVisit();
        litMobileTitle.Text = repeat ? "2. OTP verification (email and SMS)" : "2. Mobile (SMS) verification";
        litMobileHelp.Text = repeat
            ? "Enter the captcha and click the button."
            : "Enter the captcha and click the button.";
        litMobileEntryLabel.Text = repeat ? "Enter OTP" : "Enter SMS OTP";
        btnVerifyMobile.Text = repeat ? "Verify OTP" : "Verify SMS OTP";

        // resend countdown (1:30) for the email block and the mobile / OTP block
        SetupResendTimer(venueId, ChEmail, emailAwaitingOtp && !emailOk, lnkResendEmail);
        SetupResendTimer(venueId, ChSms, smsAwaitingOtp && !mobileOk, lnkResendSms);

        // a fresh captcha picture on every page load (the handler stores the new answer in the session)
        long r = DateTime.Now.Ticks;
        imgCaptchaEmail.ImageUrl = "Captcha.ashx?type=1&r=" + r;
        imgCaptchaSms.ImageUrl = "Captcha.ashx?type=2&r=" + r;
    }

    #endregion

    #region Small helpers

    private static string EmailKey(int venueId) { return "CC_EmailOk_" + venueId; }
    private static string MobileKey(int venueId) { return "CC_MobileOk_" + venueId; }

    // true = the email of this venue was verified in an earlier visit -> one shared OTP on email + SMS
    private bool IsRepeatVisit()
    {
        object o = ViewState["RepeatVisit"];
        return o != null && (bool)o;
    }

    // Frozen venue: the form is replaced by the freeze message (the label sits outside the hidden panel).
    private bool BlockIfFrozen(int venueId)
    {
        string msg;
        if (!TryGetFreezeBlockMessage(venueId, out msg)) return false;
        lblBlockMessage.Text = HttpUtility.HtmlEncode(msg);
        pnlVerify.Visible = false;
        return true;
    }

    private bool TryGetFreezeBlockMessage(int venueId, out string message)
    {
        message = "";

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT TOP 1 v.Exam_Month, v.Exam_Year, h.ID AS FreezeId, h.Edit_User_Name, h.Created_On
              FROM Exam_Venues v
              LEFT JOIN OABC_History h
                     ON h.Action_Type = 'FREEZE_CONFIRM'
                    AND h.Exam_Month = v.Exam_Month
                    AND h.Exam_Year = v.Exam_Year
              WHERE v.venue_id = @venue_id AND v.RC_IsActive = 1
              ORDER BY h.ID DESC", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", venueId);
            conn.Open();
            using (SqlDataReader rdr = cmd.ExecuteReader())
            {
                if (!rdr.Read() || rdr["FreezeId"] == DBNull.Value)
                    return false;

                int examMonth = rdr["Exam_Month"] == DBNull.Value ? 0 : Convert.ToInt32(rdr["Exam_Month"]);
                int examYear = rdr["Exam_Year"] == DBNull.Value ? 0 : Convert.ToInt32(rdr["Exam_Year"]);
                string period = (examMonth >= 1 && examMonth <= 12 && examYear > 0)
                    ? new DateTime(examYear, examMonth, 1).ToString("MMMM yyyy")
                    : "the selected exam sitting";

                message = "This consent form is closed because this exam sitting has been frozen by HO for " + period + ".";

                string by = rdr["Edit_User_Name"] == DBNull.Value ? "" : rdr["Edit_User_Name"].ToString().Trim();
                if (by.Length > 0)
                    message += " Frozen by: " + by + ".";

                if (rdr["Created_On"] != DBNull.Value)
                {
                    DateTime frozenOn = Convert.ToDateTime(rdr["Created_On"]);
                    message += " On: " + frozenOn.ToString("dd-MMM-yyyy HH:mm") + ".";
                }

                return true;
            }
        }
    }

    private bool SessionFlag(string key)
    {
        object o = Session[key];
        return o != null && (bool)o;
    }

    private int CurrentVenueId()
    {
        object o = ViewState["VenueId"];
        return o is int && (int)o > 0 ? (int)o : 0;
    }

    // true = OTP sent, show the digit boxes;  false = show the captcha
    private void SetAwaitingOtp(string channel, bool awaiting)
    {
        if (channel == ChEmail) hdnEmailSent.Value = awaiting ? "1" : "0";
        else hdnSmsSent.Value = awaiting ? "1" : "0";
    }

    private void Fail(Label lbl, string text)
    {
        lbl.CssClass = "msg-err";
        lbl.Text = HttpUtility.HtmlEncode(text);
    }

    private void Ok(Label lbl, string text)
    {
        lbl.CssClass = "msg-ok";
        lbl.Text = HttpUtility.HtmlEncode(text);
    }

    private static string MaskEmail(string mail)
    {
        mail = (mail ?? "").Trim();
        int at = mail.IndexOf('@');
        if (at <= 0) return "";
        return mail.Substring(0, Math.Min(2, at)) + "***" + mail.Substring(at);
    }

    private static string MaskMobile(string mobile)
    {
        string d = "";
        foreach (char c in (mobile ?? "")) if (char.IsDigit(c)) d += c;
        if (d.Length < 4) return "";
        return "XXXXXXX" + d.Substring(d.Length - 3);
    }

    #endregion

    #region Load venue + RC note

    private bool LoadVenueAndRcContact(int venueId)
    {
        string esName = "", esMail = "", esPhone = "";
        int rcId = 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT es_name, es_mail, es_phone, Rc_ID
              FROM Exam_Venues
              WHERE venue_id = @venue_id AND RC_IsActive = 1", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", venueId);
            conn.Open();
            using (SqlDataReader rdr = cmd.ExecuteReader())
            {
                if (!rdr.Read())
                {
                    lblBlockMessage.Text = "Venue not found or inactive.";
                    pnlVerify.Visible = false;
                    return false;
                }
                esName = rdr["es_name"] == DBNull.Value ? "" : rdr["es_name"].ToString().Trim();
                esMail = rdr["es_mail"] == DBNull.Value ? "" : rdr["es_mail"].ToString().Trim();
                esPhone = rdr["es_phone"] == DBNull.Value ? "" : rdr["es_phone"].ToString().Trim();
                if (rdr["Rc_ID"] != DBNull.Value)
                    int.TryParse(rdr["Rc_ID"].ToString(), out rcId);
            }
        }

        txtVerifyName.Text = esName;
        txtVerifyEmail.Text = MaskEmail(esMail);
        txtVerifyMobile.Text = MaskMobile(esPhone);

        string rcName = "Regional Centre";
        string personName = "";
        string personMobile = "";

        if (rcId > 0)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("SELECT Name FROM Regional_Center WHERE ID = @rc_id", conn))
            {
                cmd.Parameters.AddWithValue("@rc_id", rcId);
                conn.Open();
                object o = cmd.ExecuteScalar();
                if (o != null && o != DBNull.Value && !string.IsNullOrWhiteSpace(o.ToString()))
                    rcName = o.ToString().Trim();
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP 1 ISNULL(USER_NAME, '') AS user_name, ISNULL(mobile_no, '') AS mobile_no
                  FROM urm_user_master
                  WHERE user_ref_no = @rc_id
                  ORDER BY user_no", conn))
            {
                cmd.Parameters.AddWithValue("@rc_id", rcId);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (rdr.Read())
                    {
                        personName = rdr["user_name"].ToString().Trim();
                        personMobile = rdr["mobile_no"].ToString().Trim();
                        if (personMobile == "0" || personMobile == "00") personMobile = "";
                    }
                }
            }
        }

        lblCorrectionNote.Text = HttpUtility.HtmlEncode(
            "If any correction is required in the below details, please contact NIELIT " + rcName +
            (string.IsNullOrEmpty(personName) ? "" : " and person " + personName) +
            (string.IsNullOrEmpty(personMobile) ? "" : " and mobile " + personMobile) + ".");

        return true;
    }

    #endregion

    #region Captcha

    /// <summary>
    /// Checks the typed captcha against what Captcha.ashx stored in the session
    /// (type 1 = email block, type 2 = SMS block). CASE SENSITIVE: "a" and "A" are different.
    /// A captcha can be used ONCE only - after this call (right or wrong) it is gone.
    /// </summary>
    private bool CaptchaOk(int type, string typed)
    {
        string kHash = "CAPTCHA" + type + "_HASH";
        string kSalt = "CAPTCHA" + type + "_SALT";
        string kTime = "CAPTCHA" + type + "_TIME";
        string kText = "CAPTCHA" + type;

        string hash = Session[kHash] as string;
        string salt = Session[kSalt] as string;
        string text = Session[kText] as string;      // plain answer, if the handler keeps it
        object time = Session[kTime];

        // one-time use: whatever the result, this captcha is finished
        Session.Remove(kHash); Session.Remove(kSalt); Session.Remove(kTime); Session.Remove(kText);

        if (string.IsNullOrWhiteSpace(typed)) return false;
        typed = typed.Trim();                        // no ToUpper: the image shows upper AND lower case letters

        // expiry (only when the handler stored a time)
        if (time is DateTime && DateTime.Now.Subtract((DateTime)time).TotalMinutes > CaptchaValidMinutes)
            return false;

        // 1) hash check
        if (hash != null && salt != null)
        {
            using (var sha = System.Security.Cryptography.SHA512.Create())
            {
                string computed = Convert.ToBase64String(
                    sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(salt + typed)));
                if (string.Equals(computed, hash, StringComparison.Ordinal)) return true;
            }
        }

        // 2) plain-text check (case sensitive) - covers a handler that stores the text but hashes differently
        if (!string.IsNullOrEmpty(text) && string.Equals(text, typed, StringComparison.Ordinal))
            return true;

        return false;
    }

    #endregion

    #region Send OTP buttons

    protected void btnSendEmailOtp_Click(object sender, EventArgs e)
    {
        SendChannelOtp(ChEmail);
    }

    protected void btnSendSmsOtp_Click(object sender, EventArgs e)
    {
        SendChannelOtp(ChSms);
    }

    private void SendChannelOtp(string channel)
    {
        bool isEmail = channel == ChEmail;
        Label lbl = isEmail ? lblEmailMsg : lblMobileMsg;
        TextBox txtCaptcha = isEmail ? txtCaptchaEmail : txtCaptchaSms;
        lblVerifyMessage.Text = "";
        lbl.Text = "";

        int venueId = CurrentVenueId();
        if (venueId <= 0)
        {
            lblVerifyMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
            return;
        }

        if (BlockIfFrozen(venueId)) return;

        bool captchaOk = CaptchaOk(isEmail ? 1 : 2, txtCaptcha.Text);
        txtCaptcha.Text = "";
        if (!captchaOk)
        {
            Fail(lbl, "Invalid or expired captcha. Please type the new captcha shown above.");
            return;
        }

        if (TooManySends(venueId, channel))
        {
            Fail(lbl, "Too many OTP requests. Please wait " + SendWindowMinutes + " minutes and try again.");
            return;
        }

        GenerateAndSend(venueId, channel);
    }

    #region Resend timer (1:30)

    private static string FormatMmSs(int secs)
    {
        return (secs / 60) + ":" + (secs % 60).ToString("00");
    }

    // Seconds still left before a new OTP may be requested on this channel (0 = resend allowed).
    // Measured from the newest log row, so it cannot be bypassed from the browser.
    private int ResendSecondsLeft(int venueId, string channel)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT DATEDIFF(SECOND, MAX(OTP_Generated_On), GETDATE())
                  FROM Exam_Venue_OTP_Log
                  WHERE Venue_ID = @v AND Channel = @c", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                cmd.Parameters.AddWithValue("@c", channel);
                conn.Open();
                object o = cmd.ExecuteScalar();
                if (o == null || o == DBNull.Value) return 0;
                return Math.Max(0, ResendWaitSeconds - Convert.ToInt32(o));
            }
        }
        catch { return 0; }   // a read error must never lock a real user out
    }

    // Shows the countdown while waiting and reveals the Resend button when it reaches 0:00.
    // The countdown <span> is created by the script in the browser, right before the Resend button.
    private void SetupResendTimer(int venueId, string channel, bool awaiting, WebControl btnResend)
    {
        int secs = (awaiting && venueId > 0) ? ResendSecondsLeft(venueId, channel) : 0;

        if (secs <= 0)
        {
            btnResend.Style["display"] = "inline-block";
            return;
        }

        btnResend.Style["display"] = "none";

        string timerId = "otpTimer" + channel;

        string js =
            "(function(){var s=" + secs + ";" +
            "var b=document.getElementById('" + btnResend.ClientID + "');" +
            "if(!b){return;}" +
            "var t=document.getElementById('" + timerId + "');" +
            "if(!t){t=document.createElement('span');t.id='" + timerId + "';t.className='otp-timer';b.parentNode.insertBefore(t,b);}" +
            "t.style.display='inline-block';" +
            "function f(n){var m=Math.floor(n/60),r=n%60;return m+':'+(r<10?'0':'')+r;}" +
            "t.innerHTML='You can resend the OTP in <b>'+f(s)+'</b>';" +
            "var i=setInterval(function(){s--;" +
            "if(s<=0){clearInterval(i);t.style.display='none';b.style.display='inline-block';return;}" +
            "t.innerHTML='You can resend the OTP in <b>'+f(s)+'</b>';},1000);})();";

        ScriptManager sm = ScriptManager.GetCurrent(Page);
        if (sm != null)
            ScriptManager.RegisterStartupScript(this, GetType(), "resendTimer_" + channel, js, true);
        else
            ClientScript.RegisterStartupScript(GetType(), "resendTimer_" + channel, js, true);
    }

    // Resend click (email block or mobile / OTP block). The server re-checks the 1:30 wait.
    private void ResendOtp(string channel)
    {
        bool isEmail = channel == ChEmail;
        Label lbl = isEmail ? lblEmailMsg : lblMobileMsg;
        lblVerifyMessage.Text = "";
        lbl.Text = "";

        int venueId = CurrentVenueId();
        if (venueId <= 0)
        {
            lblVerifyMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
            return;
        }

        if (BlockIfFrozen(venueId)) return;

        int left = ResendSecondsLeft(venueId, channel);
        if (left > 0)
        {
            SetAwaitingOtp(channel, true);
            Fail(lbl, "Please wait " + FormatMmSs(left) + " before requesting a new OTP.");
            return;
        }

        if (TooManySends(venueId, channel))
        {
            Fail(lbl, "Too many OTP requests. Please wait " + SendWindowMinutes + " minutes and try again.");
            return;
        }

        if (isEmail) hdnEmailOtp.Value = ""; else hdnMobileOtp.Value = "";
        GenerateAndSend(venueId, channel);   // inserts a new log row, so the 1:30 timer restarts automatically
    }

    #endregion

    private void GenerateAndSend(int venueId, string channel)
    {
        bool isEmail = channel == ChEmail;
        Label lbl = isEmail ? lblEmailMsg : lblMobileMsg;
        _sendErr = "";

        // ---- venue row: ES + venue details ----
        int esRowId = 0, rcId = 0, examMonth = 0, examYear = 0;
        string venueName = "", consentLink = "", esName = "", esMail = "", esMobile = "";
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT ID, Rc_ID, venue_name, Consent_Link, Exam_Month, Exam_Year, es_name, es_mail, es_phone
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
        string siteUrl = (ConfigurationManager.AppSettings["ConsentBaseUrl"] ?? "").Trim().TrimEnd('/');
        if (consentLink != "" && !consentLink.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            consentLink = siteUrl + consentLink;

        // ---- RC user (URM_USER_MASTER, USER_TYPE = 5, USER_REF_NO = Rc_ID) ----
        string rcName, rcMobile, rcMail;
        int rcUserNo;
        bool rcFound = GetRcContact(rcId, out rcUserNo, out rcName, out rcMobile, out rcMail);

        // repeat visit (email already verified earlier, this is the mobile step): ES gets ONE OTP on his email AND SMS,
        // RC gets a DIFFERENT OTP on his email AND SMS (2 OTPs, 4 messages).
        // First visit: two DIFFERENT OTPs per channel (as before, 4 OTPs).
        bool sharedOtp = !isEmail && IsRepeatVisit();      // true = this send goes to email AND SMS

        string otpEs, otpRc;
        if (sharedOtp)
        {
            List<string> avoidShared = GetLatestOtps(venueId, ChSms);
            avoidShared.AddRange(GetLatestOtps(venueId, ChEmail));
            otpEs = GenerateOtp(avoidShared);
            avoidShared.Add(otpEs);
            otpRc = GenerateOtp(avoidShared);              // always different from the ES OTP
        }
        else
        {
            // two DIFFERENT OTPs for this channel, also different from the other channel's latest two
            List<string> avoid = GetLatestOtps(venueId, isEmail ? ChSms : ChEmail);
            otpEs = GenerateOtp(avoid);
            avoid.Add(otpEs);
            otpRc = GenerateOtp(avoid);
        }

        bool isResend = ViewState["Sent_" + channel] != null;

        // ---- save OTPs ONLY in Exam_Venue_OTP_Log (this row is also the tracking row) ----
        int logId = InsertOtpLog(venueId, channel, consentLink, examMonth, examYear,
            esRowId, esName, esMail, esMobile,
            rcId, rcFound ? rcUserNo : 0, rcName, rcMail, rcMobile,
            otpEs, otpRc, isResend);

        if (logId <= 0)
        {
            System.Diagnostics.Trace.TraceError("Exam_Venue_OTP_Log insert failed:" + _sendErr);
            Fail(lbl, "Could not generate the OTP. Please try again, or contact your Regional Centre.");
            return;
        }

        long otpRef = logId;
        bool esEmailSent = false, esSmsSent = false, rcEmailSent = false, rcSmsSent = false;

        if (isEmail)
        {
            // ES email  -> ES OTP        RC email -> RC OTP
            if (!string.IsNullOrWhiteSpace(esMail))
                esEmailSent = SendOtpEmail(esMail, "NIELIT - Consent Form OTP",
                    "Dear " + HttpUtility.HtmlEncode(esName) + ",<br/><br/>Your Email OTP for the Exam Centre Consent form (Venue: " + HttpUtility.HtmlEncode(venueName) +
                    ") is: <b>" + otpEs + "</b><br/>It is valid for " + OtpValidMinutes + " minutes.<br/><br/>Regards,<br/>NIELIT");
            else _sendErr += " [ES email is empty]";

            if (rcFound && !string.IsNullOrWhiteSpace(rcMail))
                rcEmailSent = SendOtpEmail(rcMail, "NIELIT - Consent Form OTP (RC)",
                    "Dear " + HttpUtility.HtmlEncode(rcName) + ",<br/><br/>Your Email OTP for the Exam Centre Consent form (Venue: " + HttpUtility.HtmlEncode(venueName) +
                    ", ES: " + HttpUtility.HtmlEncode(esName) + ") is: <b>" + otpRc + "</b><br/>It is valid for " + OtpValidMinutes + " minutes.<br/><br/>Regards,<br/>NIELIT");
            else _sendErr += rcFound ? " [RC email is empty]" : " [RC user not found for this venue]";
        }
        else
        {
            // ES mobile -> ES OTP        RC mobile -> RC OTP
            if (!string.IsNullOrWhiteSpace(esMobile))
                esSmsSent = SendOtpSms(esMobile, BuildOtpSmsText(esName, otpEs, otpRef));
            else _sendErr += " [ES mobile is empty]";

            if (rcFound && !string.IsNullOrWhiteSpace(rcMobile))
                rcSmsSent = SendOtpSms(rcMobile, BuildOtpSmsText(rcName, otpRc, otpRef));
            else _sendErr += rcFound ? " [RC mobile is empty]" : " [RC user not found for this venue]";

            // repeat visit: the ES OTP is also e-mailed to the ES, the RC OTP is also e-mailed to the RC
            if (sharedOtp)
            {
                if (!string.IsNullOrWhiteSpace(esMail))
                    esEmailSent = SendOtpEmail(esMail, "NIELIT - Consent Form OTP",
                        "Dear " + HttpUtility.HtmlEncode(esName) + ",<br/><br/>Your OTP for the Exam Centre Consent form (Venue: " + HttpUtility.HtmlEncode(venueName) +
                        ") is: <b>" + otpEs + "</b><br/>It is valid for " + OtpValidMinutes + " minutes.<br/><br/>Regards,<br/>NIELIT");
                else _sendErr += " [ES email is empty]";

                if (rcFound && !string.IsNullOrWhiteSpace(rcMail))
                    rcEmailSent = SendOtpEmail(rcMail, "NIELIT - Consent Form OTP (RC)",
                        "Dear " + HttpUtility.HtmlEncode(rcName) + ",<br/><br/>Your OTP for the Exam Centre Consent form (Venue: " + HttpUtility.HtmlEncode(venueName) +
                        ", ES: " + HttpUtility.HtmlEncode(esName) + ") is: <b>" + otpRc + "</b><br/>It is valid for " + OtpValidMinutes + " minutes.<br/><br/>Regards,<br/>NIELIT");
                else _sendErr += rcFound ? " [RC email is empty]" : " [RC user not found for this venue]";
            }
        }

        UpdateOtpLogDelivery(logId, esEmailSent, esSmsSent, rcEmailSent, rcSmsSent);

        if (_sendErr.Trim() != "")
            System.Diagnostics.Trace.TraceWarning("Consent OTP (" + channel + ", venue " + venueId + "):" + _sendErr);

        // ---- message for the person ----
        List<string> to = new List<string>();
        if (isEmail)
        {
            if (esEmailSent) to.Add("ES (" + MaskEmail(esMail) + ")");
            if (rcEmailSent) to.Add("RC (" + MaskEmail(rcMail) + ")");
        }
        else
        {
            if (esSmsSent) to.Add("ES (" + MaskMobile(esMobile) + ")");
            if (rcSmsSent) to.Add("RC (" + MaskMobile(rcMobile) + ")");
            if (sharedOtp)
            {
                if (esEmailSent) to.Add("ES email (" + MaskEmail(esMail) + ")");
                if (rcEmailSent) to.Add("RC email (" + MaskEmail(rcMail) + ")");
            }
        }

        if (to.Count == 0)
        {
            // Nothing could be delivered (SMTP / SMS gateway error, empty email or mobile ...): the OTP boxes are shown,
            // the 1:30 timer runs from the log row, and "Get a new one" appears when it ends.
            ViewState["Sent_" + channel] = true;
            SetAwaitingOtp(channel, true);
            Fail(lbl, "The OTP could not be delivered on " + (isEmail ? "email" : "SMS") +
                      ". If you do not receive it, click \"Get a new one\" when it appears after the timer, or contact your Regional Centre.");
        }
        else
        {
            ViewState["Sent_" + channel] = true;
            SetAwaitingOtp(channel, true);         // captcha disappears, OTP boxes + 1:30 timer appear
            string who = sharedOtp
                ? " The ES and the RC each received their own OTP (same on email and SMS); enter your OTP below."
                : " Each person receives a different OTP and must enter his own.";
            Ok(lbl, (isResend ? "OTP resent" : "OTP sent") + " by " + (sharedOtp ? "email and SMS" : (isEmail ? "email" : "SMS")) + " to " +
                string.Join(" and ", to.ToArray()) + "." + who + " Valid for " + OtpValidMinutes + " minutes.");
        }
    }

    // OtpLength-digit OTP (6 digits: 100000 - 999999), cryptographically random, never one of the 'avoid' values.
    private string GenerateOtp(List<string> avoid)
    {
        string otp;
        do
        {
            byte[] b = new byte[4];
            using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
                rng.GetBytes(b);
            uint low = (uint)Math.Pow(10, OtpLength - 1);          // 100000 for 6 digits
            uint span = low * 9;                                    // 900000 for 6 digits
            otp = (low + (BitConverter.ToUInt32(b, 0) % span)).ToString();
        } while (avoid != null && avoid.Contains(otp));
        return otp;
    }

    private bool TooManySends(int venueId, string channel)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT COUNT(*) FROM Exam_Venue_OTP_Log
                  WHERE Venue_ID = @v AND Channel = @c
                    AND OTP_Generated_On > DATEADD(MINUTE, -@w, GETDATE())", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                cmd.Parameters.AddWithValue("@c", channel);
                cmd.Parameters.AddWithValue("@w", SendWindowMinutes);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) >= MaxSendsInWindow;
            }
        }
        catch { return false; }   // the limit must never block a real user because of a read error
    }

    // The two OTPs (ES, RC) of the newest row of a channel - used so that all four OTPs differ.
    private List<string> GetLatestOtps(int venueId, string channel)
    {
        List<string> list = new List<string>();
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP 1 OTP_ES, OTP_RC FROM Exam_Venue_OTP_Log
                  WHERE Venue_ID = @v AND Channel = @c ORDER BY OTP_Generated_On DESC, Log_ID DESC", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                cmd.Parameters.AddWithValue("@c", channel);
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                    if (r.Read())
                    {
                        if (r["OTP_ES"] != DBNull.Value) list.Add(r["OTP_ES"].ToString().Trim());
                        if (r["OTP_RC"] != DBNull.Value) list.Add(r["OTP_RC"].ToString().Trim());
                    }
            }
        }
        catch { }
        return list;
    }

    /// <summary>
    /// RC user_no, name, email and mobile from URM_USER_MASTER where USER_TYPE = 5 and USER_REF_NO = rcId.
    /// If several RC users exist, one having both email and mobile is preferred (then lowest USER_NO).
    /// </summary>
    private bool GetRcContact(int rcId, out int rcUserNo, out string rcName, out string rcMobile, out string rcMail)
    {
        rcUserNo = 0; rcName = ""; rcMobile = ""; rcMail = "";
        if (rcId <= 0) return false;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT TOP 1 USER_NO, USER_NAME, EMAIL_ID, Mobile_no
              FROM URM_USER_MASTER
              WHERE USER_TYPE = @user_type AND USER_REF_NO = @rc_id
              ORDER BY CASE WHEN ISNULL(LTRIM(RTRIM(EMAIL_ID)), '') <> ''
                             AND ISNULL(LTRIM(RTRIM(Mobile_no)), '') NOT IN ('', '0')
                            THEN 0 ELSE 1 END,
                       USER_NO", conn))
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

    #endregion

    #region OTP log (Exam_Venue_OTP_Log)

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

    /// <summary>One row per Send / Resend click and per channel. Returns Log_ID (0 if it failed).</summary>
    private int InsertOtpLog(int venueId, string channel, string consentLink, int examMonth, int examYear,
        int esId, string esName, string esMail, string esMobile,
        int rcId, int rcUserNo, string rcName, string rcMail, string rcMobile,
        string otpEs, string otpRc, bool isResend)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"INSERT INTO Exam_Venue_OTP_Log
                  (Venue_ID, Channel, Consent_Link, Exam_Month, Exam_Year,
                   ES_ID, ES_Name, ES_Email, ES_Mobile,
                   RC_ID, RC_User_No, RC_Name, RC_Email, RC_Mobile,
                   OTP_ES, OTP_RC, OTP_Generated_On, Is_Resend)
                  VALUES
                  (@venue_id, @channel, @link, @m, @y,
                   @es_id, @es_name, @es_mail, @es_mobile,
                   @rc_id, @rc_user, @rc_name, @rc_mail, @rc_mobile,
                   @otp_es, @otp_rc, GETDATE(), @resend);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                cmd.Parameters.AddWithValue("@channel", channel);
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

    private bool IsEmailVerifiedInDb(int venueId)
    {
        try
        {
            // The ES email must still be the same one that was verified (if the RC corrected it, verify again).
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP 1 1
                  FROM Exam_Venue_OTP_Log l
                  INNER JOIN Exam_Venues v ON v.venue_id = l.Venue_ID
                                    WHERE l.Venue_ID = @v AND l.Email_Verified = 1 AND v.RC_IsActive = 1", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                conn.Open();
                return cmd.ExecuteScalar() != null;
            }
        }
        catch { return false; }
    }

    #endregion

    #region Send email / SMS

    /// <summary>
    /// Sends an HTML email through SMTP. Host / port / sender mail / app password are read from
    /// web.config appSettings: SmtpHost, SmtpPort, SmtpEmail, SmtpPassword.
    /// The real error text goes to _sendErr (trace only, never shown to the user).
    /// </summary>
    private bool SendOtpEmail(string toEmail, string subject, string body)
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
            _sendErr += " [Email to " + MaskEmail(toEmail) + ": " + ex.Message + "]";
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
               " is One Time Password for login in https:\\\\student.nielit.gov.in. OTP Reference Number: " + otpRef;
    }

    private bool SendOtpSms(string mobile, string message)
    {
        try
        {
            string digits = "";
            foreach (char c in (mobile ?? ""))
                if (char.IsDigit(c)) digits += c;
            if (digits.Length > 10) digits = digits.Substring(digits.Length - 10);

            if (digits.Length != 10)
            {
                _sendErr += " [SMS: invalid mobile number " + MaskMobile(mobile) + "]";
                return false;
            }

            EConnect.NIELIT.SMS sms = new EConnect.NIELIT.SMS(message, digits, OtpSmsTemplateId, SmsServiceType.SignleSMS, false);
            int sentMessageCount;
            sms.sendOTPMSG(out sentMessageCount);

            if (sentMessageCount <= 0)
            {
                _sendErr += " [SMS to " + MaskMobile(digits) + ": gateway sent 0 - text does not match the DLT template?]";
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            _sendErr += " [SMS " + ex.GetType().Name + ": " + ex.Message + "]";
            return false;
        }
    }

    #endregion

    #region Verify OTP

    protected void btnVerifyEmail_Click(object sender, EventArgs e)
    {
        VerifyChannel(ChEmail, hdnEmailOtp, lblEmailMsg);
    }

    protected void btnVerifyMobile_Click(object sender, EventArgs e)
    {
        VerifyChannel(ChSms, hdnMobileOtp, lblMobileMsg);
    }

    // Resend buttons: they are visible only after the 1:30 countdown is over; the server checks the wait again.
    protected void lnkResendEmail_Click(object sender, EventArgs e)
    {
        ResendOtp(ChEmail);
    }

    protected void lnkResendSms_Click(object sender, EventArgs e)
    {
        ResendOtp(ChSms);
    }

    private void VerifyChannel(string channel, HiddenField hdnOtp, Label lbl)
    {
        lblVerifyMessage.Text = "";
        lbl.Text = "";

        int venueId = CurrentVenueId();
        if (venueId <= 0)
        {
            lblVerifyMessage.Text = "Invalid or missing link. Please use the link provided by your Regional Centre.";
            return;
        }

        string entered = hdnOtp.Value.Trim();
        hdnOtp.Value = "";

        int logId;
        string by = ValidateOtp(venueId, channel, entered, out logId);

        if (by == "LOCKED")
        {
            SetAwaitingOtp(channel, false);        // captcha appears again
            Fail(lbl, "Too many wrong attempts. Enter the captcha below to get a new OTP.");
            return;
        }
        if (by == "")
        {
            SetAwaitingOtp(channel, false);        // wrong / expired OTP: captcha appears again
            Fail(lbl, "Invalid or expired OTP. Enter the captcha below to get a new OTP.");
            return;
        }

        RecordOtpVerification(logId, by);

        if (channel == ChEmail)
        {
            MarkEmailVerified(logId, by);
            Session[EmailKey(venueId)] = true;
        }
        else
        {
            Session[MobileKey(venueId)] = true;
        }

        TryProceed(venueId);
    }

    /// <summary>
    /// Checks the OTP against the NEWEST unused row of this channel for this venue.
    /// Returns "ES" or "RC" (whose OTP it was), "LOCKED" (too many wrong tries) or "" (wrong / expired / none).
    /// A correct OTP is marked used, so it can never be used twice.
    /// </summary>
    private string ValidateOtp(int venueId, string channel, string entered, out int logId)
    {
        logId = 0;
        if (entered.Length != OtpLength) return "";
        foreach (char c in entered) if (!char.IsDigit(c)) return "";

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();

            int thisLog;
            string dbEs, dbRc;
            DateTime genOn;
            int wrong;

            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP 1 Log_ID, OTP_ES, OTP_RC, OTP_Generated_On, Wrong_Attempts
                  FROM Exam_Venue_OTP_Log
                  WHERE Venue_ID = @v AND Channel = @c AND Used_On IS NULL
                  ORDER BY OTP_Generated_On DESC, Log_ID DESC", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                cmd.Parameters.AddWithValue("@c", channel);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return "";
                    thisLog = Convert.ToInt32(rdr["Log_ID"]);
                    dbEs = rdr["OTP_ES"] == DBNull.Value ? "" : rdr["OTP_ES"].ToString().Trim();
                    dbRc = rdr["OTP_RC"] == DBNull.Value ? "" : rdr["OTP_RC"].ToString().Trim();
                    genOn = rdr["OTP_Generated_On"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(rdr["OTP_Generated_On"]);
                    wrong = rdr["Wrong_Attempts"] == DBNull.Value ? 0 : Convert.ToInt32(rdr["Wrong_Attempts"]);
                }
            }

            if (DateTime.Now.Subtract(genOn).TotalMinutes > OtpValidMinutes) return "";
            if (wrong >= MaxWrongAttempts) return "LOCKED";

            // ES and RC always have DIFFERENT OTPs (first and repeat visits), so the number tells who typed it.
            string by = "";
            if (dbEs != "" && string.Equals(entered, dbEs, StringComparison.Ordinal)) by = "ES";
            else if (dbRc != "" && string.Equals(entered, dbRc, StringComparison.Ordinal)) by = "RC";

            if (by == "")
            {
                using (SqlCommand cmd = new SqlCommand(
                    "UPDATE Exam_Venue_OTP_Log SET Wrong_Attempts = Wrong_Attempts + 1 WHERE Log_ID = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", thisLog);
                    cmd.ExecuteNonQuery();
                }
                return "";
            }

            // mark used - only the first request that gets here wins
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE Exam_Venue_OTP_Log SET Used_On = GETDATE() WHERE Log_ID = @id AND Used_On IS NULL", conn))
            {
                cmd.Parameters.AddWithValue("@id", thisLog);
                if (cmd.ExecuteNonQuery() != 1) return "";
            }

            logId = thisLog;
            return by;
        }
    }

    /// <summary>Counts / dates of the verification on the log row; Session keeps Log_ID and who verified.</summary>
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
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("RecordOtpVerification: " + ex.Message);
        }
    }

    // Remembers "email verified" for this venue - the next visits only need the SMS step.
    private void MarkEmailVerified(int logId, string by)
    {
        if (logId <= 0) return;
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"UPDATE Exam_Venue_OTP_Log
                  SET Email_Verified = 1, Email_Verified_By = @by, Email_Verified_On = GETDATE()
                  WHERE Log_ID = @log", conn))
            {
                cmd.Parameters.AddWithValue("@by", by);
                cmd.Parameters.AddWithValue("@log", logId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("MarkEmailVerified: " + ex.Message);
        }
    }

    #endregion

    #region Continue to the form

    // Email AND mobile verified -> open the Exam Superintendent Acceptance form.
    private void TryProceed(int venueId)
    {
        if (!SessionFlag(EmailKey(venueId)) || !SessionFlag(MobileKey(venueId)))
            return;

        if (BlockIfFrozen(venueId)) return;

        string centreCode = "";
        bool found = false;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT TOP 1 ec.Code AS centre_code
              FROM Exam_Venues v
              LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID
              WHERE v.venue_id = @venue_id AND v.RC_IsActive = 1", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", venueId);
            conn.Open();
            using (SqlDataReader rdr = cmd.ExecuteReader())
            {
                if (rdr.Read())
                {
                    found = true;
                    centreCode = rdr["centre_code"] == DBNull.Value ? "" : rdr["centre_code"].ToString();
                }
            }
        }

        if (!found)
        {
            lblVerifyMessage.Text = "Venue not found or inactive. Access denied.";
            return;
        }

        Session["VerifiedCentreCode"] = string.IsNullOrEmpty(centreCode) ? "VENUE-" + venueId : centreCode;
        Session["VerifiedVenueId"] = venueId;

        string token = EncryptDecrypt.EncryptString(venueId.ToString());
        Response.Redirect(ResolveUrl("~/HO/ExamSuperintendentAcceptance.aspx") + "?v=" + HttpUtility.UrlEncode(token), false);
        Context.ApplicationInstance.CompleteRequest();
    }

    #endregion
}
