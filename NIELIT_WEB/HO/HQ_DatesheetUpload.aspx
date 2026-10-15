<%@ Page Language="C#" AutoEventWireup="true"
    CodeFile="HQ_DatesheetUpload.aspx.cs"
    Inherits="HQ_DatesheetUpload"
    MasterPageFile="~/MasterPages/MyInfo.master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
<style type="text/css">
    .dsu { padding: 12px; }
    .dsu .flt td { padding: 4px 10px 4px 0; }
    .dsu .msg { display: block; margin: 8px 0; font-weight: bold; }
    .dsu .info { display: block; margin: 8px 0; padding: 8px 10px; background: #eef4fb; border: 1px solid #b9cde4; }
    .dsu .grid { width: 100%; border-collapse: collapse; font-size: 12px; margin-top: 8px; }
    .dsu .grid th { background: #003366 none !important; color: #fff !important; padding: 8px 6px !important;
                    text-align: center !important; white-space: nowrap !important; border: 1px solid #1f4f82 !important; }
    .dsu .grid td { border: 1px solid #ccc !important; padding: 5px 8px !important; text-align: center; }
    .dsu .grid tr:nth-child(even) td { background: #f5f8fb !important; }
    .dsu .pg-bar { margin: 10px 0; text-align: center; }
    .dsu .pg-bar a.pg-btn, .dsu .pg-bar a.pg-btn:visited {
        display: inline-block; min-width: 26px; padding: 4px 9px; margin: 0 2px;
        border: 1px solid #003366; background: #fff; color: #003366 !important;
        font-size: 12px; font-weight: bold; text-decoration: none !important; text-align: center; }
    .dsu .pg-bar a.pg-btn:hover { background: #003366; color: #fff !important; }
    .dsu .pg-bar a.pg-cur { background: #003366 !important; color: #fff !important; }
    .dsu .pg-bar a.aspNetDisabled { opacity: .4; cursor: default; }
    .dsu .pg-info { margin-left: 14px; font-size: 12px; color: #333; }
    .dsu .on  { color: #1e6a24; font-weight: bold; }
    .dsu .off { color: #8f1d16; font-weight: bold; }
</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Upload Tentative Date Sheet &amp; Enable RC Venue Entry
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphContents" runat="Server">
<div class="dsu">
    <table class="flt">
        <tr>
            <td><b>Exam Month</b></td>
            <td>
                <asp:DropDownList ID="ddlExamMonth" runat="server" Width="140px">
                    <asp:ListItem Text="-- Select --" Value="0" />
                    <asp:ListItem Text="January" Value="1" />
                    <asp:ListItem Text="July" Value="7" />
                </asp:DropDownList>
            </td>
            <td><b>Exam Year</b></td>
            <td><asp:DropDownList ID="ddlExamYear" runat="server" Width="100px" /></td>
            <td><asp:Button ID="btnShow" runat="server" Text="Show" OnClick="btnShow_Click" CausesValidation="false" /></td>
        </tr>
        <tr>
            <td><b>Excel file (.xlsx)</b></td>
            <td colspan="3"><asp:FileUpload ID="fuExcel" runat="server" /></td>
            <td><asp:Button ID="btnUpload" runat="server" Text="Upload" OnClick="btnUpload_Click" CausesValidation="false" /></td>
        </tr>
    </table>

    <asp:Label ID="lblFormat" runat="server" CssClass="info"
        Text="Excel columns (row 1 = headers, exactly these names): Course_Category_ID, Course_ID, Module_ID, Exam_Sessiion_ID, Exam_From_Date, Exam_To_Date (Exam_To_Date may be blank). Exam month / year are taken from the dropdowns above." />

    <asp:Label ID="lblMsg" runat="server" CssClass="msg" Visible="false" />

    <asp:Panel ID="pnlStatus" runat="server" Visible="false" CssClass="info">
        <asp:Label ID="lblStatus" runat="server" />
        &nbsp;&nbsp;
        <asp:Button ID="btnToggle" runat="server" OnClick="btnToggle_Click" CausesValidation="false" />
    </asp:Panel>

    <asp:GridView ID="gvRows" runat="server" AutoGenerateColumns="false" CssClass="grid" UseAccessibleHeader="true" AllowPaging="false">
        <Columns>
            <asp:BoundField DataField="SNo" HeaderText="Sr. No." />
            <asp:BoundField DataField="Course_ID" HeaderText="Course ID" />
            <asp:BoundField DataField="Module_ID" HeaderText="Module ID" />
            <asp:BoundField DataField="Exam_Sessiion_ID" HeaderText="Session ID" />
            <asp:BoundField DataField="Exam_From_Date" HeaderText="Exam From" DataFormatString="{0:dd-MMM-yyyy}" />
            <asp:BoundField DataField="Exam_To_Date" HeaderText="Exam To" DataFormatString="{0:dd-MMM-yyyy}" />
            <asp:BoundField DataField="Is_Enabled" HeaderText="Enabled" />
        </Columns>
    </asp:GridView>

    <%-- Custom paging bar --%>
    <asp:Panel ID="pnlPager" runat="server" CssClass="pg-bar" Visible="false">
        <asp:LinkButton ID="lnkFirst" runat="server" CssClass="pg-btn" CommandArgument="first" OnClick="Pager_Click" CausesValidation="false">&laquo; First</asp:LinkButton>
        <asp:LinkButton ID="lnkPrev"  runat="server" CssClass="pg-btn" CommandArgument="prev"  OnClick="Pager_Click" CausesValidation="false">&lsaquo; Prev</asp:LinkButton>
        <asp:Repeater ID="rptPages" runat="server" OnItemCommand="rptPages_ItemCommand">
            <ItemTemplate>
                <asp:LinkButton ID="lnkPage" runat="server" CausesValidation="false"
                    CssClass='<%# (bool)Eval("IsCurrent") ? "pg-btn pg-cur" : "pg-btn" %>'
                    CommandName="page" CommandArgument='<%# Eval("Index") %>'
                    Text='<%# Eval("Text") %>' />
            </ItemTemplate>
        </asp:Repeater>
        <asp:LinkButton ID="lnkNext" runat="server" CssClass="pg-btn" CommandArgument="next" OnClick="Pager_Click" CausesValidation="false">Next &rsaquo;</asp:LinkButton>
        <asp:LinkButton ID="lnkLast" runat="server" CssClass="pg-btn" CommandArgument="last" OnClick="Pager_Click" CausesValidation="false">Last &raquo;</asp:LinkButton>
        <span class="pg-info"><asp:Label ID="lblPageInfo" runat="server" /></span>
    </asp:Panel>
</div>
</asp:Content>
