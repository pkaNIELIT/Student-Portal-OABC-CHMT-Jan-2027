using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web;

public partial class ExamSuperintendentAcceptance : System.Web.UI.Page
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    Int32 loginUserNo = 0;

    // Same course id the RC dashboard uses when it loads the state list (course_wise_state.course_id).
    private const int CourseIdForStates = 7;

    // ---------------------------------------------------------------------------------------------
    // AUTO SAVE + PREFILL SETTINGS
    // ---------------------------------------------------------------------------------------------
    private const string SubmitText = "Submit & Generate PDF / जमा करें और PDF बनाएँ";
    private const string ReSubmitText = "Re-Submit & Generate PDF / पुनः जमा करें और PDF बनाएँ";
    private const int AutoSaveSeconds = 15;                       // draft is saved every 15 seconds (allowed range 10-20)
    // JSON copy of every submit is saved under <JsonBasePath>\YYYY\MMM\RC_Name\City_Code\Venue_Code\
    // YYYY and MMM are NOT fixed here any more: they are the Exam Year / Exam Month that the RC selected on
    // RC_ExamCentreDashboard.aspx (stored in Exam_Venues.Exam_Year / Exam_Month when the venue was created).
    private static readonly string[] MonthAbbr = { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };
    private const string JsonBasePath = @"E:\ESConsentForm\JSON";
    private const string AcceptancePkColumn = "ID";                // primary key column of dbo.Venue_ES_Acceptance (table column is ID; the stored procedure aliases it as acceptance_id)

    // ---------------------------------------------------------------------------------------------
    // SECTION 13 – single venue capacity (matches the ASPX table and the PDF).
    // FN and AN are mirrored from Maximum Capacity (client + server).
    // ---------------------------------------------------------------------------------------------
    private const int MinDays = 1;
    private const int MaxDays = 1;           // single capacity row only

    // telephone rule = up to 14 digits and ONE optional hyphen in between (not first / last).
    private const int PhoneMaxDigits = 14;
    private static readonly Regex PhoneRegex = new Regex(@"^[0-9]+(-[0-9]+)?$", RegexOptions.Compiled);

    // One row of section 14
    public class DayRow
    {
        public int DayNo { get; set; }
        public string Label { get; set; }
        public string Fn { get; set; }
        public string An { get; set; }
    }

    // shape of the auto-saved draft (f = field values by control ID, d = day rows [FN, AN])
    public class DraftPayload
    {
        public Dictionary<string, string> f;
        public List<List<string>> d;
    }

    private class ReqField
    {
        public WebControl Control;
        public string Label;
        public int MaxLength;   // 0 = no length check
        public bool Optional;   // true = may stay empty (length is still checked when filled)
    }

    private int RcId
    {
        get { object o = ViewState["RcId"]; return o == null ? 0 : (int)o; }
        set { ViewState["RcId"] = value; }
    }
    // Regional Center name from the venue record (no longer shown on the form; still saved in rc_name)
    private string RcNameFromVenue
    {
        get { object o = ViewState["RcNameFromVenue"]; return o == null ? "" : (string)o; }
        set { ViewState["RcNameFromVenue"] = value; }
    }
    // values from the venue record used for the JSON folder / file name
    private string RcNameRaw
    {
        get { object o = ViewState["RcNameRaw"]; return o == null ? "" : (string)o; }
        set { ViewState["RcNameRaw"] = value; }
    }
    private string CityCodeFromVenue
    {
        get { object o = ViewState["CityCodeFromVenue"]; return o == null ? "" : (string)o; }
        set { ViewState["CityCodeFromVenue"] = value; }
    }
    private string VenueCodeFromVenue
    {
        get { object o = ViewState["VenueCodeFromVenue"]; return o == null ? "" : (string)o; }
        set { ViewState["VenueCodeFromVenue"] = value; }
    }
    // Exam Year / Exam Month chosen on RC_ExamCentreDashboard (read from the venue record) -> JSON folders YYYY and MMM
    private int ExamYearFromVenue
    {
        get { object o = ViewState["ExamYearFromVenue"]; return o == null ? 0 : (int)o; }
        set { ViewState["ExamYearFromVenue"] = value; }
    }
    private int ExamMonthFromVenue
    {
        get { object o = ViewState["ExamMonthFromVenue"]; return o == null ? 0 : (int)o; }
        set { ViewState["ExamMonthFromVenue"] = value; }
    }
    // ES mobile / e-mail of the venue record: they fill the NON-EDITABLE boxes 6.4 and 6.5 (kept in ViewState so they can be re-applied on every request)
    private string EsPhoneFromVenue
    {
        get { object o = ViewState["EsPhoneFromVenue"]; return o == null ? "" : (string)o; }
        set { ViewState["EsPhoneFromVenue"] = value; }
    }
    private string EsEmailFromVenue
    {
        get { object o = ViewState["EsEmailFromVenue"]; return o == null ? "" : (string)o; }
        set { ViewState["EsEmailFromVenue"] = value; }
    }
    private string EsNameFromVenue
    {
        get { object o = ViewState["EsNameFromVenue"]; return o == null ? "" : (string)o; }
        set { ViewState["EsNameFromVenue"] = value; }
    }

    // Every email / phone / mobile / telephone box the user types has a "re-enter" box; both must match to be accepted.
    // (ES mobile and ES email of section 4 are read-only values from the venue record, so they have no re-enter box.)
    // Section 6 contact number and email (6.4 / 6.5) are read-only values from the venue record, so they have no re-enter box either.
    // Section 7 contact number and email keep their re-enter box.
    // ConfirmPairs() and ConfirmLabels() MUST stay in the same order.
    private Control[][] ConfirmPairs()
    {
        return new Control[][]
        {
            new Control[]{ txtTelAltMobile, txtTelAltMobileConfirm },       // 4.5
            new Control[]{ txtTelWhatsapp, txtTelWhatsappConfirm },         // 4.6
            new Control[]{ txtTelAltEmail, txtTelAltEmailConfirm },         // 4.8
            new Control[]{ txtAesMobile, txtAesMobileConfirm },             // 5.4
            new Control[]{ txtAesAltMobile, txtAesAltMobileConfirm },       // 5.5
            new Control[]{ txtAesWhatsapp, txtAesWhatsappConfirm },         // 5.6
            new Control[]{ txtAesEmail, txtAesEmailConfirm },               // 5.7
            new Control[]{ txtAesAltEmail, txtAesAltEmailConfirm },         // 5.8
            new Control[]{ txtVenuePhone, txtVenuePhoneConfirm },           // 7.4
            new Control[]{ txtVenueEmail, txtVenueEmailConfirm },           // 7.5
            new Control[]{ txtDmContact, txtDmContactConfirm },             // 8.2
            new Control[]{ txtDmEmail, txtDmEmailConfirm },                 // 8.3
            new Control[]{ txtPoliceContact, txtPoliceContactConfirm },     // 9.2
            new Control[]{ txtPoliceEmail, txtPoliceEmailConfirm },         // 9.3
            new Control[]{ txtTopMobile, txtTopMobileConfirm },             // 10.3
            new Control[]{ txtLandlineNo, txtLandlineNoConfirm },           // 10.4
            new Control[]{ txtTopEmail, txtTopEmailConfirm }                // 10.5
        };
    }

    private string[] ConfirmLabels()
    {
        return new string[]
        {
            "4.5 Alternate Mobile of ES", "4.6 WhatsApp Number of ES", "4.8 Alternate Email of ES",
            "5.4 Mobile of AES", "5.5 Alternate Mobile of AES", "5.6 WhatsApp Number of AES", "5.7 Email of AES", "5.8 Alternate Email of AES",
            "7.4 Contact Number", "7.5 Email ID",
            "8.2 District Magistrate Contact Number", "8.3 District Magistrate Email ID",
            "9.2 Police Station Contact Number", "9.3 Police Station Email ID",
            "10.3 Post Office Contact Number", "10.4 Telephone No. (Landline)", "10.5 Post Office Email ID"
        };
    }

    // true when the RC has exactly ONE state (state is prefilled, shown in ONE read-only box, no dropdown)
    private bool SingleState
    {
        get { object o = ViewState["SingleState"]; return o != null && (bool)o; }
        set { ViewState["SingleState"] = value; }
    }

    #region Auto save (draft) - runs BEFORE the page is built

    // The browser posts the draft as raw JSON to this same page with the header X-Autosave: 1.
    // It is answered here and the normal page is never built.
    protected void Page_PreInit(object sender, EventArgs e)
    {
        Response.AddHeader("X-Frame-Options", "SAMEORIGIN");
        Response.AddHeader("X-Content-Type-Options", "nosniff");
        ViewStateUserKey = Session.SessionID;
        if (Request.HttpMethod == "POST" && Request.Headers["X-Autosave"] == "1")
            HandleAutoSave();
    }

    private void HandleAutoSave()
    {
        int status = 200;
        string json;
        try
        {
            int venueId = ResolveVenueId();
            object verified = Session["VerifiedVenueId"];
            if (venueId <= 0 || verified == null || verified.ToString() != venueId.ToString())
            {
                status = 401;
                json = "{\"ok\":false,\"msg\":\"expired\"}";
            }
            else
            {
                string body;
                using (StreamReader sr = new StreamReader(Request.InputStream, Encoding.UTF8))
                    body = sr.ReadToEnd();

                if (string.IsNullOrWhiteSpace(body) || body.Length > 200000)
                {
                    status = 400;
                    json = "{\"ok\":false,\"msg\":\"bad request\"}";
                }
                else
                {
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    js.MaxJsonLength = 400000;
                    DraftPayload p = js.Deserialize<DraftPayload>(body);

                    // keep only well-formed keys / short values, at most MaxDays day rows
                    DraftPayload clean = new DraftPayload { f = new Dictionary<string, string>(), d = new List<List<string>>() };
                    if (p != null && p.f != null)
                    {
                        foreach (KeyValuePair<string, string> kv in p.f)
                        {
                            if (clean.f.Count >= 300) break;
                            if (kv.Key == null || !Regex.IsMatch(kv.Key, "^[A-Za-z0-9_]{1,40}$")) continue;
                            string v = kv.Value ?? "";
                            if (v.Length > 1000) v = v.Substring(0, 1000);
                            clean.f[kv.Key] = v;
                        }
                    }
                    if (p != null && p.d != null)
                    {
                        foreach (List<string> row in p.d)
                        {
                            if (clean.d.Count >= MaxDays) break;
                            string fn = row != null && row.Count > 0 ? DigitsOnly(row[0], 4) : "";
                            string an = row != null && row.Count > 1 ? DigitsOnly(row[1], 4) : "";
                            clean.d.Add(new List<string> { fn, an });
                        }
                    }

                    SaveDraft(venueId, js.Serialize(clean));
                    json = "{\"ok\":true,\"t\":\"" + DateTime.Now.ToString("hh:mm:ss tt") + "\"}";
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance autosave: " + ex);
            status = 500;
            json = "{\"ok\":false,\"msg\":\"error\"}";
        }

        Response.Clear();
        Response.TrySkipIisCustomErrors = true;
        Response.StatusCode = status;
        Response.ContentType = "application/json";
        Response.Write(json);
        Response.End();   // the normal page is not built for an auto-save request
    }

    private void SaveDraft(int venueId, string json)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"IF EXISTS (SELECT 1 FROM dbo.Venue_ES_Acceptance_Draft WHERE venue_id = @v)
                  UPDATE dbo.Venue_ES_Acceptance_Draft SET draft_json = @j, updated_on = GETDATE() WHERE venue_id = @v;
              ELSE
                  INSERT INTO dbo.Venue_ES_Acceptance_Draft (venue_id, draft_json, updated_on) VALUES (@v, @j, GETDATE());", conn))
        {
            cmd.Parameters.AddWithValue("@v", venueId);
            cmd.Parameters.Add("@j", SqlDbType.NVarChar, -1).Value = json;
            conn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    private void DeleteDraft(int venueId)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Venue_ES_Acceptance_Draft WHERE venue_id = @v", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance DeleteDraft: " + ex.Message);
        }
    }

    private bool TryGetDraft(int venueId, out string json)
    {
        json = null;
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 draft_json FROM dbo.Venue_ES_Acceptance_Draft WHERE venue_id = @v", conn))
        {
            cmd.Parameters.AddWithValue("@v", venueId);
            conn.Open();
            object o = cmd.ExecuteScalar();
            if (o == null || o == DBNull.Value) return false;
            json = o.ToString();
            return !string.IsNullOrWhiteSpace(json);
        }
    }

    // All fields the user can edit (control ID -> control). Used for auto save AND for prefill.
    // (Read-only boxes that come from the venue record are NOT here: they are always prefilled from the venue.)
    private Dictionary<string, Control> DraftControls()
    {
        Control[] all = new Control[]
        {
            // 3, 4
            txtNielitRcNameComm,
            txtEsName, txtEsDesignation, txtEsIdCardName, txtEsIdCardNumber, txtTelAltMobile, txtTelWhatsapp, txtTelAltEmail,
            // 5 AES
            txtAesName, txtAesDesignation, txtAesIdCardName, txtAesIdCardNumber, txtAesMobile, txtAesAltMobile, txtAesWhatsapp, txtAesEmail, txtAesAltEmail,
            // 6 dispatch address
            txtCommEsName, txtCommDesignation, txtCommOrgName, txtCommPhone, txtCommEmail, txtCommAddress, txtCommAddress2, txtCommLandmark,
            ddlVenueStatus, txtVenueStatusOther, txtCommPincode, ddlCommState, ddlCommDistrict, txtCommFullAddress,
            // 7 venue
            chkSameAsComm,
            txtVenueEsName, txtVenueDesignation, txtVenueOrgName, txtVenuePhone, txtVenueEmail, txtVenueAddress, txtVenueAddress2, txtVenueLandmark,
            txtVenuePincode, ddlVenueState, ddlVenueDistrict, txtVenueFullAddress,
            // 8 district magistrate
            txtDmName, txtDmContact, txtDmEmail, txtDmOfficeAddress, txtDmAddress2, txtDmCity, txtDmPincode, ddlDmState, ddlDmDistrict,
            // 9 police station
            txtPoliceName, txtPoliceContact, txtPoliceEmail, txtPoliceAddress, txtPoliceAddress2, txtPoliceCity, txtPolicePincode, ddlPoliceState, ddlPoliceDistrict,
            // 10 post office
            txtTopName, txtPostOfficeBooking, txtTopMobile, txtLandlineNo, txtTopEmail, txtTopAddress, txtTopAddress2, txtTopCity, txtTopPincode, ddlTopState, ddlTopDistrict,
            // 12 bank
            txtBankAcHolderName, txtBankPanNumber, ddlAccountType, txtBankAccountNumber, txtBankName, txtBankBranchName, txtBankIfscCode,
            // 13, 14
            txtMaxCapacity, txtFnCandidates, txtAnCandidates,
            chkUndertaking1, chkUndertaking2, txtUndertakingName, txtUndertakingPlace, txtUndertakingDate
        };
        Dictionary<string, Control> d = new Dictionary<string, Control>();
        foreach (Control c in all) d[c.ID] = c;
        foreach (Control[] pr in ConfirmPairs()) d[pr[1].ID] = pr[1];   // re-enter boxes are auto-saved too
        return d;
    }

    // Gives the browser the list of fields to auto save (control ID -> client ID) and the interval.
    protected void Page_PreRender(object sender, EventArgs e)
    {
        // 6.9: the "Others" box is visible only while "Others" is selected
        bool others = ddlVenueStatus.SelectedValue == "Others";
        divVenueStatusOther.Style["display"] = others ? "block" : "none";
        if (!others) txtVenueStatusOther.Text = "";

        // 6.11 / 7.10: on first load keep a restored (possibly edited) address; on postback rebuild if its source changed
        SyncFullAddresses(!IsPostBack);

        Dictionary<string, string> v = new Dictionary<string, string>();
        Dictionary<string, string> c = new Dictionary<string, string>();
        foreach (KeyValuePair<string, Control> kv in DraftControls())
        {
            if (kv.Value is CheckBox) c[kv.Key] = kv.Value.ClientID;
            else v[kv.Key] = kv.Value.ClientID;
        }
        Dictionary<string, object> cfg = new Dictionary<string, object>();
        cfg["v"] = v; cfg["c"] = c; cfg["sec"] = AutoSaveSeconds;
        ClientScript.RegisterStartupScript(GetType(), "autosaveCfg",
            "var ASF=" + new JavaScriptSerializer().Serialize(cfg) + ";", true);
    }

    #endregion

    private int ResolveVenueId()
    {
        int venueId = 0;
        string token = Request.QueryString["v"];
        if (!string.IsNullOrEmpty(token))
        {
            if (!int.TryParse(token, out venueId))
            {
                string plain = EncryptDecrypt.DecryptString(token);
                int.TryParse(plain, out venueId);
            }
        }
        return venueId;
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        loginUserNo = Convert.ToInt32(Session["UserID"]);
        if (!IsPostBack)
        {
            string token = Request.QueryString["v"];
            int venueId = ResolveVenueId();

            // The form opens only after the OTP check of ExamCentreConsent.aspx (email + SMS) for THIS venue.
            object verifiedVenue = Session["VerifiedVenueId"];
            bool verified = venueId > 0 && verifiedVenue != null && verifiedVenue.ToString() == venueId.ToString();

            if (!verified)
            {
                string back = "~/HO/ExamCentreConsent.aspx" +
                    (string.IsNullOrEmpty(token) ? "" : "?v=" + HttpUtility.UrlEncode(token));
                Response.Redirect(back, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            hdnVenueId.Value = venueId.ToString();

            // City/centre, Regional Center name, ES mobile and ES email come from the saved venue record.
            LoadVenuePrefillData(venueId);

            // STATE / DISTRICT drop downs (stored procedures)
            BindAllStates();

            // point 1 (NIELIT Regional Centre) and section 6 (ES name, phone, email) are prefilled from the venue record.
            PrefillFromVenueRecord();

            // "Same as section 6" is ticked by default -> section 7 starts as a locked copy of section 6.
            if (chkSameAsComm.Checked) { CopyCommToVenue(); SetVenueLock(true); }

            // SECTION 14 – single capacity (no multi-day repeater)
            // Capacity fields start empty; prefilled from draft / last save in LoadPreviousData.

            // if this venue already has an auto-saved draft or a submitted form, the form opens prefilled.
            LoadPreviousData(venueId);

            // whatever is still empty after the draft / last saved form was restored (e.g. forms saved before these
            // fields existed) is filled again from the venue record; point 1 always shows the Regional Centre of the venue.
            PrefillFromVenueRecord();
            if (chkSameAsComm.Checked) { CopyCommToVenue(); SetVenueLock(true); }

            // values for the "Download Blank Form" PDF (ExamSuperintendentAcceptance_Pdf.aspx?mode=blank):
            // City Name, Centre Code and NIELIT Regional Centre exactly as they are prefilled on this form.
            Session["BlankPrefill_" + venueId.ToString()] = new string[] { txtCityName.Text.Trim(), txtCentreCode.Text.Trim(), txtNielitRcNameComm.Text.Trim() };

            // first time = "Submit & Generate PDF"; once the form was submitted (any time) = "Re-Submit & Generate PDF".
            btnSubmit.Text = HasSubmittedBefore(venueId) ? ReSubmitText : SubmitText;

            // "Version-<roman numeral>" under the heading (screen only, never printed in the PDF)
            ShowVersion(venueId);
        }
        else
        {
            int postVenueId = ResolveVenueId();
            object postVerified = Session["VerifiedVenueId"];
            if (postVenueId <= 0 || postVerified == null || postVerified.ToString() != postVenueId.ToString())
            {
                string postToken = Request.QueryString["v"];
                Response.Redirect("~/HO/ExamCentreConsent.aspx" +
                    (string.IsNullOrEmpty(postToken) ? "" : "?v=" + HttpUtility.UrlEncode(postToken)), false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            hdnVenueId.Value = postVenueId.ToString();

            // 6.1, 6.4 and 6.5 are non-editable: whatever the browser posts, they are set again from the venue record.
            LockVenueDerivedFields();
        }

        // The consent-PDF box needs the venue on EVERY request (it hides itself until the first submit).
        int panelVenueId;
        if (int.TryParse(hdnVenueId.Value, out panelVenueId))
            ucConsentUpload.VenueId = panelVenueId;
    }

    #region Submit / Clear

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        LockVenueDerivedFields();

        // Section 6 "Same as section 5": make sure section 6 holds the latest section 5 values before validating / saving.
        if (chkSameAsComm.Checked)
        {
            CopyCommToVenue();
            SetVenueLock(true);
        }

        SyncFullAddresses(false);

        string validationMessage = ValidateForm();

        if (!string.IsNullOrEmpty(validationMessage))
        {
            ShowError(validationMessage);
            return;
        }

        int venueId = Convert.ToInt32(hdnVenueId.Value);

        // who is submitting - ES or RC (taken from the OTP that was entered on ExamCentreConsent.aspx)
        SubmitterInfo who = ResolveSubmitter(venueId);

        // Section 14: single capacity row (Maximum Capacity drives FN and AN).
        SyncCapacityFromMax();
        List<DayRow> days = ReadCapacityAsDays();
        List<KeyValuePair<string, object>> values = BuildSaveValues(venueId, days);

        // user already has a saved form and changed NOTHING -> no new row, just generate the PDF again.
        int savedId;
        Dictionary<string, string> saved = null;
        try { saved = GetLatestSaved(venueId, out savedId); }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance GetLatestSaved: " + ex.Message);
            saved = null; savedId = 0;
        }

        if (saved != null && savedId > 0 && IsSameAsSaved(values, saved))
        {
            SaveSubmitJson(venueId, savedId, values, true, who);
            FinishAndRedirect(venueId, savedId, true);
            return;
        }

        // Something is new / edited (or first submit) -> a NEW row is inserted.
        int newId = InsertAcceptance(values, who);

        if (newId > 0)
        {
            SaveSubmitJson(venueId, newId, values, false, who);
            FinishAndRedirect(venueId, newId, false);
        }
        else
            ShowError("Something went wrong while saving. Please try again.");
    }

    #region NEW: JSON copy of every Submit / Re-Submit

    // Saves the submitted values as a JSON file:
    //   <JsonBasePath>\YYYY\MMM\RC_Name\City_Code\Venue_Code\YYYY_MMM_RC_City_Venue_<yyyyMMdd>_<HHmmss>.json
    //   YYYY / MMM (e.g. 2027 / JAN, JUL) = Exam Year / Exam Month selected on RC_ExamCentreDashboard.
    // Missing folders are created. A failure here is only logged: it never stops the submit / PDF flow.
    private void SaveSubmitJson(int venueId, int acceptanceId, List<KeyValuePair<string, object>> values, bool unchanged, SubmitterInfo who)
    {
        try
        {
            // Year (YYYY) and month (MMM) = what the RC selected on RC_ExamCentreDashboard (stored on the venue record).
            string yyyy, mmm;
            if (!TryGetExamPeriod(venueId, out yyyy, out mmm))
                throw new InvalidOperationException("Exam Year / Exam Month not found for venue_id " + venueId + " - JSON not saved.");

            string rc = SafeName(RcNameRaw, "RC");
            string city = SafeName(CityCodeFromVenue, "CITY");
            string venue = SafeName(VenueCodeFromVenue, "VENUE");

            string folder = Path.Combine(JsonBasePath, yyyy, mmm, rc, city, venue);
            Directory.CreateDirectory(folder);   // creates every missing level, no error if it already exists

            DateTime now = DateTime.Now;
            string fileName = yyyy + "_" + mmm + "_" + rc + "_" + city + "_" + venue + "_" +
                              now.ToString("yyyyMMdd") + "_" + now.ToString("HHmmss") + ".json";

            Dictionary<string, object> data = new Dictionary<string, object>();
            data["acceptance_id"] = acceptanceId;
            data["created_by"] = who.CreatedBy;                                   // RC / ES name (same as the table column)
            data["filled_by_type"] = who.Type;                                    // "ES" / "RC"
            data["filled_by_name"] = who.Name;
            data["filled_by_user_no"] = who.UserNo > 0 ? (object)who.UserNo : null;  // RC USER_NO (null for ES)
            data["otp_log_id"] = who.LogId > 0 ? (object)who.LogId : null;        // Exam_Venue_OTP_Log.Log_ID
            data["exam_year"] = yyyy;
            data["exam_month"] = mmm;
            data["venue_code"] = VenueCodeFromVenue;
            data["city_code"] = CityCodeFromVenue;
            data["submit_type"] = unchanged ? "Re-Submit (no change)" : (btnSubmit.Text == ReSubmitText ? "Re-Submit" : "Submit");
            data["saved_on"] = now.ToString("yyyy-MM-dd HH:mm:ss");
            foreach (KeyValuePair<string, object> kv in values)
                data[kv.Key] = (kv.Value == null || kv.Value == DBNull.Value) ? null : kv.Value;

            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            File.WriteAllText(Path.Combine(folder, fileName), js.Serialize(data), new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance SaveSubmitJson: " + ex);
        }
    }

    // ---------------------------------------------------------------------------------------------
    // WHO FILLED THE FORM (ES or RC)
    // ExamCentreConsent.aspx sends the ES and the RC DIFFERENT OTPs, so the OTP that was typed tells who is filling the form.
    // It leaves Session["OtpVerifiedBy"] ("ES" / "RC") and Session["OtpLogId"] (Exam_Venue_OTP_Log.Log_ID).
    // The name comes from that log row: ES_Name for "ES", RC_Name (RC user of URM_USER_MASTER) for "RC".
    // Saved by USP_InsertExamSuperintendentAcceptance into Venue_ES_Acceptance.filled_by_type / filled_by_name / filled_by_user_no / otp_log_id
    // ---------------------------------------------------------------------------------------------
    private class SubmitterInfo
    {
        public string Type = "";     // "ES" or "RC" ("" = could not be found)
        public string Name = "";
        public int UserNo = 0;       // RC_User_No (only for RC)
        public int LogId = 0;

        // Value for Venue_ES_Acceptance.created_by = the RC / ES name (from Exam_Venue_OTP_Log, decided by the OTP entered).
        // Falls back to the type ("ES" / "RC") if the name is empty; "" = unknown (saved as NULL). Max 100 chars (SP parameter size).
        public string CreatedBy
        {
            get
            {
                string v = (Name ?? "").Trim();
                if (v == "") v = (Type ?? "").Trim();
                return v.Length > 100 ? v.Substring(0, 100) : v;
            }
        }
    }

    private SubmitterInfo ResolveSubmitter(int venueId)
    {
        SubmitterInfo who = new SubmitterInfo();
        try
        {
            int logId = 0;
            if (Session["OtpLogId"] != null) int.TryParse(Session["OtpLogId"].ToString(), out logId);
            string by = (Session["OtpVerifiedBy"] as string ?? "").Trim().ToUpperInvariant();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string esName = "", rcName = "", lastBy = "";
                int rcUser = 0, foundLog = 0;

                // 1) the log row of the OTP that opened this form (must belong to THIS venue)
                // 2) otherwise the latest verified log row of this venue
                string[] sqls =
                {
                    @"SELECT TOP 1 Log_ID, ES_Name, RC_Name, RC_User_No, Last_Verified_By FROM Exam_Venue_OTP_Log
                      WHERE Log_ID = @l AND Venue_ID = @v",
                    @"SELECT TOP 1 Log_ID, ES_Name, RC_Name, RC_User_No, Last_Verified_By FROM Exam_Venue_OTP_Log
                      WHERE Venue_ID = @v AND Last_Verified_By IS NOT NULL ORDER BY Last_Verified_On DESC, Log_ID DESC"
                };
                for (int i = 0; i < sqls.Length && foundLog == 0; i++)
                {
                    if (i == 0 && logId <= 0) continue;
                    using (SqlCommand cmd = new SqlCommand(sqls[i], conn))
                    {
                        cmd.Parameters.AddWithValue("@v", venueId);
                        if (i == 0) cmd.Parameters.AddWithValue("@l", logId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                            if (r.Read())
                            {
                                int.TryParse(DbString(r["Log_ID"]), out foundLog);
                                esName = DbString(r["ES_Name"]);
                                rcName = DbString(r["RC_Name"]);
                                int.TryParse(DbString(r["RC_User_No"]), out rcUser);
                                lastBy = DbString(r["Last_Verified_By"]).ToUpperInvariant();
                            }
                    }
                }

                if (foundLog > 0)
                {
                    who.LogId = foundLog;
                    if (by != "ES" && by != "RC") by = lastBy;          // session value missing -> use the log row
                    if (by == "RC") { who.Type = "RC"; who.Name = rcName; who.UserNo = rcUser; }
                    else if (by == "ES") { who.Type = "ES"; who.Name = esName; }
                }
            }

            if (who.Type == "ES" && who.Name == "") who.Name = EsNameFromVenue;   // fall back to the venue record's ES name
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance ResolveSubmitter: " + ex.Message);
        }
        return who;
    }

    // Year -> "YYYY", month -> "JAN".."DEC". Source: the venue record (Exam_Venues.Exam_Year / Exam_Month, written from the
    // RC dashboard selection). The ES opens this page from the e-mailed link, so the RC's dashboard session is normally not
    // available here; the venue record carries the same value. Fallbacks: the page's ViewState, then the dashboard session.
    private bool TryGetExamPeriod(int venueId, out string yyyy, out string mmm)
    {
        yyyy = ""; mmm = "";
        int y = ExamYearFromVenue, m = ExamMonthFromVenue;

        if (y < 1900 || m < 1 || m > 12)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 Exam_Year, Exam_Month FROM Exam_Venues WHERE venue_id = @v", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                    if (r.Read())
                    {
                        int.TryParse(DbString(r["Exam_Year"]), out y);
                        int.TryParse(DbString(r["Exam_Month"]), out m);
                    }
            }
        }

        if (y < 1900 || m < 1 || m > 12)   // last fallback: same session keys the RC dashboard sets on "Show"
        {
            if (Session["exam_year"] != null) int.TryParse(Session["exam_year"].ToString(), out y);
            if (Session["exam_month"] != null) int.TryParse(Session["exam_month"].ToString(), out m);
        }

        if (y < 1900 || m < 1 || m > 12) return false;
        yyyy = y.ToString("0000");
        mmm = MonthAbbr[m - 1];
        return true;
    }

    // Makes a value safe for a folder / file name (invalid characters and spaces -> underscore).
    private string SafeName(string value, string fallback)
    {
        string s = (value ?? "").Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        s = Regex.Replace(s, @"\s+", "_").Trim('_', '.');
        return s == "" ? fallback : s;
    }

    #endregion

    // true when this venue has at least one submitted form (the button then reads "Re-Submit & Generate PDF")
    private bool HasSubmittedBefore(int venueId)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Venue_ES_Acceptance WHERE venue_id = @v", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance HasSubmittedBefore: " + ex.Message);
            return false;
        }
    }

    // No PDF preview on this page. Same flow as the older version: after Submit / Re-Submit the user goes to ConsentUpload.aspx,
    // which starts the PDF download automatically (dl=1) and shows the UPLOAD box for the signed form.
    // (&same=1 = nothing was changed, so no new version was saved.)
    private void FinishAndRedirect(int venueId, int acceptanceId, bool unchanged)
    {
        // Remember that Submit was clicked: from now on the upload box is shown for this venue.
        ConsentUploadPanel.RecordSubmit(venueId, acceptanceId);

        // The submitted data is now the saved version, the auto-saved draft is no longer needed.
        DeleteDraft(venueId);

        string venueToken = EncryptDecrypt.EncryptString(venueId.ToString());
        Response.Redirect("~/HO/ConsentUpload.aspx?v=" + HttpUtility.UrlEncode(venueToken) +
                          "&id=" + acceptanceId + "&dl=1" + (unchanged ? "&same=1" : ""), false);
        Context.ApplicationInstance.CompleteRequest();
    }

    #region NEW: Version-<roman numeral>

    // Version = number of the latest SAVED row of this venue (Venue_ES_Acceptance.version_no).
    // It goes up only when a Re-Submit saved a CHANGED form; a Re-Submit without any change does not create a version.
    // Shown on the screen only. ExamSuperintendentAcceptance_Pdf.aspx never prints it.
    private void ShowVersion(int venueId)
    {
        int v = 0;
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                try
                {
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT ISNULL(MAX(version_no), 0) AS v, COUNT(1) AS c FROM dbo.Venue_ES_Acceptance WHERE venue_id = @v", conn))
                    {
                        cmd.Parameters.AddWithValue("@v", venueId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                            if (r.Read()) { v = Convert.ToInt32(r["v"]); if (v <= 0) v = Convert.ToInt32(r["c"]); }
                    }
                }
                catch (SqlException)
                {
                    // version_no column not created yet -> number of saved rows
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Venue_ES_Acceptance WHERE venue_id = @v", conn))
                    {
                        cmd.Parameters.AddWithValue("@v", venueId);
                        v = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance ShowVersion: " + ex.Message);
        }

        lblVersion.Visible = v > 0;
        lblVersion.Text = v > 0 ? "Version-" + ToRoman(v) : "";
    }

    private static string ToRoman(int n)
    {
        if (n <= 0) return "";
        int[] val = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        string[] sym = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < val.Length; i++)
            while (n >= val[i]) { sb.Append(sym[i]); n -= val[i]; }
        return sb.ToString();
    }

    #endregion

    // Every value sent to USP_InsertExamSuperintendentAcceptance (parameter name WITHOUT '@' -> value).
    // The same list is compared with the last saved row to find out whether anything was edited.
    private List<KeyValuePair<string, object>> BuildSaveValues(int venueId, List<DayRow> days)
    {
        NormalizeFormValues();

        List<KeyValuePair<string, object>> p = new List<KeyValuePair<string, object>>();
        Action<string, object> add = delegate (string k, object v) { p.Add(new KeyValuePair<string, object>(k, v)); };

        add("venue_id", venueId);

        // Sections 1-2 (CITY NAME and CENTRE CODE are 2 boxes; the column stores "CITY - CODE")
        add("city_name_centre_code", (txtCityName.Text.Trim() + " - " + txtCentreCode.Text.Trim()).ToUpperInvariant());
        add("rc_name", EmptyToDbNull(RcNameFromVenue));

        // Section 3
        add("nielit_rc_name", EmptyToDbNull(txtNielitRcNameComm.Text));

        // Section 4 - ES details
        add("es_master_name", EmptyToDbNull(EsNameFromVenue));        // name stored in the venue record (not shown on the form)
        add("es_name", txtEsName.Text.Trim());                         // 4.1 typed by the user (max 100)
        add("es_designation", txtEsDesignation.Text.Trim());           // 4.2
        add("es_id_card_name_number", EmptyToDbNull(CombineIdCardDetails(txtEsIdCardName.Text, txtEsIdCardNumber.Text)));   // 4.3
        add("es_mobile", EmptyToDbNull(txtTelMobile.Text));            // 4.4
        add("es_alt_mobile", EmptyToDbNull(txtTelAltMobile.Text));     // 4.5
        add("es_whatsapp", EmptyToDbNull(txtTelWhatsapp.Text));        // 4.6
        add("es_email", EmptyToDbNull(txtTelEmail.Text));              // 4.7
        add("es_alt_email", EmptyToDbNull(txtTelAltEmail.Text));       // 4.8

        // Section 5 - AES details
        add("aes_name", EmptyToDbNull(txtAesName.Text));
        add("aes_designation", EmptyToDbNull(txtAesDesignation.Text));
        add("aes_id_card_name_number", EmptyToDbNull(CombineIdCardDetails(txtAesIdCardName.Text, txtAesIdCardNumber.Text)));
        add("aes_mobile", EmptyToDbNull(txtAesMobile.Text));
        add("aes_alt_mobile", EmptyToDbNull(txtAesAltMobile.Text));
        add("aes_whatsapp", EmptyToDbNull(txtAesWhatsapp.Text));
        add("aes_email", EmptyToDbNull(txtAesEmail.Text));
        add("aes_alt_email", EmptyToDbNull(txtAesAltEmail.Text));

        // Section 6 - address where the examination material is to be dispatched
        add("dispatch_contact_person", EmptyToDbNull(txtCommEsName.Text));
        add("dispatch_designation", EmptyToDbNull(txtCommDesignation.Text));
        add("dispatch_exam_center_name", EmptyToDbNull(txtCommOrgName.Text));
        add("dispatch_contact_number", EmptyToDbNull(txtCommPhone.Text));
        add("dispatch_email", EmptyToDbNull(txtCommEmail.Text));
        add("dispatch_address1", EmptyToDbNull(txtCommAddress.Text));
        add("dispatch_address2", EmptyToDbNull(txtCommAddress2.Text));
        add("dispatch_landmark", EmptyToDbNull(txtCommLandmark.Text));
        add("dispatch_venue_status", EmptyToDbNull(VenueStatusForSave()));   // "Others" is saved as "Others - <typed text>"
        add("dispatch_city", "");                                    // City removed from 6.10 (sent empty so the procedure is unchanged)
        add("dispatch_state", EmptyToDbNull(SelText(ddlCommState)));
        add("dispatch_district", EmptyToDbNull(SelText(ddlCommDistrict)));
        add("dispatch_pincode", EmptyToDbNull(txtCommPincode.Text));
        add("dispatch_complete_address", EmptyToDbNull(txtCommFullAddress.Text));   // 6.11

        // Section 7 - venue where the examination would be held
        add("venue_contact_person", EmptyToDbNull(txtVenueEsName.Text));
        add("venue_designation", EmptyToDbNull(txtVenueDesignation.Text));
        add("venue_exam_center_name", EmptyToDbNull(txtVenueOrgName.Text));
        add("venue_contact_number", EmptyToDbNull(txtVenuePhone.Text));
        add("venue_email", EmptyToDbNull(txtVenueEmail.Text));
        add("venue_address1", EmptyToDbNull(txtVenueAddress.Text));
        add("venue_address2", EmptyToDbNull(txtVenueAddress2.Text));
        add("venue_landmark", EmptyToDbNull(txtVenueLandmark.Text));
        add("venue_city", "");                                       // City removed from 7.9
        add("venue_state", EmptyToDbNull(SelText(ddlVenueState)));
        add("venue_district", EmptyToDbNull(SelText(ddlVenueDistrict)));
        add("venue_pincode", EmptyToDbNull(txtVenuePincode.Text));
        add("venue_complete_address", EmptyToDbNull(txtVenueFullAddress.Text));     // 7.10

        // Section 8 - District Magistrate
        add("dm_contact_person", EmptyToDbNull(txtDmName.Text));
        add("dm_contact_number", EmptyToDbNull(txtDmContact.Text));
        add("dm_email", EmptyToDbNull(txtDmEmail.Text));
        add("dm_address1", EmptyToDbNull(txtDmOfficeAddress.Text));
        add("dm_address2", EmptyToDbNull(txtDmAddress2.Text));
        add("dm_city", EmptyToDbNull(txtDmCity.Text));
        add("dm_state", EmptyToDbNull(SelText(ddlDmState)));
        add("dm_district", EmptyToDbNull(SelText(ddlDmDistrict)));
        add("dm_pincode", EmptyToDbNull(txtDmPincode.Text));

        // Section 9 - Police Station
        add("police_contact_person", EmptyToDbNull(txtPoliceName.Text));
        add("police_contact_number", EmptyToDbNull(txtPoliceContact.Text));
        add("police_email", EmptyToDbNull(txtPoliceEmail.Text));
        add("police_address1", EmptyToDbNull(txtPoliceAddress.Text));
        add("police_address2", EmptyToDbNull(txtPoliceAddress2.Text));
        add("police_city", EmptyToDbNull(txtPoliceCity.Text));
        add("police_state", EmptyToDbNull(SelText(ddlPoliceState)));
        add("police_district", EmptyToDbNull(SelText(ddlPoliceDistrict)));
        add("police_pincode", EmptyToDbNull(txtPolicePincode.Text));

        // Section 10 - Post Office
        add("po_contact_person", EmptyToDbNull(txtTopName.Text));
        add("po_booking_office", EmptyToDbNull(txtPostOfficeBooking.Text));
        add("po_contact_number", EmptyToDbNull(txtTopMobile.Text));
        add("po_landline_no", EmptyToDbNull(txtLandlineNo.Text));
        add("po_email", EmptyToDbNull(txtTopEmail.Text));
        add("po_address1", EmptyToDbNull(txtTopAddress.Text));
        add("po_address2", EmptyToDbNull(txtTopAddress2.Text));
        add("po_city", EmptyToDbNull(txtTopCity.Text));
        add("po_state", EmptyToDbNull(SelText(ddlTopState)));
        add("po_district", EmptyToDbNull(SelText(ddlTopDistrict)));
        add("po_pincode", EmptyToDbNull(txtTopPincode.Text));

        // Section 12 - Bank
        add("bank_ac_holder_name", txtBankAcHolderName.Text.Trim());
        add("bank_pan_number", EmptyToDbNull(txtBankPanNumber.Text.ToUpper()));
        add("bank_account_type", EmptyToDbNull(ddlAccountType.SelectedValue));
        add("bank_account_number", txtBankAccountNumber.Text.Trim());
        add("bank_name", EmptyToDbNull(txtBankName.Text));
        add("bank_branch_name", EmptyToDbNull(txtBankBranchName.Text));
        add("bank_ifsc_code", txtBankIfscCode.Text.Trim().ToUpper());

        // Section 13: single capacity (Maximum Capacity drives FN and AN)
        string maxCap = days.Count > 0 ? days[0].Fn : "";
        add("max_capacity", EmptyToDbNull(maxCap));
        add("fn_candidates", EmptyToDbNull(maxCap));
        add("an_candidates", EmptyToDbNull(maxCap));

        // Section 14: both boxes are mandatory, so a saved form always has undertaking_accepted = 1 (the PDF prints both boxes ticked)
        add("undertaking_accepted", chkUndertaking1.Checked && chkUndertaking2.Checked);
        add("undertaking_name", EmptyToDbNull(txtUndertakingName.Text));
        add("undertaking_place", EmptyToDbNull(txtUndertakingPlace.Text));
        add("undertaking_date", EmptyToDbNull(txtUndertakingDate.Text));

        return p;
    }

    private int InsertAcceptance(List<KeyValuePair<string, object>> values, SubmitterInfo who)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_InsertExamSuperintendentAcceptance", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;

            foreach (KeyValuePair<string, object> kv in values)
            {
                // 6.11 / 7.10 are not parameters of the procedure: they are saved by the UPDATE below
                if (kv.Key == "dispatch_complete_address" || kv.Key == "venue_complete_address") continue;
                cmd.Parameters.AddWithValue("@" + kv.Key, kv.Value);
            }

            // who filled this version - saved by the stored procedure together with the row (one transaction)
            cmd.Parameters.AddWithValue("@filled_by_type", EmptyToDbNull(who.Type));
            cmd.Parameters.AddWithValue("@filled_by_name", EmptyToDbNull(who.Name));
            cmd.Parameters.AddWithValue("@filled_by_user_no", who.UserNo > 0 ? (object)who.UserNo : DBNull.Value);
            cmd.Parameters.AddWithValue("@otp_log_id", who.LogId > 0 ? (object)who.LogId : DBNull.Value);

            // Created by = RC name or ES name (from Exam_Venue_OTP_Log, according to the OTP entered) - no more fixed user number
            cmd.Parameters.AddWithValue("@created_by", EmptyToDbNull(who.CreatedBy));

            SqlParameter outParam = new SqlParameter("@NewAcceptanceId", SqlDbType.Int);
            outParam.Direction = ParameterDirection.Output;
            cmd.Parameters.Add(outParam);

            conn.Open();
            using (SqlTransaction tran = conn.BeginTransaction())
            {
                cmd.Transaction = tran;
                cmd.ExecuteNonQuery();
                int newId = Convert.ToInt32(outParam.Value);

                if (newId > 0)
                {
                    using (SqlCommand upd = new SqlCommand(
                        "UPDATE dbo.Venue_ES_Acceptance SET dispatch_complete_address = @d, venue_complete_address = @v WHERE " + AcceptancePkColumn + " = @id", conn, tran))
                    {
                        upd.Parameters.AddWithValue("@d", values.Find(x => x.Key == "dispatch_complete_address").Value);
                        upd.Parameters.AddWithValue("@v", values.Find(x => x.Key == "venue_complete_address").Value);
                        upd.Parameters.AddWithValue("@id", newId);
                        upd.ExecuteNonQuery();
                    }
                }

                tran.Commit();
                return newId;
            }
        }
    }

    protected void btnClear_Click(object sender, EventArgs e)
    {
        // Clear Form = throw away the auto-saved draft; the page reloads with the last SUBMITTED data (or empty if none).
        int venueId;
        if (int.TryParse(hdnVenueId.Value, out venueId)) DeleteDraft(venueId);
        Response.Redirect(Request.Url.ToString(), false);
    }

    private void ShowError(string message)
    {
        lblMessage.ForeColor = Color.Red;
        lblMessage.Text = HttpUtility.HtmlEncode(message);

        ClientScript.RegisterStartupScript(GetType(), "scrollToMessage",
            "(function(){var m=document.getElementById('" + lblMessage.ClientID + "');" +
            "var go=function(){setTimeout(function(){if(m&&m.scrollIntoView){m.scrollIntoView();}},60);};" +
            "if(document.readyState==='complete'){go();}else{window.addEventListener('load',go);}})();", true);
    }

    private void ShowInfo(string message)
    {
        if (!string.IsNullOrEmpty(lblMessage.Text)) return;   // never hide an error
        lblMessage.ForeColor = Color.Green;
        lblMessage.Text = HttpUtility.HtmlEncode(message);
    }

    #endregion

    #region Prefill from venue (CITY NAME, CENTRE CODE, REGIONAL CENTER, MOBILE, EMAIL)

    private void LoadVenuePrefillData(int venueId)
    {
        string fallbackName = Request.QueryString["name"] ?? "";
        string fallbackEmail = Request.QueryString["email"] ?? "";
        string fallbackMobile = Request.QueryString["mobile"] ?? "";

        EsNameFromVenue = fallbackName.ToUpperInvariant();
        txtTelEmail.Text = fallbackEmail;
        txtTelMobile.Text = DigitsOnly(fallbackMobile, 10);

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT v.es_name, v.es_mail, v.es_phone, v.venue_name, v.venue_code, v.City, v.Rc_ID,
                     v.Exam_Month, v.Exam_Year,
                     ec.Code AS city_code, ec.Name AS city_name, rc.Name AS rc_name  
              FROM Exam_Venues v
              LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID
              LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
              WHERE v.venue_id = @venue_id AND v.RC_IsActive = 1", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", venueId);
            conn.Open();
            using (SqlDataReader rdr = cmd.ExecuteReader())
            {
                if (!rdr.Read()) return;

                string esName = DbString(rdr["es_name"]);
                string esMail = DbString(rdr["es_mail"]);
                string esPhone = DbString(rdr["es_phone"]);
                string city = DbString(rdr["City"]);
                string cityName = DbString(rdr["city_name"]);
                string cityCode = DbString(rdr["city_code"]);
                string rcName = DbString(rdr["rc_name"]);

                int rcId;
                if (int.TryParse(DbString(rdr["Rc_ID"]), out rcId)) RcId = rcId;

                if (!string.IsNullOrWhiteSpace(esName)) EsNameFromVenue = esName.ToUpperInvariant();
                if (!string.IsNullOrWhiteSpace(esMail)) txtTelEmail.Text = esMail;
                if (!string.IsNullOrWhiteSpace(esPhone))
                {
                    txtTelMobile.Text = DigitsOnly(esPhone, 10);
                }

                RcNameFromVenue = BuildRcNameDisplay(rcName);
                RcNameRaw = rcName;                                          // JSON folder name
                CityCodeFromVenue = cityCode;                                // JSON folder name
                VenueCodeFromVenue = DbString(rdr["venue_code"]);            // JSON folder / file name

                // Exam Year / Exam Month selected on the RC dashboard (JSON folders YYYY and MMM)
                int exY, exM;
                if (int.TryParse(DbString(rdr["Exam_Year"]), out exY)) ExamYearFromVenue = exY;
                if (int.TryParse(DbString(rdr["Exam_Month"]), out exM)) ExamMonthFromVenue = exM;

                string code = cityCode.Trim().ToUpperInvariant();
                // only the CITY NAME comes here; the centre code has its own box below it.
                string resolvedCity = !string.IsNullOrWhiteSpace(city) ? city : cityName;
                txtCityName.Text = CleanCityName(resolvedCity, code);
                txtCentreCode.Text = code.Length > 5 ? code.Substring(0, 5) : code;
            }
        }
    }

    // Returns the city name only: removes the centre code (and anything after a " - " / "(" separator) if the venue record carries it.
    private string CleanCityName(string city, string centreCode)
    {
        string s = (city ?? "").Trim();
        if (s == "") return "";
        s = Regex.Split(s, @"\s+[-\u2013\u2014]\s+|\s*\(")[0].Trim();
        if (!string.IsNullOrEmpty(centreCode))
        {
            s = Regex.Replace(s, @"[\s\-\u2013(\[]*\b" + Regex.Escape(centreCode) + @"\b[\s)\]]*$", "", RegexOptions.IgnoreCase).Trim();
            s = Regex.Replace(s, @"^\b" + Regex.Escape(centreCode) + @"\b[\s\-\u2013]*", "", RegexOptions.IgnoreCase).Trim();
        }
        return s.Trim(' ', '-', ',').ToUpperInvariant();
    }

    private string BuildRcNameDisplay(string rcName)
    {
        rcName = (rcName ?? "").Trim();
        if (rcName == "") return "";
        if (rcName.StartsWith("NIELIT", StringComparison.OrdinalIgnoreCase)) return rcName;
        return "NIELIT " + rcName;
    }

    #endregion

    #region NEW: Prefill point 1 and sections 6 / 7 from the venue record

    // Point 1  : NAME OF NIELIT REGIONAL CENTRE  <- Regional_Center.Name of the venue's RC (same source as before: RcNameFromVenue).
    //            Read-only when the venue record has an RC; stays typeable only when the record has none.
    // Section 6: NAME OF ES <- Exam_Venues.es_name, PHONE <- Exam_Venues.es_phone, EMAIL ID <- Exam_Venues.es_mail.
    //            Prefilled but EDITABLE (and the re-enter boxes are prefilled with the same value).
    // Section 7: while "Same as section 6" is ticked it is a locked copy of section 6 (CopyCommToVenue); when unticked,
    //            its still-empty phone / email / name boxes are prefilled the same way.
    // Only EMPTY boxes are filled, so anything the user typed / restored from a draft or a saved form is never overwritten.
    private void PrefillFromVenueRecord()
    {
        if (!string.IsNullOrWhiteSpace(RcNameFromVenue))
        {
            txtNielitRcNameComm.Text = RcNameFromVenue;
            txtNielitRcNameComm.ReadOnly = true;
        }

        string esName = EsNameFromVenue ?? "";
        string phone = txtTelMobile.Text;     // es_phone (digits, read-only box 4.4)
        string email = txtTelEmail.Text;      // es_mail  (read-only box 4.7)
        EsPhoneFromVenue = phone;
        EsEmailFromVenue = email;

        // 6.1 (= 4.1), 6.4 and 6.5 are NON-EDITABLE (also over an old draft / saved form).
        LockVenueDerivedFields();

        if (!chkSameAsComm.Checked)
        {
            FillIfBlank(txtVenueEsName, null, esName);
            FillIfBlank(txtVenuePhone, txtVenuePhoneConfirm, phone);
            FillIfBlank(txtVenueEmail, txtVenueEmailConfirm, email);
        }
    }

    // 6.1 NAME TO ES (= 4.1 Name of ES), 6.4 CONTACT NUMBER and 6.5 EMAIL ID (venue record): all non-editable.
    // A box whose venue value is empty is left as it is (it stays editable, otherwise the form could never be submitted).
    private void LockVenueDerivedFields()
    {
        // 6.1 always reflects whatever is entered in 4.1 (Name of ES) and is non-editable
        txtCommEsName.Text = (txtEsName.Text ?? "").Trim();
        txtCommEsName.ReadOnly = true;
        LockBox(txtCommPhone, null, EsPhoneFromVenue);
        LockBox(txtCommEmail, null, EsEmailFromVenue);
    }

    private void LockBox(TextBox box, TextBox confirmBox, string value)
    {
        value = (value ?? "").Trim();
        if (value == "") return;
        if (box.MaxLength > 0 && value.Length > box.MaxLength) value = value.Substring(0, box.MaxLength);
        box.Text = value; box.ReadOnly = true;
        if (confirmBox != null) { confirmBox.Text = value; confirmBox.ReadOnly = true; }
    }

    private void FillIfBlank(TextBox box, TextBox confirmBox, string value)
    {
        value = (value ?? "").Trim();
        if (value == "" || !string.IsNullOrWhiteSpace(box.Text)) return;
        if (box.MaxLength > 0 && value.Length > box.MaxLength) value = value.Substring(0, box.MaxLength);
        box.Text = value;
        if (confirmBox != null) confirmBox.Text = value;
    }

    #endregion

    #region NEW: Prefill from the draft / last submitted form

    // Draft (auto-saved, not yet submitted) wins; otherwise the LAST submitted row of this venue; otherwise empty form.
    private void LoadPreviousData(int venueId)
    {
        try
        {
            string draftJson;
            if (TryGetDraft(venueId, out draftJson))
            {
                ApplyDraft(draftJson);
                ShowInfo("Your auto-saved draft has been restored. Please continue and click Submit & Generate PDF when done.");
                return;
            }

            int id;
            Dictionary<string, string> row = GetLatestSaved(venueId, out id);
            if (row != null)
            {
                ApplySaved(row);
                ShowInfo("Your previously submitted details are shown below. If you edit anything, a new version is saved when you click Re-Submit & Generate PDF; if you change nothing, the same PDF is shown again.");
            }
        }
        catch (Exception ex)
        {
            // prefill must never stop the form from opening
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance LoadPreviousData: " + ex);
        }
    }

    // Last submitted row of the venue: column name (lower case) -> value as text.
    private Dictionary<string, string> GetLatestSaved(int venueId, out int acceptanceId)
    {
        acceptanceId = 0;
        Dictionary<string, string> row = new Dictionary<string, string>();

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TOP 1 * FROM dbo.Venue_ES_Acceptance WHERE venue_id = @v ORDER BY created_date DESC, ID DESC", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return null;
                    for (int i = 0; i < rdr.FieldCount; i++)
                        row[rdr.GetName(i).ToLowerInvariant()] = DbString(rdr.GetValue(i));
                }
            }

            string pk;
            if (row.TryGetValue(AcceptancePkColumn.ToLowerInvariant(), out pk)) int.TryParse(pk, out acceptanceId);

            if (acceptanceId <= 0)
            {
                // fallback: id of the last submitted form is also kept by ConsentUploadPanel.RecordSubmit
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT TOP 1 Last_Acceptance_ID FROM Exam_Venue_Consent_Submit WHERE Venue_ID = @v", conn))
                {
                    cmd.Parameters.AddWithValue("@v", venueId);
                    object o = cmd.ExecuteScalar();
                    if (o != null && o != DBNull.Value) int.TryParse(o.ToString(), out acceptanceId);
                }
            }
        }
        return row;
    }

    // control ID -> column of Venue_ES_Acceptance
    private static readonly string[,] SavedMap = new string[,]
    {
        {"txtNielitRcNameComm","nielit_rc_name"},
        {"txtEsName","es_name"}, {"txtEsDesignation","es_designation"}, {"txtTelAltMobile","es_alt_mobile"}, {"txtTelWhatsapp","es_whatsapp"}, {"txtTelAltEmail","es_alt_email"},
        {"txtAesName","aes_name"}, {"txtAesDesignation","aes_designation"}, {"txtAesMobile","aes_mobile"}, {"txtAesAltMobile","aes_alt_mobile"},
        {"txtAesWhatsapp","aes_whatsapp"}, {"txtAesEmail","aes_email"}, {"txtAesAltEmail","aes_alt_email"},
        {"txtCommEsName","dispatch_contact_person"}, {"txtCommDesignation","dispatch_designation"}, {"txtCommOrgName","dispatch_exam_center_name"},
        {"txtCommPhone","dispatch_contact_number"}, {"txtCommEmail","dispatch_email"}, {"txtCommAddress","dispatch_address1"}, {"txtCommAddress2","dispatch_address2"},
        {"txtCommLandmark","dispatch_landmark"}, {"ddlVenueStatus","dispatch_venue_status"}, {"txtCommPincode","dispatch_pincode"}, {"txtCommFullAddress","dispatch_complete_address"},
        {"txtVenueEsName","venue_contact_person"}, {"txtVenueDesignation","venue_designation"}, {"txtVenueOrgName","venue_exam_center_name"},
        {"txtVenuePhone","venue_contact_number"}, {"txtVenueEmail","venue_email"}, {"txtVenueAddress","venue_address1"}, {"txtVenueAddress2","venue_address2"},
        {"txtVenueLandmark","venue_landmark"}, {"txtVenuePincode","venue_pincode"}, {"txtVenueFullAddress","venue_complete_address"},
        {"txtDmName","dm_contact_person"}, {"txtDmContact","dm_contact_number"}, {"txtDmEmail","dm_email"}, {"txtDmOfficeAddress","dm_address1"},
        {"txtDmAddress2","dm_address2"}, {"txtDmCity","dm_city"}, {"txtDmPincode","dm_pincode"},
        {"txtPoliceName","police_contact_person"}, {"txtPoliceContact","police_contact_number"}, {"txtPoliceEmail","police_email"}, {"txtPoliceAddress","police_address1"},
        {"txtPoliceAddress2","police_address2"}, {"txtPoliceCity","police_city"}, {"txtPolicePincode","police_pincode"},
        {"txtTopName","po_contact_person"}, {"txtPostOfficeBooking","po_booking_office"}, {"txtTopMobile","po_contact_number"}, {"txtLandlineNo","po_landline_no"},
        {"txtTopEmail","po_email"}, {"txtTopAddress","po_address1"}, {"txtTopAddress2","po_address2"}, {"txtTopCity","po_city"}, {"txtTopPincode","po_pincode"},
        {"txtBankAcHolderName","bank_ac_holder_name"}, {"txtBankPanNumber","bank_pan_number"}, {"ddlAccountType","bank_account_type"},
        {"txtBankAccountNumber","bank_account_number"}, {"txtBankName","bank_name"}, {"txtBankBranchName","bank_branch_name"}, {"txtBankIfscCode","bank_ifsc_code"},
        {"txtUndertakingName","undertaking_name"}, {"txtUndertakingPlace","undertaking_place"}, {"txtUndertakingDate","undertaking_date"}
    };

    private string Get(Dictionary<string, string> row, string col)
    {
        string v;
        return row.TryGetValue(col.ToLowerInvariant(), out v) && v != null ? v.Trim() : "";
    }

    private void ApplySaved(Dictionary<string, string> row)
    {
        // 1) STATE / DISTRICT first (saved as names): select the state, load its districts, select the district
        string[][] geo = new string[][]
        {
            new string[]{"ddlCommState","dispatch_state","ddlCommDistrict","dispatch_district"},
            new string[]{"ddlVenueState","venue_state","ddlVenueDistrict","venue_district"},
            new string[]{"ddlDmState","dm_state","ddlDmDistrict","dm_district"},
            new string[]{"ddlPoliceState","police_state","ddlPoliceDistrict","police_district"},
            new string[]{"ddlTopState","po_state","ddlTopDistrict","po_district"}
        };
        Dictionary<string, Control> map = DraftControls();
        foreach (string[] g in geo)
        {
            DropDownList st = (DropDownList)map[g[0]];
            DropDownList di = (DropDownList)map[g[2]];
            SetDdlByText(st, Get(row, g[1]));
            BindDistricts(di, st.SelectedValue);
            SetDdlByText(di, Get(row, g[3]));
        }

        // 2) plain fields
        Dictionary<string, string> vals = new Dictionary<string, string>();
        for (int i = 0; i < SavedMap.GetLength(0); i++)
            vals[SavedMap[i, 0]] = Get(row, SavedMap[i, 1]);

        // forms saved before the new columns existed have them empty -> keep the value prefilled from the venue record
        foreach (string k in new string[] { "txtCommEsName", "txtCommPhone", "txtVenueEsName", "txtVenuePhone" })
            if (string.IsNullOrEmpty(vals[k])) vals.Remove(k);

        // 6.9 "Others" is stored as "Others - <text>": split it back into the drop down + the text box
        string vs = Get(row, "dispatch_venue_status");
        if (vs.StartsWith("Others", StringComparison.OrdinalIgnoreCase))
        {
            vals["ddlVenueStatus"] = "Others";
            vals["txtVenueStatusOther"] = vs.Length > 9 && vs.StartsWith("Others - ", StringComparison.OrdinalIgnoreCase) ? vs.Substring(9).Trim() : "";
        }
        else vals["txtVenueStatusOther"] = "";

        // ID card name + number are stored together as "NAME - NUMBER"
        string n, num;
        SplitIdCard(Get(row, "es_id_card_name_number"), out n, out num);
        vals["txtEsIdCardName"] = n; vals["txtEsIdCardNumber"] = num;
        SplitIdCard(Get(row, "aes_id_card_name_number"), out n, out num);
        vals["txtAesIdCardName"] = n; vals["txtAesIdCardNumber"] = num;

        // undertaking (both boxes are mandatory -> a saved form is always accepted)
        string acc = Get(row, "undertaking_accepted");
        bool accepted = acc == "1" || acc.Equals("True", StringComparison.OrdinalIgnoreCase);
        vals["chkUndertaking1"] = accepted ? "1" : "0";
        vals["chkUndertaking2"] = accepted ? "1" : "0";

        // "Same as section 6" is ticked only when the saved section 7 is identical to the saved section 6
        string[,] same = { {"dispatch_exam_center_name","venue_exam_center_name"}, {"dispatch_address1","venue_address1"}, {"dispatch_address2","venue_address2"},
            {"dispatch_landmark","venue_landmark"}, {"dispatch_state","venue_state"}, {"dispatch_district","venue_district"},
            {"dispatch_pincode","venue_pincode"}, {"dispatch_designation","venue_designation"}, {"dispatch_email","venue_email"},
            {"dispatch_contact_person","venue_contact_person"}, {"dispatch_contact_number","venue_contact_number"} };
        bool isSame = true;
        for (int s = 0; s < same.GetLength(0); s++)
            if (!string.Equals(Get(row, same[s, 0]), Get(row, same[s, 1]), StringComparison.OrdinalIgnoreCase)) { isSame = false; break; }
        chkSameAsComm.Checked = isSame;

        ApplyValues(vals, false);
        FillConfirmBoxes();   // a saved value was already confirmed once

        // 3) section 14 – single capacity (prefer max_capacity / fn_candidates; fall back to day_wise_capacity)
        string maxCap = Get(row, "max_capacity");
        string fnCap = Get(row, "fn_candidates");
        string anCap = Get(row, "an_candidates");
        if (string.IsNullOrEmpty(maxCap) && string.IsNullOrEmpty(fnCap))
        {
            List<DayRow> days = ParseSavedDays(row);
            if (days.Count > 0)
            {
                maxCap = days[0].Fn;
                fnCap = days[0].Fn;
                anCap = days[0].An;
            }
        }
        ApplyCapacityToForm(maxCap, fnCap, anCap);
    }

    private void FillConfirmBoxes()
    {
        foreach (Control[] pr in ConfirmPairs())
            ((TextBox)pr[1]).Text = ((TextBox)pr[0]).Text;
    }

    private void ApplyDraft(string json)
    {
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = 400000;
        DraftPayload p = js.Deserialize<DraftPayload>(json);
        if (p == null) return;

        if (p.f != null) ApplyValues(p.f, true);

        // Prefer the capacity field from the field map; otherwise first day-row in the draft.
        string max = null, fn = null, an = null;
        if (p.f != null)
        {
            p.f.TryGetValue("txtMaxCapacity", out max);
            p.f.TryGetValue("txtFnCandidates", out fn);
            p.f.TryGetValue("txtAnCandidates", out an);
        }
        if (string.IsNullOrEmpty(max) && p.d != null && p.d.Count > 0)
        {
            List<string> r = p.d[0];
            fn = r != null && r.Count > 0 ? DigitsOnly(r[0], 4) : "";
            an = r != null && r.Count > 1 ? DigitsOnly(r[1], 4) : "";
            max = fn;
        }
        if (!string.IsNullOrEmpty(max) || !string.IsNullOrEmpty(fn))
            ApplyCapacityToForm(max, fn, an);
    }

    // Puts the values into the controls. withGeo = the values also hold STATE / DISTRICT drop down values (draft).
    private void ApplyValues(Dictionary<string, string> vals, bool withGeo)
    {
        Dictionary<string, Control> map = DraftControls();

        foreach (KeyValuePair<string, string> kv in vals)
        {
            Control c;
            if (!map.TryGetValue(kv.Key, out c)) continue;           // unknown key: ignored

            TextBox tb = c as TextBox;
            if (tb != null)
            {
                string v = kv.Value ?? "";
                if (tb.MaxLength > 0 && v.Length > tb.MaxLength) v = v.Substring(0, tb.MaxLength);
                tb.Text = v;
                continue;
            }

            CheckBox cb = c as CheckBox;
            if (cb != null) { cb.Checked = kv.Value == "1"; continue; }

            DropDownList ddl = c as DropDownList;
            if (ddl != null && !IsGeoDropDown(ddl)) SetDdlByValue(ddl, kv.Value);
        }

        if (withGeo)
        {
            foreach (DropDownList st in AllStateDropDowns())
            {
                string v;
                if (vals.TryGetValue(st.ID, out v)) SetDdlByValue(st, v);
                DropDownList di = DistrictFor(st);
                BindDistricts(di, st.SelectedValue);
                if (vals.TryGetValue(di.ID, out v)) SetDdlByValue(di, v);
            }
        }

        // "Same as section 6": section 7 is a copy of section 6 and is locked; when unticked it stays editable
        if (chkSameAsComm.Checked)
        {
            CopyCommToVenue();
            SetVenueLock(true);
        }
        else
            SetVenueLock(false);
    }

    private bool IsGeoDropDown(DropDownList d)
    {
        foreach (DropDownList s in AllStateDropDowns())
            if (d == s || d == DistrictFor(s)) return true;
        return false;
    }

    private void SetDdlByValue(DropDownList ddl, string value)
    {
        ListItem it = ddl.Items.FindByValue(value ?? "");
        if (it == null) return;                      // keep the current selection (e.g. the only state of the RC)
        ddl.ClearSelection();
        it.Selected = true;
    }

    private void SetDdlByText(DropDownList ddl, string text)
    {
        text = (text ?? "").Trim();
        if (text == "") return;
        foreach (ListItem it in ddl.Items)
        {
            if (it.Value != "" && it.Text.Trim().Equals(text, StringComparison.OrdinalIgnoreCase))
            {
                ddl.ClearSelection();
                it.Selected = true;
                return;
            }
        }
    }

    private void SplitIdCard(string combined, out string name, out string number)
    {
        combined = (combined ?? "").Trim();
        int ix = combined.LastIndexOf(" - ", StringComparison.Ordinal);
        if (ix < 0) { name = combined; number = ""; return; }
        name = combined.Substring(0, ix).Trim();
        number = combined.Substring(ix + 3).Trim();
    }

    // "DAY 1:FN=100,AN=80;DAY 2:FN=..,AN=..;"  ->  rows. Old rows without day_wise_capacity fall back to day1..day5.
    private List<DayRow> ParseSavedDays(Dictionary<string, string> row)
    {
        List<DayRow> list = new List<DayRow>();
        string cap = Get(row, "day_wise_capacity");
        if (cap != "")
        {
            foreach (string part in cap.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Match m = Regex.Match(part, @"FN=(\d*),AN=(\d*)");
                if (!m.Success || list.Count >= MaxDays) continue;
                int no = list.Count + 1;
                list.Add(new DayRow { DayNo = no, Label = "DAY " + no, Fn = m.Groups[1].Value, An = m.Groups[2].Value });
            }
        }
        if (list.Count == 0)
        {
            for (int i = 1; i <= 5; i++)
            {
                string fn = Get(row, "day" + i + "_fn");
                string an = Get(row, "day" + i + "_an");
                if (fn == "" && an == "") continue;
                int no = list.Count + 1;
                list.Add(new DayRow { DayNo = no, Label = "DAY " + no, Fn = fn, An = an });
            }
        }
        return list;
    }

    // true when EVERY value of the form equals the value of the last saved row (nothing was edited)
    private bool IsSameAsSaved(List<KeyValuePair<string, object>> values, Dictionary<string, string> saved)
    {
        foreach (KeyValuePair<string, object> kv in values)
        {
            if (kv.Key == "venue_id") continue;
            string now = (kv.Value == null || kv.Value == DBNull.Value) ? "" : kv.Value.ToString().Trim();
            string old;
            saved.TryGetValue(kv.Key.ToLowerInvariant(), out old);
            old = (old ?? "").Trim();
            if (!string.Equals(now, old, StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    #endregion

    #region STATE / DISTRICT drop downs

    private DropDownList[] AllStateDropDowns()
    {
        return new DropDownList[] { ddlCommState, ddlVenueState, ddlDmState, ddlPoliceState, ddlTopState };
    }

    private DropDownList DistrictFor(DropDownList state)
    {
        if (state == ddlCommState) return ddlCommDistrict;
        if (state == ddlVenueState) return ddlVenueDistrict;
        if (state == ddlDmState) return ddlDmDistrict;
        if (state == ddlPoliceState) return ddlPoliceDistrict;
        if (state == ddlTopState) return ddlTopDistrict;
        return null;
    }

    private void BindAllStates()
    {
        DataTable dt = GetStates();

        if (dt.Rows.Count == 0)
        {
            lblMessage.ForeColor = Color.Red;
            lblMessage.Text = "No states are configured for this Regional Center. Please contact the Regional Center / administrator.";
        }

        // ONE state in the RC's jurisdiction -> that state is prefilled and shown in ONE read-only box.
        // MORE than one state -> ONE dropdown with those states.
        SingleState = dt.Rows.Count == 1;

        foreach (DropDownList ddlState in AllStateDropDowns())
        {
            ddlState.Items.Clear();
            ddlState.Items.Add(new ListItem("-- Select State / राज्य चुनें --", ""));
            foreach (DataRow row in dt.Rows)
                ddlState.Items.Add(new ListItem(row["Name"].ToString(), row["ID"].ToString()));

            if (SingleState)
                ddlState.SelectedValue = dt.Rows[0]["ID"].ToString();

            BindDistricts(DistrictFor(ddlState), ddlState.SelectedValue);

            TextBox fixedBox = FixedStateBox(ddlState);
            if (SingleState)
            {
                // the dropdown is hidden with a CSS class (state-hidden, display:none !important) because the old inline
                // style was overridden by the .geo4 class, which showed BOTH the dropdown and the box (2 state columns).
                // The hidden dropdown still carries the value for validation and saving.
                ddlState.CssClass = "geo4 state-hidden";
                fixedBox.Visible = true;
                fixedBox.Text = dt.Rows[0]["Name"].ToString();
            }
        }
    }

    private TextBox FixedStateBox(DropDownList state)
    {
        if (state == ddlCommState) return txtCommStateFixed;
        if (state == ddlVenueState) return txtVenueStateFixed;
        if (state == ddlDmState) return txtDmStateFixed;
        if (state == ddlPoliceState) return txtPoliceStateFixed;
        return txtTopStateFixed;
    }

    private DataTable GetStates()
    {
        DataTable dt = new DataTable();
        if (RcId <= 0) return dt;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_GetStatesByCourseRc", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@course_id", CourseIdForStates);
            cmd.Parameters.AddWithValue("@rc_id", RcId);
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                da.Fill(dt);
            }
        }
        return dt;
    }

    private void BindDistricts(DropDownList ddlDistrict, string stateIdText)
    {
        ddlDistrict.Items.Clear();
        ddlDistrict.Items.Add(new ListItem("-- Select District / जिला चुनें --", ""));

        int stateId;
        if (!int.TryParse(stateIdText, out stateId) || stateId <= 0) return;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_GetDistrictsByState", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@state_id", stateId);
            conn.Open();
            using (SqlDataReader rdr = cmd.ExecuteReader())
            {
                while (rdr.Read())
                    ddlDistrict.Items.Add(new ListItem(rdr["Name"].ToString(), rdr["ID"].ToString()));
            }
        }
    }

    protected void ddlState_SelectedIndexChanged(object sender, EventArgs e)
    {
        DropDownList ddlState = (DropDownList)sender;
        BindDistricts(DistrictFor(ddlState), ddlState.SelectedValue);

        if (ddlState == ddlCommState && chkSameAsComm.Checked)
            CopyCommToVenue();
    }

    protected void ddlCommDistrict_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (chkSameAsComm.Checked)
            CopyCommToVenue();
    }

    private string SelText(DropDownList ddl)
    {
        if (ddl.SelectedItem == null || string.IsNullOrEmpty(ddl.SelectedValue)) return "";
        return ddl.SelectedItem.Text.Trim();
    }

    private void SelectByValue(DropDownList ddl, string value)
    {
        ddl.ClearSelection();
        ListItem item = ddl.Items.FindByValue(value ?? "");
        if (item != null) item.Selected = true;
    }

    #endregion

    #region 6.11 / 7.10 - complete address

    // Exam Center Name, Address Line 1, Address Line 2, Landmark, District, State, Pincode (empty parts are skipped)
    private string ComposeAddress(params string[] parts)
    {
        List<string> list = new List<string>();
        foreach (string p in parts)
        {
            string v = Regex.Replace(p ?? "", @"\s+", " ").Trim(' ', ',');
            if (v != "") list.Add(v);
        }
        return string.Join(", ", list.ToArray());
    }

    private void SyncFullAddress(TextBox box, HiddenField source, string auto, bool keepExisting)
    {
        if (string.IsNullOrWhiteSpace(box.Text) || (!keepExisting && auto != source.Value)) box.Text = auto;
        source.Value = auto;
    }

    private void SyncFullAddresses(bool keepExisting)
    {
        SyncFullAddress(txtCommFullAddress, hdnCommAddressSource, ComposeAddress(txtCommOrgName.Text, txtCommAddress.Text,
            txtCommAddress2.Text, txtCommLandmark.Text, SelText(ddlCommDistrict), SelText(ddlCommState), txtCommPincode.Text), keepExisting);
        SyncFullAddress(txtVenueFullAddress, hdnVenueAddressSource, ComposeAddress(txtVenueOrgName.Text, txtVenueAddress.Text,
            txtVenueAddress2.Text, txtVenueLandmark.Text, SelText(ddlVenueDistrict), SelText(ddlVenueState), txtVenuePincode.Text), keepExisting);
    }

    #endregion

    #region Section 7 - "Same as section 6"

    protected void chkSameAsComm_CheckedChanged(object sender, EventArgs e)
    {
        if (chkSameAsComm.Checked)
        {
            CopyCommToVenue();
            SetVenueLock(true);    // non-editable
        }
        else
        {
            SetVenueLock(false);   // editable again
        }
    }

    private void CopyCommToVenue()
    {
        txtVenueOrgName.Text = txtCommOrgName.Text;
        txtVenueAddress.Text = txtCommAddress.Text;
        txtVenueAddress2.Text = txtCommAddress2.Text;
        txtVenueLandmark.Text = txtCommLandmark.Text;
        txtVenuePincode.Text = txtCommPincode.Text;
        txtVenueDesignation.Text = txtCommDesignation.Text;
        txtVenueEmail.Text = txtCommEmail.Text;
        txtVenueEmailConfirm.Text = txtCommEmail.Text;             // 6.5 has no re-enter box
        txtVenueEsName.Text = txtCommEsName.Text;
        txtVenuePhone.Text = txtCommPhone.Text;
        txtVenuePhoneConfirm.Text = txtCommPhone.Text;             // 6.4 has no re-enter box

        SelectByValue(ddlVenueState, ddlCommState.SelectedValue);
        BindDistricts(ddlVenueDistrict, ddlVenueState.SelectedValue);
        SelectByValue(ddlVenueDistrict, ddlCommDistrict.SelectedValue);
    }

    private void SetVenueLock(bool locked)
    {
        txtVenueOrgName.ReadOnly = locked;
        txtVenueAddress.ReadOnly = locked;
        txtVenueAddress2.ReadOnly = locked;
        txtVenueLandmark.ReadOnly = locked;
        txtVenuePincode.ReadOnly = locked;
        txtVenueDesignation.ReadOnly = locked;
        txtVenueEmail.ReadOnly = locked;
        txtVenueEmailConfirm.ReadOnly = locked;
        txtVenueEsName.ReadOnly = locked;
        txtVenuePhone.ReadOnly = locked;
        txtVenuePhoneConfirm.ReadOnly = locked;
        ddlVenueState.Enabled = !locked;
        ddlVenueDistrict.Enabled = !locked;
    }

    #endregion

    #region Section 13 – single venue capacity (matches ASPX + PDF)

    // Keep FN / AN identical to Maximum Capacity (server never trusts the browser mirrors alone).
    private void SyncCapacityFromMax()
    {
        string max = DigitsOnly(txtMaxCapacity.Text, 4);
        txtMaxCapacity.Text = max;
        txtFnCandidates.Text = max;
        txtAnCandidates.Text = max;
    }

    // Present the single capacity row in the same DayRow shape used by BuildSaveValues / day_wise_capacity.
    private List<DayRow> ReadCapacityAsDays()
    {
        SyncCapacityFromMax();
        string max = txtMaxCapacity.Text.Trim();
        List<DayRow> list = new List<DayRow>();
        list.Add(new DayRow { DayNo = 1, Label = "DAY 1", Fn = max, An = max });
        return list;
    }

    private string BuildDayWiseCapacity(List<DayRow> days)
    {
        StringBuilder sb = new StringBuilder();
        foreach (DayRow d in days)
            sb.Append("DAY ").Append(d.DayNo).Append(":FN=").Append(d.Fn).Append(",AN=").Append(d.An).Append(";");
        return sb.ToString();
    }

    // Apply saved / draft capacity into the three text boxes on the form.
    private void ApplyCapacityToForm(string max, string fn, string an)
    {
        if (string.IsNullOrEmpty(max)) max = !string.IsNullOrEmpty(fn) ? fn : an;
        max = DigitsOnly(max ?? "", 4);
        txtMaxCapacity.Text = max;
        txtFnCandidates.Text = max;
        txtAnCandidates.Text = max;
    }

    #endregion

    #region Validation

    private void Req(List<ReqField> list, WebControl control, string label, int maxLength)
    {
        list.Add(new ReqField { Control = control, Label = label, MaxLength = maxLength });
    }

    // Optional field: may stay empty, but when filled the length limit is still enforced.
    private void Opt(List<ReqField> list, WebControl control, string label, int maxLength)
    {
        list.Add(new ReqField { Control = control, Label = label, MaxLength = maxLength, Optional = true });
    }

    private bool IsBlank(WebControl control)
    {
        TextBox tb = control as TextBox;
        if (tb != null) return string.IsNullOrWhiteSpace(tb.Text);

        DropDownList ddl = control as DropDownList;
        if (ddl != null) return string.IsNullOrEmpty(ddl.SelectedValue);

        return false;
    }

    private string ValidateForm()
    {
        NormalizeFormValues();

        foreach (KeyValuePair<string, Control> kv in DraftControls())
        {
            TextBox typed = kv.Value as TextBox;
            if (typed != null && typed.Text.IndexOfAny(new char[] { '<', '>' }) >= 0)
                return "The characters < and > are not allowed. Please remove them and submit again.";
        }

        // ---------------------------------------------------------------------------------------
        // Made non mandatory: sections 8-10 (8.1 through 10.8). Section 14 signature, name, place and date remain optional.
        // CITY: free text - enter anything, MAX LENGTH IS 100.
        // ---------------------------------------------------------------------------------------
        List<ReqField> req = new List<ReqField>();

        // Sections 1-2: City Name and Centre Code (centre code = 5 characters)
        Req(req, txtCityName, "City Name / शहर का नाम", 100);
        Req(req, txtCentreCode, "Centre Code / केंद्र कोड", 5);

        // Section 3
        Req(req, txtNielitRcNameComm, "Name of NIELIT Regional Centre / नाइलिट क्षेत्रीय केंद्र का नाम", 250);

        // Section 4 - ES details
        Req(req, txtEsName, "4.1 Name of Examination Superintendent / 4.1 परीक्षा अधीक्षक (ES) का नाम", 100);
        Req(req, txtEsDesignation, "4.2 Designation of ES / 4.2 ES का पदनाम", 50);                 // max 50 characters (spaces counted)
        Req(req, txtEsIdCardName, "4.3 ES Identity Card Name / 4.3 ES के पहचान पत्र का नाम", 50);
        Req(req, txtEsIdCardNumber, "4.3 ES Identity Card Number / 4.3 ES के पहचान पत्र की संख्या", 30);
        Req(req, txtTelMobile, "4.4 Mobile of ES / 4.4 ES का मोबाइल नंबर", 10);
        Req(req, txtTelAltMobile, "4.5 Alternate Mobile of ES / 4.5 ES का वैकल्पिक मोबाइल नंबर", 10);
        Req(req, txtTelWhatsapp, "4.6 WhatsApp Number of ES / 4.6 ES का व्हाट्सऐप नंबर", 10);
        Req(req, txtTelEmail, "4.7 Email of ES / 4.7 ES का ईमेल", 150);
        Req(req, txtTelAltEmail, "4.8 Alternate Email of ES / 4.8 ES का वैकल्पिक ईमेल", 150);

        // Section 5 - AES details
        Req(req, txtAesName, "5.1 Name of AES / 5.1 AES का नाम", 150);
        Req(req, txtAesDesignation, "5.2 Designation of AES / 5.2 AES का पदनाम", 150);
        Req(req, txtAesIdCardName, "5.3 AES ID Card Name / 5.3 AES के पहचान पत्र का नाम", 50);
        Req(req, txtAesIdCardNumber, "5.3 AES ID Card Number / 5.3 AES के पहचान पत्र की संख्या", 30);
        Req(req, txtAesMobile, "5.4 Mobile of AES / 5.4 AES का मोबाइल नंबर", 10);
        Req(req, txtAesAltMobile, "5.5 Alternate Mobile of AES / 5.5 AES का वैकल्पिक मोबाइल नंबर", 10);
        Req(req, txtAesWhatsapp, "5.6 WhatsApp Number of AES / 5.6 AES का व्हाट्सऐप नंबर", 10);
        Req(req, txtAesEmail, "5.7 Email of AES / 5.7 AES का ईमेल", 150);
        Req(req, txtAesAltEmail, "5.8 Alternate Email of AES / 5.8 AES का वैकल्पिक ईमेल", 150);

        // Section 6 - dispatch address
        Req(req, txtCommEsName, "6.1 Name to ES / 6.1 ES का नाम", 100);
        Req(req, txtCommDesignation, "6.2 Designation / 6.2 पदनाम", 100);
        Req(req, txtCommOrgName, "6.3 Exam Center Name / 6.3 परीक्षा केंद्र का नाम", 100);
        Req(req, txtCommPhone, "6.4 Contact Number / 6.4 संपर्क नंबर", 15);
        Req(req, txtCommEmail, "6.5 Email ID / 6.5 ईमेल आईडी", 150);
        Req(req, txtCommAddress, "6.6 Address Line 1 / 6.6 पता पंक्ति 1", 250);
        Req(req, txtCommAddress2, "6.7 Address Line 2 / 6.7 पता पंक्ति 2", 250);                   // now mandatory
        Req(req, txtCommLandmark, "6.8 Permanent Land Mark / 6.8 स्थायी लैंडमार्क (प्रमुख स्थल)", 250);
        Req(req, ddlVenueStatus, "6.9 Status of Venue / 6.9 स्थल की स्थिति", 0);
        if (ddlVenueStatus.SelectedValue == "Others") Req(req, txtVenueStatusOther, "6.9 Status of Venue (Others) / 6.9 स्थल की स्थिति (अन्य)", 100);
        Req(req, ddlCommState, "6.10 State / 6.10 राज्य", 0);
        Req(req, ddlCommDistrict, "6.10 District / 6.10 जिला", 0);
        Req(req, txtCommPincode, "6.10 Pincode / 6.10 पिनकोड", 6);
        Req(req, txtCommFullAddress, "6.11 Examination Material Dispatch Complete Address / 6.11 परीक्षा सामग्री भेजने का पूरा पता", 1000);

        // Section 7 - venue
        Req(req, txtVenueEsName, "7.1 Name of Contact Person / 7.1 संपर्क व्यक्ति का नाम", 100);
        Req(req, txtVenueDesignation, "7.2 Designation / 7.2 पदनाम", 100);
        Req(req, txtVenueOrgName, "7.3 Exam Center Name / 7.3 परीक्षा केंद्र का नाम", 100);
        Req(req, txtVenuePhone, "7.4 Contact Number / 7.4 संपर्क नंबर", 15);
        Req(req, txtVenueEmail, "7.5 Email ID / 7.5 ईमेल आईडी", 150);
        Req(req, txtVenueAddress, "7.6 Address Line 1 / 7.6 पता पंक्ति 1", 250);
        Req(req, txtVenueAddress2, "7.7 Address Line 2 / 7.7 पता पंक्ति 2", 250);                  // now mandatory
        Req(req, txtVenueLandmark, "7.8 Permanent Land Mark / 7.8 स्थायी लैंडमार्क (प्रमुख स्थल)", 250);
        Req(req, ddlVenueState, "7.9 State / 7.9 राज्य", 0);
        Req(req, ddlVenueDistrict, "7.9 District / 7.9 जिला", 0);
        Req(req, txtVenuePincode, "7.9 Pincode / 7.9 पिनकोड", 6);
        Req(req, txtVenueFullAddress, "7.10 Venue Complete Address / 7.10 परीक्षा स्थल का पूरा पता", 1000);

        // Section 8 - District Magistrate
        Opt(req, txtDmName, "8.1 Name of District Magistrate / 8.1 जिला मजिस्ट्रेट का नाम", 100); // Made non mandatory
        Opt(req, txtDmContact, "8.2 Contact Number / 8.2 संपर्क नंबर", 15); // Made non mandatory
        Opt(req, txtDmEmail, "8.3 Email ID / 8.3 ईमेल आईडी", 150); // Made non mandatory
        Opt(req, txtDmOfficeAddress, "8.4 Address Line 1 / 8.4 पता पंक्ति 1", 250); // Made non mandatory
        Opt(req, txtDmAddress2, "8.5 Address Line 2 / 8.5 पता पंक्ति 2", 250); // Made non mandatory
        Opt(req, txtDmCity, "8.6 City / 8.6 शहर", 100); // Made non mandatory
        Opt(req, ddlDmState, "8.6 State / 8.6 राज्य", 0); // Made non mandatory
        Opt(req, ddlDmDistrict, "8.6 District / 8.6 जिला", 0); // Made non mandatory
        Opt(req, txtDmPincode, "8.6 Pincode / 8.6 पिनकोड", 6); // Made non mandatory

        // Section 9 - Police Station
        Opt(req, txtPoliceName, "9.1 Name of Contact Person / 9.1 संपर्क व्यक्ति का नाम", 100); // Made non mandatory
        Opt(req, txtPoliceContact, "9.2 Contact Number / 9.2 संपर्क नंबर", 15); // Made non mandatory
        Opt(req, txtPoliceEmail, "9.3 Email ID / 9.3 ईमेल आईडी", 150); // Made non mandatory
        Opt(req, txtPoliceAddress, "9.4 Address Line 1 / 9.4 पता पंक्ति 1", 250); // Made non mandatory
        Opt(req, txtPoliceAddress2, "9.5 Address Line 2 / 9.5 पता पंक्ति 2", 250); // Made non mandatory
        Opt(req, txtPoliceCity, "9.6 City / 9.6 शहर", 100); // Made non mandatory
        Opt(req, ddlPoliceState, "9.6 State / 9.6 राज्य", 0); // Made non mandatory
        Opt(req, ddlPoliceDistrict, "9.6 District / 9.6 जिला", 0); // Made non mandatory
        Opt(req, txtPolicePincode, "9.6 Pincode / 9.6 पिनकोड", 6); // Made non mandatory

        // Section 10 - Post Office
        Opt(req, txtTopName, "10.1 Name of Contact Person / 10.1 संपर्क व्यक्ति का नाम", 100); // Made non mandatory
        Opt(req, txtPostOfficeBooking, "10.2 Booking Office / 10.2 बुकिंग कार्यालय", 300); // Made non mandatory
        Opt(req, txtTopMobile, "10.3 Contact Number / 10.3 संपर्क नंबर", 15); // Made non mandatory
        Opt(req, txtLandlineNo, "10.4 Telephone No. (Landline) / 10.4 टेलीफोन नंबर (लैंडलाइन)", 15); // Made non mandatory
        Opt(req, txtTopEmail, "10.5 Email ID / 10.5 ईमेल आईडी", 150); // Made non mandatory
        Opt(req, txtTopAddress, "10.6 Address Line 1 / 10.6 पता पंक्ति 1", 250); // Made non mandatory
        Opt(req, txtTopAddress2, "10.7 Address Line 2 / 10.7 पता पंक्ति 2", 250); // Made non mandatory
        Opt(req, txtTopCity, "10.8 City / 10.8 शहर", 100); // Made non mandatory
        Opt(req, ddlTopState, "10.8 State / 10.8 राज्य", 0); // Made non mandatory
        Opt(req, ddlTopDistrict, "10.8 District / 10.8 जिला", 0); // Made non mandatory
        Opt(req, txtTopPincode, "10.8 Pincode / 10.8 पिनकोड", 6); // Made non mandatory

        // Section 12 - Bank
        Req(req, txtBankAcHolderName, "12.1 Name of A/C Holder / 12.1 खाताधारक का नाम", 200);
        Opt(req, txtBankPanNumber, "12.2 PAN Card Number / 12.2 पैन कार्ड नंबर", 10); // Made non mandatory
        Req(req, ddlAccountType, "12.3 Account Type / 12.3 खाते का प्रकार (बचत/चालू)", 0);
        Req(req, txtBankAccountNumber, "12.4 Account Number / 12.4 खाता संख्या", 30);
        Req(req, txtBankName, "12.5 Name of the Bank / 12.5 बैंक का नाम", 150);
        Req(req, txtBankBranchName, "12.6 Branch Name / 12.6 शाखा का नाम", 200);
        Req(req, txtBankIfscCode, "12.7 IFSC Code / 12.7 आईएफएससी कोड", 11);

        foreach (ReqField r in req)
        {
            if (IsBlank(r.Control))
            {
                if (r.Optional) continue;
                return r.Label + " is required. / आवश्यक है।";
            }

            TextBox tb = r.Control as TextBox;
            if (tb != null && r.MaxLength > 0 && tb.Text.Trim().Length > r.MaxLength)
                return r.Label + " cannot exceed " + r.MaxLength + " characters. / अधिकतम " + r.MaxLength + " अक्षरों से अधिक नहीं हो सकता।";
        }

        // Section 13 - Maximum Capacity (FN / AN are mirrored from it)
        SyncCapacityFromMax();
        if (string.IsNullOrEmpty(txtMaxCapacity.Text) || !IsValidDigitsMax(txtMaxCapacity.Text, 4))
            return "Maximum Capacity is required and must be a number (maximum 4 digits). / अधिकतम क्षमता आवश्यक है और संख्या होनी चाहिए (अधिकतम 4 अंक).";

        // Section 14 - BOTH undertaking checkboxes must be ticked
        if (!chkUndertaking1.Checked || !chkUndertaking2.Checked)
            return "Please accept both Undertaking points in section 14. / कृपया खंड 14 के वचनपत्र के दोनों बिंदु स्वीकार करें.";

        // ----- Format checks -----

        if (!IsValidAlphaNumericMax(txtEsIdCardNumber.Text, 30))
            return "ES ID Card Number must contain only letters and digits.";

        if (!IsValidAlphaNumericMax(txtAesIdCardNumber.Text, 30))
            return "AES ID Card Number must contain only letters and digits.";

        // 1. Mobile numbers - exactly 10 digits
        if (!IsValidDigits(txtTelMobile.Text, 10)) return "4.4 Mobile of ES must be exactly 10 digits.";
        if (!IsValidDigits(txtTelAltMobile.Text, 10)) return "4.5 Alternate Mobile of ES must be exactly 10 digits.";
        if (!IsValidDigits(txtTelWhatsapp.Text, 10)) return "4.6 WhatsApp Number of ES must be exactly 10 digits.";
        if (!IsValidDigits(txtAesMobile.Text, 10)) return "5.4 Mobile of AES must be exactly 10 digits.";
        if (!IsValidDigits(txtAesAltMobile.Text, 10)) return "5.5 Alternate Mobile of AES must be exactly 10 digits.";
        if (!IsValidDigits(txtAesWhatsapp.Text, 10)) return "5.6 WhatsApp Number of AES must be exactly 10 digits.";

        // 2. Pincode - numeric only, exactly 6 digits (all 5 address blocks)
        if (!IsValidDigits(txtCommPincode.Text, 6)) return "6.10 Pincode must contain exactly 6 digits (numbers only).";
        if (!IsValidDigits(txtVenuePincode.Text, 6)) return "7.9 Pincode must contain exactly 6 digits (numbers only).";
        if (!IsBlank(txtDmPincode) && !IsValidDigits(txtDmPincode.Text, 6)) return "8.6 Pincode must contain exactly 6 digits (numbers only).";
        if (!IsBlank(txtPolicePincode) && !IsValidDigits(txtPolicePincode.Text, 6)) return "9.6 Pincode must contain exactly 6 digits (numbers only).";
        if (!IsBlank(txtTopPincode) && !IsValidDigits(txtTopPincode.Text, 6)) return "10.8 Pincode must contain exactly 6 digits (numbers only).";

        // 3. Telephone / contact numbers - up to 14 digits and ONE hyphen in between (hyphen optional)
        if (!IsValidPhone(txtCommPhone.Text)) return "6.4 Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";
        if (!IsValidPhone(txtVenuePhone.Text)) return "7.4 Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";
        if (!IsBlank(txtDmContact) && !IsValidPhone(txtDmContact.Text)) return "8.2 Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";
        if (!IsBlank(txtPoliceContact) && !IsValidPhone(txtPoliceContact.Text)) return "9.2 Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";
        if (!IsBlank(txtTopMobile) && !IsValidPhone(txtTopMobile.Text)) return "10.3 Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";
        if (!IsBlank(txtLandlineNo) && !IsValidPhone(txtLandlineNo.Text)) return "10.4 Telephone No. (Landline): maximum 14 digits, one hyphen (-) allowed in between.";

        // 4. Every email / phone / mobile / telephone must be re-entered and both entries must match
        string[] confirmLabels = ConfirmLabels();
        Control[][] cp = ConfirmPairs();
        for (int q = 0; q < cp.Length; q++)
        {
            string first = ((TextBox)cp[q][0]).Text.Trim();
            string again = ((TextBox)cp[q][1]).Text.Trim();
            // Made non mandatory: skip blank confirmations for optional fields only.
            if (again == "" && req.Exists(r => r.Optional && r.Control == cp[q][0])) continue;
            if (again == "") return confirmLabels[q] + ": please re-enter it in the confirm box.";
            if (!string.Equals(first, again, StringComparison.Ordinal)) return confirmLabels[q] + ": the two entries do not match.";
        }

        // 5. PAN Card - optional; if entered, 10 characters in the format AAAAA9999A
        if (!IsBlank(txtBankPanNumber) && !Regex.IsMatch(txtBankPanNumber.Text.Trim(), "^[A-Z]{5}[0-9]{4}[A-Z]{1}$"))
            return "Enter a valid PAN Card number (e.g. AAAAA0000A).";

        // 6. Account Number - maximum 30 characters
        if (txtBankAccountNumber.Text.Trim().Length > 30)
            return "Account Number cannot exceed 30 characters.";

        // 7. IFSC Code - exactly 11 characters
        if (!IsValidAlphaNumericMax(txtBankIfscCode.Text, 11) || txtBankIfscCode.Text.Trim().Length != 11)
            return "IFSC Code must be exactly 11 characters (letters and digits only).";

        // 8. Email - must contain @ in the middle
        if (!IsValidEmail(txtTelEmail.Text)) return "4.7 Email of ES must contain @ in the middle.";
        if (!IsValidEmail(txtTelAltEmail.Text)) return "4.8 Alternate Email of ES must contain @ in the middle.";
        if (!IsValidEmail(txtAesEmail.Text)) return "5.7 Email of AES must contain @ in the middle.";
        if (!IsValidEmail(txtAesAltEmail.Text)) return "5.8 Alternate Email of AES must contain @ in the middle.";
        if (!IsValidEmail(txtCommEmail.Text)) return "6.5 Email ID must contain @ in the middle.";
        if (!IsValidEmail(txtVenueEmail.Text)) return "7.5 Email ID must contain @ in the middle.";
        if (!IsBlank(txtDmEmail) && !IsValidEmail(txtDmEmail.Text)) return "8.3 Email ID must contain @ in the middle.";
        if (!IsBlank(txtPoliceEmail) && !IsValidEmail(txtPoliceEmail.Text)) return "9.3 Email ID must contain @ in the middle.";
        if (!IsBlank(txtTopEmail) && !IsValidEmail(txtTopEmail.Text)) return "10.5 Email ID must contain @ in the middle.";

        // 9. Email and Alternate Email must not be the same (not case sensitive) - ES and AES
        if (string.Equals(txtTelEmail.Text.Trim(), txtTelAltEmail.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            return "4.8 Alternate Email of ES must be different from Email of ES.";
        if (string.Equals(txtAesEmail.Text.Trim(), txtAesAltEmail.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            return "5.8 Alternate Email of AES must be different from Email of AES.";

        return "";
    }

    // Alternate Email must be different from Email (point 5)
    protected void cvTelAltEmailDiff_ServerValidate(object source, ServerValidateEventArgs args)
    {
        string alt = (args.Value ?? "").Trim();
        args.IsValid = alt == "" || !string.Equals(alt, txtTelEmail.Text.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    // Alternate Email of AES must be different from Email of AES (section 5)
    protected void cvAesAltEmailDiff_ServerValidate(object source, ServerValidateEventArgs args)
    {
        string alt = (args.Value ?? "").Trim();
        args.IsValid = alt == "" || !string.Equals(alt, txtAesEmail.Text.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    // Custom validator for Undertaking checkboxes
    protected void cvUndertaking_ServerValidate(object source, ServerValidateEventArgs args)
    {
        args.IsValid = chkUndertaking1.Checked && chkUndertaking2.Checked;
    }

    private bool IsValidDigits(string value, int exactLength)
    {
        if (string.IsNullOrEmpty(value))
            return true;

        value = value.Trim();

        if (value.Length != exactLength)
            return false;

        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
                return false;
        }

        return true;
    }

    private bool IsValidAlphaNumericMax(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return true;

        value = value.Trim();

        if (value.Length > maxLength)
            return false;

        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsLetterOrDigit(value[i]))
                return false;
        }

        return true;
    }

    private bool IsValidDigitsMax(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return true;

        value = value.Trim();

        // Maximum length check
        if (value.Length > maxLength)
            return false;

        // Digits only check
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] < '0' || value[i] > '9')
                return false;
        }

        return true;
    }

    // Email rule (all email boxes of the form): at least ONE '@' (never the first / last character), any number of dots
    // before and after the '@', at least one dot in the address, no spaces, and the address cannot start or end with a dot.
    // The same rule is used in the browser (RegularExpressionValidator of every email box).
    private static readonly Regex EmailRegex = new Regex(@"^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$", RegexOptions.Compiled);

    private bool IsValidEmail(string value)
    {
        if (string.IsNullOrEmpty(value))
            return true;

        return EmailRegex.IsMatch(value.Trim());
    }

    // telephone check - empty is allowed here (the required check is done separately),
    // otherwise digits with ONE hyphen strictly in between, maximum 14 digits.
    private bool IsValidPhone(string value)
    {
        if (string.IsNullOrEmpty(value)) return true;
        value = value.Trim();
        if (!PhoneRegex.IsMatch(value)) return false;                // digits, at most one hyphen, not first / last
        return value.Replace("-", "").Length <= PhoneMaxDigits;
    }

    // server-side cleanup for telephone fields (keeps digits and only the FIRST hyphen, max 14 digits)
    private string PhoneClean(string value)
    {
        string result = "";
        bool hyphenUsed = false;
        int digits = 0;
        foreach (char ch in (value ?? ""))
        {
            if (char.IsDigit(ch) && digits < PhoneMaxDigits) { result += ch; digits++; }
            else if (ch == '-' && !hyphenUsed && result.Length > 0) { result += ch; hyphenUsed = true; }
        }
        return result.TrimEnd('-');
    }

    private void NormalizeFormValues()
    {
        // Server-side cleanup mirrors the browser restrictions so pasted values are also controlled.
        // 10-digit mobiles
        txtTelMobile.Text = DigitsOnly(txtTelMobile.Text, 10);
        txtTelAltMobile.Text = DigitsOnly(txtTelAltMobile.Text, 10);
        txtTelAltMobileConfirm.Text = DigitsOnly(txtTelAltMobileConfirm.Text, 10);
        txtTelWhatsapp.Text = DigitsOnly(txtTelWhatsapp.Text, 10);
        txtTelWhatsappConfirm.Text = DigitsOnly(txtTelWhatsappConfirm.Text, 10);
        txtAesMobile.Text = DigitsOnly(txtAesMobile.Text, 10);
        txtAesMobileConfirm.Text = DigitsOnly(txtAesMobileConfirm.Text, 10);
        txtAesAltMobile.Text = DigitsOnly(txtAesAltMobile.Text, 10);
        txtAesAltMobileConfirm.Text = DigitsOnly(txtAesAltMobileConfirm.Text, 10);
        txtAesWhatsapp.Text = DigitsOnly(txtAesWhatsapp.Text, 10);
        txtAesWhatsappConfirm.Text = DigitsOnly(txtAesWhatsappConfirm.Text, 10);

        // 6.11 / 7.10: one line, no line breaks
        txtCommFullAddress.Text = Regex.Replace(txtCommFullAddress.Text, @"\s+", " ").Trim();
        txtVenueFullAddress.Text = Regex.Replace(txtVenueFullAddress.Text, @"\s+", " ").Trim();

        // 6-digit pincodes
        txtCommPincode.Text = DigitsOnly(txtCommPincode.Text, 6);
        txtVenuePincode.Text = DigitsOnly(txtVenuePincode.Text, 6);
        txtDmPincode.Text = DigitsOnly(txtDmPincode.Text, 6);
        txtPolicePincode.Text = DigitsOnly(txtPolicePincode.Text, 6);
        txtTopPincode.Text = DigitsOnly(txtTopPincode.Text, 6);

        // telephone / contact numbers: 14 digits + one hyphen
        txtCommPhone.Text = PhoneClean(txtCommPhone.Text);
        txtVenuePhone.Text = PhoneClean(txtVenuePhone.Text);
        txtVenuePhoneConfirm.Text = PhoneClean(txtVenuePhoneConfirm.Text);
        txtDmContact.Text = PhoneClean(txtDmContact.Text);
        txtDmContactConfirm.Text = PhoneClean(txtDmContactConfirm.Text);
        txtPoliceContact.Text = PhoneClean(txtPoliceContact.Text);
        txtPoliceContactConfirm.Text = PhoneClean(txtPoliceContactConfirm.Text);
        txtTopMobile.Text = PhoneClean(txtTopMobile.Text);
        txtTopMobileConfirm.Text = PhoneClean(txtTopMobileConfirm.Text);
        txtLandlineNo.Text = PhoneClean(txtLandlineNo.Text);
        txtLandlineNoConfirm.Text = PhoneClean(txtLandlineNoConfirm.Text);

        txtBankPanNumber.Text = AlphaNumericOnly(txtBankPanNumber.Text, 10);
        txtBankIfscCode.Text = AlphaNumericOnly(txtBankIfscCode.Text, 11);
        txtEsIdCardNumber.Text = AlphaNumericOnly(txtEsIdCardNumber.Text, 30);
        txtAesIdCardNumber.Text = AlphaNumericOnly(txtAesIdCardNumber.Text, 30);
    }

    #endregion

    #region Helpers


    private string CombineIdCardDetails(string cardType, string cardNumber)
    {
        cardType = (cardType ?? "").Trim();
        cardNumber = AlphaNumericOnly(cardNumber, 30);
        if (cardType == "") return cardNumber;
        if (cardNumber == "") return cardType;
        return cardType + " - " + cardNumber;
    }

    private string DigitsOnly(string value, int maxLength)
    {
        string result = "";
        foreach (char c in (value ?? ""))
        {
            if (char.IsDigit(c))
            {
                result += c;
                if (result.Length == maxLength) break;
            }
        }
        return result;
    }

    private string AlphaNumericOnly(string value, int maxLength)
    {
        string result = "";
        foreach (char c in (value ?? ""))
        {
            if (char.IsLetterOrDigit(c))
            {
                result += char.ToUpperInvariant(c);
                if (result.Length == maxLength) break;
            }
        }
        return result;
    }

    private string DbString(object value)
    {
        return value == null || value == DBNull.Value ? "" : value.ToString().Trim();
    }

    private object EmptyToDbNull(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return DBNull.Value;
        return value.Trim();
    }

    private object IntOrDbNull(string value)
    {
        int result;
        if (int.TryParse(value, out result)) return result;
        return DBNull.Value;
    }

    #endregion

    protected void txtCommAddress_TextChanged(object sender, EventArgs e)
    {

    }

    protected void ddlVenueStatus_SelectedIndexChanged(object sender, EventArgs e)
    {

    }

    // 6.9: value saved in dispatch_venue_status ("Others" -> "Others - <typed text>")
    private string VenueStatusForSave()
    {
        string v = ddlVenueStatus.SelectedValue;
        if (v != "Others") return v;
        string t = (txtVenueStatusOther.Text ?? "").Trim();
        return t == "" ? "Others" : "Others - " + t;
    }

    protected void cvVenueStatusOther_ServerValidate(object source, ServerValidateEventArgs args)
    {
        args.IsValid = ddlVenueStatus.SelectedValue != "Others" || !string.IsNullOrWhiteSpace(args.Value);
    }

    protected void txtUndertakingDate_TextChanged(object sender, EventArgs e)
    {

    }

    protected void txtEsIdCardName_TextChanged(object sender, EventArgs e)
    {

    }
}