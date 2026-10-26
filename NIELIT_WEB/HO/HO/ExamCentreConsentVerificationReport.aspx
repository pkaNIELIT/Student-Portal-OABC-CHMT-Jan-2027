<%@ Page Language="C#" AutoEventWireup="true"
    CodeFile="ExamCentreConsentVerificationReport.aspx.cs"
    Inherits="ExamCentreConsentVerificationReport"
    MasterPageFile="~/MasterPages/MyInfo.master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
<style type="text/css">
    .rpt-wrap { padding: 12px; overflow-x: auto; }
    .rpt-filter td { padding: 4px 10px 4px 0; }
    .rpt-grid { width: 100%; border-collapse: collapse; font-size: 12px; }
    .rpt-grid th {
        background: #003366 none !important;   /* removes master-page gradient */
        color: #fff !important;
        padding: 8px 6px !important;
        margin: 0 !important;
        height: auto !important;
        line-height: 1.3 !important;
        font-weight: bold !important;
        font-size: 12px !important;
        text-align: center !important;
        vertical-align: middle !important;
        white-space: nowrap !important;
        border: 1px solid #1f4f82 !important;
    }
    .rpt-grid th a { color: #fff !important; text-decoration: none; }
    .rpt-grid td {
        border: 1px solid #ccc !important; padding: 6px 5px !important;
        white-space: nowrap !important; vertical-align: middle !important;
    }
    .rpt-grid tr:nth-child(even) td { background: #f5f8fb !important; }

    /* Paging bar */
    .pg-bar { margin: 10px 0; text-align: center; }
    .pg-bar a.pg-btn, .pg-bar a.pg-btn:visited {
        display: inline-block; min-width: 26px; padding: 4px 9px; margin: 0 2px;
        border: 1px solid #003366; background: #fff; color: #003366 !important;
        font-size: 12px; font-weight: bold; text-decoration: none !important; text-align: center;
    }
    .pg-bar a.pg-btn:hover { background: #003366; color: #fff !important; }
    .pg-bar a.pg-cur { background: #003366 !important; color: #fff !important; }
    .pg-bar a.aspNetDisabled { opacity: .4; cursor: default; }
    .pg-info { margin-left: 14px; font-size: 12px; color: #333; }
    .msg { margin: 8px 0; font-weight: bold; }
</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Consent OTP &amp; Verification Report
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphContents" runat="Server">
<div class="rpt-wrap">

    <table class="rpt-filter">
        <tr>
            <td><b>Exam Month</b></td>
            <td>
                <asp:DropDownList ID="ddlExamMonth" runat="server" Width="140px">
                    <asp:ListItem Text="-- Select --" Value="0" />
                    <asp:ListItem Text="January" Value="1" />
                    <asp:ListItem Text="February" Value="2" />
                    <asp:ListItem Text="March" Value="3" />
                    <asp:ListItem Text="April" Value="4" />
                    <asp:ListItem Text="May" Value="5" />
                    <asp:ListItem Text="June" Value="6" />
                    <asp:ListItem Text="July" Value="7" />
                    <asp:ListItem Text="August" Value="8" />
                    <asp:ListItem Text="September" Value="9" />
                    <asp:ListItem Text="October" Value="10" />
                    <asp:ListItem Text="November" Value="11" />
                    <asp:ListItem Text="December" Value="12" />
                </asp:DropDownList>
            </td>
            <td><b>Exam Year</b></td>
            <td>
                <asp:DropDownList ID="ddlExamYear" runat="server" Width="100px" />
            </td>
            <td>
                <asp:Button ID="btnShow" runat="server" Text="Show Report" OnClick="btnShow_Click" />
            </td>
            <td>
                <asp:Button ID="btnPdf" runat="server" Text="Download PDF"
                    OnClick="btnPdf_Click" />
            </td>
        </tr>
    </table>

    <asp:Label ID="lblMsg" runat="server" CssClass="msg" Visible="false" />

    <asp:GridView ID="gvReport" runat="server"
        AutoGenerateColumns="false"
        CssClass="rpt-grid"
        Width="100%"
        UseAccessibleHeader="true"
        EnableViewState="true"
        OnRowCreated="gvReport_RowCreated"
        EmptyDataText="No records found for selected month / year.">
        <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="false" />
        <Columns>
            <asp:BoundField DataField="SNo" HeaderText="S.No"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="Venue_Code" HeaderText="Venue Code"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="OTP_ES" HeaderText="OTP (ES)"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="OTP_RC" HeaderText="OTP (RC)"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="OTP_Generated_On" HeaderText="OTP Generated On"
                DataFormatString="{0:dd-MMM-yyyy HH:mm}"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="Email_Verified_By" HeaderText="Email Verified By"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="SMS_Verified_By" HeaderText="SMS Verified By"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="ES_Name" HeaderText="ES Name" />
            <asp:BoundField DataField="ES_Email" HeaderText="ES Email" />
            <asp:BoundField DataField="ES_Mobile" HeaderText="ES Mobile"
                ItemStyle-HorizontalAlign="Center" />
            <asp:BoundField DataField="RC_Name" HeaderText="RC Name" />
            <asp:BoundField DataField="RC_Email" HeaderText="RC Email" />
            <asp:BoundField DataField="RC_Mobile" HeaderText="RC Mobile"
                ItemStyle-HorizontalAlign="Center" />
        </Columns>
    </asp:GridView>

    <%-- Custom paging bar (independent of master-page grid CSS) --%>
    <asp:Panel ID="pnlPager" runat="server" CssClass="pg-bar" Visible="false">
        <asp:LinkButton ID="lnkFirst" runat="server" CssClass="pg-btn" CommandArgument="first" OnClick="Pager_Click">&laquo; First</asp:LinkButton>
        <asp:LinkButton ID="lnkPrev"  runat="server" CssClass="pg-btn" CommandArgument="prev"  OnClick="Pager_Click">&lsaquo; Prev</asp:LinkButton>
        <asp:Repeater ID="rptPages" runat="server" OnItemCommand="rptPages_ItemCommand">
            <ItemTemplate>
                <asp:LinkButton ID="lnkPage" runat="server"
                    CssClass='<%# (bool)Eval("IsCurrent") ? "pg-btn pg-cur" : "pg-btn" %>'
                    CommandName="page" CommandArgument='<%# Eval("Index") %>'
                    Text='<%# Eval("Text") %>' />
            </ItemTemplate>
        </asp:Repeater>
        <asp:LinkButton ID="lnkNext" runat="server" CssClass="pg-btn" CommandArgument="next" OnClick="Pager_Click">Next &rsaquo;</asp:LinkButton>
        <asp:LinkButton ID="lnkLast" runat="server" CssClass="pg-btn" CommandArgument="last" OnClick="Pager_Click">Last &raquo;</asp:LinkButton>
        <span class="pg-info"><asp:Label ID="lblPageInfo" runat="server" /></span>
    </asp:Panel>
</div>

</asp:Content>