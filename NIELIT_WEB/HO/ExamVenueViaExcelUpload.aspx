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
        Select the Excel workbook supplied to upload data into the <b>Exam_Venues</b> table. The workbook must contain only one sheet, named <b>Sheet1</b>.
        To get the template, click the <b>Download Excel Sheet</b> button. The downloaded file has two sheets: <b>Format</b> and <b>Map</b>.
        Enter the data in the same column order as the <b>Format</b> sheet. The <b>Map</b> sheet lists each heading of the Format sheet (<b>Name in Format</b>) against the <b>Exam_Venues</b> column it is saved to (<b>Actual Column Name</b>).
        Data must begin from row 2 of <b>Sheet1</b>; row 1 is kept for headings. The uploaded data is validated and saved to <b>Exam_Venues</b>.
        If a row fails validation, that row is not saved and is listed below with its Excel row number and column name.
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
                <asp:Button ID="btnDownloadFormat" runat="server" Text="Download Excel Sheet" OnClick="btnDownloadFormat_Click" />
            </td>
        </tr>
    </table>

    <div class="venue-upload-errors">
        <asp:GridView ID="gvErrors" runat="server" AutoGenerateColumns="false" Width="100%" Visible="false" EmptyDataText="No validation errors.">
            <Columns>
                <asp:BoundField DataField="RowNumber" HeaderText="Excel Row No." />
                <asp:BoundField DataField="ColumnName" HeaderText="Column Name" />
                <asp:BoundField DataField="Message" HeaderText="Validation Error" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
