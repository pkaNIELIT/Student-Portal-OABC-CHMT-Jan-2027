<%@ Page Title="SR and SE Send Approval Report" Language="C#" MasterPageFile="~/MasterPages/Report.master" AutoEventWireup="true"
    CodeFile="SR_SE_Report.aspx.cs" Inherits="SR_SE_Report" Debug="false"%>
<%@ Register Src="../../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>
<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <script language="javascript" type="text/javascript" src="../../Script/GlobalFunction.js"></script>
    <script language="javascript" type="text/javascript">
        function printwindow() {
            window.print();
            return false;
        }
      <%--  function validateform() {
            if (!isBlankDate("<%=txtValidUptoStart.ClientID %>", "Valid upto Start Date", "dd-MMM-yyyy"))
                return false;
            if (!isDate("<%=txtValidUptoStart.ClientID %>", "Invalid  Valid upto Start Date", "dd-MMM-yyyy"))
                return false;

            if (!isBlankDate("<%=txtValidUptoEnd.ClientID %>", "Valid upto End Date", "dd-MMM-yyyy"))
                return false;
            if (!isDate("<%=txtValidUptoEnd.ClientID %>", "Invalid  Valid upto End Date", "dd-MMM-yyyy"))
                return false;

            if (!isBlank("txtYears", "Years required"))
                return false;
            if (!isNumber("txtYears"))
                return false;

            return true;
        }--%>
    </script>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="cpReportHeader" runat="Server">
    Special Registration and Special Extension Sent For Approval Report 
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cpButtons" runat="server">
    <asp:ScriptManager ID="ScriptManager1" runat="server">
    </asp:ScriptManager>
 <%--   <asp:ImageButton OnClientClick="return printwindow();" ClientIDMode="Static" AlternateText="Print"
        ToolTip="Print" ID="imPrint" ImageUrl="~/images/print.gif" runat="server" />&nbsp;--%>
    <asp:ImageButton ClientIDMode="Static" AlternateText="Export" ToolTip="Export to excel file"
        ID="ibExport" ImageUrl="~/images/Export_Exl.jpg" runat="server"  OnClick="btnExportToExcel_Click"/>
  <%--  <asp:ImageButton ClientIDMode="Static" AlternateText="Export to PDF" ToolTip="Export to pdf file"
        ID="imgPDF" ImageUrl="~/images/pdf.jpg" runat="server" 
        OnClick="imgPDF_Click" Visible="True" height="30%" width="15%" />--%>
  
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cpSubHeader" runat="Server">
    <asp:Label ID="LblRptSubHeader" runat="server"></asp:Label>
    <table>
                <tr>
               <td>
<asp:Label id="lblcourse" runat="server" Text="<b>Course :</b>" ></asp:Label>
       </td>
            <td>
                <asp:DropDownList 
    ID="ddlCourseName"
    runat="server"  CssClass="form-control"
    AutoPostBack="true"
    OnSelectedIndexChanged="ddlCourseName_SelectedIndexChanged">
</asp:DropDownList>
            </td>
        </tr>
       <tr>
        <td>
     <asp:Label id="lblExamCycle" runat="server" Text="<b>Exam Year :</b>" ></asp:Label>
            </td>
           <td>
               <asp:DropDownList 
    ID="ddlExamYear"
    runat="server"
    CssClass="form-control"
    AutoPostBack="true"
    OnSelectedIndexChanged="ddlExamYear_SelectedIndexChanged">
</asp:DropDownList>
 </td>
  </tr>
  <tr>
   <td>
<asp:Label id="lblExamName" runat="server" Text="<b>Exam Name :</b>" ></asp:Label>
       </td>
 <td>
<asp:DropDownList 
    ID="ddlExamName"
    runat="server"
    CssClass="form-control">
    <asp:ListItem Text="-- Select Exam Name --" Value="0"></asp:ListItem>
</asp:DropDownList>
    <%-- <asp:UpdatePanel ID="UpdatePanel3" runat="server">
              <ContentTemplate>
                            
            <asp:TextBox ID="txtValidUptoStart" runat="server" ></asp:TextBox>
                                       

                        <asp:CalendarExtender ID="txtExpirydate_CalendarExtender" runat="server" Format="dd-MMM-yyyy"
                            PopupButtonID="imgdate" TargetControlID="txtValidUptoStart">
                        </asp:CalendarExtender>
                        <img id="imgdate" alt="Calender" src="../../images/calendaricon.jpg" />
                            </ContentTemplate> 
         </asp:UpdatePanel>--%>
        </td>
                 </tr>
        <tr>
               <td>
<asp:Label id="lblSendFApprov" runat="server" Text="<b>Sent For Approval :</b>" ></asp:Label>
       </td>
            <td>
                <asp:DropDownList
    ID="ddlSendForApproval"
    runat="server"
    CssClass="form-control">
    <asp:ListItem Text="-- Select --" Value="-1"></asp:ListItem>
    <asp:ListItem Text="N" Value="0"></asp:ListItem>
    <asp:ListItem Text="Y" Value="1"></asp:ListItem>
</asp:DropDownList>
            </td>
        </tr>
      <tr>
          <td>
              <asp:Button ID="btnDownloadDocuments"
    runat="server"
    Text="Download Documents"
    OnClick="btnDownloadDocuments_Click" />
          </td>
      </tr>
       <%-- <tr>          
         
              <td>
     <asp:Label id="lblValidUptoEnd" runat="server" Text="<b>Institutes Valid Upto end date :</b>" ></asp:Label>
            
           <td>
     <asp:UpdatePanel ID="UpdatePanel1" runat="server">
              <ContentTemplate>
                            
            <asp:TextBox ID="txtValidUptoEnd" runat="server" ></asp:TextBox>
                                       

                        <asp:CalendarExtender ID="CalendarExtender1" runat="server" Format="dd-MMM-yyyy"
                            PopupButtonID="img1" TargetControlID="txtValidUptoEnd">
                        </asp:CalendarExtender>
                        <img id="img1" alt="Calender" src="../../images/calendaricon.jpg" />
                            </ContentTemplate> 
         </asp:UpdatePanel>
        </td>
                           
            
                                    </tr>--%>
       <%--  <tr>          
         
              <td>
     <asp:Label id="lblYears" runat="server" Text="<b>No. of years to check for :</b>" ></asp:Label>
            
           <td>
     <asp:UpdatePanel ID="UpdatePanel2" runat="server">
              <ContentTemplate>
                            
            <asp:TextBox ID="txtYears" runat="server"  onkeypress="checkNumber(this,3,0,event);" MaxLength ="2"></asp:TextBox>
                                       
                  </ContentTemplate> 
                       
               </asp:UpdatePanel>
        </td>
                           
             <td>
                 <asp:Button ID="btnShow" runat="server" Text="Show" OnClientClick="return validateform();"
                     OnClick="btnShow_Click" Visible="True" />

             </td>
                                    </tr>--%>
                                </table>
                            
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cpReportDate" runat="server">
    Report Date:
    <%=DateTime.Now.ToString("dd-MMM-yyyy") %>
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cpReportData" runat="Server">
<asp:Label Width="100%" EnableTheming="false" CssClass="error" ID="lblError" Visible="false"
        runat="server"></asp:Label>
    <div id="divReportData" runat="server" style="overflow:scroll;width: 1000px;height:1000px;">
    </div>
</asp:Content>
