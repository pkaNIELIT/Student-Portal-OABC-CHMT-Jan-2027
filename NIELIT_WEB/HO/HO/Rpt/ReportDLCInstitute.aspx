<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true" CodeFile="ReportDLCInstitute.aspx.cs" Inherits="HO_Rpt_ReportDLCInstitute" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%@ Register Src="../../UserControl/SearchBar.ascx" TagName="SearchBar" TagPrefix="uc1" %>
<%@ Register Src="../../UserControl/ToggleView.ascx" TagName="ToggleView" TagPrefix="uc2" %>
<%@ Register Src="../../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
<%@ Register Src="../../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc4" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        .table-container {
            overflow-x: auto;
            width: 800px;
            max-width: 100%;
            height: auto;
        }

            .table-container th {
                font-family: Arial, sans-serif;
                font-size: 13px;               
                background: linear-gradient(to bottom, #E0F0FC, #6b849a);
            }

            .table-container tr {
                font-family: Arial, sans-serif;
                font-size: 13px;
            }

            .table-container td, .table-container th {
                white-space: nowrap;
                padding: 5px;
            }


                .table-container td a,
                .table-container th a {                   
                    color: black !important;
                    font-weight: inherit;
                }

        .my-grid tr:nth-child(even) {
            background-color: #E6F0F0;
        }

        .my-grid tr:nth-child(odd) {
            background-color: #c9d7e2;
            transition: background-color 0.2s ease;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    <tr></tr>
   
                                <uc1:searchbar ID="ucSearchBar" OnLnkBtnResetSearch="SearchBar_Reset" SearchTextToolTip="Search by CCC No"
OnLnkBtnGO="SearchBar_ApplySearch" runat="server" AutoCompleteFirstRowSelected="True"
AutoCompleteMinimumPrefixLength="1" AutoCompleteServiceMethod="GetSearchText"
AutoCompleteCompletionSetCount="10" />
    <br />
    <asp:Label ID="lblHeading" runat="server" Text="DLC Institute Data"></asp:Label>
     <asp:Label ID="lblerrormsg" runat="server"></asp:Label>
    &nbsp
    <asp:Button ID="btnexport" runat="server" Text="Export to Excel" Visible="false" OnClick="btnexport_Click" />
    <asp:Button ID="btnshowdata" runat="server" Text="Show Data" OnClick="btnshowdata_Click" />
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <div id="divGrid" runat="server" class="table-container">
        <asp:UpdatePanel EnableViewState="true" ID="uPnlGrid" UpdateMode="Conditional" runat="server">
            <ContentTemplate>
               
                <asp:GridView ID="grdemployee" runat="server" CssClass="my-grid" DataKeyNames="CCC_No"
                    AutoGenerateColumns="False" EnableTheming="false" Width="100%">
                    <Columns>
                        <asp:BoundField HeaderStyle-Width="4%" DataField="S.No" HeaderText="S.No">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="CCC_No" HeaderText="CCC_No">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="Institute name" HeaderText="Institute Name">
                            <HeaderStyle Width="10%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="Address" HeaderText="Address">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="City" HeaderText="City">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="25%" DataField="State" HeaderText="State">
                            <HeaderStyle Width="25%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="PIN" HeaderText="PIN">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="Contact Person" HeaderText="Contact Person">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="60%" DataField="Phone/Email Id" HeaderText="Phone/Email Id">
                            <HeaderStyle Width="60%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="Status" HeaderText="Status">
                            <HeaderStyle Width="10%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="Date_of_Withdrawal" HeaderText="Date_of_Withdrawal">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="Valid_ACC" HeaderText="Valid_ACC">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="70%" DataField="Remarks" HeaderText="Remarks">
                            <HeaderStyle Width="70%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="Letter Issue Date" HeaderText="Letter Issue Date">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="ACCREDITED INSTITUTE" HeaderText="ACCREDITED INSTITUTE">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="Fielding" HeaderText="Fielding">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="Mobile_No" HeaderText="Mobile_No">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="Fresh APPROVAL" HeaderText="Fresh APPROVAL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="FreshValidUpto" HeaderText="FreshValidUpto">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="Ren_Cont_Start" HeaderText="Ren_Cont_Start">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="Ren_Cont_valid_upto" HeaderText="Ren_Cont_valid_upto">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                    </Columns>
                    <PagerSettings Visible="False" />
                </asp:GridView>
            </ContentTemplate>
        </asp:UpdatePanel>
    </div>
    <div id="divNavigation" runat="server">
        <asp:UpdatePanel RenderMode="Inline" ID="uPnlNavigation" UpdateMode="Conditional"
            runat="server">
            <ContentTemplate>
                <uc3:PagingBar ID="PagingBar1" runat="server" OnPageIndexChanged="PageIndexChanged" />
            </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>

