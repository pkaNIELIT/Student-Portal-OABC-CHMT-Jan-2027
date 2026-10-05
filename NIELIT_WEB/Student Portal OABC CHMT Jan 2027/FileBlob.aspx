<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true"
    CodeFile="FileBlob.aspx.cs" Inherits="BLOB_Security_FileBlob" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Encrypted PDF BLOB Upload/Download
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <table cellpadding="6" cellspacing="0" width="100%">
        <tr>
            <td colspan="2">
                <asp:Label ID="lblMessage" runat="server" EnableTheming="false"></asp:Label>
            </td>
        </tr>
        <tr>
            <td style="width: 160px;">
                <asp:Label ID="lblFile" runat="server" AssociatedControlID="fuPdf" Text="Select PDF File"></asp:Label>
            </td>
            <td>
                <asp:FileUpload ID="fuPdf" runat="server" />
                <asp:Button ID="btnUpload" runat="server" Text="Upload File" OnClick="btnUpload_Click" />
            </td>
        </tr>
        <tr>
            <td>
                <asp:Label ID="lblFileId" runat="server" AssociatedControlID="txtFileId" Text="File ID"></asp:Label>
            </td>
            <td>
                <asp:TextBox ID="txtFileId" runat="server" Width="120px"></asp:TextBox>
                <asp:Button ID="btnDownload" runat="server" Text="Download" OnClick="btnDownload_Click" />
            </td>
        </tr>
    </table>
</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
