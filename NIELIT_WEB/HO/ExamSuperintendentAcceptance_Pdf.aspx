z`<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ExamSuperintendentAcceptance_Pdf.aspx.cs" Inherits="ExamSuperintendentAcceptance_Pdf" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        .list-table { width: 100%; border-collapse: collapse; margin-top: 15px; }
        .list-table th { background-color: #003366; color: #fff; padding: 8px; text-align: left; }
        .list-table td { border: 1px solid #ccc; padding: 8px; }
        .list-table tr:nth-child(even) { background-color: #f7f7f7; }
        .btn-action {
            padding: 5px 14px; margin-right: 6px; border: none; border-radius: 3px;
            font-weight: bold; cursor: pointer; text-decoration: none; display: inline-block;
        }
        .btn-view { background-color: #0b5ed7; color: #fff; }
        .btn-download { background-color: #198754; color: #fff; }
        .btn-new { background-color: #003366; color: #fff; padding: 8px 20px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Annexure 13 &mdash; Submitted Acceptance Forms
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <asp:Panel ID="pnlList" runat="server">
        <h2 style="text-align: center;">Annexure 13 &ndash; Submitted Acceptance Forms</h2>
        <div style="margin-bottom: 15px; text-align: right;">
            <asp:HyperLink ID="hlNew" runat="server"
                NavigateUrl="~/HO/ExamSuperintendentAcceptance.aspx"
                CssClass="btn-action btn-new">+ New Submission</asp:HyperLink>
        </div>
        <asp:GridView ID="gvList" runat="server" AutoGenerateColumns="false" CssClass="list-table"
            EmptyDataText="No submissions found." OnRowCommand="gvList_RowCommand">
            <Columns>
                <asp:BoundField DataField="acceptance_id" HeaderText="ID" />
                <asp:BoundField DataField="city_name_centre_code" HeaderText="City / Centre Code" />
                <asp:BoundField DataField="es_name" HeaderText="ES Name" />
                <asp:BoundField DataField="es_designation" HeaderText="Designation" />
                <asp:BoundField DataField="created_by" HeaderText="Created By" />
                <asp:BoundField DataField="created_date" HeaderText="Submitted On"
                    DataFormatString="{0:dd-MMM-yyyy hh:mm tt}" />
                <asp:TemplateField HeaderText="Actions">
                    <ItemTemplate>
                        <asp:LinkButton ID="lnkView" runat="server" CssClass="btn-action btn-view" Text="View"
                            CommandName="ViewPdf" CommandArgument='<%# Eval("acceptance_id") %>'
                            CausesValidation="false" />
                        <asp:LinkButton ID="lnkDownload" runat="server" CssClass="btn-action btn-download" Text="Download"
                            CommandName="DownloadPdf" CommandArgument='<%# Eval("acceptance_id") %>'
                            CausesValidation="false" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>