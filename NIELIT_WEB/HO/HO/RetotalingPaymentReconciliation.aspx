<%@ Page Language="C#" AutoEventWireup="true" CodeFile="RetotalingPaymentReconciliation.aspx.cs"
    Inherits="HO_RetotalingPaymentReconciliation" MasterPageFile="~/MasterPages/main.master" Async="true" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    <asp:Label ID="lblHeading" runat="server" Text="Re-Totaling & Disclosure Payment Reconciliation"></asp:Label>
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <script language="javascript" type="text/javascript">
        function isICICIMode() {
            var ddl = document.getElementById("<%=ddlpaymentmode.ClientID %>");
            if (!ddl || ddl.selectedIndex < 0) return false;
            var selVal = ddl.value;
            var selText = ddl.options[ddl.selectedIndex].text.toUpperCase();
            return (selVal == "8" || selText.indexOf("ICICI") >= 0);
        }

        function onPaymentModeChange() {
            var isIcici = isICICIMode();
            var divFileHeader = document.getElementById("divFileHeader");
            var divFileBox = document.getElementById("divFileBox");
            var divDateFromHeader = document.getElementById("divDateFromHeader");
            var divDateFromBox = document.getElementById("divDateFromBox");
            var divDateToHeader = document.getElementById("divDateToHeader");
            var divDateToBox = document.getElementById("divDateToBox");
            var btnSave = document.getElementById("<%=btnSave.ClientID %>");

            if (isIcici) {
                if (divFileHeader) divFileHeader.style.display = "none";
                if (divFileBox) divFileBox.style.display = "none";
                if (divDateFromHeader) divDateFromHeader.style.display = "";
                if (divDateFromBox) divDateFromBox.style.display = "";
                if (divDateToHeader) divDateToHeader.style.display = "";
                if (divDateToBox) divDateToBox.style.display = "";
                if (btnSave) btnSave.value = "Process ICICI Reconciliation";
            } else {
                if (divFileHeader) divFileHeader.style.display = "";
                if (divFileBox) divFileBox.style.display = "";
                if (divDateFromHeader) divDateFromHeader.style.display = "none";
                if (divDateFromBox) divDateFromBox.style.display = "none";
                if (divDateToHeader) divDateToHeader.style.display = "none";
                if (divDateToBox) divDateToBox.style.display = "none";
                if (btnSave) btnSave.value = "Upload";
            }
        }

        function ValidateFormFields() {
            if (!isSelected("<%=ddlpaymentmode.ClientID %>", "Payment Mode"))
                return false;

            if (isICICIMode()) {
                if (!isBlank("<%=txtDateFrom.ClientID %>", "Date From"))
                    return false;
                if (!isBlank("<%=txtDateto.ClientID %>", "Date To"))
                    return false;
                var dtFrom = new Date(document.getElementById("<%=txtDateFrom.ClientID %>").value);
                var dtTo = new Date(document.getElementById("<%=txtDateto.ClientID %>").value);
                if (!isNaN(dtFrom) && !isNaN(dtTo) && dtFrom > dtTo) {
                    alert("'Date From' cannot be greater than 'Date To'. Please enter a valid date range.");
                    return false;
                }
            } else {
                if (!isBlank("<%=fuMISFile.ClientID %>", "Browse File Upload"))
                    return false;
            }
            if (document.getElementById("loader")) {
                document.getElementById("loader").style.display = "block";
            }
            return true;
        }

        if (window.addEventListener) {
            window.addEventListener('load', onPaymentModeChange, false);
        } else if (window.attachEvent) {
            window.attachEvent('onload', onPaymentModeChange);
        }
    </script>

    <asp:Label ID="lblMsg" runat="server" Font-Bold="true" EnableViewState="false"></asp:Label>

    <table class="sample2" id="tbls2" runat="server" cellpadding="0" cellspacing="0" width="100%">
        <tr>
            <td style="width: 30%;" valign="top">
                <asp:Label ID="Label8" runat="server" SkinID="CaptionLabel" Text="Payment Mode <b class='mandatory'>*</b>">
                </asp:Label>
            </td>
            <td style="width: 35%;" valign="top">
                <div id="divFileHeader">
                    <asp:Label ID="Label11" runat="server" SkinID="CaptionLabel" Text="Upload MS-Excel File (.xls/xlsx) <b class='mandatory'>*</b>">
                    </asp:Label>
                </div>
                <div id="divDateFromHeader" style="display: none;">
                    <asp:Label ID="LabelDateFrom" runat="server" SkinID="CaptionLabel" Text="Date From <b class='mandatory'>*</b>"></asp:Label>
                </div>
            </td>
            <td style="width: 35%;" valign="top">
                <div id="divDateToHeader" style="display: none;">
                    <asp:Label ID="LabelDateTo" runat="server" SkinID="CaptionLabel" Text="Date To <b class='mandatory'>*</b>"></asp:Label>
                </div>
            </td>
        </tr>
        <tr class="even">
            <td style="width: 30%;" valign="top">
                <asp:DropDownList ID="ddlpaymentmode" runat="server" SkinID="ddl250" onchange="onPaymentModeChange();">
                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                </asp:DropDownList>
            </td>
            <td style="width: 35%;" valign="top">
                <div id="divFileBox">
                    <asp:FileUpload ID="fuMISFile" runat="server" Width="300px" />
                </div>
                <div id="divDateFromBox" style="display: none;">
                    <asp:TextBox ID="txtDateFrom" runat="server" MaxLength="11" Width="160px" ToolTip="Date From"></asp:TextBox>
                    <asp:CalendarExtender ID="Calendarextender1" runat="server" Format="dd-MMM-yyyy" PopupButtonID="imgdate" TargetControlID="txtDateFrom"></asp:CalendarExtender>
                    <img id="imgdate" alt="Calendar" src="../images/calendaricon.jpg" style="vertical-align: middle;" />
                </div>
            </td>
            <td style="width: 35%;" valign="top">
                <div id="divDateToBox" style="display: none;">
                    <asp:TextBox ID="txtDateto" runat="server" MaxLength="11" Width="160px" ToolTip="Date To"></asp:TextBox>
                    <asp:CalendarExtender ID="Calendarextender2" runat="server" Format="dd-MMM-yyyy" PopupButtonID="img1" TargetControlID="txtDateto"></asp:CalendarExtender>
                    <img id="img1" alt="Calendar" src="../images/calendaricon.jpg" style="vertical-align: middle;" />
                </div>
            </td>
        </tr>
    </table>

    <div style="text-align: right; margin-top: 10px; margin-bottom: 15px;">
        <asp:Button ID="btnSave" runat="server" Text="Upload" OnClick="btnSave_Click" OnClientClick="return ValidateFormFields()" />
        <asp:Button ID="btnCancel" runat="server" Text="Reset" OnClick="btnCancel_Click" />
    </div>

    <!-- Summary / Results Panel -->
    <div id="divValidateData" runat="server" visible="false" style="margin-top: 15px;">
        <table class="sample3" id="tblValidateData" style="width: 100%; text-align: left" border="0" cellpadding="2" cellspacing="1">
            <tr class="head1">
                <td align="left" colspan="2" width="100%">
                    Reconciliation Execution Summary
                </td>
            </tr>
            <tr class="gdrow1">
                <td width="30%">
                    Total Re-Totaling / Disclosure Records
                </td>
                <td width="70%">
                    <asp:Label ID="lblTotalProcessed" runat="server" Font-Bold="true"></asp:Label>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td>
                    Successfully Reconciled Records
                </td>
                <td>
                    <asp:Label ID="lblSuccessCount" runat="server" Font-Bold="true" ForeColor="Green"></asp:Label>
                </td>
            </tr>
        </table>

        <div style="margin-top: 15px;">
            <asp:GridView ID="gvReconResults" runat="server" AutoGenerateColumns="false" Width="100%" CssClass="sample3">
                <Columns>
                    <asp:TemplateField HeaderText="S.No." ItemStyle-Width="40px" ItemStyle-HorizontalAlign="Center">
                        <ItemTemplate><%# Container.DataItemIndex + 1 %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="DemandNoteID" HeaderText="Demand Note ID" />
                    <asp:BoundField DataField="TransactionID" HeaderText="Bank / Transaction Ref No" />
                    <asp:BoundField DataField="Amount" HeaderText="Amount (&#8377;)" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                    <asp:BoundField DataField="Status" HeaderText="Transaction Status" />
                    <asp:BoundField DataField="ReconResult" HeaderText="Reconciliation Outcome" />
                </Columns>
            </asp:GridView>
        </div>
    </div>

    <!-- Loading Overlay Modal -->
    <div id="loader" style="
        display: none;
        position: fixed;
        top: 0; left: 0;
        width: 100vw; height: 100vh;
        background-color: rgba(0, 0, 0, 0.5);
        z-index: 9999;
        text-align: center;
    ">
        <div style="
            position: fixed;
            top: 50%; left: 50%;
            transform: translate(-50%, -50%);
            background: white;
            padding: 30px;
            border-radius: 10px;
            box-shadow: 0 0 15px rgba(0,0,0,0.3);
            z-index: 9999;
            max-width: 90%;
        ">
            <img src="../images/loading.gif" alt="Please wait..." style="display:block; margin: 0 auto 15px;" />
            <p style="font-family:Arial; font-size:16px; color:#333; margin: 0;">
                Your request is being processed.<br />
                Please wait...
            </p>
        </div>
    </div>
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
