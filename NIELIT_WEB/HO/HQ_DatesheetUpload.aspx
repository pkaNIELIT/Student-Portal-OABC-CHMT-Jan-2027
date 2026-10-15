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
    .dsu .levels { border-collapse: separate; border-spacing: 18px 0; margin: 22px auto; }
    .dsu .levels th { border: 2px solid #003366; background: #003366; color: #fff; padding: 14px 10px; min-width: 110px; text-align: center; }
    .dsu .levels td { border: 2px solid #003366; border-top: 0; padding: 14px 10px; text-align: center; }
    .dsu .levels input[type=checkbox] { transform: scale(1.6); cursor: pointer; }
    .dsu .actions { text-align: center; margin-top: 10px; }
    .dsu .actions .btn-enable { padding: 8px 40px; font-weight: bold; cursor: pointer; }
    .dsu .note { text-align: center; margin-top: 14px; font-weight: bold; }
    .dsu .pdf { text-align: center; margin-top: 6px; }
</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Enable RC Venue Entry &amp; Date Sheet
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphContents" runat="Server">
    <div class="dsu">

    <%-- Exam Month / Exam Year (pre-filled with latest from Exam table) --%>
    <table class="top">
        <tr>
            <td class="lbl">Exam Month</td>
            <td class="lbl">Exam Year</td>
        </tr>
        <tr>
            <td><asp:DropDownList ID="ddlExamMonth" runat="server" Width="150px" /></td>
            <td><asp:DropDownList ID="ddlExamYear" runat="server" Width="100px" /></td>
        </tr>
    </table>

    <%-- All levels pre-ticked --%>
    <table class="levels">
        <tr>
            <th>O Level</th>
            <th>A Level</th>
            <th>B Level</th>
            <th>C Level</th>
            <th>T Level</th>
        </tr>
        <tr>
            <td><asp:CheckBox ID="chkLevelO" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelA" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelB" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelC" runat="server" Checked="true" /></td>
            <td><asp:CheckBox ID="chkLevelT" runat="server" Checked="true" /></td>
        </tr>
    </table>

    <%-- Enable button (no popup) --%>
    <div class="actions">
        <asp:Button ID="btnEnable" runat="server" Text="Enable" CssClass="btn-enable"
            OnClick="btnEnable_Click" CausesValidation="false" />
    </div>

    <%-- Single message showing the data entered --%>
    <asp:Label ID="lblMsg" runat="server" CssClass="msg" Visible="false" />

    <%-- Note + PDF link --%>
    <div class="note">Note: Instruction PDF</div>
    <div class="pdf">
        <asp:HyperLink ID="lnkInstructionPdf" runat="server" Target="_blank"
            NavigateUrl="~/Documents/Instruction.pdf">Instruction PDF</asp:HyperLink>
    </div>

</div>
</asp:Content>
