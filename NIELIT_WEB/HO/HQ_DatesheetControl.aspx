<%@ Page Language="C#" AutoEventWireup="true"
    CodeFile="HQ_DatesheetControl.aspx.cs"
    Inherits="HQ_DatesheetControl"
    MasterPageFile="~/MasterPages/MyInfo.master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
<style type="text/css">
    .dsc { padding: 12px; }
    .dsc .note { margin: 10px 0; padding: 10px 14px; background: #fff8e1; border: 1px solid #e0c36a; border-left: 5px solid #e0a800; line-height: 1.6; }
    .dsc .ctl { border-collapse: collapse; margin: 26px auto; width: 80%; }
    .dsc .ctl th { background: #003366; color: #fff; border: 2px solid #003366; padding: 10px; text-align: center; }
    .dsc .ctl td { border: 2px solid #003366; padding: 12px 10px; text-align: center; }
    .dsc .ctl td.name { text-align: left; font-weight: bold; width: 46%; }
    .dsc .ctl td label { margin-left: 6px; font-weight: bold; cursor: pointer; }
    .dsc .ctl input[type=radio] { transform: scale(1.3); cursor: pointer; }
    .dsc .actions { text-align: center; margin: 10px 0 18px; }
    .dsc .actions .btn-enable { padding: 8px 40px; font-weight: bold; cursor: pointer; }
    .dsc .msg { display: block; margin: 10px 0; font-weight: bold; text-align: center; }
    .dsc .info { display: block; margin: 12px 0; padding: 10px 12px; background: #eef4fb; border: 1px solid #b9cde4; }
    .dsc .on  { color: #1e6a24; font-weight: bold; }
    .dsc .off { color: #8f1d16; font-weight: bold; }
</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
  HQ Control for Date Sheet Upload Page
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphContents" runat="Server">
<div class="dsc">

    <%-- Top note --%>
    <div class="note">
        <b>Note:</b> Use this page to Enable / Disable the options on the
        <b>HQ Authorization For Regional Centers to Find Venues</b> page for the
        <b><asp:Label ID="lblCycle" runat="server" /></b> exam cycle.<br />
        Select Enable or Disable against each option and click the Enable button to save.
    </div>

    <%-- Control table --%>
    <table class="ctl">
        <tr>
            <th>Option</th>
            <th>Enable</th>
            <th>Disable</th>
        </tr>
        <tr>
            <td class="name">Exam Last Cycle</td>
            <td><asp:RadioButton ID="rbCycleEnable"   runat="server" GroupName="grpCycle"   Text="Enable" /></td>
            <td><asp:RadioButton ID="rbCycleDisable"  runat="server" GroupName="grpCycle"   Text="Disable" /></td>
        </tr>
        <tr>
            <td class="name">Exam Subjects</td>
            <td><asp:RadioButton ID="rbSubjEnable"    runat="server" GroupName="grpSubj"    Text="Enable" /></td>
            <td><asp:RadioButton ID="rbSubjDisable"   runat="server" GroupName="grpSubj"    Text="Disable" /></td>
        </tr>
        <tr>
            <td class="name">Enable Button</td>
            <td><asp:RadioButton ID="rbButtonEnable"  runat="server" GroupName="grpButton"  Text="Enable" /></td>
            <td><asp:RadioButton ID="rbButtonDisable" runat="server" GroupName="grpButton"  Text="Disable" /></td>
        </tr>
    </table>

    <%-- Save button --%>
    <div class="actions">
        <asp:Button ID="btnEnable" runat="server" Text="Enable" CssClass="btn-enable"
            OnClick="btnEnable_Click" CausesValidation="false" />
    </div>

    <asp:Label ID="lblMsg" runat="server" CssClass="msg" Visible="false" />
    <asp:Label ID="lblStatus" runat="server" CssClass="info" />

    <%-- Bottom note --%>
   

</div>
</asp:Content>
