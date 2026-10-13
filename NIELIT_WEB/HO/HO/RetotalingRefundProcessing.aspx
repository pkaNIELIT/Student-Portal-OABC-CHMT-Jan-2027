<%@ Page Language="C#" AutoEventWireup="true" CodeFile="RetotalingRefundProcessing.aspx.cs" Inherits="HO_RetotalingRefundProcessing" MasterPageFile="~/MasterPages/main.master" Title="Re-Totaling & Disclosure Refund Processing" %>

<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    <asp:Label ID="lblHeading" runat="server" Text="Re-Totaling & Disclosure Multi-Payment Refund Processing"></asp:Label>
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <script type="text/javascript">
        function showRefundLoader() {
            if (document.getElementById("loader")) {
                document.getElementById("loader").style.display = "block";
            }
            return true;
        }
    </script>

    <!-- Selection Filters Table -->
    <table class="sample2" id="tbls2" runat="server" cellpadding="0" cellspacing="0" width="100%">
        <tr>
            <td style="width: 33%;" valign="top">
                <asp:Label ID="lblCourseCatHeading" runat="server" SkinID="CaptionLabel" Text="Course Category <b class='mandatory'>*</b>">
                </asp:Label>
            </td>
            <td style="width: 33%;" valign="top">
                <asp:Label ID="lblCourseHeading" runat="server" SkinID="CaptionLabel" Text="Course Name <b class='mandatory'>*</b>">
                </asp:Label>
            </td>
            <td style="width: 34%;" valign="top">
                <asp:Label ID="lblExamCycleHeading" runat="server" SkinID="CaptionLabel" Text="Exam Cycle <b class='mandatory'>*</b>">
                </asp:Label>
            </td>
        </tr>
        <tr class="even">
            <td style="width: 33%;" valign="top">
                <asp:DropDownList ID="ddlCourseCategory" runat="server" SkinID="ddl250" AutoPostBack="true" OnSelectedIndexChanged="ddlCourseCategory_SelectedIndexChanged">
                </asp:DropDownList>
            </td>
            <td style="width: 33%;" valign="top">
                <asp:DropDownList ID="ddlCourseName" runat="server" SkinID="ddl250" AutoPostBack="true" OnSelectedIndexChanged="ddlCourseName_SelectedIndexChanged">
                </asp:DropDownList>
            </td>
            <td style="width: 34%;" valign="top">
                <asp:DropDownList ID="ddlExamCycle" runat="server" SkinID="ddl250" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed">
                </asp:DropDownList>
            </td>
        </tr>
    </table>

    <div style="text-align: right; margin-top: 12px; margin-bottom: 15px;">
        <asp:Button ID="btnRunReconciliationEngine" runat="server" Text="Run Refund & Settlement process" OnClick="btnRunReconciliationEngine_Click" OnClientClick="return showRefundLoader();" />
        &nbsp;&nbsp;
        <asp:Button ID="btnExportBilldesk" runat="server" Text="Download Billdesk refund file (.txt)" OnClick="btnExportBilldesk_Click" />
        &nbsp;&nbsp;
        <asp:Button ID="btnExportICICI" runat="server" Text="Download ICICI refund file (.txt)" OnClick="btnExportICICI_Click" />
    </div>

    <!-- Summary / KPI Panel -->
    <div style="margin-top: 15px;">
        <div style="margin-bottom: 10px;">
            <asp:Label ID="lblMessage" runat="server" Font-Bold="true" EnableViewState="false"></asp:Label>
        </div>
        <table class="sample3" id="tblKpiSummary" runat="server" visible="false" style="width: 100%; text-align: left" border="0" cellpadding="2" cellspacing="1">
            <tr class="head1">
                <td align="left" colspan="2" width="100%">
                    Multi-Payment Refund Summary
                </td>
            </tr>
            <tr class="gdrow1">
                <td width="35%">
                    Multiple paid applications for refund
                </td>
                <td width="65%">
                    <asp:Label ID="lblKpiTotalDiscarded" runat="server" Font-Bold="true" Text="0"></asp:Label>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td>
                    Total Refundable Amount (&#8377;)
                </td>
                <td>
                    <asp:Label ID="lblKpiRefundAmount" runat="server" Font-Bold="true" ForeColor="Red" Text="0.00"></asp:Label>
                </td>
            </tr>
        </table>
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
