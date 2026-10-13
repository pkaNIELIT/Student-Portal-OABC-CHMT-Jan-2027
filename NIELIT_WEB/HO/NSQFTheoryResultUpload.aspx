<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true" CodeFile="NSQFTheoryResultUpload.aspx.cs" Inherits="HO_NSQFTheoryResultUpload" %>

<%@ Register Src="../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        .auto-style1 {
            height: 23px;
        }

        .table-bordered {
            border: 1px solid #ddd;
        }

            .table-bordered th, .table-bordered td {
                border: 1px solid #ddd;
                padding: 8px;
            }

            .table-bordered th {
                background-color: #f2f2f2;
            }
    </style>
    <script type="text/javascript">
        function ShowLoader() {
        
            document.getElementById('<%= loader.ClientID %>').style.display = 'block';
            document.getElementById('pageContent').style.pointerEvents = 'none';
            document.getElementById('pageContent').style.opacity = '0.5';
            
        return true;
    }
</script>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    NSQF Theory Result Upload
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
   <div id="pageContent">
        <asp:Image runat="server" ID="loader" ImageUrl="~/images/loading.gif"  Style="display:none; position:absolute; left:250px; top:150px;" />

        <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
            <tr colspan="2" class="gdalternate1">
                <td colspan="3" class="auto-style1">
                    <asp:Label ID="lblMessage" runat="server" ForeColor="Red" CssClass="mt-2" Width="102%" Font-Size="Medium"></asp:Label>
                </td>
            </tr>
            <tr>
                <td class="auto-style1">
                    <asp:Label ID="lbl_exam_year" runat="server" SkinID="CaptionLabel" Text="Exam Year &lt;b class='mandatory'&gt;*&lt;/b&gt;"> </asp:Label>
                </td>
                <td class="auto-style1">
                    <asp:Label ID="lbl_exam_month" runat="server" SkinID="CaptionLabel" Text="Exam Month &lt;b class='mandatory'&gt;*&lt;/b&gt;"> </asp:Label>
                </td>
                <td class="auto-style1">
                    <asp:Label ID="lbl_course_type" runat="server" SkinID="CaptionLabel" Text="Course Type &lt;b class='mandatory'&gt;*&lt;/b&gt;"> </asp:Label>
                </td>
            </tr>
            <tr class="even">
                <td class="auto-style3">
                    <asp:DropDownList ID="ddl_year" runat="server" Enabled="true" Height="22px" SkinID="ddl250" AutoPostBack="true" OnSelectedIndexChanged="ddl_year_SelectedIndexChanged1">
                        <asp:ListItem Value="0">--Select One--</asp:ListItem>
                    </asp:DropDownList>
                </td>
                <td class="auto-style3">
                    <asp:DropDownList ID="ddl_exam_month" runat="server" AutoPostBack="true" Height="22px" Enabled="false"
                        OnSelectedIndexChanged="ddl_exam_month_SelectedIndexChanged" SkinID="ddl250">
                        <asp:ListItem Value="0">--Select One--</asp:ListItem>
                        <asp:ListItem Value="1">January</asp:ListItem>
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
                        <asp:ListItem Value="12">December</asp:ListItem>
                    </asp:DropDownList>
                </td>
                <td class="auto-style3">
                    <asp:DropDownList ID="ddl_course_type" runat="server" AutoPostBack="true" Height="22px" Enabled="false"
                        SkinID="ddl250" OnSelectedIndexChanged="ddl_course_type_SelectedIndexChanged">
                        <asp:ListItem Value="0">--Select One--</asp:ListItem>
                        <asp:ListItem Value="1">Theory</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
            <tr>
                <td class="auto-style1" colspan="2">
                    <asp:Label ID="lbl_course_name" runat="server" SkinID="CaptionLabel" Text="Course Name &lt;b class='mandatory'&gt;*&lt;/b&gt;"> </asp:Label>
                </td>
                <td class="auto-style1">&nbsp;</td>
                <%--<td class="auto-style1">&nbsp;</td>--%>
            </tr>
            <tr class="even">
                <td colspan="3">
                    <asp:DropDownList ID="ddl_course_name" runat="server" AutoPostBack="true" Enabled="false" 
                        OnSelectedIndexChanged="ddl_course_name_SelectedIndexChanged" SkinID="ddl250" Height="30px" Width="500px">
                        <asp:ListItem Value="0">--Select One--</asp:ListItem>
                        <%--<asp:ListItem Value="01">All course in excel sheet</asp:ListItem>--%>
                    </asp:DropDownList>
                </td>
                <td class="auto-style3">&nbsp;</td>
                <%--<td class="auto-style3">&nbsp;</td>--%>
            </tr>
            <tr>
                <td colspan="3">
                    <asp:FileUpload ID="flUpload" runat="server" Width="485px" />
                    <asp:HiddenField ID="flpath" runat="server" />
                </td>
            </tr>
            <tr>
                <td colspan="3" style="text-align: right">
                    <%--<asp:Button ID="btnDublicate" runat="server" Text="Dublicate Report" Width="121px" Height="26px" Visible="false" OnClick="btnDublicate_Click" />--%>
                    <asp:Button ID="btnMismatch" runat="server" Text="Mismatch Report" Width="121px" Height="26px" Visible="false" OnClick="btnMismatch_Click" />
                    <asp:Button ID="btnAlreadyUploaded" runat="server" Text="Already Uploaded" Width="150px" Height="26px" Visible="false" OnClick="btnAlreadyUploaded_Click" />
                    <asp:Button ID="btnUpload" runat="server" Text="Upload" Width="121px" Height="26px" OnClick="btnUpload_Click" />
                    <asp:Button ID="btnReset" runat="server" Text="Reset" Width="103px" Height="26px" OnClick="btnReset_Click" />
                </td>
            </tr>
            <tr>
                <td colspan="4" style="text-align: center;">
                    <asp:Label ID="lblCount" runat="server"
                        Text=""
                        CssClass="text-info"
                        Font-Bold="true" Visible="false"></asp:Label>
                </td>
            </tr>
            <tr>
                <td colspan="4">
                    <%--<asp:GridView ID="gvMismatchReport" runat="server" AutoGenerateColumns="False" CssClass="table table-bordered" Width="751px" AllowPaging="True" 
    PageSize="10" 
    OnPageIndexChanging="gvMismatchReport_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="SrNo" HeaderText="Sr No" SortExpression="SerialNumber" ItemStyle-HorizontalAlign="Center" ItemStyle-Width="50" />
                            <asp:BoundField DataField="RegistrationNo" HeaderText="Registration No" />
                            <asp:BoundField DataField="ModuleShortName" HeaderText="Module Short Name" />
                            <asp:BoundField DataField="Remarks" HeaderText="Remarks" />
                        </Columns>
                    </asp:GridView>--%>

                    <asp:GridView ID="gvMismatchReport" runat="server"
                        AutoGenerateColumns="False"
                        CssClass="table table-bordered"
                        Width="751px"
                        OnRowDataBound="gvMismatchReport_RowDataBound">

                        <Columns>
                            <asp:BoundField DataField="SrNo" HeaderText="Sr No" />
                            <asp:BoundField DataField="EnrollmentNo" HeaderText="Roll No" />
                            <asp:BoundField DataField="RegistrationNo" HeaderText="Registration No" />
                            <asp:BoundField DataField="ModuleShortName" HeaderText="Module Short Name" />
                            <asp:BoundField DataField="Remarks" HeaderText="Remarks" />
                        </Columns>
                    </asp:GridView>


                    <asp:GridView ID="gvAlreadyUploaded" runat="server" AutoGenerateColumns="false" CssClass="table table-bordered" Width="751px"
                        OnRowDataBound="gvAlreadyUploaded_RowDataBound" Visible="false">
                        <Columns>
                            <asp:BoundField DataField="SrNo" HeaderText="Sr No" />
                           <asp:BoundField DataField="EnrollmentNo" HeaderText="Roll No" />
                            <asp:BoundField DataField="RegistrationNo" HeaderText="Registration No" />
                            <asp:BoundField DataField="ModuleShortName" HeaderText="Module Short Name" />
                            <%--<asp:BoundField DataField="Remarks" HeaderText="Remarks" />--%>
                        </Columns>
                    </asp:GridView>


                    <div id="divNavigation" runat="server">
                        <%--<uc3:PagingBar ID="PagingBar1" runat="server" />--%>
                        <uc3:PagingBar ID="PagingBar1"
                            runat="server"
                            OnPageIndexChanged="PageIndexChanged"
                            Visible="false" />

                    </div>
                </td>
            </tr>


        </table>
    </div>

</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>

