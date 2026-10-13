<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true" CodeFile="CHMTProjectPendingStats.aspx.cs" Inherits="HO_ReportGrid" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" Runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" Runat="Server">
     Institute Wise List for CHMT  O Level Project Not Received by  HQ User

</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" Runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" Runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" Runat="Server">
    <div>
         <table width="100%">
     <tr>
         <td>
             <%--<asp:Label runat="server"> Institute :</asp:Label>--%>
         </td>
         <td>
           <%-- <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                 <ContentTemplate>--%>
                      <%--<asp:DropDownList ID="ddlID" runat="server" Height="16px" SkinID="ddl250"  style="border: 1px solid #ccc;"
                        AutoPostBack="false"  Width="171px" >
                         <asp:ListItem Value="0">--Select One--</asp:ListItem>
                     </asp:DropDownList>--%>
               <%--  </ContentTemplate>                 
             </asp:UpdatePanel>--%>

         </td>

         
        <tr>
            <td>
               
            </td>
            <td>
                 <%--<asp:Button ID="btnShow" runat="server" Text="Show"  Width="100px" Height="26px" Enabled="true" OnClick="btnShow_Click"   />--%>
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
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" Runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" Runat="Server">
</asp:Content>

