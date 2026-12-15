    <%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="DownloadDataForCertificate.aspx.cs" Inherits="DownloadDataForCertificate" Debug="false" %>

<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<asp:content id="Content2" contentplaceholderid="chpHeading" runat="Server">
    Download Candidate Data
</asp:content>
<asp:content id="Content3" contentplaceholderid="cphAddNew" runat="Server">
</asp:content>
<asp:content id="Content4" contentplaceholderid="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:content>
<asp:content id="Content5" contentplaceholderid="cphContents" runat="Server"> 

    <script type="text/javascript" language="javascript">

        function OpenWindow() {

            //Course Category
            if (!isSelected("<%=ddlCourseCategry.ClientID %>", "Course Category"))
                return false;
            if (!isSelected("<%=ddlDataDownloadedSequence.ClientID %>", "Data Download Sequence Number"))
                return false;
            if (!isSelected("<%=ddlCertType.ClientID %>", "Certificate Data Type"))
                return false;

            return true;
        }

        function ValidateRangeWindow() {
            if (!isSelected("<%=ddlCourseCategry_Range.ClientID %>", "Course Category"))
                return false;

            var rblSeqType = document.querySelector("input[name*='rblSeqType']:checked");
            var seqType = rblSeqType ? rblSeqType.value : "0";

            if (!isSelected("<%=ddlSeqFrom.ClientID %>", "Data Downloaded Sequence"))
                return false;

            if (seqType == "1") {
                if (!isSelected("<%=ddlSeqTo.ClientID %>", "Data Downloaded Sequence To"))
                    return false;

                var fromVal = parseInt(document.getElementById("<%=ddlSeqFrom.ClientID %>").value);
                var toVal = parseInt(document.getElementById("<%=ddlSeqTo.ClientID %>").value);

                if (fromVal > toVal) {
                    alert("Data Downloaded Sequence From cannot be greater than Data Downloaded Sequence To.");
                    return false;
                }
            }
            return showDownloadLoader();
        }

        var checkDownloadInterval = null;
        function showDownloadLoader() {
            // Clear any previous download token cookie
            document.cookie = "fileDownloadToken=; expires=Thu, 01 Jan 1970 00:00:00 UTC; path=/;";

            var loader = document.getElementById("csvLoader");
            if (loader) {
                loader.style.display = "block";
            }

            if (checkDownloadInterval) clearInterval(checkDownloadInterval);

            checkDownloadInterval = setInterval(function () {
                if (document.cookie.indexOf("fileDownloadToken=completed") !== -1) {
                    if (loader) loader.style.display = "none";
                    clearInterval(checkDownloadInterval);
                    document.cookie = "fileDownloadToken=; expires=Thu, 01 Jan 1970 00:00:00 UTC; path=/;";
                }
            }, 400);

            return true;
        }
    </script>
     <style type="text/css">
         .PromptCSS {
             color: Blue;
             font-size: small;
             font-style: italic;
             font-weight: bold;
             font-family: CourierNew;
             height: 20px;
             margin-left: 100px;
         }
         .tab-selector td {
             padding-right: 15px;
             font-weight: bold;
         }
     </style> 

    <asp:label id="Lblerror" runat="server" enabletheming="false" cssclass="error" width="99%"
        visible="false"></asp:label>

    <div style="margin-bottom: 12px; background-color: #f5f5f5; padding: 8px 12px; border: 1px solid #ddd; border-radius: 4px;">
        <asp:RadioButtonList ID="rblViewMode" runat="server" RepeatDirection="Horizontal" AutoPostBack="True"
            OnSelectedIndexChanged="rblViewMode_SelectedIndexChanged" CssClass="tab-selector">
            <asp:ListItem Value="0" Selected="True">&nbsp;Download NSQF Data&nbsp;&nbsp;</asp:ListItem>
            <asp:ListItem Value="1">&nbsp;Download NAD Data&nbsp;</asp:ListItem>
        </asp:RadioButtonList>
    </div>

    <asp:MultiView ID="mvDownload" runat="server" ActiveViewIndex="0">
        <asp:View ID="vwSingle" runat="server">
            <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
                <tr>
                    <td>
                        <asp:Label ID="Label5" runat="server" SkinID="CaptionLabel" Text="Course Category &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="Label6" runat="server" SkinID="CaptionLabel" Text="Data Downloaded Sequence &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="Course Name &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                </tr>
                <tr class="even">
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel15" runat="server">
                            <ContentTemplate>
                              <asp:DropDownList ID="ddlCourseCategry" runat="server" Height="22px" SkinID="ddl250"
                                    OnSelectedIndexChanged="ddlCourseCategry_SelectedIndexChanged" Enabled="false" >
                                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </td>
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                            <ContentTemplate>
                                 <asp:DropDownList ID="ddlDataDownloadedSequence" runat="server" Height="22px" SkinID="ddl250"
                                    OnSelectedIndexChanged="ddlDataDownloadedSequence_SelectedIndexChanged" AutoPostBack="True" >
                                    <asp:ListItem Value="0">--Select--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>                 
                        </asp:UpdatePanel>
                    </td>
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel12" runat="server">
                            <ContentTemplate>
                               <asp:DropDownList ID="ddlCourseName" runat="server" Height="22px" SkinID="ddl250"
                                    OnSelectedIndexChanged="ddlCourseName_SelectedIndexChanged" AutoPostBack="True">
                                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>
                            <Triggers>
                                <asp:AsyncPostBackTrigger ControlID="ddlDataDownloadedSequence" EventName="SelectedIndexChanged" />
                            </Triggers>
                        </asp:UpdatePanel>
                    </td>
                </tr>
             
                <tr>
                    <td>
                        <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Phase Number &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                         <asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Certificate Data Type &lt;b class='mandatory'&gt;*&lt;/b&gt; "></asp:Label>
                    </td>
                    <td>
                    </td>
                </tr>
                <tr class="even">
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                            <ContentTemplate>
                               <asp:DropDownList ID="ddlPhaseNumber" runat="server" Height="22px" SkinID="ddl250">                           
                                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </td>
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel2" runat="server">
                            <ContentTemplate>
                               <asp:DropDownList ID="ddlCertType" runat="server" Height="22px" SkinID="ddl250" style="margin-bottom: 0px">                           
                                   <asp:ListItem Value="0">--Select One--</asp:ListItem>
                                   <asp:ListItem Value="1">NCVET</asp:ListItem>
                                   <asp:ListItem Value="2">Non NCVET</asp:ListItem>
                                </asp:DropDownList>
                               
                            </ContentTemplate>
                        </asp:UpdatePanel>
                      
                    </td>
                    <td>
                    </td>
                </tr>
                <tr>
                    <td >             
                    </td>
                    <td colspan="2">
                        <asp:updatepanel id="Updatepanel13" runat="server">
                            <contenttemplate>
                                <asp:label id="lblNoRecord" runat="server" visible="False" Font-Bold="True" ForeColor="Red"></asp:label>
                         </contenttemplate> 
                                              
                        </asp:updatepanel>
                    </td>
                </tr>
            </table>  
            <div style="text-align: right; margin-top: 10px">
                <asp:button id="btnView" runat="server" text="Download Data" onclientclick="return OpenWindow();" 
                    onclick="btnView_Click" />
                <asp:button id="btnReset" runat="server" text="Reset" onclick="btnReset_Click" />
            </div>
        </asp:View>

        <asp:View ID="vwRange" runat="server">
            <div style="margin-bottom: 10px;">
                <asp:RadioButtonList ID="rblSeqType" runat="server" RepeatDirection="Horizontal" AutoPostBack="True"
                    OnSelectedIndexChanged="rblSeqType_SelectedIndexChanged" CssClass="tab-selector">
                    <asp:ListItem Value="0" Selected="True">&nbsp;Single Sequence Number&nbsp;&nbsp;</asp:ListItem>
                    <asp:ListItem Value="1">&nbsp;Sequence Number Range&nbsp;</asp:ListItem>
                </asp:RadioButtonList>
            </div>
            <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
                <tr>
                    <td>
                        <asp:Label ID="Label7" runat="server" SkinID="CaptionLabel" Text="Course Category &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblSeqFrom_Range" runat="server" SkinID="CaptionLabel" Text="Data Downloaded Sequence &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td id="tdSeqToLabel" runat="server" visible="false">
                        <asp:Label ID="Label9" runat="server" SkinID="CaptionLabel" Text="Data Downloaded Seq To &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                </tr>
                <tr class="even">
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel16" runat="server">
                            <ContentTemplate>
                              <asp:DropDownList ID="ddlCourseCategry_Range" runat="server" Height="22px" SkinID="ddl250" Enabled="false">
                                    <asp:ListItem Value="0">--Select One--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </td>
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel4" runat="server">
                            <ContentTemplate>
                                 <asp:DropDownList ID="ddlSeqFrom" runat="server" Height="22px" SkinID="ddl250"
                                    OnSelectedIndexChanged="ddlSeqRange_SelectedIndexChanged" AutoPostBack="True" >
                                    <asp:ListItem Value="0">--Select--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>                 
                        </asp:UpdatePanel>
                    </td>
                    <td id="tdSeqToControl" runat="server" visible="false">
                        <asp:UpdatePanel ID="UpdatePanel5" runat="server">
                            <ContentTemplate>
                                 <asp:DropDownList ID="ddlSeqTo" runat="server" Height="22px" SkinID="ddl250"
                                    OnSelectedIndexChanged="ddlSeqRange_SelectedIndexChanged" AutoPostBack="True" >
                                    <asp:ListItem Value="0">--Select--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>                 
                        </asp:UpdatePanel>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="Label10" runat="server" SkinID="CaptionLabel" Text="Course Name"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="Label11" runat="server" SkinID="CaptionLabel" Text="Phase Number"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="Label12" runat="server" SkinID="CaptionLabel" Text="Year"></asp:Label>
                    </td>
                </tr>
                <tr class="even">
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel6" runat="server">
                            <ContentTemplate>
                               <asp:DropDownList ID="ddlCourseName_Range" runat="server" Height="22px" SkinID="ddl250"
                                    OnSelectedIndexChanged="ddlCourseName_Range_SelectedIndexChanged" AutoPostBack="True">
                                    <asp:ListItem Value="0">--Select All--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </td>
                    <td>
                        <asp:UpdatePanel ID="UpdatePanel7" runat="server">
                            <ContentTemplate>
                               <asp:DropDownList ID="ddlPhaseNumber_Range" runat="server" Height="22px" SkinID="ddl250">                           
                                    <asp:ListItem Value="0">--Select All--</asp:ListItem>
                                </asp:DropDownList>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </td>
                    <td>
                        <asp:DropDownList ID="DdlYear_Range" runat="server" Height="22px" SkinID="ddl250">                           
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td colspan="3">
                        <asp:UpdatePanel ID="UpdatePanel9" runat="server">
                            <ContentTemplate>
                                <asp:Label ID="lblNoRecord_Range" runat="server" Visible="False" Font-Bold="True" ForeColor="Red"></asp:Label>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </td>
                </tr>
            </table>
            <div style="text-align: right; margin-top: 10px">
                <asp:Button ID="btnDwnldNAD_Range" runat="server" Text="Download NAD DigiLocker" OnClientClick="return ValidateRangeWindow();" 
                    OnClick="btnDwnldNAD_Range_Click" />
                <asp:Button ID="btnReset_Range" runat="server" Text="Reset" OnClick="btnReset_Range_Click" />
            </div>
        </asp:View>
    </asp:MultiView>

    <div id="csvLoader" style="
        display: none;
        position: fixed;
        top: 0; left: 0;
        width: 100vw; height: 100vh;
        background-color: rgba(0, 0, 0, 0.5);
        z-index: 99999;
        text-align: center;
    ">
        <div style="
            position: fixed;
            top: 50%; left: 50%;
            transform: translate(-50%, -50%);
            background: white;
            padding: 30px;
            border-radius: 10px;
            box-shadow: 0 0 15px rgba(0,0,0,0.3);
            z-index: 99999;
            max-width: 90%;
        ">
           <img src="../Images/loading.gif" alt="Downloading..." style="display:block; margin: 0 auto 15px;" />
            <p style="font-family:Arial; font-size:16px; color:#333; margin: 0;">
                <strong>Downloading CSV Data...</strong><br />
                Please wait while your file is being generated.
            </p>
        </div>
    </div>

</asp:content>
<asp:content id="Content6" contentplaceholderid="cphNavigation" runat="Server">
</asp:content>
<asp:content id="Content7" contentplaceholderid="cthRightPannel" runat="Server">
</asp:content>

