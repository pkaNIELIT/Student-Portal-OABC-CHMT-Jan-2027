<%@ Page Title="MONTHLY PROGRESS REPORT" Language="C#" AutoEventWireup="true" CodeFile="MPRreport.aspx.cs" Inherits="HO_Rpt_MPRreport" 
     MasterPageFile="~/MasterPages/MyInfo.master"
 Debug="false"%>

<%@ Register Src="../../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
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
           font-weight: bold;
           background: linear-gradient(to bottom, #E0F0FC, #6b849a);
         }

        .table-container tr {
           font-family: Arial, sans-serif;
           font-size: 12px;
        }

        .table-container td, .table-container th {
            white-space: nowrap;
                    padding: 5px;
        }

        .error {
            background-color: #EACFCE;
            padding: 4px;
            color: Red;
            border: 1px solid maroon;
            font-size: 11pt;
        }

        .gdheader {
            background: #1e1cdc;
            font: normal 12px arial;
            color: #ffffff;
            height: 20px;
            text-align: center;
            line-height: 18px;
        }

        .head1 {
            font: bold 13px arial;
            background-color: black;
            color: #ffffff;
            line-height: 20px;
            padding-left: 2px;
        }

        .gdalternate1 {
            font: normal 12px arial;
            background-color: #E6F0F0;
            color: #000000;
            line-height: 18px;
        }

        .gdrow1 {
            background-color: #c9d7e2;
            font: normal 12px arial;
            color: #000000;
            line-height: 18px;
        }

        input[type="date"] {
            padding: 4px;
            font-family: Arial;
            width: 126px;
        }

      </style>
    <script language="javascript" type="text/javascript" src="../../Script/GlobalFunction.js"></script>
    <script language="javascript" type="text/javascript">
        function ValidateFormFields() {
            
            if (!isSelected("<%=ddlproject.ClientID %>", "Project"))
                return false;

   

            if (!isSelected("<%=ddlyear.ClientID %>", "Year"))
                return false;

            if (!isSelected("<%=ddlmonth.ClientID %>", "Month"))
                return false;

            return true;
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="server">
    MIS Monthly Progress Report
</asp:Content>


<asp:Content ID="Content3" ContentPlaceHolderID="cphBreadScrum" runat="server">
</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphContents" runat="server">

    <table border="0" width="100%" cellpadding="2" cellspacing="0">
        <tr>

              <td colspan="2" align="center">
                <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                    <ContentTemplate>
                        <asp:Label ID="lblerror" runat="server" EnableTheming="False" CssClass="error" Visible="False"
                            Width="98%"></asp:Label>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </td>
        </tr>
        <tr class="gdrow1">
            <td>
                
                    <asp:Label ID="lblproject" runat="server" Text="Select Project&lt;font color='RED'&gt;*&lt;/font&gt;"></asp:Label>
                
            </td>

            <td>
                <asp:DropDownList ID="ddlproject" runat="server" Width="300px" AutoPostBack="true" OnSelectedIndexChanged="ddlproject_SelectedIndexChanged">
                    <asp:ListItem Value="0">--Select Project--</asp:ListItem>
                </asp:DropDownList>
            </td>
        </tr>


             <tr class="gdalternate1">
            <td>
                <asp:Label ID="lblyear" runat="server" Text="Select Year&lt;font color='RED'&gt;*&lt;/font&gt;"></asp:Label>
            </td>

            <td>
              <asp:DropDownList ID="ddlyear" runat="server" Width="300px" AutoPostBack="true" OnSelectedIndexChanged="ddlyear_SelectedIndexChanged">
                    <asp:ListItem Value="0">--Select Year--</asp:ListItem>
                </asp:DropDownList>

            </td>
        </tr>
        <tr class="gdrow1">
            <td>
                <asp:Label ID="lblmonth" runat="server" Text="Select Month&lt;font color='RED'&gt;*&lt;/font&gt;"></asp:Label>
            </td>

            <td>
               <asp:DropDownList ID="ddlmonth" runat="server" Width="300px" AutoPostBack="true" OnSelectedIndexChanged="ddlmonth_SelectedIndexChanged">
      <asp:ListItem Value="0">--Select Month--</asp:ListItem>
  </asp:DropDownList>

        </td>
        </tr>

         <tr>
            <td colspan="2" align="center" style="padding-top: 10px;">
                <asp:Button ID="btnShowData" runat="server" Text="Show Data" OnClientClick="return ValidateFormFields()" OnClick="btnShowData_Click" />
                <asp:Button ID="btnClear" runat="server" Text="Clear Data" OnClick="btnClear_Click" />
                <asp:Button ID="btnDownload" Visible="false" runat="server" Text="Download Excel" OnClick="btnDownload_Click" />
            </td>
        </tr>
        <tr>
            <td>&nbsp;</td>
            <td>
                <div id="divpdf" class="text-center" runat="server" visible="false">
                </div>
            </td>
        </tr>
    </table>

    <div class="table-container">
        <asp:UpdatePanel EnableViewState="true" ID="uPnlGrid" UpdateMode="Conditional" runat="server">
            <ContentTemplate>
                <asp:Label ID="lblMessage" Visible="false" runat="server" ForeColor="Red"></asp:Label>
                <asp:GridView ID="gvMain" runat="server"
                    CssClass="my-grid"
                    Width="100%"
                    Height="100%"
                    AutoGenerateColumns="False"
                    Visible="False"
                    OnRowDataBound="gvMain_RowDataBound"
                    EnableTheming="False">

                    <Columns>

                        <asp:TemplateField HeaderText="Sr. No.">
                            <ItemTemplate>
                                <asp:Label ID="Label1" runat="server"
                                    Text="<%# Container.DataItemIndex + 1 %>"></asp:Label>
                            </ItemTemplate>
                            <HeaderStyle Width="5%" />
                            <ItemStyle Width="3%" HorizontalAlign="Center" />
                        </asp:TemplateField>

                        <asp:BoundField DataField="centreName" HeaderText="Centre Name" />
                        <asp:BoundField DataField="courseName" HeaderText="Course Name" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                        <asp:BoundField DataField="courseDurationInDays" HeaderText="Course Duration In Days" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                        <asp:BoundField DataField="courseDurationInHrs" HeaderText="Course Duration In Hrs" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                        <asp:BoundField DataField="totalRegistered" HeaderText="Total Registered" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                        <asp:BoundField DataField="totalUndergoing" HeaderText="Total Undergoing" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                        <asp:BoundField DataField="totalTrained" HeaderText="Total Trained" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                        <asp:BoundField DataField="totalCertified" HeaderText="Total Certified" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                        <asp:BoundField DataField="totalDropOut" HeaderText="Total DropOut" NullDisplayText="&nbsp;&nbsp;&nbsp;-" />
                      
                    </Columns>

                <PagerSettings Visible="true" />
                </asp:GridView>
            </ContentTemplate>
        </asp:UpdatePanel>

    </div>

    <div id="divNavigation" runat="server">
        <asp:UpdatePanel RenderMode="Inline" ID="uPnlNavigation" UpdateMode="Conditional"
            runat="server">
            <ContentTemplate>
                <uc3:PagingBar ID="PagingBar1" Visible="false" runat="server" OnPageIndexChanged="PageIndexChanged" />
            </ContentTemplate>
        </asp:UpdatePanel>
    </div>


</asp:Content>

