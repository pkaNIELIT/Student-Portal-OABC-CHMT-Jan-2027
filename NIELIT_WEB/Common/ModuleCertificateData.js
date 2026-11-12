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
