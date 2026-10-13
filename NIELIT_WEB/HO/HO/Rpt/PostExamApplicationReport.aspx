<%@ Page Language="C#" AutoEventWireup="true" MasterPageFile="~/MasterPages/Report.master" debug ="false"
    CodeFile="PostExamApplicationReport.aspx.cs"
    Inherits="HO_Rpt_PostExamApplicationReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <script language="javascript" type="text/javascript">
        function printwindow() {
            window.print();
            return false;
        }
    </script>
    <style type="text/css">
        /* GridView header */
        #gvReport th {
            background-color: #2c3e50;
            color: #ffffff;
            padding: 7px 6px;
            text-align: center;
            white-space: normal;
            word-wrap: break-word;
            font-size: 12px;
            line-height: 1.3;
        }
        /* GridView data cells */
        #gvReport td {
            font-size: 12px;
            padding: 6px 5px;
            vertical-align: middle;
        }
        /* Alternating row */
        #gvReport tr.gridaltrow td {
            background-color: #f5f9ff;
        }
        /* Overflow container for horizontal scroll on small screens */
        #divReportContainer {
            overflow-x: auto;
            width: 100%;
        }
        /* Force candidate name column left-align */
        #gvReport th.col-candidate,
        #gvReport td.col-candidate {
            text-align: left !important;
        }
        /* Override ddlNormal width from control.css for this page only */
        .ddlNormal {
            width: 200px !important;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="cpReportHeader" runat="Server">
    Post-Exam Application Report (Re-Totaling / Disclosure)
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cpButtons" runat="server">
    <asp:ImageButton OnClientClick="return printwindow();" ClientIDMode="Static"
        AlternateText="Print" ToolTip="Print"
        ID="imPrint" ImageUrl="~/images/print.gif" runat="server" />&nbsp;
    <asp:ImageButton ClientIDMode="Static" AlternateText="Export to Excel"
        ToolTip="Export to Excel"
        ID="imgXL" ImageUrl="~/images/Export_Exl.jpg" runat="server"
        OnClick="imgXL_Click" Visible="true" height="25%" width="11%" />&nbsp;
    <asp:ImageButton ClientIDMode="Static" AlternateText="Export to Word"
        ToolTip="Export to Word"
        ID="imgDOC" ImageUrl="~/images/ExportWord.jpg" runat="server"
        OnClick="imgDOC_Click" Visible="true" height="45%" width="21%" />
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cpSubHeader" runat="Server">
    <asp:Label ID="lblSubHeader" runat="server" style="display:block; margin-bottom:6px;"></asp:Label>
    <div>
        <span style="font-weight:bold; font-size:13px; color:#2c3e50;
                     background-color:#f0f4f8; padding:4px 12px; border:1px solid #dce3ea;
                     border-radius:3px; display:inline-block;">
            Total Candidate Count :&nbsp;
            <asp:Label ID="lblTotalCandidateCount" runat="server"
                style="font-size:14px; color:#c0392b; font-weight:bold;">0</asp:Label>
        </span>
        <span style="margin-left:12px; font-weight:bold; font-size:13px; color:#2c3e50;
                     background-color:#f0f9f4; padding:4px 12px; border:1px solid #dce3ea;
                     border-radius:3px; display:inline-block;">
            Total Candidate Module Count :&nbsp;
            <asp:Label ID="lblTotalModuleCount" runat="server"
                style="font-size:14px; color:#27ae60; font-weight:bold;">0</asp:Label>
        </span>
    </div>
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cpReportDate" runat="Server">
    Report Date: <%= DateTime.Now.ToString("dd-MMM-yyyy") %>  <br />
    Report Time: <%= DateTime.Now.ToString("hh:mm tt") %>
</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cpReportData" runat="Server">
    <div id="divReportContainer" runat="server">

        <asp:Label ID="lblError" runat="server" CssClass="error"
            Visible="false" Width="99%" EnableTheming="false"
            style="display:block; margin-bottom:8px;" />



        <asp:GridView ID="gvReport" runat="server"
            AutoGenerateColumns="false"
            CssClass="table table-bordered table-striped"
            ClientIDMode="Static"
            GridLines="Both"
            AllowPaging="true"
            PageSize="20"
            OnPageIndexChanging="gvReport_PageIndexChanging"
            EmptyDataText="No records found for the selected criteria."
            Width="100%">
            <HeaderStyle BackColor="#2c3e50" ForeColor="White" Font-Bold="true" />
            <RowStyle Font-Size="12px" />
            <AlternatingRowStyle BackColor="#f5f9ff" />
            <PagerSettings Mode="NumericFirstLast" PageButtonCount="10" />
            <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
            <Columns>
                <asp:BoundField DataField="SNo"
                    HeaderText="S.No."
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="4%"
                    ItemStyle-HorizontalAlign="Center"  ItemStyle-Width="4%" />
              
                <asp:BoundField DataField="RegistrationNo"
                    HeaderText="Registration No."
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="11%"
                    ItemStyle-HorizontalAlign="Center"    ItemStyle-Width="11%" />
                <asp:BoundField DataField="ApplicationNo"
                     HeaderText="Application Number"
                     ItemStyle-Wrap="false"
                     HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="8%"
                     ItemStyle-HorizontalAlign="Center"  ItemStyle-Width="8%" />
                <asp:BoundField DataField="CandidateName"
                    HeaderText="Candidate Name"
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="18%"
                    ItemStyle-HorizontalAlign="Center"    ItemStyle-Width="18%"
                    ItemStyle-CssClass="col-candidate" />
                <asp:BoundField DataField="RollNumber"
                    HeaderText="Roll No."
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="9%"
                    ItemStyle-HorizontalAlign="Center"  ItemStyle-Width="9%" />
                <asp:BoundField DataField="PaperCodes"
                    HeaderText="Module Name"
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="20%"
                    ItemStyle-HorizontalAlign="Center"    ItemStyle-Width="20%" />
                  <asp:BoundField DataField="AppliedOn"
                    HeaderText="Applied On"
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="9%"
                    ItemStyle-HorizontalAlign="Center"  ItemStyle-Width="9%" />
                              
                <asp:BoundField DataField="PaymentAmount"
                    HeaderText="Payment Amount"
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="8%"
                    ItemStyle-HorizontalAlign="center"   ItemStyle-Width="8%" />
                <asp:BoundField DataField="PaymentDate"
                    HeaderText="Payment Date"
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="8%"
                    ItemStyle-HorizontalAlign="center"   ItemStyle-Width="8%" />
                <asp:BoundField DataField="PaymentStatus"
                    HeaderText="Payment Status"
                    ItemStyle-Wrap="false"
                    HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="9%"
                    ItemStyle-HorizontalAlign="Center"  ItemStyle-Width="9%" />
            </Columns>
        </asp:GridView>

    </div>
</asp:Content>
