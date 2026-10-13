<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true" CodeFile="NSQFPassedModulesReport.aspx.cs" Inherits="HO_Rpt_NSQFAlreadyPassedModules" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" Runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" Runat="Server">
     NSQF Passed Module Report
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" Runat="Server">

   <%--<asp:ImageButton ClientIDMode="Static" AlternateText="Export" ToolTip="Export to excel file"
        ID="ibExport" ImageUrl="~/images/Export_Exl.jpg" runat="server" OnClick="ibExport_Click" visible="true" />--%>
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" Runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" Runat="Server">
    <script type="text/javascript">
        function Validation() {
            if (!isSelected("drpExamMonth", "Exam Month"))
                return false
            if (!isSelected("drpYear", "Exam Year"))
                return false

        }
    </script>
     <asp:Label ID="LblRptSubHeader" runat="server"></asp:Label>
     <table class="sample2" id="tbls2" runat="server" cellpadding="0" cellspacing="0"
                width="100%">
                
        <tr id="dc1" runat="server" visible="true">
            <td>
               <asp:Label ID="Label1" runat="server" Text="Exam Month &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                </td>
            <td>
               <%-- <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                    <ContentTemplate>--%>
                <asp:UpdatePanel ID="UpdatePanel4" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="drpExamMonth" runat="server" Height="20px" Width="151px" AutoPostBack="true" OnSelectedIndexChanged="drpExamMonth_SelectedIndexChanged">
                            <asp:ListItem Value="0">-- Select  One --</asp:ListItem>
                            <%--<asp:ListItem Value="1">January</asp:ListItem>
                            <asp:ListItem Value="2">February</asp:ListItem>
                            <asp:ListItem Value="3">March</asp:ListItem>
                            <asp:ListItem Value="4">April</asp:ListItem>
                            <asp:ListItem Value="5">May</asp:ListItem>
                            <asp:ListItem Value="6">June</asp:ListItem>
                            <asp:ListItem Value="7">July</asp:ListItem>
                            <asp:ListItem Value="8">August</asp:ListItem>
                            <asp:ListItem Value="9">September</asp:ListItem>
                            <asp:ListItem Value="10">October</asp:ListItem>
                            <asp:ListItem Value="11">November</asp:ListItem>
                            <asp:ListItem Value="12">December</asp:ListItem>--%>
                        </asp:DropDownList>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </td>

        </tr> 
         <tr>
              <td>
               <asp:Label ID="Label2" runat="server" Text="Exam Year &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                </td>
            <td>
                  <asp:UpdatePanel ID="UpdatePanel2" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="drpYear" runat="server" Height="20px" Width="151px" AutoPostBack ="true" OnSelectedIndexChanged="drpYear_SelectedIndexChanged">                                                        
                        </asp:DropDownList>
                  </ContentTemplate>
                </asp:UpdatePanel>
            </td>
         </tr>   
         <tr>
              <td>
               <asp:Label ID="Label3" runat="server" Text="Regional  Centre "></asp:Label>
                </td>
            <td>
                <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="drpRegionalCentre" runat="server"  AutoPostBack ="true" EnableViewState="true" Height="20px" Width="151px" OnSelectedIndexChanged="drpRegionalCentre_SelectedIndexChanged">
                            <asp:ListItem Value="0">-- Select  One --</asp:ListItem>
                        </asp:DropDownList>
                    </ContentTemplate>
                </asp:UpdatePanel>


            </td>
         </tr>  
         <tr>
              <td>
               <asp:Label ID="Label4" runat="server" Text="Course "></asp:Label>
                </td>
            <td>
                <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                    <ContentTemplate>
                        <asp:DropDownList ID="drpCourse" runat="server" Height="20px" Width="151px">
                            <asp:ListItem Value="0">-- Select  One --</asp:ListItem>
                        </asp:DropDownList>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </td>
         </tr>      
        
         <tr>
              <td colspan="2">
                  &nbsp;</td>
         </tr>      
        
         <tr>
              <td colspan="2" style="text-align: right">
                  <asp:Button ID="btnReport" runat="server" Height="23px"  Text="Download Report" Width="139px" 
                      OnClick="btnReport_Click"  OnClientClick="return Validation(); "  />
                </td>
         </tr>      
        
                    </table>

    <div id="divReportData" runat="server" style="width: 100%;">
    </div>
   
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" Runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" Runat="Server">
</asp:Content>


