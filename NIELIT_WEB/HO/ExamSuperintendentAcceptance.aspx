<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ExamSuperintendentAcceptance.aspx.cs" Inherits="ExamSuperintendentAcceptance" MaintainScrollPositionOnPostback="true" %>

<%@ Register Src="~/HO/ConsentUploadPanel.ascx" TagPrefix="uc" TagName="ConsentUploadPanel" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <%-- MOBILE: without this tag phones show a tiny zoomed-out desktop page. If MyInfo.master already has it, delete this line. --%>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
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
                margin-left: 80px;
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
            margin-top: 0px;
        }

        .auto-style1 {
            font-weight: bold;
            width: 27%;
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
            margin-left: 0px;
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
        /* ---- New: 4-column CITY | STATE | DISTRICT | PINCODE row, locked fields, day buttons ---- */
        .form-table .geo4 {
            width: 23% !important;
            display: inline-block !important;
            vertical-align: top;
            margin-right: 1%;
        }

        .form-table input[readonly], .form-table textarea[readonly] {
            background-color: #eeeeee;
        }

        .form-table select[disabled] {
            background-color: #eeeeee;
            color: #333;
        }

        /* NEW: RC with ONE state -> the dropdown is hidden (the read-only state box is shown), so only ONE state column is visible.
           (!important is needed because .geo4 above forces display:inline-block !important) */
        .form-table select.state-hidden { display: none !important; }

        .autosave-status { font-size: 12px; color: #555; float: right; }

        .same-as-row {
            background-color: #fffde7;
            font-weight: bold;
        }
        .day-table { border-collapse: collapse; }
        .day-table td.day-name { font-weight: bold; background-color: #f2f2f2; }
        .btn-day {
            background-color: #003366;
            color: #fff;
            padding: 6px 18px;
            border: none;
            font-weight: bold;
            cursor: pointer;
            margin: 8px 4px 0 4px;
        }
        .btn-day:hover { background-color: #00509e; }
        .auto-style3 {
            font-weight: bold;
            width: 30%;
            background-color: #f2f2f2;
            height: 129px;
        }

        .auto-style4 {
            height: 129px;
        }

        .auto-style5 {
            font-weight: bold;
            width: 47%;
            background-color: #f2f2f2;
        }

        .auto-style6 {
            font-weight: bold;
            width: 27%;
            background-color: #f2f2f2;
        }

        .auto-style7 {
            font-weight: bold;
            width: 29%;
            background-color: #f2f2f2;
        }
        .auto-style8 {
            font-weight: bold;
            width: 17%;
            background-color: #f2f2f2;
        }

        /* ===== MOBILE LAYOUT FIX FOR THE MASTER PAGE (added) =====
           The master page is NOT changed. It uses fixed-width tables (1000px / 758px / 225px), so they are
           found here by their width attributes and made fluid below 1010px. Desktop is not touched. */
        @media (max-width: 1010px) {
            table[width="1000px;"], table[width="1000px"] { width: 100% !important; max-width: 100% !important; }
            table[width="1000px"], table[width="1000px"] > tbody, table[width="1000px"] > tbody > tr {
                display: block; width: 100% !important;
            }
            td[width="5px"], td[width="7px"], td[width="5"] { display: none !important; }
            td[width="758px"] { display: block; width: 100% !important; box-sizing: border-box; padding: 0 10px; }
            td[bgcolor="#c7dded"] { display: block; width: 100% !important; min-height: 0 !important; box-sizing: border-box; padding: 0 10px; }
        }
        /* ================= MOBILE / RESPONSIVE (added) =================
           Fixed pixel widths set on the server controls (Width="507px") are inline styles, so they are
           overridden here with !important. Nothing in the code-behind has to change. */
        .form-table input[type="text"]:not(.geo4),
        .form-table input[type="email"]:not(.geo4),
        .form-table select:not(.geo4),
        .form-table textarea {
            width: 100% !important;
            max-width: 100%;
        }
        .form-table td { word-wrap: break-word; }
        img { max-width: 100%; height: auto; }

        /* tablets and phones */
        @media (max-width: 768px) {
            h2 { font-size: 1.15rem !important; line-height: 1.3; }
            h4 { font-size: 0.95rem !important; }

            /* table rows become stacked blocks: label on top, field below */
            .form-table, .form-table tbody, .form-table tr, .form-table td {
                display: block;
                width: 100% !important;
                box-sizing: border-box;
                margin-left: 0 !important;
                height: auto !important;
            }
            .form-table td.field-label,
            .form-table td[class^="auto-style"] {
                border-bottom: 0;
                padding-bottom: 4px;
            }
            .form-table tr { margin-bottom: 8px; }

            /* single-line boxes had Height="65px" for desktop - normal height on phones */
            .form-table input[type="text"], .form-table input[type="email"], .form-table select {
                height: auto !important;
                min-height: 40px;
            }
            /* 16px stops iPhones from zooming the page when a field is tapped */
            .form-table input, .form-table select, .form-table textarea { font-size: 16px !important; }

            /* CITY | STATE | DISTRICT | PINCODE: one under the other */
            .form-table .geo4 { width: 100% !important; display: block !important; margin: 0 0 8px 0; }

            /* the days table (section 14) */
            .day-table th, .day-table td { padding: 4px; font-size: 13px; }
            .day-table input[type="text"] { width: 100% !important; max-width: 70px; min-height: 36px; font-size: 16px; }

            .autosave-status { float: none; display: block; margin-bottom: 6px; }
            .form-section-header { font-size: 13px; }

            /* big, easy to tap buttons */
            .btn-submit, .btn-day { width: 100%; margin: 8px 0 0 0; padding: 12px; font-size: 15px; }
            .btn-day { width: 48%; }
        }
    </style>
    <script type="text/javascript">
        // Client-side helpers: numeric fields digits only, alphanumeric fields free from special characters,
        // placeholders/icons remain visible only when the field is empty.
        function keepDigitsOnly(input, maxLength) {
            input.value = input.value.replace(/\D/g, '').substring(0, maxLength);
            updateFieldSymbol(input);
        }
        // CHANGED: telephone fields - up to 14 digits and ONE optional hyphen anywhere in between (never first / last / twice).
        function keepPhone(input) {
            var v = input.value.replace(/[^0-9-]/g, '');
            if (v.charAt(0) === '-') v = v.substring(1);                       // hyphen cannot be the first character
            var h = v.indexOf('-');
            if (h > -1) v = v.substring(0, h + 1) + v.substring(h + 1).replace(/-/g, '');   // keep only the first hyphen
            var out = '', digits = 0;
            for (var k = 0; k < v.length; k++) {                               // stop after 14 digits
                var c = v.charAt(k);
                if (c === '-') out += c; else if (digits < 14) { out += c; digits++; }
            }
            input.value = out;
            updateFieldSymbol(input);
        }
        function keepAlphaNumeric(input, maxLength) {
            input.value = input.value.replace(/[^a-zA-Z0-9]/g, '').substring(0, maxLength).toUpperCase();
            updateFieldSymbol(input);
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

    <%-- Signed consent form: hidden until "Submit and Generate PDF" was clicked once; then Upload, or Replace + Download --%>
    <uc:ConsentUploadPanel ID="ucConsentUpload" runat="server" />

    <span id="autosaveStatus" class="autosave-status">Draft is saved automatically every 15 seconds.</span>
    <asp:Label ID="lblMessage" runat="server" Font-Bold="true" ForeColor="Green"></asp:Label>
    <asp:HiddenField ID="hdnVenueId" runat="server" />
    <%-- NOTE POINT 1: Every field of this form is MANDATORY, except SIGNATURE, NAME, PLACE and DATE of section 15. --%>
    <%-- CHANGED: CITY NAME and CENTRE CODE are now 2 SEPARATE read-only fields, both prefilled from the RC dashboard record. --%>
    <div class="form-section-header">CITY NAME &amp; CENTRE CODE</div>
    <table class="form-table">
        <tr>
            <td class="auto-style5">CITY NAME <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCityName" runat="server" MaxLength="100" ReadOnly="true" CssClass="field-icon icon-city" Width="496px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCityName" runat="server" ControlToValidate="txtCityName"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="auto-style5">CENTRE CODE <span class="required">*</span></td>
            <td>
                <%-- Centre code is 5 characters (Exam_Center.Code, same code the RC dashboard shows). --%>
                <asp:TextBox ID="txtCentreCode" runat="server" MaxLength="5" ReadOnly="true" CssClass="field-icon icon-id-number" Width="496px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCentreCode" runat="server" ControlToValidate="txtCentreCode"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">1 TO 3. EXAMINATION SUPERINTENDENT (ES) DETAILS</div>
    <table class="form-table">
        <tr>
            <td class="auto-style6">1. NAME OF REGIONAL CENTER <span class="required">*</span></td>
            <td>
                <%-- Prefilled (read-only) from the saved venue record: "NIELIT " + Regional Center name. Same way as CITY NAME & CENTRE CODE. --%>
                <asp:TextBox ID="txtRcName" runat="server" MaxLength="150" ReadOnly="true" Width="517px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvRcName" runat="server" ControlToValidate="txtRcName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="auto-style1">2. DESIGNATION <span class="required">*</span></td>
            <td class="auto-style2">
                <%-- DESIGNATION: maximum 50 characters (spaces are counted). --%>
                <asp:TextBox ID="txtEsDesignation" runat="server" MaxLength="50" Width="519px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsDesig" runat="server" ControlToValidate="txtEsDesignation" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="auto-style6">3. NAME OF IDENTITY CARD AND MOBILE NUMBER OF ES <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtEsIdCardName" runat="server" MaxLength="50" placeholder="Type of ID Card like Aadhaar, PAN, etc."
                    CssClass="field-icon icon-id-card" OnTextChanged="txtEsIdCardName_TextChanged" Width="489px"></asp:TextBox>
                <asp:TextBox ID="txtEsIdCardNumber" runat="server" MaxLength="30" placeholder="ID Card Number"
                    CssClass="address-line field-icon icon-id-number" onkeyup="keepAlphaNumeric(this, 30);" onchange="keepAlphaNumeric(this, 30);" Width="488px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsIdCardName" runat="server" ControlToValidate="txtEsIdCardName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RequiredFieldValidator ID="rfvEsIdCardNumber" runat="server" ControlToValidate="txtEsIdCardNumber" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <%-- ES mobile: prefilled (read-only) from the saved venue record --%>
                <asp:RequiredFieldValidator ID="rfvEsMobile" runat="server" ControlToValidate="txtEsMobile" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revEsMobile" runat="server" ControlToValidate="txtEsMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtEsMobile" runat="server" MaxLength="10" ReadOnly="true" placeholder="10-digit Mobile Number"
                    CssClass="address-line field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" Width="489px"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">4. NAME OF NIELIT REGIONAL CENTRE</div>
    <table class="form-table">
        <tr>
            <td class="auto-style7">4. NAME OF NIELIT REGIONAL CENTRE <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtNielitRcNameComm" runat="server" MaxLength="250" Height="31px" Width="521px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvNielitRcNameComm" runat="server" ControlToValidate="txtNielitRcNameComm" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">5. FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (PERMANENT DETAILS)</div>
    <table class="form-table">
        <tr>
            <td class="auto-style3">EXAM CENTER NAME <span class="required">*</span></td>   
            <td class="auto-style4">
                <%-- NEW: Organization name, maximum 100 characters. --%>
                <asp:TextBox ID="txtCommOrgName" runat="server" MaxLength="100" Height="49px" Width="513px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommOrgName" runat="server" ControlToValidate="txtCommOrgName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">COMPLETE ADDRESS <span class="required">*</span></td>  
            <td>
                <%-- Only ONE address field now (was 3 address lines + ADDRESS1/ADDRESS2 repeat rows). --%>
                <asp:TextBox ID="txtCommAddress" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" Height="100px" OnTextChanged="txtCommAddress_TextChanged" Width="507px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommAddress" runat="server" ControlToValidate="txtCommAddress" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>

        </tr>

        <%-- NEW: PERMANENT LAND MARK in section 5 (same as section 6). --%>
        <tr>
            <td class="field-label">PERMANENT LAND MARK <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCommLandmark" runat="server" MaxLength="200" placeholder="Landmark" Width="507px" Height="65px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommLandmark" runat="server" ControlToValidate="txtCommLandmark" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">
                STATUS OF VENUE <span class="required">*</span></td>
            <td>
                <asp:DropDownList ID="ddlVenueStatus" runat="server" OnSelectedIndexChanged="ddlVenueStatus_SelectedIndexChanged" Width="507px">
                    <asp:ListItem Text="-- Select --" Value=""></asp:ListItem>
                    <asp:ListItem Text="Govt." Value="Govt."></asp:ListItem>
                    <asp:ListItem Text="Semi-Govt." Value="Semi-Govt."></asp:ListItem>
                    <asp:ListItem Text="Aided" Value="Aided"></asp:ListItem>
                    <asp:ListItem Text="Autonomous Body" Value="Autonomous Body"></asp:ListItem>
                    <asp:ListItem Text="Private" Value="Private"></asp:ListItem>
                    <asp:ListItem Text="Others" Value="Others"></asp:ListItem>
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvVenueStatus" runat="server" ControlToValidate="ddlVenueStatus" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">CITY | STATE | DISTRICT | PINCODE<span class="required"> *</span></td>
            <td>
                <%-- CITY: free text. ENTER ANYTHING. MAX LENGTH IS 100. --%>
                <asp:TextBox ID="txtCommCity" runat="server" MaxLength="100" placeholder="City" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: DROP DOWN. Filled in code-behind from stored procedure USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlCommState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- NEW: shown (read-only) INSTEAD of the dropdown when the RC has only ONE state; the dropdown stays hidden but holds the value. --%>
                <asp:TextBox ID="txtCommStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: DROP DOWN. Filled in code-behind from stored procedure USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlCommDistrict" runat="server" CssClass="geo4" AutoPostBack="true" OnSelectedIndexChanged="ddlCommDistrict_SelectedIndexChanged"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtCommPincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                <div>
                    <asp:RequiredFieldValidator ID="rfvCommCity" runat="server" ControlToValidate="txtCommCity" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvCommState" runat="server" ControlToValidate="ddlCommState" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvCommDistrict" runat="server" ControlToValidate="ddlCommDistrict" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvCommPincode" runat="server" ControlToValidate="txtCommPincode" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revCommPincode" runat="server" ControlToValidate="txtCommPincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
    </table>

    <div class="form-section-header">6. DETAILS OF VENUE WHERE THE EXAMINATION WOULD BE HELD (PERMANENT DETAILS)</div>
    <table class="form-table">
        <tr>
            <td class="field-label same-as-row">SAME AS SECTION 5</td>
            <td class="same-as-row">
                <%-- Ticking this copies ORGANIZATION NAME, ADDRESS, CITY, STATE, DISTRICT and PINCODE from section 5 into section 6 and makes them non-editable. --%>
                <asp:CheckBox ID="chkSameAsComm" runat="server" AutoPostBack="true" CausesValidation="false"
                    OnCheckedChanged="chkSameAsComm_CheckedChanged"
                    Text=" Venue NAME AND ADDRESS IS THE SAME AS THE COMMUNICATION ADDRESS GIVEN IN SECTION 5 (COPY ALL DETAILS)" />
            </td>
        </tr>
        <tr>
            <td class="field-label">EXAM CENTER NAME <span class="required">*</span></td>   
            <td>
                <%-- NEW: Organization name, maximum 100 characters. --%>
                <asp:TextBox ID="txtVenueOrgName" runat="server" MaxLength="100" Width="507px" Height="65px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueOrgName" runat="server" ControlToValidate="txtVenueOrgName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">COMPLETE ADDRESS <span class="required">*</span></td>   
            <td>
                <asp:TextBox ID="txtVenueAddress" runat="server" MaxLength="300" TextMode="MultiLine" Rows="3" Width="507px" Height="100px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueAddress" runat="server" ControlToValidate="txtVenueAddress" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">PERMANENT LAND MARK <span class="required">*</span></td>
            <td>
                <%-- CHANGED: section 5 now also has PERMANENT LAND MARK, so it is copied and locked together with the rest when "Same as section 5" is ticked. --%>
                <asp:TextBox ID="txtVenueLandmark" runat="server" MaxLength="200" placeholder="Landmark" Width="507px" Height="65px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueLandmark" runat="server" ControlToValidate="txtVenueLandmark" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">CITY | STATE | DISTRICT | PINCODE<span class="required"> *</span></td>
            <td>
                <%-- CITY: free text. ENTER ANYTHING. MAX LENGTH IS 100. --%>
                <asp:TextBox ID="txtVenueCity" runat="server" MaxLength="100" placeholder="City" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: DROP DOWN. Filled in code-behind from stored procedure USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlVenueState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- NEW: shown (read-only) INSTEAD of the dropdown when the RC has only ONE state; the dropdown stays hidden but holds the value. --%>
                <asp:TextBox ID="txtVenueStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: DROP DOWN. Filled in code-behind from stored procedure USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlVenueDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtVenuePincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                <div>
                    <asp:RequiredFieldValidator ID="rfvVenueCity" runat="server" ControlToValidate="txtVenueCity" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvVenueState" runat="server" ControlToValidate="ddlVenueState" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvVenueDistrict" runat="server" ControlToValidate="ddlVenueDistrict" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvVenuePincode" runat="server" ControlToValidate="txtVenuePincode" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revVenuePincode" runat="server" ControlToValidate="txtVenuePincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
    </table>

    <div class="form-section-header">7. TELEPHONE NUMBERS (WITH STD CODE)</div>
    <table class="form-table">
        <tr>
            <td class="field-label">OFFICE (TELEPHONE NUMBER) <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTelOffice" runat="server" MaxLength="15" placeholder="Telephone Number" CssClass="field-icon icon-landline"
                    onkeyup="keepPhone(this);" onchange="keepPhone(this);" Width="472px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelOffice" runat="server" ControlToValidate="txtTelOffice" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <%-- CHANGED: telephone = up to 14 digits and ONE hyphen in between (hyphen optional). --%>
                <asp:RegularExpressionValidator ID="revPhTelOffice" runat="server" ControlToValidate="txtTelOffice" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">MOBILE <span class="required">*</span></td>
            <td>
                <%-- Prefilled (read-only) from the saved venue record, same way as CITY NAME & CENTRE CODE. --%>
                <asp:TextBox ID="txtTelMobile" runat="server" MaxLength="10" ReadOnly="true" placeholder="10-digit Mobile Number" CssClass="field-icon icon-phone"
                    onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" Width="472px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelMobile" runat="server" ControlToValidate="txtTelMobile" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelMobile" runat="server" ControlToValidate="txtTelMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">ALTERNATE MOBILE <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTelAltMobile" runat="server" MaxLength="10" placeholder="10-digit Alternate Mobile" CssClass="field-icon icon-phone"
                    onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" Width="472px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelAltMobile" runat="server" ControlToValidate="txtTelAltMobile" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelAltMobile" runat="server" ControlToValidate="txtTelAltMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">EMAIL <span class="required">*</span></td>
            <td>
                <%-- Prefilled (read-only) from the saved venue record, same way as CITY NAME & CENTRE CODE. --%>
                <asp:TextBox ID="txtTelEmail" runat="server" MaxLength="150" ReadOnly="true" placeholder="Email Address" CssClass="field-icon icon-email" Width="472px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelEmail" runat="server" ControlToValidate="txtTelEmail" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelEmail" runat="server" ControlToValidate="txtTelEmail" ValidationExpression="^(?=[^@\s]+@[^@\s]+$)(?=.*\.)[^\s.].*[^\s.]$" ErrorMessage="Enter valid email" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">ALTERNATE EMAIL <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTelAltEmail" runat="server" MaxLength="150" placeholder="Alternate Email Address" CssClass="field-icon icon-email" Width="472px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelAltEmail" runat="server" ControlToValidate="txtTelAltEmail" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelAltEmail" runat="server" ControlToValidate="txtTelAltEmail" ValidationExpression="^(?=[^@\s]+@[^@\s]+$)(?=.*\.)[^\s.].*[^\s.]$" ErrorMessage="Enter valid email" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS</div>
    <table class="form-table">
        <tr>
            <td class="field-label">ADDRESS <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmOfficeAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2" Height="100px" Width="506px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmOfficeAddress" runat="server" ControlToValidate="txtDmOfficeAddress" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">CITY | STATE | DISTRICT | PINCODE<span class="required"> *</span></td>
            <td>
                <%-- CITY: free text. ENTER ANYTHING. MAX LENGTH IS 100. --%>
                <asp:TextBox ID="txtDmCity" runat="server" MaxLength="100" placeholder="City" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: DROP DOWN. Filled in code-behind from stored procedure USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlDmState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- NEW: shown (read-only) INSTEAD of the dropdown when the RC has only ONE state; the dropdown stays hidden but holds the value. --%>
                <asp:TextBox ID="txtDmStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: DROP DOWN. Filled in code-behind from stored procedure USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlDmDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtDmPincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                <div>
                    <asp:RequiredFieldValidator ID="rfvDmCity" runat="server" ControlToValidate="txtDmCity" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvDmState" runat="server" ControlToValidate="ddlDmState" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvDmDistrict" runat="server" ControlToValidate="ddlDmDistrict" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvDmPincode" runat="server" ControlToValidate="txtDmPincode" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revDmPincode" runat="server" ControlToValidate="txtDmPincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
        <tr>
            <td class="field-label">CONTACT NUMBER <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmContact" runat="server" MaxLength="15" placeholder="Contact Number" CssClass="field-icon icon-phone"
                    onkeyup="keepPhone(this);" onchange="keepPhone(this);" Width="468px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmContact" runat="server" ControlToValidate="txtDmContact" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <%-- CHANGED: telephone = up to 14 digits and ONE hyphen in between (hyphen optional). --%>
                <asp:RegularExpressionValidator ID="revPhDmContact" runat="server" ControlToValidate="txtDmContact" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">EMAIL ID <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmEmail" runat="server" MaxLength="150" placeholder="Email Address" CssClass="field-icon icon-email" Width="470px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmEmail" runat="server" ControlToValidate="txtDmEmail" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revDmEmail" runat="server" ControlToValidate="txtDmEmail" ValidationExpression="^(?=[^@\s]+@[^@\s]+$)(?=.*\.)[^\s.].*[^\s.]$" ErrorMessage="Enter valid email" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS</div>
    <table class="form-table">
        <tr>
            <td class="field-label">ADDRESS <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2" Height="100px" Width="508px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceAddress" runat="server" ControlToValidate="txtPoliceAddress" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">CITY | STATE | DISTRICT | PINCODE<span class="required"> *</span></td>
            <td>
                <%-- CITY: free text. ENTER ANYTHING. MAX LENGTH IS 100. --%>
                <asp:TextBox ID="txtPoliceCity" runat="server" MaxLength="100" placeholder="City" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: DROP DOWN. Filled in code-behind from stored procedure USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlPoliceState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- NEW: shown (read-only) INSTEAD of the dropdown when the RC has only ONE state; the dropdown stays hidden but holds the value. --%>
                <asp:TextBox ID="txtPoliceStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: DROP DOWN. Filled in code-behind from stored procedure USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlPoliceDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtPolicePincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                <div>
                    <asp:RequiredFieldValidator ID="rfvPoliceCity" runat="server" ControlToValidate="txtPoliceCity" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvPoliceState" runat="server" ControlToValidate="ddlPoliceState" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvPoliceDistrict" runat="server" ControlToValidate="ddlPoliceDistrict" InitialValue="" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvPolicePincode" runat="server" ControlToValidate="txtPolicePincode" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revPolicePincode" runat="server" ControlToValidate="txtPolicePincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
        <tr>
            <td class="field-label">CONTACT NUMBER <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceContact" runat="server" MaxLength="15" placeholder="Contact Number" CssClass="field-icon icon-phone"
                    onkeyup="keepPhone(this);" onchange="keepPhone(this);" Width="486px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceContact" runat="server" ControlToValidate="txtPoliceContact" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <%-- CHANGED: telephone = up to 14 digits and ONE hyphen in between (hyphen optional). --%>
                <asp:RegularExpressionValidator ID="revPhPoliceContact" runat="server" ControlToValidate="txtPoliceContact" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">EMAIL ID <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceEmail" runat="server" MaxLength="150" placeholder="Email Address" CssClass="field-icon icon-email" Width="485px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceEmail" runat="server" ControlToValidate="txtPoliceEmail" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revPoliceEmail" runat="server" ControlToValidate="txtPoliceEmail" ValidationExpression="^(?=[^@\s]+@[^@\s]+$)(?=.*\.)[^\s.].*[^\s.]$" ErrorMessage="Enter valid email" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS</div>
    <table class="form-table">
        <tr>
            <td class="field-label">BOOKING OFFICE <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPostOfficeBooking" runat="server" MaxLength="300" Width="500px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPostOfficeBooking" runat="server" ControlToValidate="txtPostOfficeBooking" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">TELEPHONE NO. (LANDLINE) <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtLandlineNo" runat="server" MaxLength="15" placeholder="Telephone Number" CssClass="field-icon icon-landline"
                    onkeyup="keepPhone(this);" onchange="keepPhone(this);" Width="474px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvLandlineNo" runat="server" ControlToValidate="txtLandlineNo" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <%-- CHANGED: telephone = up to 14 digits and ONE hyphen in between (hyphen optional). --%>
                <asp:RegularExpressionValidator ID="revPhLandlineNo" runat="server" ControlToValidate="txtLandlineNo" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">ADDRESS <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2" Height="98px" Width="502px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopAddress" runat="server" ControlToValidate="txtTopAddress" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">CITY | STATE | DISTRICT | PINCODE<span class="required"> *</span></td>
            <td>
                <%-- CITY: free text. ENTER ANYTHING. MAX LENGTH IS 100. --%>
                <asp:TextBox ID="txtTopCity" runat="server" MaxLength="100" placeholder="City" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: DROP DOWN. Filled in code-behind from stored procedure USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlTopState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- NEW: shown (read-only) INSTEAD of the dropdown when the RC has only ONE state; the dropdown stays hidden but holds the value. --%>
                <asp:TextBox ID="txtTopStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: DROP DOWN. Filled in code-behind from stored procedure USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlTopDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtTopPincode" runat="server" MaxLength="6" placeholder="Pincode" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                <div>
                    <asp:RequiredFieldValidator ID="rfvTopCity" runat="server" ControlToValidate="txtTopCity" ErrorMessage="City is required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvTopState" runat="server" ControlToValidate="ddlTopState" InitialValue="" ErrorMessage="State is required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvTopDistrict" runat="server" ControlToValidate="ddlTopDistrict" InitialValue="" ErrorMessage="District is required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvTopPincode" runat="server" ControlToValidate="txtTopPincode" ErrorMessage="Pincode is required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revTopPincode" runat="server" ControlToValidate="txtTopPincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
        <tr>
            <td class="field-label">MOBILE / CONTACT NUMBER <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopMobile" runat="server" MaxLength="15" placeholder="Contact Number" CssClass="field-icon icon-phone"
                    onkeyup="keepPhone(this);" onchange="keepPhone(this);" Width="474px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopMobile" runat="server" ControlToValidate="txtTopMobile" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <%-- CHANGED: telephone = up to 14 digits and ONE hyphen in between (hyphen optional). --%>
                <asp:RegularExpressionValidator ID="revPhTopMobile" runat="server" ControlToValidate="txtTopMobile" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">EMAIL ID <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopEmail" runat="server" MaxLength="150" placeholder="Email Address" CssClass="field-icon icon-email" Width="474px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopEmail" runat="server" ControlToValidate="txtTopEmail" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTopEmail" runat="server" ControlToValidate="txtTopEmail" ValidationExpression="^(?=[^@\s]+@[^@\s]+$)(?=.*\.)[^\s.].*[^\s.]$" ErrorMessage="Enter valid email" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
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
            <td class="field-label">(I) NAME OF A/C HOLDER <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAcHolderName" runat="server" MaxLength="200" Width="502px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankAcHolder" runat="server" ControlToValidate="txtBankAcHolderName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(II) PAN CARD NUMBER <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankPanNumber" runat="server" MaxLength="10" Style="text-transform: uppercase;"
                    onkeyup="keepAlphaNumeric(this, 10);" onchange="keepAlphaNumeric(this, 10);" Width="500px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPanRequired" runat="server" ControlToValidate="txtBankPanNumber" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revPan" runat="server" ControlToValidate="txtBankPanNumber" ValidationExpression="^[A-Z]{5}[0-9]{4}[A-Z]{1}$" ErrorMessage="Enter Valid PAN Card Number(e.g. AAAAA0000A)" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(II) ACCOUNT TYPE (SB/CURRENT) <span class="required">*</span></td>
            <td>
                <asp:DropDownList ID="ddlAccountType" runat="server" Width="511px">
                    <asp:ListItem Text="-- Select --" Value=""></asp:ListItem>
                    <asp:ListItem Text="SB" Value="SB"></asp:ListItem>
                    <asp:ListItem Text="CURRENT" Value="CURRENT"></asp:ListItem>
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvAccountType" runat="server" ControlToValidate="ddlAccountType" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(III) ACCOUNT NUMBER <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAccountNumber" runat="server" MaxLength="30" Width="502px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAccNo" runat="server" ControlToValidate="txtBankAccountNumber" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(IV) NAME OF THE BANK <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankName" runat="server" MaxLength="150" Width="501px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankName" runat="server" ControlToValidate="txtBankName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(V) BRANCH NAME <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankBranchName" runat="server" MaxLength="200" Width="502px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankBranchName" runat="server" ControlToValidate="txtBankBranchName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(VI) IFSC CODE <span class="required">*</span></td>
            <td>
                <%-- IFSC (Indian Financial System Code) in India is exactly 11 characters long. --%>
                <asp:TextBox ID="txtBankIfscCode" runat="server" MaxLength="11" Style="text-transform: uppercase;"
                    onkeyup="keepAlphaNumeric(this, 11);" onchange="keepAlphaNumeric(this, 11);" Width="500px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvIfscRequired" runat="server" ControlToValidate="txtBankIfscCode" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revIfsc" runat="server" ControlToValidate="txtBankIfscCode" ValidationExpression="^[A-Z]{4}0[A-Z0-9]{6}$" ErrorMessage="Enter Valid IFSC Code (exactly 11 characters)" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">13. NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT.</div>
    <table class="form-table">
        <tr>
            <td class="field-label">NAME <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesName" runat="server" MaxLength="150" Width="488px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesName" runat="server" ControlToValidate="txtAesName" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">DESIGNATION <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesDesignation" runat="server" MaxLength="150" Width="487px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesDesignation" runat="server" ControlToValidate="txtAesDesignation" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">MOBILE <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesMobile" runat="server" MaxLength="10" placeholder="10-digit Mobile Number" CssClass="field-icon icon-phone"
                    onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" Width="460px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesMobile" runat="server" ControlToValidate="txtAesMobile" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revAesMobile" runat="server" ControlToValidate="txtAesMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">EMAIL <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesEmail" runat="server" MaxLength="150" placeholder="Email Address" CssClass="field-icon icon-email" Width="462px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesEmail" runat="server" ControlToValidate="txtAesEmail" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revAesEmail" runat="server" ControlToValidate="txtAesEmail" ValidationExpression="^(?=[^@\s]+@[^@\s]+$)(?=.*\.)[^\s.].*[^\s.]$" ErrorMessage="Enter valid email" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">ID CARD NAME &amp; ID CARD NUMBER <span class="required">*</span></td>
            <td>
                <%-- Now 2 separate boxes (same as section 3): ID card name + ID card number. --%>
                <asp:TextBox ID="txtAesIdCardName" runat="server" MaxLength="50" placeholder="Type of ID Card like Aadhaar, PAN, etc."
                    CssClass="field-icon icon-id-card" Width="466px"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesIdCardName" runat="server" ControlToValidate="txtAesIdCardName" ErrorMessage="ID CARD NAME IS REQUIRED" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RequiredFieldValidator ID="rfvAesIdCardNumber" runat="server" ControlToValidate="txtAesIdCardNumber" ErrorMessage="ID CARD NUMBER IS REQUIRED" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:TextBox ID="txtAesIdCardNumber" runat="server" MaxLength="30" placeholder="ID Card Number"
                    CssClass="address-line field-icon icon-id-number" onkeyup="keepAlphaNumeric(this, 30);" onchange="keepAlphaNumeric(this, 30);" Width="467px"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">14. MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY)</div>
    <%--
        SECTION 14 - DYNAMIC DAYS (works like a switch case, see DayCaseMode in the code-behind)
        CASE 1 (DEFAULT / ACTIVE): the user adds or removes days with the buttons below. Minimum 1 day is always kept.
        CASE 2 (NOT ACTIVE YET)  : days come from table E_Date_Sheet through stored procedure USP_GetExamDateSheet.
                                   The Add/Remove buttons are hidden in this case.
        TODO: Case 2 needs to be worked on / finished (see BindDateSheetDays in the code-behind).
    --%>
    <asp:Repeater ID="rptDays" runat="server">
        <HeaderTemplate>
            <table class="day-table" style="width: 100%;">
                <tr>
                    <th>DAY</th>
                    <th>FN (CANDIDATES)</th>
                    <th>AN (CANDIDATES)</th>
                </tr>
        </HeaderTemplate>
        <ItemTemplate>
            <tr>
                <td class="day-name">
                    <asp:Label ID="lblDayName" runat="server" Text='<%# Eval("Label") %>'></asp:Label></td>
                <td>
                    <asp:TextBox ID="txtFn" runat="server" MaxLength="4" Text='<%# Eval("Fn") %>'
                        onkeyup="keepDigitsOnly(this, 4);" onchange="keepDigitsOnly(this, 4);"></asp:TextBox>
                    <asp:RequiredFieldValidator ID="rfvFn" runat="server" ControlToValidate="txtFn"
                        ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                </td>
                <td>
                    <asp:TextBox ID="txtAn" runat="server" MaxLength="4" Text='<%# Eval("An") %>'
                        onkeyup="keepDigitsOnly(this, 4);" onchange="keepDigitsOnly(this, 4);"></asp:TextBox>
                    <asp:RequiredFieldValidator ID="rfvAn" runat="server" ControlToValidate="txtAn"
                        ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                </td>
            </tr>
        </ItemTemplate>
        <FooterTemplate>
            </table>
        </FooterTemplate>
    </asp:Repeater>

    <asp:Panel ID="pnlDayButtons" runat="server" Style="text-align: center;">
        <asp:Button ID="btnAddDay" runat="server" Text="+ Add Day" CssClass="btn-day" CausesValidation="false" OnClick="btnAddDay_Click" />
        <asp:Button ID="btnRemoveDay" runat="server" Text="- Remove Day" CssClass="btn-day" CausesValidation="false" OnClick="btnRemoveDay_Click" />
        <br />
        <asp:Label ID="lblDayMessage" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
    </asp:Panel>

    <div class="form-section-header">15. UNDERTAKING</div>
    <table class="form-table">
        <tr>
            <td colspan="2" style="padding: 12px; line-height: 1.7;">
                <%-- BOTH checkboxes MUST be ticked (checked on the browser and again on the server). --%>
                <asp:CheckBox ID="chkUndertaking1" runat="server"
                    Text=" I DO NOT HAVE ANY PERSONAL INTEREST IN ANY INSTITUTE(S) OR STUDENT(S) CONNECTED WITH NIELIT EXAMINATIONS TO BE HELD IN THE CURRENT EXAMINATION CYCLE. IN THE EVENT OF HAVING ANY PERSONAL INTEREST, IN ANY INSTITUTE(S) OR STUDENT(S), CONNECTED WITH THE EXAMINATION, I SHALL INFORM NIELIT AND FORTHWITH NOT SERVE WITH THE SAID EXAMINATION." />
                <br />
                <br />
                <asp:CheckBox ID="chkUndertaking2" runat="server"
                    Text=" IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND." />
                <br />
                <br />
                <asp:CustomValidator ID="cvUndertaking" runat="server"
                    ErrorMessage="Please accept both Undertaking points"
                    ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"
                    ClientValidationFunction="validateUndertaking"
                    OnServerValidate="cvUndertaking_ServerValidate"></asp:CustomValidator>
            </td>
        </tr>

        <%-- SIGNATURE, NAME, PLACE, DATE below are NON-MANDATORY (Note point 1). --%>

        <!-- Signature Box (for print / physical sign) -->
        <tr>
            <td class="auto-style8">SIGNATURE</td>
            <td>
                <!--
                <div style="border: 2px solid #333; width: 320px; height: 100px; background-color: #fff; margin-bottom: 8px; margin-left: 0px;">
                    <!-- Empty box – user can sign here when form is printed -->
                <!--</div>-->
                <span style="font-size: 12px; color: #555;"></span>
                <asp:TextBox ID="TextBox1" runat="server" MaxLength="200" Width="507px" Height="182px"></asp:TextBox>
            </td>
        </tr>

        <!-- Name (non-mandatory) -->
        <tr>
            <td class="auto-style8">NAME</td>
            <td>
                <asp:TextBox ID="txtUndertakingName" runat="server" MaxLength="200" Width="507px" Height="65px"></asp:TextBox>
            </td>
        </tr>

        <!-- Place (non-mandatory) -->
        <tr>
            <td class="auto-style8">PLACE</td>
            <td>
                <asp:TextBox ID="txtUndertakingPlace" runat="server" MaxLength="100" Width="507px" Height="65px"></asp:TextBox>
            </td>
        </tr>

        <!-- Date (non-mandatory) -->
        <tr>
            <td class="auto-style8">DATE</td>
            <td>
                <asp:TextBox ID="txtUndertakingDate" runat="server" MaxLength="100" Width="507px" Height="65px" placeholder="dd/mm/yyyy" OnTextChanged="txtUndertakingDate_TextChanged"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div style="text-align: center;">
        <asp:Button ID="btnSubmit" runat="server" Text="Submit &amp; Generate PDF" CssClass="btn-submit"
            ValidationGroup="vgSubmit" OnClick="btnSubmit_Click" />
        <asp:Button ID="btnClear" runat="server" Text="Clear Form" CssClass="btn-submit"
            Style="background-color: #888;" CausesValidation="false" OnClick="btnClear_Click" />
    </div>

    <script type="text/javascript">
        // Client-side check for section 15: BOTH undertaking checkboxes must be ticked.
        function validateUndertaking(sender, args) {
            args.IsValid = document.getElementById('<%= chkUndertaking1.ClientID %>').checked
                && document.getElementById('<%= chkUndertaking2.ClientID %>').checked;
        }

        // Section 6 "Same as section 5": while the box is ticked, typing in section 5 is mirrored live into section 6.
        // (The server copies the values again on submit, so the saved data is always in sync.)
        (function () {
            var chk = document.getElementById('<%= chkSameAsComm.ClientID %>');
            var pairs = [
                ['<%= txtCommOrgName.ClientID %>', '<%= txtVenueOrgName.ClientID %>'],
                ['<%= txtCommAddress.ClientID %>', '<%= txtVenueAddress.ClientID %>'],
                ['<%= txtCommLandmark.ClientID %>', '<%= txtVenueLandmark.ClientID %>'],   // CHANGED: landmark is mirrored too
                ['<%= txtCommCity.ClientID %>', '<%= txtVenueCity.ClientID %>'],
                ['<%= txtCommPincode.ClientID %>', '<%= txtVenuePincode.ClientID %>']
            ];
            function hook(srcId, dstId) {
                var src = document.getElementById(srcId), dst = document.getElementById(dstId);
                if (!src || !dst) return;
                var copy = function () {
                    if (chk && chk.checked) { dst.value = src.value; updateFieldSymbol(dst); }
                };
                src.addEventListener('input', copy);
                src.addEventListener('keyup', copy);
                src.addEventListener('change', copy);
            }
            for (var i = 0; i < pairs.length; i++) hook(pairs[i][0], pairs[i][1]);
        })();
    </script>

    <script type="text/javascript">
        // AUTO SAVE: every ASF.sec seconds the whole form (all 15 sections) is sent to the server as a draft, but only when
        // something changed since the last save. The list of fields (ASF) is written by the code-behind (Page_PreRender).
        // The draft is restored when the page is opened again; "Submit & Generate PDF" removes it.
        (function () {
            var last = null, busy = false;

            function collect() {
                var o = { f: {}, d: [] }, k, el;
                for (k in ASF.v) { el = document.getElementById(ASF.v[k]); if (el) o.f[k] = el.value; }
                for (k in ASF.c) { el = document.getElementById(ASF.c[k]); if (el) o.f[k] = el.checked ? '1' : '0'; }
                var fn = document.querySelectorAll('input[id$="_txtFn"]');
                var an = document.querySelectorAll('input[id$="_txtAn"]');
                for (var i = 0; i < fn.length; i++) o.d.push([fn[i].value, an[i] ? an[i].value : '']);
                return JSON.stringify(o);
            }

            function say(t) { var s = document.getElementById('autosaveStatus'); if (s) s.innerHTML = t; }

            function tick() {
                if (busy || typeof ASF === 'undefined') return;
                var body = collect();
                if (body === last) return;                      // nothing changed
                busy = true;
                var x = new XMLHttpRequest();
                x.open('POST', window.location.href.split('#')[0], true);
                x.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
                x.setRequestHeader('X-Autosave', '1');
                x.onreadystatechange = function () {
                    if (x.readyState !== 4) return;
                    busy = false;
                    try {
                        var r = JSON.parse(x.responseText);
                        if (x.status === 200 && r.ok) { last = body; say('Draft auto-saved at ' + r.t); }
                        else if (x.status === 401) say('<span style="color:red">Session expired - please open your link again and verify the OTP.</span>');
                    } catch (e) { }
                };
                x.send(body);
            }

            window.addEventListener('load', function () {
                if (typeof ASF === 'undefined') return;
                last = collect();                               // the state on opening is not a change
                setInterval(tick, ASF.sec * 1000);
            });
        })();
    </script>

</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
