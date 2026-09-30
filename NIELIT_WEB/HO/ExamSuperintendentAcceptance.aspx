<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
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
        }
        .field-label {
            font-weight: bold;
            width: 30%;
            background-color: #f2f2f2;
        }
        .form-table input[type="text"],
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
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Annexure 13 &mdash; Acceptance by Examination Superintendent (ES)


</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <h2 style="text-align: center;">Annexure 13 &ndash; Proforma for Acceptance by Examination Superintendent (ES)</h2>
    <h4 style="text-align: center;">NIELIT O/A (IT) Level &amp; CHMT - O Level Examination</h4>

    <asp:Label ID="lblMessage" runat="server" Font-Bold="true" ForeColor="Green"></asp:Label>

    <div class="form-section-header">City Name &amp; Centre Code</div>
    <table class="form-table">
        <tr>
            <td class="field-label">City Name &amp; Centre Code <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCityNameCentreCode" runat="server" MaxLength="50"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCityCentre" runat="server" ControlToValidate="txtCityNameCentreCode"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">1&ndash;3. Examination Superintendent (ES) Details</div>
    <table class="form-table">
        <tr>
            <td class="field-label">1. Name of the Examination Superintendent <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtEsName" runat="server" MaxLength="150"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsName" runat="server" ControlToValidate="txtEsName"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">2. Designation <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtEsDesignation" runat="server" MaxLength="150"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsDesig" runat="server" ControlToValidate="txtEsDesignation"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">3. Name of Identity Card and Mobile Number of ES</td>
            <td>
                <asp:TextBox ID="txtEsIdCardName" runat="server" MaxLength="150" placeholder="ID Card Name"></asp:TextBox>
                <asp:TextBox ID="txtEsMobile" runat="server" MaxLength="20" placeholder="Mobile Number" style="margin-top: 4px;"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revEsMobile" runat="server" ControlToValidate="txtEsMobile"
                    ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">4&ndash;5. NIELIT Regional Centre / Communication Address</div>
    <table class="form-table">
        <tr>
            <td class="field-label">4. Name of NIELIT Regional Centre/School/College/Institute</td>
            <td>
                <asp:TextBox ID="txtNielitRcNameComm" runat="server" MaxLength="250"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">5. Address for Communication (Complete Address)</td>
            <td>
                <asp:TextBox ID="txtCommAddress1" runat="server" MaxLength="300" placeholder="Address Line 1"
                    TextMode="MultiLine" Rows="2"></asp:TextBox>
                <asp:TextBox ID="txtCommAddress2" runat="server" MaxLength="300" placeholder="Address Line 2"
                    style="margin-top: 4px;"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">City / State / Pincode</td>
            <td>
                <asp:TextBox ID="txtCommCity" runat="server" MaxLength="100" placeholder="City"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
                <asp:TextBox ID="txtCommState" runat="server" MaxLength="100" placeholder="State"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
                <asp:TextBox ID="txtCommPincode" runat="server" MaxLength="10" placeholder="Pincode"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">Status of Venue</div>
    <table class="form-table">
        <tr>
            <td class="field-label">Status of Venue <span class="required">*</span></td>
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
            <td class="field-label">If Others, please specify</td>
            <td>
                <asp:TextBox ID="txtVenueStatusOthers" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">6. Complete Address of Venue (Where Examination Would Be Held)</div>
    <table class="form-table">
        <tr>
            <td class="field-label">Organization Name</td>
            <td>
                <asp:TextBox ID="txtVenueOrgName" runat="server" MaxLength="250"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Address (with landmark, if any)</td>
            <td>
                <asp:TextBox ID="txtVenueAddress1" runat="server" MaxLength="300" placeholder="Address Line 1"
                    TextMode="MultiLine" Rows="2"></asp:TextBox>
                <asp:TextBox ID="txtVenueAddress2" runat="server" MaxLength="300" placeholder="Address Line 2"
                    style="margin-top: 4px;"></asp:TextBox>
                <asp:TextBox ID="txtVenueLandmark" runat="server" MaxLength="200" placeholder="Landmark"
                    style="margin-top: 4px;"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Name of NIELIT RC/School/College/Institute</td>
            <td>
                <asp:TextBox ID="txtNielitRcNameVenue" runat="server" MaxLength="250"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Address1 / Address2 (Venue)</td>
            <td>
                <asp:TextBox ID="txtVenueAddr1Repeat" runat="server" MaxLength="300" placeholder="Address Line 1"></asp:TextBox>
                <asp:TextBox ID="txtVenueAddr2Repeat" runat="server" MaxLength="300" placeholder="Address Line 2"
                    style="margin-top: 4px;"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">City / State / Pincode (Venue)</td>
            <td>
                <asp:TextBox ID="txtVenueCity" runat="server" MaxLength="100" placeholder="City"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
                <asp:TextBox ID="txtVenueState" runat="server" MaxLength="100" placeholder="State"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
                <asp:TextBox ID="txtVenuePincode" runat="server" MaxLength="10" placeholder="Pincode"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">7. Telephone Numbers (with STD Code)</div>
    <table class="form-table">
        <tr>
            <td class="field-label">Office</td>
            <td>
                <asp:TextBox ID="txtTelOffice" runat="server" MaxLength="50"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Mobile</td>
            <td>
                <asp:TextBox ID="txtTelMobile" runat="server" MaxLength="20"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Alternate Mobile</td>
            <td>
                <asp:TextBox ID="txtTelAltMobile" runat="server" MaxLength="20"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Email</td>
            <td>
                <asp:TextBox ID="txtTelEmail" runat="server" MaxLength="150" TextMode="Email"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revTelEmail" runat="server" ControlToValidate="txtTelEmail"
                    ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="Enter valid email" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">Alternate Email</td>
            <td>
                <asp:TextBox ID="txtTelAltEmail" runat="server" MaxLength="150" TextMode="Email"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">8. Details of District Magistrate Under Whose Jurisdiction the Exam Venue Falls</div>
    <table class="form-table">
        <tr>
            <td class="field-label">District Magistrate / Collector Office Address</td>
            <td>
                <asp:TextBox ID="txtDmOfficeAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">Institute Contact / Address (Header)</div>
    <table class="form-table">
        <tr>
            <td class="field-label">Telephone No. (Landline)</td>
            <td>
                <asp:TextBox ID="txtLandlineNo" runat="server" MaxLength="50"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Address</td>
            <td>
                <asp:TextBox ID="txtTopAddress" runat="server" MaxLength="400" TextMode="MultiLine" Rows="2"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">City / State / Pincode</td>
            <td>
                <asp:TextBox ID="txtTopCity" runat="server" MaxLength="100" placeholder="City"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
                <asp:TextBox ID="txtTopState" runat="server" MaxLength="100" placeholder="State"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
                <asp:TextBox ID="txtTopPincode" runat="server" MaxLength="10" placeholder="Pincode"
                    style="width: 31%; display: inline-block;"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">12. Electronic Fund Transfer (Bank) Details</div>
    <table class="form-table">
        <tr>
            <td class="field-label">(I) Name of the A/C Holder <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAcHolderName" runat="server" MaxLength="200"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankAcHolder" runat="server" ControlToValidate="txtBankAcHolderName"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(II) PAN Card Number</td>
            <td>
                <asp:TextBox ID="txtBankPanNumber" runat="server" MaxLength="10" style="text-transform: uppercase;"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revPan" runat="server" ControlToValidate="txtBankPanNumber"
                    ValidationExpression="^[A-Z]{5}[0-9]{4}[A-Z]{1}$"
                    ErrorMessage="Enter valid PAN (e.g. AAAAA0000A)" ForeColor="Red" Display="Dynamic"
                    ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(II) Account Type</td>
            <td>
                <asp:DropDownList ID="ddlAccountType" runat="server">
                    <asp:ListItem Text="-- Select --" Value=""></asp:ListItem>
                    <asp:ListItem Text="SB" Value="SB"></asp:ListItem>
                    <asp:ListItem Text="CURRENT" Value="CURRENT"></asp:ListItem>
                </asp:DropDownList>
            </td>
        </tr>
        <tr>
            <td class="field-label">(III) Account Number <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAccountNumber" runat="server" MaxLength="50"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAccNo" runat="server" ControlToValidate="txtBankAccountNumber"
                    ErrorMessage="Required" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">(IV) Name of the Bank</td>
            <td>
                <asp:TextBox ID="txtBankName" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">(V) Branch Name</td>
            <td>
                <asp:TextBox ID="txtBankBranchName" runat="server" MaxLength="200"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">(VI) IFSC Code <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankIfscCode" runat="server" MaxLength="11" style="text-transform: uppercase;"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revIfsc" runat="server" ControlToValidate="txtBankIfscCode"
                    ValidationExpression="^[A-Z]{4}0[A-Z0-9]{6}$" ErrorMessage="Enter valid IFSC" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">13. Assistant Examination Superintendent (AES) Details</div>
    <table class="form-table">
        <tr>
            <td class="field-label">Name</td>
            <td>
                <asp:TextBox ID="txtAesName" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Designation</td>
            <td>
                <asp:TextBox ID="txtAesDesignation" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">Mobile</td>
            <td>
                <asp:TextBox ID="txtAesMobile" runat="server" MaxLength="20"></asp:TextBox>
                <asp:RegularExpressionValidator ID="revAesMobile" runat="server" ControlToValidate="txtAesMobile"
                    ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile" ForeColor="Red"
                    Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">Email</td>
            <td>
                <asp:TextBox ID="txtAesEmail" runat="server" MaxLength="150" TextMode="Email"></asp:TextBox>
            </td>
        </tr>
        <tr>
            <td class="field-label">ID Card Name &amp; Number</td>
            <td>
                <asp:TextBox ID="txtAesIdCardNameNumber" runat="server" MaxLength="150"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">14. Maximum Number of Candidates Which Can Be Accommodated Each Day (Session Wise Compulsory)</div>
    <table class="day-table" style="width: 100%;">
        <tr>
            <th rowspan="2">Session</th>
            <th colspan="2">Day 1</th>
            <th colspan="2">Day 2</th>
            <th colspan="2">Day 3</th>
            <th colspan="2">Day 4</th>
            <th colspan="2">Day 5</th>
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