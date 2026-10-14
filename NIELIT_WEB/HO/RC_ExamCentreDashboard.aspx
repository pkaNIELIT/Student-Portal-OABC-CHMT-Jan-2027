<%@ Page Language="C#" AutoEventWireup="true" CodeFile="RC_ExamCentreDashboard.aspx.cs"
    Inherits="RC_ExamCentreDashboard" MasterPageFile="~/MasterPages/MyInfo.master" Debug="true" %>

<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Exam Centre Identification &mdash;<asp:Literal ID="litRCName" runat="server" />
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <script type="text/javascript" language="javascript">
        function copyConsentLink(btn) {
            var boxes = document.querySelectorAll("input[id$='txtConsentLink']");
            if (boxes.length === 0) return;
            var input = boxes[0];
            input.select();
            input.setSelectionRange(0, 99999);
            navigator.clipboard.writeText(input.value).then(function () {
                var statusLabels = document.querySelectorAll("span[id$='lblCopyStatus']");
                if (statusLabels.length > 0) { statusLabels[0].style.display = 'block'; }
            });
        }
        function showConsentModal() {
            document.getElementById('consentOverlay').style.display = 'block';
        }
        function closeConsentModal() {
            document.getElementById('consentOverlay').style.display = 'none';
        }
        window.onload = function () {
            var flagBoxes = document.querySelectorAll("input[id$='hdnShowConsentPopup']");
            if (flagBoxes.length > 0 && flagBoxes[0].value === '1') {
                showConsentModal();
                flagBoxes[0].value = '0';
            }
        };
    </script>

    <style type="text/css">
        /* =====================================================================
           RC Exam Centre Dashboard - NIELIT portal theme
           navy #12304d  |  steel blue #2a5d86  |  light blue #8fb4d3
           label grey-blue #d3dde6  |  pale rows #e9f0f5  |  border #9aaebf
           ===================================================================== */
        .rcx { font-family: Arial, Helvetica, sans-serif; font-size: 13px; color: #1c2b39; line-height: 1.4; }
        .rcx *, .rcx *:before, .rcx *:after { box-sizing: border-box; }

        /* ---- reset: the site theme can float / widen caption labels; keep them in normal flow ---- */
        .rcx span, .rcx label { float: none !important; }
        .rcx .rc-panel-title span, .rcx .rc-form-title span, .rcx .field > span,
        .rcx [id$="lblActiveCityCode"], .rcx [id$="lblPrevCityCode"], .rcx [id$="lblPriorityCity"] { width: auto !important; }
        .rcx .rc-panel-title, .rcx .rc-form-title { display: flow-root; clear: both; }
        .rcx .rc-filter, .rcx .rc-form-grid { clear: both; }
        .rcx .table-scroll { display: block; clear: both; width: 100%; max-width: 100%; }

        /* ---- how-to strip ---- */
        .rc-steps { list-style: none; margin: 0 0 12px; padding: 0; display: flex; flex-wrap: wrap; gap: 8px; counter-reset: st; }
        .rc-steps li { counter-increment: st; background: #eef3f7; border: 1px solid #c5d5e2; border-radius: 3px;
                       padding: 6px 10px 6px 8px; font-size: 12px; color: #14344f; }
        .rc-steps li:before { content: counter(st); display: inline-block; width: 18px; height: 18px; line-height: 18px; text-align: center;
                       margin-right: 6px; border-radius: 50%; background: #2a5d86; color: #fff; font-weight: bold; font-size: 11px; }

        /* ---- filter bar ---- */
        .rc-filter { display: flex; flex-wrap: wrap; align-items: flex-end; gap: 12px 16px; padding: 12px 14px; margin-bottom: 14px;
                     background: #eef3f7; border: 1px solid #cdd8e2; border-top: 3px solid #2a5d86; }
        .rc-filter .field { min-width: 150px; }
        .rc-filter .field > span { display: block; margin-bottom: 4px; font-weight: bold; color: #14344f; }

        /* ---- section titles (blue gradient bar, like the portal menu) ---- */
        .rc-panel-title { margin: 16px 0 10px; padding: 9px 14px; border: 1px solid #0e3556; border-radius: 3px 3px 0 0;
                          background: linear-gradient(#3a6f9c, #153b5c); }
        .rc-panel-title span { color: #fff !important; font-weight: bold; font-size: 14px; }
        .rc-form-title { margin: 18px 0 8px; padding: 7px 12px; background: #d3dde6; border: 1px solid #9aaebf; color: #14344f; font-weight: bold; }
        .rc-form-title span { color: #14344f !important; font-weight: bold; }

        /* ---- messages ---- */
        .rcx [id$="lblSendLinkMsg"], .rcx [id$="lblNoData"], .rcx [id$="lblNoVenues"],
        .rcx [id$="lblNoPrevCentres"], .rcx [id$="lblPriorityMsg"] {
            display: block; margin: 8px 0; padding: 9px 12px; background: #eef3f7; border: 1px solid #cdd8e2; border-left: 4px solid #2a5d86; }

        /* ---- grids / tables ---- */
        .table-scroll { overflow-x: auto; -webkit-overflow-scrolling: touch; margin-bottom: 12px; border: 1px solid #b9c9d6; background: #fff; }
        .rcx table.sample2 { width: 100%; border-collapse: collapse; background: #fff; }
        .rcx table.sample2 th { padding: 8px 6px; color: #fff; font-weight: bold; font-size: 12px; text-align: center; vertical-align: middle;
                                 border: 1px solid #1f4d75; text-shadow: 0 1px 0 rgba(0,0,0,.35);
                                 background: linear-gradient(#8fb4d3, #2a5d86); }
        .rcx table.sample2 td { padding: 7px 6px; border: 1px solid #c3d1dc; vertical-align: middle; font-size: 12.5px; word-wrap: break-word; }
        .rcx table.sample2 tr:nth-child(odd) td  { background: #f7fafc; }
        .rcx table.sample2 tr:nth-child(even) td { background: #e9f0f5; }
        .rcx table.sample2 tr:hover td { background: #dbe8f2; }
        .rcx table.sample2 tr:first-child:hover th { background: inherit; }
        .rcx .t-venues table.sample2 { min-width: 0; width: 100%; table-layout: auto; }
        .rcx .t-venues table.sample2 th, .rcx .t-venues table.sample2 td { padding: 5px 3px; font-size: 11.5px; }
        .rcx .t-venues th:nth-child(5), .rcx .t-venues td:nth-child(5) { min-width: 84px; word-break: break-all; }    /* long e-mail: wraps */
        .rcx .t-venues .pdf-na { white-space: normal; text-align: center; }
        .rcx .t-city table.sample2, .rcx .t-prev table.sample2 { min-width: 520px; }
        .rcx .t-venues .col-center { text-align: center; }
        .rcx .t-venues .col-left { text-align: left; }
        .rcx .t-city td, .rcx .t-venues td:nth-child(n+10) { text-align: center; }

        /* ---- action links inside grids = small pill buttons ---- */
        .rcx .t-venues td a, .rcx .t-prev td a, .rcx .t-city td a {
            display: inline-block; margin: 2px 0; padding: 3px 10px; border: 1px solid #2a5d86; border-radius: 12px;
            background: #fff; color: #1f4d75; font-size: 11.5px; font-weight: bold; text-decoration: none; white-space: nowrap; }
        .rcx .t-venues td a { white-space: normal; padding: 3px 6px; max-width: 100%; }
        .rcx .t-venues table.sample2 th { font-size: 11px; }
        .rcx .t-venues td a:hover, .rcx .t-prev td a:hover, .rcx .t-city td a:hover { background: #2a5d86; color: #fff; }
        /* ---- the 3 buttons under "Venues" (city grid): View / Add Venues, Previous Venues, Set Priority ---- */
        .rcx .t-city td br { display: none; }
        .rcx .t-city td:last-child { width: 200px; padding: 8px 10px; }
        .rcx .t-city td a {
            display: block; width: 100%; max-width: 190px; margin: 6px auto; padding: 8px 12px;
            border: 1px solid transparent; border-radius: 4px; text-align: center; text-decoration: none;
            font-size: 12.5px; font-weight: bold; line-height: 1.2; white-space: nowrap; cursor: pointer;
            box-shadow: 0 1px 2px rgba(0,0,0,.28); transition: transform .08s ease, box-shadow .08s ease, filter .12s ease; }
        .rcx .t-city td a:hover { transform: translateY(-1px); box-shadow: 0 3px 6px rgba(0,0,0,.30); filter: brightness(1.08); }
        .rcx .t-city td a:active { transform: translateY(0); box-shadow: inset 0 2px 3px rgba(0,0,0,.35); filter: brightness(.95); }
        /* main action: navy */
        .rcx .t-city td a[id$="btnToggle"], .rcx .t-city td a[id$="btnToggle"]:hover {
            color: #fff !important; border-color: #0e3556; text-shadow: 0 1px 0 rgba(0,0,0,.35);
            background: linear-gradient(#3a6f9c, #153b5c); }
        /* secondary: light */
        .rcx .t-city td a[id$="btnPrevCentres"], .rcx .t-city td a[id$="btnPrevCentres"]:hover {
            color: #14344f !important; border-color: #9aaebf; background: linear-gradient(#ffffff, #d3dde6); }
        /* priority: teal */
        .rcx .t-city td a[id$="btnSetPriority"], .rcx .t-city td a[id$="btnSetPriority"]:hover {
            color: #fff !important; border-color: #1b5e63; text-shadow: 0 1px 0 rgba(0,0,0,.35);
            background: linear-gradient(#3b9aa0, #1f6f76); }
        .rcx .t-venues td a[id$="lnkSendLink"] { border-color: #2e7d32; color: #2e7d32; }
        .rcx .t-venues td a[id$="lnkSendLink"]:hover { background: #2e7d32; color: #fff; }
        .rcx .t-venues td a.lnkSendLink-sent { border-color: #c62828; color: #c62828; }
        .rcx .t-venues td a.lnkSendLink-sent:hover { background: #c62828; color: #fff; }

        /* ---- STATUS button: red "Inactive" (venue is active) / green "Active" (venue is inactive) ---- */
        .rcx .t-venues td a.btn-status {
            display: inline-block; min-width: 72px; padding: 5px 12px; border: 1px solid transparent; border-radius: 4px;
            text-align: center; font-size: 11.5px; font-weight: bold; line-height: 1.2; white-space: nowrap; cursor: pointer;
            color: #fff !important; text-shadow: 0 1px 0 rgba(0,0,0,.35); box-shadow: 0 1px 2px rgba(0,0,0,.28);
            transition: filter .12s ease, transform .08s ease, box-shadow .08s ease; }
        .rcx .t-venues td a.btn-status:hover { filter: brightness(1.1); transform: translateY(-1px); box-shadow: 0 3px 6px rgba(0,0,0,.30); }
        .rcx .t-venues td a.btn-status:active { transform: translateY(0); box-shadow: inset 0 2px 3px rgba(0,0,0,.35); }
        .rcx .t-venues td a.btn-deactivate, .rcx .t-venues td a.btn-deactivate:hover { border-color: #8f1d16; background: linear-gradient(#e2574c, #b3261e); }
        .rcx .t-venues td a.btn-activate,   .rcx .t-venues td a.btn-activate:hover   { border-color: #1e6a24; background: linear-gradient(#4fb35a, #2e7d32); }
        /* an inactive venue row is greyed out */
        .rcx table.sample2 tr.row-inactive td { background: #f1f1f1 !important; color: #7a7a7a !important; }
        .rcx table.sample2 tr.row-inactive .pdf-na { opacity: .7; }
        .rcx .pri-wrap { overflow-x: auto; }

        /* ---- PDF column ---- */
        .pdf-cell { display: inline-block; white-space: nowrap; }
        .rcx input.pdf-icon { width: 20px; height: 20px; vertical-align: middle; margin-right: 4px; border: 0; padding: 0; background: none; cursor: pointer; }
        .pdf-na { display: inline-block; padding: 2px 8px; border: 1px solid #d3dde6; border-radius: 10px; background: #eef2f6;
                  color: #6b7c8c !important; font-size: 11px; white-space: nowrap; }

        /* ---- form: label above field, 3 / 2 / 1 columns ---- */
        .rc-form-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 14px 18px; padding: 14px;
                        background: #fff; border: 1px solid #cdd8e2; border-top: 0; }
        .rc-form-grid .field > span:first-child { display: block; margin-bottom: 4px; font-weight: bold; font-size: 12.5px; color: #14344f; }
        .rcx b.mandatory { color: #c62828; }
        .rcx .error, .rcx span.error { display: block; margin-top: 3px; color: #b3261e; font-size: 11.5px; }

        /* ---- inputs ---- */
        .rcx input[type="text"], .rcx select {
            width: 100% !important; max-width: 100%; padding: 7px 8px; border: 1px solid #9aaebf; border-radius: 3px;
            background: #fff; color: #1c2b39; font-size: 13px; }
        .rcx input[type="text"]:focus, .rcx select:focus { outline: none; border-color: #2a5d86; box-shadow: 0 0 0 2px rgba(42,93,134,.25); }
        .rcx input[disabled], .rcx select[disabled] { background: #eef2f6; color: #5b6b7a; }
        .rc-filter select { width: 100% !important; min-width: 130px; }

        /* ---- buttons ---- */
        .rcx input[type="submit"], .rcx input[type="button"] {
            padding: 7px 18px; border: 1px solid #0e3556; border-radius: 3px; cursor: pointer; font-size: 13px; font-weight: bold;
            color: #fff; text-shadow: 0 1px 0 rgba(0,0,0,.35); background: linear-gradient(#8fb4d3, #2a5d86); }
        .rcx input[type="submit"]:hover, .rcx input[type="button"]:hover { background: linear-gradient(#7aa6c9, #1f4d75); }
        .rcx input[type="submit"]:focus-visible, .rcx input[type="button"]:focus-visible,
        .rcx a:focus-visible, .rcx input.pdf-icon:focus-visible { outline: 2px solid #12304d; outline-offset: 2px; }
        .rcx input[id$="btnCancelVenue"], .rcx input[id$="btnClosePrevCentres"], .rcx input[id$="btnClosePriority"],
        #consentOverlay input[value="Close"] {
            color: #14344f; text-shadow: none; border-color: #9aaebf; background: linear-gradient(#f7fafc, #d3dde6); }
        .rc-actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; margin-top: 12px; }

        /* ---- consent-link popup ---- */
        #consentOverlay > div { border-top: 4px solid #2a5d86; box-shadow: 0 8px 30px rgba(0,0,0,.3); }

        /* ---- venue priority (drag & drop / swap) ---- */
        .pri-hint { margin: 8px 0; color: #555; }
        table.pri-table td.pri-cell { white-space: nowrap; }
        .drag-handle { cursor: grab; color: #2a5d86; font-size: 15px; user-select: none; margin-right: 4px; }
        .drag-row { cursor: move; }
        .drag-row.dragging { opacity: 0.4; }
        .drag-row.drop-target td { box-shadow: inset 0 2px 0 #154a75; }
        table.pri-table tr.pri-mover td { background: #fbd5d5 !important; color: #8a1c1c !important; }
        table.pri-table tr.pri-moved td { background: #fff0b3 !important; }
        .swap-box { margin-top: 12px; padding: 9px 12px; background: #eaf2fa; border: 1px solid #cfe1f2; }
        .swap-box input[type="number"] { width: 70px; padding: 4px 6px; }
        .pri-legend { margin-left: 16px; font-size: 11.5px; color: #5c7690; }
        .pri-legend .lg { display: inline-block; width: 12px; height: 12px; border: 1px solid #b8c4cf; vertical-align: middle; margin-right: 3px; }
        .pri-legend .lg-mover { background: #fbd5d5; border-color: #c62828; }
        .pri-legend .lg-moved { background: #fff0b3; border-color: #c88a00; }

        /* ---- responsive ---- */
        @media (max-width: 900px) {
            .rc-form-grid { grid-template-columns: repeat(2, 1fr); }
        }
        @media (max-width: 600px) {
            .rc-form-grid { grid-template-columns: 1fr; }
            .rc-filter .field { flex: 1 1 100%; }
            .rc-filter .field input[type="submit"] { width: 100%; }
            .rc-actions { justify-content: stretch; }
            .rc-actions input { flex: 1 1 45%; }
            .rc-steps li { flex: 1 1 100%; }
        }
        /* ---- small screens: every table row becomes a card, the column name is shown beside each value ---- */
        @media (max-width: 760px) {
            .rcx .rc-stack { overflow-x: visible; border: 0; background: transparent; }
            .rcx .rc-stack table.sample2 { min-width: 0 !important; background: transparent; }
            .rcx .rc-stack table.sample2, .rcx .rc-stack table.sample2 tbody,
            .rcx .rc-stack table.sample2 tr, .rcx .rc-stack table.sample2 td { display: block; width: 100% !important; }
            .rcx .rc-stack table.sample2 tr:first-child { display: none; }          /* header row: the label is repeated inside each cell */
            .rcx .rc-stack table.sample2 tr { margin: 0 0 12px; border: 1px solid #9aaebf; border-radius: 4px; overflow: hidden;
                                              background: #fff; box-shadow: 0 1px 3px rgba(0,0,0,.12); }
            .rcx .rc-stack table.sample2 td { display: flex; align-items: center; justify-content: space-between; gap: 10px;
                                              min-width: 0 !important; padding: 8px 10px; font-size: 12.5px;
                                              text-align: right !important; border: 0; border-bottom: 1px solid #e1e9f0; }
            .rcx .rc-stack table.sample2 td:last-child { border-bottom: 0; }
            .rcx .rc-stack table.sample2 td:before { content: attr(data-label); flex: 0 0 40%; text-align: left; font-weight: bold; color: #14344f; }
            .rcx .t-venues td:nth-child(5) { word-break: normal; overflow-wrap: anywhere; }
            .rcx .t-venues td a, .rcx .t-venues td a.btn-status { white-space: nowrap; }
            .rcx .rc-stack.t-city table.sample2 td:last-child { display: block; padding: 8px 10px; text-align: center !important; }
            .rcx .rc-stack.t-city table.sample2 td:last-child:before { display: block; margin-bottom: 6px; text-align: left; }
            .rcx .rc-panel-title { margin-top: 12px; }
        }
    </style>

    <div class="rcx">

    <ul class="rc-steps">
        <li>Choose Exam Month and Exam Year, then click Show</li>
        <li>Click View / Add Venues for your city</li>
        <li>Fill in the venue details and click Save Venue</li>
        <li>Click Send to email the consent link and OTP to the ES</li>
        <li>When the ES has uploaded the signed form, download it from PDF Download</li>
    </ul>

    <div class="rc-filter">
        <div class="field">
            <asp:Label ID="LabelExamMonth" runat="server" SkinID="CaptionLabel" Text="Exam Month" Font-Bold="true" />
            <asp:DropDownList ID="ddlExamMonth" runat="server">
                <asp:ListItem Text="-- Select --" Value="0" />
                <asp:ListItem Text="January" Value="1" />
                <asp:ListItem Text="July" Value="7" />
            </asp:DropDownList>
        </div>
        <div class="field">
            <asp:Label ID="LabelExamYear" runat="server" SkinID="CaptionLabel" Text="Exam Year" Font-Bold="true" />
            <asp:DropDownList ID="ddlExamYear" runat="server">
                <asp:ListItem Text="-- Select --" Value="0" />
            </asp:DropDownList>
        </div>
        <div class="field">
            <asp:Button ID="btnLoad" runat="server" Text="Show" OnClick="btnLoad_Click" CausesValidation="false" />
        </div>
    </div>

    <asp:Label ID="lblNoData" runat="server" SkinID="CaptionLabel" Text="No city preference data found for this RC." Visible="false" />

    <div id="divGrid" runat="server" class="table-scroll rc-stack t-city">
        <asp:GridView ID="gvCityPreference" runat="server" AutoGenerateColumns="false"
            CssClass="sample2 gv-city" Width="100%" DataKeyNames="pref_id"
            OnRowCommand="gvCityPreference_RowCommand"
            OnRowDataBound="gvCityPreference_RowDataBound">
            <Columns>
                <asp:TemplateField HeaderText="City Code">
                   <%-- <ItemTemplate>
                        <%# Eval("city_code") %>&nbsp;(<%# Eval("city_name") %>)
                    </ItemTemplate>--%>

                     <ItemTemplate>
    <%# Eval("city_name") %>
 </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Per Session (Max) - Last 3 Exams">
                    <ItemTemplate>
                        <%# Eval("PerSessionMaxLast3") %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Per Session (Max) - Current, Filled">
                    <ItemTemplate>
                        <%# Eval("PerSessionMaxCurrent") %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Venues">
                    <ItemTemplate>
                        <asp:LinkButton ID="btnToggle" runat="server"
                            CommandName="ToggleVenues"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="View / Add Venues" CausesValidation="false" /><br />
                        <asp:LinkButton ID="btnPrevCentres" runat="server"
                            CommandName="TogglePrevCentres"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="Previous Venues" CausesValidation ="false" /><br />
                        <asp:LinkButton ID="btnSetPriority" runat="server"
                            CommandName="SetPriority"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="Set Priority" CausesValidation="false" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>

    <asp:Panel ID="phPrevCentresPanel" runat="server" Visible="false">
        <br />
        <div class="rc-panel-title"><asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Previous Venues &mdash; City Code:" />
                    <asp:Label ID="lblPrevCityCode" runat="server" SkinID="CaptionLabel" /></div>

        <div class="table-scroll rc-stack t-prev">
        <asp:GridView ID="gvPrevCentres" runat="server" AutoGenerateColumns="false"
            CssClass="sample2 gv-prev" Width="100%" DataKeyNames="venue_id"
            OnRowCommand="gvPrevCentres_RowCommand"
            OnRowDataBound="gvPrevCentres_RowDataBound">
            <Columns>
                <asp:BoundField HeaderText="ES Name" DataField="es_name" />
                <asp:BoundField HeaderText="ES Phone" DataField="es_phone" />
                <asp:BoundField HeaderText="ES Email" DataField="es_mail" />
                <asp:BoundField HeaderText="Centre Name" DataField="centre_name" />
                <asp:BoundField HeaderText="District" DataField="district_name" />
                <asp:BoundField HeaderText="State" DataField="state_name" />
                <asp:BoundField HeaderText="Exam Cycle" DataField="exam_cycle" />
              <%--  <asp:BoundField HeaderText="Exam Month" DataField="exam_month" />
<asp:BoundField HeaderText="Exam Year" DataField="exam_year" />--%>
                <asp:TemplateField HeaderText="Action">
                    <ItemTemplate>
                        <asp:LinkButton ID="lnkUseCentre" runat="server"
                            CommandName="UsePrevCentre" CommandArgument='<%# Eval("venue_id") %>'
                            Text="Add Venue" CausesValidation ="false" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
        </div>
        <asp:Label ID="lblNoPrevCentres" runat="server" SkinID="CaptionLabel" Text="No previous venues found for this city code." Visible="false" />

        <div class="rc-actions">
            <asp:Button ID="btnClosePrevCentres" runat="server" Text="Close" OnClick="btnClosePrevCentres_Click" CausesValidation="false" />
        </div>
    </asp:Panel>

    <asp:Panel ID="phPriorityPanel" runat="server" Visible="false">
        <br />
        <div class="rc-panel-title"><asp:Label ID="Label15" runat="server" SkinID="CaptionLabel" Text="Set Venue Priority &mdash; Exam City:" />
                    <asp:Label ID="lblPriorityCity" runat="server" SkinID="CaptionLabel" /></div>
        <asp:HiddenField ID="hdnPriCityCode" runat="server" />
        <asp:Label ID="lblPriorityMsg" runat="server" SkinID="CaptionLabel" Font-Bold="true" Visible="false" />
        <asp:Literal ID="litPriorityTable" runat="server" />
        <div class="rc-actions">
            <asp:Button ID="btnClosePriority" runat="server" Text="Close" OnClick="btnClosePriority_Click" CausesValidation="false" />
            <asp:Button ID="btnSavePriority" runat="server" Text="Save Priority" OnClick="btnSavePriority_Click" CausesValidation="false" />
        </div>
    </asp:Panel>

    <asp:Panel ID="phVenuePanel" runat="server" Visible="false">
        <br />
        <div class="rc-panel-title"><asp:Label ID="Label4" runat="server" SkinID="CaptionLabel" Text="Venues for Exam City:" />
                    <asp:Label ID="lblActiveCityCode" runat="server" SkinID="CaptionLabel" /></div>

        <asp:HiddenField ID="hdnPrefId" runat="server" />
        <asp:HiddenField ID="hdnVenueId" runat="server" Value="0" />
        <asp:HiddenField ID="hdnShowConsentPopup" runat="server" Value="0" />
        <asp:HiddenField ID="hdnCityCode" runat="server" />
        <asp:Label ID="lblSendLinkMsg" runat="server" SkinID="CaptionLabel"
    Font-Bold="true" Visible="false" />
  <div class="table-scroll rc-stack t-venues">
  <asp:GridView ID="gvVenues" runat="server" AutoGenerateColumns="false"
    CssClass="sample2 gv-venues" Width="100%" DataKeyNames="venue_id"
    OnRowCommand="gvVenues_RowCommand"
    OnRowDataBound="gvVenues_RowDataBound">
    <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" />
    <RowStyle VerticalAlign="Middle" />
    <AlternatingRowStyle VerticalAlign="Middle" />
    <Columns>

        <asp:BoundField HeaderText="Priority" DataField="pri_text"
            ItemStyle-Width="5%" HeaderStyle-Width="5%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:BoundField HeaderText="Venue Code" DataField="venue_code"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:BoundField HeaderText="ES Name" DataField="es_name"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="Phone" DataField="es_phone"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:BoundField HeaderText="Email" DataField="es_mail"
            ItemStyle-Width="13%" HeaderStyle-Width="13%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="Venue Name" DataField="centre_name"
            ItemStyle-Width="11%" HeaderStyle-Width="11%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="Tentative Capacity By RC" DataField="Tent_Capacity"
            ItemStyle-Width="6%" HeaderStyle-Width="6%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:ButtonField ButtonType="Link" Text="Edit" CommandName="EditVenue"
            HeaderText="Edit"
            ItemStyle-Width="5%" HeaderStyle-Width="5%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <%-- STATUS: active venue = red "Inactive" button, inactive venue = green "Active" button (text / colour set in gvVenues_RowDataBound) --%>
        <asp:TemplateField HeaderText="Status"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:LinkButton ID="lnkStatus" runat="server" Text="Inactive" CssClass="btn-status btn-deactivate"
                    CommandName="ToggleStatus" CommandArgument='<%# Container.DataItemIndex %>' CausesValidation="false" />
            </ItemTemplate>
        </asp:TemplateField>

        <asp:TemplateField HeaderText="Send"
            ItemStyle-Width="6%" HeaderStyle-Width="6%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:LinkButton ID="lnkSendLink" runat="server"
                    Text="Send"
                    CssClass="lnkSendLink"
                    CommandName="SendLink"
                    CommandArgument='<%# Container.DataItemIndex %>'
                    CausesValidation="false"
                    OnClientClick="return confirm('Send consent link by Email and SMS?');" />
            </ItemTemplate>
        </asp:TemplateField>

        <%-- Signed consent PDF uploaded by the ES: PDF icon + "Download" when uploaded, otherwise "Not available" --%>
        <asp:TemplateField HeaderText="PDF Download"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <span class="pdf-cell">
                    <asp:ImageButton ID="imgPdf" runat="server"
                        ImageUrl="~/image/pdf.png" CssClass="pdf-icon"
                        AlternateText="PDF" ToolTip="Download signed consent PDF"
                        CommandName="DownloadPdf"
                        CommandArgument='<%# Container.DataItemIndex %>'
                        CausesValidation="false" Visible="false" />
                    <asp:LinkButton ID="lnkPdf" runat="server" Text="Download"
                        CommandName="DownloadPdf"
                        CommandArgument='<%# Container.DataItemIndex %>'
                        CausesValidation="false" Visible="false" />
                </span>
                <asp:Label ID="lblPdfNA" runat="server" Text="Not available" CssClass="pdf-na" />
            </ItemTemplate>
        </asp:TemplateField>

        </Columns>
</asp:GridView>
  </div>
        <asp:Label ID="lblNoVenues" runat="server" SkinID="CaptionLabel" Text="No venues added yet for this city code." Visible="false" />

        <div class="rc-form-title"><asp:Label ID="litFormTitle" runat="server" SkinID="CaptionLabel" Text="Add Venue" Font-Bold="true" /></div>

        <div class="rc-form-grid">

            <div class="field">
                <asp:Label ID="Label5" runat="server" SkinID="CaptionLabel" Text="ES Name &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtEsName" runat="server" MaxLength="200" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="rfvEsName" runat="server" ControlToValidate="txtEsName"
                    ErrorMessage="ES name is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label6" runat="server" SkinID="CaptionLabel" Text="Phone &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtEsPhone" runat="server" MaxLength="10" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="rfvEsPhone" runat="server" ControlToValidate="txtEsPhone"
                    ErrorMessage="Phone number is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                <asp:RegularExpressionValidator ID="revEsPhone" runat="server" ControlToValidate="txtEsPhone"
                    ValidationExpression="^[6-9]\d{9}$" ErrorMessage="Enter a valid 10-digit mobile number."
                    CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label7" runat="server" SkinID="CaptionLabel" Text="Email &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtEsMail" runat="server" MaxLength="150" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="rfvEsMail" runat="server" ControlToValidate="txtEsMail"
                    ErrorMessage="Email is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                <asp:RegularExpressionValidator ID="revEsMail" runat="server" ControlToValidate="txtEsMail"
                    ValidationExpression="^[\w\.\-]+@[a-zA-Z\d\-]+(\.[a-zA-Z\d\-]+)*\.[a-zA-Z]{2,}$"
                    ErrorMessage="Enter a valid email like name@example.com." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label8" runat="server" SkinID="CaptionLabel" Text="Venue Name &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtCentreName" runat="server" MaxLength="300" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="rfvCentreName" runat="server" ControlToValidate="txtCentreName"
                    ErrorMessage="Centre name is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label9" runat="server" SkinID="CaptionLabel" Text="State &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:DropDownList ID="ddlState" runat="server"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                    <asp:ListItem Text="-- Select --" Value="0" />
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvState" runat="server" ControlToValidate="ddlState"
                    InitialValue="0" ErrorMessage="State is required." CssClass="error" Display="Dynamic"
                    ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="District &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:DropDownList ID="ddlDistrict" runat="server">
                    <asp:ListItem Text="-- Select --" Value="0" />
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvDistrict" runat="server" ControlToValidate="ddlDistrict"
                    InitialValue="0" ErrorMessage="District is required." CssClass="error" Display="Dynamic"
                    ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Tent. Capacity &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtCapacity" runat="server" MaxLength="200" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="RequiredFieldValidator1" runat="server" ControlToValidate="txtCapacity"
                    ErrorMessage="Capacity is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label12" runat="server" SkinID="CaptionLabel" Text="Venue Code" />
                <asp:TextBox ID="txtVenueCode" runat="server" MaxLength="200" SkinID="txt248" Enabled="false" />
            </div>

            <div class="field">
                <asp:Label ID="Label13" runat="server" SkinID="CaptionLabel" Text="Exam Centre Type &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:DropDownList ID="ddlExamCentreType" runat="server">
                    <asp:ListItem Text="-- Select --" Value="0" />
                    <asp:ListItem Text="Theory" Value="1" />
                    <asp:ListItem Text="Practical" Value="2" />
                    <asp:ListItem Text="Both" Value="3" />
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvExamCentreType" runat="server"
                    ControlToValidate="ddlExamCentreType" InitialValue="0"
                    ErrorMessage="Exam Centre Type is required."
                    CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label14" runat="server" SkinID="CaptionLabel" Text="Exam Centre for &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:DropDownList ID="ddlExamCentreFor" runat="server">
                    <asp:ListItem Text="-- Select --" Value="0" />
                    <asp:ListItem Text="O Level" Value="1" />
                    <asp:ListItem Text="A Level" Value="2" />
                    <asp:ListItem Text="CHMT-O" Value="3" />
                    <asp:ListItem Text="All" Value="4" />
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvExamCentreFor" runat="server"
                    ControlToValidate="ddlExamCentreFor" InitialValue="0"
                    ErrorMessage="Exam Centre for is required."
                    CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

        </div>

        <div class="rc-actions">
            <asp:Button ID="btnCancelVenue" runat="server" Text="Close" OnClick="btnCancelVenue_Click" CausesValidation="false" />
            <asp:Button ID="btnSaveVenue" runat="server" Text="Save Venue" OnClick="btnSaveVenue_Click" ValidationGroup="VenueForm" />
        </div>
    </asp:Panel>

    <script type="text/javascript">
        // VENUE PRIORITY: drag & drop + swap (browser side). The database is written by "Save Priority".
        (function () {
            var dragRow = null;

            function pad(n) { return n < 10 ? '0' + n : '' + n; }
            function rowsOf(table) { return Array.prototype.slice.call(table.querySelectorAll('tr.drag-row')); }

            // Renumber 1..n, write hidden values, colour rows.
            // Same position as on load -> no colour. Moved by you -> red. Shifted -> amber.
            function refresh(table) {
                var rows = rowsOf(table);
                for (var i = 0; i < rows.length; i++) {
                    var r = rows[i], pos = i + 1;
                    var orig = parseInt(r.getAttribute('data-orig'), 10);
                    r.querySelector('.pri-num').textContent = pad(pos);
                    r.querySelector('input.pri-new').value = pos;
                    r.querySelector('td.rownum').textContent = pos;
                    r.classList.remove('pri-mover', 'pri-moved');
                    if (pos === orig) {
                        r.removeAttribute('data-mover');
                    } else if (r.getAttribute('data-mover') === '1') {
                        r.classList.add('pri-mover');
                    } else {
                        r.classList.add('pri-moved');
                    }
                }
            }

            function clearTargets(table) {
                var t = table.querySelectorAll('.drop-target');
                for (var i = 0; i < t.length; i++) t[i].classList.remove('drop-target');
            }

            document.addEventListener('dragstart', function (e) {
                var tr = e.target.closest ? e.target.closest('tr.drag-row') : null;
                if (!tr) return;
                dragRow = tr;
                tr.classList.add('dragging');
                if (e.dataTransfer) { e.dataTransfer.effectAllowed = 'move'; try { e.dataTransfer.setData('text/plain', 'venue'); } catch (x) { } }
            });

            document.addEventListener('dragover', function (e) {
                if (!dragRow) return;
                var tr = e.target.closest ? e.target.closest('tr.drag-row') : null;
                if (!tr || tr.parentNode !== dragRow.parentNode) return;
                e.preventDefault();
                var table = tr.closest('table');
                clearTargets(table);
                if (tr !== dragRow) tr.classList.add('drop-target');
            });

            document.addEventListener('drop', function (e) {
                if (!dragRow) return;
                var tr = e.target.closest ? e.target.closest('tr.drag-row') : null;
                if (!tr || tr === dragRow || tr.parentNode !== dragRow.parentNode) return;
                e.preventDefault();
                var table = tr.closest('table');
                var rows = rowsOf(table);
                // dragged up -> take the target's place; dragged down -> go after the target
                if (rows.indexOf(dragRow) > rows.indexOf(tr)) tr.parentNode.insertBefore(dragRow, tr);
                else tr.parentNode.insertBefore(dragRow, tr.nextSibling);
                dragRow.setAttribute('data-mover', '1');
                clearTargets(table);
                refresh(table);
            });

            document.addEventListener('dragend', function () {
                if (!dragRow) return;
                var table = dragRow.closest('table');
                dragRow.classList.remove('dragging');
                if (table) clearTargets(table);
                dragRow = null;
            });

            // Swap box: priority number A <-> priority number B
            document.addEventListener('click', function (e) {
                var btn = e.target.closest ? e.target.closest('.swap-btn') : null;
                if (!btn) return;
                var box = btn.closest('.swap-box');
                var table = box.parentNode.querySelector('table.pri-table');
                var rows = rowsOf(table);
                var a = parseInt(box.querySelector('.swap-a').value, 10);
                var b = parseInt(box.querySelector('.swap-b').value, 10);
                if (!(a >= 1 && a <= rows.length && b >= 1 && b <= rows.length) || a === b) {
                    alert('Enter two different priority numbers between 1 and ' + rows.length + '.');
                    return;
                }
                var ra = rows[a - 1], rb = rows[b - 1];
                var marker = document.createElement('tr');
                ra.parentNode.insertBefore(marker, ra);
                rb.parentNode.insertBefore(ra, rb);
                marker.parentNode.insertBefore(rb, marker);
                marker.parentNode.removeChild(marker);
                ra.setAttribute('data-mover', '1');
                rb.setAttribute('data-mover', '1');
                refresh(table);
            });

            // Enter inside the swap boxes must not submit the form
            document.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' && e.target.closest && e.target.closest('.swap-box')) e.preventDefault();
            });
        })();
    </script>

    <div id="consentOverlay" style="display:none; position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.45); z-index:9999;">
        <div style="background:#fff; max-width:460px; width:90%; margin:100px auto; padding:20px; border-radius:4px;">
            <asp:Label ID="Label10" runat="server" SkinID="CaptionLabel" Text="Venue Saved" Font-Bold="true" /><br /><br />
            <asp:Label ID="Label11" runat="server" SkinID="CaptionLabel" Text="Copy this consent form link and send it to the concerned ES:" /><br /><br />
            <asp:TextBox ID="txtConsentLink" runat="server" ReadOnly="true" SkinID="txt756" Width="70%" />
            <input type="button" value="Copy Link" onclick="copyConsentLink(this);" />
            <br />
            <asp:Label ID="lblCopyStatus" runat="server" SkinID="CaptionLabel" Text="Link copied to clipboard." Visible="false" />
            <div class="rc-actions">
                <input type="button" value="Close" onclick="closeConsentModal();" />
            </div>
        </div>
    </div>

    </div>

</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>