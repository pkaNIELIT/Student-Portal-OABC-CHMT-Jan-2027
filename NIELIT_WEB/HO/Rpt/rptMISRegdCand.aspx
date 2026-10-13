<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true" CodeFile="rptMISRegdCand.aspx.cs" Inherits="HO_Rpt_rptMISRegdCand" %>

<%@ Register Src="../../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    <asp:Label ID="lblHeading" runat="server" Text="MIS Registered Candidates Statistics" Font-Bold="True"></asp:Label>
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <script type="text/javascript" language="javascript">

        function OpenWindow() {
            
            if (!isBlankDate("<%=txtDateFrom.ClientID %>", "From Date", "dd-MMM-yyyy"))
                return false;
            if (!isDate("<%=txtDateFrom.ClientID %>", "From Date", "dd-MMM-yyyy"))
                return false;
            if (!isBlankDate("<%=txtDateto.ClientID %>", "To Date", "dd-MMM-yyyy"))
                return false;
            if (!isDate("<%=txtDateto.ClientID %>", "To Date", "dd-MMM-yyyy"))
                return false;
           
            return true;
        }
    </script>






        <table width="100%" border="0" cellpadding="2" cellspacing="0">

            <tr >
                <td>
                    <asp:Label ID="Label1" runat="server" Text="Project Based" Font-Bold ="true" style="font-weight: 700"></asp:Label>
                </td>
                <td>
                    <asp:DropDownList ID="ddlProjectBased" runat="server" Width="126px" AutoPostBack="true">
                        <asp:ListItem Value="0">--Select One--</asp:ListItem>
                        <asp:ListItem Value="Y">Yes</asp:ListItem>
                        <asp:ListItem Value="N">No</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>


            <tr>
                <td >
                    <asp:Label runat="server" Text="List Based on :" Font-Bold ="true" style="font-weight: 700"></asp:Label>
			</td><td>
                    <asp:RadioButtonList ID="rCenter" runat="server" RepeatDirection="Horizontal" SkinID="ddl250">
                        <asp:ListItem Value="C" Selected="True">NIELIT Centre Based</asp:ListItem>
                        <asp:ListItem Value="T">TP Based</asp:ListItem>
                    </asp:RadioButtonList>
                </td>
            </tr>


            <tr class="gdrow1">
                <td>
                  

                    <asp:Label ID="Label3" runat="server" Text="Date From" Font-Bold ="true"></asp:Label>
                    <br />

                    <asp:TextBox MaxLength="11" ID="txtDateFrom" runat="server" SkinID="txtDate" Width="99px"
                        TabIndex="15" onpaste="return false;" oncopy="return false;" oncut="return false;"
                        AutoPostBack="true">
                    </asp:TextBox>
                    <img id="imgDob1" runat="server" src="../../images/calendaricon.jpg" alt="Calandar" style="width: 20px; height: 22px; vertical-align: top;" />

                    <asp:CalendarExtender ID="ceDOB" TargetControlID="txtDateFrom" PopupPosition="BottomLeft"
                        Format="yyyy-MMM-dd" PopupButtonID="imgDob1" runat="server">
                    </asp:CalendarExtender>

                </td>
                <td>

                    <asp:Label ID="Label4" runat="server" Text="Date To" Font-Bold ="true"></asp:Label>
                    <br />
                    <asp:TextBox MaxLength="11" ID="txtDateto" runat="server" SkinID="txtDate" Width="99px"
                        TabIndex="16" onpaste="return false;" oncopy="return false;" oncut="return false;"
                        AutoPostBack="true">
                    </asp:TextBox>
                    <img id="imgDob2" runat="server" src="../../images/calendaricon.jpg" alt="Calandar" style="width: 20px; height: 22px; vertical-align: top;" />

                    <asp:CalendarExtender ID="ceDOB2" TargetControlID="txtDateto" PopupPosition="BottomLeft"
                        Format="yyyy-MMM-dd" PopupButtonID="imgDob2" runat="server">
                    </asp:CalendarExtender>

                </td>
            </tr>
            <tr>
                <td colspan="2" align="center" style="padding-top: 10px;">
                    <asp:Button ID="btnSubmit" runat="server" Text="Download Excel" OnClick="btnView_Click" />
                </td>
            </tr>
        </table>
        <asp:Label ID="lblError" runat="server"
            Text="Data Downloaded Successfully !"
            ForeColor="Green"
            Font-Bold="True"
            Style="font-size: 14px; background-color: #E6FFE6; padding: 5px; border: 1px solid green;"   Visible = "false">
          
        </asp:Label>

        <br />
        <br />

</asp:Content>
