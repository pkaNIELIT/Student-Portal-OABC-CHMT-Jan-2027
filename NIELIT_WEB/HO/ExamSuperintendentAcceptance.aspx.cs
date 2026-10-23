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
    // NEW: AUTO SAVE + PREFILL SETTINGS
    // ---------------------------------------------------------------------------------------------
    private const int AutoSaveSeconds = 15;                       // draft is saved every 15 seconds (allowed range 10-20)
    private const string AcceptancePkColumn = "acceptance_id";    // EDIT: primary key column of dbo.Venue_ES_Acceptance (used only to find the id of the last saved row)

    // ---------------------------------------------------------------------------------------------
    // SECTION 14 (days) SETTINGS
    //   1 = CASE 1 (DEFAULT) : user adds / removes days with buttons, minimum 1 day.
    //   2 = CASE 2           : days are fetched from table E_Date_Sheet using stored procedure USP_GetExamDateSheet.
    // ---------------------------------------------------------------------------------------------
    private static readonly int DayCaseMode = 1;
    private const int DefaultDayCount = 5;   // days shown when a NEW form opens (CASE 1)
    private const int MinDays = 1;           // minimum 1 day must always remain
    private const int MaxDays = 15;          // upper safety limit for the Add Day button
    private const string DateSheetDateColumn = "exam_date";

    // telephone rule = up to 14 digits and ONE optional hyphen in between (not first / last).
    private const int PhoneMaxDigits = 14;
    private static readonly Regex PhoneRegex = new Regex(@"^[0-9]+(-[0-9]+)?$", RegexOptions.Compiled);

    // One row of section 14
    public class DayRow
    {
        public int DayNo { get; set; }
        public string Label { get; set; }
        public string Max { get; set; }      // NEW: Maximum Capacity = the only box typed by the user
        public string Fn { get; set; }
        public string An { get; set; }
    }

    // NEW: shape of the auto-saved draft (f = field values by control ID, d = day rows [Maximum Capacity])
    // (old drafts stored [FN, AN] - they are still read, see CapFromDraftRow)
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
    }

    private int RcId
    {
        get { object o = ViewState["RcId"]; return o == null ? 0 : (int)o; }
        set { ViewState["RcId"] = value; }
    }
    private string EsNameFromVenue
    {
        get { object o = ViewState["EsNameFromVenue"]; return o == null ? "" : (string)o; }
        set { ViewState["EsNameFromVenue"] = value; }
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
                            if (clean.f.Count >= 150) break;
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
                            clean.d.Add(new List<string> { CapFromDraftRow(row) });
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
            txtEsDesignation, txtEsIdCardName, txtEsIdCardNumber, txtNielitRcNameComm,
            txtCommOrgName, txtCommAddress, txtCommLandmark, txtCommCity, txtCommPincode, ddlVenueStatus, ddlCommState, ddlCommDistrict,
            chkSameAsComm,
            txtVenueOrgName, txtVenueAddress, txtVenueLandmark, txtVenueCity, txtVenuePincode, ddlVenueState, ddlVenueDistrict,
            txtTelOffice, txtTelAltMobile, txtTelAltEmail,
            txtDmOfficeAddress, txtDmCity, txtDmPincode, txtDmContact, txtDmEmail, ddlDmState, ddlDmDistrict,
            txtPoliceAddress, txtPoliceCity, txtPolicePincode, txtPoliceContact, txtPoliceEmail, ddlPoliceState, ddlPoliceDistrict,
            txtPostOfficeBooking, txtLandlineNo, txtTopAddress, txtTopCity, txtTopPincode, txtTopMobile, txtTopEmail, ddlTopState, ddlTopDistrict,
            txtBankAcHolderName, txtBankPanNumber, ddlAccountType, txtBankAccountNumber, txtBankName, txtBankBranchName, txtBankIfscCode,
            txtAesName, txtAesDesignation, txtAesMobile, txtAesEmail, txtAesIdCardName, txtAesIdCardNumber,
            chkUndertaking1, chkUndertaking2, txtUndertakingName, txtUndertakingPlace, txtUndertakingDate
        };
        Dictionary<string, Control> d = new Dictionary<string, Control>();
        foreach (Control c in all) d[c.ID] = c;
        return d;
    }

    // Gives the browser the list of fields to auto save (control ID -> client ID) and the interval.
    protected void Page_PreRender(object sender, EventArgs e)
    {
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

            // SECTION 14 - days (switch case)
            InitDaySection();

            // NEW: if this venue already has an auto-saved draft or a submitted form, the form opens prefilled.
            LoadPreviousData(venueId);
        }

        // The consent-PDF box needs the venue on EVERY request (it hides itself until the first submit).
        int panelVenueId;
        if (int.TryParse(hdnVenueId.Value, out panelVenueId))
            ucConsentUpload.VenueId = panelVenueId;
    }

    #region Submit / Clear

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        // Section 6 "Same as section 5": make sure section 6 holds the latest section 5 values before validating / saving.
        if (chkSameAsComm.Checked)
        {
            CopyCommToVenue();
            SetVenueLock(true);
        }

        string validationMessage = ValidateForm();

        if (!string.IsNullOrEmpty(validationMessage))
        {
            ShowError(validationMessage);
            return;
        }

        int venueId = Convert.ToInt32(hdnVenueId.Value);

        // Section 14: validation already guarantees that EVERY displayed day has FN and AN,
        // so only the days the user really filled are stored (day_count + day_wise_capacity).
        List<DayRow> days = ReadDaysFromGrid();
        List<KeyValuePair<string, object>> values = BuildSaveValues(venueId, days);

        // NEW: user already has a saved form and changed NOTHING -> no new row, just generate the PDF again.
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
            FinishAndRedirect(venueId, savedId, true);
            return;
        }

        // Something is new / edited (or first submit) -> a NEW row is inserted.
        int newId = InsertAcceptance(values);

        if (newId > 0)
            FinishAndRedirect(venueId, newId, false);
        else
            ShowError("Something went wrong while saving. Please try again.");
    }

    private void FinishAndRedirect(int venueId, int acceptanceId, bool unchanged)
    {
        // Remember that Submit was clicked: from now on the upload box is shown for this venue.
        ConsentUploadPanel.RecordSubmit(venueId, acceptanceId);

        // The submitted data is now the saved version, the auto-saved draft is no longer needed.
        DeleteDraft(venueId);

        // The next page starts the PDF download (mode=download, as before) and shows the upload box.
        string venueToken = EncryptDecrypt.EncryptString(venueId.ToString());
        Response.Redirect("~/HO/ConsentUpload.aspx?v=" + HttpUtility.UrlEncode(venueToken) +
                          "&id=" + acceptanceId + "&dl=1" + (unchanged ? "&same=1" : ""), false);
        Context.ApplicationInstance.CompleteRequest();
    }

    // Every value sent to USP_InsertExamSuperintendentAcceptance (parameter name WITHOUT '@' -> value).
    // The same list is compared with the last saved row to find out whether anything was edited.
    private List<KeyValuePair<string, object>> BuildSaveValues(int venueId, List<DayRow> days)
    {
        NormalizeFormValues();

        List<KeyValuePair<string, object>> p = new List<KeyValuePair<string, object>>();
        Action<string, object> add = delegate (string k, object v) { p.Add(new KeyValuePair<string, object>(k, v)); };

        add("venue_id", venueId);

        // City & ES details (CITY NAME and CENTRE CODE are 2 boxes; the column stores "CITY - CODE")
        add("city_name_centre_code", (txtCityName.Text.Trim() + " - " + txtCentreCode.Text.Trim()).ToUpperInvariant());
        add("rc_name", txtRcName.Text.Trim());
        add("es_name", EmptyToDbNull(EsNameFromVenue));
        add("es_designation", txtEsDesignation.Text.Trim());
        add("es_id_card_name", EmptyToDbNull(CombineIdCardDetails(txtEsIdCardName.Text, txtEsIdCardNumber.Text)));
        add("es_mobile", EmptyToDbNull(txtEsMobile.Text));

        // Point 4
        add("nielit_rc_name_comm", EmptyToDbNull(txtNielitRcNameComm.Text));


        // Point 5
        add("comm_org_name", EmptyToDbNull(txtCommOrgName.Text));
        add("comm_address1", EmptyToDbNull(txtCommAddress.Text));
        add("comm_landmark", EmptyToDbNull(txtCommLandmark.Text));
        add("venue_status", EmptyToDbNull(ddlVenueStatus.SelectedValue));
        add("comm_city", EmptyToDbNull(txtCommCity.Text));
        add("comm_state", EmptyToDbNull(SelText(ddlCommState)));
        add("comm_district", EmptyToDbNull(SelText(ddlCommDistrict)));
        add("comm_pincode", EmptyToDbNull(txtCommPincode.Text));

        // Point 6
        add("venue_org_name", EmptyToDbNull(txtVenueOrgName.Text));
        add("venue_address1", EmptyToDbNull(txtVenueAddress.Text));
        add("venue_landmark", EmptyToDbNull(txtVenueLandmark.Text));
        add("venue_city", EmptyToDbNull(txtVenueCity.Text));
        add("venue_state", EmptyToDbNull(SelText(ddlVenueState)));
        add("venue_district", EmptyToDbNull(SelText(ddlVenueDistrict)));
        add("venue_pincode", EmptyToDbNull(txtVenuePincode.Text));

        // Point 7
        add("tel_office", EmptyToDbNull(txtTelOffice.Text));
        add("tel_mobile", EmptyToDbNull(txtTelMobile.Text));
        add("tel_alt_mobile", EmptyToDbNull(txtTelAltMobile.Text));
        add("tel_email", EmptyToDbNull(txtTelEmail.Text));
        add("tel_alt_email", EmptyToDbNull(txtTelAltEmail.Text));

        // Point 8
        add("dm_office_address", EmptyToDbNull(txtDmOfficeAddress.Text));
        add("dm_city", EmptyToDbNull(txtDmCity.Text));
        add("dm_state", EmptyToDbNull(SelText(ddlDmState)));
        add("dm_district", EmptyToDbNull(SelText(ddlDmDistrict)));
        add("dm_pincode", EmptyToDbNull(txtDmPincode.Text));
        add("dm_contact", EmptyToDbNull(txtDmContact.Text));
        add("dm_email", EmptyToDbNull(txtDmEmail.Text));

        // Point 9
        add("police_address", EmptyToDbNull(txtPoliceAddress.Text));
        add("police_city", EmptyToDbNull(txtPoliceCity.Text));
        add("police_state", EmptyToDbNull(SelText(ddlPoliceState)));
        add("police_district", EmptyToDbNull(SelText(ddlPoliceDistrict)));
        add("police_pincode", EmptyToDbNull(txtPolicePincode.Text));
        add("police_contact", EmptyToDbNull(txtPoliceContact.Text));
        add("police_email", EmptyToDbNull(txtPoliceEmail.Text));

        // Point 10
        add("post_office_booking", EmptyToDbNull(txtPostOfficeBooking.Text));
        add("landline_no", EmptyToDbNull(txtLandlineNo.Text));
        add("top_address", EmptyToDbNull(txtTopAddress.Text));
        add("top_city", EmptyToDbNull(txtTopCity.Text));
        add("top_state", EmptyToDbNull(SelText(ddlTopState)));
        add("top_district", EmptyToDbNull(SelText(ddlTopDistrict)));
        add("top_pincode", EmptyToDbNull(txtTopPincode.Text));
        add("top_mobile", EmptyToDbNull(txtTopMobile.Text));
        add("top_email", EmptyToDbNull(txtTopEmail.Text));

        // Point 12
        add("bank_ac_holder_name", txtBankAcHolderName.Text.Trim());
        add("bank_pan_number", EmptyToDbNull(txtBankPanNumber.Text.ToUpper()));
        add("bank_account_type", EmptyToDbNull(ddlAccountType.SelectedValue));
        add("bank_account_number", txtBankAccountNumber.Text.Trim());
        add("bank_name", EmptyToDbNull(txtBankName.Text));
        add("bank_branch_name", EmptyToDbNull(txtBankBranchName.Text));
        add("bank_ifsc_code", txtBankIfscCode.Text.Trim().ToUpper());

        // Point 13
        add("aes_name", EmptyToDbNull(txtAesName.Text));
        add("aes_designation", EmptyToDbNull(txtAesDesignation.Text));
        add("aes_mobile", EmptyToDbNull(txtAesMobile.Text));
        add("aes_email", EmptyToDbNull(txtAesEmail.Text));
        add("aes_id_card_name_number", EmptyToDbNull(CombineIdCardDetails(txtAesIdCardName.Text, txtAesIdCardNumber.Text)));

        // Point 14: Maximum Capacity is typed once per day; FN and AN get the SAME value.
        // days 1 to 5 go to dayN_max / dayN_fn / dayN_an; ONLY the days really shown / filled are sent (others are NULL).
        for (int i = 1; i <= 5; i++)
        {
            bool hasDay = i <= days.Count;
            add("day" + i + "_max", hasDay ? IntOrDbNull(days[i - 1].Max) : DBNull.Value);
            add("day" + i + "_fn", hasDay ? IntOrDbNull(days[i - 1].Fn) : DBNull.Value);
            add("day" + i + "_an", hasDay ? IntOrDbNull(days[i - 1].An) : DBNull.Value);
        }
        add("day_count", days.Count);                                   // the PDF must print exactly this many days
        add("day_wise_capacity", BuildDayWiseCapacity(days));           // "DAY 1:MAX=..,FN=..,AN=..;DAY 2:..." (any number of days)

        // Point 15: both boxes are mandatory, so a saved form always has undertaking_accepted = 1 (the PDF prints both boxes ticked)
        add("undertaking_accepted", chkUndertaking1.Checked && chkUndertaking2.Checked);
        add("undertaking_name", EmptyToDbNull(txtUndertakingName.Text));
        add("undertaking_place", EmptyToDbNull(txtUndertakingPlace.Text));
        add("undertaking_date", EmptyToDbNull(txtUndertakingDate.Text));

        return p;
    }

    private int InsertAcceptance(List<KeyValuePair<string, object>> values)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_InsertExamSuperintendentAcceptance", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;

            foreach (KeyValuePair<string, object> kv in values)
                cmd.Parameters.AddWithValue("@" + kv.Key, kv.Value);

            // Created by (unchanged from the original page)
            loginUserNo = 43746;
            cmd.Parameters.AddWithValue("@created_by", loginUserNo);

            SqlParameter outParam = new SqlParameter("@NewAcceptanceId", SqlDbType.Int);
            outParam.Direction = ParameterDirection.Output;
            cmd.Parameters.Add(outParam);

            conn.Open();
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outParam.Value);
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
        lblMessage.Text = message;

        ClientScript.RegisterStartupScript(GetType(), "scrollToMessage",
            "(function(){var m=document.getElementById('" + lblMessage.ClientID + "');" +
            "var go=function(){setTimeout(function(){if(m&&m.scrollIntoView){m.scrollIntoView();}},60);};" +
            "if(document.readyState==='complete'){go();}else{window.addEventListener('load',go);}})();", true);
    }

    private void ShowInfo(string message)
    {
        if (!string.IsNullOrEmpty(lblMessage.Text)) return;   // never hide an error
        lblMessage.ForeColor = Color.Green;
        lblMessage.Text = message;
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
        txtEsMobile.Text = DigitsOnly(fallbackMobile, 10);
        txtTelMobile.Text = txtEsMobile.Text;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT v.es_name, v.es_mail, v.es_phone, v.venue_name, v.venue_code, v.City, v.Rc_ID,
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
                    txtEsMobile.Text = DigitsOnly(esPhone, 10);
                    txtTelMobile.Text = txtEsMobile.Text;
                }

                txtRcName.Text = BuildRcNameDisplay(rcName);

                string resolvedCity = !string.IsNullOrWhiteSpace(city) ? city : cityName;
                txtCityName.Text = resolvedCity.Trim().ToUpperInvariant();
                string code = cityCode.Trim().ToUpperInvariant();
                txtCentreCode.Text = code.Length > 5 ? code.Substring(0, 5) : code;
            }
        }
    }

    private string BuildRcNameDisplay(string rcName)
    {
        rcName = (rcName ?? "").Trim();
        if (rcName == "") return "";
        if (rcName.StartsWith("NIELIT", StringComparison.OrdinalIgnoreCase)) return rcName;
        return "NIELIT " + rcName;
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
                ShowInfo("Your previously submitted details are shown below. If you edit anything, a new version is saved; if you change nothing, the same PDF is generated again.");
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
                "SELECT TOP 1 * FROM dbo.Venue_ES_Acceptance WHERE venue_id = @v ORDER BY created_date DESC", conn))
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

    private static readonly string[,] SavedMap = new string[,]
    {
        {"txtEsDesignation","es_designation"}, {"txtNielitRcNameComm","nielit_rc_name_comm"},
        {"txtCommOrgName","comm_org_name"}, {"txtCommAddress","comm_address1"}, {"txtCommLandmark","comm_landmark"},
        {"ddlVenueStatus","venue_status"}, {"txtCommCity","comm_city"}, {"txtCommPincode","comm_pincode"},
        {"txtVenueOrgName","venue_org_name"}, {"txtVenueAddress","venue_address1"}, {"txtVenueLandmark","venue_landmark"},
        {"txtVenueCity","venue_city"}, {"txtVenuePincode","venue_pincode"},
        {"txtTelOffice","tel_office"}, {"txtTelAltMobile","tel_alt_mobile"}, {"txtTelAltEmail","tel_alt_email"},
        {"txtDmOfficeAddress","dm_office_address"}, {"txtDmCity","dm_city"}, {"txtDmPincode","dm_pincode"}, {"txtDmContact","dm_contact"}, {"txtDmEmail","dm_email"},
        {"txtPoliceAddress","police_address"}, {"txtPoliceCity","police_city"}, {"txtPolicePincode","police_pincode"}, {"txtPoliceContact","police_contact"}, {"txtPoliceEmail","police_email"},
        {"txtPostOfficeBooking","post_office_booking"}, {"txtLandlineNo","landline_no"}, {"txtTopAddress","top_address"}, {"txtTopCity","top_city"},
        {"txtTopPincode","top_pincode"}, {"txtTopMobile","top_mobile"}, {"txtTopEmail","top_email"},
        {"txtBankAcHolderName","bank_ac_holder_name"}, {"txtBankPanNumber","bank_pan_number"}, {"ddlAccountType","bank_account_type"},
        {"txtBankAccountNumber","bank_account_number"}, {"txtBankName","bank_name"}, {"txtBankBranchName","bank_branch_name"}, {"txtBankIfscCode","bank_ifsc_code"},
        {"txtAesName","aes_name"}, {"txtAesDesignation","aes_designation"}, {"txtAesMobile","aes_mobile"}, {"txtAesEmail","aes_email"},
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
            new string[]{"ddlCommState","comm_state","ddlCommDistrict","comm_district"},
            new string[]{"ddlVenueState","venue_state","ddlVenueDistrict","venue_district"},
            new string[]{"ddlDmState","dm_state","ddlDmDistrict","dm_district"},
            new string[]{"ddlPoliceState","police_state","ddlPoliceDistrict","police_district"},
            new string[]{"ddlTopState","top_state","ddlTopDistrict","top_district"}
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

        // ID card name + number are stored together as "NAME - NUMBER"
        string n, num;
        SplitIdCard(Get(row, "es_id_card_name"), out n, out num);
        vals["txtEsIdCardName"] = n; vals["txtEsIdCardNumber"] = num;
        SplitIdCard(Get(row, "aes_id_card_name_number"), out n, out num);
        vals["txtAesIdCardName"] = n; vals["txtAesIdCardNumber"] = num;

        // undertaking (both boxes are mandatory -> a saved form is always accepted)
        string acc = Get(row, "undertaking_accepted");
        bool accepted = acc == "1" || acc.Equals("True", StringComparison.OrdinalIgnoreCase);
        vals["chkUndertaking1"] = accepted ? "1" : "0";
        vals["chkUndertaking2"] = accepted ? "1" : "0";

        ApplyValues(vals, false);

        // 3) section 14 days
        List<DayRow> days = ParseSavedDays(row);
        if (days.Count > 0) BindDays(days);
    }

    private void ApplyDraft(string json)
    {
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = 400000;
        DraftPayload p = js.Deserialize<DraftPayload>(json);
        if (p == null) return;

        if (p.f != null) ApplyValues(p.f, true);

        if (p.d != null && p.d.Count > 0)
        {
            List<DayRow> list = new List<DayRow>();
            foreach (List<string> r in p.d)
            {
                if (list.Count >= MaxDays) break;
                int no = list.Count + 1;
                list.Add(MakeDay(no, "DAY " + no, CapFromDraftRow(r)));
            }
            if (list.Count > 0) BindDays(list);
        }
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

        // "Same as section 5": section 6 is a copy of section 5 and is locked again
        if (chkSameAsComm.Checked)
        {
            CopyCommToVenue();
            SetVenueLock(true);
        }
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

    // "DAY 1:MAX=100,FN=100,AN=100;DAY 2:..;"  ->  rows. Old text "DAY 1:FN=100,AN=80;" (no MAX) and old rows without
    // day_wise_capacity (day1..day5 only) are still read: the Maximum Capacity is then the bigger of FN / AN.
    private List<DayRow> ParseSavedDays(Dictionary<string, string> row)
    {
        List<DayRow> list = new List<DayRow>();
        string cap = Get(row, "day_wise_capacity");
        if (cap != "")
        {
            foreach (string part in cap.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Match m = Regex.Match(part, @"(?:MAX=(\d*),)?FN=(\d*),AN=(\d*)");
                if (!m.Success || list.Count >= MaxDays) continue;
                int no = list.Count + 1;
                string mx = m.Groups[1].Success && m.Groups[1].Value != "" ? m.Groups[1].Value : BiggerOf(m.Groups[2].Value, m.Groups[3].Value);
                list.Add(MakeDay(no, "DAY " + no, mx));
            }
        }
        if (list.Count == 0)
        {
            for (int i = 1; i <= 5; i++)
            {
                string fn = Get(row, "day" + i + "_fn");
                string an = Get(row, "day" + i + "_an");
                string mx = Get(row, "day" + i + "_max");
                if (mx == "") mx = BiggerOf(fn, an);
                if (mx == "") continue;
                int no = list.Count + 1;
                list.Add(MakeDay(no, "DAY " + no, mx));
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
            ddlState.Items.Add(new ListItem("-- Select State --", ""));
            foreach (DataRow row in dt.Rows)
                ddlState.Items.Add(new ListItem(row["Name"].ToString(), row["ID"].ToString()));

            if (SingleState)
                ddlState.SelectedValue = dt.Rows[0]["ID"].ToString();

            BindDistricts(DistrictFor(ddlState), ddlState.SelectedValue);

            TextBox fixedBox = FixedStateBox(ddlState);
            if (SingleState)
            {
                // CHANGED: the dropdown is hidden with a CSS class (state-hidden, display:none !important) because the old inline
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
        ddlDistrict.Items.Add(new ListItem("-- Select District --", ""));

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

    #region Section 6 - "Same as section 5"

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
        txtVenueLandmark.Text = txtCommLandmark.Text;
        txtVenueCity.Text = txtCommCity.Text;
        txtVenuePincode.Text = txtCommPincode.Text;

        SelectByValue(ddlVenueState, ddlCommState.SelectedValue);
        BindDistricts(ddlVenueDistrict, ddlVenueState.SelectedValue);
        SelectByValue(ddlVenueDistrict, ddlCommDistrict.SelectedValue);
    }

    private void SetVenueLock(bool locked)
    {
        txtVenueOrgName.ReadOnly = locked;
        txtVenueAddress.ReadOnly = locked;
        txtVenueLandmark.ReadOnly = locked;
        txtVenueCity.ReadOnly = locked;
        txtVenuePincode.ReadOnly = locked;
        ddlVenueState.Enabled = !locked;
        ddlVenueDistrict.Enabled = !locked;
    }

    #endregion

    #region Section 14 - dynamic days (switch case)

    private void InitDaySection()
    {
        switch (DayCaseMode)
        {
            case 1:
                BindManualDays(DefaultDayCount);
                pnlDayButtons.Visible = true;
                break;

            case 2:
                // TODO: this case still needs to be worked on - see BindDateSheetDays().
                BindDateSheetDays();
                break;

            default:
                BindManualDays(DefaultDayCount);
                pnlDayButtons.Visible = true;
                break;
        }
    }

    private void BindManualDays(int count)
    {
        if (count < MinDays) count = MinDays;
        List<DayRow> list = new List<DayRow>();
        for (int i = 1; i <= count; i++)
            list.Add(MakeDay(i, "DAY " + i, ""));
        BindDays(list);
    }

    // CASE 2 (NOT ACTIVE BY DEFAULT)
    private void BindDateSheetDays()
    {
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_GetExamDateSheet", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                da.Fill(dt);
            }
        }

        if (dt.Rows.Count == 0)
        {
            BindManualDays(DefaultDayCount);
            pnlDayButtons.Visible = true;
            return;
        }

        List<DayRow> list = new List<DayRow>();
        int n = Math.Min(dt.Rows.Count, MaxDays);
        for (int i = 0; i < n; i++)
        {
            string label = "DAY " + (i + 1);
            if (dt.Columns.Contains(DateSheetDateColumn) && dt.Rows[i][DateSheetDateColumn] != DBNull.Value)
            {
                object v = dt.Rows[i][DateSheetDateColumn];
                label += " (" + (v is DateTime ? ((DateTime)v).ToString("dd-MMM-yyyy") : v.ToString()) + ")";
            }
            list.Add(MakeDay(i + 1, label, ""));
        }
        BindDays(list);
        pnlDayButtons.Visible = false;
    }

    // NEW: one day row. FN and AN are ALWAYS the same as Maximum Capacity.
    private DayRow MakeDay(int no, string label, string max)
    {
        string m = DigitsOnly(max ?? "", 4);
        return new DayRow { DayNo = no, Label = label, Max = m, Fn = m, An = m };
    }

    private static string BiggerOf(string a, string b)
    {
        int x, y;
        bool okA = int.TryParse((a ?? "").Trim(), out x);
        bool okB = int.TryParse((b ?? "").Trim(), out y);
        if (!okA && !okB) return "";
        if (!okA) return y.ToString();
        if (!okB) return x.ToString();
        return Math.Max(x, y).ToString();
    }

    // draft row: new drafts = [max]; old drafts = [fn, an] (bigger value is used)
    private string CapFromDraftRow(List<string> r)
    {
        if (r == null || r.Count == 0) return "";
        if (r.Count == 1) return DigitsOnly(r[0], 4);
        return BiggerOf(DigitsOnly(r[0], 4), DigitsOnly(r[1], 4));
    }

    private void BindDays(List<DayRow> list)
    {
        rptDays.DataSource = list;
        rptDays.DataBind();
    }

    private List<DayRow> ReadDaysFromGrid()
    {
        List<DayRow> list = new List<DayRow>();
        foreach (RepeaterItem item in rptDays.Items)
        {
            if (item.ItemType != ListItemType.Item && item.ItemType != ListItemType.AlternatingItem) continue;

            Label lbl = (Label)item.FindControl("lblDayName");
            TextBox mx = (TextBox)item.FindControl("txtMax");

            // only Maximum Capacity is read from the browser; FN and AN are set from it here (read-only boxes are never trusted)
            string m = mx != null ? mx.Text.Trim() : "";
            list.Add(new DayRow
            {
                DayNo = item.ItemIndex + 1,
                Label = lbl != null ? lbl.Text : "DAY " + (item.ItemIndex + 1),
                Max = m,
                Fn = m,
                An = m
            });
        }
        return list;
    }

    protected void btnAddDay_Click(object sender, EventArgs e)
    {
        if (DayCaseMode != 1) return;

        lblDayMessage.Text = "";
        List<DayRow> days = ReadDaysFromGrid();
        if (days.Count >= MaxDays)
        {
            lblDayMessage.Text = "Maximum " + MaxDays + " days are allowed.";
            return;
        }

        int next = days.Count + 1;
        days.Add(MakeDay(next, "DAY " + next, ""));
        BindDays(days);
    }

    protected void btnRemoveDay_Click(object sender, EventArgs e)
    {
        if (DayCaseMode != 1) return;

        lblDayMessage.Text = "";
        List<DayRow> days = ReadDaysFromGrid();
        if (days.Count <= MinDays)
        {
            lblDayMessage.Text = "Minimum " + MinDays + " day is required.";
            return;
        }

        days.RemoveAt(days.Count - 1);
        BindDays(days);
    }

    private string BuildDayWiseCapacity(List<DayRow> days)
    {
        StringBuilder sb = new StringBuilder();
        foreach (DayRow d in days)
            sb.Append("DAY ").Append(d.DayNo).Append(":MAX=").Append(d.Max).Append(",FN=").Append(d.Max).Append(",AN=").Append(d.Max).Append(";");
        return sb.ToString();
    }

    #endregion

    #region Validation

    private void Req(List<ReqField> list, WebControl control, string label, int maxLength)
    {
        list.Add(new ReqField { Control = control, Label = label, MaxLength = maxLength });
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

        // ---------------------------------------------------------------------------------------
        // NOTE POINT 1: the WHOLE form is mandatory, except SIGNATURE, NAME, PLACE and DATE of
        // section 15 (they are intentionally NOT in this list).
        // CITY: free text - enter anything, MAX LENGTH IS 100.
        // ---------------------------------------------------------------------------------------
        List<ReqField> req = new List<ReqField>();

        // CHANGED: City Name and Centre Code are validated separately (centre code = 5 characters).
        Req(req, txtCityName, "City Name", 100);
        Req(req, txtCentreCode, "Centre Code", 5);

        // Section 1 to 3
        Req(req, txtRcName, "Name of Regional Center", 150);
        Req(req, txtEsDesignation, "Designation", 50);                         // max 50 characters (spaces counted)
        Req(req, txtEsIdCardName, "ES Identity Card Name", 50);
        Req(req, txtEsIdCardNumber, "ES Identity Card Number", 30);
        Req(req, txtEsMobile, "ES Mobile Number", 10);

        // Section 4
        Req(req, txtNielitRcNameComm, "Name of NIELIT Regional Centre/School/College/Institute", 250);

        // Section 5
        Req(req, txtCommOrgName, "Section 5 Organization Name", 100);
        Req(req, txtCommAddress, "Section 5 Permanent Address", 300);
        Req(req, txtCommLandmark, "Section 5 Permanent Land Mark", 200);   // NEW
        Req(req, ddlVenueStatus, "Status of Venue", 0);
        Req(req, txtCommCity, "Section 5 City", 100);                          // City: enter anything, max length 100
        Req(req, ddlCommState, "Section 5 State", 0);
        Req(req, ddlCommDistrict, "Section 5 District", 0);
        Req(req, txtCommPincode, "Section 5 Pincode", 6);

        // Section 6
        Req(req, txtVenueOrgName, "Section 6 Organization Name", 100);
        Req(req, txtVenueAddress, "Section 6 Permanent Address", 300);
        Req(req, txtVenueLandmark, "Section 6 Permanent Land Mark", 200);
        Req(req, txtVenueCity, "Section 6 City", 100);                         // City: enter anything, max length 100
        Req(req, ddlVenueState, "Section 6 State", 0);
        Req(req, ddlVenueDistrict, "Section 6 District", 0);
        Req(req, txtVenuePincode, "Section 6 Pincode", 6);

        // Section 7
        Req(req, txtTelOffice, "Office (Telephone Number)", 15);
        Req(req, txtTelMobile, "Mobile", 10);
        Req(req, txtTelAltMobile, "Alternate Mobile", 10);
        Req(req, txtTelEmail, "Email", 150);
        Req(req, txtTelAltEmail, "Alternate Email", 150);

        // Section 8
        Req(req, txtDmOfficeAddress, "Section 8 Address", 400);
        Req(req, txtDmCity, "Section 8 City", 100);                            // City: enter anything, max length 100
        Req(req, ddlDmState, "Section 8 State", 0);
        Req(req, ddlDmDistrict, "Section 8 District", 0);
        Req(req, txtDmPincode, "Section 8 Pincode", 6);
        Req(req, txtDmContact, "Section 8 Contact Number", 15);
        Req(req, txtDmEmail, "Section 8 Email ID", 150);

        // Section 9
        Req(req, txtPoliceAddress, "Section 9 Address", 400);
        Req(req, txtPoliceCity, "Section 9 City", 100);                        // City: enter anything, max length 100
        Req(req, ddlPoliceState, "Section 9 State", 0);
        Req(req, ddlPoliceDistrict, "Section 9 District", 0);
        Req(req, txtPolicePincode, "Section 9 Pincode", 6);
        Req(req, txtPoliceContact, "Section 9 Contact Number", 15);
        Req(req, txtPoliceEmail, "Section 9 Email ID", 150);

        // Section 10
        Req(req, txtPostOfficeBooking, "Booking Office", 300);
        Req(req, txtLandlineNo, "Telephone No. (Landline)", 15);
        Req(req, txtTopAddress, "Section 10 Address", 400);
        Req(req, txtTopCity, "Section 10 City", 100);                          // City: enter anything, max length 100
        Req(req, ddlTopState, "Section 10 State", 0);
        Req(req, ddlTopDistrict, "Section 10 District", 0);
        Req(req, txtTopPincode, "Section 10 Pincode", 6);
        Req(req, txtTopMobile, "Section 10 Mobile / Contact Number", 15);
        Req(req, txtTopEmail, "Section 10 Email ID", 150);

        // Section 12
        Req(req, txtBankAcHolderName, "Name of A/C Holder", 200);
        Req(req, txtBankPanNumber, "PAN Card Number", 10);
        Req(req, ddlAccountType, "Account Type", 0);
        Req(req, txtBankAccountNumber, "Account Number", 30);
        Req(req, txtBankName, "Name of the Bank", 150);
        Req(req, txtBankBranchName, "Branch Name", 200);
        Req(req, txtBankIfscCode, "IFSC Code", 11);

        // Section 13
        Req(req, txtAesName, "AES Name", 150);
        Req(req, txtAesDesignation, "AES Designation", 150);
        Req(req, txtAesMobile, "AES Mobile", 10);
        Req(req, txtAesEmail, "AES Email", 150);
        Req(req, txtAesIdCardName, "AES ID Card Name", 50);
        Req(req, txtAesIdCardNumber, "AES ID Card Number", 30);

        foreach (ReqField r in req)
        {
            if (IsBlank(r.Control))
                return r.Label + " is required.";

            TextBox tb = r.Control as TextBox;
            if (tb != null && r.MaxLength > 0 && tb.Text.Trim().Length > r.MaxLength)
                return r.Label + " cannot exceed " + r.MaxLength + " characters.";
        }

        // Section 14 - every displayed day needs Maximum Capacity (FN and AN take the same value) (minimum 1 day)
        List<DayRow> days = ReadDaysFromGrid();
        if (days.Count < MinDays)
            return "At least " + MinDays + " day is required in section 14.";
        foreach (DayRow d in days)
        {
            if (!IsValidDigitsMax(d.Max, 4) || d.Max == "")
                return d.Label + " Maximum Capacity is required and must be a number (maximum 4 digits).";
        }

        // Section 15 - BOTH undertaking checkboxes must be ticked
        if (!chkUndertaking1.Checked || !chkUndertaking2.Checked)
            return "Please accept both Undertaking points in section 15.";

        // ----- Format checks -----

        if (!IsValidAlphaNumericMax(txtEsIdCardNumber.Text, 30))
            return "ES ID Card Number must contain only letters and digits.";

        if (!IsValidAlphaNumericMax(txtAesIdCardNumber.Text, 30))
            return "AES ID Card Number must contain only letters and digits.";

        // 1. Mobile numbers - exactly 10 digits
        if (!IsValidDigits(txtEsMobile.Text, 10))
            return "ES Mobile Number must be exactly 10 digits.";

        if (!IsValidDigits(txtTelMobile.Text, 10))
            return "Mobile Number must be exactly 10 digits.";

        if (!IsValidDigits(txtTelAltMobile.Text, 10))
            return "Alternate Mobile Number must be exactly 10 digits.";

        if (!IsValidDigits(txtAesMobile.Text, 10))
            return "AES Mobile Number must be exactly 10 digits.";

        // 2. Pincode - numeric only, exactly 6 digits (all 5 address blocks)
        if (!IsValidDigits(txtCommPincode.Text, 6))
            return "Section 5 Pincode must contain exactly 6 digits (numbers only).";

        if (!IsValidDigits(txtVenuePincode.Text, 6))
            return "Section 6 Pincode must contain exactly 6 digits (numbers only).";

        if (!IsValidDigits(txtDmPincode.Text, 6))
            return "Section 8 Pincode must contain exactly 6 digits (numbers only).";

        if (!IsValidDigits(txtPolicePincode.Text, 6))
            return "Section 9 Pincode must contain exactly 6 digits (numbers only).";

        if (!IsValidDigits(txtTopPincode.Text, 6))
            return "Section 10 Pincode must contain exactly 6 digits (numbers only).";

        // 3. CHANGED: Telephone / contact numbers - up to 14 digits and ONE hyphen in between (hyphen optional)
        if (!IsValidPhone(txtTelOffice.Text))
            return "Office Telephone: maximum 14 digits, one hyphen (-) allowed in between.";

        if (!IsValidPhone(txtLandlineNo.Text))
            return "Landline Number: maximum 14 digits, one hyphen (-) allowed in between.";

        if (!IsValidPhone(txtDmContact.Text))
            return "District Magistrate Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";

        if (!IsValidPhone(txtPoliceContact.Text))
            return "Police Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";

        if (!IsValidPhone(txtTopMobile.Text))
            return "Post Office Contact Number: maximum 14 digits, one hyphen (-) allowed in between.";

        // 4. PAN Card - 10 characters in the format AAAAA9999A
        if (!Regex.IsMatch(txtBankPanNumber.Text.Trim(), "^[A-Z]{5}[0-9]{4}[A-Z]{1}$"))
            return "Enter a valid PAN Card number (e.g. AAAAA0000A).";

        // 5. Account Number - maximum 30 characters
        if (txtBankAccountNumber.Text.Trim().Length > 30)
            return "Account Number cannot exceed 30 characters.";

        // 6. IFSC Code - IFSC (Indian Financial System Code) in India is exactly 11 characters long.
        if (!IsValidAlphaNumericMax(txtBankIfscCode.Text, 11) || txtBankIfscCode.Text.Trim().Length != 11)
            return "IFSC Code must be exactly 11 characters (letters and digits only).";

        // 7. Email - must contain @ in the middle
        if (!IsValidEmail(txtTelEmail.Text))
            return "Telephone Email must contain @ in the middle.";

        if (!IsValidEmail(txtTelAltEmail.Text))
            return "Alternate Email must contain @ in the middle.";

        if (!IsValidEmail(txtDmEmail.Text))
            return "District Magistrate Email must contain @ in the middle.";

        if (!IsValidEmail(txtPoliceEmail.Text))
            return "Police Station Email must contain @ in the middle.";

        if (!IsValidEmail(txtTopEmail.Text))
            return "Post Office Email must contain @ in the middle.";

        if (!IsValidEmail(txtAesEmail.Text))
            return "AES Email must contain @ in the middle.";

        return "";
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

    // CHANGED email rule: exactly ONE '@', at least ONE dot in the address, any number of dots before and after the '@',
    // no spaces, and the address cannot start or end with a dot.
    private bool IsValidEmail(string value)
    {
        if (string.IsNullOrEmpty(value))
            return true;

        value = value.Trim();

        if (value.IndexOf(' ') != -1) return false;                  // no spaces

        int atPosition = value.IndexOf('@');

        if (atPosition <= 0 || atPosition >= value.Length - 1)       // text needed on both sides of '@'
            return false;

        if (value.IndexOf('@', atPosition + 1) != -1)                // only 1 '@'
            return false;

        if (value.IndexOf('.') == -1)                                // minimum 1 dot (before or after '@')
            return false;

        if (value[0] == '.' || value[value.Length - 1] == '.')       // cannot start / end with a dot
            return false;

        return true;
    }

    // NEW: telephone check - empty is allowed here (the required check is done separately),
    // otherwise digits with ONE hyphen strictly in between, maximum 14 digits.
    private bool IsValidPhone(string value)
    {
        if (string.IsNullOrEmpty(value)) return true;
        value = value.Trim();
        if (!PhoneRegex.IsMatch(value)) return false;                // digits, at most one hyphen, not first / last
        return value.Replace("-", "").Length <= PhoneMaxDigits;
    }

    // NEW: server-side cleanup for telephone fields (keeps digits and only the FIRST hyphen, max 14 digits)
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
        txtEsMobile.Text = DigitsOnly(txtEsMobile.Text, 10);
        txtTelMobile.Text = DigitsOnly(txtTelMobile.Text, 10);
        txtTelAltMobile.Text = DigitsOnly(txtTelAltMobile.Text, 10);
        txtAesMobile.Text = DigitsOnly(txtAesMobile.Text, 10);
        txtCommPincode.Text = DigitsOnly(txtCommPincode.Text, 6);
        txtVenuePincode.Text = DigitsOnly(txtVenuePincode.Text, 6);
        txtDmPincode.Text = DigitsOnly(txtDmPincode.Text, 6);
        txtPolicePincode.Text = DigitsOnly(txtPolicePincode.Text, 6);
        txtTopPincode.Text = DigitsOnly(txtTopPincode.Text, 6);
        txtTelOffice.Text = PhoneClean(txtTelOffice.Text);   // CHANGED: 14 digits + one hyphen
        txtLandlineNo.Text = PhoneClean(txtLandlineNo.Text);   // CHANGED: 14 digits + one hyphen
        txtDmContact.Text = PhoneClean(txtDmContact.Text);   // CHANGED: 14 digits + one hyphen
        txtPoliceContact.Text = PhoneClean(txtPoliceContact.Text);   // CHANGED: 14 digits + one hyphen
        txtTopMobile.Text = PhoneClean(txtTopMobile.Text);   // CHANGED: 14 digits + one hyphen
        txtBankPanNumber.Text = AlphaNumericOnly(txtBankPanNumber.Text, 10);
        txtBankIfscCode.Text = AlphaNumericOnly(txtBankIfscCode.Text, 11);
        txtEsIdCardNumber.Text = AlphaNumericOnly(txtEsIdCardNumber.Text, 30);
        txtAesIdCardNumber.Text = AlphaNumericOnly(txtAesIdCardNumber.Text, 30);
    }

    #endregion

    #region Helpers

    // CHANGED: BuildCityCentreDisplay() removed - city name and centre code are now separate fields.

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

    protected void txtUndertakingDate_TextChanged(object sender, EventArgs e)
    {

    }

    protected void txtEsIdCardName_TextChanged(object sender, EventArgs e)
    {

    }
}
