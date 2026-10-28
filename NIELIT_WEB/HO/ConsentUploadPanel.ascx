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
    /* MOBILE (added) */
    @media (max-width: 768px) {
        .cup-box { padding: 12px; }
        .cup-actions input[type="file"] { display: block; width: 100%; max-width: 100%; margin-bottom: 10px; font-size: 16px; }
        .cup-actions .cup-btn { display: block; width: 100%; margin: 0 0 8px 0; padding: 12px; font-size: 15px; }
    }
</style>
<div class="cup-box">
    <div class="cup-title">Signed Consent Form (PDF)</div>

    <asp:Panel ID="pnlMain" runat="server">
        <asp:Label ID="lblStatus" runat="server" />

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
