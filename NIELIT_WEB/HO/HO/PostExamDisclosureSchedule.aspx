<%@ Page Title="Post Exam Disclosure Schedule"
    Language="C#"
    MasterPageFile="~/MasterPages/FullInfo.master"
    AutoEventWireup="true"
    CodeFile="PostExamDisclosureSchedule.aspx.cs"
    Inherits="PostExamDisclosureSchedule"
    Debug="True" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%@ Register Src="~/UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>
<%@ Register Src="~/UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc2" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        /* =========================================================
           Styling follows CHMT_PostExamMarksApproval.aspx:
           the site's own classes (sample2 / sample3 / head1 /
           gdrow1 / gdalternate1) do the heavy lifting; only small
           page-specific additions live here.
           ========================================================= */

        /* ---- Same grid rules as the CHMT page ---- */
        .sample3 th, table.sample3 th, tr.head1 th, .head1 th {
            height: auto !important;
            padding-top: 6px !important;
            padding-bottom: 6px !important;
            vertical-align: middle !important;
            white-space: nowrap !important;
            font-size: 11px !important;
        }
        .sample3 td {
            font-size: 11px !important;
            padding: 4px 5px !important;
            vertical-align: middle !important;
        }
        .sample2 select {
            width: 96% !important;
        }

        /* Grid scrolls horizontally inside its own box (page itself never scrolls sideways) */
        .grid-scroll-wrapper {
            width: 960px;
            max-width: 100%;
            overflow-x: auto;
            display: block;
            margin-top: 10px;
            margin-bottom: 10px;
            border: 1px solid #ccc;
            background-color: #ffffff;
            box-sizing: border-box;
        }
        /* Fixed column widths so every detail is readable; the grid scrolls sideways inside its box.
           Order: 1 S.No | 2 Reg No | 3 App No | 4 Name | 5 Course | 6 Module | 7 Email |
                  8 Contact | 9 Disclosure Date | 10 Disclosure Time | 11 Email Status | 12 Save */
        .grid-scroll-wrapper table.candidate-table {
            table-layout: fixed !important;
            width: 1980px !important;
            min-width: 1980px !important;
        }
        .candidate-table th:nth-child(1),  .candidate-table td:nth-child(1)  { width: 55px  !important; }
        .candidate-table th:nth-child(2),  .candidate-table td:nth-child(2)  { width: 115px !important; }
        .candidate-table th:nth-child(3),  .candidate-table td:nth-child(3)  { width: 190px !important; }
        .candidate-table th:nth-child(4),  .candidate-table td:nth-child(4)  { width: 150px !important; }
        .candidate-table th:nth-child(5),  .candidate-table td:nth-child(5)  { width: 290px !important; }
        .candidate-table th:nth-child(6),  .candidate-table td:nth-child(6)  { width: 250px !important; }
        .candidate-table th:nth-child(7),  .candidate-table td:nth-child(7)  { width: 190px !important; }
        .candidate-table th:nth-child(8),  .candidate-table td:nth-child(8)  { width: 115px !important; }
        .candidate-table th:nth-child(9),  .candidate-table td:nth-child(9)  { width: 150px !important; }
        .candidate-table th:nth-child(10), .candidate-table td:nth-child(10) { width: 190px !important; }
        .candidate-table th:nth-child(11), .candidate-table td:nth-child(11) { width: 100px !important; }
        .candidate-table th:nth-child(12), .candidate-table td:nth-child(12) { width: 100px !important; }
        .candidate-table td:nth-child(4), .candidate-table td:nth-child(5),
        .candidate-table td:nth-child(6), .candidate-table td:nth-child(7) { white-space: normal !important; word-break: break-word; }

        /* ---- Page container: the master page frame is ~1000px wide and clips anything wider,
               so the page is pinned to a fixed width instead of relying on 100% of a
               container that can grow (e.g. because of the wide PagingBar). ---- */
        .pe-page {
            width: 960px; max-width: 960px; box-sizing: border-box;
            margin: 0 0 0 8px; padding: 6px 0 14px;
            font-family: Arial, Helvetica, sans-serif; font-size: 11px; color: #222;
        }
        .pe-page table.head td { font-family: Arial, Helvetica, sans-serif; }

        /* ---- Notes / section captions ---- */
        .pe-note { font-size: 11px; color: #555; margin: 6px 0 0; }
        .pe-note b { color: #333; }
        .pe-mandatory { float: right; font-size: 10px; color: #666; font-weight: normal; }
        .pe-req { color: #d00; }
        .pe-section-title {
            font-weight: bold; font-size: 13px; color: #333;
            border-left: 3px solid #1a365d; padding: 3px 8px; margin: 14px 0 6px;
        }
        .pe-or { text-align: center; color: #777; font-size: 10px; font-weight: bold; margin: 12px 0 6px; }
        .pe-help { font-size: 11px; line-height: 1.4; color: #555; margin: 6px 0 0; }

        /* ---- Registration number search bar ---- */
        .pe-search-row { padding: 8px 8px !important; white-space: nowrap; }
        .pe-search-row input[type=text], .pe-search-row .pe-search-input {
            width: 260px; height: 26px; box-sizing: border-box; vertical-align: middle;
            padding: 2px 8px; font-family: Arial, Helvetica, sans-serif; font-size: 12px;
            border: 1px solid #8f9ba4; background: #fff; color: #222; outline: none;
        }
        .pe-search-row input[type=text]:focus { border-color: #1f4d68; box-shadow: 0 0 0 1px #1f4d68; }
        .pe-search-row input[type=submit], .pe-search-row input[type=button] {
            height: 26px; box-sizing: border-box; vertical-align: middle; margin: 0 0 0 6px; padding: 0 12px;
            cursor: pointer;
        }
        .pe-search-row input[disabled] { opacity: .55; cursor: not-allowed; }

        /* ---- Messages (CssClass is set from code-behind) ---- */
        .status-message { display: block; font-weight: bold; margin: 8px 0; }
        .error-message { color: #c00; }
        .success-message { color: #2e7d32; }

        /* ---- Batch slot bar ---- */
        .batch-bar {
            display: flex; flex-wrap: wrap; align-items: center; gap: 6px;
            margin-top: 8px; padding: 6px 8px;
            border: 1px solid #ccc; background: #f2f5f8; font-size: 11px;
        }
        .batch-label { font-weight: bold; color: #333; margin-right: 4px; }
        .apply-label { color: #333; white-space: nowrap; }
        .batch-bar .date-input { width: 125px; }
        .time-cell { display: inline-flex; align-items: center; gap: 2px; white-space: nowrap; }
        .time-part { height: 22px; font-size: 11px; }

        /* ---- Disclosure date / time cells inside the grid ---- */
        .disclosure-cell { display: flex; flex-direction: column; align-items: center; gap: 3px; }
        .candidate-table .date-input { width: 118px; }
        .candidate-table .time-part { width: 48px; }
        .candidate-table .time-part.row-ampm { width: 52px; }
        .disclosure-locked-value { font-weight: bold; color: #1a365d; white-space: nowrap; }
        .locked-badge { font-size: 9px; padding: 1px 6px; background: #1a365d; color: #fff; }

        /* ---- Save column (last column of the grid) ---- */
        .row-saved { font-size: 10px; font-weight: bold; color: #2e7d32; white-space: nowrap; }

        /* ---- Email status badge (HTML emitted by GetStatusBadgeHtml) ---- */
        .status-badge { display: inline-block; font-size: 10px; font-weight: bold; padding: 1px 6px; white-space: nowrap; border: 1px solid; }
        .badge-sent    { color: #2e7d32; border-color: #2e7d32; background: #eaf5ea; }
        .badge-failed  { color: #c00;    border-color: #c00;    background: #fdeaea; }
        .badge-notsent { color: #666;    border-color: #aaa;    background: #f3f3f3; }

        /* ---- Action bar ---- */
        .total-module-count { margin-left: 16px; }
        .save-bar { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 8px; margin: 10px 0; font-size: 11px; }
        .save-bar-right { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; margin-left: auto; }
        #divNavigation { margin-top: 8px; width: 100%; max-width: 960px; overflow-x: auto; }
        #divNavigation table { width: 100% !important; }
        #divNavigation td, #divNavigation th { font-size: 11px; padding: 3px 4px; white-space: nowrap; }

        /* ---- "Download Schedule PDF" uses the browser print dialog: print only the data ---- */
        @media print {
            .no-print, #divNavigation { display: none !important; }
            .grid-scroll-wrapper { overflow: visible !important; border: 0; }
            .grid-scroll-wrapper table.candidate-table { min-width: 0 !important; width: 100% !important; }
            .candidate-table th:nth-child(12), .candidate-table td:nth-child(12) { display: none !important; }
        }
    </style>

    <script type="text/javascript">

        function validateDateInput(input) {
            var val = input.value;
            if (!val) { return true; } // empty is fine here; required-ness is checked elsewhere
            var m = val.match(/^(\d{4})-(\d{2})-(\d{2})$/);
            if (!m) {
                alert('Please enter a valid date (the year must be exactly 4 digits, e.g. 2025).');
                input.value = '';
                input.focus();
                return false;
            }
            var year = parseInt(m[1], 10);
            if (m[1].length !== 4 || isNaN(year) || year < 1000 || year > 9999) {
                alert('Year must be a 4-digit number (e.g. 2025).');
                input.value = '';
                input.focus();
                return false;
            }
            return true;
        }

        function syncRowDate(dateInput) {
            var tr = dateInput.closest('tr');
            if (!tr) { return; }
            var hdnDate = tr.querySelector('.row-date');
            if (hdnDate) { hdnDate.value = dateInput.value; }
        }

        function applyDateToAll() {
            var dateBox = document.getElementById('<%= txtCommonDate.ClientID %>');

            if (!dateBox.value) {
                alert('Please select the disclosure date.');
                return false;
            }
            if (!validateDateInput(dateBox)) {
                return false;
            }

            var dateInputs = document.querySelectorAll(
                '#<%= gvCandidates.ClientID %> input[data-field="date"]'
            );
            for (var i = 0; i < dateInputs.length; i++) {
                dateInputs[i].value = dateBox.value;
                syncRowDate(dateInputs[i]);
            }
            return false;
        }

        function pad2(n) { n = parseInt(n, 10); return (n < 10 ? '0' : '') + n; }

        function populateTimeSelect(hourSel, minSel, ampmSel) {
            if (hourSel.options.length === 0) {
                var ph = document.createElement('option'); ph.value = ''; ph.text = 'HH';
                hourSel.appendChild(ph);
                for (var h = 1; h <= 12; h++) {
                    var o = document.createElement('option');
                    o.value = pad2(h); o.text = pad2(h);
                    hourSel.appendChild(o);
                }
            }
            if (minSel.options.length === 0) {
                var pm = document.createElement('option'); pm.value = ''; pm.text = 'MM';
                minSel.appendChild(pm);
                for (var m = 0; m <= 59; m++) {
                    var o2 = document.createElement('option');
                    o2.value = pad2(m); o2.text = pad2(m);
                    minSel.appendChild(o2);
                }
            }
            if (ampmSel.options.length === 0) {
                var pa = document.createElement('option'); pa.value = ''; pa.text = '--';
                ampmSel.appendChild(pa);
                ['AM', 'PM'].forEach(function (p) {
                    var o3 = document.createElement('option');
                    o3.value = p; o3.text = p;
                    ampmSel.appendChild(o3);
                });
            }
        }

        function setTimePartsFrom24h(hidden, hourSel, minSel, ampmSel) {
            var val = hidden.value;
            if (!val || val.indexOf(':') === -1) { return; }
            var parts = val.split(':');
            var h24 = parseInt(parts[0], 10);
            var mins = parts[1];
            if (isNaN(h24)) { return; }
            var ampm = h24 >= 12 ? 'PM' : 'AM';
            var h12 = h24 % 12; if (h12 === 0) { h12 = 12; }
            hourSel.value = pad2(h12);
            minSel.value = mins;
            ampmSel.value = ampm;
        }

        // Writes the HH / MM / AM-PM dropdowns of one row into its hidden 24h "HH:mm" field
        function syncRowTime(changedSelect) {
            var td = changedSelect.closest('td');
            if (!td) { return; }
            var hourSel = td.querySelector('.row-hour');
            var minSel = td.querySelector('.row-min');
            var ampmSel = td.querySelector('.row-ampm');
            var hidden = td.querySelector('.row-time');
            if (!hourSel || !minSel || !ampmSel || !hidden) { return; }

            if (hourSel.value && minSel.value && ampmSel.value) {
                var h24 = parseInt(hourSel.value, 10) % 12;
                if (ampmSel.value === 'PM') { h24 += 12; }
                hidden.value = pad2(h24) + ':' + minSel.value;
            } else {
                hidden.value = '';
            }
        }

        function applyTimeToAll() {
            var mh = document.getElementById('ddlMasterHour');
            var mm = document.getElementById('ddlMasterMinute');
            var ma = document.getElementById('ddlMasterAmPm');
            if (!mh.value || !mm.value || !ma.value) {
                alert('Please choose an Hour, Minute and AM/PM first, then click "Apply Time to All".');
                return false;
            }
            var hourSels = document.querySelectorAll('#<%= gvCandidates.ClientID %> .row-hour');
            for (var i = 0; i < hourSels.length; i++) {
                var td = hourSels[i].closest('td');
                hourSels[i].value = mh.value;
                td.querySelector('.row-min').value = mm.value;
                td.querySelector('.row-ampm').value = ma.value;
                syncRowTime(hourSels[i]);
            }
            return false;
        }

        function initAllTimeControls() {
            // Locked rows don't render these selects at all, so they are skipped naturally.
            var hourSels = document.querySelectorAll('#<%= gvCandidates.ClientID %> .row-hour');
            for (var i = 0; i < hourSels.length; i++) {
                var td = hourSels[i].closest('td');
                var minSel = td.querySelector('.row-min');
                var ampmSel = td.querySelector('.row-ampm');
                var hidden = td.querySelector('.row-time');
                populateTimeSelect(hourSels[i], minSel, ampmSel);
                setTimePartsFrom24h(hidden, hourSels[i], minSel, ampmSel);
            }

            var mh = document.getElementById('ddlMasterHour');
            var mm = document.getElementById('ddlMasterMinute');
            var ma = document.getElementById('ddlMasterAmPm');
            if (mh && mm && ma) { populateTimeSelect(mh, mm, ma); }
        }

        document.addEventListener('DOMContentLoaded', initAllTimeControls);
        (function registerPageRequestManagerHandler() {
            if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    initAllTimeControls();
                });
            } else {
                setTimeout(registerPageRequestManagerHandler, 100);
            }
        })();

        // Bottom "Save" button: saves every filled row of the current page (no email is sent)
        function prepareSave() {
            var gv = document.getElementById('<%= gvCandidates.ClientID %>');
            if (!gv) { return false; }

            // 1. Make sure every row's hidden date/time fields reflect what is on screen
            var datePickers = gv.querySelectorAll('input[data-field="date"]');
            for (var d = 0; d < datePickers.length; d++) {
                syncRowDate(datePickers[d]);
            }
            var hourSels = gv.querySelectorAll('.row-hour');
            for (var h = 0; h < hourSels.length; h++) {
                syncRowTime(hourSels[h]);
            }

            // 2. Validate the year of every filled date
            for (var j = 0; j < datePickers.length; j++) {
                if (datePickers[j].value && !validateDateInput(datePickers[j])) {
                    return false;
                }
            }

            // 3. Date and time must be given together
            var dataRows = gv.querySelectorAll('tr');
            for (var r = 0; r < dataRows.length; r++) {
                var tr = dataRows[r];
                var dHidden = tr.querySelector('.row-date');
                var tHidden = tr.querySelector('.row-time');
                if (!dHidden || !tHidden) { continue; } // header / locked row
                var hasD = dHidden.value && dHidden.value.trim() !== '';
                var hasT = tHidden.value && tHidden.value.trim() !== '';
                if (hasT && !hasD) {
                    var dpInput = tr.querySelector('input[data-field="date"]');
                    alert('Row ' + r + ': Disclosure Date is required.\n\nPlease enter the Disclosure Date for every row where you have selected a Disclosure Time.');
                    if (dpInput) { dpInput.focus(); }
                    return false;
                }
                if (hasD && !hasT) {
                    alert('Row ' + r + ': Disclosure Time is required.\n\nPlease choose Hour, Minute and AM/PM for every row where you have entered a Disclosure Date.');
                    return false;
                }
            }

            // 4. Confirmation
            return confirm(
                'Save the Disclosure Date & Time for the filled rows on the current page?'
            );
        }

        // Save button of a single module row: validates and saves ONLY that row (no email is sent)
        function prepareSaveRow(btn) {
            var tr = btn.closest('tr');
            if (!tr) { return false; }

            var dateInput = tr.querySelector('input[data-field="date"]');
            var hourSel = tr.querySelector('.row-hour');

            // Make sure the hidden fields reflect what is on screen
            if (dateInput) { syncRowDate(dateInput); }
            if (hourSel) { syncRowTime(hourSel); }

            if (dateInput && dateInput.value && !validateDateInput(dateInput)) {
                return false;
            }

            var dHidden = tr.querySelector('.row-date');
            var tHidden = tr.querySelector('.row-time');
            var hasD = dHidden && dHidden.value && dHidden.value.trim() !== '';
            var hasT = tHidden && tHidden.value && tHidden.value.trim() !== '';

            if (!hasD) {
                alert('Please select the Disclosure Date for this module.');
                if (dateInput) { dateInput.focus(); }
                return false;
            }
            if (!hasT) {
                alert('Please choose Hour, Minute and AM/PM for this module.');
                if (hourSel) { hourSel.focus(); }
                return false;
            }

            return confirm('Save the Disclosure Date & Time for this module?');
        }

        // "Send Notification" button
        function confirmSendNotification() {
            return confirm(
                'Send the notification email now?\n\n' +
                'Each candidate will receive ONE email listing all modules that have a ' +
                'Disclosure Date & Time assigned and for which the email has not been sent yet.'
            );
        }

    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Post-Exam Disclosure Date &amp; Time Assignment
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <script src="../../Script/GlobalFunction.js" type="text/javascript"></script>

    <div class="pe-page">

        <!-- ===================== FILTER PANEL ===================== -->
        <asp:UpdatePanel ID="upFilter" runat="server" UpdateMode="Conditional">
            <ContentTemplate>

                <table class="head" width="100%">
                    <tr>
                        <td style="font-weight: bold; font-size: 14px; color: #333;">
                            Filter Candidates for Disclosure Date/Time Assignment
                            <span class="pe-mandatory">Fields marked with <span class="pe-req">*</span> are mandatory</span>
                        </td>
                    </tr>
                </table>
                <br />

                <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
                    <tr>
                        <td style="width: 50%;">
                            <asp:Label ID="lblCat" runat="server" SkinID="CaptionLabel" Text="Course Category *"></asp:Label>
                        </td>
                        <td style="width: 50%;">
                            <asp:Label ID="lblCourse" runat="server" SkinID="CaptionLabel" Text="Course Name *"></asp:Label>
                        </td>
                    </tr>
                    <tr class="even">
                        <td>
                            <asp:DropDownList ID="ddlCourseCategory" runat="server" Height="22px" SkinID="ddl250"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlCourseCategory_SelectedIndexChanged">
                                <asp:ListItem Value="0" Text="-- Select Course Category --" />
                            </asp:DropDownList>
                        </td>
                        <td>
                            <asp:DropDownList ID="ddlCourseName" runat="server" Height="22px" SkinID="ddl250">
                                <asp:ListItem Value="0" Text="-- Select Course --" />
                            </asp:DropDownList>
                        </td>
                    </tr>
                    <tr>
                        <td>
                            <asp:Label ID="lblYear" runat="server" SkinID="CaptionLabel" Text="Exam Year *"></asp:Label>
                        </td>
                        <td>
                            <asp:Label ID="lblMonth" runat="server" SkinID="CaptionLabel" Text="Exam Month *"></asp:Label>
                        </td>
                    </tr>
                    <tr class="even">
                        <td>
                            <asp:DropDownList ID="ddlExamYear" runat="server" Height="22px" SkinID="ddl250"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlExamYear_SelectedIndexChanged">
                                <asp:ListItem Value="0" Text="-- Select Year --" />
                            </asp:DropDownList>
                        </td>
                        <td>
                            <asp:DropDownList ID="ddlExamMonth" runat="server" Height="22px" SkinID="ddl250">
                                <asp:ListItem Value="0" Text="-- Select Month --" />
                            </asp:DropDownList>
                        </td>
                    </tr>
                </table>

                <div style="text-align: right; margin-top: 10px; margin-bottom: 4px;">
                    <asp:Button ID="btnResetFilters" runat="server" Text="Reset Filters"
                        OnClick="btnResetFilters_Click" CausesValidation="false" />
                    <asp:Button ID="btnLoadCandidates" runat="server" Text="Show Candidates"
                        OnClick="btnLoadCandidates_Click" Style="margin-left: 10px;" />
                </div>

                <p class="pe-note">
                    &#9432; Note: This filter only lists verified and <b>paid</b> candidates whose request type is <b>Disclosure</b>.
                </p>

            </ContentTemplate>
        </asp:UpdatePanel>

        <!-- ===================== RESULTS ===================== -->
        <asp:UpdatePanel ID="upCandidates" runat="server" UpdateMode="Conditional">

            <Triggers>
                <asp:AsyncPostBackTrigger ControlID="btnLoadCandidates" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnResetFilters" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnSave" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnSendNotification" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnRegSearch" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnClearRegSearch" EventName="Click" />
            </Triggers>

            <ContentTemplate>

                <!-- Notification label -->
                <asp:Label ID="lblMessage" runat="server" Visible="false"></asp:Label>

                <!-- Registration number quick search (shown after "Show Candidates") -->
                <div id="regSearchPanel" runat="server" visible="false" class="no-print">

                    <div class="pe-or">&mdash; OR QUICK DIRECT LOOKUP &mdash;</div>

                    <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
                        <tr>
                            <td>
                                <asp:Label ID="lblRegSearch" runat="server" SkinID="CaptionLabel"
                                    Text="Search by Candidate Registration Number"></asp:Label>
                            </td>
                        </tr>
                        <tr class="even">
                            <td class="pe-search-row">
                                <asp:TextBox ID="txtRegNo" runat="server" CssClass="pe-search-input"
                                    MaxLength="50" placeholder="e.g. ABC12345" />
                                <asp:Button ID="btnRegSearch" runat="server" Text="Search"
                                    OnClick="btnRegSearch_Click" />
                                <asp:Button ID="btnClearRegSearch" runat="server" Text="Clear Search"
                                    OnClick="btnClearRegSearch_Click" />
                            </td>
                        </tr>
                    </table>
                    <p class="pe-help">
                        Search runs only inside the candidate list already loaded by the filters above.
                        Select the filters and click &lsquo;Show Candidates&rsquo; first, then enter a
                        Registration Number to narrow the displayed result.
                    </p>

                </div>

                <!-- Candidate list -->
                <div id="divCandidates" runat="server" visible="false">

                    <!-- Batch slot assignment -->
                    <div class="batch-bar no-print">
                        <span class="batch-label">Disclosure Date &amp; Time Assignment:</span>

                        <span class="apply-label">Apply Same Date:</span>
                        <asp:TextBox ID="txtCommonDate" runat="server" TextMode="Date" CssClass="date-input"></asp:TextBox>
                        <asp:Button ID="btnApplyDate" runat="server" Text="Apply Date to All"
                            UseSubmitBehavior="false" OnClientClick="return applyDateToAll();" />

                        <span class="apply-label" style="margin-left: 10px;">Apply Same Time:</span>
                        <fieldset id="fsMasterTime" runat="server" class="time-cell"
                            style="border: none; margin: 0; padding: 0;">
                            <select id="ddlMasterHour" class="time-part"></select>
                            <span class="time-sep">:</span>
                            <select id="ddlMasterMinute" class="time-part"></select>
                            <select id="ddlMasterAmPm" class="time-part"></select>
                        </fieldset>
                        <asp:Button ID="btnApplyTime" runat="server" Text="Apply Time to All"
                            UseSubmitBehavior="false" OnClientClick="return applyTimeToAll();" />
                    </div>

                    <!-- Candidate grid -->
                    <!-- DataKeyNames holds BOTH keys: one application can contain several modules -->
                    <div class="grid-scroll-wrapper">
                        <asp:GridView ID="gvCandidates" runat="server" AutoGenerateColumns="false"
                            DataKeyNames="ApplicationID,ModuleID" CssClass="sample3 candidate-table" Width="100%"
                            CellPadding="4" OnRowDataBound="gvCandidates_RowDataBound"
                            OnRowCommand="gvCandidates_RowCommand"
                            EmptyDataText="No candidates found matching the selected filters.">
                            <PagerSettings Visible="False" />
                            <HeaderStyle CssClass="head1" Wrap="false" />
                            <AlternatingRowStyle CssClass="gdalternate1" />
                            <RowStyle CssClass="gdrow1" />
                            <EmptyDataRowStyle ForeColor="#718096" HorizontalAlign="Center" />
                            <Columns>

                                <asp:TemplateField HeaderText="S.No." ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                                    <ItemTemplate>
                                        <%# (PagingBar1.CurrentPageIndex * PagingBar1.CurrentPageSize) + Container.DisplayIndex + 1 %>
                                    </ItemTemplate>
                                </asp:TemplateField>

                                <asp:BoundField DataField="RegistrationNo" HeaderText="Registration No."
                                    ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />

                                <asp:BoundField DataField="ApplicationNo" HeaderText="App No."
                                    ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />

                                <asp:BoundField DataField="CandidateName" HeaderText="Candidate Name"
                                    HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />

                                <asp:BoundField DataField="CourseName" HeaderText="Course"
                                    HeaderStyle-Wrap="false" ItemStyle-Width="190px" ItemStyle-Wrap="true" />

                                <asp:BoundField DataField="ModuleName" HeaderText="Module"
                                    HeaderStyle-Wrap="false" ItemStyle-Width="170px" ItemStyle-Wrap="true" />

                                <asp:BoundField DataField="Email" HeaderText="Email"
                                    HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />

                                <asp:BoundField DataField="ContactNumber" HeaderText="Contact Number"
                                    ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />

                                <asp:TemplateField HeaderText="Disclosure Date" HeaderStyle-Wrap="false"
                                    ItemStyle-Width="140px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <input type="hidden" id="hdnDisclosureDate" runat="server"
                                            class="row-date" value='<%# Eval("DisclosureDateStr") %>' />

                                        <div class="disclosure-cell">
                                            <asp:TextBox ID="txtDisclosureDate" runat="server" TextMode="Date"
                                                Text='<%# Eval("DisclosureDateStr") %>' CssClass="date-input"
                                                data-field="date" onchange="syncRowDate(this);">
                                            </asp:TextBox>

                                            <div id="lblDateLocked" runat="server" class="disclosure-locked-value" visible="false"></div>
                                            <div id="lockedBadgeDate" runat="server" class="locked-badge" visible="false">Locked</div>
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>

                                <asp:TemplateField HeaderText="Disclosure Time" HeaderStyle-Wrap="false"
                                    ItemStyle-Width="170px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <input type="hidden" id="txtDisclosureTime" runat="server"
                                            class="row-time" value='<%# Eval("DisclosureTime") %>' />

                                        <div class="disclosure-cell">
                                            <div id="timeCellDiv" runat="server" class="time-cell">
                                                <select class="time-part row-hour" onchange="syncRowTime(this);"></select>
                                                <span class="time-sep">:</span>
                                                <select class="time-part row-min" onchange="syncRowTime(this);"></select>
                                                <select class="time-part row-ampm" onchange="syncRowTime(this);"></select>
                                            </div>

                                            <div id="lblTimeLocked" runat="server" class="disclosure-locked-value" visible="false"></div>
                                            <div id="lockedBadgeTime" runat="server" class="locked-badge" visible="false">Locked</div>
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>

                                <asp:TemplateField HeaderText="Email Status" HeaderStyle-Wrap="false"
                                    ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:Literal ID="litEmailStatus" runat="server" Mode="PassThrough"
                                            Text='<%# GetStatusBadgeHtml(Eval("EmailStatus")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>

                                <%-- NEW: Save button for every module (hidden once the row is saved/locked) --%>
                                <asp:TemplateField HeaderText="Save" HeaderStyle-Wrap="false"
                                    ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:Button ID="btnRowSave" runat="server" Text="Save"
                                            CommandName="SaveRow" CausesValidation="false"
                                            OnClientClick="return prepareSaveRow(this);" />
                                        <span id="spnRowSaved" runat="server" class="row-saved" visible="false">Saved</span>
                                    </ItemTemplate>
                                </asp:TemplateField>

                            </Columns>
                        </asp:GridView>
                    </div>

                    <!-- Action bar -->
                    <div class="save-bar">
                        <div class="save-bar-left">
                            <asp:Label ID="lblCandidateCount" runat="server" CssClass="total-count"></asp:Label>
                            <asp:Label ID="lblModuleCount" runat="server"  CssClass="module-count" ></asp:Label>
                        </div>

                        <div class="save-bar-right no-print">
                            <input type="button" value="Download Schedule PDF" onclick="window.print();" />
                            <%-- Step 1: save the date & time (no email) --%>
                            <asp:Button ID="btnSave" runat="server" Text="Save"
                                OnClick="btnSave_Click" OnClientClick="return prepareSave();" />
                            <%-- Step 2: one email per candidate for all saved modules whose email is not sent yet --%>
                            <asp:Button ID="btnSendNotification" runat="server" Text="Send Notification"
                                OnClick="btnSendNotification_Click" OnClientClick="return confirmSendNotification();" />
                        </div>
                    </div>

                    <!-- Paging: Records Per Page / First / Prev / Next / Last -->
                    <div id="divNavigation" runat="server" class="no-print">
                        <uc2:PagingBar ID="PagingBar1" runat="server" CurrentPageSize="20"
                            OnPageIndexChanged="PageIndexChanged" />
                    </div>

                </div>

            </ContentTemplate>
        </asp:UpdatePanel>

    </div>
</asp:Content>
