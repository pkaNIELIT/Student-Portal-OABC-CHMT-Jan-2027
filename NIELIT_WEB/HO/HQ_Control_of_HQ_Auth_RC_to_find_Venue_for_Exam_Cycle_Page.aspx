<%@ Page Language="C#" AutoEventWireup="true"
    CodeFile="HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle_Page.aspx.cs"
    Inherits="HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle_Page"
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
    .dsc .actions .btn { padding: 8px 40px; margin: 0 10px; font-weight: bold; cursor: pointer; }
    .dsc .actions .btn:disabled { opacity: 0.45; cursor: not-allowed; }
    .dsc .msg { display: block; margin: 10px 0; font-weight: bold; text-align: center; }
    .dsc .info { display: block; margin: 12px 0; padding: 10px 12px; background: #eef4fb; border: 1px solid #b9cde4; }
    .dsc .on  { color: #1e6a24; font-weight: bold; }
    .dsc .off { color: #8f1d16; font-weight: bold; }
</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
  HQ Control for HQ Authorization For Regional Centers to Find Venues for Exam Cycle Page
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphContents" runat="Server">
<div class="dsc">

    <%-- Top note --%>
    <div class="note">
        <b>Warning</b><br /> This page is for HQ to control the
        <b>HQ Authorization For Regional Centers to Find Venues for Exam Cycle</b> page
        for the <b><asp:Label ID="lblCycle" runat="server" /></b> exam cycle.<br />
        Until HQ enables all the options below, the Enable button on that page remains inactive.<br />
        Click <b>Disable</b> to switch everything off again and withdraw the authorization given to the Regional Centers.
    </div>

    <%-- Control table --%>
    <table class="ctl">
        <tr>
            <th>Option</th>
            <th>Enable</th>
            <th>Disable</th>
        </tr>
        <tr>
            <td class="name">Last Cycle</td>
            <td><asp:RadioButton ID="rbCycleEnable"   runat="server" GroupName="grpCycle"  Text="Enable" /></td>
            <td><asp:RadioButton ID="rbCycleDisable"  runat="server" GroupName="grpCycle"  Text="Disable" /></td>
        </tr>
        <tr>
            <td class="name">Exam Subjects</td>
            <td><asp:RadioButton ID="rbSubjEnable"    runat="server" GroupName="grpSubj"   Text="Enable" /></td>
            <td><asp:RadioButton ID="rbSubjDisable"   runat="server" GroupName="grpSubj"   Text="Disable" /></td>
        </tr>
        <tr>
            <td class="name">Enable Button</td>
            <td><asp:RadioButton ID="rbButtonEnable"  runat="server" GroupName="grpButton" Text="Enable" /></td>
            <td><asp:RadioButton ID="rbButtonDisable" runat="server" GroupName="grpButton" Text="Disable" /></td>
        </tr>
    </table>

    <%-- Enable works only when all 3 options above are Enabled; Disable resets everything to 0 --%>
    <div class="actions">
        <asp:Button ID="btnEnable" runat="server" Text="Enable" CssClass="btn"
            OnClick="btnEnable_Click" CausesValidation="false" />
        <asp:Button ID="btnDisable" runat="server" Text="Disable" CssClass="btn"
            OnClick="btnDisable_Click" CausesValidation="false"
            OnClientClick="return confirm('This will disable all the options and withdraw the Regional Centers authorization. Continue?');" />
    </div>

    <asp:Label ID="lblMsg" runat="server" CssClass="msg" Visible="false" />
    <asp:Label ID="lblStatus" runat="server" CssClass="info" />

    <%-- Bottom note --%>
    <div class="note">
        <b>Key Note:</b> The Enable button below works only if all three options &ndash;
        Last Cycle, Exam Subjects and Enable Button &ndash; are set to Enable.
    </div>

</div>

<script type="text/javascript">
    // Enable button is active only when all 3 radios are on "Enable"
    var enRadios = [
        document.getElementById('<%= rbCycleEnable.ClientID %>'),
        document.getElementById('<%= rbSubjEnable.ClientID %>'),
        document.getElementById('<%= rbButtonEnable.ClientID %>')
    ];
    var allRadios = enRadios.concat([
        document.getElementById('<%= rbCycleDisable.ClientID %>'),
        document.getElementById('<%= rbSubjDisable.ClientID %>'),
        document.getElementById('<%= rbButtonDisable.ClientID %>')
    ]);
    function refreshEnableBtn() {
        var all = enRadios[0].checked && enRadios[1].checked && enRadios[2].checked;
        document.getElementById('<%= btnEnable.ClientID %>').disabled = !all;
    }
    for (var i = 0; i < allRadios.length; i++) allRadios[i].onclick = refreshEnableBtn;
    refreshEnableBtn();
</script>
</asp:Content>
