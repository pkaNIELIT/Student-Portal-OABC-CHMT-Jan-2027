<%@ Page Language="C#" MasterPageFile="~/Master<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true" EnableTheming="false"
    CodeFile="ExamSuperintendentAcceptance.aspx.cs" Inherits="ExamSuperintendentAcceptance" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        .form-section-header {
            background-color: #003366;
            color: #ffffff;
            font-weight: bold;
            padding: 8px 12px;
            margin-top: 18px;
            margin-bottom: 10px;
            font-size: 14px;
        }
        .form-table {
            width: 100%;
            border-collapse: collapse;
            margin-bottom: 10px;
        }
        .form-table td {
            border: 1px solid #999;
            padding: 6px 8px;
            vertical-align: top;
            margin-left: 40px;
        }
        .field-label {
            font-weight: bold;
            width: 30%;
            background-color: #f2f2f2;
        }
        .form-table input[type="text"],
        .form-table input[type="email"],
        .form-table select,
        .form-table textarea {
            width: 98%;
            padding: 4px;
            border: 1px solid #ccc;
            box-sizing: border-box;
        }
        .day-table th,
        .day-table td {
            border: 1px solid #999;
            padding: 6px;
            text-align: center;
        }
        .day-table input[type="text"] {
            width: 60px;
            text-align: center;
        }
        .btn-submit {
            background-color: #003366;
            color: #fff;
            padding: 10px 30px;
            border: none;
            font-weight: bold;
            cursor: pointer;
            margin-top: 15px;
        }
        .btn-submit:hover {
            background-color: #00509e;
        }
        .required {
            color: red;
        }
        .address-line {
            margin-top: 4px;
        }
        .auto-style1 {
            font-weight: bold;
            width: 30%;
            background-color: #f2f2f2;
            height: 58px;
        }
        .auto-style2 {
            height: 58px;
        }
        .field-icon {
            background-repeat: no-repeat;
            background-position: 8px center;
            background-size: 18px 18px !important;
            padding-left: 32px !important;
        }
        .field-icon.has-value {
            background-image: none !important;
        }
        .icon-id-card {
            background-image: url("../images/id-card.png");
        }
        .icon-id-number {
            background-image: url("../images/id-number.png");
        }
        .icon-phone {
            background-image: url("../images/phone.png");
        }
        .icon-landline {
            background-image: url("../images/landline.png");
        }
        .icon-city {
            background-image: url("../images/city.png");
        }
        .icon-state {
            background-image: url("../images/state.png");
        }
        .icon-pincode {
            background-image: url("../images/pincode.png");
        }
        .icon-email {
            background-image: url("../images/email.png");
        }
        /* Hardened icon rules: higher specificity + !important so master-page CSS cannot override them */
        .form-table input.field-icon {
            background-repeat: no-repeat !important;
            background-position: 8px center !important;
            background-size: 18px 18px !important;
            padding-left: 32px !important;
        }
        .form-table input.field-icon.has-value { background-image: none !important; padding-left: 4px !important; }
        .form-table input.icon-id-card:not(.has-value)  { background-image: url("../images/id-card.png") !important; }
        .form-table input.icon-id-number:not(.has-value){ background-image: url("../images/id-number.png") !important; }
        .form-table input.icon-phone:not(.has-value)    { background-image: url("../images/phone.png") !important; }
        .form-table input.icon-landline:not(.has-value) { background-image: url("../images/landline.png") !important; }
        .form-table input.icon-city:not(.has-value)     { background-image: url("../images/city.png") !important; }
        .form-table input.icon-state:not(.has-value)    { background-image: url("../images/state.png") !important; }
        .form-table input.icon-pincode:not(.has-value)  { background-image: url("../images/pincode.png") !important; }
        .form-table input.icon-email:not(.has-value)    { background-image: url("../images/email.png") !important; }
    </style>
    <script type="text/javascript">
        // Final changes: client-side helpers keep ES name uppercase letters only, numeric fields digits only,
        // and alphanumeric fields free from special characters while placeholders/icons remain visible only when empty.
        //
        function keepDigitsOnly(input, maxLength) {
            input.value = input.value.replace(/\D/g, '').substring(0, maxLength);
            updateFieldSymbol(input);
        }
        function keepAlphaNumeric(input, maxLength) {
            input.value = input.value.replace(/[^a-zA-Z0-9]/g, '').substring(0, maxLength).toUpperCase();
            updateFieldSymbol(input);
        }
        function keepUpperLettersOnly(input) {
            input.value = input.value.replace(/[^a-zA-Z ]/g, '').replace(/\s{2,}/g, ' ').toUpperCase();
        }
        function updateFieldSymbol(input) {
            if (!input) return;
            if (input.value && input.value.length > 0) input.className += input.className.indexOf('has-value') === -1 ? ' has-value' : '';
            else input.className = input.className.replace(/\s*has-value/g, '');
        }
        window.onload = function () {
            var fields = document.querySelectorAll('.field-icon');
            for (var i = 0; i < fields.length; i++) {
                updateFieldSymbol(fields[i]);
                fields[i].oninput = function () { updateFieldSymbol(this); };
                fields[i].onblur = function () { updateFieldSymbol(this); };
            }
        };
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Annexure 13 &mdash; Acceptance by Examination Superintendent (ES)


</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <h2 style="text-align: center;">ANNEXURE 13 &ndash; PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)</h2>
    <h4 style="text-align: center;">NIELIT O/A (IT) LEVEL &amp; CHMT - O LEVEL EXAMINATION</h4>

    <asp:Label ID="lblMessage" runat="server" Font-Bold="true" ForeColor="Green"></asp:Label>
    <asp:HiddenField ID="hdnVenueId" runat="server" />
    <div class="form-section-header">CITY NAME &amp; CENTRE CODE</div>
    <table class="form-table">
        <tr>
            <td class="field-label">CITY NAME &amp; CENTRE CODE <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCityNameCentreCode" runat="server" MaxLength="50" ReadOnly="true" CssClass="field-icon icon-city"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCityCentre" runat="server" ControlToValidate="txtCityNameCentreCode"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
    </table>
    
    <div class="form-section-header">1 TO 3. EXAMINATION SUPERINTENDENT (ES) DETAILS</div>
    <table class="form-table">
        <tr>
            <td class="field-label">1. NAME OF THE EXAMINATION SUPERINTENDENT (IN CAPITAL LETTERS) <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtEsName" runat="server" MaxLength="150" style="text-transform: uppercase;"
                    onkeyup="keepUpperLettersOnly(this);" onchange="keepUpperLettersOnly(this);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsName" runat="server" ControlToValidate="txtEsName"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="auto-style1">2. DESIGNATION <span class="required">*</span></td>
            <td class="auto-style2">
                <asp:TextBox ID="txtEsDesignation" runat="server" MaxLength="150"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsDesig" runat="server" ControlToValidate="txtEsDesignation"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">3. NAME OF IDENTITY CARD AND MOBILE NUMBER OF ES</td>
            <td>
                <asp:TextBox ID="txtEsIdCardName" runat="server" MaxLength="50" placeholder="Type of ID Card like Aadhaar, PAN, etc."
                    CssClass="field-icon icon-id-card"></asp:TextBox>
                <asp:TextBox ID="txtEsIdCardNumber" runat="server" MaxLength="30" placeholder="ID Card Number"
                    CssClass="address-line field-icon icon-id-number" onkeyup="keepAlphaNumeric(this, 30);" onchange="keepAlphaNumeric(this, 30);"></asp:TextBox>
                <asp:TextBox ID="txtEsMobile" runat="server" MaxLength="10" placeholder="10-digit Mobile Number"
                    CssClass="address-line field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revEsMobile" runat="server" ControlToValidate="txtEsMobile"
                    ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">4 AND 5. NIELIT REGIONAL CENTRE / COMMUNICATION ADDRESS</div>
<table class="form-table">
    <tr>
        <td class="field-label">4. NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE</td>
        <td>
            <asp:TextBox ID="txtNielitRcNameComm" runat="server" MaxLength="250"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">5. ADDRESS FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (COMPLETE ADDRESS)</td>
        <td>
            <asp:TextBox ID="txtCommAddress1" runat="server" MaxLength="300" placeholder="Address Line 1"
                TextMode="MultiLine" Rows="3"></asp:TextBox>
            <asp:TextBox ID="txtCommAddress2" runat="server" MaxLength="300" placeholder="Address Line 2"
                TextMode="MultiLine" Rows="3" CssClass="address-line"></asp:TextBox>
            <asp:TextBox ID="txtCommAddress3" runat="server" MaxLength="300" placeholder="Address Line 3"
                TextMode="MultiLine" Rows="3" CssClass="address-line"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE</td>
        <td>
            <asp:TextBox ID="txtNielitRcNameCommRepeat" runat="server" MaxLength="250"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">STATUS OF VENUE <span class="required">*</span></td>
        <td>
            <asp:DropDownList ID="ddlVenueStatus" runat="server">
                <asp:ListItem Text="-- Select --" Value=""></asp:ListItem>
                <asp:ListItem Text="Govt." Value="Govt."></asp:ListItem>
                <asp:ListItem Text="Semi-Govt." Value="Semi-Govt."></asp:ListItem>
                <asp:ListItem Text="Aided" Value="Aided"></asp:ListItem>
                <asp:ListItem Text="Autonomous Body" Value="Autonomous Body"></asp:ListItem>
                <asp:ListItem Text="Private" Value="Private"></asp:ListItem>
                <asp:ListItem Text="Others" Value="Others"></asp:ListItem>
            </asp:DropDownList>
            <asp:RequiredFieldValidator ID="rfvVenueStatus" runat="server" ControlToValidate="ddlVenueStatus"
                ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
        </td>
    </tr>
    <tr>
        <td class="field-label">ADDRESS1</td>
        <td>
            <asp:TextBox ID="txtCommAddr1Extra" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" placeholder="Address Line 1"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">ADDRESS2</td>
        <td>
            <asp:TextBox ID="txtCommAddr2Extra" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" placeholder="Address Line 2"></asp:TextBox>
            <asp:TextBox ID="txtCommAddr3Extra" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" placeholder="Address Line 3"
                CssClass="address-line"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">CITY | STATE | PINCODE</td>
        <td>
            <asp:TextBox ID="txtCommCity" runat="server" MaxLength="100" placeholder="City" CssClass="field-icon icon-city"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtCommState" runat="server" MaxLength="30" placeholder="State" CssClass="field-icon icon-state"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtCommPincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="field-icon icon-pincode"
                style="width: 31%; display: inline-block;" onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
        </td>
    </tr>
</table>

    <div class="form-section-header">6. COMPLETE ADDRESS OF VENUE WHERE THE EXAMINATION WOULD BE HELD</div>
<table class="form-table">
    <tr>
        <td class="field-label">COMPLETE ADDRESS OF VENUE (WITH ORGANIZATION NAME), WHERE THE EXAMINATION WOULD BE HELD ALONG WITH A PERMANENT LAND MARK (IF ANY)</td>
        <td>
            <asp:TextBox ID="txtVenueOrgName" runat="server" MaxLength="250" placeholder="Organization Name"></asp:TextBox>
            <asp:TextBox ID="txtVenueAddress1" runat="server" MaxLength="300" placeholder="Address Line 1"
                TextMode="MultiLine" Rows="3" style="margin-top: 4px;"></asp:TextBox>
            <asp:TextBox ID="txtVenueAddress2" runat="server" MaxLength="300" placeholder="Address Line 2"
                TextMode="MultiLine" Rows="3" CssClass="address-line"></asp:TextBox>
            <asp:TextBox ID="txtVenueAddress3" runat="server" MaxLength="300" placeholder="Address Line 3"
                TextMode="MultiLine" Rows="3" CssClass="address-line"></asp:TextBox>
            <asp:TextBox ID="txtVenueLandmark" runat="server" MaxLength="200" placeholder="Landmark (if any)"
                style="margin-top: 4px;"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE</td>
        <td>
            <asp:TextBox ID="txtNielitRcNameVenue" runat="server" MaxLength="250"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">ADDRESS1</td>
        <td>
            <asp:TextBox ID="txtVenueAddr1Repeat" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" placeholder="Address Line 1"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">ADDRESS2</td>
        <td>
            <asp:TextBox ID="txtVenueAddr2Repeat" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" placeholder="Address Line 2"></asp:TextBox>
            <asp:TextBox ID="txtVenueAddr3Repeat" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" placeholder="Address Line 3"
                CssClass="address-line"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">CITY | STATE | PINCODE</td>
        <td>
            <asp:TextBox ID="txtVenueCity" runat="server" MaxLength="100" placeholder="City" CssClass="field-icon icon-city"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtVenueState" runat="server" MaxLength="30" placeholder="State" CssClass="field-icon icon-state"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtVenuePincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="field-icon icon-pincode"
                style="width: 31%; display: inline-block;" onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
        </td>
    </tr>
</table>

    <div class="form-section-header">7. TELEPHONE NUMBERS (WITH STD CODE)</div>
    <table class="form-table">
        <tr>
            <td class="field-label">OFFICE</td>
            <td>
                <asp:TextBox ID="txtTelOffice" runat="server" MaxLength="10" placeholder="Telephone Number" CssClass="field-icon icon-landline"
                    onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">MOBILE</td>
            <td>
                <asp:TextBox ID="txtTelMobile" runat="server" MaxLength="10" placeholder="10-digit Mobile Number" CssClass="field-icon icon-phone"
                    onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">ALTERNATE MOBILE  </td>
            <td>
                <asp:TextBox ID="txtTelAltMobile" runat="server" MaxLength="10" placeholder="10-digit Alternate Mobile" CssClass="field-icon icon-phone"
                    onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">EMAIL</td>
            <td>
                <asp:TextBox ID="txtTelEmail" runat="server" MaxLength="150" TextMode="Email" placeholder="Email Address" CssClass="field-icon icon-email" OnTextChanged="txtTelEmail_TextChanged"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revTelEmail" runat="server" ControlToValidate="txtTelEmail"
                    ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="Enter valid email" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">ALTERNATE EMAIL</td>
            <td>
                <asp:TextBox ID="txtTelAltEmail" runat="server" MaxLength="150" TextMode="Email" placeholder="Alternate Email Address" CssClass="field-icon icon-email"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS</div>
<table class="form-table">
    <tr>
        <td class="field-label">ADDRESS</td>
        <td>
            <asp:TextBox ID="txtDmOfficeAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">CITY | STATE | PINCODE</td>
        <td>
            <asp:TextBox ID="txtDmCity" runat="server" MaxLength="100" placeholder="City" CssClass="field-icon icon-city"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtDmState" runat="server" MaxLength="30" placeholder="State" CssClass="field-icon icon-state"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtDmPincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="field-icon icon-pincode"
                style="width: 31%; display: inline-block;" onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">CONTACT NUMBER</td>
        <td>
            <asp:TextBox ID="txtDmContact" runat="server" MaxLength="10" placeholder="Contact Number" CssClass="field-icon icon-phone"
                onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">EMAIL ID</td>
        <td>
            <asp:TextBox ID="txtDmEmail" runat="server" MaxLength="150" TextMode="Email" placeholder="Email Address" CssClass="field-icon icon-email"></asp:TextBox>
        </td>
    </tr>
</table>

    <div class="form-section-header">9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS</div>
<table class="form-table">
    <tr>
        <td class="field-label">ADDRESS</td>
        <td>
            <asp:TextBox ID="txtPoliceAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">CITY | STATE | PINCODE</td>
        <td>
            <asp:TextBox ID="txtPoliceCity" runat="server" MaxLength="100" placeholder="City" CssClass="field-icon icon-city"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtPoliceState" runat="server" MaxLength="30" placeholder="State" CssClass="field-icon icon-state"
                style="width: 31%; display: inline-block;"></asp:TextBox>
            <asp:TextBox ID="txtPolicePincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="field-icon icon-pincode"
                style="width: 31%; display: inline-block;" onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">CONTACT NUMBER</td>
        <td>
            <asp:TextBox ID="txtPoliceContact" runat="server" MaxLength="10" placeholder="Contact Number" CssClass="field-icon icon-phone"
                onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
        </td>
    </tr>
    <tr>
        <td class="field-label">EMAIL ID</td>
        <td>
            <asp:TextBox ID="txtPoliceEmail" runat="server" MaxLength="150" TextMode="Email" placeholder="Email Address" CssClass="field-icon icon-email"></asp:TextBox>
        </td>
    </tr>
</table>

<div class="form-section-header">10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS</div>
<table class="form-table">
    <tr>
        <td class="field-label">BOOKING OFFICE</td>
        <td>
            <asp:TextBox ID="txtPostOfficeBooking" runat="server" MaxLength="300"></asp:TextBox>
        </td>
    </tr>
    <tr>
    <td class="field-label">TELEPHONE NO. (LANDLINE)</td>
    <td>
        <asp:TextBox ID="txtLandlineNo" runat="server" MaxLength="10" placeholder="Telephone Number" CssClass="field-icon icon-landline"
            onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
    </td>
</tr>
<tr>
    <td class="field-label">ADDRESS</td>
    <td>
        <asp:TextBox ID="txtTopAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2"></asp:TextBox>
    </td>
</tr>
<tr>
    <td class="field-label">CITY | STATE | PINCODE</td>
    <td>
        <asp:TextBox ID="txtTopCity" runat="server" MaxLength="100" placeholder="City" CssClass="field-icon icon-city"
            style="width: 31%; display: inline-block;"></asp:TextBox>
        <asp:TextBox ID="txtTopState" runat="server" MaxLength="30" placeholder="State" CssClass="field-icon icon-state"
            style="width: 31%; display: inline-block;"></asp:TextBox>
        <asp:TextBox ID="txtTopPincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="field-icon icon-pincode"
            style="width: 31%; display: inline-block;" onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
    </td>
</tr>
<tr>
    <td class="field-label">MOBILE / CONTACT NUMBER</td>
    <td>
        <asp:TextBox ID="txtTopMobile" runat="server" MaxLength="10" placeholder="Contact Number" CssClass="field-icon icon-phone"
            onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
    </td>
</tr>
<tr>
    <td class="field-label">EMAIL ID</td>
    <td>
        <asp:TextBox ID="txtTopEmail" runat="server" MaxLength="150" TextMode="Email" placeholder="Email Address" CssClass="field-icon icon-email"></asp:TextBox>
    </td>
</tr>
</table>


<div class="form-section-header">11. NOTE</div>
<table class="form-table">
    <tr>
        <td style="padding: 12px; line-height: 1.7; background-color: #fffde7; text-transform: uppercase;">
            IN CASE WHERE THE EXAMINATION SUPERINTENDENT <b>DOES NOT BELONG TO THE SAME ORGANIZATION / INSTITUTE,</b> 
            WHERE EXAMINATION ARE TO BE CONDUCTED, THEN A PERMISSION LETTER OR A NO OBJECTION CERTIFICATE (NOC) 
            MUST BE OBTAINED FROM THE COMPETENT AUTHORITY OF THE ORGANIZATION / INSTITUTE WHERE EXAMINATION 
            WILL BE SCHEDULED.<br /><br />
            IN THAT CASE, ADVANCE AMOUNT AND FINAL SETTLEMENT SHALL BE DONE WITH BANK DETAILS OF EXAM. <br /><br />
            SUPERINTENDENT WHOSE BANK DETAILS ARE TO BE MENTIONED BELOW AT POINT 11. <br /><br />HOWEVER PAYMENT IN 
            RESPECT OF CENTRE CHARGES WILL BE SETTLED IN FAVOR OF EXAM. <br /><br />CENTRE ACCOUNT ONLY AND THEREFORE 
            BANK DETAILS OF EXAM. <br /><br />CENTRE IS TO BE FURNISHED IN CLAIM FORM WHILE SUBMITTING THE FINAL CLAIM 
            AFTER CONDUCT OF THE EXAMINATION.
        </td>
    </tr>
</table>

    <div class="form-section-header">12. PROVIDE COMPLETE DETAILS FOR ELECTRONIC TRANSFER OF FUND (CORE BANKING SYSTEM) ALONG WITH A COPY OF CANCELLED CHEQUE OR COPY OF PASSBOOK OF EXAMINATION SUPERINTENDENT (ES).</div>
    <table class="form-table">
        <tr>
            <td class="field-label">(I) NAME OF A/C HOLDER<span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAcHolderName" runat="server" MaxLength="200"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankAcHolder" runat="server" ControlToValidate="txtBankAcHolderName"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(II) PAN CARD NUMBER</td>
            <td>
                <asp:TextBox ID="txtBankPanNumber" runat="server" MaxLength="10" style="text-transform: uppercase;"
                    onkeyup="keepAlphaNumeric(this, 10);" onchange="keepAlphaNumeric(this, 10);"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revPan" runat="server" ControlToValidate="txtBankPanNumber"
                    ValidationExpression="^[A-Z]{5}[0-9]{4}[A-Z]{1}$"
                    ErrorMessage="Enter valid PAN (e.g. AAAAA0000A)" ForeColor="Red" Display="Dynamic"
                    ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(II) ACCOUNT TYPE (SB/CURRENT)</td>
            <td>
                <asp:DropDownList ID="ddlAccountType" runat="server">
                    <asp:ListItem Text="-- Select --" Value=""></asp:ListItem>
                    <asp:ListItem Text="SB" Value="SB"></asp:ListItem>
                    <asp:ListItem Text="CURRENT" Value="CURRENT"></asp:ListItem>
                </asp:DropDownList>
            </td>
        </tr>
        <tr>
            <td class="field-label">(III) ACCOUNT NUMBER <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAccountNumber" runat="server" MaxLength="30"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAccNo" runat="server" ControlToValidate="txtBankAccountNumber"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(IV) NAME OF THE BANK</td>
            <td>
                <asp:TextBox ID="txtBankName" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">(V) BRANCH NAME</td>
            <td>
                <asp:TextBox ID="txtBankBranchName" runat="server" MaxLength="200"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">(VI) IFSC CODE <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankIfscCode" runat="server" MaxLength="11" style="text-transform: uppercase;"
                    onkeyup="keepAlphaNumeric(this, 11);" onchange="keepAlphaNumeric(this, 11);"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revIfsc" runat="server" ControlToValidate="txtBankIfscCode"
                    ValidationExpression="^[A-Z]{4}0[A-Z0-9]{6}$" ErrorMessage="Enter valid IFSC" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">13. NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT.</div>
    <table class="form-table">
        <tr>
            <td class="field-label">NAME</td>
            <td>
                <asp:TextBox ID="txtAesName" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">DESIGNATION</td>
            <td>
                <asp:TextBox ID="txtAesDesignation" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">MOBILE</td>
            <td>
                <asp:TextBox ID="txtAesMobile" runat="server" MaxLength="10" placeholder="10-digit Mobile Number" CssClass="field-icon icon-phone"
                    onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revAesMobile" runat="server" ControlToValidate="txtAesMobile"
                    ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">EMAIL</td>
            <td>
                <asp:TextBox ID="txtAesEmail" runat="server" MaxLength="150" TextMode="Email" placeholder="Email Address" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revAesEmail" runat="server" ControlToValidate="txtAesEmail"
                    ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="Enter valid email" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">ID CARD NAME &amp; NUMBER</td>
            <td>
                <asp:TextBox ID="txtAesIdCardNameNumber" runat="server" MaxLength="150" placeholder="ID Card Name & Number" CssClass="field-icon icon-id-card"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">14. MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY)</div>
    <table class="day-table" style="width: 100%;">
        <tr>
            <th rowspan="2">SESSION</th>
            <th colspan="2">DAY 1</th>
            <th colspan="2">DAY 2</th>
            <th colspan="2">DAY 3</th>
            <th colspan="2">DAY 4</th>
            <th colspan="2">DAY 5</th>
        </tr>
        <tr>
            <th>FN</th>
            <th>AN</th>
            <th>FN</th>
            <th>AN</th>
            <th>FN</th>
            <th>AN</th>
            <th>FN</th>
            <th>AN</th>
            <th>FN</th>
            <th>AN</th>
        </tr>
        <tr>
            <td>Candidates</td>
            <td><asp:TextBox ID="txtDay1Fn" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay1An" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay2Fn" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay2An" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay3Fn" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay3An" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay4Fn" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay4An" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay5Fn" runat="server" MaxLength="4"></asp:TextBox></td>
            <td><asp:TextBox ID="txtDay5An" runat="server" MaxLength="4"></asp:TextBox></td>
        </tr>
    </table>


  <div class="form-section-header">15. UNDERTAKING</div>
<table class="form-table">
    <tr>
        <td colspan="2" style="padding: 12px; line-height: 1.7;">
            <asp:CheckBox ID="chkUndertaking1" runat="server"
                Text=" I DO NOT HAVE ANY PERSONAL INTEREST IN ANY INSTITUTE(S) OR STUDENT(S) CONNECTED WITH NIELIT EXAMINATIONS TO BE HELD IN THE CURRENT EXAMINATION CYCLE. IN THE EVENT OF HAVING ANY PERSONAL INTEREST, IN ANY INSTITUTE(S) OR STUDENT(S), CONNECTED WITH THE EXAMINATION, I SHALL INFORM NIELIT AND FORTHWITH NOT SERVE WITH THE SAID EXAMINATION." />
            <br /><br />
            <asp:CheckBox ID="chkUndertaking2" runat="server"
                Text=" IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND." />
            <br /><br />
            <asp:CustomValidator ID="cvUndertaking" runat="server"
                ErrorMessage="Please accept both Undertaking points"
                ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"
                OnServerValidate="cvUndertaking_ServerValidate"></asp:CustomValidator>
        </td>
    </tr>

    <!-- Signature Box (for print / physical sign) -->
    <tr>
        <td class="field-label">SIGNATURE</td>
        <td>
            <div style="border: 2px solid #333; width: 320px; height: 100px; background-color: #fff; margin-bottom: 8px;">
                <!-- Empty box – user can sign here when form is printed -->
            </div>
            <span style="font-size: 12px; color: #555;">(Sign inside the box when printing)</span>
        </td>
    </tr>



    <!-- Name -->
    <tr>
        <td class="field-label">NAME</td>
        <td>
            <asp:TextBox ID="txtUndertakingName" runat="server" MaxLength="200"></asp:TextBox>
        </td>
    </tr>

    <!-- Place -->
    <tr>
        <td class="field-label">PLACE</td>
        <td>
            <asp:TextBox ID="txtUndertakingPlace" runat="server" MaxLength="100"></asp:TextBox>
        </td>
    </tr>

    <!-- Date -->
    <tr>
        <td class="field-label">DATE</td>
        <td>
            <asp:TextBox ID="txtUndertakingDate" runat="server" MaxLength="20" placeholder="dd/mm/yyyy"></asp:TextBox>
        </td>
    </tr>
</table>

    <div style="text-align: center;">
        <asp:Button ID="btnSubmit" runat="server" Text="Submit &amp; Generate PDF" CssClass="btn-submit"
            ValidationGroup="vgSubmit" OnClick="btnSubmit_Click" />
        <asp:Button ID="btnClear" runat="server" Text="Clear Form" CssClass="btn-submit"
            style="background-color: #888;" CausesValidation="false" OnClick="btnClear_Click" />
    </div>

</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>