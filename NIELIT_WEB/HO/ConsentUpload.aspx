<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ConsentUpload.aspx.cs" Inherits="ConsentUpload" %>
<%@ Register Src="~/HO/ConsentUploadPanel.ascx" TagPrefix="uc" TagName="ConsentUploadPanel" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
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
    <p>
        <asp:HyperLink ID="hlPdf" runat="server" Font-Bold="true">Download the generated PDF again</asp:HyperLink>
        &nbsp;|&nbsp;
        <%-- NEW: back to the form; it opens prefilled with the last submitted data --%>
        <asp:HyperLink ID="hlEdit" runat="server" Font-Bold="true">Edit the form again</asp:HyperLink>
    </p>

    <uc:ConsentUploadPanel ID="ucConsentUpload" runat="server" />
</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
