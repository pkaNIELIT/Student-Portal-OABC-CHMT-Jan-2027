<%@ Control Language="C#" AutoEventWireup="true" CodeFile="ConsentUploadPanel.ascx.cs" Inherits="ConsentUploadPanel" %>
<style type="text/css">
    .cup-box { border: 1px solid #b8c7d9; border-left: 5px solid #003366; background: #f4f8fc; border-radius: 6px; padding: 12px 16px; margin: 10px 0 18px; }
    .cup-title { font-weight: bold; color: #003366; margin-bottom: 6px; }
    .cup-status-no { color: #a35b00; font-weight: 600; }
    .cup-status-yes { color: #1e7e34; font-weight: 600; }
    .cup-actions { margin-top: 8px; }
    .cup-actions .cup-btn { display: inline-block; background: #003366; color: #fff; border: 0; padding: 6px 18px; margin-right: 8px; border-radius: 4px; cursor: pointer; }
    .cup-actions .cup-btn-grey { background: #777; }
    .cup-hint { font-size: 12px; color: #55606b; margin-top: 4px; }
    .cup-msg-ok { color: #1e7e34; font-weight: 600; display: block; margin-top: 6px; }
    .cup-msg-err { color: #c0392b; font-weight: 600; display: block; margin-top: 6px; }
    .cup-link { text-decoration: none; }
    .cup-warn { display: block; color: #8a4b00; background: #fff4e0; border: 1px solid #f0c987; border-radius: 4px; padding: 6px 10px; margin-top: 8px; font-weight: 600; }
    .cup-sign-overlay { display: none; position: fixed; left: 0; top: 0; width: 100%; height: 100%; background: rgba(0,0,0,.6); z-index: 99999; align-items: center; justify-content: center; }
    .cup-sign-box { background: #fff; width: 92%; max-width: 540px; border-radius: 6px; border-top: 8px solid #b30000; box-shadow: 0 8px 28px rgba(0,0,0,.45); padding: 20px 22px 18px; font-family: Arial, Helvetica, sans-serif; }
    .cup-sign-title { margin: 0 0 10px; font-size: 18px; font-weight: bold; color: #b30000; }
    .cup-sign-msg { margin: 0 0 8px; font-size: 14px; line-height: 1.55; color: #b30000; font-weight: bold; }
    .cup-sign-msg-hi { margin: 0 0 6px; font-size: 13px; line-height: 1.55; color: #444; }
    .cup-sign-actions { text-align: right; margin-top: 16px; }
    .cup-sign-btn { display: inline-block; padding: 8px 18px; margin-left: 8px; border: 0; border-radius: 3px; font-size: 14px; font-weight: bold; cursor: pointer; color: #fff; }
    .cup-sign-ok { background: #b30000; }
    .cup-sign-cancel { background: #003366; }
</style>
<asp:Panel ID="pnlSystem" runat="server" CssClass="cup-box">
    <div class="cup-title">System generated PDF (unsigned)</div>
    <asp:Label ID="lblSysInfo" runat="server" CssClass="cup-status-yes" />
    <div class="cup-actions">
        <asp:HyperLink ID="hlSystemPdf" runat="server" CssClass="cup-btn cup-link" Text="Download system PDF" />
    </div>
    <div class="cup-hint">Print this PDF, sign / stamp it, write the name, place and date, then upload it below as the signed consent form.</div>
</asp:Panel>
<div class="cup-box cup-box-sign">
    <div class="cup-title">Upload the Duly Signed PDF Copy of the Annexure-13 Form at the earliest / &#2325;&#2371;&#2346;&#2351;&#2366; &#2361;&#2360;&#2381;&#2340;&#2366;&#2325;&#2381;&#2359;&#2352;&#2367;&#2340; &#2309;&#2344;&#2369;&#2354;&#2327;&#2381;&#2344;&#2325;-13 (Annexure-13) &#2346;&#2381;&#2352;&#2346;&#2340;&#2381;&#2352; &#2325;&#2368; &#2360;&#2381;&#2325;&#2376;&#2344; &#2325;&#2368; &#2327;&#2312; &#2346;&#2368;&#2337;&#2368;&#2319;&#2347; (PDF) &#2346;&#2381;&#2352;&#2340;&#2367; &#2351;&#2341;&#2366;&#2358;&#2368;&#2328;&#2381;&#2352; &#2309;&#2346;&#2354;&#2379;&#2337;  &#2325;&#2352;&#2375;&#2306;</div>

    <asp:Panel ID="pnlMain" runat="server">
        <asp:Label ID="lblStatus" runat="server" />
        <asp:Label ID="lblOutdated" runat="server" CssClass="cup-warn" Visible="false"
            Text="Re-upload needed: the form was changed after this signed PDF was uploaded. Download the new system PDF, sign / stamp it and upload it again." />

        <%-- Shown only when a PDF already exists --%>
        <asp:Panel ID="pnlExisting" runat="server" CssClass="cup-actions">
            <asp:Button ID="btnDownload" runat="server" Text="Download PDF" CssClass="cup-btn"
                CausesValidation="false" OnClick="btnDownload_Click" />
            <asp:Button ID="btnReplace" runat="server" Text="Replace PDF" CssClass="cup-btn cup-btn-grey"
                CausesValidation="false" OnClick="btnReplace_Click" />
        </asp:Panel>

        <%-- Shown when nothing is uploaded yet, or after "Replace PDF" was clicked --%>
        <asp:Panel ID="pnlUpload" runat="server" CssClass="cup-actions">
            <asp:FileUpload ID="fuPdf" runat="server" accept="application/pdf,.pdf" />
            <asp:Button ID="btnUpload" runat="server" Text="Upload PDF" CssClass="cup-btn"
                CausesValidation="false" OnClick="btnUpload_Click" />
            <asp:Button ID="btnCancelReplace" runat="server" Text="Cancel" CssClass="cup-btn cup-btn-grey"
                CausesValidation="false" OnClick="btnCancelReplace_Click" />
            <div class="cup-hint">Only a PDF file (maximum <asp:Literal ID="litMaxMb" runat="server" /> MB).</div>
        </asp:Panel>

        <asp:Label ID="lblMsg" runat="server" />
    </asp:Panel>
</div>

<%-- Warning shown before "Upload PDF" (first upload and "Replace PDF" -> new upload both use this button) --%>
<div id="cupSignOverlay" class="cup-sign-overlay" role="alertdialog" aria-modal="true" aria-labelledby="cupSignTitle">
    <div class="cup-sign-box">
        <h3 id="cupSignTitle" class="cup-sign-title">&#9888; Important &ndash; Signature and Stamp Required / &#2361;&#2360;&#2381;&#2340;&#2366;&#2325;&#2381;&#2359;&#2352; &#2324;&#2352; &#2350;&#2369;&#2361;&#2352; &#2310;&#2357;&#2358;&#2381;&#2351;&#2325;</h3>
        <p class="cup-sign-msg">Please ensure that the PDF you are about to upload has been duly signed and stamped by the authorized person. A consent form that is not signed and stamped by the authorized person will be treated as INVALID.</p>
        <p class="cup-sign-msg-hi">&#2325;&#2371;&#2346;&#2351;&#2366; &#2360;&#2369;&#2344;&#2367;&#2358;&#2381;&#2330;&#2367;&#2340; &#2325;&#2352;&#2375;&#2306; &#2325;&#2367; &#2309;&#2346;&#2354;&#2379;&#2337; &#2325;&#2368; &#2332;&#2366; &#2352;&#2361;&#2368; PDF &#2346;&#2352; &#2309;&#2343;&#2367;&#2325;&#2371;&#2340; &#2357;&#2381;&#2351;&#2325;&#2381;&#2340;&#2367; &#2342;&#2381;&#2357;&#2366;&#2352;&#2366; &#2357;&#2367;&#2343;&#2367;&#2357;&#2340; &#2361;&#2360;&#2381;&#2340;&#2366;&#2325;&#2381;&#2359;&#2352; &#2325;&#2367;&#2319; &#2327;&#2319; &#2361;&#2376;&#2306; &#2340;&#2341;&#2366; &#2350;&#2369;&#2361;&#2352; &#2354;&#2327;&#2368; &#2361;&#2376;&#2404; &#2309;&#2344;&#2381;&#2351;&#2341;&#2366; &#2351;&#2361; &#2360;&#2361;&#2350;&#2340;&#2367; &#2346;&#2381;&#2352;&#2346;&#2340;&#2381;&#2352; &#2309;&#2350;&#2366;&#2344;&#2381;&#2351; &#2350;&#2366;&#2344;&#2366; &#2332;&#2366;&#2319;&#2327;&#2366;&#2404;</p>
        <div class="cup-sign-actions">
            <button type="button" id="cupSignCancel" class="cup-sign-btn cup-sign-cancel">Cancel</button>
            <button type="button" id="cupSignOk" class="cup-sign-btn cup-sign-ok">Upload &ndash; I Have Signed &amp; Stamped It</button>
        </div>
    </div>
</div>
<script type="text/javascript">
    (function () {
        var btnId = '<%= btnUpload.ClientID %>', fileId = '<%= fuPdf.ClientID %>';
        var pass = false, target = null;
        function $(id) { return document.getElementById(id); }
        function close() { $('cupSignOverlay').style.display = 'none'; target = null; }
        document.addEventListener('click', function (e) {
            if (pass) return;
            var el = e.target;
            while (el && el !== document && el.id !== btnId) el = el.parentNode;
            if (!el || el === document) return;
            var f = $(fileId);
            if (!f || !f.value) return; // no file chosen: normal server message is shown
            e.preventDefault();
            e.stopPropagation();
            target = el;
            $('cupSignOverlay').style.display = 'flex';
            $('cupSignCancel').focus();
        }, true);
        document.addEventListener('DOMContentLoaded', function () {
            $('cupSignCancel').onclick = close;
            $('cupSignOk').onclick = function () { var t = target; close(); if (t) { pass = true; t.click(); pass = false; } };
            $('cupSignOverlay').onclick = function (e) { if (e.target === this) close(); };
        });
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && $('cupSignOverlay').style.display === 'flex') close();
        });
    })();
</script>
