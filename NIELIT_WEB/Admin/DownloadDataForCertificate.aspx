<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="DownloadDataForCertificate.aspx.cs" Inherits="DownloadDataForCertificate" Debug="true" %>   <%-- Page setup: C#, master page, code-behind file and class. Debug=true should be false on a live server --%>

<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>   <%-- Registers the breadcrumb user control as <uc1:BreadCrumb> --%>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">   <%-- Start of content for the master page "head" area --%>
</asp:Content>   <%-- End of head content (empty) --%>
<asp:content id="Content2" contentplaceholderid="chpHeading" runat="Server">   <%-- Start of page heading area --%>
    Download Candidate Data   <%-- Heading text shown to the user --%>
</asp:content>   <%-- End of heading --%>
<asp:content id="Content3" contentplaceholderid="cphAddNew" runat="Server">   <%-- Start of "Add New" area --%>
</asp:content>   <%-- End of "Add New" area (empty) --%>
<asp:content id="Content4" contentplaceholderid="cphBreadScrum" runat="Server">   <%-- Start of breadcrumb area --%>
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />   <%-- Breadcrumb control --%>
</asp:content>   <%-- End of breadcrumb area --%>
<asp:content id="Content5" contentplaceholderid="cphContents" runat="Server">    <%-- Start of main page content --%>

    <script type="text/javascript" language="javascript">   <%-- Start of JavaScript --%>

        function OpenWindow() {   <%-- Runs in the browser when Download Data is clicked --%>

            //Course Category   <%-- Label for the first check --%>
            if (!isSelected("<%=ddlCourseCategry.ClientID %>", "Course Category"))   <%-- Is a Course Category selected? --%>
                return false;   <%-- If not, cancel the click --%>
            if (!isSelected("<%=ddlDataDownloadedSequence.ClientID %>", "Data Download Sequence Number"))   <%-- Is a Download Sequence selected? --%>
                return false;   <%-- If not, cancel the click --%>

        }   <%-- End of function --%>
    </script>   <%-- End of JavaScript --%>
     <style type="text/css">   <%-- Start of page styles --%>
         .PromptCSS {   <%-- Style class PromptCSS --%>
             color: Blue;   <%-- Blue text --%>
             font-size: small;   <%-- Small font --%>
             font-style: italic;   <%-- Italic --%>
             font-weight: bold;   <%-- Bold --%>
             font-family: CourierNew;   <%-- Font family --%>
             height: 20px;   <%-- Height 20px --%>
             margin-left: 100px;   <%-- Left space 100px --%>
         }   <%-- End of class --%>
     </style>    <%-- End of styles --%>

    <asp:label id="Lblerror" runat="server" enabletheming="false" cssclass="error" width="99%"
        visible="false"></asp:label>   <%-- Hidden error label. Code-behind shows errors here, including duplicate image matches --%>
    <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">   <%-- Layout table for the filters --%>
        <tr>   <%-- Row of captions --%>
            <td>   <%-- Cell --%>
                <asp:Label ID="Label5" runat="server" SkinID="CaptionLabel" Text="Course Category &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>   <%-- Caption: Course Category (required) --%>
            </td>   <%-- End cell --%>
            <td>   <%-- Cell --%>
                <asp:Label ID="Label6" runat="server" SkinID="CaptionLabel" Text="Data Downloaded Sequence &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>   <%-- Caption: Data Downloaded Sequence (required) --%>
            </td>   <%-- End cell --%>
            <td>   <%-- Cell --%>
                <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="Course Name &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>   <%-- Caption: Course Name --%>
            </td>   <%-- End cell --%>
        </tr>   <%-- End row --%>
        <tr class="even">   <%-- Row of dropdowns --%>
            <td>   <%-- Cell --%>
                <asp:UpdatePanel ID="UpdatePanel15" runat="server">   <%-- UpdatePanel allows partial page refresh --%>
                    <ContentTemplate>   <%-- Panel content starts --%>
                      <asp:DropDownList ID="ddlCourseCategry" runat="server" Height="22px" SkinID="ddl250"
                            OnSelectedIndexChanged="ddlCourseCategry_SelectedIndexChanged"  Enabled="false"  >   <%-- Course Category dropdown, disabled; code sets it to 6 --%>
                            <asp:ListItem Value="0">--Select One--</asp:ListItem>   <%-- Default option --%>
                        </asp:DropDownList>   <%-- End dropdown --%>
                    </ContentTemplate>   <%-- Panel content ends --%>
                </asp:UpdatePanel>   <%-- End panel --%>
            </td>   <%-- End cell --%>
            <td>   <%-- Cell --%>
                <asp:UpdatePanel ID="UpdatePanel3" runat="server">   <%-- UpdatePanel for the sequence --%>
                    <ContentTemplate>   <%-- Panel content starts --%>
                         <asp:DropDownList ID="ddlDataDownloadedSequence" runat="server" Height="22px" SkinID="ddl250"
                            OnSelectedIndexChanged="ddlDataDownloadedSequence_SelectedIndexChanged" AutoPostBack="True" >   <%-- Sequence dropdown; posts back on change to load courses --%>
                            <asp:ListItem Value="0">--Select One--</asp:ListItem>   <%-- Default option --%>
                        </asp:DropDownList>   <%-- End dropdown --%>
                    </ContentTemplate>                    <%-- Panel content ends --%>
                </asp:UpdatePanel>   <%-- End panel --%>
            </td>   <%-- End cell --%>
            <td>   <%-- Cell --%>
                <asp:UpdatePanel ID="UpdatePanel12" runat="server">   <%-- UpdatePanel for course name --%>
                    <ContentTemplate>   <%-- Panel content starts --%>
                       <asp:DropDownList ID="ddlCourseName" runat="server" Height="22px" SkinID="ddl250"
                            OnSelectedIndexChanged="ddlCourseName_SelectedIndexChanged" AutoPostBack="True">   <%-- Course dropdown; posts back on change to load phases --%>
                            <asp:ListItem Value="0">--Select One--</asp:ListItem>   <%-- Default option --%>
                        </asp:DropDownList>   <%-- End dropdown --%>
                    </ContentTemplate>   <%-- Panel content ends --%>
                    <Triggers>   <%-- Events that refresh this panel --%>
                        <asp:AsyncPostBackTrigger ControlID="ddlDataDownloadedSequence" EventName="SelectedIndexChanged" />   <%-- Refresh when the sequence changes --%>
                    </Triggers>   <%-- End triggers --%>
                </asp:UpdatePanel>   <%-- End panel --%>
            </td>   <%-- End cell --%>
        </tr>   <%-- End row --%>
     
        <tr>   <%-- Second row of captions --%>
            <td>   <%-- Cell --%>
                <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Phase Number &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>   <%-- Caption: Phase Number --%>
            </td>   <%-- End cell --%>
            <td>   <%-- Cell --%>
                 <asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Certificate Data Type &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>   <%-- Caption: Certificate Data Type --%>
            </td>   <%-- End cell --%>
            <td>   <%-- Empty cell --%>
               
            </td>   <%-- End cell --%>
        </tr>   <%-- End row --%>
        <tr class="even">   <%-- Row of dropdowns --%>
            <td>   <%-- Cell --%>
                <asp:UpdatePanel ID="UpdatePanel1" runat="server">   <%-- UpdatePanel for phase --%>
                    <ContentTemplate>   <%-- Panel content starts --%>
                       <asp:DropDownList ID="ddlPhaseNumber" runat="server" Height="22px" SkinID="ddl250">                              <%-- Phase dropdown --%>
                            <asp:ListItem Value="0">--Select One--</asp:ListItem>   <%-- Default option --%>
                        </asp:DropDownList>   <%-- End dropdown --%>
                    </ContentTemplate>   <%-- Panel content ends --%>
                </asp:UpdatePanel>   <%-- End panel --%>
            </td>   <%-- End cell --%>
            <td>   <%-- Cell --%>
                <asp:UpdatePanel ID="UpdatePanel2" runat="server">   <%-- UpdatePanel for certificate type --%>
                    <ContentTemplate>   <%-- Panel content starts --%>
                       <asp:DropDownList ID="ddlCertType" runat="server" Height="22px" SkinID="ddl250" style="margin-bottom: 0px">                              <%-- Certificate type dropdown --%>
                           <asp:ListItem Value="0">--Select One--</asp:ListItem>   <%-- Value 0: nothing selected (code treats it like Non NCVET) --%>
                           <asp:ListItem Value="1">NCVET</asp:ListItem>   <%-- Value 1: NCVET --%>
                           <asp:ListItem Value="2">Non NCVET</asp:ListItem>   <%-- Value 2: Non NCVET --%>
                        </asp:DropDownList>   <%-- End dropdown --%>
                    </ContentTemplate>   <%-- Panel content ends --%>
                </asp:UpdatePanel>   <%-- End panel --%>
              
            </td>   <%-- End cell --%>
            <td>   <%-- Empty cell --%>
              
            </td>   <%-- End cell --%>
        </tr>   <%-- End row --%>
        <tr>   <%-- Message row --%>
            <td >                <%-- Empty cell --%>
            </td>   <%-- End cell --%>
            <td colspan="2">   <%-- Cell spanning two columns --%>
                <asp:updatepanel id="Updatepanel13" runat="server">   <%-- UpdatePanel for message --%>
                    <contenttemplate>   <%-- Panel content starts --%>
                        <asp:label id="lblNoRecord" runat="server"   visible="False" Font-Bold="True" ForeColor="Red"></asp:label>   <%-- Hidden "no record" message --%>
                 </contenttemplate>    <%-- Panel content ends --%>
                                      
                </asp:updatepanel>   <%-- End panel --%>
            </td>   <%-- End cell --%>
        </tr>   <%-- End row --%>
    </table>     <%-- End layout table --%>
    <div style="text-align: right; margin-top: 10px">   <%-- Button area, right aligned --%>
         
        <asp:button id="btnView" runat="server" text="Download Data" onclientclick="return OpenWindow();" 
            onclick="btnView_Click" />   <%-- Download Data button: runs OpenWindow(), then btnView_Click on the server --%>
                       
        <asp:button id="btnReset" runat="server" text="Reset" onclick="btnReset_Click" /></div>   <%-- Reset button, and end of button area --%>
</asp:content>   <%-- End of main content --%>
<asp:content id="Content6" contentplaceholderid="cphNavigation" runat="Server">   <%-- Navigation area start --%>
</asp:content>   <%-- Navigation area end (empty) --%>
<asp:content id="Content7" contentplaceholderid="cthRightPannel" runat="Server">   <%-- Right panel start --%>
</asp:content>   <%-- Right panel end (empty) --%>
