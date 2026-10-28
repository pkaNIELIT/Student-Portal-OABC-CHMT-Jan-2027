<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ConsentUpload.aspx.cs" Inherits="ConsentUpload" %>
<%@ Register Src="~/HO/ConsentUploadPanel.ascx" TagPrefix="uc" TagName="ConsentUploadPanel" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <%-- MOBILE: delete this line if the master page already has a viewport tag --%>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <style type="text/css">
        /* ===== MOBILE LAYOUT FIX FOR THE MASTER PAGE (added) =====
           The master page is NOT changed. It uses fixed-width tables (1000px / 758px / 225px), so they are
           found here by their width attributes and made fluid below 1010px. Desktop is not touched. */
        @media (max-width: 1010px) {
            table[width="1000px;"], table[width="1000px"] { width: 100% !important; max-width: 100% !important; }
            table[width="1000px"], table[width="1000px"] > tbody, table[width="1000px"] > tbody > tr {
                display: block; width: 100% !important;
            }
            td[width="5px"], td[width="7px"], td[width="5"] { display: none !important; }
            td[width="758px"] { display: block; width: 100% !important; box-sizing: border-box; padding: 0 10px; }
            td[bgcolor="#c7dded"] { display: block; width: 100% !important; min-height: 0 !important; box-sizing: border-box; padding: 0 10px; }
        }
        .cu-tip { font-size: 13px; color: #55606b; }
        @media (max-width: 768px) {
            h3 { font-size: 1.15rem; }
            .cu-sep { display: none; }
            .cu-links a { display: block; text-align: center; padding: 12px; margin-bottom: 8px;
                          background: #003366; color: #fff !important; border-radius: 4px; text-decoration: none; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Upload Signed Consent Form
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <asp:HiddenField ID="hdnVenueId" runat="server" />

    <h3 style="color:#1e7e34;">Form submitted successfully</h3>
    <p>
        Reference ID: <strong><asp:Label ID="lblRef" runat="server" /></strong>
    </p>
    <%-- starts the download of the generated PDF (same download page the form used before) --%>
    <asp:Literal ID="litAutoDownload" runat="server" EnableViewState="false" />
    <p>
        1. Print the downloaded PDF, sign / stamp it and scan it.<br />
        2. Upload the signed PDF below. If you cannot do it now, open your link again later, verify the OTP and upload it from the top of the form.
    </p>
    <%-- NEW: shown when the form was submitted without any change (the same saved data was used for the PDF) --%>
    <asp:Label ID="lblInfo" runat="server" Font-Bold="true" ForeColor="#1e7e34" EnableViewState="false" />
    <p class="cu-tip">
        Using a phone? Scan the signed form with a scanner app (for example Adobe Scan or the scan option in Google Drive),
        save it as a PDF and upload it here. If the PDF did not download automatically, tap &quot;Download the generated PDF again&quot;.
    </p>
    <p class="cu-links">
        <asp:HyperLink ID="hlPdf" runat="server" Font-Bold="true">Download the generated PDF again</asp:HyperLink>
        <span class="cu-sep">&nbsp;|&nbsp;</span>
        <%-- NEW: back to the form; it opens prefilled with the last submitted data --%>
        <asp:HyperLink ID="hlEdit" runat="server" Font-Bold="true">Edit the form again</asp:HyperLink>
    </p>

    <uc:ConsentUploadPanel ID="ucConsentUpload" runat="server" />
</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
