<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true" CodeFile="ApaarUpdation.aspx.cs" Inherits="HO_ApaarUpdation" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" Runat="Server">
    <style type="text/css">
        .sample2
        {
            width: 758px;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" Runat="Server">
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" Runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" Runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" Runat="Server">
      
       <script language="javascript" type="text/javascript">
           function ValidateFormFields() {
               if (!isSelected("<%=ddlCourseCategry.ClientID%>", "Course Category "))
                   return false;
               if (!isSelected("<%=ddlCourse.ClientID%>", "Course "))
                   return false;
              if (!isBlank("<%=txtId.ClientID %>", "Application No / Registration No."))
                return false;
            

        }
    </script>


  
        <table class="sample3" width="100%" border="0" cellpadding="2" cellspacing="0">
             <tr>
                <td align="center"  colspan="2">
                    <strong style="text-align: center" class="headfont">Apaar Updation
                        <asp:Label ID="Lblhead" runat="server" Text=""></asp:Label></strong>
                </td>
            </tr>
             <tr  class="gdalternate1" >
                <td align="center"  colspan="2">
                   <%--<label ID="lblError" runat="server" Text="" ForeColor="Red" Visible="false"></label>--%>
                    <asp:Label ID="lblError" runat="server" Text="" ForeColor="Red" Visible="false"></asp:Label>
                </td>
            </tr>
            <tr class="gdrow1">
                <td>
                  <asp:Label ID="Label5" runat="server" SkinID="CaptionLabel" Text="Course Category &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>                 
                </td>
                <td>
                  <asp:UpdatePanel ID="UpdatePanel15" runat="server">
                    <ContentTemplate>
                      <asp:DropDownList ID="ddlCourseCategry" runat="server" Height="16px" SkinID="ddl250" AutoPostBack ="true"
                            OnSelectedIndexChanged="ddlCourseCategry_SelectedIndexChanged"  Enabled="true" Width="216px"  >
                            <asp:ListItem Value="0">--Select One--</asp:ListItem>
                        </asp:DropDownList>
                    </ContentTemplate>
                </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td>
                  <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="Course &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>                 
                </td>
                <td>
                  <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                    <ContentTemplate>
                      <asp:DropDownList ID="ddlCourse" runat="server" Height="16px" SkinID="ddl250"
                              Enabled="True" Width="216px"  >
                            <asp:ListItem Value="0">--Select One--</asp:ListItem>
                        </asp:DropDownList>
                    </ContentTemplate>
                </asp:UpdatePanel>
                </td>
            </tr>
                        <tr class="gdrow1">
                <td>
                  <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Registration No / Application No &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>                 
                </td>
                <td>
                  <asp:UpdatePanel ID="UpdatePanel2" runat="server">
                    <ContentTemplate>
                      <asp:TextBox ID="txtId" runat="server" Width="203px"></asp:TextBox>
                    </ContentTemplate>
                </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td>

                </td>
                <td>
                    <asp:Button ID="btnShow" runat="server" Text="Show" Width="133px" OnClick="btnShow_Click" OnClientClick="return ValidateFormFields();" />
                </td>
            </tr>
        </table>   
    <div  >

        <asp:GridView ID="gvMain" runat="server" Visible="False">
                            <Columns>
                               <asp:BoundField   HeaderText="#" />
                               <asp:BoundField DataField="name" HeaderText="Name" SortExpression="SerialNumber" ItemStyle-HorizontalAlign="Center" />
                               <asp:BoundField DataField="FatherName" HeaderText="Father Name/ Guardian Nme" SortExpression="SerialNumber" ItemStyle-HorizontalAlign="Center" />
                               <asp:BoundField DataField="Gender" HeaderText="Gender" SortExpression="SerialNumber" ItemStyle-HorizontalAlign="Center" />     
                               <asp:BoundField DataField="Apaar_ID" HeaderText="Apaar ID" SortExpression="SerialNumber" ItemStyle-HorizontalAlign="Center" />                               
                            </Columns>
                            <PagerSettings Visible="False" />
        </asp:GridView>
        <table  class="sample3" width="100%" border="0" cellpadding="2" cellspacing="0"  runat ="server"  visible =" false " id="tblUpdate">
           <tr>
               <td colspan="2"><asp:Label id="lblName" runat="server" Text="" visible="false"></asp:Label><asp:Label id="lblDOB" runat="server" Text="" visible="false"></asp:Label><asp:Label id="lblGender" runat="server" Text="" visible="false"></asp:Label></td>
           </tr>
            <tr class="gdrow1" >
                <td>
                    <asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Apaar ID  &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                </td>
                <td>
                     <asp:TextBox ID="txtApaar" runat="server" Width="181px" MaxLength="12"></asp:TextBox>
                </td>
            </tr>
            <tr class="gdalternate1" >
                <td>
                    <asp:Label ID="Label4" runat="server" SkinID="CaptionLabel" Text="Reason for Update &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                </td>
                <td>
                     <asp:TextBox ID="txtReason" runat="server" Width="500px"></asp:TextBox>
                </td>
            </tr>
             <tr  class="gdrow1">
                <td>

                </td>
                <td style="margin-left: 40px">
                    <asp:Button ID="btnUpdate" runat="server" Text="Update" Width="133px" OnClientClick="return ValidateFormFields();" OnClick="btnUpdate_Click" />
                </td>
            </tr>
        </table>
    </div>
    
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" Runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" Runat="Server">
</asp:Content>

