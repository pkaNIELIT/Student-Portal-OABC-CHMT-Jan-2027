<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ExamSuperintendentAcceptance_Pdf.aspx.cs" Inherits="ExamSuperintendentAcceptance_Pdf" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <meta name="viewport" content="width=device-width, initial-scale=1" />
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

        /* =====================================================================
           MOBILE / SMALL SCREEN LAYOUT (phones & small tablets)
           Desktop (wider than 768px) keeps the normal table exactly as before.
           Each row becomes a card: "Label : value" lines + the two buttons.
           ===================================================================== */
        @media screen and (max-width: 768px) {
            h2 { font-size: 18px; }
            .new-wrap { text-align: center !important; }
            .btn-new { display: block; text-align: center; padding: 12px; }

            .list-table, .list-table tbody, .list-table tr, .list-table td { display: block; width: 100% !important; box-sizing: border-box; }
            .list-table { border: 0 !important; }
            .list-table th { display: none; }                 /* header row is replaced by labels inside each card */
            .list-table tr { border: 1px solid #ccc; border-radius: 4px; margin-bottom: 12px; background: #fff; }
            .list-table tr:nth-child(even) { background-color: #f7f7f7; }
            .list-table td { border: none; border-bottom: 1px solid #eee; padding: 8px 10px; word-wrap: break-word; overflow-wrap: break-word; }
            .list-table td:last-child { border-bottom: none; }

            .list-table td.c-id, .list-table td.c-city, .list-table td.c-name,
            .list-table td.c-desig, .list-table td.c-by, .list-table td.c-date { display: flex; }
            .list-table td.c-id::before, .list-table td.c-city::before, .list-table td.c-name::before,
            .list-table td.c-desig::before, .list-table td.c-by::before, .list-table td.c-date::before {
                flex: 0 0 40%; font-weight: bold; color: #003366; padding-right: 8px;
            }
            .list-table td.c-id::before    { content: "ID"; }
            .list-table td.c-city::before  { content: "City / Centre Code"; }
            .list-table td.c-name::before  { content: "ES Name"; }
            .list-table td.c-desig::before { content: "Designation"; }
            .list-table td.c-by::before    { content: "Created By"; }
            .list-table td.c-date::before  { content: "Submitted On"; }

            .list-table td.c-actions { display: flex; gap: 8px; }
            .list-table td.c-actions .btn-action { flex: 1 1 0; text-align: center; margin-right: 0; padding: 10px 6px; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Annexure 13 &mdash; Submitted Acceptance Forms / अनुलग्नक 13 &mdash; जमा किए गए स्वीकृति प्रपत्र
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <%-- The list screen is not displayed any more (Visible="false" = nothing is rendered to the browser).
         The grid control is kept ONLY so the existing code-behind (BindGrid / gvList_RowCommand) still compiles.
         The PDF view / download (?id=..&mode=view|download) is not affected. --%>
    <asp:Panel ID="pnlList" runat="server" Visible="false">
        <asp:GridView ID="gvList" runat="server" AutoGenerateColumns="false" OnRowCommand="gvList_RowCommand">
            <Columns>
                <asp:BoundField DataField="acceptance_id" />
                <asp:TemplateField>
                    <ItemTemplate>
                        <asp:LinkButton ID="lnkView" runat="server" CommandName="ViewPdf"
                            CommandArgument='<%# Eval("acceptance_id") %>' CausesValidation="false" />
                        <asp:LinkButton ID="lnkDownload" runat="server" CommandName="DownloadPdf"
                            CommandArgument='<%# Eval("acceptance_id") %>' CausesValidation="false" />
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