<%@ Page Language="C#" AutoEventWireup="true"
    CodeFile="HQ_DatesheetUpload.aspx.cs"
    Inherits="HQ_DatesheetUpload"
    MasterPageFile="~/MasterPages/MyInfo.master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
<style type="text/css">
    .dsu { padding: 12px; }
    .dsu .msg { display: block; margin: 14px 0 6px; font-weight: bold; text-align: center; }
    .dsu .top { border-collapse: separate; border-spacing: 18px 4px; margin: 0 auto; }
    .dsu .top td { text-align: center; vertical-align: bottom; }
    .dsu .top .lbl { font-weight: bold; padding-bottom: 4px; }
    .dsu .info { display: block; margin: 12px 0; padding: 10px 12px; background: #eef4fb; border: 1px solid #b9cde4; }
    .dsu .on  { color: #1e6a24; font-weight: bold; }
    .dsu .off { color: #8f1d16; font-weight: bold; }
    .dsu .levels { border-collapse: separate; border-spacing: 18px 0; margin: 22px auto; }
    .dsu .levels th { border: 2px solid #003366; background: #003366; color: #fff; padding: 14px 10px; width: 150px; text-align: center; vertical-align: middle; }
    .dsu .levels td { border: 2px solid #003366; border-top: 0; padding: 14px 10px; text-align: center; }
    .dsu .levels input[type=checkbox] { transform: scale(1.6); cursor: pointer; }
    .dsu .actions { text-align: center; margin-top: 10px; }
    .dsu .actions .btn-enable { padding: 8px 40px; font-weight: bold; cursor: pointer; }
    .dsu .pdf { text-align: center; margin-top: 14px; }
</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Enable RC Venue Entry &amp; Date Sheet
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphContents" runat="Server">
<div class="dsu">

    <%-- Exam Month / Exam Year fixed to January 2027; Last Cycle = how many previous cycles (max 4) --%>
    <table class="top">
        <tr>
            <td class="lbl">Exam Month</td>
            <td class="lbl">Exam Year</td>
            <td class="lbl">Last Cycle</td>
        </tr>
        <tr>
            <td><asp:TextBox ID="txtExamMonth" runat="server" ReadOnly="true" Width="150px" /></td>
            <td><asp:TextBox ID="txtExamYear" runat="server" ReadOnly="true" Width="100px" /></td>
            <td><asp:DropDownList ID="ddlLastCycle" runat="server" Width="150px" /></td>
        </tr>
    </table>

    <asp:Label ID="lblMsg" runat="server" CssClass="msg" Visible="false" />

    <asp:Label ID="lblStatus" runat="server" CssClass="info" />

    <%-- Levels (Course_ID 1, 2, 3, 4, 1213) --%>
    <table class="levels">
        <tr>
            <th>IT Course</th>
            <th>PG Diploma in IOT</th>
            <th>B Level</th>
            <th>C Level Test</th>
            <th>CHM-T<br />(Computer Hardware Maintenance-Technician)</th>
        </tr>
        <tr>
            <td><asp:CheckBox ID="chkLevelO" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelA" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelB" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelC" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelT" runat="server" Checked="true" /></td>
        </tr>
    </table>

    <div class="actions">
        <asp:Button ID="btnEnable" runat="server" Text="Enable" CssClass="btn-enable"
            OnClick="btnEnable_Click" CausesValidation="false" />
    </div>

    <%-- Put the PDF at ~/Documents/Datesheet.pdf (or change NavigateUrl) --%>
    <div class="pdf">
        <asp:HyperLink ID="lnkDatesheetPdf" runat="server" Target="_blank"
            NavigateUrl="~/Documents/Datesheet.pdf">View Date Sheet (PDF)</asp:HyperLink>
    </div>

</div>
</asp:Content>
