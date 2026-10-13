

<%@ Page Title="Post Exam Disclosure Schedule" 
    Language="C#" 
    MasterPageFile="~/MasterPages/FullInfo.master"
    AutoEventWireup="true" 
    CodeFile="PostExamDisclosureSchedule.aspx.cs"
    Inherits="PostExamDisclosureSchedule" 
    Debug="True" %>

<%@ Register Assembly="AjaxControlToolkit"
    Namespace="AjaxControlToolkit"
    TagPrefix="asp" %>

<%@ Register Src="~/UserControl/BreadCrumb.ascx"
    TagName="BreadCrumb"
    TagPrefix="uc1" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">

	<style type="text/css">
		.gdheader {
			line-height: 12px !important;
		}


        .locked-value-text {
            font-size: 12px;
            font-weight: 600;
            color: #1a2e4a;
            text-align: center;
            margin-bottom: 3px;
        }

        .locked-badge {
            display: inline-block;
            background: #1a2e4a;
            color: #fff;
            padding: 2px 10px;
            border-radius: 3px;
            font-size: 10px;
            font-weight: 700;
            letter-spacing: 0.04em;
            text-align: center;
            margin: 3px auto 0;
        }
        .page-header {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            margin-bottom: 18px;
            padding-bottom: 14px;
            border-bottom: 1px solid #e2e8f0;
        }

        .page-header-left h1 {
            font-size: 22px;
            font-weight: 700;
            color: #1a2e4a;
            margin: 0 0 4px;
            line-height: 1.2;
        }

        .page-header-left p {
            font-size: 12px;
            color: #6b7280;
            margin: 0;
        }

        .page-header-actions {
            display: flex;
            gap: 8px;
            align-items: center;
            flex-shrink: 0;
        }

        .btn-hdr-outline {
            background: #fff;
            border: 1px solid #cbd5e0;
            color: #4a5568;
            padding: 6px 14px;
            border-radius: 4px;
            font-size: 12px;
            font-weight: 600;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 5px;
            text-decoration: none;
        }

        .btn-hdr-dark {
            background: #1a2e4a;
            border: 1px solid #1a2e4a;
            color: #fff;
            padding: 6px 14px;
            border-radius: 4px;
            font-size: 12px;
            font-weight: 600;
        }
        .filter-card {
            background: #ffffff;
            border: 1px solid #dce3ea;
            border-radius: 6px;
            padding: 16px 20px 14px;
            margin-bottom: 14px;
            box-shadow: 0 1px 4px rgba(26,46,74,.06);
        }

        .filter-card .card-title {
            font-size: 13px;
            font-weight: 700;
            color: #1a2e4a;
            border-left: 3px solid #1a2e4a;
            padding-left: 9px;
            margin-bottom: 14px;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }

        .filter-card .card-title .mandatory-note {
            font-size: 11px;
            font-weight: 400;
            color: #6b7280;
            font-style: italic;
        }

        .filter-row {
            display: flex;
            gap: 14px;
            margin-bottom: 12px;
            flex-wrap: wrap;
        }

        .filter-col {
            flex: 1;
            min-width: 140px;
        }

        .filter-label {
            font-weight: 600;
            font-size: 12px;
            color: #374151;
            margin-bottom: 5px;
            display: block;
        }

        .filter-label .req {
            color: #e74c3c;
            margin-left: 2px;
        }

        .filter-col select.form-control,
        .filter-col .form-control,
        .filter-card select.form-control {
            width: 100%;
            height: 34px;
            font-size: 12px;
            border: 1px solid #d1d5db;
            border-radius: 4px;
            padding: 4px 8px;
            transition: border-color .2s;
            box-sizing: border-box;
            background: #fff;
        }

        .filter-col select.form-control:focus,
        .filter-card select.form-control:focus {
            border-color: #1a2e4a;
            box-shadow: 0 0 0 2px rgba(26,46,74,.10);
            outline: none;
        }

        .filter-actions {
            display: flex;
            justify-content: flex-end;
            align-items: center;
            gap: 8px;
            padding-top: 10px;
            border-top: 1px solid #f0f2f5;
            margin-top: 6px;
        }

        .btn-reset-filters {
            background: #fff;
            border: 1px solid #d1d5db;
            color: #4b5563;
            padding: 6px 16px;
            border-radius: 4px;
            font-size: 12px;
            font-weight: 600;
            cursor: pointer;
        }

        .btn-show-candidates {
            background: #1a2e4a;
            border: 1px solid #1a2e4a;
            color: #fff;
            padding: 6px 18px;
            border-radius: 4px;
            font-size: 12px;
            font-weight: 700;
            cursor: pointer;
        }

        .filter-note {
            font-size: 11px;
            color: #6b7280;
            margin: 8px 0 0;
        }

        .filter-note b { color: #374151; }

        .filter-card.filter-card--alt .card-title {
            border-left-color: #2563eb;
            color: #1e40af;
        }

        .filter-card.filter-card--alt {
            border-color: #bfdbfe;
            background: #f8faff;
        }

        .reg-search-row {
            display: flex;
            gap: 12px;
            align-items: flex-end;
            flex-wrap: wrap;
        }

        .reg-search-input-wrap {
            flex: 0 0 280px;
        }

        .reg-search-btns {
            display: flex;
            gap: 8px;
            align-items: flex-end;
        }

        .reg-search-help {
            flex: 1;
            font-size: 11px;
            color: #6b7280;
            line-height: 1.5;
            padding-bottom: 4px;
        }
        .or-divider {
            display: flex;
            align-items: center;
            text-align: center;
            margin: 12px 0;
            color: #9ca3af;
            font-size: 11px;
            font-weight: 700;
            letter-spacing: .08em;
        }

        .or-divider::before,
        .or-divider::after {
            content: "";
            flex: 1;
            border-top: 1px solid #e5e7eb;
        }

        .or-divider span {
            padding: 0 14px;
        }

        .section-divider {
            border: none;
            border-top: 1px solid #e5e7eb;
            margin: 10px 0;
        }

        .result-card {
            background: #ffffff;
            border: 1px solid #dce3ea;
            border-radius: 6px;
            padding: 16px 18px;
            margin-top: 14px;
            box-shadow: 0 1px 4px rgba(26,46,74,.06);
        }

        .result-title {
            font-size: 14px;
            font-weight: 700;
            color: #1a2e4a;
            margin-bottom: 10px;
            padding-left: 9px;
            border-left: 3px solid #1a2e4a;
        }

        .result-summary {
            background: #eef4ff;
            border: 1px solid #c3d9f8;
            border-left: 4px solid #1a2e4a;
            border-radius: 4px;
            padding: 10px 14px;
            margin-bottom: 12px;
            display: block;
        }

        .summary-grid {
            display: flex;
            flex-wrap: wrap;
            gap: 8px 12px;
        }

        .summary-item {
            display: flex;
            flex-direction: column;
            background: #fff;
            border: 1px solid #c3d9f8;
            border-radius: 4px;
            padding: 5px 12px;
            min-width: 90px;
        }

        .summary-item .s-label {
            font-size: 10px;
            font-weight: 700;
            color: #6b7280;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            margin-bottom: 2px;
        }

        .summary-item .s-value {
            font-size: 13px;
            font-weight: 700;
            color: #1a2e4a;
            line-height: 1.3;
        }

        .result-summary b { color: #1a2e4a; font-weight: 700; }

   
        .batch-bar {
            background: #f1f5f9;
            border: 1px solid #dfe5eb;
            border-radius: 5px;
            padding: 10px 14px;
            margin-bottom: 12px;
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 8px;
        }

        .batch-label {
            font-size: 11px;
            font-weight: 700;
            color: #1a2e4a;
            letter-spacing: .05em;
            margin-right: 4px;
            white-space: nowrap;
        }

        .apply-label,
        .bulk-bar label {
            font-size: 12px;
            font-weight: 600;
            color: #374151;
            margin-right: 4px;
            white-space: nowrap;
        }

        .date-input {
            height: 30px;
            border: 1px solid #d1d5db;
            border-radius: 4px;
            padding: 3px 4px;
            font-size: 11px;
            box-sizing: border-box;
            width: 100%;
        }

        /* Disclosure Date / Time cell wrapper */
        .disclosure-cell {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 4px;
        }

        .disclosure-locked-value {
            font-size: 12px;
            font-weight: 600;
            color: #1a2e4a;
            text-align: center;
            line-height: 1.4;
            white-space: nowrap;
        }

        .apply-btn {
            background: #e2e8f0;
            border: 1px solid #cbd5e0;
            color: #374151;
            padding: 4px 12px;
            border-radius: 4px;
            font-size: 12px;
            font-weight: 600;
            cursor: pointer;
            height: 30px;
            margin-left: 2px;
        }

        .batch-bar-sep {
            width: 1px;
            height: 20px;
            background: #cbd5e0;
            flex-shrink: 0;
        }

        .time-cell {
            display: inline-flex;
            flex-wrap: nowrap;
            align-items: center;
            gap: 2px;
            white-space: nowrap;
        }

        .bulk-bar .time-cell {
            justify-content: flex-start;
            display: inline-flex;
            margin-right: 8px;
        }

        .time-part {
            padding: 3px 2px;
            border: 1px solid #d1d5db;
            border-radius: 4px;
            background: #fff;
            flex: 0 0 auto;
            font-size: 11px;
            height: 28px;
        }

        .time-part.row-hour,
        .time-part.row-min {
            width: 48px;
        }

        .time-part.row-ampm {
            width: 54px;
        }

        .time-sep {
            flex: 0 0 auto;
            color: #9ca3af;
            font-weight: 600;
            font-size: 11px;
        }

        .candidate-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 12px;
        }

        .candidate-table th {
            background: #1a2e4a;
            color: #ffffff;
            padding: 9px 7px;
            text-align: center;
            white-space: nowrap;
            border: 1px solid #162440;
            font-size: 11px;
            font-weight: 600;
            letter-spacing: .03em;
        }

        .candidate-table td {
            padding: 7px 6px;
            border: 1px solid #e5e7eb;
            vertical-align: middle;
            text-align: center;
        }

        .candidate-table tr:nth-child(even) td {
            background: #f9fafb;
        }

        .candidate-table tr:hover td {
            background: #eff6ff;
        }

        .candidate-table input[type="text"],
        .candidate-table input[type="date"] {
            width: 100%;
            height: 28px;
            border: 1px solid #d1d5db;
            border-radius: 4px;
            padding: 2px 4px;
            box-sizing: border-box;
            font-size: 11px;
        }

        .save-bar {
            margin-top: 14px;
            padding: 10px 14px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 5px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 8px;
        }

        .save-bar-left {
            font-size: 12px;
            color: #4b5563;
        }

        .save-bar-right {
            display: flex;
            gap: 8px;
            align-items: center;
        }

        .btn-download-pdf {
            background: #fff;
            border: 1px solid #2563eb;
            color: #2563eb;
            padding: 7px 16px;
            border-radius: 5px;
            font-size: 12px;
            font-weight: 600;
            cursor: pointer;
        }

       
        .status-message {
            display: block;
            margin-bottom: 12px;
            padding: 9px 12px;
            border-radius: 4px;
            font-size: 13px;
        }

        .success-message { background: #ecfdf5; border: 1px solid #a7f3d0; color: #065f46; }
        .error-message   { background: #fff1f0; border: 1px solid #fecaca; color: #b91c1c; }
        .info-message    { background: #eff6ff; border: 1px solid #bfdbfe; color: #1e40af; }

        .pager { text-align: center; padding: 10px; }

        .pager a,
        .pager span {
            display: inline-block;
            padding: 4px 10px;
            margin: 2px;
            border: 1px solid #d1d5db;
            border-radius: 3px;
            text-decoration: none;
            font-size: 12px;
        }

        .pager span { background: #1a2e4a; color: #fff; border-color: #1a2e4a; }

        .total-count { font-weight: 700; color: #1a2e4a; font-size: 12px; }

        .status-badge {
            display: inline-block;
            padding: 2px 8px;
            border-radius: 10px;
            font-size: 10px;
            font-weight: 600;
            white-space: nowrap;
        }

        .badge-sent    { background: #dcfce7; color: #15803d; }
        .badge-failed  { background: #fee2e2; color: #b91c1c; }
        .badge-notsent { background: #f3f4f6; color: #6b7280; }

        .ddlNormal { width: 200px !important; }
        .page-container { width: 100%; }
        .sep-row td { height: 4px !important; padding: 0 !important; }

        .btn-primary-dark {
            background: #1a2e4a !important;
            border-color: #1a2e4a !important;
            color: #fff !important;
            font-weight: 700 !important;
            padding: 7px 20px !important;
            border-radius: 5px !important;
            font-size: 13px !important;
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

        function syncRowTime(changedSelect) {
            var cell = changedSelect.closest('td');
            if (!cell) { return; }
            var hourSel = cell.querySelector('.row-hour');
            var minSel = cell.querySelector('.row-min');
            var ampmSel = cell.querySelector('.row-ampm');
            var hidden = cell.querySelector('.row-time');
            if (!hourSel || !minSel || !ampmSel || !hidden) { return; }

            if (hourSel.value && minSel.value && ampmSel.value) {
                var h12 = parseInt(hourSel.value, 10);
                var h24 = h12 % 12;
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
            var hourSels = document.querySelectorAll(
                '#<%= gvCandidates.ClientID %> .row-hour'
            );
            for (var i = 0; i < hourSels.length; i++) {
                var cell = hourSels[i].closest('td');
                var minSel = cell.querySelector('.row-min');
                var ampmSel = cell.querySelector('.row-ampm');
                hourSels[i].value = mh.value;
                minSel.value = mm.value;
                ampmSel.value = ma.value;
                syncRowTime(hourSels[i]);
            }
            return false;
        }

        function initAllTimeControls() {
            // Row controls - locked rows don't render these selects at all, so this
            // naturally skips them.
            var hourSels = document.querySelectorAll(
                '#<%= gvCandidates.ClientID %> .row-hour'
            );
            for (var i = 0; i < hourSels.length; i++) {
                var cell = hourSels[i].closest('td');
                var minSel = cell.querySelector('.row-min');
                var ampmSel = cell.querySelector('.row-ampm');
                var hidden = cell.querySelector('.row-time');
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

        function prepareSave() {


            var datePickers = document.querySelectorAll(
                '#<%= gvCandidates.ClientID %> input[data-field="date"]'
            );

            for (var d = 0; d < datePickers.length; d++) {
                syncRowDate(datePickers[d]);
            }

            var rows = document.querySelectorAll(
        '#<%= gvCandidates.ClientID %> .time-cell'
    );

    for (var i = 0; i < rows.length; i++) {

        var cell = rows[i];

        var hour =
            cell.querySelector('.row-hour');

        var minute =
            cell.querySelector('.row-min');

        var ampm =
            cell.querySelector('.row-ampm');

        var hidden =
            cell.parentElement.querySelector('.row-time');

        if (!hour || !minute || !ampm || !hidden) {
            continue;
        }

      
        syncRowTime(hour);
    }
    for (var j = 0; j < datePickers.length; j++) {

                if (datePickers[j].value &&
                    !validateDateInput(datePickers[j])) {

                    return false;
                }
            }

    var gv = document.getElementById('<%= gvCandidates.ClientID %>');
    if (gv) {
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
                alert('Row ' + (r) + ': Disclosure Date is required.\n\nPlease enter the Disclosure Date for every row where you have selected a Disclosure Time.');
                if (dpInput) { dpInput.focus(); }
                return false;
            }
            if (hasD && !hasT) {
                alert('Row ' + (r) + ': Disclosure Time is required.\n\nPlease choose Hour, Minute and AM/PM for every row where you have entered a Disclosure Date.');
                return false;
            }
        }
    }

            // ------------------------------------------------------------
            // 5. Confirmation
            // ------------------------------------------------------------

            return confirm(
                'Save the Disclosure Date & Time for the filled rows ' +
                'on the current page and send Email/SMS notifications?'
            );
        }

    </script>

</asp:Content>


<asp:Content ID="Content2"
    ContentPlaceHolderID="chpHeading"
    runat="Server">

    Post-Exam Disclosure Date &amp; Time Assignment

</asp:Content>

<asp:Content ID="Content4"
    ContentPlaceHolderID="cphBreadScrum"
    runat="Server">

    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />

</asp:Content>


<asp:Content ID="Content5"
    ContentPlaceHolderID="cphContents"
    runat="Server">

    <script src="../../Script/GlobalFunction.js"
        type="text/javascript"></script>

    <div class="page-container">

        <!-- PAGE HEADER -->
        <div class="page-header">
            <div class="page-header-left">
                <h1>Post-Exam Disclosure Date &amp; Time Assignment</h1>
                <p>Schedule, batch-assign, and notify candidates requesting formal answer script disclosure.</p>
            </div>
        </div>


        <asp:UpdatePanel ID="upFilter"
            runat="server"
            UpdateMode="Conditional">

            <ContentTemplate>

                <div class="filter-card">

                    <div class="card-title">
                        <span>Filter Candidates for Disclosure Date/Time Assignment</span>
                        <span class="mandatory-note">Fields marked with <span style="color:#e74c3c">*</span> are mandatory</span>
                    </div>

                    <div class="filter-row">

                        <div class="filter-col">
                            <span class="filter-label">Course Category <span class="req">*</span></span>
                            <asp:DropDownList
                                ID="ddlCourseCategory"
                                runat="server"
                                CssClass="form-control"
                                AutoPostBack="true"
                                OnSelectedIndexChanged="ddlCourseCategory_SelectedIndexChanged">
                                <asp:ListItem Value="0" Text="-- Select Course Category --" />
                            </asp:DropDownList>
                        </div>

                        <div class="filter-col">
                            <span class="filter-label">Course Name <span class="req">*</span></span>
                            <asp:DropDownList
                                ID="ddlCourseName"
                                runat="server"
                                CssClass="form-control">
                                <asp:ListItem Value="0" Text="-- Select Course --" />
                            </asp:DropDownList>
                        </div>

                        <div class="filter-col">
                            <span class="filter-label">Exam Year <span class="req">*</span></span>
                            <asp:DropDownList
                                ID="ddlExamYear"
                                runat="server"
                                CssClass="form-control"
                                AutoPostBack="true"
                                OnSelectedIndexChanged="ddlExamYear_SelectedIndexChanged">
                                <asp:ListItem Value="0" Text="-- Select Year --" />
                            </asp:DropDownList>
                        </div>

                        <div class="filter-col">
                            <span class="filter-label">Exam Month <span class="req">*</span></span>
                            <asp:DropDownList
                                ID="ddlExamMonth"
                                runat="server"
                                CssClass="form-control">
                                <asp:ListItem Value="0" Text="-- Select Month --" />
                            </asp:DropDownList>
                        </div>

                    </div>

                    <div class="filter-actions">
                        <button type="button" class="btn-reset-filters"
                            onclick="document.getElementById('<%=ddlCourseCategory.ClientID%>').selectedIndex=0;document.getElementById('<%=ddlCourseName.ClientID%>').selectedIndex=0;document.getElementById('<%=ddlExamYear.ClientID%>').selectedIndex=0;document.getElementById('<%=ddlExamMonth.ClientID%>').selectedIndex=0;">
                            Reset Filters
                        </button>
                        <asp:Button
                            ID="btnLoadCandidates"
                            runat="server"
                            Text="Show Candidates"
                            CssClass="btn-show-candidates"
                            OnClick="btnLoadCandidates_Click" />
                    </div>

                    <p class="filter-note">
                        &#9432; Note: This filter only lists verified and <b>paid</b> Candidate whose request type is <b>Disclosure</b>.
                    </p>

                </div>

            </ContentTemplate>

        </asp:UpdatePanel>
        <asp:UpdatePanel
            ID="upCandidates"
            runat="server"
            UpdateMode="Conditional">

            <Triggers>

                <asp:AsyncPostBackTrigger
                    ControlID="btnLoadCandidates"
                    EventName="Click" />

                <asp:AsyncPostBackTrigger
                    ControlID="btnSave"
                    EventName="Click" />

                <asp:AsyncPostBackTrigger
                    ControlID="btnRegSearch"
                    EventName="Click" />

                <asp:AsyncPostBackTrigger
                    ControlID="btnClearRegSearch"
                    EventName="Click" />

            </Triggers>


            <ContentTemplate>
                <asp:Label ID="lblMessage"
                    runat="server"
                    Visible="false">
                </asp:Label>

                <div class="or-divider"><span>OR QUICK DIRECT LOOKUP</span></div>

                <div class="filter-card filter-card--alt">

                    <div class="card-title">
                        Search by Candidate Registration Number:
                    </div>

                    <div class="reg-search-row">

                        <div class="reg-search-input-wrap">
                            <span class="filter-label">Registration Number</span>
                            <asp:TextBox
                                ID="txtRegNo"
                                runat="server"
                                CssClass="form-control"
                                placeholder="e.g. ABC12345" />
                        </div>

                        <div class="reg-search-btns">
                            <asp:Button
                                ID="btnRegSearch"
                                runat="server"
                                Text="Search"
                                CssClass="btn btn-primary"
                                Style="font-weight:600;"
                                OnClick="btnRegSearch_Click" />
                            <asp:Button
                                ID="btnClearRegSearch"
                                runat="server"
                                Text="Clear Search"
                                CssClass="btn btn-default"
                                OnClick="btnClearRegSearch_Click" />
                        </div>

                        <div class="reg-search-help">
                            Shows every eligible Disclosure module for the entered Registration
                            Number, regardless of the Course selected above. Leave this blank
                            and click &lsquo;Show Candidates&rsquo; to browse by Course Category / Course Name / Exam Year / Exam Month instead.
                        </div>

                    </div>

                </div>

                <div id="divCandidates"
                    runat="server"
                    visible="false"
                    class="result-card">


                    <div class="result-title">Candidates</div>
                    <asp:Label
                        ID="lblFilterSummary"
                        runat="server"
                        CssClass="result-summary">
                    </asp:Label>

                    <div class="batch-bar">

                        <span class="batch-label">BATCH SLOT ASSIGNMENT:</span>

                        <span class="apply-label">Apply Same Date:</span>

                        <asp:TextBox
                            ID="txtCommonDate"
                            runat="server"
                            TextMode="Date"
                            CssClass="date-input">
                        </asp:TextBox>

                        <asp:Button
                            ID="btnApplyDate"
                            runat="server"
                            Text="Apply Date to All"
                            CssClass="apply-btn"
                            UseSubmitBehavior="false"
                            OnClientClick="return applyDateToAll();" />

                        <span class="batch-bar-sep"></span>

                        <span class="apply-label">Apply Same Time:</span>

                        <fieldset
                            id="fsMasterTime"
                            runat="server"
                            class="time-cell"
                            style="border:none;margin:0;padding:0;display:inline-flex;">
                            <select id="ddlMasterHour" class="time-part"></select>
                            <span class="time-sep">:</span>
                            <select id="ddlMasterMinute" class="time-part"></select>
                            <select id="ddlMasterAmPm" class="time-part"></select>
                        </fieldset>

                        <asp:Button
                            ID="btnApplyTime"
                            runat="server"
                            Text="Apply Time to All"
                            CssClass="apply-btn"
                            UseSubmitBehavior="false"
                            OnClientClick="return applyTimeToAll();" />

                    </div>


                    <!-- CANDIDATE GRID -->

                    <div style="overflow-x:auto;">

                        <asp:GridView
                            ID="gvCandidates"
                            runat="server"
                            AutoGenerateColumns="false"
                            DataKeyNames="ApplicationID"
                            CssClass="candidate-table"
                            AllowPaging="true"
                            PageSize="20"
                            OnPageIndexChanging="gvCandidates_PageIndexChanging"
                            OnRowDataBound="gvCandidates_RowDataBound"
                            GridLines="None">

                            <PagerStyle
                                CssClass="pager"
                                HorizontalAlign="Center" />


                            <Columns>
                                <asp:TemplateField
                                    HeaderText="S.No."
                                    ItemStyle-Width="45px">

                                    <ItemTemplate>

                                        <%# (gvCandidates.PageIndex * gvCandidates.PageSize) + Container.DisplayIndex + 1 %>

                                    </ItemTemplate>

                                    <ItemStyle
                                        HorizontalAlign="Center" />

                                </asp:TemplateField>


                                <asp:BoundField
                                    DataField="RegistrationNo"
                                    HeaderText="Registration No." />


                                <asp:BoundField
                                    DataField="ApplicationNo"
                                    HeaderText="App No." />


                                <asp:BoundField
                                    DataField="CandidateName"
                                    HeaderText="Candidate Name" />


                                <asp:BoundField
                                    DataField="CourseName"
                                    HeaderText="Course" 
                                    ItemStyle-Width="180px"
                                    ItemStyle-Wrap="true"/>


                                <asp:BoundField
                                    DataField="ModuleName"
                                    HeaderText="Module"
                                    ItemStyle-Width="160px"
                                    ItemStyle-Wrap="true" />


                                <asp:BoundField
                                    DataField="Email"
                                    HeaderText="Email" />


                                <asp:BoundField
                                    DataField="ContactNumber"
                                    HeaderText="Contact Number" />


                        

                                <asp:TemplateField
                                    HeaderText="Disclosure Date"
                                    ItemStyle-Width="140px"
                                    ItemStyle-HorizontalAlign="Center">

                                    <ItemTemplate>
                                        <input type="hidden" id="hdnDisclosureDate" runat="server"
                                            class="row-date"
                                            value='<%# Eval("DisclosureDateStr") %>' />

                                        <div class="disclosure-cell">
                                            <asp:TextBox
                                                ID="txtDisclosureDate"
                                                runat="server"
                                                TextMode="Date"
                                                Text='<%# Eval("DisclosureDateStr") %>'
                                                CssClass="date-input"
                                                data-field="date"
                                                onchange="syncRowDate(this);">
                                            </asp:TextBox>

                                            <div id="lblDateLocked" runat="server" class="disclosure-locked-value" visible="false"></div>
                                            <div id="lockedBadgeDate" runat="server" class="locked-badge" visible="false">Locked</div>
                                        </div>

                                    </ItemTemplate>

                                </asp:TemplateField>


                                <asp:TemplateField
                                    HeaderText="Disclosure Time"
                                    ItemStyle-Width="160px"
                                    ItemStyle-HorizontalAlign="Center">

                                    <ItemTemplate>

                                        <input type="hidden" id="txtDisclosureTime" runat="server"
                                            class="row-time"
                                            value='<%# Eval("DisclosureTime") %>' />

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


                                <asp:TemplateField HeaderText="Email Status">
                                    <ItemTemplate>
                                        <asp:Literal ID="litEmailStatus" runat="server" Mode="PassThrough"
                                            Text='<%# GetStatusBadgeHtml(Eval("EmailStatus")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>

                                <asp:TemplateField HeaderText="SMS Status">
                                    <ItemTemplate>
                                        <asp:Literal ID="litSmsStatus" runat="server" Mode="PassThrough"
                                            Text='<%# GetStatusBadgeHtml(Eval("SmsStatus")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>


                            </Columns>

                        </asp:GridView>

                    </div>


                    <div class="save-bar">
                        <div class="save-bar-left">
                            <asp:Label ID="lblCandidateCount" runat="server" CssClass="total-count"></asp:Label>
                        </div>
                        <div class="save-bar-right">
                            <button type="button" class="btn-download-pdf" onclick="window.print();">&#8659; Download Schedule PDF</button>
                            <asp:Button
                                ID="btnSave"
                                runat="server"
                                Text="Save &amp; Send Notification"
                                CssClass="btn btn-primary btn-primary-dark"
                                OnClick="btnSave_Click"
                                OnClientClick="return prepareSave();" />
                        </div>
                    </div>

                </div>

            </ContentTemplate>

        </asp:UpdatePanel>

    </div>

</asp:Content>
