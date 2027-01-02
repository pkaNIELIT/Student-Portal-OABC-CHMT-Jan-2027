<%@ Page Language="C#" AutoEventWireup="true" CodeFile="RC_ExamCentreDashboard.aspx.cs"
    Inherits="RC_ExamCentreDashboard" MasterPageFile="~/MasterPages/FullInfo.master" Debug="false" MaintainScrollPositionOnPostBack="true" %>
<%@ Register Src="~/HO/AttendanceSheet.ascx" TagPrefix="uc" TagName="Attendance" %>
<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>
<%-- the code-behind calls ConsentUploadPanel.GetConsentInfo(): this makes the ascx class available to this page --%>
<%@ Reference Control="~/HO/ConsentUploadPanel.ascx" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <meta name="viewport" content="width=device-width, initial-scale=1" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Exam Centre Identification &mdash;<asp:Literal ID="litRCName" runat="server" />
</asp:Content>
<%--<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>--%>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
<uc:Attendance ID="ucAttendance" runat="server" Mode="RC" />


    <script type="text/javascript" language="javascript">
        // ---- consent-link popup ----
        function getConsentBox() {
            var boxes = document.querySelectorAll("input[id$='txtConsentLink']");
            return boxes.length > 0 ? boxes[0] : null;
        }
        function showConsentToast(text) {
            var t = document.createElement('div');
            t.textContent = text;
            t.style.cssText = 'position:fixed;top:20px;left:50%;transform:translateX(-50%);z-index:10001;' +
                'background:#2e7d32;color:#fff;padding:10px 22px;border-radius:4px;font:bold 13px Arial,sans-serif;' +
                'box-shadow:0 4px 14px rgba(0,0,0,.3);';
            document.body.appendChild(t);
            setTimeout(function () { if (t.parentNode) t.parentNode.removeChild(t); }, 2200);
        }
        // Copy Link: copies the URL to the clipboard, then the popup closes.
        function copyConsentLink(btn) {
            var input = getConsentBox();
            if (!input) return;
            var url = input.value;

            function done() { closeConsentModal(); showConsentToast('Link copied to clipboard.'); }
            function fallback() {
                // older browsers / plain http (navigator.clipboard needs https)
                input.removeAttribute('readonly');
                input.focus();
                input.select();
                input.setSelectionRange(0, 99999);
                var ok = false;
                try { ok = document.execCommand('copy'); } catch (e) { ok = false; }
                input.setAttribute('readonly', 'readonly');
                if (ok) done(); else alert('Could not copy automatically. Please select the link and press Ctrl+C.');
            }

            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(url).then(done, fallback);
            } else {
                fallback();
            }
        }
        // ---- per-venue consent link (Send Link column): Copy / Open ----
        function copyVenueLink(btn) {
            var url = btn.getAttribute('data-link');
            if (!url) return false;
            function done() {
                showConsentToast('Consent link copied to clipboard.');
                var old = btn.innerHTML;
                btn.innerHTML = '&#10003; Copied';
                setTimeout(function () { btn.innerHTML = old; }, 1500);
            }
            function fallback() {
                // older browsers / plain http
                var ta = document.createElement('textarea');
                ta.value = url;
                ta.setAttribute('readonly', '');
                ta.style.cssText = 'position:fixed;top:0;left:-9999px;opacity:0;';
                document.body.appendChild(ta);
                ta.select();
                var ok = false;
                try { ok = document.execCommand('copy'); } catch (e) { ok = false; }
                document.body.removeChild(ta);
                if (ok) done(); else window.prompt('Copy this link (Ctrl+C):', url);
            }
            if (navigator.clipboard && window.isSecureContext) navigator.clipboard.writeText(url).then(done, fallback);
            else fallback();
            return false;
        }
        function openVenueLink(btn) {
            var url = btn.getAttribute('data-link');
            if (!url || !/^https?:\/\//i.test(url)) return false;
            window.open(url, '_blank', 'noopener');
            return false;
        }

        // Open Link: opens the consent form link in a new tab.
        function openConsentLink() {
            var input = getConsentBox();
            if (!input || !/^https?:\/\//i.test(input.value)) return;
            window.open(input.value, '_blank', 'noopener');
        }
        // ---- overlays (loader / consent popup / delete popup) ----
        // Always pinned to the screen the RC is looking at. Each overlay is moved straight under <body>, so no parent
        // (table, div with transform / zoom / overflow from the site theme) can break position:fixed.
        var RC_OVERLAYS = ['sendLoader', 'consentOverlay', 'deleteOverlay', 'delReqOverlay'];
        function rcVisibleBand(w) {
            // The part of window w's viewport the user can really see, in w's own coordinates.
            // This page runs inside Mainpage.aspx (a frame that is as tall as the whole page), so the frame's own
            // viewport is the whole page; the real visible part is decided by the outer window's scroll position.
            var t = 0, b = w.innerHeight || w.document.documentElement.clientHeight;
            try {
                var fe = w.frameElement;
                if (fe && w.parent && w.parent !== w) {
                    var pb = rcVisibleBand(w.parent);
                    var r = fe.getBoundingClientRect();
                    t = Math.max(t, pb.top - r.top);
                    b = Math.min(b, pb.bottom - r.top);
                }
            } catch (e) { /* outer page on another domain: use own viewport */ }
            return { top: t, bottom: b };
        }
        function rcInFrame() {
            try { return window.parent !== window && !!window.frameElement; } catch (e) { return false; }
        }
        function rcPlace(o) {
            // Puts the overlay exactly over the part of the page the user is looking at (follows the outer scroll).
            var de = document.documentElement;
            var band = rcVisibleBand(window);
            var h = band.bottom - band.top;
            if (h < 80) { band = { top: 0, bottom: window.innerHeight || de.clientHeight }; h = band.bottom - band.top; }
            var sy = window.pageYOffset || de.scrollTop || 0;
            var sx = window.pageXOffset || de.scrollLeft || 0;
            o.style.setProperty('position', 'absolute', 'important');
            o.style.setProperty('left', sx + 'px', 'important');
            o.style.setProperty('right', 'auto', 'important');
            o.style.setProperty('bottom', 'auto', 'important');
            o.style.setProperty('width', de.clientWidth + 'px', 'important');
            o.style.setProperty('height', h + 'px', 'important');
            o.style.setProperty('top', (sy + band.top) + 'px', 'important');
            // self-correct if body / html is positioned and shifts the overlay
            var diff = o.getBoundingClientRect().top - band.top;
            if (Math.abs(diff) > 1) o.style.setProperty('top', (sy + band.top - diff) + 'px', 'important');
        }
        function rcListen(o, on) {
            var w = window, fn = on ? 'addEventListener' : 'removeEventListener';
            for (var i = 0; i < 6 && w; i++) {
                try { w[fn]('scroll', o._rcFollow); w[fn]('resize', o._rcFollow); } catch (e) { break; }
                try { if (w.parent === w) break; w = w.parent; } catch (e) { break; }
            }
        }
        function rcOpenOverlay(o) {
            if (!o) return;
            if (o.parentNode !== document.body) document.body.appendChild(o);
            o.style.display = 'flex';                       // flex + CSS = centred on the visible screen
            var r = o.getBoundingClientRect();
            // inside the portal frame (or if position:fixed is not honoured) place it by script and keep it in view
            if (rcInFrame() || Math.abs(r.top) > 1 || Math.abs(r.left) > 1) {
                rcPlace(o);
                o._rcFollow = function () { if (!o.parentNode) { rcCloseOverlay(o); return; } if (o.style.display !== 'none') rcPlace(o); };
                rcListen(o, true);
                o._rcTimer = setInterval(o._rcFollow, 250);   // the frame may grow / shrink while it is open
            }
        }
        function rcCloseOverlay(o) {
            if (!o) return;
            o.style.display = 'none';
            if (o._rcFollow) { rcListen(o, false); o._rcFollow = null; }
            if (o._rcTimer) { clearInterval(o._rcTimer); o._rcTimer = null; }
            // back to plain fixed positioning for the next time
            ['position', 'top', 'left', 'right', 'bottom', 'width', 'height'].forEach(function (k) { o.style.removeProperty(k); });
        }
        function rcMoveOverlaysToBody() {
            for (var i = 0; i < RC_OVERLAYS.length; i++) {
                var o = document.getElementById(RC_OVERLAYS[i]);
                if (o && o.parentNode !== document.body) document.body.appendChild(o);
            }
        }
        // Show the popup (after "Save Venue"): centred on the current screen, the page is NOT scrolled.
        function showConsentModal() {
            rcOpenOverlay(document.getElementById('consentOverlay'));
        }
        // Loader while the e-mail / SMS is being sent (the page reloads when the postback finishes)
        function showLoader(text) {
            var o = document.getElementById('sendLoader');
            if (!o) return;
            var t = document.getElementById('sendLoaderText');
            if (t && text) t.innerHTML = text;
            rcOpenOverlay(o);
        }
        function confirmSend() {
            if (!confirm('Send consent link by Email and SMS?')) return false;
            showLoader('Sending email and SMS, please wait...');
            return true;
        }
        // confirm() first, loader only if the RC says OK
        function confirmBusy(question, loaderText) {
            if (!confirm(question)) return false;
            showLoader(loaderText);
            return true;
        }
        // Back button can bring the page back from cache with the loader still on - hide it
        window.addEventListener('pageshow', function (e) {
            if (e.persisted) rcCloseOverlay(document.getElementById('sendLoader'));
        });

        // ---- city grid: click a level (O / A / B / C) to open or close its module-wise counts ----
        // Each level opens and closes on its own: opening B keeps A open; clicking A again closes only A.
        function toggleLvl(a) {
            var tr = a.parentNode;
            while (tr && tr.tagName !== 'TR') tr = tr.parentNode;
            if (!tr) return false;
            var det = tr.nextSibling;
            while (det && det.nodeType !== 1) det = det.nextSibling;
            var box = det ? det.getElementsByTagName('div')[0] : null;   // .lt-box (starts closed: inline display:none)
            if (!box) return false;
            var open = box.style.display === 'none';
            box.style.display = open ? 'block' : 'none';
            tr.className = open ? 'lt-row lt-sel' : 'lt-row';
            var car = a.getElementsByTagName('span')[0];
            if (car) car.innerHTML = open ? '&#9662;' : '&#9656;';
            return false;
        }
        // "Show all modules" tick: also lists the modules that have no candidates
        function toggleAllMods(cb) {
            var w = cb.parentNode;
            while (w && (' ' + w.className + ' ').indexOf(' mod-wrap ') < 0) w = w.parentNode;
            if (w) w.className = cb.checked ? 'mod-wrap showall' : 'mod-wrap';
        }

        // ---- delete venue popup ----
        // The grid delete icon only opens this popup (returns false = no postback).
        // "Delete" in the popup clicks the hidden server button btnConfirmDelete.
        function openDeleteModal(venueId, venueText) {
            var h = document.querySelector("input[id$='hdnDeleteVenueId']");
            if (h) h.value = venueId;
            var n = document.getElementById('delVenueName');
            if (n) n.textContent = venueText || '';
            var o = document.getElementById('deleteOverlay');
            if (!o) return false;
            rcOpenOverlay(o);
            return false;
        }
        function closeDeleteModal() {
            rcCloseOverlay(document.getElementById('deleteOverlay'));
        }
        function confirmDeleteVenue() {
            var b = document.querySelector("input[id$='btnConfirmDelete']");
            if (!b) return;
            closeDeleteModal();
            showLoader('Deleting venue, please wait...');
            b.click();
        }
        // ---- delete REQUEST popup (finalized venue: HO has to accept) ----
        function openDelReqModal(btn) {
            document.querySelector("input[id$='hdnReqVenueId']").value = btn.getAttribute('data-id');
            document.getElementById('reqVenueName').textContent = btn.getAttribute('data-name');
            document.getElementById('reqReason').value = '';
            rcOpenOverlay(document.getElementById('delReqOverlay'));
        }
        function closeDelReqModal() {
            rcCloseOverlay(document.getElementById('delReqOverlay'));
        }
        function confirmDelReq() {
            // < and > are removed: ASP.NET request validation rejects them
            var reason = document.getElementById('reqReason').value.replace(/[<>]/g, ' ').trim();
            if (!reason) { alert('Please enter the reason.'); return; }
            document.querySelector("input[id$='hdnReqReason']").value = reason;
            closeDelReqModal();
            showLoader('Sending request to HO, please wait...');
            document.querySelector("input[id$='btnSendDeleteRequest']").click();
        }
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') { closeDeleteModal(); closeDelReqModal(); closeConsentModal(); }
        });
        // "View Detail" button inside the level table -> sets the city, clicks the hidden server button
        function openCandDetail(cityCode, level) {
            var h = document.querySelector("input[id$='hdnDetailCity']");
            var b = document.querySelector("input[id$='btnCandDetailHidden']");
            if (!h || !b) return false;
            h.value = cityCode + '|' + level;
            showLoader('Loading candidate detail, please wait...');
            b.click();
            return false;
        }
        function closeConsentModal() {
            rcCloseOverlay(document.getElementById('consentOverlay'));
        }
        function rcInitOverlays() {
            rcMoveOverlaysToBody();
            var flagBoxes = document.querySelectorAll("input[id$='hdnShowConsentPopup']");
            if (flagBoxes.length > 0 && flagBoxes[0].value === '1') {
                showConsentModal();
                flagBoxes[0].value = '0';
            }
        }
        if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', rcInitOverlays);
        else rcInitOverlays();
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
        .rcx [id$="lblActiveCityCode"], .rcx [id$="lblPriorityCity"], .rcx [id$="lblDeletedCityCode"] { width: auto !important; }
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
        .rcx [id$="lblPriorityMsg"], .rcx [id$="lblDeletedMsg"], .rcx [id$="lblNoDeleted"], .rcx [id$="lblDeletedSummary"] {
            display: block; margin: 8px 0; padding: 9px 12px; background: #eef3f7; border: 1px solid #cdd8e2; border-left: 4px solid #2a5d86; }

        /* ---- grids / tables ---- */
        .table-scroll { overflow-x: auto; -webkit-overflow-scrolling: touch; margin-bottom: 12px; border: 1px solid #b9c9d6; background: #fff; }
        .rcx table.sample2 { width: 100%; border-collapse: collapse; background: #fff; }
        .rcx table.sample2 th { padding: 8px 6px; color: #fff; font-weight: bold; font-size: 12px; text-align: center; vertical-align: middle;
                                 border: 1px solid #1f4d75; text-shadow: 0 1px 0 rgba(0,0,0,.35);
                                 background: linear-gradient(#8fb4d3, #2a5d86); }
        .rcx table.sample2 td { padding: 7px 6px; border: 1px solid #c3d1dc; vertical-align: middle; font-size: 12.5px; word-wrap: break-word; }
        .rcx table.sample2 tr:nth-child(odd) > td  { background: #f7fafc; }
        .rcx table.sample2 tr:nth-child(even) > td { background: #e9f0f5; }
        .rcx table.sample2 tr:hover > td { background: #dbe8f2; }
        .rcx table.sample2 tr:first-child:hover th { background: linear-gradient(#8fb4d3, #2a5d86); }
        .rcx .t-venues table.sample2 { min-width: 0; width: 100%; table-layout: auto; }
        .rcx .t-venues table.sample2 th, .rcx .t-venues table.sample2 td { padding: 5px 3px; font-size: 11.5px; }
        .rcx .t-venues th:nth-child(5), .rcx .t-venues td:nth-child(5) { min-width: 84px; word-break: break-all; }    /* long e-mail: wraps */
        .rcx .t-venues .pdf-na { white-space: normal; text-align: center; }
        .rcx .t-city table.sample2 { min-width: 520px; }
        .rcx .t-venues .col-center { text-align: center; }
        .rcx .t-venues .col-left { text-align: left; }
        .rcx td.cty-cell, .rcx .t-venues td:nth-child(n+8), .rcx .t-del td:nth-child(n+7) { text-align: center; }
        /* ---- level-wise (O, A, B, C, CHMT) table inside the city row ---- */
        .rcx table.lvl-tbl { width: 100%; table-layout: fixed; border-collapse: collapse; }
        .rcx table.lvl-tbl th, .rcx table.lvl-tbl td { padding: 4px 6px; font-size: 12px; text-align: center; }
        .rcx table.lvl-tbl td.lvl-name { font-weight: bold; }
        .rcx table.lvl-tbl td.lvl-over { color: #b00020; font-weight: bold; }
        /* click a level (O/A/B/C) -> its module-wise table opens under it; each level opens/closes on its own */
        .rcx table.lvl-tbl a.lvl-tg { font-weight: bold; text-decoration: underline; cursor: pointer; white-space: nowrap; }
        .rcx table.lvl-tbl tr.lt-sel > td { background: #dbeaf5 !important; }
        .rcx table.lvl-tbl td.lt-det-cell { padding: 0 !important; border: 0 !important; background: #f4f7fa !important; }
      
        .rcx .lt-box { padding: 6px; max-height: 240px; overflow-y: auto; }
        .rcx .mod-cap { display: flex; justify-content: space-between; gap: 8px; font-size: 12px; margin-bottom: 4px; }
        .rcx .mod-note { font-size: 11px; color: #666; margin-top: 4px; text-align: left; }
        .rcx table.lvl-tbl tr.mod-zero { display: none; }
        .rcx .mod-wrap.showall table.lvl-tbl tr.mod-zero { display: table-row; }
        .rcx table.lvl-tbl tr.mod-total > td { font-weight: bold; }

        /* View Detail button (level table) */
        .rcx table.lvl-tbl a.lvl-detail {
            display: inline-block; margin: 2px 0; padding: 4px 14px; border: 1px solid #2a5d86; border-radius: 12px;
            background: #fff; color: #1f4d75; font-size: 11.5px; font-weight: bold; text-decoration: none; cursor: pointer; }
        .rcx table.lvl-tbl a.lvl-detail:hover { background: #2a5d86; color: #fff; }

        /* ---- action links inside grids = small pill buttons (venue grid) ---- */
        .rcx .t-venues td a {
            display: inline-block; margin: 2px 0; padding: 3px 10px; border: 1px solid #2a5d86; border-radius: 12px;
            background: #fff; color: #1f4d75; font-size: 11.5px; font-weight: bold; text-decoration: none; white-space: nowrap; }
        .rcx .t-venues td a { white-space: normal; padding: 3px 6px; max-width: 100%; }
        .rcx .t-venues table.sample2 th { font-size: 11px; }
        .rcx .t-venues td a:hover { background: #2a5d86; color: #fff; }

        /* ---- city grid, column "Venues": 4 clear buttons (td.cty-cell / td.cty-venues classes are set by gvCityPreference_RowCreated,
                so these rules never leak into the venue grid that opens inside the city row) ---- */
        .rcx td.cty-cell > br { display: none; }
        .rcx td.cty-venues { width: 210px; padding: 8px 12px; }
        .rcx td.cty-cell > a {
            display: block; width: 100%; max-width: 190px; margin: 6px auto; padding: 9px 12px;
            background: #ffffff; color: #1f4d75 !important; border: 1px solid #c3d1dd; border-radius: 5px;
            text-align: center; text-decoration: none; font-size: 12.5px; font-weight: bold; line-height: 1.25; white-space: nowrap; cursor: pointer;
            box-shadow: 0 1px 3px rgba(0,0,0,.20);
            transition: background .12s ease, color .12s ease, box-shadow .12s ease, transform .08s ease; }
        /* hover / keyboard focus: navy fill, white text */
        .rcx td.cty-cell > a:hover, .rcx td.cty-cell > a:focus {
            background: #2a5d86; color: #ffffff !important; border-color: #1d4a6e; outline: none;
            box-shadow: 0 3px 8px rgba(0,0,0,.30); transform: translateY(-1px); }
        .rcx td.cty-cell > a:active { transform: none; box-shadow: inset 0 2px 4px rgba(0,0,0,.40); }
        /* main action: stronger navy border */
        .rcx td.cty-cell > a[id$="btnToggle"] { border: 2px solid #2a5d86; padding: 8px 12px; }
        /* the city whose venue panel is open: its View / Add Venues button stays filled */
        .rcx tr.city-open td.cty-cell > a[id$="btnToggle"] { background: #2a5d86; color: #ffffff !important; }
        /* Deleted Venues: maroon text, maroon fill on hover */
        .rcx td.cty-cell > a[id$="btnDeleted"] { color: #8f2a2a !important; border-color: #d9b4b4; }
        .rcx td.cty-cell > a[id$="btnDeleted"]:hover, .rcx td.cty-cell > a[id$="btnDeleted"]:focus {
            background: #a32626; color: #ffffff !important; border-color: #7f1d1d; }

        /* ---- Edit / Send / Send to HQ / Restore = same look as the Show button ---- */
        .rcx .t-venues td a.btn-act, .rcx .t-del td a.btn-act {
            display: inline-block; min-width: 66px; margin: 3px 0; padding: 6px 14px; border: 1px solid #0e3556; border-radius: 3px;
            font-size: 12.5px; font-weight: bold; line-height: 1.2; text-align: center; text-decoration: none; white-space: nowrap; cursor: pointer;
            color: #fff !important; text-shadow: 0 1px 0 rgba(0,0,0,.35); background: linear-gradient(#8fb4d3, #2a5d86); }
        .rcx .t-venues td a.btn-act:hover, .rcx .t-del td a.btn-act:hover { background: linear-gradient(#7aa6c9, #1f4d75); color: #fff !important; }
        .rcx .t-venues td a.btn-act:active, .rcx .t-del td a.btn-act:active { box-shadow: inset 0 2px 3px rgba(0,0,0,.35); }
        .rcx .t-venues td a.btn-act-light { color: #14344f !important; text-shadow: none; border-color: #9aaebf; background: linear-gradient(#f7fafc, #d3dde6); }
        .rcx .t-venues td a.btn-act-light:hover { color: #14344f !important; background: linear-gradient(#ffffff, #c5d3df); }

        .rcx .delreq-btn { padding: 3px 6px; border: 1px solid #c62828; border-radius: 3px; background: #fff; color: #c62828; font-size: 11px; font-weight: bold; cursor: pointer; }
        .rcx .delreq-wait { display: block; color: #b26a00; font-size: 11px; font-weight: bold; }
        .rcx .delreq-no { display: block; color: #b71c1c; font-size: 11px; margin-bottom: 3px; }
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
        .rcx input[id$="btnCancelVenue"], .rcx input[id$="btnClosePriority"],
        #consentOverlay input[value="Close"] {
            color: #14344f; text-shadow: none; border-color: #9aaebf; background: linear-gradient(#f7fafc, #d3dde6); }
        .rc-actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; margin-top: 12px; }

        /* ---- consent-link popup ---- */
        #consentOverlay > div { border-top: 4px solid #2a5d86; box-shadow: 0 8px 30px rgba(0,0,0,.3); }
        /* the popup is moved to <body> when shown, so it is styled here and not through .rcx */
    


/* ---- all overlays (loader, consent link, delete): fixed to the visible screen, centred, above everything ---- */
        #sendLoader, #consentOverlay, #deleteOverlay, #candDetailOverlay {
            position: fixed !important; top: 0 !important; left: 0 !important; right: 0 !important; bottom: 0 !important;
            width: 100% !important; height: 100% !important; margin: 0 !important; padding: 12px; box-sizing: border-box;
            align-items: center; justify-content: center; overflow-y: auto; z-index: 100000 !important;
            transform: none !important; }
        #consentOverlay > div { margin: auto !important; max-height: 100%; overflow-y: auto; }
        #candDetailOverlay { display: none; background: rgba(0,0,0,.45); }
        #consentOverlay input[type="button"] {
            padding: 7px 18px; border: 1px solid #0e3556; border-radius: 3px; cursor: pointer; font-size: 13px; font-weight: bold;
            color: #fff; text-shadow: 0 1px 0 rgba(0,0,0,.35); background: linear-gradient(#8fb4d3, #2a5d86); }
        #consentOverlay input[type="button"]:hover { background: linear-gradient(#7aa6c9, #1f4d75); }
        #consentOverlay input[value="Close"] { color: #14344f; text-shadow: none; border-color: #9aaebf; background: linear-gradient(#f7fafc, #d3dde6); }
        /* link box: fixed inside the popup (the theme skin "txt756" made it 756px wide and pushed it outside) */
        #consentOverlay input.consent-url {
            display: block; width: 100%; max-width: 100%; box-sizing: border-box; margin: 0;
            padding: 7px 8px; border: 1px solid #9aaebf; border-radius: 3px; background: #f4f8fb; color: #12304d;
            font: 12px Arial, Helvetica, sans-serif; text-overflow: ellipsis; }
        #consentOverlay .rc-actions { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 12px; }

        /* ---- delete-venue popup (moved to <body> when shown, so styled by id) ---- */
     #deleteOverlay, #delReqOverlay { font-family: Arial, Helvetica, sans-serif; font-size: 13px; color: #1c2b39; }
#deleteOverlay .del-box, #delReqOverlay .del-box { background: #fff; max-width: 440px; width: 90%; margin: auto; padding: 20px; border-radius: 4px;
                          border-top: 4px solid #b71c1c; box-shadow: 0 8px 30px rgba(0,0,0,.3); box-sizing: border-box;
                          max-height: 100%; overflow-y: auto; }
        #deleteOverlay .del-title, #delReqOverlay .del-title { font-size: 15px; font-weight: bold; color: #8e1414; margin-bottom: 10px; }
        #deleteOverlay .del-name, #delReqOverlay .del-name { margin: 10px 0; padding: 8px 10px; background: #f4f8fb; border: 1px solid #cdd8e2; font-weight: bold; color: #12304d; word-wrap: break-word; }
        #deleteOverlay .del-note, #delReqOverlay .del-note { margin: 0 0 4px; color: #5b6b7a; font-size: 12px; }
        #deleteOverlay .del-actions, #delReqOverlay .del-actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; margin-top: 14px; }
        #deleteOverlay input[type="button"], #delReqOverlay input[type="button"] {
            padding: 7px 18px; border: 1px solid #9aaebf; border-radius: 3px; cursor: pointer; font-size: 13px; font-weight: bold;
            color: #14344f; background: linear-gradient(#f7fafc, #d3dde6); }
        #deleteOverlay input[type="button"]:hover, #delReqOverlay input[type="button"]:hover { background: linear-gradient(#ffffff, #c5d3df); }
        #deleteOverlay input.btn-danger, #delReqOverlay input.btn-danger { color: #fff; border-color: #8e1414; text-shadow: 0 1px 0 rgba(0,0,0,.35); background: linear-gradient(#e25555, #b71c1c); }
        #deleteOverlay input.btn-danger:hover, #delReqOverlay input.btn-danger:hover { background: linear-gradient(#d94444, #9f1717); }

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
        /* ---- status pill + Active / Inactive buttons ---- */
        .st-pill { display: inline-block; padding: 1px 9px; border-radius: 10px; font-size: 10.5px; font-weight: bold; }
        .st-pill-on  { background: #e3f4e4; color: #1f6b24; border: 1px solid #a9d6ac; }
        .st-pill-off { background: #fde7e7; color: #a11b1b; border: 1px solid #efb1b1; }
        .rcx .t-venues td a.btn-st {
            display: block; width: 100%; max-width: 92px; margin: 5px auto 0; padding: 5px 8px; border-radius: 4px;
            font-size: 11.5px; font-weight: bold; text-align: center; text-decoration: none; white-space: nowrap;
            color: #fff !important; text-shadow: 0 1px 0 rgba(0,0,0,.3); box-shadow: 0 1px 2px rgba(0,0,0,.28);
            transition: filter .12s ease, transform .08s ease; }
        .rcx .t-venues td a.btn-st:hover { filter: brightness(1.1); transform: translateY(-1px); color: #fff !important; }
        .rcx .t-venues td a.btn-st-off { background: linear-gradient(#e25555, #b71c1c); border: 1px solid #8e1414; }
        .rcx .t-venues td a.btn-st-on  { background: linear-gradient(#4caf50, #2e7d32); border: 1px solid #1f5a22; }
        .rcx .t-venues td a.btn-st-grey { background: linear-gradient(#a3a3a3, #6b6b6b); border: 1px solid #505050; }
        .rcx table.sample2 tr.row-sent td { background: #e8f5e9 !important; }
        .rcx table.sample2 tr.row-rejected td { background: #fdecea !important; }
        .rcx table.sample2 tr.row-off td { background: #e4e4e4 !important; color: #6f6f6f; }
        .rcx .t-venues td a.btn-edit { }

        /* ---- HQ status pill (above the Send to HQ / Withdraw button) ---- */
        .rcx .t-venues .hq-pill { display: block; width: -moz-fit-content; width: fit-content; margin: 0 auto 4px; padding: 2px 9px;
                                  border-radius: 10px; font-size: 11px; font-weight: bold; white-space: nowrap; }
        .st-pill-idle { background: #fff4d6; color: #8a5a00; border: 1px solid #e6c84f; }
        .st-pill-na { background: #eef2f6; color: #6b7c8c; border: 1px solid #d3dde6; }
        .rcx .t-venues .pdf-ver { display: block; margin-top: 3px; font-size: 10.5px; color: #6b7c8c; }
        .rcx .t-venues .pdf-ver-old { color: #a11b1b; text-decoration: line-through; }

        /* ---- Copy / Open consent link (Send Link column) ---- */
        .rcx .lnk-tools { display: flex; flex-wrap: wrap; justify-content: center; gap: 4px; margin-top: 5px; }
        .rcx .lnk-tools button.lnk-btn {
            padding: 3px 8px; border: 1px solid #2a5d86; border-radius: 12px; background: #fff; color: #1f4d75;
            font: bold 11px Arial, Helvetica, sans-serif; white-space: nowrap; cursor: pointer; }
        .rcx .lnk-tools button.lnk-btn:hover { background: #2a5d86; color: #fff; }
        .rcx .last-sent { display: block; margin-top: 4px; font-size: 11px; color: #2e7d32; font-weight: bold; }
        .rcx .lnk-closed { display: inline-block; margin-top: 5px; padding: 2px 8px; border: 1px solid #d3dde6; border-radius: 10px;
                           background: #eef2f6; color: #6b7c8c; font-size: 11px; white-space: nowrap; }

        /* ---- delete icon ---- */
        .rcx input.del-icon { width: 22px; height: 22px; vertical-align: middle; border: 0; padding: 0; background: none; cursor: pointer; }
        .rcx input.del-icon:hover { filter: brightness(.85); transform: scale(1.1); }
        .rcx input.del-icon[disabled] { opacity: .3; cursor: not-allowed; filter: grayscale(1); transform: none; }

        /* ---- Submit (final) button + Submitted badge ---- */
        .rcx .t-venues td a.btn-submit {
            display: block; width: 100%; max-width: 92px; margin: 5px auto 0; padding: 5px 8px; border-radius: 4px;
            font-size: 11.5px; font-weight: bold; text-align: center; text-decoration: none;
            color: #fff !important; border: 1px solid #0e3556; background: linear-gradient(#3a6f9c, #153b5c);
            box-shadow: 0 1px 2px rgba(0,0,0,.28); }
        .rcx .t-venues td a.btn-submit:hover { filter: brightness(1.12); color: #fff !important; }
        .pdf-done { display: block; margin-top: 4px; padding: 2px 8px; border: 1px solid #a9d6ac; border-radius: 10px;
                    background: #e3f4e4; color: #1f6b24 !important; font-size: 11px; font-weight: bold; }

        /* ---- Venues table: its own horizontal scroll bar ----
           The venue panel sits INSIDE a cell of the city table, and a table cell grows to fit its content, so the
           table never scrolled (it was cut off on the right). width:0 + min-width:100% keeps the cell at the page width,
           and the venue table scrolls left / right inside it. Phones (<= 768px) keep the card view below. */
        @media (min-width: 769px) {
            .rcx .table-scroll.t-venues { display: block; width: 0; min-width: 100%; max-width: 100%; overflow-x: auto; overflow-y: hidden; }
            .rcx .t-venues table.sample2 { min-width: 1250px; }
            .rcx .t-venues::-webkit-scrollbar { height: 12px; }
            .rcx .t-venues::-webkit-scrollbar-track { background: #eef2f6; }
            .rcx .t-venues::-webkit-scrollbar-thumb { background: #8fb4d3; border-radius: 6px; border: 2px solid #eef2f6; }
            .rcx .t-venues::-webkit-scrollbar-thumb:hover { background: #2a5d86; }
        }

        /* ---- phones / small tablets: every table row becomes a card, column name shown beside each value ---- */
        @media (max-width: 768px) {
            .rcx .table-scroll { overflow-x: visible; border: 0; background: transparent; }
            .rcx table.sample2:not(.pri-table) { min-width: 0 !important; display: block; width: 100% !important; background: transparent; }
            .rcx table.sample2:not(.pri-table) thead { display: none; }
            .rcx table.sample2:not(.pri-table) tbody { display: block; }
            .rcx table.sample2:not(.pri-table) tr { display: block; margin: 0 0 12px; border: 1px solid #9aaebf; border-radius: 4px;
                                                     overflow: hidden; background: #fff; }
            .rcx table.sample2:not(.pri-table) td { display: flex; justify-content: space-between; align-items: center; gap: 12px;
                width: 100% !important; min-width: 0 !important; padding: 8px 10px !important; border: 0; border-bottom: 1px solid #dde6ee;
                text-align: right !important; font-size: 12.5px !important; word-break: normal !important; }
            .rcx table.sample2:not(.pri-table) td:last-child { border-bottom: 0; }
            .rcx table.sample2:not(.pri-table) td:before { content: attr(data-label); flex: 0 0 38%; text-align: left;
                font-weight: bold; color: #14344f; }
            .rcx table.sample2:not(.pri-table) td > * { max-width: 62%; }
            .rcx .t-venues td a.btn-st, .rcx .t-venues td a.btn-submit, .rcx .t-venues td a.btn-act, .rcx .t-del td a.btn-act { margin: 0 0 0 auto; max-width: 140px; }
            .rcx td.cty-venues { width: 100% !important; flex-direction: column; align-items: stretch; }
            .rcx td.cty-venues:before { flex: none; }
            .rcx td.cty-cell > a { max-width: none; margin: 4px 0; }
            .rcx td.cty-cell > * { max-width: 100%; }
            .rcx table.lvl-tbl { display: table !important; max-width: 100% !important; width: 100% !important; }
            .rcx table.lvl-tbl tr { display: table-row !important; margin: 0 !important; border: 0 !important; }
            .rcx table.lvl-tbl td { display: table-cell !important; width: auto !important; padding: 4px 6px !important;
                                    text-align: center !important; border: 1px solid #c3d1dc !important; }
            .rcx table.lvl-tbl td:before { content: none !important; display: none !important; }
            .rcx table.lvl-tbl tr.mod-zero { display: none !important; }
            .rcx table.lvl-tbl td.lt-det-cell { padding: 0 !important; border: 0 !important; }
            .rcx .mod-wrap.showall table.lvl-tbl tr.mod-zero { display: table-row !important; }
            .rcx table.pri-table { display: block; overflow-x: auto; }
        }

        /* ---- venue panel opened INSIDE the city row (the script below the panel moves it there) ---- */
        .rcx tr.city-open > td { border-bottom-color: #2a5d86; }
        .rcx .t-city table.sample2 td.inl-cell {
            display: table-cell !important; width: auto !important; padding: 4px 14px 16px !important; text-align: left !important;
            background: #f4f8fb !important; border: 2px solid #2a5d86; border-top: 0; font-size: 12.5px; }
        .rcx tr.venue-inline-row:hover > td.inl-cell { background: #f4f8fb !important; }
        .rcx .t-city table.sample2 td.inl-cell:before { content: none !important; display: none !important; }
        .rcx .venue-inline-row .rc-panel-title { margin-top: 6px; }
        .rcx tr.city-open-pri > td, .rcx tr.city-open-del > td { border-bottom-color: #2a5d86; }

        /* ---- send loader ---- */
        #sendLoader { display: none; background: rgba(18,48,77,.55); }
        #sendLoader .box { margin: auto; background: #fff;
                           padding: 24px 32px; border-radius: 6px; border-top: 4px solid #2a5d86; text-align: center;
                           box-shadow: 0 8px 30px rgba(0,0,0,.35); font-weight: bold; color: #14344f; max-width: 90%; }
        #sendLoader .spin { width: 42px; height: 42px; margin: 0 auto 12px; border: 5px solid #d3dde6;
                            border-top-color: #2a5d86; border-radius: 50%; animation: rcspin .9s linear infinite; }
        @keyframes rcspin { to { transform: rotate(360deg); } }

        /* ---- View by HQ button states ---- */
        .rcx .t-venues td a.btn-st.aspNetDisabled { opacity: .55; cursor: not-allowed; pointer-events: none; }
        .rcx .t-venues td a.btn-st.btn-st-done { opacity: 1; cursor: default; }

        /* ---- Exam Centre for (Levels) checkboxes ---- */
        .rcx .lvl-row { display: flex; flex-wrap: wrap; gap: 4px 18px; padding: 6px 0; }
        .rcx .lvl-row span { display: inline-block; white-space: nowrap; }
        .rcx .lvl-row input[type="checkbox"] { margin: 0 5px 0 0; vertical-align: middle; }
        .rcx .lvl-row label { font-weight: bold; color: #14344f; vertical-align: middle; }
        .rcx .lvl-row span[disabled] label, .rcx .lvl-row span[disabled] { color: #6b7c8c; }

        /* levels the RC selected (venue grid column) */
        .rcx .lv-badge { display: inline-block; margin: 1px 2px; padding: 1px 8px; border-radius: 10px; font-size: 11px; font-weight: bold;
                         background: #e6eef6; color: #1f4d75; border: 1px solid #b7cbe0; white-space: nowrap; }
        .rcx .lv-none { color: #8a96a3; font-size: 11.5px; }

        .rcx .pri-field-hint { display: block; margin-top: 3px; font-size: 11.5px; color: #5c7690; }
        /* Course Level / Exam Cycle banner: asp:Label renders as an inline <span>, so a long text wrapped
           over the next block and overlapped it. Force it to a full-width block in normal flow. */
        .rcx .cycle-banner, .rcx span.cycle-banner {
            display: block !important; position: static !important; float: none !important; clear: both;
            width: 100% !important; height: auto !important; min-height: 0 !important; max-width: 100%;
            margin: 0 0 12px; padding: 10px 14px; overflow: visible; white-space: normal; word-wrap: break-word;
            line-height: 1.5; background: #fff7d6; border: 1px solid #e6c84f;
            border-left: 5px solid #c88a00; border-radius: 3px; color: #14344f; font-size: 13.5px; font-weight: bold; }
        .rcx .cycle-banner b { color: #8a1c1c; }
    </style>

    <div class="rcx">


    <asp:Label ID="lblCycleBanner" runat="server" CssClass="cycle-banner" Visible="false" />

    <div class="rc-filter">
        <div class="field" style="display:none">
            <asp:Label ID="LabelCourseLevel" runat="server" SkinID="CaptionLabel" Text="Course Level" Font-Bold="true" />
            <asp:Label ID="lblCourseLevel" runat="server" ForeColor="#1f4e79" Font-Bold="true" />
        </div>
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
            <asp:Button ID="btnLoad" runat="server" Text="Show" OnClick="btnLoad_Click" CausesValidation="false" OnClientClick="showLoader('Loading, please wait...');" />
        </div>
        <div class="field">
            <%-- RC freezes its OWN venues for the shown exam. Shown by the code only after Show and while nothing is frozen. --%>
            <asp:Button ID="btnFreezeRc" runat="server" Text="Freeze" Visible="false"
                CausesValidation="false" OnClick="btnFreezeRc_Click"
                ToolTip="After freezing you can only view the data. Only HO can unfreeze."
                OnClientClick="return confirmBusy('Freeze all your venues for this exam? After freezing you cannot add, edit, delete or send anything - you can only view. The consent links already sent to the ES and RC will stop working. Only HO can unfreeze. Do you want to continue?', 'Freezing, please wait...');"
                style="background:#c62828; color:#ffffff; border:1px solid #a01f1f; font-weight:bold;" />
        </div>
    </div>

    <asp:Label ID="lblFreezeMsg" runat="server" SkinID="CaptionLabel" Font-Bold="true" Visible="false" />

    <%-- Exceptional freeze cases: the RC can only see them and send them to HQ --%>
    <asp:Panel ID="pnlCases" runat="server" Visible="false" OnLoad="pnlCases_Load"
        style="position:fixed;top:0;left:0;right:0;bottom:0;z-index:99998;background:rgba(0,0,0,.55);padding:20px;overflow:auto;">
        <div style="background:#fff;color:#222;max-width:960px;margin:20px auto;padding:16px;border-radius:6px;font-size:13px;">
            <b style="font-size:15px;">Pending freeze cases</b>
            <asp:Literal ID="litCases" runat="server" />
            <div style="text-align:right;margin-top:12px;">
                <input type="button" value="Close" onclick="this.parentNode.parentNode.parentNode.style.display='none';" />
                <asp:Button ID="btnSendHq" runat="server" Text="Send to HQ" CausesValidation="false" OnClick="btnSendHq_Click"
                    OnClientClick="return confirmBusy('Send all these cases to HQ?', 'Sending, please wait...');"
                    style="background:#1565c0;color:#fff;border:1px solid #0d47a1;font-weight:bold;padding:5px 18px;" />
            </div>
        </div>
    </asp:Panel>

    <asp:Label ID="lblHqStatus" runat="server" Font-Bold="true" EnableViewState="false" Visible="false" style="display:block;margin:6px 0;" />
    <asp:Label ID="lblHoMoved" runat="server" EnableViewState="false" Visible="false" style="display:block;margin:8px 0;padding:10px 14px;background:#fff8e1;border:1px solid #f0a500;border-radius:3px;color:#5d4200;" />

    <asp:Label ID="lblNoData" runat="server" SkinID="CaptionLabel" Text="No city preference data found for this RC." Visible="false" />

    <div id="divGrid" runat="server" class="table-scroll t-city">
        <asp:GridView ID="gvCityPreference" runat="server" AutoGenerateColumns="false" AllowPaging="false"
            CssClass="sample2 gv-city" Width="100%" DataKeyNames="pref_id"
            OnRowCommand="gvCityPreference_RowCommand"
            OnRowCreated="gvCityPreference_RowCreated"
            OnRowDataBound="gvCityPreference_RowDataBound">
            <Columns>
                <asp:TemplateField HeaderText="City Name(City Code)">
                    <ItemTemplate>
                        <span class="city-name" data-city='<%# Server.HtmlEncode(Convert.ToString(Eval("city_code"))) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("city_name"))) %>&nbsp;(<%# Server.HtmlEncode(Convert.ToString(Eval("city_code"))) %>)</span>
                    </ItemTemplate>

                </asp:TemplateField>
                <asp:TemplateField HeaderText="Per Session (Max) - Level wise">
                    <ItemTemplate>
                        <%# Eval("LevelHtml") %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Venues">
                    <ItemTemplate>
                        <asp:LinkButton ID="btnToggle" runat="server"
                            ToolTip="Open this city: view, add or edit its venues (click again to close)"
                            CommandName="ToggleVenues"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="View / Add Venues" CausesValidation="false" OnClientClick="showLoader('Loading venues, please wait...');" /><br />
                        <asp:LinkButton ID="btnSetPriority" runat="server"
                            ToolTip="Set the priority order of the venues of this city"
                            CommandName="SetPriority"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="Set Priority" CausesValidation="false" OnClientClick="showLoader('Loading priority, please wait...');" /><br />
                        <asp:LinkButton ID="btnDeleted" runat="server"
                            ToolTip="Venues deleted from this city (can be restored)"
                            CommandName="DeletedVenues"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="Deleted Venues (0)" CausesValidation="false" OnClientClick="showLoader('Loading deleted venues, please wait...');" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>

    <asp:Panel ID="phPriorityPanel" runat="server" Visible="false">
        <br />
        <div class="rc-panel-title"><asp:Label ID="Label15" runat="server" SkinID="CaptionLabel" Text="Set Venue Priority &mdash; Exam City:" />
                    <asp:Label ID="lblPriorityCity" runat="server" SkinID="CaptionLabel" /></div>
        <asp:HiddenField ID="hdnPriCityCode" runat="server" />
        <asp:Label ID="lblPriorityMsg" runat="server" SkinID="CaptionLabel" Font-Bold="true" Visible="false" />
        <asp:Literal ID="litPriorityTable" runat="server" />
        <div class="rc-actions">
            <asp:Button ID="btnClosePriority" runat="server" Text="Close" OnClick="btnClosePriority_Click" CausesValidation="false" />
            <asp:Button ID="btnSavePriority" runat="server" Text="Save Priority" OnClick="btnSavePriority_Click" CausesValidation="false" OnClientClick="showLoader('Saving priority, please wait...');" />
        </div>
    </asp:Panel>

    <asp:Panel ID="phDeletedPanel" runat="server" Visible="false">
        <br />
        <div class="rc-panel-title"><asp:Label ID="Label17" runat="server" SkinID="CaptionLabel" Text="Deleted Venues &mdash; Exam City:" />
                    <asp:Label ID="lblDeletedCityCode" runat="server" SkinID="CaptionLabel" /></div>

        <asp:Label ID="lblDeletedSummary" runat="server" SkinID="CaptionLabel" Font-Bold="true" />
        <asp:Label ID="lblDeletedMsg" runat="server" SkinID="CaptionLabel" Font-Bold="true" Visible="false" />

        <div class="table-scroll t-del">
        <asp:GridView ID="gvDeleted" runat="server" AutoGenerateColumns="false" AllowPaging="false"
            CssClass="sample2 gv-deleted" Width="100%" DataKeyNames="venue_id"
            OnRowCommand="gvDeleted_RowCommand"
            OnRowDataBound="gvDeleted_RowDataBound">
            <Columns>
                <asp:BoundField HeaderText="City" DataField="city_name" />
                <asp:BoundField HeaderText="Old Priority" DataField="pri_text" />
                <asp:BoundField HeaderText="Venue Code" DataField="venue_code" />
                <asp:BoundField HeaderText="ES Name" DataField="es_name" />
                <asp:BoundField HeaderText="Phone" DataField="es_phone" />
                <asp:BoundField HeaderText="Venue Name" DataField="centre_name" />
                <asp:BoundField HeaderText="Tentative Capacity By RC" DataField="Tent_Capacity" />
                <asp:BoundField HeaderText="Deleted By" DataField="delreq_text" />
                <asp:TemplateField HeaderText="Restore">
                    <ItemTemplate>
                        <asp:ImageButton ID="lnkRestore" runat="server"
                            ImageUrl="~/images/restore.png" CssClass="del-icon"
                            AlternateText="Restore" ToolTip="Restore this venue"
                            CommandName="RestoreVenue" CommandArgument='<%# Eval("venue_id") %>'
                            CausesValidation="false"
                            OnClientClick="return confirmBusy('Restore this venue? It will go back to its old city and priority.', 'Restoring venue, please wait...');" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
        </div>
        <asp:Label ID="lblNoDeleted" runat="server" SkinID="CaptionLabel" Text="No deleted venues for this city." Visible="false" />

        <div class="rc-actions">
            <asp:Button ID="btnCloseDeleted" runat="server" Text="Close" OnClick="btnCloseDeleted_Click" CausesValidation="false" />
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
  <div class="table-scroll t-venues">
  <asp:GridView ID="gvVenues" runat="server" AutoGenerateColumns="false" AllowPaging="false"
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
            ItemStyle-Width="11%" HeaderStyle-Width="11%"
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
            
                    <asp:BoundField HeaderText="Final Capacity By ES" DataField="Final_Capacity"
            NullDisplayText="Consent form not uploaded"
            ItemStyle-Width="7%" HeaderStyle-Width="7%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <%-- Levels the RC ticked when it created / edited the venue (Exam_Venues.RC_Allowed_Level). View only. --%>
        <asp:TemplateField HeaderText="Levels (selected by RC)"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:Literal ID="litRcLevels" runat="server" />
            </ItemTemplate>
        </asp:TemplateField>

        <asp:TemplateField HeaderText="Edit"
            ItemStyle-Width="6%" HeaderStyle-Width="6%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:LinkButton ID="lnkEdit" runat="server" Text="Edit" CssClass="btn-act"
                    CommandName="EditVenue" CommandArgument='<%# Container.DataItemIndex %>'
                    CausesValidation="false" OnClientClick="showLoader('Loading venue details, please wait...');" />
            </ItemTemplate>
        </asp:TemplateField>

        <%-- HQ Status: one clear status badge + one action button.
             Is_Finalized 0 / 1 = "Not sent to HQ"  -> button [Send to HQ]  (sets 2)
             Is_Finalized 2     = "Sent to HQ"      -> button [Withdraw]    (sets 1, or 0 without PDF)
             Is_Finalized 3     = "Accepted by HO"  (locked, no button)
             Is_Finalized 4     = "Finalized by HO" (HO finalized + saved, locked, no button)
             Is_Finalized -3    = "Rejected by HO"  (locked, ES must upload a new PDF) --%>
        <asp:TemplateField HeaderText="HQ Status to view"
            ItemStyle-Width="10%" HeaderStyle-Width="10%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:Label ID="lblHqState" runat="server" CssClass="hq-pill st-pill" />
                <asp:LinkButton ID="lnkStatus" runat="server"
                    CommandName="ViewByHQ" CommandArgument='<%# Container.DataItemIndex %>'
                    CausesValidation="false" />
            </ItemTemplate>
        </asp:TemplateField>

        <asp:TemplateField HeaderText="Send Link"
            ItemStyle-Width="6%" HeaderStyle-Width="6%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:LinkButton ID="lnkSendLink" runat="server"
                    Text="Send link (SMS/Email)"
                    CssClass="lnkSendLink btn-act"
                    CommandName="SendLink"
                    CommandArgument='<%# Container.DataItemIndex %>'
                    CausesValidation="false"
                    OnClientClick="return confirmSend();" />
                <asp:Label ID="lblLastSent" runat="server" CssClass="last-sent" Visible="false" />
                <%-- Copy / Open the consent form link of THIS venue (filled in gvVenues_RowDataBound, no postback) --%>
                <asp:Literal ID="litLinkTools" runat="server" />
            </ItemTemplate>
        </asp:TemplateField>

        <%-- Signed consent PDF uploaded by the ES (Is_Finalized = 1).
             RC downloads it, then the Submit button appears; Submit sets Is_Finalized = 2. --%>
        <asp:TemplateField HeaderText="System PDF (unsigned)"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:LinkButton ID="lnkSysPdf" runat="server" Text="Download"
                    CommandName="DownloadSysPdf"
                    CommandArgument='<%# Container.DataItemIndex %>'
                    CausesValidation="false" Visible="false" />
                <asp:Label ID="lblSysPdfNA" runat="server" Text="Not available" CssClass="pdf-na" />
                <asp:Label ID="lblSysVer" runat="server" CssClass="pdf-ver" Visible="false" />
            </ItemTemplate>
        </asp:TemplateField>

        <asp:TemplateField HeaderText="Signed PDF"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <span class="pdf-cell">
                    <asp:ImageButton ID="imgPdf" runat="server"
                        ImageUrl="~/images/pdf.jpg" CssClass="pdf-icon"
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
                <%-- upload date + form version of the signed PDF, e.g. "27-Nov-2026 (v2)" (set in gvVenues_RowDataBound) --%>
                <asp:Label ID="lblSignedInfo" runat="server" CssClass="pdf-ver" Visible="false" />
                <asp:Label ID="lblSignedNote" runat="server" Text="Re-upload needed" Visible="false"
                    CssClass="st-pill st-pill-off" ToolTip="The form was changed after this signed PDF was uploaded. The ES must upload a new signed PDF." />
            </ItemTemplate>
        </asp:TemplateField>

        <%-- Consent form status of this venue (set in gvVenues_RowDataBound) --%>
        <asp:TemplateField HeaderText="Consent Status"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:Label ID="lblConsentState" runat="server" CssClass="st-pill" />
            </ItemTemplate>
        </asp:TemplateField>

        <%-- Delete: the icon only opens the "Are you sure?" popup (OnClientClick is set in RowDataBound).
             Delete in the popup sets Exam_Venues.RC_IsActive = 0; the venue moves to "Deleted Venues" and can be restored. --%>
        <asp:TemplateField HeaderText="Delete"
            ItemStyle-Width="5%" HeaderStyle-Width="5%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:ImageButton ID="imgDelete" runat="server"
                    ImageUrl="~/images/delete.png" CssClass="del-icon"
                    AlternateText="Delete" ToolTip="Delete this venue"
                    CausesValidation="false" />
                <asp:Literal ID="litDelReq" runat="server" />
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
                <asp:Label ID="lblEsPhoneConfirm" runat="server" SkinID="CaptionLabel" Text="Confirm Phone &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtEsPhoneConfirm" runat="server" MaxLength="10" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="rfvEsPhoneConfirm" runat="server" ControlToValidate="txtEsPhoneConfirm"
                    ErrorMessage="Please re-enter the phone number." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                <asp:CompareValidator ID="cvEsPhone" runat="server" ControlToValidate="txtEsPhoneConfirm" ControlToCompare="txtEsPhone"
                    Operator="Equal" Type="String" ErrorMessage="Phone numbers do not match."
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
                <asp:Label ID="lblEsMailConfirm" runat="server" SkinID="CaptionLabel" Text="Confirm Email &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtEsMailConfirm" runat="server" MaxLength="150" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="rfvEsMailConfirm" runat="server" ControlToValidate="txtEsMailConfirm"
                    ErrorMessage="Please re-enter the email." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                <asp:CompareValidator ID="cvEsMail" runat="server" ControlToValidate="txtEsMailConfirm" ControlToCompare="txtEsMail"
                    Operator="Equal" Type="String" ErrorMessage="Email addresses do not match."
                    CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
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
                    AutoPostBack="true" OnSelectedIndexChanged="ddlState_SelectedIndexChanged"
                    onchange="showLoader('Loading districts, please wait...');">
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
                <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Tentative Capacity &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <asp:TextBox ID="txtCapacity" runat="server" MaxLength="200" SkinID="txt248" />
                <asp:RequiredFieldValidator ID="RequiredFieldValidator1" runat="server" ControlToValidate="txtCapacity"
                    ErrorMessage="Capacity is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label12" runat="server" SkinID="CaptionLabel" Text="Venue Code" />
                <asp:TextBox ID="txtVenueCode" runat="server" MaxLength="200" SkinID="txt248" Enabled="false" />
            </div>

            <div class="field">
                <asp:Label ID="Label16" runat="server" SkinID="CaptionLabel" Text="Priority" />
                <asp:TextBox ID="txtPriority" runat="server" MaxLength="3" SkinID="txt248"
                    onkeypress="return event.charCode >= 48 &amp;&amp; event.charCode &lt;= 57;" />
                <asp:Label ID="lblPriHint" runat="server" CssClass="pri-field-hint" />
                <asp:RangeValidator ID="rvPriority" runat="server" ControlToValidate="txtPriority"
                    Type="Integer" MinimumValue="1" MaximumValue="999"
                    ErrorMessage="Enter a whole number of 1 or more, or leave it empty to put this venue last."
                    CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <div class="field">
                <asp:Label ID="Label13" runat="server" SkinID="CaptionLabel" Text="Exam Centre Type &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                <%-- items come from the Exam_Centre_Type table (BindExamCentreTypeDropdown) - nothing is hard coded here --%>
                <asp:DropDownList ID="ddlExamCentreType" runat="server"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlExamCentreType_SelectedIndexChanged"
                    onchange="showLoader('Please wait...');" />
                <asp:RequiredFieldValidator ID="rfvExamCentreType" runat="server"
                    ControlToValidate="ddlExamCentreType" InitialValue="0"
                    ErrorMessage="Exam Centre Type is required."
                    CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </div>

            <%-- Exam Centre for (Levels): hidden until an Exam Centre Type is chosen (ApplyLevelRules in the .cs shows it).
                 A Level is split: A (1-4) and A (5-10) can be ticked separately or both. --%>
            <asp:Panel ID="pnlLevels" runat="server" CssClass="field" style="display:none">
                <asp:Label ID="LabelLevels" runat="server" SkinID="CaptionLabel" Text="Exam Centre for (Levels)" />
                <div class="lvl-row">
                    <asp:CheckBox ID="chkLevelO"    runat="server" Text="O"        Enabled="false" />
                    <asp:CheckBox ID="chkLevelA14"  runat="server" Text="A (1-4)"  Enabled="false" />
                    <asp:CheckBox ID="chkLevelA510" runat="server" Text="A (5-10)" Enabled="false" />
                    <asp:CheckBox ID="chkLevelB"    runat="server" Text="B"        Enabled="false" />
                    <asp:CheckBox ID="chkLevelC"    runat="server" Text="C"        Enabled="false" />
                    <asp:CheckBox ID="chkLevelT"    runat="server" Text="T (CHMT 'O' Level)" Enabled="false" />
                </div>
                <asp:Label ID="lblNoLevels" runat="server" CssClass="pri-field-hint" Visible="false"
                    Text="No level is enabled for this Exam Centre Type." />
            </asp:Panel>

        </div>

        <div class="rc-actions">
            <asp:Button ID="btnCancelVenue" runat="server" Text="Close" OnClick="btnCancelVenue_Click" CausesValidation="false" />
            <asp:Button ID="btnSaveVenue" runat="server" Text="Save Venue" OnClick="btnSaveVenue_Click" ValidationGroup="VenueForm"
                OnClientClick="if (typeof(Page_ClientValidate) === 'function') { if (!Page_ClientValidate('VenueForm')) return false; } showLoader('Saving venue, please wait...');" />
        </div>
    </asp:Panel>

    <script type="text/javascript">
        // VENUE PANEL INSIDE THE CITY: the panel (venue list + Add / Edit form) is rendered here, but the script puts it into a
        // new row directly under the city the RC clicked ("View / Add Venues"), like a dropdown of that city.
        // It stays in the same <form>, so Save / Edit / validators work exactly as before.
        (function () {
            var panel = document.getElementById('<%= phVenuePanel.ClientID %>');
            if (!panel) return;

            var hc = panel.querySelector("input[id$='hdnCityCode']");
            var code = hc ? hc.value : '';
            var row = null;
            if (code) {
                var marks = document.querySelectorAll('.t-city span.city-name');
                for (var i = 0; i < marks.length; i++) {
                    if (marks[i].getAttribute('data-city') === code) { row = marks[i].closest('tr'); break; }
                }
            }

            if (row) {
                var tr = document.createElement('tr');
                tr.className = 'venue-inline-row';
                var td = document.createElement('td');
                td.className = 'inl-cell';
                td.colSpan = row.children.length;
                tr.appendChild(td);
                row.parentNode.insertBefore(tr, row.nextSibling);
                td.appendChild(panel);
                row.className = (row.className + ' city-open').replace(/^\s+/, '');
            }

            // After the page is shown (the browser has restored the scroll position): bring the Edit form, or the
            // "link sent" message, into view so the RC never has to scroll to find it.
            window.addEventListener('load', function () {
                setTimeout(function () {
                    var hv = panel.querySelector("input[id$='hdnVenueId']");
                    var msg = panel.querySelector("span[id$='lblSendLinkMsg']");
                    var target = null;
                    if (hv && hv.value && hv.value !== '0') target = panel.querySelector('.rc-form-title');
                    else if (msg && msg.textContent) target = msg;
                    if (target && target.scrollIntoView) target.scrollIntoView({ block: 'center' });
                }, 60);
            });
        })();
    </script>

    <script type="text/javascript">
        // SET PRIORITY INSIDE THE CITY: same idea as the venue panel above - the priority panel is rendered at the bottom,
        // the script puts it into a new row directly under the city whose "Set Priority" was clicked.
        (function () {
            var panel = document.getElementById('<%= phPriorityPanel.ClientID %>');
            if (!panel) return;

            var hc = panel.querySelector("input[id$='hdnPriCityCode']");
            var code = hc ? hc.value : '';
            var row = null;
            if (code) {
                var marks = document.querySelectorAll('.t-city span.city-name');
                for (var i = 0; i < marks.length; i++) {
                    if (marks[i].getAttribute('data-city') === code) { row = marks[i].closest('tr'); break; }
                }
            }
            if (!row) return;

            var tr = document.createElement('tr');
            tr.className = 'venue-inline-row';
            var td = document.createElement('td');
            td.className = 'inl-cell';
            td.colSpan = row.children.length;
            tr.appendChild(td);
            row.parentNode.insertBefore(tr, row.nextSibling);
            td.appendChild(panel);
            row.className = (row.className + ' city-open-pri').replace(/^\s+/, '');

            window.addEventListener('load', function () {
                setTimeout(function () {
                    var t = panel.querySelector('.rc-panel-title');
                    if (t && t.scrollIntoView) t.scrollIntoView({ block: 'center' });
                }, 60);
            });
        })();
    </script>

    <script type="text/javascript">
        // DELETED VENUES INSIDE THE CITY: same idea as the venue panel above - the priority panel is rendered at the bottom,
        // the script puts it into a new row directly under the city whose "Deleted Venues" was clicked.
        (function () {
            var panel = document.getElementById('<%= phDeletedPanel.ClientID %>');
            if (!panel) return;

            var lb = panel.querySelector("span[id$='lblDeletedCityCode']");
            var mm = lb ? lb.textContent.match(/\(([^()]*)\)\s*$/) : null;
            var code = mm ? mm[1] : '';
            var row = null;
            if (code) {
                var marks = document.querySelectorAll('.t-city span.city-name');
                for (var i = 0; i < marks.length; i++) {
                    if (marks[i].getAttribute('data-city') === code) { row = marks[i].closest('tr'); break; }
                }
            }
            if (!row) return;

            var tr = document.createElement('tr');
            tr.className = 'venue-inline-row';
            var td = document.createElement('td');
            td.className = 'inl-cell';
            td.colSpan = row.children.length;
            tr.appendChild(td);
            row.parentNode.insertBefore(tr, row.nextSibling);
            td.appendChild(panel);
            row.className = (row.className + ' city-open-del').replace(/^\s+/, '');

            window.addEventListener('load', function () {
                setTimeout(function () {
                    var t = panel.querySelector('.rc-panel-title');
                    if (t && t.scrollIntoView) t.scrollIntoView({ block: 'center' });
                }, 60);
            });
        })();
    </script>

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

    <%-- Delete venue: the popup's Delete button clicks this hidden server button (venue id is in hdnDeleteVenueId) --%>
    <asp:HiddenField ID="hdnDeleteVenueId" runat="server" Value="0" />
    <asp:Button ID="btnConfirmDelete" runat="server" Text="Delete" OnClick="btnConfirmDelete_Click" CausesValidation="false" style="display:none" />
    <asp:HiddenField ID="hdnDetailCity" runat="server" />
    <asp:Button ID="btnCandDetailHidden" runat="server" OnClick="btnCandDetailHidden_Click" CausesValidation="false" style="display:none" />

    <div id="deleteOverlay" style="display:none; position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.45); z-index:9999;">
        <div class="del-box">
            <div class="del-title">Delete Venue</div>
            <div>Are you sure you want to delete this venue?</div>
            <div class="del-name" id="delVenueName"></div>
            <div class="del-note">It will move to <b>Deleted Venues</b> of this city. You can restore it later and it will come back to the same city and the same priority.</div>
            <div class="del-actions">
                <input type="button" value="Close" onclick="closeDeleteModal();" />
                <input type="button" value="Delete" class="btn-danger" onclick="confirmDeleteVenue();" />
            </div>
        </div>
    </div>

    <asp:HiddenField ID="hdnReqVenueId" runat="server" Value="0" />
    <asp:HiddenField ID="hdnReqReason" runat="server" />
    <asp:Button ID="btnSendDeleteRequest" runat="server" Text="Send" OnClick="btnSendDeleteRequest_Click" CausesValidation="false" style="display:none" />

    <div id="delReqOverlay" style="display:none; position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.45); z-index:9999;">
        <div class="del-box">
            <div class="del-title">Delete Request to HO</div>
            <div>This venue is finalized. It will be deleted only after HO accepts your request.</div>
            <div class="del-name" id="reqVenueName"></div>
            <textarea id="reqReason" rows="4" maxlength="500" placeholder="Reason (required)" style="width:100%; box-sizing:border-box;"></textarea>
            <div class="del-actions">
                <input type="button" value="Close" onclick="closeDelReqModal();" />
                <input type="button" value="Send Request" class="btn-danger" onclick="confirmDelReq();" />
            </div>
        </div>
    </div>

    <div id="sendLoader">
        <div class="box"><div class="spin"></div><div id="sendLoaderText">Please wait...</div></div>
    </div>

    <div id="consentOverlay" style="display:none; position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.45); z-index:9999;">
        <div style="background:#fff; max-width:460px; width:90%; margin:auto; padding:20px; border-radius:4px;">
            <asp:Label ID="Label10" runat="server" SkinID="CaptionLabel" Text="Venue Saved" Font-Bold="true" /><br /><br />
            <asp:Label ID="Label11" runat="server" SkinID="CaptionLabel" Text="Copy this consent form link and send it to the concerned ES:" /><br /><br />
            <asp:TextBox ID="txtConsentLink" runat="server" ReadOnly="true" EnableTheming="false" CssClass="consent-url" />
            <br /><br />
            <asp:Label ID="lblCopyStatus" runat="server" SkinID="CaptionLabel" Text="Link copied to clipboard." Visible="false" />
            <div class="rc-actions" style="justify-content:flex-start;">
                <input type="button" value="Copy Link" onclick="copyConsentLink(this);" />
                <input type="button" value="Open Link" onclick="openConsentLink();" />
                <input type="button" value="Close" onclick="closeConsentModal();" />
            </div>
        </div>
    </div>

    </div>

</asp:Content>
<%--<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>--%>
