<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ModuleCertificateData.aspx.cs" Inherits="ModuleCertificateData" Debug="true" %>
<%@ Import Namespace="System" %>

<%@ Register Src="../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    O/A/B/C Module Certificate Data Download
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <script language="javascript" type="text/javascript">

        var dtga = "<%= gbapplicant.ClientID %>"
        function CheckAll(Sender, CheckBoxName) {
            CheckUncheckAll(dtga, Sender, CheckBoxName)
        }
        function SelectheaderCheckboxes(headerchk) {
            var gvcheck = document.getElementById("<%=gbapplicant.ClientID %>");
            var i;
            //Condition to check header checkbox selected or not if that is true checked all checkboxes
            if (headerchk.checked) {
                for (i = 0; i < gvcheck.rows.length; i++) {
                    var inputs = gvcheck.rows[i].getElementsByTagName('input');
                    inputs[0].checked = true;
                }
            }
            //if condition fails uncheck all checkboxes in gridview
            else {
                for (i = 0; i < gvcheck.rows.length; i++) {
                    var inputs = gvcheck.rows[i].getElementsByTagName('input');
                    inputs[0].checked = false;
                }
            }
        }

        function Selectchildcheckboxes(header) {
            var ck = header;
            var count = 0;
            var gvcheck = document.getElementById("<%=gbapplicant.ClientID %>");
            var headerchk = document.getElementById(header);
            var rowcount = gvcheck.rows.length;
            //By using this for loop we will count how many checkboxes has checked
            for (i = 1; i < gvcheck.rows.length; i++) {
                var inputs = gvcheck.rows[i].getElementsByTagName('input');
                if (inputs[0].checked) {
                    count++;
                }
            }
            //Condition to check all the checkboxes selected or not
            if (count == rowcount - 1) {
                headerchk.checked = true;
            }
            else {
                headerchk.checked = false;
            }
        }

    </script>
    <script type="text/javascript" language="javascript">
        function Validate() {

            if (!isSelected("<%=ddlCourseName.ClientID %>", "Course Level"))
                return false;
            if (!isSelected("<%=ddlBatchNumber.ClientID %>", "Batch Number"))
                return false;
            if (!isSelected("<%=ddlDataFile.ClientID %>", "Data File"))
                return false;
            return true;
        }
    </script>
    <style type="text/css">
        /* ---------- blue download panel (same look as pnlDownloadOptions on downloadImages_course) ---------- */
        .module-certificate-data-options { margin-top: 20px; padding: 15px; border: 2px solid #2196F3; background-color: #f0f8ff; }
        .module-certificate-data-options h3 { color: #2196F3; margin-top: 0; }
        .module-certificate-data-info { margin-bottom: 15px; font-weight: bold; color: darkgreen; }
        .module-certificate-data-warning { margin-bottom: 15px; font-weight: bold; color: red; }
        .module-certificate-data-list { padding: 10px; background-color: white; border: 1px solid #ddd; max-height: 400px; overflow-y: auto; }
        .module-certificate-data-list h4 { margin-top: 0; color: #333; }
        .module-certificate-data-list p { color: #666; }
        .module-certificate-data-row { padding: 8px 8px 8px 20px; margin: 5px 0; border-bottom: 1px solid #eee; }
        .module-certificate-data-row a { font-size: 14px; font-weight: bold; color: #2196F3; text-decoration: none; cursor: pointer; }
        .module-certificate-data-row a:hover { text-decoration: underline; }
        .module-certificate-data-row span { margin-left: 15px; color: #666; font-size: 12px; }
        .module-certificate-data-disabled { font-size: 14px; font-weight: bold; color: #aaa; }
        .module-certificate-data-error-line { color: red; font-weight: bold; font-size: 12pt; }

        /* ---------- full-screen progress overlay (blurred background) ---------- */
        .module-certificate-data-overlay { position: fixed; left: 0; top: 0; right: 0; bottom: 0; z-index: 99999;
            background: rgba(15, 23, 42, 0.55); -webkit-backdrop-filter: blur(6px); backdrop-filter: blur(6px); }
        .module-certificate-data-card { position: absolute; left: 50%; top: 50%; width: 440px; max-width: 90%; margin: -110px 0 0 -220px;
            background: #fff; border-radius: 10px; padding: 24px 26px; box-shadow: 0 12px 40px rgba(0,0,0,.35);
            font-family: Segoe UI, Arial, sans-serif; text-align: center; }
        .module-certificate-data-title { font-size: 18px; font-weight: 600; color: #1f2937; margin-bottom: 6px; }
        .module-certificate-data-sub { font-size: 13px; color: #4b5563; min-height: 18px; margin-bottom: 16px; word-wrap: break-word; }
        .module-certificate-data-bar { height: 14px; background: #e5e7eb; border-radius: 7px; overflow: hidden; position: relative; }
        .module-certificate-data-fill { height: 100%; width: 0; background: #2196F3; border-radius: 7px; transition: width .4s ease;
            background-image: linear-gradient(45deg, rgba(255,255,255,.25) 25%, transparent 25%, transparent 50%, rgba(255,255,255,.25) 50%, rgba(255,255,255,.25) 75%, transparent 75%);
            background-size: 28px 28px; animation: module-certificate-data-stripes 1s linear infinite; }
        .module-certificate-data-indeterminate .module-certificate-data-fill { position: absolute; animation: module-certificate-data-slide 1.3s ease-in-out infinite, module-certificate-data-stripes 1s linear infinite; }
        .module-certificate-data-meta { display: flex; justify-content: space-between; font-size: 12px; color: #6b7280; margin-top: 8px; }
        .module-certificate-data-meta span { min-width: 60px; }
        .module-certificate-data-actions { margin-top: 18px; }
        .module-certificate-data-link { margin-top: 12px; font-size: 13px; }
        .module-certificate-data-ok .module-certificate-data-title { color: #15803d; }
        .module-certificate-data-error .module-certificate-data-title { color: #b91c1c; }
        .module-certificate-data-btn { padding: 6px 16px; margin: 0 4px; border: 1px solid #9ca3af; background: #f3f4f6; color: #111827;
            border-radius: 5px; cursor: pointer; font-size: 13px; }
        .module-certificate-data-btn:hover { background: #e5e7eb; }
        .module-certificate-data-primary { background: #2196F3; border-color: #1976d2; color: #fff; }
        .module-certificate-data-primary:hover { background: #1976d2; }
        @-webkit-keyframes module-certificate-data-stripes { from { background-position: 0 0; } to { background-position: 28px 0; } }
        @keyframes module-certificate-data-stripes { from { background-position: 0 0; } to { background-position: 28px 0; } }
        @keyframes module-certificate-data-slide { 0% { left: -40%; } 100% { left: 100%; } }
    </style>
    <script type="text/javascript">
        /* ModuleCertificateData.js  -  progress overlay + download panel for ModuleCertificateData.aspx
           Plain ES5, no libraries.  Keep it in the same folder as ModuleCertificateData.aspx. */
        var ModuleCertificateDataDownload = (function () {
            'use strict';

            var cfg = null;
            var pollTimer = null, tickTimer = null;
            var jobId = null, jobKind = null, startedAt = 0, failCount = 0;
            var buildId = null;

            function $(id) { return document.getElementById(id); }
            var P = 'moduleCertificateData';          // element id prefix
            function E(name) { return $(P + name); }
            var C = 'module-certificate-data-';       // css class prefix

            // ---------------------------------------------------------------- helpers
            function fmtBytes(b) {
                if (b < 1024) return b + ' B';
                if (b < 1048576) return (b / 1024).toFixed(1) + ' KB';
                if (b < 1073741824) return (b / 1048576).toFixed(1) + ' MB';
                return (b / 1073741824).toFixed(2) + ' GB';
            }
            function fmtNum(n) { return String(n).replace(/\B(?=(\d{3})+(?!\d))/g, ','); }
            function fmtTime(sec) {
                var m = Math.floor(sec / 60), s = sec % 60;
                return (m < 10 ? '0' : '') + m + ':' + (s < 10 ? '0' : '') + s;
            }
            function el(tag, cls, text) {
                var e = document.createElement(tag);
                if (cls) e.className = cls;
                if (text !== undefined && text !== null) e.appendChild(document.createTextNode(text));
                return e;
            }
            function clear(node) { while (node.firstChild) node.removeChild(node.firstChild); }
            function setText(node, text) { clear(node); node.appendChild(document.createTextNode(text)); }

            function ajax(method, url, data, cb) {
                var x = new XMLHttpRequest();
                x.open(method, url, true);
                x.setRequestHeader('X-Requested-With', 'XMLHttpRequest');
                var body = null;
                if (method === 'POST') {
                    x.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded');
                    var parts = [];
                    for (var k in data) { if (data.hasOwnProperty(k)) parts.push(encodeURIComponent(k) + '=' + encodeURIComponent(data[k])); }
                    body = parts.join('&');
                }
                x.onreadystatechange = function () {
                    if (x.readyState !== 4) return;
                    var json = null;
                    try { json = JSON.parse(x.responseText); } catch (e) { }
                    cb(x.status, json);
                };
                x.send(body);
            }

            // ---------------------------------------------------------------- overlay
            function showOverlay(title, sub) {
                setText(E('Title'), title);
                setText(E('Sub'), sub || '');
                E('Overlay').className = C + 'overlay';
                E('Overlay').style.display = 'block';
                E('Cancel').style.display = '';
                E('Close').style.display = 'none';
                E('LinkWrap').style.display = 'none';
                E('Bar').style.display = '';
                E('Meta').style.display = '';
                setBar(-1, '');
                setText(E('Count'), '');
                document.body.style.overflow = 'hidden';
                startedAt = new Date().getTime();
                setText(E('Elapsed'), '00:00');
                if (tickTimer) clearInterval(tickTimer);
                tickTimer = setInterval(function () {
                    setText(E('Elapsed'), fmtTime(Math.floor((new Date().getTime() - startedAt) / 1000)));
                }, 1000);
            }
            function hideOverlay() {
                E('Overlay').style.display = 'none';
                document.body.style.overflow = '';
                if (tickTimer) { clearInterval(tickTimer); tickTimer = null; }
            }
            function setBar(pct, msg) {
                var fill = E('Fill'), bar = E('Bar');
                if (pct < 0) {
                    bar.className = C + 'bar ' + C + 'indeterminate';
                    fill.style.width = '40%';
                    setText(E('Pct'), '');
                } else {
                    bar.className = C + 'bar';
                    fill.style.width = pct + '%';
                    setText(E('Pct'), Math.floor(pct) + '%');
                    bar.setAttribute('aria-valuenow', Math.floor(pct));
                }
                if (msg) setText(E('Sub'), msg);
            }
            function showError(msg) {
                stopPolling();
                if (tickTimer) { clearInterval(tickTimer); tickTimer = null; }
                E('Overlay').className = C + 'overlay ' + C + 'error';
                setText(E('Title'), 'Could not complete the request');
                setText(E('Sub'), msg || 'Unknown error.');
                E('Bar').style.display = 'none';
                E('Meta').style.display = 'none';
                E('Cancel').style.display = 'none';
                E('Close').style.display = '';
                E('LinkWrap').style.display = 'none';
                setText(E('Message'), msg || 'Unknown error.');
            }

            // ---------------------------------------------------------------- polling
            function stopPolling() { if (pollTimer) { clearTimeout(pollTimer); pollTimer = null; } }

            function poll() {
                ajax('GET', cfg.handler + '?action=status&id=' + encodeURIComponent(jobId) + '&_=' + new Date().getTime(), null, function (status, d) {
                    if (status === 0 || (status >= 500 && !d)) {
                        if (++failCount < 6) { pollTimer = setTimeout(poll, 2000); return; }
                        showError('Lost connection to the server. Please try again.');
                        return;
                    }
                    failCount = 0;
                    if (!d || status >= 400) { showError(d && d.error ? d.error : 'Request failed (' + status + ').'); return; }

                    if (d.state === 'queued' || d.state === 'running') {
                        setBar(d.state === 'queued' ? -1 : d.percent, d.message);
                        setText(E('Count'), (d.total > 0 && d.processed > 0) ? fmtNum(d.processed) + ' of ' + fmtNum(d.total) : '');
                        pollTimer = setTimeout(poll, 1000);
                    } else if (d.state === 'done') {
                        setBar(100, 'Completed.');
                        if (jobKind === 'build') { buildId = jobId; hideOverlay(); renderOptions(d.result); }
                        else { finishDownload(d); }
                    } else if (d.state === 'cancelled') {
                        hideOverlay();
                    } else {
                        showError(d.error || 'The request failed.');
                    }
                });
            }

            // ---------------------------------------------------------------- start (Fast / Normal)
            function start(mode) {
                var fast = (mode === 'fast');
                E('Options').style.display = 'none';
                setText(E('Message'), '');
                showOverlay(fast ? 'Looking for the existing file' : 'Preparing your file', 'Contacting the server...');
                ajax('POST', cfg.handler,
                    { action: 'start', mode: fast ? 'fast' : 'normal', courseId: $(cfg.course).value, batchId: $(cfg.batch).value, dataFile: $(cfg.file).value },
                    function (status, d) {
                        if (!d || status >= 400 || !d.jobId) { showError(d && d.error ? d.error : 'Could not start the request (' + status + ').'); return; }
                        jobKind = 'build'; jobId = d.jobId; failCount = 0;
                        poll();
                    });
                return false;                                   // never post the page back
            }

            // ---------------------------------------------------------------- pack + download (zip / 7z / accdb)
            function pack(format, part) {
                var label = format === 'zip' ? 'ZIP' : (format === '7z' ? '7-Zip' : '.accdb');
                showOverlay(format === 'accdb' ? 'Getting your file ready' : 'Compressing to ' + label, 'Please keep this page open...');
                ajax('POST', cfg.handler, { action: 'pack', id: buildId, format: format, part: part || 0 }, function (status, d) {
                    if (!d || status >= 400 || !d.jobId) { showError(d && d.error ? d.error : 'Could not start the request (' + status + ').'); return; }
                    jobKind = 'pack'; jobId = d.jobId; failCount = 0;
                    poll();
                });
            }

            function finishDownload(d) {
                stopPolling();
                if (tickTimer) { clearInterval(tickTimer); tickTimer = null; }
                E('Overlay').className = C + 'overlay ' + C + 'ok';
                setText(E('Title'), 'Your download is ready');
                setText(E('Sub'), d.fileName + ' - the download should start automatically.');
                E('Cancel').style.display = 'none';
                E('Close').style.display = '';
                E('Link').href = d.url;
                E('LinkWrap').style.display = '';
                var f = $(P + 'Frame');
                if (!f) { f = document.createElement('iframe'); f.id = P + 'Frame'; f.style.display = 'none'; document.body.appendChild(f); }
                f.src = d.url;                                    // attachment response: the page stays where it is
            }

            // ---------------------------------------------------------------- blue download panel
            function link(text, handler) {
                var a = el('a', '', text);
                a.href = '#';
                a.onclick = function () { handler(); return false; };
                return a;
            }
            function disabledLink(text) {
                var s = el('span', C + 'disabled', text);
                s.style.marginLeft = '0';
                s.title = '7-Zip is not installed on the server';
                return s;
            }
            function gap() { var s = el('span', '', '|'); s.style.margin = '0 10px'; return s; }

            function renderOptions(r) {
                var rows = E('Rows');
                clear(rows);
                var mb = Math.round(r.maxPartBytes / 1048576);

                // green information line
                var info;
                if (r.reused) info = 'Using the existing ' + (r.kind === 'photos' ? 'folder' : 'file') + ' created on ' + r.createdOn + ' (no database query was made): ' + r.name;
                else info = (r.kind === 'photos' ? 'Photo folder created: ' : 'File created: ') + r.name;
                info += '  |  ' + (r.records > 0 ? fmtNum(r.records) + (r.kind === 'photos' ? ' photos  |  ' : ' records  |  ') : '') + fmtBytes(r.sizeBytes);
                setText(E('Info'), info);
                setText(E('Warning'), r.warning || '');

                if (r.kind === 'accdb') {
                    setText(E('OptionsHeading'), 'Download Data File');
                    setText(E('ListHeading'), 'Available Files:');
                    setText(E('ListHint'), 'Click a file below to download it as .accdb, ZIP or 7-Zip:');
                    var base = r.name.replace(/\.accdb$/i, '');
                    var items = [['accdb', r.name], ['zip', base + '.zip'], ['7z', base + '.7z']];
                    items.forEach(function (it) {
                        var row = el('div', C + 'row');
                        if (it[0] === '7z' && !cfg.sevenZip) row.appendChild(disabledLink(it[1]));
                        else row.appendChild(link(it[1], function () { pack(it[0], 0); }));
                        row.appendChild(el('span', '', it[0] === 'accdb' ? '(Access database, ' + fmtBytes(r.sizeBytes) + ')' : '(compressed)'));
                        rows.appendChild(row);
                    });
                } else {
                    setText(E('OptionsHeading'), 'Download ZIP / 7-Zip Files (' + mb + ' MB per part)');
                    setText(E('ListHeading'), 'Available Files (' + r.parts.length + '):');
                    setText(E('ListHint'), 'Click any file below to download (each part is approximately ' + mb + ' MB). Every archive contains the folder "' + r.name + '":');
                    r.parts.forEach(function (p) {
                        var row = el('div', C + 'row');
                        var stem = 'Download_' + p.n + '_out_of_' + r.parts.length;
                        row.appendChild(link(stem + '.zip', function () { pack('zip', p.n); }));
                        row.appendChild(gap());
                        if (cfg.sevenZip) row.appendChild(link(stem + '.7z', function () { pack('7z', p.n); }));
                        else row.appendChild(disabledLink(stem + '.7z'));
                        row.appendChild(el('span', '', '(Photos: ' + fmtNum(p.from) + ' - ' + fmtNum(p.to) + ', Size: ~' + (p.sizeBytes / 1048576).toFixed(1) + 'MB)'));
                        rows.appendChild(row);
                    });
                }
                E('Options').style.display = 'block';
                try { E('Options').scrollIntoView(false); } catch (e) { }
            }

            // ---------------------------------------------------------------- init
            function bind() {
                E('Cancel').onclick = function () {
                    if (!jobId) return;
                    ajax('POST', cfg.handler, { action: 'cancel', id: jobId }, function () { });
                    setText(E('Sub'), 'Cancelling...');
                };
                E('Close').onclick = function () { stopPolling(); hideOverlay(); };
            }

            // the init script sits above the overlay markup, so wait until the DOM is ready
            function init(c) {
                cfg = c;
                if (document.readyState === 'loading') {
                    if (document.addEventListener) document.addEventListener('DOMContentLoaded', bind, false);
                    else window.attachEvent('onload', bind);
                } else { bind(); }
            }

            return { init: init, start: start };
        })();
    </script>
    <script type="text/javascript">
        ModuleCertificateDataDownload.init({
            handler: '<%= HttpUtility.JavaScriptStringEncode(Request.Url.AbsolutePath) %>',
            course: '<%= ddlCourseName.ClientID %>',
            batch: '<%= ddlBatchNumber.ClientID %>',
            file: '<%= ddlDataFile.ClientID %>',
            sevenZip: <%= ModuleCertificateDataManager.SevenZipAvailable ? "true" : "false" %>
        });
    </script>
 
    <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
        <tr>
            <td style="width: 33%;">
                <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="Course Name &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
            </td>
            <td style="width: 33%;">
                <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Batch Number &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
            </td>
            <td style="width: 33%;">
                <asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Data File &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
            </td>
        </tr>
        <tr class="even">
            <td style="width: 33%;">
                <asp:DropDownList ID="ddlCourseName" runat="server" Height="22px" SkinID="ddl250"
                    AutoPostBack="True" OnSelectedIndexChanged="ddlCourseName_SelectedIndexChanged">
                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                </asp:DropDownList>
            </td>
            <td style="width: 33%;">
                <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="ddlBatchNumber" runat="server" Height="22px" SkinID="ddl250">
                            <asp:ListItem Value="0">--Select One--</asp:ListItem>
                        </asp:DropDownList>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="ddlCourseName" EventName="SelectedIndexChanged" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
            <td style="width: 33%;">
                <asp:DropDownList ID="ddlDataFile" runat="server" Height="22px" SkinID="ddl250">
                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                    <asp:ListItem Value="1">Candidate Module Data</asp:ListItem>
                    <asp:ListItem Value="2">Candidate Personal Data</asp:ListItem>
                    <asp:ListItem Value="3">Candidate Photo</asp:ListItem>
                </asp:DropDownList>
            </td>
        </tr>
    </table>
    <div style="text-align: right; margin-top: 10px">
        <%-- Download is handled by AJAX (script in this page -> this page's own code-behind); no page postback for the two download buttons. --%>
        <div style="float: left; background: lightcoral; color: black">
            <asp:Label runat="server" ID="lblDownloadDetailsCount" CssClass="error" Width="100%"></asp:Label>
        </div>
        <asp:Label ID="warning" runat="server" Text="" ForeColor="Red"></asp:Label>

        <div style="float: right">
            <asp:Button ID="btnFastDownload" runat="server" Text="Fast Download Data" UseSubmitBehavior="false"
                OnClientClick="return Validate() && ModuleCertificateDataDownload.start('fast');"
                Style="background-color: #28a745; color: white; font-weight: bold; margin-right: 5px;"
                ToolTip="Based on Last Creation - Uses the existing file/folder in the Download folder, no database query" />

            <asp:Button ID="btnNormalDownload" runat="server" Text="Normal Download Data" UseSubmitBehavior="false"
                OnClientClick="return Validate() && ModuleCertificateDataDownload.start('normal');"
                Style="background-color: #007bff; color: white; margin-right: 5px;"
                ToolTip="Recreation - Creates a fresh file from the database" />

            <asp:Button ID="btnReset" runat="server" Text="Reset" OnClick="btnReset_Click"
                ToolTip="Clear all selections" />
        </div>
    </div>

    <div style="margin-top: 10px; clear: both;">
        <span id="moduleCertificateDataMessage" class="module-certificate-data-error-line"></span>
    </div>

    <%-- Blue download panel: filled by the script above once the file is ready --%>
    <div id="moduleCertificateDataOptions" class="module-certificate-data-options" style="display: none">
        <h3 id="moduleCertificateDataOptionsHeading">Download Files</h3>
        <div id="moduleCertificateDataInfo" class="module-certificate-data-info"></div>
        <div id="moduleCertificateDataWarning" class="module-certificate-data-warning"></div>
        <div class="module-certificate-data-list">
            <h4 id="moduleCertificateDataListHeading">Available Files:</h4>
            <p id="moduleCertificateDataListHint"></p>
            <div id="moduleCertificateDataRows"></div>
        </div>
    </div>

    <%-- Full-screen progress overlay (blurred background) --%>
    <div id="moduleCertificateDataOverlay" class="module-certificate-data-overlay" style="display: none" role="dialog" aria-modal="true" aria-live="polite">
        <div class="module-certificate-data-card">
            <div class="module-certificate-data-title" id="moduleCertificateDataTitle">Preparing your file</div>
            <div class="module-certificate-data-sub" id="moduleCertificateDataSub">Please keep this page open...</div>
            <div class="module-certificate-data-bar" id="moduleCertificateDataBar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="0">
                <div class="module-certificate-data-fill" id="moduleCertificateDataFill"></div>
            </div>
            <div class="module-certificate-data-meta" id="moduleCertificateDataMeta">
                <span id="moduleCertificateDataPct">0%</span>
                <span id="moduleCertificateDataCount"></span>
                <span>Elapsed <span id="moduleCertificateDataElapsed">00:00</span></span>
            </div>
            <div class="module-certificate-data-link" id="moduleCertificateDataLinkWrap" style="display: none">
                <a id="moduleCertificateDataLink" href="#">Click here if the download does not start automatically</a>
            </div>
            <div class="module-certificate-data-actions">
                <button type="button" id="moduleCertificateDataCancel" class="module-certificate-data-btn">Cancel</button>
                <button type="button" id="moduleCertificateDataClose" class="module-certificate-data-btn module-certificate-data-primary" style="display: none">Close</button>
            </div>
        </div>
    </div>
    <br />
    <br />
    <div>
        <br />
        <br />
        <asp:UpdatePanel EnableViewState="true" ID="uPnlGrid1" UpdateMode="Conditional" runat="server">
            <ContentTemplate>
                <table cellpadding="0" cellspacing="1" width="100%" id="tbl1" runat="server">
                    <tr>
                        <td>
                            <asp:Label ID="LblError" runat="server" CssClass="error" EnableTheming="false" Visible="false"
                                Width="99%"></asp:Label>
                        </td>
                    </tr>
                    <tr>
                        <td align="right" valign="bottom">
                            <asp:Button ID="btnProcess" Visible="false" runat="server" Text="Assign Batch" OnClientClick="return Validate_Checkbox('Are you sure you want to process the selected applications!')"
                                OnClick="btnProcess_Click" />
                        </td>
                    </tr>
                </table>
                <asp:GridView ID="gbapplicant" runat="server" AutoGenerateColumns="False" DataKeyNames="CourseId" OnRowDataBound="gbapplicant_RowDataBound"
                    Width="100%" HeaderStyle-Font-Size="11px" OnSelectedIndexChanged="gbapplicant_SelectedIndexChanged">
                    <Columns>
                        <asp:BoundField HeaderText="#">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Center" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="CourseName" HeaderText="Course Name">
                            <HeaderStyle Width="10%" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="RequestCount" HeaderText="New Request">
                            <HeaderStyle Width="10%" />
                        </asp:BoundField>
                        <asp:TemplateField HeaderStyle-Width="5%" HeaderText="">
                            <HeaderTemplate>
                                <asp:CheckBox ID="chkheader" runat="server" onclick="javascript:SelectheaderCheckboxes(this)" /></HeaderTemplate>
                            <ItemTemplate>
                                <asp:CheckBox ID="chkchild" runat="server" onclick="javascript:Selectchildcheckboxes(chkheader)" /></ItemTemplate>
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Center" />
                        </asp:TemplateField>
                    </Columns>
                     <PagerSettings Visible="False" />
                    <EmptyDataTemplate>
                        No New request Found.</EmptyDataTemplate>
                    <EmptyDataRowStyle  CssClass="error" />
                </asp:GridView>
            </ContentTemplate>
        </asp:UpdatePanel><asp:HiddenField ID="hfActionID" runat="server" Value="" />
        <div id="divNavigation" runat="server">
            <asp:UpdatePanel RenderMode="Inline" ID="uPnlNavigation" UpdateMode="Conditional"
                runat="server">
                <ContentTemplate>
                    <uc3:PagingBar ID="PagingBar1" runat="server" OnPageIndexChanged="PageIndexChanged" />
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </div>
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
