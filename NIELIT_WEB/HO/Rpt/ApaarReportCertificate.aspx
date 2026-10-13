<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Report.master" AutoEventWireup="true" CodeFile="ApaarReportCertificate.aspx.cs" Inherits="ApaarReportCertificate" %>


<asp:Content ID="Content2" ContentPlaceHolderID="cpReportHeader" Runat="Server">
     Apaar Report for Certificate Section

</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cpButtons" Runat="Server">
  
    <asp:ImageButton OnClientClick="return printwindow();" ClientIDMode="Static" AlternateText="Print" ToolTip="Print" ID="imPrint" ImageUrl="~/images/print.gif" runat="server" />&nbsp;
<asp:ImageButton ClientIDMode="Static" AlternateText="Export" ToolTip="Export to excel file"
        ID="ibExport" ImageUrl="~/images/Export_Exl.jpg" runat="server" OnClick="ibExport_Click" visible="true" />
   
     
       
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cpReportData" Runat="Server">
    <div>
         <table width="100%">
     <tr>
         <td>
            <asp:Label runat="server"> List of Registration Numbers (Comma Separated) :</asp:Label>
         </td>
         <td>
            <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                 <ContentTemplate>
                      <asp:TextBox ID="txtRegnNo" runat="server" Height="16px"   style="border: 1px solid #ccc;"
                        AutoPostBack="false"  Width="293px" TextMode="MultiLine" ></asp:TextBox>
               </ContentTemplate>                 
             </asp:UpdatePanel>

         </td>

         
        <tr>
            <td>
               
            </td>
            <td>
                <asp:Button ID="btnShow" runat="server" Text="Show"  Width="100px" Height="26px" Enabled="true" OnClick="btnShow_Click"   />
            </td>
        </tr>
             </table>

    </div>
    <div>
        <asp:GridView runat ="server" ID="divGrid" AutoGenerateColumns="true" BorderWidth="1px" BorderColor="#ccc"  Width="100%"  EnableViewState="true" >
            <%-- <asp:BoundField DataField="SrNo" HeaderText="Sr No." SortExpression="SerialNumber" ItemStyle-HorizontalAlign="Center" />--%>
        </asp:GridView>
    </div>

</asp:Content>


