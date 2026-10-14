using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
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
    // SECTION 14 (days) SETTINGS
    // DayCaseMode works like a switch case:
    //   1 = CASE 1 (DEFAULT) : user adds / removes days with buttons, minimum 1 day.
    //   2 = CASE 2           : days are fetched from table E_Date_Sheet using stored procedure USP_GetExamDateSheet.
    // FOR NOW BY DEFAULT WE USE CASE 1.
    // ---------------------------------------------------------------------------------------------
    private static readonly int DayCaseMode = 1;
    private const int DefaultDayCount = 5;   // days shown when the page opens (CASE 1)
    private const int MinDays = 1;           // minimum 1 day must always remain
    private const int MaxDays = 15;          // upper safety limit for the Add Day button
    // TODO (CASE 2): name of the exam-date column in E_Date_Sheet. Edit this after checking the table.
    private const string DateSheetDateColumn = "exam_date";

    // One row of section 14
    public class DayRow
    {
        public int DayNo { get; set; }
        public string Label { get; set; }
        public string Fn { get; set; }
        public string An { get; set; }
    }

    // Used by ValidateForm to check mandatory fields in one place
    private class ReqField
    {
        public WebControl Control;
        public string Label;
        public int MaxLength;   // 0 = no length check
    }

    // Values read from the saved venue record (kept in ViewState, so they cannot be edited from the browser)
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

    protected void Page_Load(object sender, EventArgs e)
    {
        //if (Session["kxyz"] == null || Request.Cookies["kxyz"] == null ||
        //    Session["kxyz"].ToString() != Request.Cookies["kxyz"].Value)
        //{
        //    Response.Redirect("~/e_loginform.aspx", false);
        //    return;
        //}
        loginUserNo = Convert.ToInt32(Session["UserID"]);
        if (!IsPostBack)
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

            // The form opens only after the OTP check of ExamCentreConsent.aspx (email + SMS) for THIS venue.
            // (To open the form directly while testing, comment out the "verified" part of this condition.)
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

            // City/centre, Regional Center name, ES mobile and ES email are fetched directly from the saved venue record.
            // Query-string values remain only as a fallback for old links.
            // (The prefilled boxes are ReadOnly="true" in the .aspx.)
            LoadVenuePrefillData(venueId);

            // STATE / DISTRICT drop downs (stored procedures)
            BindAllStates();

            // SECTION 14 - days (switch case)
            InitDaySection();

            // RE-OPEN SUPPORT: remember when the page was opened, and if this venue already has a saved
            // acceptance row, fill the whole form with the LAST saved data so the ES can edit it.
            ViewState["OpenedOn"] = DateTime.Now.ToString(DtFormat);
            LoadExistingAcceptance(venueId);
        }

        // The consent-PDF box needs the venue on EVERY request (it hides itself until the first submit).
        int panelVenueId;
        if (int.TryParse(hdnVenueId.Value, out panelVenueId))
            ucConsentUpload.VenueId = panelVenueId;
    }

    #region Submit / Clear

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        //if (!Page.IsValid) return;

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

        // CASE 1 (re-open, nothing edited): the form is identical to the last saved row, so NO new row is inserted.
        // A popup is shown instead, with a Submit button that only shows the PDF of the last saved data.
        int venueIdForCheck;
        if (int.TryParse(hdnVenueId.Value, out venueIdForCheck) && venueIdForCheck > 0)
        {
            DataRow latestRow = GetLatestAcceptanceRow(venueIdForCheck);
            if (latestRow != null && FormMatchesRow(latestRow))
            {
                ShowNoChangePopup(latestRow);
                return;
            }
        }

        // CASE 2 (re-open and edited) and a first-time submit both come here: a NEW row is inserted as normal.
        int newId = 0;
        List<DayRow> days = ReadDaysFromGrid();

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_InsertExamSuperintendentAcceptance", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@venue_id", Convert.ToInt32(hdnVenueId.Value));

            NormalizeFormValues();

            // City & ES details
            cmd.Parameters.AddWithValue("@city_name_centre_code", txtCityNameCentreCode.Text.Trim());
            // Section 1 is now the NAME OF REGIONAL CENTER ("NIELIT " + RC name) -> NEW parameter @rc_name.
            cmd.Parameters.AddWithValue("@rc_name", txtRcName.Text.Trim());
            // The ES name is no longer typed on this form; the name saved with the venue record is still sent.
            cmd.Parameters.AddWithValue("@es_name", EmptyToDbNull(EsNameFromVenue));
            cmd.Parameters.AddWithValue("@es_designation", txtEsDesignation.Text.Trim());
            cmd.Parameters.AddWithValue("@es_id_card_name", EmptyToDbNull(CombineIdCardDetails(txtEsIdCardName.Text, txtEsIdCardNumber.Text)));
            cmd.Parameters.AddWithValue("@es_mobile", EmptyToDbNull(txtEsMobile.Text));

            // Point 4 NIELIT Regional Centre / School / College / Institute name
            cmd.Parameters.AddWithValue("@nielit_rc_name_comm", EmptyToDbNull(txtNielitRcNameComm.Text));

            // Point 5 Communication Address (Organization name + ONE address + City | State | District | Pincode)
            cmd.Parameters.AddWithValue("@comm_org_name", EmptyToDbNull(txtCommOrgName.Text));        // NEW
            cmd.Parameters.AddWithValue("@comm_address1", EmptyToDbNull(txtCommAddress.Text));        // the single "Address"
            cmd.Parameters.AddWithValue("@venue_status", EmptyToDbNull(ddlVenueStatus.SelectedValue));
            cmd.Parameters.AddWithValue("@comm_city", EmptyToDbNull(txtCommCity.Text));
            cmd.Parameters.AddWithValue("@comm_state", EmptyToDbNull(SelText(ddlCommState)));
            cmd.Parameters.AddWithValue("@comm_district", EmptyToDbNull(SelText(ddlCommDistrict)));   // NEW
            cmd.Parameters.AddWithValue("@comm_pincode", EmptyToDbNull(txtCommPincode.Text));

            // Point 6 Venue Address
            cmd.Parameters.AddWithValue("@venue_org_name", EmptyToDbNull(txtVenueOrgName.Text));
            cmd.Parameters.AddWithValue("@venue_address1", EmptyToDbNull(txtVenueAddress.Text));      // the single "Address"
            cmd.Parameters.AddWithValue("@venue_landmark", EmptyToDbNull(txtVenueLandmark.Text));
            cmd.Parameters.AddWithValue("@venue_city", EmptyToDbNull(txtVenueCity.Text));
            cmd.Parameters.AddWithValue("@venue_state", EmptyToDbNull(SelText(ddlVenueState)));
            cmd.Parameters.AddWithValue("@venue_district", EmptyToDbNull(SelText(ddlVenueDistrict))); // NEW
            cmd.Parameters.AddWithValue("@venue_pincode", EmptyToDbNull(txtVenuePincode.Text));

            // Point 7 Telephone
            cmd.Parameters.AddWithValue("@tel_office", EmptyToDbNull(txtTelOffice.Text));
            cmd.Parameters.AddWithValue("@tel_mobile", EmptyToDbNull(txtTelMobile.Text));
            cmd.Parameters.AddWithValue("@tel_alt_mobile", EmptyToDbNull(txtTelAltMobile.Text));
            cmd.Parameters.AddWithValue("@tel_email", EmptyToDbNull(txtTelEmail.Text));
            cmd.Parameters.AddWithValue("@tel_alt_email", EmptyToDbNull(txtTelAltEmail.Text));

            // Point 8 District Magistrate
            cmd.Parameters.AddWithValue("@dm_office_address", EmptyToDbNull(txtDmOfficeAddress.Text));
            cmd.Parameters.AddWithValue("@dm_city", EmptyToDbNull(txtDmCity.Text));
            cmd.Parameters.AddWithValue("@dm_state", EmptyToDbNull(SelText(ddlDmState)));
            cmd.Parameters.AddWithValue("@dm_district", EmptyToDbNull(SelText(ddlDmDistrict)));       // NEW
            cmd.Parameters.AddWithValue("@dm_pincode", EmptyToDbNull(txtDmPincode.Text));
            cmd.Parameters.AddWithValue("@dm_contact", EmptyToDbNull(txtDmContact.Text));             // NEW (was collected but never sent)
            cmd.Parameters.AddWithValue("@dm_email", EmptyToDbNull(txtDmEmail.Text));                 // NEW (was collected but never sent)

            // Point 9 Police Station
            cmd.Parameters.AddWithValue("@police_address", EmptyToDbNull(txtPoliceAddress.Text));
            cmd.Parameters.AddWithValue("@police_city", EmptyToDbNull(txtPoliceCity.Text));
            cmd.Parameters.AddWithValue("@police_state", EmptyToDbNull(SelText(ddlPoliceState)));
            cmd.Parameters.AddWithValue("@police_district", EmptyToDbNull(SelText(ddlPoliceDistrict))); // NEW
            cmd.Parameters.AddWithValue("@police_pincode", EmptyToDbNull(txtPolicePincode.Text));
            cmd.Parameters.AddWithValue("@police_contact", EmptyToDbNull(txtPoliceContact.Text));
            cmd.Parameters.AddWithValue("@police_email", EmptyToDbNull(txtPoliceEmail.Text));

            // Point 10 Post Office
            cmd.Parameters.AddWithValue("@post_office_booking", EmptyToDbNull(txtPostOfficeBooking.Text));
            cmd.Parameters.AddWithValue("@landline_no", EmptyToDbNull(txtLandlineNo.Text));
            cmd.Parameters.AddWithValue("@top_address", EmptyToDbNull(txtTopAddress.Text));
            cmd.Parameters.AddWithValue("@top_city", EmptyToDbNull(txtTopCity.Text));
            cmd.Parameters.AddWithValue("@top_state", EmptyToDbNull(SelText(ddlTopState)));
            cmd.Parameters.AddWithValue("@top_district", EmptyToDbNull(SelText(ddlTopDistrict)));     // NEW
            cmd.Parameters.AddWithValue("@top_pincode", EmptyToDbNull(txtTopPincode.Text));
            cmd.Parameters.AddWithValue("@top_mobile", EmptyToDbNull(txtTopMobile.Text));             // NEW (was collected but never sent)
            cmd.Parameters.AddWithValue("@top_email", EmptyToDbNull(txtTopEmail.Text));               // NEW (was collected but never sent)

            // Point 12 Bank Details
            cmd.Parameters.AddWithValue("@bank_ac_holder_name", txtBankAcHolderName.Text.Trim());
            cmd.Parameters.AddWithValue("@bank_pan_number", EmptyToDbNull(txtBankPanNumber.Text.ToUpper()));
            cmd.Parameters.AddWithValue("@bank_account_type", EmptyToDbNull(ddlAccountType.SelectedValue));
            cmd.Parameters.AddWithValue("@bank_account_number", txtBankAccountNumber.Text.Trim());
            cmd.Parameters.AddWithValue("@bank_name", EmptyToDbNull(txtBankName.Text));
            cmd.Parameters.AddWithValue("@bank_branch_name", EmptyToDbNull(txtBankBranchName.Text));
            cmd.Parameters.AddWithValue("@bank_ifsc_code", txtBankIfscCode.Text.Trim().ToUpper());

            // Point 13 AES (ID card name and number are 2 separate boxes, saved in the same existing column)
            cmd.Parameters.AddWithValue("@aes_name", EmptyToDbNull(txtAesName.Text));
            cmd.Parameters.AddWithValue("@aes_designation", EmptyToDbNull(txtAesDesignation.Text));
            cmd.Parameters.AddWithValue("@aes_mobile", EmptyToDbNull(txtAesMobile.Text));
            cmd.Parameters.AddWithValue("@aes_email", EmptyToDbNull(txtAesEmail.Text));
            cmd.Parameters.AddWithValue("@aes_id_card_name_number", EmptyToDbNull(CombineIdCardDetails(txtAesIdCardName.Text, txtAesIdCardNumber.Text)));

            // Point 14 Day-wise capacity
            // Days 1 to 5 still go to the existing @dayN_fn / @dayN_an parameters (so the existing table / PDF keep working).
            for (int i = 1; i <= 5; i++)
            {
                bool hasDay = i <= days.Count;
                cmd.Parameters.AddWithValue("@day" + i + "_fn", hasDay ? IntOrDbNull(days[i - 1].Fn) : DBNull.Value);
                cmd.Parameters.AddWithValue("@day" + i + "_an", hasDay ? IntOrDbNull(days[i - 1].An) : DBNull.Value);
            }
            // NEW: the full dynamic list (any number of days) -> "DAY 1:FN=100,AN=80;DAY 2:FN=...,AN=...;"
            cmd.Parameters.AddWithValue("@day_count", days.Count);
            cmd.Parameters.AddWithValue("@day_wise_capacity", BuildDayWiseCapacity(days));

            // Point 15 Undertaking (both checkboxes are mandatory, SIGNATURE / NAME / PLACE / DATE are non-mandatory)
            cmd.Parameters.AddWithValue("@undertaking_accepted", chkUndertaking1.Checked && chkUndertaking2.Checked);
            cmd.Parameters.AddWithValue("@undertaking_name", EmptyToDbNull(txtUndertakingName.Text));
            cmd.Parameters.AddWithValue("@undertaking_place", EmptyToDbNull(txtUndertakingPlace.Text));
            cmd.Parameters.AddWithValue("@undertaking_date", EmptyToDbNull(txtUndertakingDate.Text));

            // Created by
            //loginUserNo = Convert.ToInt32(Session["UserID"]);
            loginUserNo = 43746;
            int createdBy = loginUserNo;

            // string createdByValue = "SYSTEM";
            //if (Session["username"] != null)
            //    createdByValue = Session["username"].ToString();
            cmd.Parameters.AddWithValue("@created_by", createdBy);

            // Output parameter
            SqlParameter outParam = new SqlParameter("@NewAcceptanceId", SqlDbType.Int);
            outParam.Direction = ParameterDirection.Output;
            cmd.Parameters.Add(outParam);

            conn.Open();
            cmd.ExecuteNonQuery();
            newId = Convert.ToInt32(outParam.Value);
        }

        // 1) Data has been sent to the server (above).
        // 2) The PDF of the whole page along with the saved data is generated by the PDF page.
        if (newId > 0)
        {
            int submittedVenueId = Convert.ToInt32(hdnVenueId.Value);

            // Remember that Submit was clicked: from now on the upload box is shown for this venue.
            ConsentUploadPanel.RecordSubmit(submittedVenueId, newId);

            // The next page starts the PDF download (mode=download, as before) and shows the upload box.
            string venueToken = EncryptDecrypt.EncryptString(submittedVenueId.ToString());
            Response.Redirect("~/HO/ConsentUpload.aspx?v=" + HttpUtility.UrlEncode(venueToken) +
                              "&id=" + newId + "&dl=1", false);
        }
        else
        {
            ShowError("Something went wrong while saving. Please try again.");
        }

    }

    protected void btnClear_Click(object sender, EventArgs e)
    {
        Response.Redirect(Request.Url.ToString(), false);
    }

    private void ShowError(string message)
    {
        lblMessage.ForeColor = Color.Red;
        lblMessage.Text = message;

        // The page keeps its scroll position after a postback, so bring the message into view.
        ClientScript.RegisterStartupScript(GetType(), "scrollToMessage",
            "(function(){var m=document.getElementById('" + lblMessage.ClientID + "');" +
            "var go=function(){setTimeout(function(){if(m&&m.scrollIntoView){m.scrollIntoView();}},60);};" +
            "if(document.readyState==='complete'){go();}else{window.addEventListener('load',go);}})();", true);
    }

    #endregion

    #region Prefill (CITY NAME & CENTRE CODE, REGIONAL CENTER, MOBILE, EMAIL)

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
                string venueName = DbString(rdr["venue_name"]);
                string venueCode = DbString(rdr["venue_code"]);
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
                    txtTelMobile.Text = txtEsMobile.Text;   // section 7 MOBILE is prefilled the same way
                }

                // Section 1: NAME OF REGIONAL CENTER = "NIELIT " + Regional Center name from the venue's Rc_ID
                txtRcName.Text = BuildRcNameDisplay(rcName);

                // City Name & Centre Code comes from RC dashboard venue data.
                txtCityNameCentreCode.Text = BuildCityCentreDisplay(city, cityName, cityCode, venueName, venueCode);
            }
        }
    }

    private string BuildRcNameDisplay(string rcName)
    {
        rcName = (rcName ?? "").Trim();
        if (rcName == "") return "";
        if (rcName.StartsWith("NIELIT", StringComparison.OrdinalIgnoreCase)) return rcName;   // do not double the prefix
        return "NIELIT " + rcName;
    }

    #endregion

    #region STATE / DISTRICT drop downs

    // STATE drop down  -> stored procedure USP_GetStatesByCourseRc  (@course_id, @rc_id)
    // DISTRICT drop down -> stored procedure USP_GetDistrictsByState (@state_id)
    // (Both are in the SQL script ExamSuperintendentAcceptance_StoredProcedures.sql - edit them there if the logic changes.)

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

        foreach (DropDownList ddlState in AllStateDropDowns())
        {
            ddlState.Items.Clear();
            ddlState.Items.Add(new ListItem("-- Select State --", ""));
            foreach (DataRow row in dt.Rows)
                ddlState.Items.Add(new ListItem(row["Name"].ToString(), row["ID"].ToString()));

            // Only one state allowed for this RC -> pre-select it (same behaviour as the RC dashboard)
            if (dt.Rows.Count == 1)
                ddlState.SelectedValue = dt.Rows[0]["ID"].ToString();

            BindDistricts(DistrictFor(ddlState), ddlState.SelectedValue);
        }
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

    // One handler for all 5 STATE drop downs: reload the matching DISTRICT drop down.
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

    // Copies ALL section 5 sub-sections (Organization, Address, City, State, District, Pincode) into section 6.
    private void CopyCommToVenue()
    {
        txtVenueOrgName.Text = txtCommOrgName.Text;
        txtVenueAddress.Text = txtCommAddress.Text;
        txtVenueCity.Text = txtCommCity.Text;
        txtVenuePincode.Text = txtCommPincode.Text;

        SelectByValue(ddlVenueState, ddlCommState.SelectedValue);
        BindDistricts(ddlVenueDistrict, ddlVenueState.SelectedValue);
        SelectByValue(ddlVenueDistrict, ddlCommDistrict.SelectedValue);
    }

    // Server side ReadOnly / disabled: the copied values are kept in ViewState and are not overwritten by the browser.
    private void SetVenueLock(bool locked)
    {
        txtVenueOrgName.ReadOnly = locked;
        txtVenueAddress.ReadOnly = locked;
        txtVenueCity.ReadOnly = locked;
        txtVenuePincode.ReadOnly = locked;
        ddlVenueState.Enabled = !locked;
        ddlVenueDistrict.Enabled = !locked;
        // txtVenueLandmark has no counterpart in section 5, so it stays editable.
    }

    #endregion

    #region Section 14 - dynamic days (switch case)

    private void InitDaySection()
    {
        switch (DayCaseMode)
        {
            case 1:
                // CASE 1: user can add or subtract days (minimum 1 day).
                BindManualDays(DefaultDayCount);
                pnlDayButtons.Visible = true;
                break;

            case 2:
                // CASE 2: days are fetched from table E_Date_Sheet (stored procedure USP_GetExamDateSheet).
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
            list.Add(new DayRow { DayNo = i, Label = "DAY " + i, Fn = "", An = "" });
        BindDays(list);
    }

    // CASE 2 (NOT ACTIVE BY DEFAULT)
    // Reads the date sheet through USP_GetExamDateSheet (select * from E_Date_Sheet order by entry_date desc).
    // TODO: edit USP_GetExamDateSheet to return only the rows of the current exam (see the SQL script),
    //       then set DateSheetDateColumn above so the date is shown next to each DAY.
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
            // Nothing in the date sheet -> fall back to CASE 1 so the form can still be filled.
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
            list.Add(new DayRow { DayNo = i + 1, Label = label, Fn = "", An = "" });
        }
        BindDays(list);
        pnlDayButtons.Visible = false;   // days come from the table, so no add / subtract buttons
    }

    private void BindDays(List<DayRow> list)
    {
        rptDays.DataSource = list;
        rptDays.DataBind();
    }

    // Reads the current values of the day rows (works for both cases).
    private List<DayRow> ReadDaysFromGrid()
    {
        List<DayRow> list = new List<DayRow>();
        foreach (RepeaterItem item in rptDays.Items)
        {
            if (item.ItemType != ListItemType.Item && item.ItemType != ListItemType.AlternatingItem) continue;

            Label lbl = (Label)item.FindControl("lblDayName");
            TextBox fn = (TextBox)item.FindControl("txtFn");
            TextBox an = (TextBox)item.FindControl("txtAn");

            list.Add(new DayRow
            {
                DayNo = item.ItemIndex + 1,
                Label = lbl != null ? lbl.Text : "DAY " + (item.ItemIndex + 1),
                Fn = fn != null ? fn.Text.Trim() : "",
                An = an != null ? an.Text.Trim() : ""
            });
        }
        return list;
    }

    protected void btnAddDay_Click(object sender, EventArgs e)
    {
        if (DayCaseMode != 1) return;   // only CASE 1 lets the user add days

        lblDayMessage.Text = "";
        List<DayRow> days = ReadDaysFromGrid();
        if (days.Count >= MaxDays)
        {
            lblDayMessage.Text = "Maximum " + MaxDays + " days are allowed.";
            return;
        }

        int next = days.Count + 1;
        days.Add(new DayRow { DayNo = next, Label = "DAY " + next, Fn = "", An = "" });
        BindDays(days);
    }

    protected void btnRemoveDay_Click(object sender, EventArgs e)
    {
        if (DayCaseMode != 1) return;   // only CASE 1 lets the user subtract days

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
            sb.Append("DAY ").Append(d.DayNo).Append(":FN=").Append(d.Fn).Append(",AN=").Append(d.An).Append(";");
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

        Req(req, txtCityNameCentreCode, "City Name & Centre Code", 50);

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
        Req(req, txtCommAddress, "Section 5 Address", 300);
        Req(req, ddlVenueStatus, "Status of Venue", 0);
        Req(req, txtCommCity, "Section 5 City", 100);                          // City: enter anything, max length 100
        Req(req, ddlCommState, "Section 5 State", 0);
        Req(req, ddlCommDistrict, "Section 5 District", 0);
        Req(req, txtCommPincode, "Section 5 Pincode", 6);

        // Section 6
        Req(req, txtVenueOrgName, "Section 6 Organization Name", 100);
        Req(req, txtVenueAddress, "Section 6 Address", 300);
        Req(req, txtVenueLandmark, "Section 6 Permanent Land Mark", 200);
        Req(req, txtVenueCity, "Section 6 City", 100);                         // City: enter anything, max length 100
        Req(req, ddlVenueState, "Section 6 State", 0);
        Req(req, ddlVenueDistrict, "Section 6 District", 0);
        Req(req, txtVenuePincode, "Section 6 Pincode", 6);

        // Section 7
        Req(req, txtTelOffice, "Office (Telephone Number)", 10);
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
        Req(req, txtDmContact, "Section 8 Contact Number", 10);
        Req(req, txtDmEmail, "Section 8 Email ID", 150);

        // Section 9
        Req(req, txtPoliceAddress, "Section 9 Address", 400);
        Req(req, txtPoliceCity, "Section 9 City", 100);                        // City: enter anything, max length 100
        Req(req, ddlPoliceState, "Section 9 State", 0);
        Req(req, ddlPoliceDistrict, "Section 9 District", 0);
        Req(req, txtPolicePincode, "Section 9 Pincode", 6);
        Req(req, txtPoliceContact, "Section 9 Contact Number", 10);
        Req(req, txtPoliceEmail, "Section 9 Email ID", 150);

        // Section 10
        Req(req, txtPostOfficeBooking, "Booking Office", 300);
        Req(req, txtLandlineNo, "Telephone No. (Landline)", 10);
        Req(req, txtTopAddress, "Section 10 Address", 400);
        Req(req, txtTopCity, "Section 10 City", 100);                          // City: enter anything, max length 100
        Req(req, ddlTopState, "Section 10 State", 0);
        Req(req, ddlTopDistrict, "Section 10 District", 0);
        Req(req, txtTopPincode, "Section 10 Pincode", 6);
        Req(req, txtTopMobile, "Section 10 Mobile / Contact Number", 10);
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

        // Section 14 - every displayed day needs FN and AN (minimum 1 day)
        List<DayRow> days = ReadDaysFromGrid();
        if (days.Count < MinDays)
            return "At least " + MinDays + " day is required in section 14.";
        foreach (DayRow d in days)
        {
            if (!IsValidDigitsMax(d.Fn, 4) || d.Fn == "")
                return d.Label + " FN candidates is required and must be a number (maximum 4 digits).";
            if (!IsValidDigitsMax(d.An, 4) || d.An == "")
                return d.Label + " AN candidates is required and must be a number (maximum 4 digits).";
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

        // 3. Telephone / contact numbers - maximum 10 digits
        if (!IsValidDigitsMax(txtTelOffice.Text, 10))
            return "Office Telephone cannot exceed 10 digits.";

        if (!IsValidDigitsMax(txtLandlineNo.Text, 10))
            return "Landline Number cannot exceed 10 digits.";

        if (!IsValidDigitsMax(txtDmContact.Text, 10))
            return "District Magistrate Contact Number cannot exceed 10 digits.";

        if (!IsValidDigitsMax(txtPoliceContact.Text, 10))
            return "Police Contact Number cannot exceed 10 digits.";

        if (!IsValidDigitsMax(txtTopMobile.Text, 10))
            return "Post Office Contact Number cannot exceed 10 digits.";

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

    private bool IsValidEmail(string value)
    {
        if (string.IsNullOrEmpty(value))
            return true;

        value = value.Trim();

        int atPosition = value.IndexOf('@');

        if (atPosition <= 0 || atPosition >= value.Length - 1)
            return false;

        if (value.IndexOf('@', atPosition + 1) != -1)
            return false;

        return true;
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
        txtTelOffice.Text = DigitsOnly(txtTelOffice.Text, 10);
        txtLandlineNo.Text = DigitsOnly(txtLandlineNo.Text, 10);
        txtDmContact.Text = DigitsOnly(txtDmContact.Text, 10);
        txtPoliceContact.Text = DigitsOnly(txtPoliceContact.Text, 10);
        txtTopMobile.Text = DigitsOnly(txtTopMobile.Text, 10);
        txtBankPanNumber.Text = AlphaNumericOnly(txtBankPanNumber.Text, 10);
        txtBankIfscCode.Text = AlphaNumericOnly(txtBankIfscCode.Text, 11);
        txtEsIdCardNumber.Text = AlphaNumericOnly(txtEsIdCardNumber.Text, 30);
        txtAesIdCardNumber.Text = AlphaNumericOnly(txtAesIdCardNumber.Text, 30);
    }

    #endregion

    #region Re-open an already submitted form (edit again)

    // Date + time format used in the popups
    private const string DtFormat = "dd-MMM-yyyy hh:mm:ss tt";

    // Time at which this page was opened (stored once, on the first load)
    private string OpenedOnText
    {
        get { object o = ViewState["OpenedOn"]; return o == null ? DateTime.Now.ToString(DtFormat) : (string)o; }
    }

    // Fields that always come from the venue record (read-only boxes). They are NOT overwritten from the saved row,
    // but they ARE compared, so if the venue record changed since the last submit the form counts as "changed".
    private static readonly string[] VenueDrivenKeys =
        { "city_name_centre_code", "rc_name", "es_mobile", "tel_mobile", "tel_email" };

    // Latest saved acceptance row of this venue (null = never submitted before)
    private DataRow GetLatestAcceptanceRow(int venueId)
    {
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT TOP 1 * FROM Venue_ES_Acceptance WHERE venue_id = @venue_id ORDER BY ID DESC", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", venueId);
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                da.Fill(dt);
            }
        }
        return dt.Rows.Count > 0 ? dt.Rows[0] : null;
    }

    // Column name of the saved row -> control on this page (simple 1:1 fields).
    private Dictionary<string, WebControl> AcceptanceMap()
    {
        Dictionary<string, WebControl> m = new Dictionary<string, WebControl>();

        m["city_name_centre_code"] = txtCityNameCentreCode;
        m["rc_name"] = txtRcName;
        m["es_designation"] = txtEsDesignation;
        m["es_mobile"] = txtEsMobile;
        m["nielit_rc_name_comm"] = txtNielitRcNameComm;

        m["comm_org_name"] = txtCommOrgName;
        m["comm_address1"] = txtCommAddress;
        m["venue_status"] = ddlVenueStatus;
        m["comm_city"] = txtCommCity;
        m["comm_state"] = ddlCommState;
        m["comm_district"] = ddlCommDistrict;
        m["comm_pincode"] = txtCommPincode;

        m["venue_org_name"] = txtVenueOrgName;
        m["venue_address1"] = txtVenueAddress;
        m["venue_landmark"] = txtVenueLandmark;
        m["venue_city"] = txtVenueCity;
        m["venue_state"] = ddlVenueState;
        m["venue_district"] = ddlVenueDistrict;
        m["venue_pincode"] = txtVenuePincode;

        m["tel_office"] = txtTelOffice;
        m["tel_mobile"] = txtTelMobile;
        m["tel_alt_mobile"] = txtTelAltMobile;
        m["tel_email"] = txtTelEmail;
        m["tel_alt_email"] = txtTelAltEmail;

        m["dm_office_address"] = txtDmOfficeAddress;
        m["dm_city"] = txtDmCity;
        m["dm_state"] = ddlDmState;
        m["dm_district"] = ddlDmDistrict;
        m["dm_pincode"] = txtDmPincode;
        m["dm_contact"] = txtDmContact;
        m["dm_email"] = txtDmEmail;

        m["police_address"] = txtPoliceAddress;
        m["police_city"] = txtPoliceCity;
        m["police_state"] = ddlPoliceState;
        m["police_district"] = ddlPoliceDistrict;
        m["police_pincode"] = txtPolicePincode;
        m["police_contact"] = txtPoliceContact;
        m["police_email"] = txtPoliceEmail;

        m["post_office_booking"] = txtPostOfficeBooking;
        m["landline_no"] = txtLandlineNo;
        m["top_address"] = txtTopAddress;
        m["top_city"] = txtTopCity;
        m["top_state"] = ddlTopState;
        m["top_district"] = ddlTopDistrict;
        m["top_pincode"] = txtTopPincode;
        m["top_mobile"] = txtTopMobile;
        m["top_email"] = txtTopEmail;

        m["bank_ac_holder_name"] = txtBankAcHolderName;
        m["bank_pan_number"] = txtBankPanNumber;
        m["bank_account_type"] = ddlAccountType;
        m["bank_account_number"] = txtBankAccountNumber;
        m["bank_name"] = txtBankName;
        m["bank_branch_name"] = txtBankBranchName;
        m["bank_ifsc_code"] = txtBankIfscCode;

        m["aes_name"] = txtAesName;
        m["aes_designation"] = txtAesDesignation;
        m["aes_mobile"] = txtAesMobile;
        m["aes_email"] = txtAesEmail;

        m["undertaking_name"] = txtUndertakingName;
        m["undertaking_place"] = txtUndertakingPlace;
        m["undertaking_date"] = txtUndertakingDate;

        return m;
    }

    // STATUS OF VENUE and ACCOUNT TYPE are saved by value; every other drop down (state / district) is saved by its text.
    private bool IsValueDropDown(DropDownList ddl)
    {
        return ddl == ddlVenueStatus || ddl == ddlAccountType;
    }

    private static string N(string v)
    {
        return (v ?? "").Trim().Replace("\r\n", "\n");
    }

    private static string Col(DataRow r, string col)
    {
        if (r == null || !r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return "";
        return N(Convert.ToString(r[col]));
    }

    private string ControlValue(WebControl c)
    {
        TextBox tb = c as TextBox;
        if (tb != null) return N(tb.Text);

        DropDownList ddl = (DropDownList)c;
        return IsValueDropDown(ddl) ? N(ddl.SelectedValue) : N(SelText(ddl));
    }

    // The whole form as key / value pairs (same keys as RowValues, so the two can be compared).
    private Dictionary<string, string> FormValues()
    {
        NormalizeFormValues();

        Dictionary<string, string> d = new Dictionary<string, string>();
        foreach (KeyValuePair<string, WebControl> kv in AcceptanceMap())
            d[kv.Key] = ControlValue(kv.Value);

        d["es_id_card_name"] = N(CombineIdCardDetails(txtEsIdCardName.Text, txtEsIdCardNumber.Text));
        d["aes_id_card_name_number"] = N(CombineIdCardDetails(txtAesIdCardName.Text, txtAesIdCardNumber.Text));
        d["days"] = BuildDayWiseCapacity(ReadDaysFromGrid());
        d["undertaking_accepted"] = (chkUndertaking1.Checked && chkUndertaking2.Checked) ? "1" : "0";
        return d;
    }

    // The saved row as key / value pairs.
    private Dictionary<string, string> RowValues(DataRow r)
    {
        Dictionary<string, string> d = new Dictionary<string, string>();
        foreach (KeyValuePair<string, WebControl> kv in AcceptanceMap())
            d[kv.Key] = Col(r, kv.Key);

        d["es_id_card_name"] = Col(r, "es_id_card_name");
        d["aes_id_card_name_number"] = Col(r, "aes_id_card_name_number");
        d["days"] = RowDays(r);

        bool accepted = false;
        if (r.Table.Columns.Contains("undertaking_accepted") && r["undertaking_accepted"] != DBNull.Value)
            accepted = Convert.ToBoolean(r["undertaking_accepted"]);
        d["undertaking_accepted"] = accepted ? "1" : "0";
        return d;
    }

    // True when the form on the screen is exactly the same as the saved row (= the ES did not edit anything).
    private bool FormMatchesRow(DataRow r)
    {
        Dictionary<string, string> form = FormValues();
        Dictionary<string, string> saved = RowValues(r);

        foreach (KeyValuePair<string, string> kv in form)
        {
            string other;
            if (!saved.TryGetValue(kv.Key, out other)) return false;
            if (!string.Equals(kv.Value, other, StringComparison.Ordinal)) return false;
        }
        return true;
    }

    // Day-wise capacity of the saved row, as "DAY 1:FN=..,AN=..;" (older rows only have the day1..day5 columns).
    private string RowDays(DataRow r)
    {
        string s = Col(r, "day_wise_capacity");
        if (s != "") return s;

        StringBuilder sb = new StringBuilder();
        for (int i = 1; i <= 5; i++)
        {
            string fn = Col(r, "day" + i + "_fn");
            string an = Col(r, "day" + i + "_an");
            if (fn == "" && an == "") continue;
            sb.Append("DAY ").Append(i).Append(":FN=").Append(fn).Append(",AN=").Append(an).Append(";");
        }
        return sb.ToString();
    }

    private List<DayRow> ParseDays(string text)
    {
        List<DayRow> list = new List<DayRow>();
        foreach (Match m in Regex.Matches(text ?? "", @"DAY\s*\d+\s*:\s*FN=([^,;]*),\s*AN=([^;]*);?"))
        {
            int no = list.Count + 1;
            list.Add(new DayRow { DayNo = no, Label = "DAY " + no, Fn = m.Groups[1].Value.Trim(), An = m.Groups[2].Value.Trim() });
        }
        return list;
    }

    private void SetDropDownByValue(DropDownList ddl, string value)
    {
        ListItem item = ddl.Items.FindByValue(value ?? "");
        if (item == null) return;
        ddl.ClearSelection();
        item.Selected = true;
    }

    private void SetDropDownByText(DropDownList ddl, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        foreach (ListItem item in ddl.Items)
        {
            if (!string.IsNullOrEmpty(item.Value) &&
                string.Equals(item.Text.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                ddl.ClearSelection();
                item.Selected = true;
                return;
            }
        }
    }

    // STATE first, then the DISTRICT list of that state, then the DISTRICT itself.
    private void ApplyGeo(DropDownList state, DropDownList district, string stateText, string districtText)
    {
        SetDropDownByText(state, stateText);
        BindDistricts(district, state.SelectedValue);
        SetDropDownByText(district, districtText);
    }

    // "AADHAAR - 123456789012"  ->  type box + number box
    private void SplitIdCard(string combined, TextBox typeBox, TextBox numberBox)
    {
        combined = (combined ?? "").Trim();
        int idx = combined.LastIndexOf(" - ", StringComparison.Ordinal);
        if (idx >= 0)
        {
            typeBox.Text = combined.Substring(0, idx).Trim();
            numberBox.Text = combined.Substring(idx + 3).Trim();
        }
        else
        {
            typeBox.Text = combined;
            numberBox.Text = "";
        }
    }

    // Fills the form with the last saved data.
    private void ApplyRowToForm(DataRow r)
    {
        foreach (KeyValuePair<string, WebControl> kv in AcceptanceMap())
        {
            if (Array.IndexOf(VenueDrivenKeys, kv.Key) >= 0) continue;   // these stay as read from the venue record

            TextBox tb = kv.Value as TextBox;
            if (tb != null)
            {
                tb.Text = Col(r, kv.Key);
                continue;
            }

            DropDownList ddl = (DropDownList)kv.Value;
            if (IsValueDropDown(ddl)) SetDropDownByValue(ddl, Col(r, kv.Key));
            // state / district drop downs are handled below with ApplyGeo
        }

        ApplyGeo(ddlCommState, ddlCommDistrict, Col(r, "comm_state"), Col(r, "comm_district"));
        ApplyGeo(ddlVenueState, ddlVenueDistrict, Col(r, "venue_state"), Col(r, "venue_district"));
        ApplyGeo(ddlDmState, ddlDmDistrict, Col(r, "dm_state"), Col(r, "dm_district"));
        ApplyGeo(ddlPoliceState, ddlPoliceDistrict, Col(r, "police_state"), Col(r, "police_district"));
        ApplyGeo(ddlTopState, ddlTopDistrict, Col(r, "top_state"), Col(r, "top_district"));

        SplitIdCard(Col(r, "es_id_card_name"), txtEsIdCardName, txtEsIdCardNumber);
        SplitIdCard(Col(r, "aes_id_card_name_number"), txtAesIdCardName, txtAesIdCardNumber);

        // Section 14 - days
        List<DayRow> saved = ParseDays(RowDays(r));
        if (saved.Count > 0)
        {
            if (DayCaseMode == 2)
            {
                // CASE 2: the day rows (with their dates) come from the date sheet; only the numbers are filled in.
                List<DayRow> current = ReadDaysFromGrid();
                if (current.Count > 0)
                {
                    for (int i = 0; i < current.Count && i < saved.Count; i++)
                    {
                        current[i].Fn = saved[i].Fn;
                        current[i].An = saved[i].An;
                    }
                    BindDays(current);
                }
            }
            else
            {
                BindDays(saved);
                pnlDayButtons.Visible = true;
            }
        }

        // Section 15 - undertaking
        bool accepted = false;
        if (r.Table.Columns.Contains("undertaking_accepted") && r["undertaking_accepted"] != DBNull.Value)
            accepted = Convert.ToBoolean(r["undertaking_accepted"]);
        chkUndertaking1.Checked = accepted;
        chkUndertaking2.Checked = accepted;
    }

    // Called on the first load of the page.
    private void LoadExistingAcceptance(int venueId)
    {
        DataRow r = GetLatestAcceptanceRow(venueId);
        if (r == null)
        {
            hdnHasExisting.Value = "0";   // first time: normal blank form, no popups
            return;
        }

        hdnHasExisting.Value = "1";
        ApplyRowToForm(r);

        // Text of the CASE 2 popup (shown by the browser as soon as the ES edits something).
        litEditInfo.Text = OpenedByHtml();
    }

    // "This page is opened by <name> with email <email> and mobile <mobile> on <date time>."
    private string OpenedByHtml()
    {
        string name = string.IsNullOrWhiteSpace(EsNameFromVenue) ? "-" : EsNameFromVenue;
        string email = string.IsNullOrWhiteSpace(txtTelEmail.Text) ? "-" : txtTelEmail.Text;
        string mobile = string.IsNullOrWhiteSpace(txtEsMobile.Text) ? "-" : txtEsMobile.Text;

        return "This page is opened by <b>" + HttpUtility.HtmlEncode(name) + "</b>" +
               " with email <b>" + HttpUtility.HtmlEncode(email) + "</b>" +
               " and mobile <b>" + HttpUtility.HtmlEncode(mobile) + "</b>" +
               " on <b>" + HttpUtility.HtmlEncode(OpenedOnText) + "</b>.";
    }

    // CASE 1 popup: nothing was edited -> show who opened the page, when the data was last entered, and a Submit button.
    private void ShowNoChangePopup(DataRow latest)
    {
        string lastEntered = "-";
        if (latest.Table.Columns.Contains("created_date") && latest["created_date"] != DBNull.Value)
            lastEntered = Convert.ToDateTime(latest["created_date"]).ToString(DtFormat);

        litNoChangeInfo.Text = OpenedByHtml() +
            "<br /><br />The last data was entered on <b>" + HttpUtility.HtmlEncode(lastEntered) + "</b>." +
            "<br /><br />You have not changed anything, so no new record will be created. " +
            "Click <b>Submit</b> to get the PDF of the last saved data.";

        ClientScript.RegisterStartupScript(GetType(), "esShowNoChange",
            "if (typeof esOpenModal === 'function') { esOpenModal('esModalNoChange'); }", true);
    }

    // Submit button of the CASE 1 popup: no insert, only the PDF of the last saved row.
    protected void btnShowPdf_Click(object sender, EventArgs e)
    {
        int venueId;
        if (!int.TryParse(hdnVenueId.Value, out venueId) || venueId <= 0) return;

        DataRow latest = GetLatestAcceptanceRow(venueId);
        if (latest == null)
        {
            ShowError("No saved data was found for this venue. Please fill the form and submit.");
            return;
        }

        int acceptanceId = Convert.ToInt32(latest["ID"]);

        ConsentUploadPanel.RecordSubmit(venueId, acceptanceId);

        string venueToken = EncryptDecrypt.EncryptString(venueId.ToString());
        Response.Redirect("~/HO/ConsentUpload.aspx?v=" + HttpUtility.UrlEncode(venueToken) +
                          "&id=" + acceptanceId + "&dl=1", false);
    }

    #endregion

    #region Helpers

    private string BuildCityCentreDisplay(string city, string cityName, string cityCode, string venueName, string venueCode)
    {
        string resolvedCity = !string.IsNullOrWhiteSpace(city) ? city : cityName;
        string resolvedCode = !string.IsNullOrWhiteSpace(venueCode) ? venueCode : cityCode;

        if (!string.IsNullOrWhiteSpace(resolvedCity) && !string.IsNullOrWhiteSpace(resolvedCode))
            return resolvedCity.Trim().ToUpperInvariant() + " - " + resolvedCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(venueName) && !string.IsNullOrWhiteSpace(resolvedCode))
            return venueName.Trim().ToUpperInvariant() + " - " + resolvedCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(resolvedCity))
            return resolvedCity.Trim().ToUpperInvariant();
        return resolvedCode.Trim().ToUpperInvariant();
    }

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
