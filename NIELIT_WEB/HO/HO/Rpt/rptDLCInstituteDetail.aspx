<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true" CodeFile="rptDLCInstituteDetail.aspx.cs" Inherits="rptDLCInstituteDetail" Debug="true" %>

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
    
    <script type="text/javascript">
        function openPopUp1() {
            var strValue = "";
            strValue = document.getElementById('<%= DdlInstListName.ClientID %>').value;
            var popUrl = 'DLCInstDetail.aspx?Inst=' + strValue;
            var name = 'popUp';
            var appearence = 'dependent=yes,menubar=no,resizable=yes,status=no,toolbar=no,titlebar=no,left=300,top=150,width=500px,height=700px';
            var openWindow = window.open(popUrl, name, appearence);
            openWindow.focus();
        }
        function openPopUp2() {
            var strValue = "";
            strValue = document.getElementById('<%= DdlInstListCity.ClientID %>').value;
            var popUrl = 'DLCInstDetail.aspx?Inst=' + strValue;
            var name = 'popUp';
            var appearence = 'dependent=yes,menubar=no,resizable=yes,status=no,toolbar=no,titlebar=no,left=300,top=150,width=500px,height=700px';
            var openWindow = window.open(popUrl, name, appearence);
            openWindow.focus();
        }
        function openPopUp3() {
            var strValue = "";
            strValue = document.getElementById('<%= DdlInstListEmail.ClientID %>').value;
            var popUrl = 'DLCInstDetail.aspx?Inst=' + strValue;
            var name = 'popUp';
            var appearence = 'dependent=yes,menubar=no,resizable=yes,status=no,toolbar=no,titlebar=no,left=300,top=150,width=500px,height=700px';
            var openWindow = window.open(popUrl, name, appearence);
            openWindow.focus();
        }
        function openPopUp4() {
            var strValue = "";
            strValue = document.getElementById('<%= DdlInstListPin.ClientID %>').value;
            var popUrl = 'DLCInstDetail.aspx?Inst=' + strValue;
            var name = 'popUp';
            var appearence = 'dependent=yes,menubar=no,resizable=yes,status=no,toolbar=no,titlebar=no,left=300,top=150,width=500px,height=700px';
            var openWindow = window.open(popUrl, name, appearence);
            openWindow.focus();
        }
    </script>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
   
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
           <asp:Label ID="lblTitle" runat="server" Text="INSTITUTES CONDUCTING CERTIFICATE COURSE ON COMPUTER CONCEPTS"></asp:Label></b><br />
    <br />
    <div>
       
        &nbsp;</div>
    <table width="750">
        <tr>
            <td>
                <asp:Label ID="lblError" runat="server" ForeColor="Red" Visible ="false" Font-Bold="true" Font-Size ="Large"></asp:Label>
                
            </td>
        </tr>
    </table>
    <table width="750">
        <tr><td>
            <asp:Label ID="lblInstType" runat ="server" Text ="Select Institute Type" />
            </td>
            <td>
             <asp:DropDownList ID="DropDownList_ReportType" runat="server" Width="327px" >
                    
                    <asp:ListItem Value="0" Selected="True">Select...</asp:ListItem>
                    <asp:ListItem Value="1">Government Recognised </asp:ListItem>
                    <asp:ListItem Value="2">Facilitation Centre</asp:ListItem>
                    <asp:ListItem Value="3">Institute</asp:ListItem>
                    <asp:ListItem Value="4">ITI</asp:ListItem>
                    <asp:ListItem Value="5">National Council for Promotion of Urdu Language</asp:ListItem>
                   
                </asp:DropDownList></td>

           </tr>
        <tr>
            <td bgcolor="#ffffcc" class="style31" align="left">                              
                Reference Number :
                </td>
            <td bgcolor="#ffffcc" class="style30" align="left" colspan="2">                              
                
                        <asp:TextBox ID="TextBox1" runat="server" TabIndex="1"></asp:TextBox>
                    
            </td>
            <td bgcolor="#ffffcc" class="style29" align="left" colspan="1">                                        
                        <asp:Button ID="btnSearch" runat="server" Text="Search" TabIndex="2" OnClick="Button1_Click" />
                        
                    
            </td>
        </tr>
        <tr>
            <td bgcolor="#ffffcc" class="style30" align="left">                
                <b>List According to Name :</b></td>
            <td bgcolor="#ffffcc" class="style30" align="left" colspan="2">                
                <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="DdlInstListName" runat="server" 
    Width="400px">
                        </asp:DropDownList>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="DdlInstListName" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
            <td bgcolor="#ffffcc" class="style29" align="left">
                <asp:UpdatePanel ID="UpdatePanel6" runat="server">
                    <ContentTemplate>
                        <asp:Button ID="btnName" runat="server" Text="Show" 
    onclientclick="openPopUp1()"/>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="btnName" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
        </tr>
        <tr>
            <td bgcolor="#ffffcc" class="style30" align="left">
                <b>List According to City :</b></td>
            <td bgcolor="#ffffcc" class="style30" align="left" colspan="2">
                <asp:UpdatePanel ID="UpdatePanel4" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="DdlInstListCity" runat="server" 
    Width="400px">
                        </asp:DropDownList>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="DdlInstListCity" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
            <td bgcolor="#ffffcc" class="style29" align="left">
                <asp:UpdatePanel ID="UpdatePanel7" runat="server">
                    <ContentTemplate>
                        <asp:Button ID="btnCity" runat="server" Text="Show" 
    onclientclick="openPopUp2()"/>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="btnCity" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
        </tr>
        <tr>
            <td bgcolor="#ffffcc" class="style30" align="left">
                <b>List According to PIN Code :</b></td>
            <td bgcolor="#ffffcc" class="style30" align="left" colspan="2">
                <asp:UpdatePanel ID="UpdatePanel2" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="DdlInstListPin" runat="server" 
    Width="400px">
                        </asp:DropDownList>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="DdlInstListPin" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
            <td bgcolor="#ffffcc" class="style29" align="left">
                <asp:UpdatePanel ID="UpdatePanel9" runat="server">
                    <ContentTemplate>
                        <asp:Button ID="btnPin" runat="server" Text="Show" 
    onclientclick="openPopUp4()"/>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="btnPin" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
        </tr>
        <tr>
            <td bgcolor="#ffffcc" class="style30" align="left">
                <b>List According to Email :</b></td>
            <td bgcolor="#ffffcc" class="style30" align="left" colspan="2">
                <asp:UpdatePanel ID="UpdatePanel5" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="DdlInstListEmail" runat="server" 
    Width="400px">
                        </asp:DropDownList>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="DdlInstListEmail" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
            <td bgcolor="#ffffcc" class="style29" align="left">
                <asp:UpdatePanel ID="UpdatePanel8" runat="server">
                    <ContentTemplate>
                        <asp:Button ID="btnEmail" runat="server" Text="Show" 
    onclientclick="openPopUp3()"/>
                    </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="btnEmail" />
                    </Triggers>
                </asp:UpdatePanel>
            </td>
        </tr>
        <tr>
            <td bgcolor="#ffffcc" class="style29" align="left" colspan="4">                
                <asp:DetailsView ID="DetailsView1" runat="server" AutoGenerateRows="False" 
                    DataSourceID="SqlDataSource1" Height="50px" Width="700px">
                    <Fields>
                        <asp:BoundField DataField="ref_no1" HeaderText="ref_no1" 
                            SortExpression="ref_no1" />
                        <asp:BoundField DataField="loginid" HeaderText="loginid" 
                            SortExpression="loginid" />
                        <asp:BoundField DataField="CSC_NAME" HeaderText="CSC_NAME" 
                            SortExpression="CSC_NAME" />
                        <asp:BoundField DataField="CSC_ADD" HeaderText="CSC_ADD" 
                            SortExpression="CSC_ADD" />
                        <asp:BoundField DataField="CSC_CITY" HeaderText="CSC_CITY" 
                            SortExpression="CSC_CITY" />
                        <asp:BoundField DataField="CSC_STATE" HeaderText="CSC_STATE" 
                            SortExpression="CSC_STATE" />
                        <asp:BoundField DataField="CSC_PIN" HeaderText="CSC_PIN" 
                            SortExpression="CSC_PIN" />
                        <asp:BoundField DataField="CSC_STD" HeaderText="CSC_STD" 
                            SortExpression="CSC_STD" />
                        <asp:BoundField DataField="CSC_PHONE" HeaderText="CSC_PHONE" 
                            SortExpression="CSC_PHONE" />
                        <asp:BoundField DataField="CSC_FAX" HeaderText="CSC_FAX" 
                            SortExpression="CSC_FAX" />
                        <asp:BoundField DataField="CSC_MOBILE" HeaderText="CSC_MOBILE" 
                            SortExpression="CSC_MOBILE" />
                        
                        <asp:BoundField DataField="CSC_EMAIL" HeaderText="CSC_EMAIL" 
                            SortExpression="CSC_EMAIL" />                      
                        <asp:BoundField DataField="SCA_NAME" HeaderText="SCA_NAME" 
                            SortExpression="SCA_NAME" />
                        <asp:BoundField DataField="SCA_ADDRESS" HeaderText="SCA_ADDRESS" 
                            SortExpression="SCA_ADDRESS" />                       
                        <asp:BoundField DataField="SCA_CITY" HeaderText="SCA_CITY" 
                            SortExpression="SCA_CITY" />                        
                        <asp:BoundField DataField="SCA_PIN" HeaderText="SCA_PIN" 
                            SortExpression="SCA_PIN" />
                        <asp:BoundField DataField="SCA_STATE" HeaderText="SCA_STATE" 
                            SortExpression="SCA_STATE" />
                        <asp:BoundField DataField="SCA_STD" HeaderText="SCA_STD" 
                            SortExpression="SCA_STD" />
                        <asp:BoundField DataField="SCA_PHONE" HeaderText="SCA_PHONE" 
                            SortExpression="SCA_PHONE" />
                        <asp:BoundField DataField="SCA_MOBILE" HeaderText="SCA_MOBILE" 
                            SortExpression="SCA_MOBILE" />
                        <asp:BoundField DataField="SCA_FAX" HeaderText="SCA_FAX" 
                            SortExpression="SCA_FAX" />                        
                        <asp:BoundField DataField="SCA_EMAIL" HeaderText="SCA_EMAIL" 
                            SortExpression="SCA_EMAIL" />
                        <asp:BoundField DataField="CSC_ID_OP" HeaderText="CSC_ID_OP" 
                            SortExpression="CSC_ID_OP" />
                        <asp:BoundField DataField="OMT_ID_OP" HeaderText="OMT_ID_OP" 
                            SortExpression="OMT_ID_OP" />
                        <asp:BoundField DataField="ROLL_NO_OP" HeaderText="ROLL_NO_OP" 
                            SortExpression="ROLL_NO_OP" />
                        <asp:BoundField DataField="GRADE_OP" HeaderText="GRADE_OP" 
                            SortExpression="GRADE_OP" />
                        <asp:BoundField DataField="NAME_OP" HeaderText="NAME_OP" 
                            SortExpression="NAME_OP" />
                        <asp:BoundField DataField="QUAL_OP" HeaderText="QUAL_OP" 
                            SortExpression="QUAL_OP" />
                        <asp:BoundField DataField="CNTCT_OP" HeaderText="CNTCT_OP" 
                            SortExpression="CNTCT_OP" />
                        <asp:BoundField DataField="EMAIL_OP" HeaderText="EMAIL_OP" 
                            SortExpression="EMAIL_OP" />
                        <asp:BoundField DataField="whether_Verified_CSC" 
                            HeaderText="whether_Verified_CSC" SortExpression="whether_Verified_CSC" />                        
                        <asp:BoundField DataField="Remarks" HeaderText="Remarks" 
                            SortExpression="Remarks" />
                        <asp:BoundField DataField="Internal_Remarks" HeaderText="Internal_Remarks" 
                            SortExpression="Internal_Remarks" >
                        </asp:BoundField>
                        <asp:CommandField ButtonType="Button" ShowEditButton="True" />
                    </Fields>
                    <EditRowStyle Width="300px" />
                </asp:DetailsView>                
                <asp:SqlDataSource ID="SqlDataSource1" runat="server" 
                    ConnectionString="<%$ ConnectionStrings:rvLogin %>" 
                    SelectCommand="SELECT [ref_no1], [loginid], [CSC_NAME], [CSC_ADD], [CSC_CITY], [CSC_STATE], [CSC_PIN], [CSC_STD], [CSC_PHONE], [CSC_FAX], [CSC_MOBILE], [CSC_EMAIL], [SCA_NAME], [SCA_ADDRESS], [SCA_CITY], [SCA_PIN], [SCA_STATE], [SCA_STD], [SCA_PHONE], [SCA_MOBILE], [SCA_FAX], [SCA_EMAIL], [CSC_ID_OP], [OMT_ID_OP], [ROLL_NO_OP], [GRADE_OP], [NAME_OP], [QUAL_OP], [CNTCT_OP], [EMAIL_OP], [whether_Verified_CSC], [Remarks], [Internal_Remarks] FROM [CSC_SPV_NEW_REMARKS] WHERE ([ref_no1] = @ref_no1)" 
                    
                    UpdateCommand="UPDATE CSC_SPV_NEW_REMARKS SET Internal_Remarks = @Internal_Remarks, Remarks_Datetime = GETDATE() WHERE ([ref_no1] = @ref_no1)">
                    <SelectParameters>
                        <asp:ControlParameter ControlID="TextBox1" Name="ref_no1" PropertyName="Text" 
                            Type="String" />
                    </SelectParameters>
                    <UpdateParameters>
                        <asp:Parameter Name="Internal_Remarks" />
                    </UpdateParameters>
                </asp:SqlDataSource>
            </td>
        </tr>
    </table>
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>

