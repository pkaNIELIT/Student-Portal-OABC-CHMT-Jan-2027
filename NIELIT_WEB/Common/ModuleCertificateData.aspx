<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ModuleCertificateData.aspx.cs" Inherits="ModuleCertificateData" Debug="true" EnableSessionState="ReadOnly" %>
<%@ Import Namespace="System" %>

<%@ Register Src="../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
<%-- ================================================================================
      CHANGE LOG  -  "NOT FOUND REGISTRATION NUMBERS" + EXCEL LIST   (new requirement)
      WHAT THE USER ASKED: when downloading Candidate Module Data / Personal Data / Photo, if the database has no data
        for some registration numbers, show a RED line with how many were not found, and next to it a link that downloads
        an Excel file with 3 columns: S.No. | Registration Number | Data Type (Photo / Personal / Module),
        so the user knows which candidates must be re-checked.
      WHAT CHANGED IN THIS FILE (search for "NOT-FOUND CHANGE"):
        1. CSS  : a style for the link inside the red warning line (.module-certificate-data-warning a).
        2. JS   : renderOptions() now writes the red line  "N registration number(s) not found in the database for ..."
                  and adds the link "Download list (Excel)". Clicking it starts the download of
                  ?action=missing&id=<build job id> (answered by the C# file, see McdStreamMissingExcel).
      NOTE: the red line appears only after a "Normal Download Data". "Fast Download Data" re-uses an old file without
        querying the database, so it cannot know which numbers are missing.
      The real work (finding the missing numbers, creating the .xlsx) is done in ModuleCertificateData.aspx.cs.
      ================================================================================ --%>
<%-- ================================================================================
      HOW TO READ THESE COMMENTS
      Comments written like this (server comments) are removed by ASP.NET and never sent to the browser.
      Inside <script> blocks the comments use "//", inside <style> blocks they use /* */.
      The original code was NOT changed. Each comment sits ABOVE the line it explains.
      PICTURE FOR BEGINNERS: this page is a "vending machine".
        * The 3 drop-downs   = buttons where you choose what you want.
        * The green/blue buttons = the coin slot (start the order).
        * The progress overlay = the window where you watch the machine work.
        * The blue panel = the tray where your snack (the ZIP link) drops out.
      EXPLANATION OF THE TWO DIRECTIVE LINES AT THE VERY TOP OF THE FILE (they cannot hold comments):
        <%@ Page ... %>  Title="" = no browser tab title set here; Language="C#" = code is C#;
          MasterPageFile = the common layout (menus, header) this page is placed into;
          AutoEventWireup="true" = Page_Load and similar methods are connected automatically;
          CodeFile / Inherits = the C# file (ModuleCertificateData.aspx.cs) and class that belong to this page;
          Debug="true" = extra debugging info (should be false on a live server);
          EnableSessionState="ReadOnly" = the page may READ the session but not change it (faster, allows parallel AJAX calls).
        <%@ Import Namespace="System" %> = same as "using System;" for code written inside the .aspx.
        <%@ Register ... %> = tells the page that <uc3:PagingBar> is the user control PagingBar.ascx (the page-number bar).
      This first <asp:Content> fills the master page's <head> area (empty here). --%>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<%-- Content2 fills the master page's heading area: this is the page title shown on screen. --%>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    O/A/B/C Module Certificate Data Download
</asp:Content>
<%-- Content3: "Add New" area of the master page - not used, empty. --%>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<%-- Content4: breadcrumb area of the master page - not used, empty. --%>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>
<%-- Content5 = the MAIN area of the page. Everything below (scripts, styles, drop-downs, buttons, grid) goes here. --%>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <%-- SCRIPT BLOCK 1: helper functions for the check boxes of the GridView (select-all / select-one). --%>
    <script language="javascript" type="text/javascript">

        // Global variable: the real HTML id of the GridView on the page. the server writes the real id (ClientID) here before the page is sent to the browser.
        var dtga = "<%= gbapplicant.ClientID %>"
        // Old helper "check all" that calls a shared function CheckUncheckAll (defined in a common script file of the project).
        function CheckAll(Sender, CheckBoxName) {
            // Calls the shared function with the grid id, the clicked check box and the check box name.
            CheckUncheckAll(dtga, Sender, CheckBoxName)
        }
        // Called when the HEADER check box is clicked: tick or untick every row's check box.
        function SelectheaderCheckboxes(headerchk) {
            // Find the grid (an HTML table) on the page.
            var gvcheck = document.getElementById("<%=gbapplicant.ClientID %>");
            // Loop counter.
            var i;
            //Condition to check header checkbox selected or not if that is true checked all checkboxes
            // Header box is ticked -> tick all rows.
            if (headerchk.checked) {
                // Go through every table row (row 0 is the header row).
                for (i = 0; i < gvcheck.rows.length; i++) {
                    // Get all <input> elements in that row; the first one is the check box.
                    var inputs = gvcheck.rows[i].getElementsByTagName('input');
                    // Tick it.
                    inputs[0].checked = true;
                }
            }
            // Header box NOT ticked -> do the opposite: untick every row.
            //if condition fails uncheck all checkboxes in gridview
            else {
                for (i = 0; i < gvcheck.rows.length; i++) {
                    var inputs = gvcheck.rows[i].getElementsByTagName('input');
                    // Untick it.
                    inputs[0].checked = false;
                }
            }
        }

        // Called when a ROW check box is clicked: if all rows are ticked, tick the header box too; otherwise untick it.
        function Selectchildcheckboxes(header) {
            // Copy of the argument (not used later).
            var ck = header;
            // How many row boxes are ticked.
            var count = 0;
            // Find the grid again.
            var gvcheck = document.getElementById("<%=gbapplicant.ClientID %>");
            // Find the header check box.
            var headerchk = document.getElementById(header);
            // Number of rows including the header.
            var rowcount = gvcheck.rows.length;
            //By using this for loop we will count how many checkboxes has checked
            // Start from 1 to skip the header row.
            for (i = 1; i < gvcheck.rows.length; i++) {
                var inputs = gvcheck.rows[i].getElementsByTagName('input');
                // If this row's box is ticked ...
                if (inputs[0].checked) {
                    // ... count it.
                    count++;
                }
            }
            //Condition to check all the checkboxes selected or not
            // All data rows ticked?
            if (count == rowcount - 1) {
                // Yes: tick the header box.
                headerchk.checked = true;
            }
            else {
                // No: untick the header box.
                headerchk.checked = false;
            }
        }

    </script>
    <%-- SCRIPT BLOCK 2: validation before a download starts. --%>
    <script type="text/javascript" language="javascript">
        // Returns true if all three drop-downs have a real choice, false (and an alert) otherwise.
        function Validate() {

            // isSelected() is a shared project function: shows a message and returns false when the drop-down is still "--Select One--".
            // Checks the Course.
            if (!isSelected("<%=ddlCourseName.ClientID %>", "Course Level"))
                return false;
            // Checks the Batch drop-down (plain HTML select with id mcdBatchNumber).
            if (!isSelected("mcdBatchNumber", "Batch Number"))
                return false;
            // Checks the Data File drop-down.
            if (!isSelected("<%=ddlDataFile.ClientID %>", "Data File"))
                return false;
            // Everything selected.
            return true;
        }
    </script>
    <%-- STYLE BLOCK: CSS (look & feel) for the blue download panel and the progress overlay. All class names start with "module-certificate-data-". --%>
    <style type="text/css">
        /* ---------- blue download panel (same look as pnlDownloadOptions on downloadImages_course) ---------- */
        /* Blue download panel: space above, padding, blue border, light-blue background. */
        .module-certificate-data-options { margin-top: 20px; padding: 15px; border: 2px solid #2196F3; background-color: #f0f8ff; }
        /* Panel heading: blue, no top margin. */
        .module-certificate-data-options h3 { color: #2196F3; margin-top: 0; }
        /* Green information line (file name, records, size). */
        .module-certificate-data-info { margin-bottom: 15px; font-weight: bold; color: darkgreen; }
        /* Red warning line. */
        .module-certificate-data-warning { margin-bottom: 15px; font-weight: bold; color: red; }
        /* NOT-FOUND CHANGE: the "Download list (Excel)" link inside the red line: dark red, underlined, a little space on the left. */
        .module-certificate-data-warning a { margin-left: 10px; color: #b91c1c; text-decoration: underline; cursor: pointer; }
        /* White box that lists the downloadable files; scrolls if taller than 400px. */
        .module-certificate-data-list { padding: 10px; background-color: white; border: 1px solid #ddd; max-height: 400px; overflow-y: auto; }
        /* Heading inside the white box. */
        .module-certificate-data-list h4 { margin-top: 0; color: #333; }
        /* Hint text inside the white box (grey). */
        .module-certificate-data-list p { color: #666; }
        /* One row (one download link) with a thin line below. */
        .module-certificate-data-row { padding: 8px 8px 8px 20px; margin: 5px 0; border-bottom: 1px solid #eee; }
        /* Download link: blue, bold, no underline. */
        .module-certificate-data-row a { font-size: 14px; font-weight: bold; color: #2196F3; text-decoration: none; cursor: pointer; }
        /* Underline when the mouse is over the link. */
        .module-certificate-data-row a:hover { text-decoration: underline; }
        /* Small grey text after the link (size, photo range). */
        .module-certificate-data-row span { margin-left: 15px; color: #666; font-size: 12px; }
        /* Grey style for a disabled item. */
        .module-certificate-data-disabled { font-size: 14px; font-weight: bold; color: #aaa; }
        /* Big red bold text for the error message line. */
        .module-certificate-data-error-line { color: red; font-weight: bold; font-size: 12pt; }

        /* ---------- full-screen progress overlay (blurred background) ---------- */
        /* Full-screen dark layer (fixed position, covers the whole window, above everything: z-index 99999) with a BLUR of the page behind. */
        .module-certificate-data-overlay { position: fixed; left: 0; top: 0; right: 0; bottom: 0; z-index: 99999;
            background: rgba(15, 23, 42, 0.55); -webkit-backdrop-filter: blur(6px); backdrop-filter: blur(6px); }
        /* The white box in the middle of the screen: left/top 50% and negative margins centre it; rounded corners; shadow. */
        .module-certificate-data-card { position: absolute; left: 50%; top: 50%; width: 440px; max-width: 90%; margin: -110px 0 0 -220px;
            background: #fff; border-radius: 10px; padding: 24px 26px; box-shadow: 0 12px 40px rgba(0,0,0,.35);
            font-family: Segoe UI, Arial, sans-serif; text-align: center; }
        /* Big title text in the card. */
        .module-certificate-data-title { font-size: 18px; font-weight: 600; color: #1f2937; margin-bottom: 6px; }
        /* Smaller text under the title (current message). */
        .module-certificate-data-sub { font-size: 13px; color: #4b5563; min-height: 18px; margin-bottom: 16px; word-wrap: break-word; }
        /* Grey track of the progress bar. */
        .module-certificate-data-bar { height: 14px; background: #e5e7eb; border-radius: 7px; overflow: hidden; position: relative; }
        /* The blue moving part; its width is changed by JavaScript (0%..100%); striped, animated pattern. */
        .module-certificate-data-fill { height: 100%; width: 0; background: #2196F3; border-radius: 7px; transition: width .4s ease;
            background-image: linear-gradient(45deg, rgba(255,255,255,.25) 25%, transparent 25%, transparent 50%, rgba(255,255,255,.25) 50%, rgba(255,255,255,.25) 75%, transparent 75%);
            background-size: 28px 28px; animation: module-certificate-data-stripes 1s linear infinite; }
        /* Used when the percent is unknown: the blue part slides back and forth. */
        .module-certificate-data-indeterminate .module-certificate-data-fill { position: absolute; animation: module-certificate-data-slide 1.3s ease-in-out infinite, module-certificate-data-stripes 1s linear infinite; }
        /* Row under the bar: percent on the left, count in the middle, elapsed time on the right. */
        .module-certificate-data-meta { display: flex; justify-content: space-between; font-size: 12px; color: #6b7280; margin-top: 8px; }
        /* Minimum width for those texts. */
        .module-certificate-data-meta span { min-width: 60px; }
        /* Space above the Cancel/Close buttons. */
        .module-certificate-data-actions { margin-top: 18px; }
        /* Space above the "click here if the download doesn't start" link. */
        .module-certificate-data-link { margin-top: 12px; font-size: 13px; }
        /* Success state: title turns green. */
        .module-certificate-data-ok .module-certificate-data-title { color: #15803d; }
        /* Error state: title turns red. */
        .module-certificate-data-error .module-certificate-data-title { color: #b91c1c; }
        /* Button look (Cancel, Close, Download All). */
        .module-certificate-data-btn { padding: 6px 16px; margin: 0 4px; border: 1px solid #9ca3af; background: #f3f4f6; color: #111827;
            border-radius: 5px; cursor: pointer; font-size: 13px; }
        /* Slightly darker when hovered. */
        .module-certificate-data-btn:hover { background: #e5e7eb; }
        /* Blue main button (Close, Download All). */
        .module-certificate-data-primary { background: #2196F3; border-color: #1976d2; color: #fff; }
        /* Darker blue on hover. */
        .module-certificate-data-primary:hover { background: #1976d2; }
        /* Animation moving the stripes (version for old WebKit browsers). */
        @-webkit-keyframes module-certificate-data-stripes { from { background-position: 0 0; } to { background-position: 28px 0; } }
        /* Same animation, standard version. */
        @keyframes module-certificate-data-stripes { from { background-position: 0 0; } to { background-position: 28px 0; } }
        /* Animation sliding the bar from left to right (unknown progress). */
        @keyframes module-certificate-data-slide { 0% { left: -40%; } 100% { left: 100%; } }
    </style>
    <%-- SCRIPT BLOCK 3: the main browser program. It starts the job, shows progress, fills the blue panel and starts the real download.
         It is wrapped in a "module" (function that runs at once) so its variables don't clash with other scripts.
         HOW IT TALKS TO THE SERVER: it sends small AJAX requests to THIS SAME PAGE (?action=start / status / pack / cancel / batches / file).
         The C# code in OnPreInit answers them with JSON. No page reload happens. --%>
    <script type="text/javascript">
        /* progress overlay + batch loader + ZIP download panel for ModuleCertificateData.aspx
           Plain ES5, no libraries. */
        // Create the object ModuleCertificateDataDownload; everything inside "(function () { ... })()" is private except what is returned at the end.
        var ModuleCertificateDataDownload = (function () {
            // Strict mode: JavaScript is stricter and catches mistakes earlier.
            'use strict';

            // Settings from the init call at the bottom (handler URL and element ids).
            var cfg = null;
            // pollTimer = timer that asks the server for status; tickTimer = timer that updates the "Elapsed" clock every second.
            var pollTimer = null, tickTimer = null;
            // jobId = id of the current server job; jobKind = 'build' or 'pack'; startedAt = start time; failCount = how many network failures in a row.
            var jobId = null, jobKind = null, startedAt = 0, failCount = 0;
            // Id of the finished BUILD job (needed to ask for ZIPs).
            var buildId = null;
            // Result of the last build (file name, size, photo parts) used by "Download All".
            var lastResult = null;                    // result of the last build (used by "Download All")
            // State of a running "Download All" (how many parts, which one now, cancelled?).
            var chain = null;                         // state of a running "Download All"
            // Counter that lets us ignore old batch replies if the user quickly picks another course.
            var batchReq = 0;                         // ignores out-of-order batch responses
            // Counter to give each hidden download iframe a unique id.
            var frameCount = 0;

            // Short name for document.getElementById.
            function $(id) { return document.getElementById(id); }
            // Prefix of all element ids in the HTML below (e.g. moduleCertificateDataOverlay).
            var P = 'moduleCertificateData';          // element id prefix
            // E('Overlay') -> the element with id moduleCertificateDataOverlay.
            function E(name) { return $(P + name); }
            // Prefix of CSS class names.
            var C = 'module-certificate-data-';       // css class prefix

            // ---------------------------------------------------------------- helpers
            // Turns a number of bytes into text like "12.3 MB".
            function fmtBytes(b) {
                // Under 1 KB: show bytes.
                if (b < 1024) return b + ' B';
                // Under 1 MB: show KB with 1 decimal.
                if (b < 1048576) return (b / 1024).toFixed(1) + ' KB';
                // Under 1 GB: show MB.
                if (b < 1073741824) return (b / 1048576).toFixed(1) + ' MB';
                // Otherwise GB with 2 decimals.
                return (b / 1073741824).toFixed(2) + ' GB';
            }
            // Puts commas in big numbers: 12345 -> "12,345" (regular expression adds a comma every 3 digits).
            function fmtNum(n) { return String(n).replace(/\B(?=(\d{3})+(?!\d))/g, ','); }
            // Seconds -> "mm:ss".
            function fmtTime(sec) {
                // Whole minutes and leftover seconds.
                var m = Math.floor(sec / 60), s = sec % 60;
                // Add a leading zero when below 10 -> "05:07".
                return (m < 10 ? '0' : '') + m + ':' + (s < 10 ? '0' : '') + s;
            }
            // Creates an HTML element with a class and text (safe: text is added as text, not as HTML, so no script injection).
            function el(tag, cls, text) {
                // Create the element.
                var e = document.createElement(tag);
                // Set its CSS class.
                if (cls) e.className = cls;
                // Add text if given.
                if (text !== undefined && text !== null) e.appendChild(document.createTextNode(text));
                // Return the new element.
                return e;
            }
            // Remove all children of an element.
            function clear(node) { while (node.firstChild) node.removeChild(node.firstChild); }
            // Replace the content of an element with plain text.
            function setText(node, text) { clear(node); node.appendChild(document.createTextNode(text)); }

            // Small AJAX helper: sends a GET or POST and calls cb(statusCode, jsonObject) when the answer arrives.
            function ajax(method, url, data, cb) {
                // The browser object that makes the request.
                var x = new XMLHttpRequest();
                // Prepare it; true = asynchronous (page stays usable).
                x.open(method, url, true);
                // Add the header the server checks (CSRF guard).
                x.setRequestHeader('X-Requested-With', 'XMLHttpRequest');
                // Body of the request (only for POST).
                var body = null;
                // For POST: ...
                if (method === 'POST') {
                    // ... say the data is sent like a normal form ...
                    x.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded');
                    // ... build "key=value" pieces ...
                    var parts = [];
                    // ... for every key in the data object ...
                    for (var k in data) { if (data.hasOwnProperty(k)) parts.push(encodeURIComponent(k) + '=' + encodeURIComponent(data[k])); }
                    // ... join them with & (encodeURIComponent made values safe).
                    body = parts.join('&');
                }
                // Called whenever the request state changes.
                x.onreadystatechange = function () {
                    // 4 = finished. Ignore other states.
                    if (x.readyState !== 4) return;
                    // Will hold the parsed answer.
                    var json = null;
                    // Try to read the answer as JSON; if it isn't JSON keep null.
                    try { json = JSON.parse(x.responseText); } catch (e) { }
                    // Give the HTTP status and the JSON to the caller.
                    cb(x.status, json);
                };
                // Send the request.
                x.send(body);
            }

            // ---------------------------------------------------------------- batch drop-down (fast, no postback)
            // Fills the Batch drop-down when the Course changes (calls ?action=batches). Replaces an old slow postback.
            function loadBatches(courseId) {
                // The batch <select>.
                var sel = $(cfg.batch);
                // Ticket number for this request; only the newest ticket is allowed to update the list.
                var token = ++batchReq;
                // Clear the red message line.
                setText(E('Message'), '');
                // Remove all old options.
                clear(sel);
                // Add the first option back.
                sel.options[0] = new Option('--Select One--', '0');
                // No real course chosen: stop here (list only has "--Select One--").
                if (!courseId || courseId === '0') { sel.disabled = false; return; }

                // Show "Loading batches..." while waiting ...
                sel.options[0].text = 'Loading batches...';
                // ... and lock the list.
                sel.disabled = true;
                // Ask the server for the batches; "&_=time" makes the URL unique so the browser never uses a cached answer.
                ajax('GET', cfg.handler + '?action=batches&courseId=' + encodeURIComponent(courseId) + '&_=' + new Date().getTime(), null, function (status, d) {
                    // Another course was picked meanwhile: ignore this old answer.
                    if (token !== batchReq) return;                 // a newer course was picked meanwhile
                    // Unlock the list.
                    sel.disabled = false;
                    // Restore the first option's text.
                    sel.options[0].text = '--Select One--';
                    // Error: show the message under the buttons and stop.
                    if (!d || status >= 400 || !d.items) {
                        // Show the server's error, or a default message.
                        setText(E('Message'), d && d.error ? d.error : 'Could not load the batch list. Please select the course again.');
                        return;
                    }
                    // For each batch received ...
                    for (var i = 0; i < d.items.length; i++) {
                        // ... add an option: text like "15 (count: 230)", value = batch id.
                        sel.options[sel.options.length] = new Option(d.items[i].text, String(d.items[i].id));
                    }
                });
            }

            // ---------------------------------------------------------------- overlay
            // Shows the full-screen progress window.
            function showOverlay(title, sub) {
                // Big title.
                setText(E('Title'), title);
                // Small text.
                setText(E('Sub'), sub || '');
                // Normal look (removes ok/error colours).
                E('Overlay').className = C + 'overlay';
                // Make it visible.
                E('Overlay').style.display = 'block';
                // Show the Cancel button.
                E('Cancel').style.display = '';
                // Hide the Close button.
                E('Close').style.display = 'none';
                // Hide the "click here" link.
                E('LinkWrap').style.display = 'none';
                // Show the progress bar.
                E('Bar').style.display = '';
                // Show the percent/count/elapsed row.
                E('Meta').style.display = '';
                // Start with the "unknown progress" sliding bar.
                setBar(-1, '');
                // Clear the "x of y" text.
                setText(E('Count'), '');
                // Stop the page behind from scrolling.
                document.body.style.overflow = 'hidden';
                // Remember the start time.
                startedAt = new Date().getTime();
                // Reset the clock text.
                setText(E('Elapsed'), '00:00');
                // Stop an older clock if any.
                if (tickTimer) clearInterval(tickTimer);
                // Every 1000 ms ...
                tickTimer = setInterval(function () {
                    // ... show seconds since start as mm:ss.
                    setText(E('Elapsed'), fmtTime(Math.floor((new Date().getTime() - startedAt) / 1000)));
                }, 1000);
            }
            // Hides the progress window.
            function hideOverlay() {
                // Hide.
                E('Overlay').style.display = 'none';
                // Allow page scrolling again.
                document.body.style.overflow = '';
                // Stop the clock.
                if (tickTimer) { clearInterval(tickTimer); tickTimer = null; }
            }
            // Sets the progress bar: pct < 0 means "unknown", otherwise 0..100.
            function setBar(pct, msg) {
                // The moving part and the track.
                var fill = E('Fill'), bar = E('Bar');
                // Unknown progress:
                if (pct < 0) {
                    // Switch to sliding animation,
                    bar.className = C + 'bar ' + C + 'indeterminate';
                    // make the moving part 40% wide,
                    fill.style.width = '40%';
                    // and show no percent text.
                    setText(E('Pct'), '');
                } else {
                    // Known progress: normal bar.
                    bar.className = C + 'bar';
                    // Set the width to the percent.
                    fill.style.width = pct + '%';
                    // Show e.g. "47%".
                    setText(E('Pct'), Math.floor(pct) + '%');
                    // Tell screen readers the value.
                    bar.setAttribute('aria-valuenow', Math.floor(pct));
                }
                // Update the small message if one is given.
                if (msg) setText(E('Sub'), msg);
            }
            // Shows the red error state.
            function showError(msg) {
                // Cancel any "Download All" run.
                chain = null;
                // Stop asking the server.
                stopPolling();
                // Stop the clock.
                if (tickTimer) { clearInterval(tickTimer); tickTimer = null; }
                // Red title style.
                E('Overlay').className = C + 'overlay ' + C + 'error';
                // Title text.
                setText(E('Title'), 'Could not complete the request');
                // Error message.
                setText(E('Sub'), msg || 'Unknown error.');
                // Hide the bar.
                E('Bar').style.display = 'none';
                // Hide percent/time row.
                E('Meta').style.display = 'none';
                // Hide Cancel.
                E('Cancel').style.display = 'none';
                // Show Close.
                E('Close').style.display = '';
                // No download link.
                E('LinkWrap').style.display = 'none';
                // Also show the message in the red line below the buttons.
                setText(E('Message'), msg || 'Unknown error.');
            }

            // ---------------------------------------------------------------- polling
            // Stops the status timer.
            function stopPolling() { if (pollTimer) { clearTimeout(pollTimer); pollTimer = null; } }

            // Asks the server "how far is the job?" and reacts. It repeats itself every second while the job is running.
            function poll() {
                // Request: ?action=status&id=<jobId>.
                ajax('GET', cfg.handler + '?action=status&id=' + encodeURIComponent(jobId) + '&_=' + new Date().getTime(), null, function (status, d) {
                    // Network problem (status 0) or server crash without JSON:
                    if (status === 0 || (status >= 500 && !d)) {
                        // Try again in 2 s, up to 6 times in a row ...
                        if (++failCount < 6) { pollTimer = setTimeout(poll, 2000); return; }
                        // ... then give up with an error.
                        showError('Lost connection to the server. Please try again.');
                        return;
                    }
                    // Success: reset the failure counter.
                    failCount = 0;
                    // Server sent an error: show it.
                    if (!d || status >= 400) { showError(d && d.error ? d.error : 'Request failed (' + status + ').'); return; }

                    // Job still working:
                    if (d.state === 'queued' || d.state === 'running') {
                        // Update the bar (unknown while queued, real percent while running) and the message.
                        setBar(d.state === 'queued' ? -1 : d.percent, d.message);
                        // Show "125 of 500" when known.
                        setText(E('Count'), (d.total > 0 && d.processed > 0) ? fmtNum(d.processed) + ' of ' + fmtNum(d.total) : '');
                        // Ask again after 1 second.
                        pollTimer = setTimeout(poll, 1000);
                    // Job finished OK:
                    } else if (d.state === 'done') {
                        // Show 100%.
                        setBar(100, 'Completed.');
                        // A BUILD finished -> remember its id, hide the overlay and draw the blue panel with the result.
                        if (jobKind === 'build') { buildId = jobId; hideOverlay(); renderOptions(d.result); }
                        // A pack finished during "Download All": start this part's download, then prepare the next part.
                        else if (chain) { startDownload(d.url); nextChainPart(); }     // "Download All": start this part, prepare the next
                        // A single pack finished: show "Your download is ready" and start the download.
                        else { finishDownload(d); }
                    // Cancelled: forget "Download All" and hide the window.
                    } else if (d.state === 'cancelled') {
                        chain = null;
                        hideOverlay();
                    } else {
                        // Any other state (error): show the error text.
                        showError(d.error || 'The request failed.');
                    }
                });
            }

            // ---------------------------------------------------------------- start (Fast / Normal)
            // Called by the green/blue buttons: begins a build ('fast' or 'normal').
            function start(mode) {
                // true for the Fast button.
                var fast = (mode === 'fast');
                // Forget older results.
                chain = null; lastResult = null;
                // Hide the old blue panel.
                E('Options').style.display = 'none';
                // Clear the red message.
                setText(E('Message'), '');
                // Show the progress window with a suitable title.
                showOverlay(fast ? 'Looking for the existing file' : 'Preparing your file', 'Contacting the server...');
                // POST to this page: action=start plus the three chosen values (course, batch, data file) and the mode.
                ajax('POST', cfg.handler,
                    { action: 'start', mode: fast ? 'fast' : 'normal', courseId: $(cfg.course).value, batchId: $(cfg.batch).value, dataFile: $(cfg.file).value },
                    function (status, d) {
                        // Server refused (e.g. "Please select a Course Name"): show the error.
                        if (!d || status >= 400 || !d.jobId) { showError(d && d.error ? d.error : 'Could not start the request (' + status + ').'); return; }
                        // Remember the new job's id and kind.
                        jobKind = 'build'; jobId = d.jobId; failCount = 0;
                        // Start asking for progress.
                        poll();
                    });
                // Returning false stops the ASP.NET button from posting the page back.
                return false;                                   // never post the page back
            }

            // ---------------------------------------------------------------- ZIP (one file, or one photo part)
            // Asks the server to make a ZIP (part = photo part number, 0 for the Access file).
            function pack(part) {
                // Title text (shows "part 2 of 5" during Download All).
                var title = chain ? 'Preparing part ' + chain.i + ' of ' + chain.n : 'Compressing to ZIP';
                // Show the progress window.
                showOverlay(title, 'Please keep this page open...');
                // POST action=pack with the build id, format zip and the part number.
                ajax('POST', cfg.handler, { action: 'pack', id: buildId, format: 'zip', part: part || 0 }, function (status, d) {
                    // Error: show it.
                    if (!d || status >= 400 || !d.jobId) { showError(d && d.error ? d.error : 'Could not start the request (' + status + ').'); return; }
                    // Now we follow a pack job.
                    jobKind = 'pack'; jobId = d.jobId; failCount = 0;
                    poll();
                });
            }

            // starts a browser download in a hidden iframe (attachment response: the page stays where it is)
            // Starts the browser's download without leaving the page: a hidden iframe loads the file URL (the server sends it as an attachment).
            function startDownload(url) {
                // Create the iframe.
                var f = document.createElement('iframe');
                // Unique id.
                f.id = P + 'Frame' + (++frameCount);
                // Invisible.
                f.style.display = 'none';
                // Add to the page.
                document.body.appendChild(f);
                // Load the URL = the download starts.
                f.src = url;
            }

            // Shows "Your download is ready" and starts the download.
            function finishDownload(d) {
                stopPolling();
                if (tickTimer) { clearInterval(tickTimer); tickTimer = null; }
                // Green title style.
                E('Overlay').className = C + 'overlay ' + C + 'ok';
                // Title.
                setText(E('Title'), 'Your download is ready');
                // File name + info text.
                setText(E('Sub'), d.fileName + ' - the download should start automatically.');
                // Hide Cancel.
                E('Cancel').style.display = 'none';
                // Show Close.
                E('Close').style.display = '';
                // Set the manual download link.
                E('Link').href = d.url;
                // Show the manual link.
                E('LinkWrap').style.display = '';
                // Start the automatic download.
                startDownload(d.url);
            }

            // ---------------------------------------------------------------- Download All (photo parts, one after another)
            // "Download All": makes and downloads every photo ZIP part one after another.
            function downloadAll() {
                // Only for photos.
                if (!lastResult || lastResult.kind !== 'photos' || !buildId) return;
                // Create the chain state: n parts, i = 0 done, not cancelled.
                chain = { n: lastResult.parts.length, i: 0, cancelled: false };
                // Start with the first part.
                nextChainPart();
            }
            // Moves to the next part.
            function nextChainPart() {
                // Chain stopped: do nothing.
                if (!chain) return;
                // User cancelled: stop and hide.
                if (chain.cancelled) { chain = null; hideOverlay(); return; }
                // All parts done: show the final message.
                if (chain.i >= chain.n) { finishChain(); return; }
                // Next part number.
                chain.i++;
                // Make this part's ZIP (when ready, poll() starts its download and calls nextChainPart again).
                pack(lastResult.parts[chain.i - 1].n);
            }
            // Shows "All downloads started".
            function finishChain() {
                // Number of parts.
                var n = chain.n;
                // End the chain.
                chain = null;
                // Stop polling.
                stopPolling();
                // Stop the clock.
                if (tickTimer) { clearInterval(tickTimer); tickTimer = null; }
                // Green style.
                E('Overlay').className = C + 'overlay ' + C + 'ok';
                // Title.
                setText(E('Title'), 'All downloads started');
                // Tell the user to allow multiple downloads if the browser asks.
                setText(E('Sub'), n + ' ZIP files are downloading. If your browser asks, allow multiple downloads for this site. A file that did not start can be downloaded from the list.');
                // Hide Cancel.
                E('Cancel').style.display = 'none';
                // Show Close.
                E('Close').style.display = '';
                // Hide the single link.
                E('LinkWrap').style.display = 'none';
            }

            // ---------------------------------------------------------------- blue download panel
            // Creates a clickable link <a> that runs "handler" when clicked.
            function link(text, handler) {
                // Create the link.
                var a = el('a', '', text);
                // Fake address (no navigation).
                a.href = '#';
                // On click run the handler and cancel the normal link behaviour.
                a.onclick = function () { handler(); return false; };
                // Return the link.
                return a;
            }

            // Draws the BLUE DOWNLOAD PANEL from the result "r" sent by the server.
            function renderOptions(r) {
                // Remember it (for Download All).
                lastResult = r;
                // The place where the links go.
                var rows = E('Rows');
                // Remove old links.
                clear(rows);
                // Part size in MB (500).
                var mb = Math.round(r.maxPartBytes / 1048576);

                // green information line
                // Text of the green line.
                var info;
                // Fast download: "Using the existing file created on ... (no database query was made)".
                if (r.reused) info = 'Using the existing ' + (r.kind === 'photos' ? 'folder' : 'file') + ' created on ' + r.createdOn + ' (no database query was made): ' + r.name;
                // Normal download: "File created: ..." or "Photo folder created: ...".
                else info = (r.kind === 'photos' ? 'Photo folder created: ' : 'File created: ') + r.name;
                // Add record/photo count and size.
                info += '  |  ' + (r.records > 0 ? fmtNum(r.records) + (r.kind === 'photos' ? ' photos  |  ' : ' records  |  ') : '') + fmtBytes(r.sizeBytes);
                // Show the green line.
                setText(E('Info'), info);
                // Show the red warning (if any).
                setText(E('Warning'), r.warning || '');
                // NOT-FOUND CHANGE: if some registration numbers have no data in the database, add a red line saying how many,
                // plus a link that downloads an Excel list (S.No. | Registration Number | Data Type) so the user can re-check them.
                if (r.missingCount > 0) {
                    // Keep any existing warning text and put the new message after it.
                    var wbox = E('Warning');
                    var wmsg = fmtNum(r.missingCount) + ' registration number(s) not found in the database for ' + r.title + '. Kindly find those Registration Numbers in Excel Sheet Link. -';
                    setText(wbox, (r.warning ? r.warning + '  ' : '') + wmsg);
                    // The link: starts the download of the Excel in a hidden iframe (the page stays where it is).
                    wbox.appendChild(link('Download List (Excel)', function () {
                        startDownload(cfg.handler + '?action=missing&id=' + encodeURIComponent(buildId) + '&_=' + new Date().getTime());
                    }));
                }

                // Access file: one single ZIP link.
                if (r.kind === 'accdb') {
                    // Panel heading.
                    setText(E('OptionsHeading'), 'Download ' + r.title + ' (ZIP)');
                    // List heading.
                    setText(E('ListHeading'), 'Available File:');
                    // Hint text.
                    setText(E('ListHint'), 'Click the file below to download it as a ZIP (it contains ' + r.name + '):');
                    // One row.
                    var row = el('div', C + 'row');
                    // Link text = file name with .zip; clicking it calls pack(0).
                    row.appendChild(link(r.name.replace(/\.accdb$/i, '') + '.zip', function () { pack(0); }));
                    // Grey info text next to the link.
                    row.appendChild(el('span', '', '(ZIP, Access database ' + fmtBytes(r.sizeBytes) + ' before compression)'));
                    // Add the row to the panel.
                    rows.appendChild(row);
                } else {
                    // Photos: number of ZIP parts.
                    var n = r.parts.length;
                    // Heading with the part size.
                    setText(E('OptionsHeading'), 'Download ZIP Files (' + mb + ' MB per part)');
                    // Heading with the count.
                    setText(E('ListHeading'), 'Available Files (' + n + '):');
                    // Hint text.
                    setText(E('ListHint'), 'Click any file below to download (each part is up to ' + mb + ' MB). Every ZIP contains the folder "' + r.name + '":');
                    // More than one part: also give a "Download All" button.
                    if (n > 1) {
                        // Row for that button.
                        var all = el('div', C + 'row');
                        // Create the button.
                        var b = el('button', C + 'btn ' + C + 'primary', 'Download All (' + n + ' ZIP files)');
                        // Plain button (does not submit a form).
                        b.type = 'button';
                        // Clicking runs downloadAll().
                        b.onclick = function () { downloadAll(); return false; };
                        // Put the button in the row.
                        all.appendChild(b);
                        // Explanation text next to it.
                        all.appendChild(el('span', '', 'Prepares and downloads every part, one after another.'));
                        // Add the row.
                        rows.appendChild(all);
                    }
                    // For each part make one link.
                    r.parts.forEach(function (p) {
                        // Row for this part.
                        var prow = el('div', C + 'row');
                        // Link text such as "Download_2_out_of_5" (+ .zip).
                        var stem = 'Download_' + p.n + '_out_of_' + n;
                        // Link: clicking calls pack(partNumber).
                        prow.appendChild(link(stem + '.zip', function () { pack(p.n); }));
                        // Grey text: which photos are in this part and its size.
                        prow.appendChild(el('span', '', '(Photos: ' + fmtNum(p.from) + ' - ' + fmtNum(p.to) + ', Size: ~' + fmtBytes(p.sizeBytes) + ')'));
                        // Add the row.
                        rows.appendChild(prow);
                    });
                }
                // Show the blue panel.
                E('Options').style.display = 'block';
                // Scroll so the panel is visible (ignore errors in old browsers).
                try { E('Options').scrollIntoView(false); } catch (e) { }
            }

            // ---------------------------------------------------------------- init
            // Connects the buttons once the page is ready.
            function bind() {
                // When Cancel is clicked ...
                E('Cancel').onclick = function () {
                    // ... stop "Download All" after the current part ...
                    if (chain) chain.cancelled = true;
                    // ... nothing to cancel if there is no job ...
                    if (!jobId) return;
                    // ... tell the server to cancel the job ...
                    ajax('POST', cfg.handler, { action: 'cancel', id: jobId }, function () { });
                    // ... and show "Cancelling...".
                    setText(E('Sub'), 'Cancelling...');
                };
                // Close button: stop polling and hide the window.
                E('Close').onclick = function () { stopPolling(); hideOverlay(); };
                // course already selected (e.g. after a page reload): fill the batch list
                // The Course drop-down.
                var c = $(cfg.course);
                // If a course is already selected (page reloaded) fill the batch list now.
                if (c && c.value && c.value !== '0') loadBatches(c.value);
            }

            // the init script sits above the overlay markup, so wait until the DOM is ready
            // Called once from the last script with the settings.
            function init(c) {
                // Save the settings.
                cfg = c;
                // Page still loading: wait for DOMContentLoaded (or onload for very old IE) before calling bind().
                if (document.readyState === 'loading') {
                    // Modern browsers.
                    if (document.addEventListener) document.addEventListener('DOMContentLoaded', bind, false);
                    // Very old Internet Explorer.
                    else window.attachEvent('onload', bind);
                // Page already loaded: bind now.
                } else { bind(); }
            }

            // Public parts of the module: init, start, loadBatches (used by buttons and the drop-down).
            return { init: init, start: start, loadBatches: loadBatches };
        // End of the module and run it immediately.
        })();
    </script>
    <%-- SCRIPT BLOCK 4: starts the program above and gives it the settings it needs. --%>
    <script type="text/javascript">
        // Call init with a settings object:
        ModuleCertificateDataDownload.init({
            // URL of this very page (the server writes it safely using McdJsString from the C# file) - AJAX calls go here.
            handler: '<%= McdJsString(Request.Url.AbsolutePath) %>',
            // Real HTML id of the Course drop-down (ASP.NET changes ids, so the server writes the real one).
            course: '<%= ddlCourseName.ClientID %>',
            // Id of the plain Batch drop-down.
            batch: 'mcdBatchNumber',
            // Real HTML id of the Data File drop-down.
            file: '<%= ddlDataFile.ClientID %>'
        });
    </script>
 
    <%-- FORM TABLE: row 1 = captions, row 2 = the three drop-downs. --%>
    <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
        <tr>
            <td style="width: 33%;">
                <%-- Caption "Course Name *" (the <b class='mandatory'> shows the red star). SkinID gives the project's caption style. --%>
                <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="Course Name &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
            </td>
            <td style="width: 33%;">
                <%-- Caption "Batch Number *". --%>
                <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Batch Number &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
            </td>
            <td style="width: 33%;">
                <%-- Caption "Data File *". --%>
                <asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Data File &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
            </td>
        </tr>
        <%-- Second row (zebra style "even"). --%>
        <tr class="even">
            <td style="width: 33%;">
                <%-- Course drop-down (filled by C# BindCourseLevel). AutoPostBack="False" = no page reload on change;
                     onchange runs JavaScript loadBatches(selectedValue) to fill the batch list by AJAX. --%>
                <asp:DropDownList ID="ddlCourseName" runat="server" Height="22px" SkinID="ddl250"
                    AutoPostBack="False" onchange="ModuleCertificateDataDownload.loadBatches(this.value);">
                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                </asp:DropDownList>
            </td>
            <td style="width: 33%;">
                <%-- Plain HTML drop-down, filled by AJAX (action=batches) when the Course changes: no page postback / spinner --%>
                <%-- Batch drop-down: a plain HTML select (not a server control) filled by JavaScript. Its value is sent by the script, not by a form postback. --%>
                <select id="mcdBatchNumber" name="mcdBatchNumber" style="width: 250px; height: 22px;">
                    <option value="0">--Select One--</option>
                </select>
            </td>
            <td style="width: 33%;">
                <%-- Data File drop-down with fixed choices: --%>
                <asp:DropDownList ID="ddlDataFile" runat="server" Height="22px" SkinID="ddl250">
                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                    <%-- Values: 1 = Candidate Module Data, 2 = Candidate Personal Data, 3 = Candidate Photo (the C# code uses these numbers). --%>
                    <asp:ListItem Value="1">Candidate Module Data</asp:ListItem>
                    <asp:ListItem Value="2">Candidate Personal Data</asp:ListItem>
                    <asp:ListItem Value="3">Candidate Photo</asp:ListItem>
                </asp:DropDownList>
            </td>
        </tr>
    </table>
    <%-- Button bar (aligned right). --%>
    <div style="text-align: right; margin-top: 10px">
        <%-- Download is handled by AJAX (script in this page -> this page's own code-behind); no page postback for the two download buttons. --%>
        <%-- Left side: label for a message (lblDownloadDetailsCount, red style). --%>
        <div style="float: left; background: lightcoral; color: black">
            <asp:Label runat="server" ID="lblDownloadDetailsCount" CssClass="error" Width="100%"></asp:Label>
        </div>
        <%-- Another message label (red text). --%>
        <asp:Label ID="warning" runat="server" Text="" ForeColor="Red"></asp:Label>

        <%-- Right side: the buttons. --%>
        <div style="float: right">
            <%-- GREEN "Fast Download Data" button. UseSubmitBehavior="false" avoids a form submit;
                 OnClientClick: Validate() must be true, then start('fast'). The JavaScript returns false so the page is never posted back. --%>
            <asp:Button ID="btnFastDownload" runat="server" Text="Fast Download Data" UseSubmitBehavior="false"
                OnClientClick="return Validate() && ModuleCertificateDataDownload.start('fast');"
                Style="background-color: #28a745; color: white; font-weight: bold; margin-right: 5px;"
                ToolTip="Based on Last Creation - Uses the existing file/folder in the Download folder, no database query" />

            <%-- BLUE "Normal Download Data": same, but start('normal') (builds a fresh file from the database). --%>
            <asp:Button ID="btnNormalDownload" runat="server" Text="Normal Download Data" UseSubmitBehavior="false"
                OnClientClick="return Validate() && ModuleCertificateDataDownload.start('normal');"
                Style="background-color: #007bff; color: white; margin-right: 5px;"
                ToolTip="Recreation - Creates a fresh file from the database" />

            <%-- Reset: a real postback; C# btnReset_Click clears the drop-downs. --%>
            <asp:Button ID="btnReset" runat="server" Text="Reset" OnClick="btnReset_Click"
                ToolTip="Clear all selections" />
        </div>
    </div>

    <div style="margin-top: 10px; clear: both;">
        <%-- Red text line where JavaScript shows error messages. --%>
        <span id="moduleCertificateDataMessage" class="module-certificate-data-error-line"></span>
    </div>

    <%-- Blue download panel: filled by the script above once the file is ready --%>
    <%-- BLUE DOWNLOAD PANEL: hidden at first (display:none); JavaScript fills and shows it when the file is ready. --%>
    <div id="moduleCertificateDataOptions" class="module-certificate-data-options" style="display: none">
        <%-- Panel heading (text set by JavaScript). --%>
        <h3 id="moduleCertificateDataOptionsHeading">Download Files</h3>
        <%-- Green info line. --%>
        <div id="moduleCertificateDataInfo" class="module-certificate-data-info"></div>
        <%-- Red warning line. --%>
        <div id="moduleCertificateDataWarning" class="module-certificate-data-warning"></div>
        <%-- White list box. --%>
        <div class="module-certificate-data-list">
            <%-- List heading. --%>
            <h4 id="moduleCertificateDataListHeading">Available Files:</h4>
            <%-- Hint text. --%>
            <p id="moduleCertificateDataListHint"></p>
            <%-- The download links are inserted here. --%>
            <div id="moduleCertificateDataRows"></div>
        </div>
    </div>

    <%-- Full-screen progress overlay (blurred background) --%>
    <%-- PROGRESS OVERLAY: hidden at first. role="dialog" / aria-* help screen readers. --%>
    <div id="moduleCertificateDataOverlay" class="module-certificate-data-overlay" style="display: none" role="dialog" aria-modal="true" aria-live="polite">
        <%-- White card in the middle. --%>
        <div class="module-certificate-data-card">
            <%-- Title. --%>
            <div class="module-certificate-data-title" id="moduleCertificateDataTitle">Preparing your file</div>
            <%-- Message text. --%>
            <div class="module-certificate-data-sub" id="moduleCertificateDataSub">Please keep this page open...</div>
            <%-- Progress track (role="progressbar", 0..100). --%>
            <div class="module-certificate-data-bar" id="moduleCertificateDataBar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="0">
                <%-- Moving blue part (JavaScript sets its width). --%>
                <div class="module-certificate-data-fill" id="moduleCertificateDataFill"></div>
            </div>
            <%-- Row: percent, count, elapsed. --%>
            <div class="module-certificate-data-meta" id="moduleCertificateDataMeta">
                <%-- Percent text. --%>
                <span id="moduleCertificateDataPct">0%</span>
                <%-- "125 of 500" text. --%>
                <span id="moduleCertificateDataCount"></span>
                <%-- "Elapsed 00:12" clock. --%>
                <span>Elapsed <span id="moduleCertificateDataElapsed">00:00</span></span>
            </div>
            <%-- Manual download link (hidden until the file is ready). --%>
            <div class="module-certificate-data-link" id="moduleCertificateDataLinkWrap" style="display: none">
                <a id="moduleCertificateDataLink" href="#">Click here if the download does not start automatically</a>
            </div>
            <%-- Buttons area. --%>
            <div class="module-certificate-data-actions">
                <%-- Cancel button (visible while working). --%>
                <button type="button" id="moduleCertificateDataCancel" class="module-certificate-data-btn">Cancel</button>
                <%-- Close button (hidden until finished or failed). --%>
                <button type="button" id="moduleCertificateDataClose" class="module-certificate-data-btn module-certificate-data-primary" style="display: none">Close</button>
            </div>
        </div>
    </div>
    <br />
    <br />
    <div>
        <br />
        <br />
        <%-- UPDATEPANEL (AJAX area): below is the grid "course -> number of new requests" plus the Assign Batch button.
             UpdateMode="Conditional" = it refreshes only when C# calls uPnlGrid1.Update() or a control inside it posts back. --%>
        <asp:UpdatePanel EnableViewState="true" ID="uPnlGrid1" UpdateMode="Conditional" runat="server">
            <%-- Everything inside ContentTemplate is the part that refreshes. --%>
            <ContentTemplate>
                <%-- Small table holding the error label and the Assign Batch button (runat="server" lets C# use it). --%>
                <table cellpadding="0" cellspacing="1" width="100%" id="tbl1" runat="server">
                    <tr>
                        <td>
                            <%-- Error label (hidden until C# shows it). --%>
                            <asp:Label ID="LblError" runat="server" CssClass="error" EnableTheming="false" Visible="false"
                                Width="99%"></asp:Label>
                        </td>
                    </tr>
                    <tr>
                        <td align="right" valign="bottom">
                            <%-- "Assign Batch" button: hidden until there are pending requests. Before posting back it asks "Are you sure ...?" (Validate_Checkbox); on click C# runs btnProcess_Click. --%>
                            <asp:Button ID="btnProcess" Visible="false" runat="server" Text="Assign Batch" OnClientClick="return Validate_Checkbox('Are you sure you want to process the selected applications!')"
                                OnClick="btnProcess_Click" />
                        </td>
                    </tr>
                </table>
                <%-- The grid. AutoGenerateColumns="False" = we define the columns ourselves; DataKeyNames="CourseId" keeps a hidden key per row;
                     OnRowDataBound -> C# writes the serial number; paging is done by the PagingBar control (so built-in pager is hidden). --%>
                <asp:GridView ID="gbapplicant" runat="server" AutoGenerateColumns="False" DataKeyNames="CourseId" OnRowDataBound="gbapplicant_RowDataBound"
                    Width="100%" HeaderStyle-Font-Size="11px" OnSelectedIndexChanged="gbapplicant_SelectedIndexChanged">
                    <Columns>
                        <%-- Column 1 "#": serial number, filled by C# in gbapplicant_RowDataBound. --%>
                        <asp:BoundField HeaderText="#">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Center" />
                        </asp:BoundField>
                        <%-- Column 2: course name from the data. --%>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="CourseName" HeaderText="Course Name">
                            <HeaderStyle Width="10%" />
                        </asp:BoundField>
                        <%-- Column 3: how many new requests. --%>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="RequestCount" HeaderText="New Request">
                            <HeaderStyle Width="10%" />
                        </asp:BoundField>
                        <%-- Column 4: a check box column. The header has "select all"; every row has its own check box. --%>
                        <asp:TemplateField HeaderStyle-Width="5%" HeaderText="">
                            <%-- Header cell content: the select-all check box (calls SelectheaderCheckboxes). --%>
                            <HeaderTemplate>
                                <asp:CheckBox ID="chkheader" runat="server" onclick="javascript:SelectheaderCheckboxes(this)" /></HeaderTemplate>
                            <%-- Row cell content: row check box (calls Selectchildcheckboxes). C# reads it in btnProcess_Click. --%>
                            <ItemTemplate>
                                <asp:CheckBox ID="chkchild" runat="server" onclick="javascript:Selectchildcheckboxes(chkheader)" /></ItemTemplate>
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Center" />
                        </asp:TemplateField>
                    </Columns>
                     <%-- Hide the grid's own pager (PagingBar is used instead). --%>
                     <PagerSettings Visible="False" />
                    <%-- Text shown when there is no data row. --%>
                    <EmptyDataTemplate>
                        No New request Found.</EmptyDataTemplate>
                    <%-- Use the red "error" CSS class for that text. --%>
                    <EmptyDataRowStyle  CssClass="error" />
                </asp:GridView>
            </ContentTemplate>
        <%-- Hidden field hfActionID: stores a value across postbacks (not used by the C# shown). --%>
        </asp:UpdatePanel><asp:HiddenField ID="hfActionID" runat="server" Value="" />
        <%-- Area for page numbers. --%>
        <div id="divNavigation" runat="server">
            <%-- Second UpdatePanel so the page numbers refresh by AJAX. --%>
            <asp:UpdatePanel RenderMode="Inline" ID="uPnlNavigation" UpdateMode="Conditional"
                runat="server">
                <ContentTemplate>
                    <%-- The page-number bar user control. When the user picks a page it raises PageIndexChanged, handled in C#. --%>
                    <uc3:PagingBar ID="PagingBar1" runat="server" OnPageIndexChanged="PageIndexChanged" />
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </div>
</asp:Content>
<%-- Content6: navigation area of the master page - not used. --%>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<%-- Content7: right panel of the master page - not used. --%>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
