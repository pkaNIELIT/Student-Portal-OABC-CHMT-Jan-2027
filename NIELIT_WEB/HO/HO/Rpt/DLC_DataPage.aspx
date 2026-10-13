<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true"
    CodeFile="DLC_DataPage.aspx.cs" Inherits="DLC_DataPage" Debug="false" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%--<%@ Register Src="../../UserControl/SearchBar.ascx" TagName="SearchBar" TagPrefix="uc1" %>--%>
<%@ Register Src="../../UserControl/ToggleView.ascx" TagName="ToggleView" TagPrefix="uc2" %>
<%@ Register Src="../../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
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
                font-size: 12px;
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

    <asp:Label ID="lblHeading" runat="server" Text="DLC Report Data" Font-Bold="True"></asp:Label>

</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>
                
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <asp:Label Width="100%" EnableTheming="false" CssClass="error" ID="lblError" Visible="false"
        runat="server"></asp:Label>

    <table>
        <tr>
            <td id="tdcccno" runat="server">ENTER CCC_NO.<asp:TextBox ID="txtccc_no" runat="server"></asp:TextBox></td>
            <td>
                <asp:Button ID="btnsearch" runat="server" Text="Search" OnClick="btnsearch_Click" />
                <asp:Button ID="btnexport" runat="server" Text="Export to Excel" Visible="false" OnClick="btnexport_Click" />
            </td>
        </tr>

    </table>



    <div id="divGrid" runat="server" class="table-container">

        <asp:UpdatePanel EnableViewState="true" ID="uPnlGrid" UpdateMode="Conditional" runat="server">
            <ContentTemplate>


                <asp:GridView ID="grddlcdata" runat="server" CssClass="my-grid" DataKeyNames="CCC_No"
                    AutoGenerateColumns="False" EnableTheming="false" Width="100%">
                    <Columns>
                        <asp:BoundField HeaderStyle-Width="4%" DataField="S.No" HeaderText="S.No">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="CCC_No" HeaderText="CCC_NO">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="INST_NAME" HeaderText="INST_NAME">
                            <HeaderStyle Width="10%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="CONTACT PERSON" HeaderText="CONTACT PERSON">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="ADD1" HeaderText="ADD1">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="ADD2" HeaderText="ADD2">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="40%" DataField="CITY" HeaderText="CITY">
                            <HeaderStyle Width="40%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="PIN" HeaderText="PIN">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="25%" DataField="STATE" HeaderText="STATE">
                            <HeaderStyle Width="25%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="25%" DataField="PHONE_NO" HeaderText="PHONE_NO">
                            <HeaderStyle Width="25%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="25%" DataField="FAX" HeaderText="FAX">
                            <HeaderStyle Width="25%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>

                        <asp:BoundField HeaderStyle-Width="60%" DataField="EMAIL" HeaderText="EMAIL">
                            <HeaderStyle Width="60%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="25%" DataField="PHONE_RES" HeaderText="PHONE_RES">
                            <HeaderStyle Width="25%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="MOBILE" HeaderText="MOBILE">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="O_LEVEL" HeaderText="O_LEVEL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="A_LEVEL" HeaderText="A_LEVEL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="B_LEVEL" HeaderText="B_LEVEL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="C_LEVEL" HeaderText="C_LEVEL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="10%" DataField="STATUS" HeaderText="STATUS">
                            <HeaderStyle Width="10%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="70%" DataField="REMARKS" HeaderText="REMARKS">
                            <HeaderStyle Width="70%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="70%" DataField="IS_APPROVED" HeaderText="IS_APPROVED">
                            <HeaderStyle Width="70%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="70%" DataField="DATEOFAPPROVAL" HeaderText="DATEOFAPPROVAL">
                            <HeaderStyle Width="70%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="DATE_OF_WITHDRAWAL" HeaderText="DATE_OF_WITHDRAWAL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="DATE OF ISSUE OF LETTER" HeaderText="DATE OF ISSUE OF LETTER">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="VALID_UPTO" HeaderText="VALID_UPTO">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="DATE OF CONTINUATION/RENEWAL" HeaderText="DATE OF CONTINUATION/RENEWAL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="CONTINUATION/RENEWAL VALID UPTO" HeaderText="CONTINUATION/RENEWAL VALID UPTO">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="WITHDRAWAL LEVEL_O" HeaderText="WITHDRAWAL LEVEL_O">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="WITHDRAWAL LEVEL_A" HeaderText="WITHDRAWAL LEVEL_A">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="WITHDRAWAL LEVEL_B" HeaderText="WITHDRAWAL LEVEL_B">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="WITHDRAWAL LEVEL_C" HeaderText="WITHDRAWAL LEVEL_C">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="O_WD" HeaderText="O_WD">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="LEVEL" HeaderText="LEVEL">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="A_WD" HeaderText="A_WD">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="B_WD" HeaderText="B_WD">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="C_WD" HeaderText="C_WD">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="ACCREDITED INSTITUTE" HeaderText="ACCREDITED INSTITUTE">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="RES_ADD_CP" HeaderText="RES_ADD_CP">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="REM_EXAM" HeaderText="REM_EXAM">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="FIELDING_Y/N" HeaderText="FIELDING_Y/N">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="5%" DataField="FACILITATION_CENTER_Y/N" HeaderText="FACILITATION_CENTER_Y/N">
                            <HeaderStyle Width="5%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="LOGIN_ID" HeaderText="LOGIN_ID">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="VALID_ACC" HeaderText="VALID_ACC">
                            <HeaderStyle Width="15%" />
                            <ItemStyle HorizontalAlign="Right" />
                        </asp:BoundField>
                        <asp:BoundField HeaderStyle-Width="15%" DataField="e_Office_FileNo" HeaderText="e_Office_FileNo">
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
