<%@ Page Language="C#" AutoEventWireup="true"
    CodeFile="HQ_DatesheetUpload.aspx.cs"
    Inherits="HQ_DatesheetUpload"
    MasterPageFile="~/MasterPages/MyInfo.master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
<style type="text/css">
    .dsu { padding: 12px; }
    .dsu .msg { display: block; margin: 14px 0 6px; font-weight: bold; text-align: center; }
    .dsu .top { border-collapse: separate; border-spacing: 18px 4px; margin: 10px auto 0; }
    .dsu .top td { text-align: center; vertical-align: bottom; }
    .dsu .top .lbl { font-weight: bold; padding-bottom: 4px; }
    .dsu .info { display: block; margin: 12px 0; padding: 10px 12px; background: #eef4fb; border: 1px solid #b9cde4; }
    .dsu .on  { color: #1e6a24; font-weight: bold; }
    .dsu .off { color: #8f1d16; font-weight: bold; }

    /* Fixed (locked) fields: Exam Month, Exam Year, Last Cycle */
    .dsu .fixed { background: #e9ecef !important; color: #003366 !important; font-weight: bold; text-align: center;
                  border: 1px solid #9aa5b1; padding: 5px 6px; cursor: not-allowed; pointer-events: none;
                  -webkit-appearance: none; -moz-appearance: none; appearance: none; opacity: 1; }

    .dsu .levels { border-collapse: separate; border-spacing: 18px 0; margin: 22px auto; }
    .dsu .levels th { border: 2px solid #003366; background: #003366; color: #fff; padding: 14px 10px; width: 150px; text-align: center; vertical-align: middle; }
    .dsu .levels td { border: 2px solid #003366; border-top: 0; padding: 14px 10px; text-align: center; }
    .dsu .levels input[type=checkbox] { transform: scale(1.6); cursor: not-allowed; pointer-events: none; }
    .dsu .actions { text-align: center; margin-top: 10px; }
    .dsu .actions .btn-enable { padding: 8px 40px; font-weight: bold; cursor: pointer; }
    .dsu .note { margin: 6px 0 4px; padding: 10px 14px; background: #fff8e1; border: 1px solid #e0c36a; border-left: 5px solid #e0a800; line-height: 1.6; }

    /* Caution pop-up */
    .cx-overlay { display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%;
                  background: rgba(0,0,0,0.6); z-index: 9999; }
    .cx-box { position: absolute; top: 50%; left: 50%; transform: translate(-50%, -50%);
              width: 620px; max-width: 92%; background: #fff; border: 4px solid #b71c1c;
              box-shadow: 0 8px 30px rgba(0,0,0,0.5); }
    .cx-head { background: #b71c1c; color: #fff; font-size: 30px; font-weight: bold; text-align: center;
               padding: 14px; letter-spacing: 3px; text-transform: uppercase; }
    .cx-body { padding: 24px 28px; font-size: 17px; font-weight: bold; line-height: 1.6; text-align: justify; color: #222; }
    .cx-foot { text-align: center; padding: 0 0 24px; }
     .cx-foot .cx-btn { width: 130px; height: 42px; box-sizing: border-box; padding: 0; margin: 0 14px; font-size: 16px; font-weight: bold; cursor: pointer; vertical-align: middle; }
</style>
<script type="text/javascript">
    function showCaution() {
        document.getElementById('cxOverlay').style.display = 'block';
        return false;   // stop the direct postback; the OK button does the real work
    }
    function hideCaution() {
        document.getElementById('cxOverlay').style.display = 'none';
        return false;
    }
</script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
  HQ Authorization For Regional Centers to Find Venues for Exam Cycle 
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphContents" runat="Server">
<div class="dsu">

    <%-- 1. Note --%>
    <div class="note">
        <b>Note:</b> This page is for HQ to authorize Regional Centers to start finding venues for the exam cycle below.
        For more details, click on this
        <asp:HyperLink ID="lnkDatesheetPdf" runat="server" Target="_blank"
            NavigateUrl="~/Documents/InstructionManual.pdf">Instruction Manual</asp:HyperLink>.
    </div>

    <%-- 2. Levels (Course_ID 1, 2, 3, 4, 1213) - permanently ticked and locked --%>
    <table class="levels">
        <tr>
            <th>IT Course</th>
            <th>PG Diploma in IOT</th>
            <th>B Level</th>
            <th>C Level Test</th>
            <th>CHM-T<br />(Computer Hardware Maintenance-Technician)</th>
        </tr>
        <tr>
            <td><asp:CheckBox ID="chkLevelO" runat="server" Checked="true" Enabled="false" /></td>
            <td><asp:CheckBox ID="chkLevelA" runat="server" Checked="true" Enabled="false" /></td>
            <td><asp:CheckBox ID="chkLevelB" runat="server" Checked="true" Enabled="false" /></td>
            <td><asp:CheckBox ID="chkLevelC" runat="server" Checked="true" Enabled="false" /></td>
            <td><asp:CheckBox ID="chkLevelT" runat="server" Checked="true" Enabled="false" /></td>
        </tr>
    </table>

    <%-- 3. Exam Month / Exam Year / Last Cycle are fixed and cannot be changed by the user --%>
    <table class="top">
        <tr>
            <td class="lbl">Exam Month</td>
            <td class="lbl">Exam Year</td>
            <td class="lbl">Last Cycle</td>
        </tr>
        <tr>
            <td><asp:TextBox ID="txtExamMonth" runat="server" ReadOnly="true" Enabled="false" CssClass="fixed" Width="150px" /></td>
            <td><asp:TextBox ID="txtExamYear" runat="server" ReadOnly="true" Enabled="false" CssClass="fixed" Width="100px" /></td>
            <td><asp:DropDownList ID="ddlLastCycle" runat="server" Enabled="false" CssClass="fixed" Width="150px" /></td>
        </tr>
    </table>

    <%-- 4. Enable only opens the caution pop-up; the OK button in the pop-up does the actual save --%>
    <div class="actions">
        <asp:Button ID="btnEnable" runat="server" Text="Enable" CssClass="btn-enable"
            OnClientClick="return showCaution();" CausesValidation="false" UseSubmitBehavior="false" />
    </div>

    <%-- Status / result messages (below the Enable button) --%>
    <asp:Label ID="lblStatus" runat="server" CssClass="info" />
    <asp:Label ID="lblMsg" runat="server" CssClass="msg" Visible="false" />

    <%-- Caution pop-up --%>
    <div id="cxOverlay" class="cx-overlay">
        <div class="cx-box">
            <div class="cx-head">Caution</div>
            <div class="cx-body">
                You are about to enable the Regional Centre (RC) to identify and submit examination venue details for the selected courses under the July 2026 Examination Cycle.

                Please verify the examination cycle and selected courses carefully before proceeding.

                Click OK to confirm and enable the RC to find examination venues for the selected courses.

                Click Clear to clear your current selection.

                Click Cancel if the examination cycle or course selection is incorrect. In this case, contact the concerned official and request them to declare the results and publish them on the Student Portal. Once the results are published, the next examination cycle will be made available.

                Proceed only after verifying that the July 2026 cycle is the correct examination cycle for the selected courses.
            </div>
            <div class="cx-foot">
                <asp:Button ID="btnOk" runat="server" Text="OK" CssClass="cx-btn"
                    OnClick="btnOk_Click" CausesValidation="false" />
                <input type="button" id="btnClear" value="Clear" class="cx-btn" onclick="return hideCaution();" />
            </div>
        </div>
    </div>

</div>
</asp:Content>
