<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true" CodeFile="DownloadCCCApplicationsforCert.aspx.cs" Inherits="Admin_DownloadCCCApplicationswithApaar" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" Runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" Runat="Server">

     <asp:label id="lblHeading" runat="server" text="Download CCC Applications"></asp:label>
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" Runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" Runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" Runat="Server">

     <script language="javascript" type="text/javascript">
         function validatefilter() {

             //if (document.getElementById("<%=ddlRc.ClientID %>").disabled == false) {
            // if (!isSelected("<%=ddlRc.ClientID %>", "Regional Centre"))
            //  return false;
            //  }
            if (!isSelected("<%=ddlCourseCategry.ClientID %>", "Course Category"))
                return false;
            if (!isSelected("<%=ddlCourseName.ClientID %>", "Course Name"))
                return false;
            if (!isSelected("<%=ddlAppType.ClientID %>", "Application Type"))
                return false;
            if (!isSelected("<%=ddlExamCycle.ClientID %>", "Exam Cycle"))
                return false;
            if (!isSelected("<%=ddlExamYear.ClientID %>", "Exam Year"))
                return false;
            if (!isSelected("<%=ddlExamName.ClientID %>", "Exam Name"))
                return false;
        }
        function OpenWindow() {
        }
    </script>




    <asp:label id="Lblerror" runat="server" enabletheming="false" cssclass="error" width="99%"
        visible="false"></asp:label>
    <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
        <tr>
            <td>
                <asp:label id="Label1" runat="server" skinid="CaptionLabel" text="Regional Centre &lt;b class='mandatory'&gt;*&lt;/b&gt;">
                </asp:label>
            </td>
            <td>
                <asp:label id="Label2" runat="server" skinid="CaptionLabel" text="Course Category &lt;b class='mandatory'&gt;*&lt;/b&gt;">
                </asp:label>
            </td>
            <td>
                <asp:label id="Label3" runat="server" skinid="CaptionLabel" text="Course Name &lt;b class='mandatory'&gt;*&lt;/b&gt;">
                </asp:label>
            </td>
        </tr>
        <tr class="even">
            <td>
                <asp:dropdownlist id="ddlRc" runat="server" height="22px" skinid="ddl250" autopostback="True" OnSelectedIndexChanged="ddlRc_SelectedIndexChanged">
                    <asp:listitem value="0">--All--</asp:listitem>
                </asp:dropdownlist>
            </td>
            <td>
                <asp:dropdownlist id="ddlCourseCategry" runat="server" autopostback="True" height="22px"
                    onselectedindexchanged="ddlCourseCategry_SelectedIndexChanged" skinid="ddl250">
                    <asp:listitem value="0">--Select One--</asp:listitem>
                    <asp:listitem value="2">IT Literacy Programme</asp:listitem>
                </asp:dropdownlist>
            </td>
            <td>
                <%-- <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                    <ContentTemplate>--%>
                <asp:dropdownlist id="ddlCourseName" runat="server" autopostback="True" height="22px"
                    onselectedindexchanged="ddlCourseName_SelectedIndexChanged" skinid="ddl250">
                    <asp:listitem value="0">--Select One--</asp:listitem>
                </asp:dropdownlist>
                <%--</ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="ddlCourseCategry" EventName="SelectedIndexChanged" />
                    </Triggers>
                </asp:UpdatePanel>--%>
            </td>
        </tr>
        <tr id="TrExamHead" runat="server">
            <td>
                <asp:label id="Label4" runat="server" skinid="CaptionLabel" text="Application Type &lt;b class='mandatory'&gt;*&lt;/b&gt;">
                </asp:label>
            </td>
            <td>
                <asp:label id="Label5" runat="server" skinid="CaptionLabel" text="Exam Cycle &lt;b class='mandatory'&gt;*&lt;/b&gt;">
                </asp:label>
            </td>
            <td>
                <asp:label id="Label6" runat="server" skinid="CaptionLabel" text="Exam Year &lt;b class='mandatory'&gt;*&lt;/b&gt;">
                </asp:label>
            </td>
        </tr>
        <tr id="TrExamInput" runat="server" class="even">
            <td>
                <%--<asp:UpdatePanel ID="UpdatePanel5" runat="server">
                    <ContentTemplate>--%>
                <asp:dropdownlist id="ddlAppType" runat="server" autopostback="True" height="22px"
                    onselectedindexchanged="ddlAppType_SelectedIndexChanged" skinid="ddl250">
                    <asp:listitem value="0">--Select One--</asp:listitem>
                </asp:dropdownlist>
                <%--</ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="ddlCourseName" EventName="SelectedIndexChanged" />
                    </Triggers>
                </asp:UpdatePanel>--%>
            </td>
            <td>
                <%-- <asp:UpdatePanel ID="UpdatePanel4" runat="server">
                    <ContentTemplate>--%>
                <asp:dropdownlist id="ddlExamCycle" runat="server" autopostback="True" height="22px"
                    onselectedindexchanged="ddlExamCycle_SelectedIndexChanged" skinid="ddl250">
                    <asp:listitem value="0">--Select One--</asp:listitem>
                </asp:dropdownlist>
                <%--</ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="ddlCourseName" EventName="SelectedIndexChanged" />
                    </Triggers>
                </asp:UpdatePanel>--%>
            </td>
            <td>
                <%--<asp:UpdatePanel ID="UpdatePanel7" runat="server">
                    <ContentTemplate>--%>
                <asp:dropdownlist id="ddlExamYear" runat="server" skinid="ddl250" autopostback="true"
                    onselectedindexchanged="ddlExamYear_SelectedIndexChanged">
                    <asp:listitem value="0">--Select One--</asp:listitem>
                </asp:dropdownlist>
                <%-- </ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="ddlExamCycle" EventName="SelectedIndexChanged" />
                    </Triggers>
                </asp:UpdatePanel>--%>
            </td>
        </tr>
        <tr id="Tr1" runat="server">
            <td>
                <asp:label id="Label7" runat="server" skinid="CaptionLabel" text="Exam Name &lt;b class='mandatory'&gt;*&lt;/b&gt;">
                </asp:label>
            </td>
            <td>
            </td>
            <td>
            </td>
        </tr>
        <tr id="Tr2" runat="server" class="even">
            <td>
                <%-- <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                    <ContentTemplate>--%>
                <asp:dropdownlist id="ddlExamName" runat="server" skinid="ddl250" autopostback="true"
                    onselectedindexchanged="ddlExamName_SelectedIndexChanged">
                    <asp:listitem value="0">--Select One--</asp:listitem>
                </asp:dropdownlist>
                <%--</ContentTemplate>
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="ddlExamYear" EventName="SelectedIndexChanged" />
                    </Triggers>
                </asp:UpdatePanel>--%>
            </td>
            <td>
            </td>
            <td>
            </td>
        </tr>
    </table>

      <div id="divBatchDetails" runat="server" visible="false">
        <asp:label runat="server" id="lblApplicationsDetails" cssclass="error" text="" visible="False"
            width="100%" enabletheming="False"></asp:label>
          </div>
     <div style="text-align: right; margin-top: 10px" runat="server" id="divDownload">
           <asp:button id="btnDownload" runat="server" text="Download Applications" 
            onclientclick="return validatefilter();" clientidmode="Static" OnClick="btnDownload_Click" />
        <asp:button id="btnReset" runat="server" text="Reset" onclick="btnReset_Click" />
          </div>
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" Runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" Runat="Server">
</asp:Content>

