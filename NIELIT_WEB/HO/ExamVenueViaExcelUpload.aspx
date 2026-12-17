<%@ Page Title="Exam Venue Via Excel Upload" Language="C#" MasterPageFile="~/MasterPages/Main.master"
    AutoEventWireup="true" CodeFile="ExamVenueViaExcelUpload.aspx.cs" Inherits="HO_ExamVenueViaExcelUpload" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .venue-upload-panel { width: 100%; margin-top: 8px; }
        .venue-upload-panel td { padding: 6px; }
        .venue-upload-help { padding: 10px; background: #f5f5f5; border: 1px solid #ddd; }
        .venue-upload-errors { margin-top: 12px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="server">
    Exam Venue Excel Upload
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="server">
    <div class="venue-upload-help">
        Select the Excel workbook supplied for venue upload. It must contain the <b>Format</b> and <b>Map</b> sheets.
        The <b>Map</b> sheet defines which Excel column maps to each database column. Data must begin from row 2 of the <b>Format</b> sheet.
        The uploaded data is validated and saved to <b>Exam_Venues</b> through a stored procedure. If any row fails validation, no records are saved.
    </div>

    <asp:Label ID="lblMessage" runat="server" Width="100%" CssClass="error" Visible="false"></asp:Label>

    <table class="sample2 venue-upload-panel" border="0" cellpadding="2" cellspacing="0">
        <tr>
            <td style="width: 180px;">
                <asp:Label ID="lblFile" runat="server" Text="Excel file (.xlsx)" SkinID="CaptionLabel"></asp:Label>
            </td>
            <td>
                <asp:FileUpload ID="fuExamVenues" runat="server" Width="500px" />
                <asp:Button ID="btnUpload" runat="server" Text="Validate and Upload" OnClick="btnUpload_Click" />
                <asp:Button ID="btnDownloadFormat" runat="server" Text="Download Excel Format" OnClick="btnDownloadFormat_Click" />
            </td>
        </tr>
    </table>

    <div class="venue-upload-errors">
        <asp:GridView ID="gvErrors" runat="server" AutoGenerateColumns="false" Width="100%" Visible="false">
            <Columns>
                <asp:BoundField DataField="RowNumber" HeaderText="Excel Row" />
                <asp:BoundField DataField="Message" HeaderText="Validation Error" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
