using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Drawing;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web;

public partial class ExamSuperintendentAcceptance : System.Web.UI.Page
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    Int32 loginUserNo = 0;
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

            if (venueId <= 0)
            {
                Response.Redirect("~/HO/ExamCentreConsent.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            hdnVenueId.Value = venueId.ToString();

            // Final changes: city/centre, ES name, email and mobile are fetched directly from the saved venue record.
            // Query-string values remain only as a fallback for old links.
            LoadVenuePrefillData(venueId);

            txtEsName.ReadOnly = true;
            txtEsMobile.ReadOnly = true;
            txtTelEmail.ReadOnly = true;
        }

    }

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        //if (!Page.IsValid) return;
        string validationMessage = ValidateForm();

        if (!string.IsNullOrEmpty(validationMessage))
        {
            lblMessage.ForeColor = Color.Red;
            lblMessage.Text = validationMessage;
            return;
        }

        int newId = 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_InsertExamSuperintendentAcceptance", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@venue_id", Convert.ToInt32(hdnVenueId.Value));

            NormalizeFormValues();

            // City & ES details
            cmd.Parameters.AddWithValue("@city_name_centre_code", txtCityNameCentreCode.Text.Trim());
            cmd.Parameters.AddWithValue("@es_name", txtEsName.Text.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@es_designation", txtEsDesignation.Text.Trim());
            cmd.Parameters.AddWithValue("@es_id_card_name", EmptyToDbNull(CombineIdCardDetails(txtEsIdCardName.Text, txtEsIdCardNumber.Text)));
            cmd.Parameters.AddWithValue("@es_mobile", EmptyToDbNull(txtEsMobile.Text));

            // Point 4-5 Communication Address
            cmd.Parameters.AddWithValue("@nielit_rc_name_comm", EmptyToDbNull(txtNielitRcNameComm.Text));
            cmd.Parameters.AddWithValue("@comm_address1", EmptyToDbNull(txtCommAddress1.Text));
            cmd.Parameters.AddWithValue("@comm_address2", EmptyToDbNull(CombineAddressLines(txtCommAddress2.Text, txtCommAddress3.Text)));
            cmd.Parameters.AddWithValue("@nielit_rc_name_comm_repeat", EmptyToDbNull(txtNielitRcNameCommRepeat.Text));
            cmd.Parameters.AddWithValue("@venue_status", EmptyToDbNull(ddlVenueStatus.SelectedValue));
            // If you add "IF OTHERS" textbox later, uncomment next line:
            // cmd.Parameters.AddWithValue("@venue_status_others_spec", EmptyToDbNull(txtVenueStatusOthers.Text));
            cmd.Parameters.AddWithValue("@comm_addr1_extra", EmptyToDbNull(txtCommAddr1Extra.Text));
            cmd.Parameters.AddWithValue("@comm_addr2_extra", EmptyToDbNull(CombineAddressLines(txtCommAddr2Extra.Text, txtCommAddr3Extra.Text)));
            cmd.Parameters.AddWithValue("@comm_city", EmptyToDbNull(txtCommCity.Text));
            cmd.Parameters.AddWithValue("@comm_state", EmptyToDbNull(txtCommState.Text));
            cmd.Parameters.AddWithValue("@comm_pincode", EmptyToDbNull(txtCommPincode.Text));

            // Point 6 Venue Address
            cmd.Parameters.AddWithValue("@venue_org_name", EmptyToDbNull(txtVenueOrgName.Text));
            cmd.Parameters.AddWithValue("@venue_address1", EmptyToDbNull(txtVenueAddress1.Text));
            cmd.Parameters.AddWithValue("@venue_address2", EmptyToDbNull(CombineAddressLines(txtVenueAddress2.Text, txtVenueAddress3.Text)));
            cmd.Parameters.AddWithValue("@venue_landmark", EmptyToDbNull(txtVenueLandmark.Text));
            cmd.Parameters.AddWithValue("@nielit_rc_name_venue", EmptyToDbNull(txtNielitRcNameVenue.Text));
            cmd.Parameters.AddWithValue("@venue_addr1_repeat", EmptyToDbNull(txtVenueAddr1Repeat.Text));
            cmd.Parameters.AddWithValue("@venue_addr2_repeat", EmptyToDbNull(CombineAddressLines(txtVenueAddr2Repeat.Text, txtVenueAddr3Repeat.Text)));
            cmd.Parameters.AddWithValue("@venue_city", EmptyToDbNull(txtVenueCity.Text));
            cmd.Parameters.AddWithValue("@venue_state", EmptyToDbNull(txtVenueState.Text));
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
            cmd.Parameters.AddWithValue("@dm_state", EmptyToDbNull(txtDmState.Text));
            cmd.Parameters.AddWithValue("@dm_pincode", EmptyToDbNull(txtDmPincode.Text));

            // Point 9 Police Station
            cmd.Parameters.AddWithValue("@police_address", EmptyToDbNull(txtPoliceAddress.Text));
            cmd.Parameters.AddWithValue("@police_city", EmptyToDbNull(txtPoliceCity.Text));
            cmd.Parameters.AddWithValue("@police_state", EmptyToDbNull(txtPoliceState.Text));
            cmd.Parameters.AddWithValue("@police_pincode", EmptyToDbNull(txtPolicePincode.Text));
            cmd.Parameters.AddWithValue("@police_contact", EmptyToDbNull(txtPoliceContact.Text));
            cmd.Parameters.AddWithValue("@police_email", EmptyToDbNull(txtPoliceEmail.Text));

            // Point 10 Post Office
            cmd.Parameters.AddWithValue("@post_office_booking", EmptyToDbNull(txtPostOfficeBooking.Text));

            // Landline & Address
            cmd.Parameters.AddWithValue("@landline_no", EmptyToDbNull(txtLandlineNo.Text));
            cmd.Parameters.AddWithValue("@top_address", EmptyToDbNull(txtTopAddress.Text));
            cmd.Parameters.AddWithValue("@top_city", EmptyToDbNull(txtTopCity.Text));
            cmd.Parameters.AddWithValue("@top_state", EmptyToDbNull(txtTopState.Text));
            cmd.Parameters.AddWithValue("@top_pincode", EmptyToDbNull(txtTopPincode.Text));

            // Point 12 Bank Details
            cmd.Parameters.AddWithValue("@bank_ac_holder_name", txtBankAcHolderName.Text.Trim());
            cmd.Parameters.AddWithValue("@bank_pan_number", EmptyToDbNull(txtBankPanNumber.Text.ToUpper()));
            cmd.Parameters.AddWithValue("@bank_account_type", EmptyToDbNull(ddlAccountType.SelectedValue));
            cmd.Parameters.AddWithValue("@bank_account_number", txtBankAccountNumber.Text.Trim());
            cmd.Parameters.AddWithValue("@bank_name", EmptyToDbNull(txtBankName.Text));
            cmd.Parameters.AddWithValue("@bank_branch_name", EmptyToDbNull(txtBankBranchName.Text));
            cmd.Parameters.AddWithValue("@bank_ifsc_code", txtBankIfscCode.Text.Trim().ToUpper());

            // Point 13 AES
            cmd.Parameters.AddWithValue("@aes_name", EmptyToDbNull(txtAesName.Text));
            cmd.Parameters.AddWithValue("@aes_designation", EmptyToDbNull(txtAesDesignation.Text));
            cmd.Parameters.AddWithValue("@aes_mobile", EmptyToDbNull(txtAesMobile.Text));
            cmd.Parameters.AddWithValue("@aes_email", EmptyToDbNull(txtAesEmail.Text));
            cmd.Parameters.AddWithValue("@aes_id_card_name_number", EmptyToDbNull(txtAesIdCardNameNumber.Text));

            // Point 14 Day-wise capacity
            cmd.Parameters.AddWithValue("@day1_fn", IntOrDbNull(txtDay1Fn.Text));
            cmd.Parameters.AddWithValue("@day1_an", IntOrDbNull(txtDay1An.Text));
            cmd.Parameters.AddWithValue("@day2_fn", IntOrDbNull(txtDay2Fn.Text));
            cmd.Parameters.AddWithValue("@day2_an", IntOrDbNull(txtDay2An.Text));
            cmd.Parameters.AddWithValue("@day3_fn", IntOrDbNull(txtDay3Fn.Text));
            cmd.Parameters.AddWithValue("@day3_an", IntOrDbNull(txtDay3An.Text));
            cmd.Parameters.AddWithValue("@day4_fn", IntOrDbNull(txtDay4Fn.Text));
            cmd.Parameters.AddWithValue("@day4_an", IntOrDbNull(txtDay4An.Text));
            cmd.Parameters.AddWithValue("@day5_fn", IntOrDbNull(txtDay5Fn.Text));
            cmd.Parameters.AddWithValue("@day5_an", IntOrDbNull(txtDay5An.Text));

            // Point 15 Undertaking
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

        if (newId > 0)
        {
            Response.Redirect("~/HO/ExamSuperintendentAcceptance_Pdf.aspx?id=" + newId, false);
        }
        else
        {
            lblMessage.ForeColor = Color.Red;
            lblMessage.Text = "Something went wrong while saving. Please try again.";
        }

    }

    protected void btnClear_Click(object sender, EventArgs e)
    {
        Response.Redirect(Request.Url.ToString(), false);
    }

    private void LoadVenuePrefillData(int venueId)
    {
        string fallbackName = Request.QueryString["name"] ?? "";
        string fallbackEmail = Request.QueryString["email"] ?? "";
        string fallbackMobile = Request.QueryString["mobile"] ?? "";

        txtEsName.Text = fallbackName.ToUpperInvariant();
        txtTelEmail.Text = fallbackEmail;
        txtEsMobile.Text = DigitsOnly(fallbackMobile, 10);

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT v.es_name, v.es_mail, v.es_phone, v.venue_name, v.venue_code, v.City,
                     ec.Code AS city_code, ec.Name AS city_name
              FROM Exam_Venues v
              LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID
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

                if (!string.IsNullOrWhiteSpace(esName)) txtEsName.Text = esName.ToUpperInvariant();
                if (!string.IsNullOrWhiteSpace(esMail)) txtTelEmail.Text = esMail;
                if (!string.IsNullOrWhiteSpace(esPhone)) txtEsMobile.Text = DigitsOnly(esPhone, 10);

                // Final changes: City Name & Centre Code comes from RC dashboard venue data.
                txtCityNameCentreCode.Text = BuildCityCentreDisplay(city, cityName, cityCode, venueName, venueCode);
            }
        }
    }


    private string ValidateForm()
    {
        NormalizeFormValues();

        // Final changes: ES name is uppercase letters/spaces only. Digits and special characters are rejected server-side too.
        if (!IsUpperLettersAndSpaces(txtEsName.Text))
            return "ES Name must contain capital letters only. Digits and special characters are not allowed.";

        if (!IsValidAlphaNumericMax(txtEsIdCardNumber.Text, 30))
            return "ES ID Card Number must contain only letters and digits.";

        // 1. Mobile numbers - exactly 10 digits
        if (!IsValidDigits(txtEsMobile.Text, 10))
            return "ES Mobile Number must be exactly 10 digits.";

        if (!IsValidDigits(txtTelMobile.Text, 10))
            return "Mobile Number must be exactly 10 digits.";

        if (!IsValidDigits(txtTelAltMobile.Text, 10))
            return "Alternate Mobile Number must be exactly 10 digits.";

        if (!IsValidDigits(txtAesMobile.Text, 10))
            return "AES Mobile Number must be exactly 10 digits.";

        // 2. State - maximum 30 characters
        if (txtCommState.Text.Trim().Length > 30)
            return "Communication State cannot exceed 30 characters.";

        if (txtVenueState.Text.Trim().Length > 30)
            return "Venue State cannot exceed 30 characters.";

        if (txtDmState.Text.Trim().Length > 30)
            return "District Magistrate State cannot exceed 30 characters.";

        if (txtPoliceState.Text.Trim().Length > 30)
            return "Police Station State cannot exceed 30 characters.";

        if (txtTopState.Text.Trim().Length > 30)
            return "State cannot exceed 30 characters.";

        // 3. Pincode - maximum 6 digits
        if (!IsValidDigitsMax(txtCommPincode.Text, 6))
            return "Communication Pincode must contain digits only and cannot exceed 6 digits.";

        if (!IsValidDigitsMax(txtVenuePincode.Text, 6))
            return "Venue Pincode must contain digits only and cannot exceed 6 digits.";

        if (!IsValidDigitsMax(txtDmPincode.Text, 6))
            return "District Magistrate Pincode must contain digits only and cannot exceed 6 digits.";

        if (!IsValidDigitsMax(txtPolicePincode.Text, 6))
            return "Police Station Pincode must contain digits only and cannot exceed 6 digits.";

        if (!IsValidDigitsMax(txtTopPincode.Text, 6))
            return "Pincode must contain digits only and cannot exceed 6 digits.";

        // 4. Telephone - maximum 10 digits
        if (!IsValidDigitsMax(txtTelOffice.Text, 10))
            return "Office Telephone cannot exceed 10 digits.";

        if (!IsValidDigitsMax(txtLandlineNo.Text, 10))
            return "Landline Number cannot exceed 10 digits.";

        if (!IsValidDigitsMax(txtPoliceContact.Text, 10))
            return "Police Contact Number cannot exceed 10 digits.";


        // 5. PAN Card - maximum 10 characters (letters + digits only)
        if (!IsValidAlphaNumericMax(txtBankPanNumber.Text, 10))
            return "PAN Card must contain only letters and digits and cannot exceed 10 characters.";

        // 6. Account Number - maximum 30 characters
        if (txtBankAccountNumber.Text.Trim().Length > 30)
            return "Account Number cannot exceed 30 characters.";

        // 7. IFSC Code - maximum 11 characters (letters + digits only)
        if (!IsValidAlphaNumericMax(txtBankIfscCode.Text, 11))
            return "IFSC Code must contain only letters and digits and cannot exceed 11 characters.";


        // 8. Email - must contain @ in the middle
        if (!IsValidEmail(txtTelEmail.Text))
            return "Telephone Email must contain @ in the middle.";

        if (!IsValidEmail(txtTelAltEmail.Text))
            return "Alternate Email must contain @ in the middle.";

        if (!IsValidEmail(txtPoliceEmail.Text))
            return "Police Station Email must contain @ in the middle.";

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
        // Final changes: server-side cleanup mirrors the browser restrictions so pasted values are also controlled.
        txtEsName.Text = KeepUpperLettersAndSpaces(txtEsName.Text);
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
        txtPoliceContact.Text = DigitsOnly(txtPoliceContact.Text, 10);
        txtBankPanNumber.Text = AlphaNumericOnly(txtBankPanNumber.Text, 10);
        txtBankIfscCode.Text = AlphaNumericOnly(txtBankIfscCode.Text, 11);
        txtEsIdCardNumber.Text = AlphaNumericOnly(txtEsIdCardNumber.Text, 30);
    }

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

    private string CombineAddressLines(string line2, string line3)
    {
        line2 = (line2 ?? "").Trim();
        line3 = (line3 ?? "").Trim();
        if (line2 == "") return line3;
        if (line3 == "") return line2;
        return line2 + Environment.NewLine + line3;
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

    private string KeepUpperLettersAndSpaces(string value)
    {
        string result = "";
        bool lastWasSpace = false;
        foreach (char c in (value ?? ""))
        {
            if (char.IsLetter(c))
            {
                result += char.ToUpperInvariant(c);
                lastWasSpace = false;
            }
            else if (char.IsWhiteSpace(c) && !lastWasSpace)
            {
                result += " ";  
                lastWasSpace = true;
            }
        }
        return result.Trim();
    }

    private bool IsUpperLettersAndSpaces(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        foreach (char c in value.Trim())
        {
            if (c != ' ' && (!char.IsLetter(c) || char.ToUpperInvariant(c) != c))
                return false;
        }
        return true;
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

    protected void txtTelEmail_TextChanged(object sender, EventArgs e)
    {

    }

    protected void txtCityNameCentreCode_TextChanged(object sender, EventArgs e)
    {

    }
}