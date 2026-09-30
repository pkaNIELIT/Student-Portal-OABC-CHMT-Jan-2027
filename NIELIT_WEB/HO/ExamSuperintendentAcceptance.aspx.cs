using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Drawing;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class ExamSuperintendentAcceptance : System.Web.UI.Page
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    protected void Page_Load(object sender, EventArgs e)
    {
        //if (Session["kxyz"] == null || Request.Cookies["kxyz"] == null ||
        //    Session["kxyz"].ToString() != Request.Cookies["kxyz"].Value)
        //{
        //    Response.Redirect("~/e_loginform.aspx", false);
        //    return;
        //}
    }

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        //if (!Page.IsValid) return;

        int newId = 0;

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_InsertExamSuperintendentAcceptance", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;

            // City & ES details
            cmd.Parameters.AddWithValue("@city_name_centre_code", txtCityNameCentreCode.Text.Trim());
            cmd.Parameters.AddWithValue("@es_name", txtEsName.Text.Trim());
            cmd.Parameters.AddWithValue("@es_designation", txtEsDesignation.Text.Trim());
            cmd.Parameters.AddWithValue("@es_id_card_name", EmptyToDbNull(txtEsIdCardName.Text));
            cmd.Parameters.AddWithValue("@es_mobile", EmptyToDbNull(txtEsMobile.Text));

            // Point 4-5 Communication Address
            cmd.Parameters.AddWithValue("@nielit_rc_name_comm", EmptyToDbNull(txtNielitRcNameComm.Text));
            cmd.Parameters.AddWithValue("@comm_address1", EmptyToDbNull(txtCommAddress1.Text));
            cmd.Parameters.AddWithValue("@comm_address2", EmptyToDbNull(txtCommAddress2.Text));
            cmd.Parameters.AddWithValue("@nielit_rc_name_comm_repeat", EmptyToDbNull(txtNielitRcNameCommRepeat.Text));
            cmd.Parameters.AddWithValue("@venue_status", EmptyToDbNull(ddlVenueStatus.SelectedValue));
            // If you add "IF OTHERS" textbox later, uncomment next line:
            // cmd.Parameters.AddWithValue("@venue_status_others_spec", EmptyToDbNull(txtVenueStatusOthers.Text));
            cmd.Parameters.AddWithValue("@comm_addr1_extra", EmptyToDbNull(txtCommAddr1Extra.Text));
            cmd.Parameters.AddWithValue("@comm_addr2_extra", EmptyToDbNull(txtCommAddr2Extra.Text));
            cmd.Parameters.AddWithValue("@comm_city", EmptyToDbNull(txtCommCity.Text));
            cmd.Parameters.AddWithValue("@comm_state", EmptyToDbNull(txtCommState.Text));
            cmd.Parameters.AddWithValue("@comm_pincode", EmptyToDbNull(txtCommPincode.Text));

            // Point 6 Venue Address
            cmd.Parameters.AddWithValue("@venue_org_name", EmptyToDbNull(txtVenueOrgName.Text));
            cmd.Parameters.AddWithValue("@venue_address1", EmptyToDbNull(txtVenueAddress1.Text));
            cmd.Parameters.AddWithValue("@venue_address2", EmptyToDbNull(txtVenueAddress2.Text));
            cmd.Parameters.AddWithValue("@venue_landmark", EmptyToDbNull(txtVenueLandmark.Text));
            cmd.Parameters.AddWithValue("@nielit_rc_name_venue", EmptyToDbNull(txtNielitRcNameVenue.Text));
            cmd.Parameters.AddWithValue("@venue_addr1_repeat", EmptyToDbNull(txtVenueAddr1Repeat.Text));
            cmd.Parameters.AddWithValue("@venue_addr2_repeat", EmptyToDbNull(txtVenueAddr2Repeat.Text));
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
            string createdByValue = "SYSTEM";
            if (Session["username"] != null)
                createdByValue = Session["username"].ToString();
            cmd.Parameters.AddWithValue("@created_by", createdByValue);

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

    // Custom validator for Undertaking checkboxes
    protected void cvUndertaking_ServerValidate(object source, ServerValidateEventArgs args)
    {
        args.IsValid = chkUndertaking1.Checked && chkUndertaking2.Checked;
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
}