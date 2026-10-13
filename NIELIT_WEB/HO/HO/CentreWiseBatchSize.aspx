<%@ Page Title="Centre Wise Batch Size" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true"
    CodeFile="CentreWiseBatchSize.aspx.cs" Inherits="HO_CentreWiseBatchSize" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%@ Register Src="../UserControl/SearchBar.ascx" TagName="SearchBar" TagPrefix="uc1" %>
<%@ Register Src="../UserControl/ToggleView.ascx" TagName="ToggleView" TagPrefix="uc2" %>
<%@ Register Src="../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc4" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    <asp:Label ID="lblHeading" runat="server" Text="Centre Wise Batch Size"></asp:Label>



</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
    <uc2:ToggleView ID="btnMode" OnBtnMode_Click="ToggleViewMode_Changed" runat="server" />


    <asp:Panel runat="server" ID="pnlFilter">
        <div id="filterContainer">
            <a href="#" id="filterButton"><span></span><em></em></a>
            <div style="clear: both">
            </div>
            <div id="filterBox" align="left">
                <div id="filterPannel">
                    <asp:UpdatePanel EnableViewState="true" RenderMode="Inline" ID="filterPnal_upnlFilter"
                        UpdateMode="Conditional" runat="server">
                        <ContentTemplate>
                            <table cellpadding="0" id="body1" cellspacing="0" width="100%">
                                <tr>
                                    <td>
                                        <asp:Label ID="lblFiler" Width="60%" runat="server" Font-Bold="true" Font-Size="12pt"
                                            Text="Filter Panel"></asp:Label>
                                        <asp:Button runat="server" ID="btnReset" ToolTip="Reset Filter" ClientIDMode="Static"
                                            Text="" OnClick="ResetFilterPanel" />
                                        <asp:Button runat="server" ToolTip="Apply Filter" ID="btnFilter" ClientIDMode="Static"
                                            Text="" OnClick="AllyFilter" />
                                    </td>
                                </tr>



                                <%-- Project Filter --%>
                                <tr>
                                    <td>
                                        <asp:Label ID="lblFilterProject" Width="100%" runat="server" Text="Project"></asp:Label>
                                        <asp:DropDownList ID="ddlFilterProject" Width="100%" runat="server"
                                            AutoPostBack="false">
                                        </asp:DropDownList>
                                    </td>
                                </tr>

                                <%-- Course Filter --%>
                                <tr>
                                    <td>
                                        <asp:Label ID="lblFilterCourse" Width="100%" runat="server" Text="Course"></asp:Label>
                                        <asp:DropDownList ID="ddlFilterCourse" Width="100%" runat="server"
                                            AutoPostBack="false">
                                        </asp:DropDownList>
                                    </td>
                                </tr>

                                <%-- Centre Filter --%>
                                <tr>
                                    <td>
                                        <asp:Label ID="lblFilterCentre" Width="100%" runat="server" Text="Centre"></asp:Label>
                                        <asp:DropDownList ID="ddlFilterCentre" Width="100%" runat="server"
                                            AutoPostBack="false">
                                        </asp:DropDownList>
                                    </td>
                                </tr>
                            </table>
                        </ContentTemplate>
                    </asp:UpdatePanel>
                </div>

                <script language="javascript" type="text/javascript">
                    var box = $('#filterBox');
                    shortcut.add("Ctrl+Shift+F", function () {
                        box.show();
                    });
                    shortcut.add("Esc", function () {
                        box.hide();
                    });
                </script>
            </div>
        </div>
    </asp:Panel>

    <uc1:SearchBar ID="ucSearchBar" OnLnkBtnResetSearch="SearchBar_Reset" SearchTextToolTip="Search by Project or Course."
        OnLnkBtnGO="SearchBar_ApplySearch" runat="server" AutoCompleteFirstRowSelected="True"
        AutoCompleteMinimumPrefixLength="1" AutoCompleteServiceMethod="GetSearchText"
        AutoCompleteCompletionSetCount="10" />
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc4:BreadCrumb ID="BreadCrumb3" runat="server" />

    <div style="width: 100%; text-align: right; padding-right: 10px;">
    </div>

</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
    <script src="../Script/GlobalFunction.js" type="text/javascript"></script>

    <script language="javascript" type="text/javascript">

        //added this for textbox fill automatically
        function copyValueToAll() {

            // get ALL textboxes inside Repeater
            var allTextboxes = document.querySelectorAll("[id*='txtStudentCount']");

            var value = "";

            //  Find the first textbox that has some value
            for (var i = 0; i < allTextboxes.length; i++) {
                if (allTextboxes[i].value.trim() !== "") {
                    value = allTextboxes[i].value.trim();
                    break;
                }
            }
            // If no textbox has value → do nothing
            if (value === "") {
                alert("Please fill batch size in at least one textbox first.");
                return;
            }

            //  Copy the found value to all textboxes
            for (var j = 0; j < allTextboxes.length; j++) {
                allTextboxes[j].value = value;
            }
        }

        function ValidateFormFields() {

            if (!isSelected("<%=ddlProject.ClientID %>", "Project")) return false;

            // NEW: Skip course validation if Select All Courses is checked
            var chkAll = document.getElementById("<%=chkAllCourses.ClientID %>").checked;
            if (!chkAll) {
                if (!isSelected("<%=ddlCourse.ClientID %>", "Course Name"))
                    return false;
            }

            // At least one centre must be selected
            var centreSelected = false;
            $('input[id*="<%=rptCentres.ClientID %>"][type=checkbox]').each(function () {
                if ($(this).is(':checked')) {
                    centreSelected = true;
                }
            });

            if (!centreSelected) {
                alert("Please select at least one Centre.");
                return false;
            }



            // For selected centres, check student count
            var allCountsValid = true;

            $('#<%=rptCentres.ClientID %> tr').each(function () {
                var chk = $(this).find('input[type=checkbox]');
                var txt = $(this).find('input[type=text]');

                if (chk.length > 0 && chk.is(':checked')) {

                    var val = $.trim(txt.val());
                    var num = Number(val);

                    if (
                        val === "" ||           
                        isNaN(num) ||           
                        num <= 0 ||             
                        !Number.isInteger(num)  
                    ) {
                        alert("Please enter a valid Student Count for selected Centre(s).");
                        allCountsValid = false;
                        return false; 
                    }
                }
            });

            if (!allCountsValid) return false;


            if (!isBlank("<%=txtEffectiveFrom.ClientID %>", "Effective from cannot be left blank ")) return false;

            return true;
        }

        var dtgp = "<%= gvMain.ClientID %>"
        function CheckAll(Sender, CheckBoxName) {
            CheckUncheckAll(dtgp, Sender, CheckBoxName)
        }
        function PerformAction(obj, tableid) {
            document.getElementById("<%=hfActionID.ClientID %>").value = obj.id.split("_")[1];
            ShowHideMenu(obj, tableid);
        }
    </script>

    <asp:MultiView ID="mltvTab" runat="server" ActiveViewIndex="0">
        <asp:View ID="List" runat="server">
            <asp:Label ID="lblExpired" runat="server"
                Visible="false"
                ForeColor="Red"
               
                Font-Size="Medium"
                Text="Records with EffectiveTo date less than Present date are expired records and cannot be edited.">
            </asp:Label>
            <br />
            <asp:Label ID="LabelBatchNew" runat="server"
                Visible="false"
                ForeColor="Red"
           
                Font-Size="Medium"
                Text="New Batch Size for Existing Project - Course - Centre can be defined only after expiry of Existing Record(EffectiveTo date is earlier than today).">
            </asp:Label>
            <div id="divGrid" runat="server">
                <asp:UpdatePanel EnableViewState="true" ID="uPnlGrid" UpdateMode="Conditional" runat="server">
                    <ContentTemplate>
                        <table id="popup" clientidmode="Static" runat="server" cellpadding="2" cellspacing="0"
                            class="ActionPopup" style="width: 100px; height: 40px;">
                            <tr>
                                <td align="left">
                                    <%--<asp:LinkButton ID="lbDelteteOne" OnClientClick="return ConfirmAction('Are you sure you want to delete this record!');"
                                     runat="server" Text="Delete" ToolTip="click to delete this record" SkinID="lnkbtnAction"
                                     OnClick="PerformPopupAction"></asp:LinkButton>--%>
                                </td>
                            </tr>
                        </table>
                        <asp:GridView ID="gvMain" runat="server" DataKeyNames="ID"
                            AllowSorting="True"
                            OnSorting="gvMain_Sorting"
                            OnRowDataBound="gvMain_RowDataBound"
                            AutoGenerateColumns="False" Width="100%">
                            <Columns>
                                <%-- Serial Number --%>
                                <asp:BoundField DataField="SNo" HeaderText="#" ReadOnly="true">
                                    <ItemStyle HorizontalAlign="Right" />
                                    <HeaderStyle Width="5%" />
                                </asp:BoundField>

                                <%-- Project --%>
                                <asp:HyperLinkField
                                    DataNavigateUrlFields="ID"
                                    DataNavigateUrlFormatString="CentreWiseBatchSize.aspx?Key={0}"
                                    DataTextField="ProjectName"
                                    HeaderText="Project"
                                    SortExpression="ProjectName">
                                    <HeaderStyle Width="20%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:HyperLinkField>

                                <%-- Course --%>
                                <asp:HyperLinkField
                                    DataNavigateUrlFields="ID"
                                    DataNavigateUrlFormatString="CentreWiseBatchSize.aspx?Key={0}"
                                    DataTextField="CourseName"
                                    HeaderText="Course"
                                    SortExpression="CourseName">
                                    <HeaderStyle Width="20%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:HyperLinkField>

                                <%-- Centre --%>
                                <asp:HyperLinkField
                                    DataNavigateUrlFields="ID"
                                    DataNavigateUrlFormatString="CentreWiseBatchSize.aspx?Key={0}"
                                    DataTextField="CentreName"
                                    HeaderText="Centre"
                                    SortExpression="CentreName">
                                    <HeaderStyle Width="20%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:HyperLinkField>

                                <%-- Batch Size --%>
                                <asp:HyperLinkField
                                    DataNavigateUrlFields="ID"
                                    DataNavigateUrlFormatString="CentreWiseBatchSize.aspx?Key={0}"
                                    DataTextField="BatchSize"
                                    HeaderText="Batch Size"
                                    SortExpression="BatchSize">
                                    <HeaderStyle Width="10%" />
                                    <ItemStyle HorizontalAlign="Right" />
                                </asp:HyperLinkField>

                                <%-- Effective From --%>
                                <asp:BoundField DataField="EffectiveFrom" HeaderText="Effective From"
                                    SortExpression="EffectiveFrom" DataFormatString="{0:yyyy-MM-dd}">
                                    <HeaderStyle Width="12%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:BoundField>

                                <%-- Effective To --%>
                                <asp:BoundField DataField="EffectiveTo" HeaderText="Effective To"
                                    SortExpression="EffectiveTo" DataFormatString="{0:yyyy-MM-dd}">
                                    <HeaderStyle Width="13%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:BoundField>
                            </Columns>

                            <PagerSettings Visible="False" />
                        </asp:GridView>

                        <asp:HiddenField ID="hfActionID" runat="server" Value="" />
                        <asp:HiddenField ID="hfcode" runat="server" />
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>
            <div id="divNavigation" runat="server">
                <asp:UpdatePanel RenderMode="Inline" ID="uPnlNavigation" UpdateMode="Conditional"
                    runat="server">
                    <ContentTemplate>
                        <uc3:PagingBar ID="PagingBar1" runat="server" OnPageIndexChanged="PageIndexChanged" />
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>
        </asp:View>
        <asp:View ID="New" runat="server">
            <asp:Label ID="lblErrorMsg" runat="server" ForeColor="Red" EnableViewState="false" />
            <asp:Label ID="lblBatchTotal" runat="server"
                Text=" Note: Batch Size = Total Student Count in a Centre batch" ForeColor="Red"
                Font-Bold="true">
            </asp:Label>
            <table class="sample2" cellpadding="2" cellspacing="0" width="100%">
                <%-- Project Selection --%>
                <tr>
                    <td>
                        <asp:Label ID="lblProject" runat="server" Text="Project *"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlProject" runat="server" Width="250px" AutoPostBack="true"
                            OnSelectedIndexChanged="ddlProject_SelectedIndexChanged">
                        </asp:DropDownList>
                    </td>
                </tr>

                <%-- Course Selection --%>
                <tr>
                    <td>
                        <asp:Label ID="lblCourse" runat="server" Text="Course *"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlCourse" runat="server" Width="250px" AutoPostBack="true"
                            OnSelectedIndexChanged="ddlCourse_SelectedIndexChanged">
                        </asp:DropDownList>
                        <br />
                        <asp:CheckBox ID="chkAllCourses" runat="server" Text="Select All Courses" AutoPostBack="true"
                            OnCheckedChanged="chkAllCourses_CheckedChanged" />
                        <asp:HiddenField ID="hfAllCourses" runat="server" />
                        <br />
                        <asp:Label ID="lblNoCentres" runat="server" ForeColor="Red" Visible="False"></asp:Label>
                    </td>
                </tr>

                <%-- Centre Selection (Checkbox List + Student Count) --%>
                <tr>
                    <td valign="top">
                        <asp:Label ID="lblCentre" runat="server" Text="Centre(s) *"></asp:Label>
                    </td>
                    <td>
                        <asp:Panel ID="pnlCentres" runat="server" Width="100%" ScrollBars="Vertical" Height="150px"
                            BorderColor="#CCCCCC" BorderWidth="1px" Style="padding: 5px;">
                            <asp:Repeater ID="rptCentres" runat="server">
                                <HeaderTemplate>
                                    <table width="100%" cellpadding="2" cellspacing="0">
                                </HeaderTemplate>

                                <ItemTemplate>
                                    <tr>
                                        <td style="width: 50%">
                                            <asp:CheckBox ID="chkCentre" runat="server" Text='<%# Eval("CentreName") + " - " + Eval("CourseName") %>' />
                                        </td>
                                        <td style="width: 50%; text-align: right;">
                                            <asp:TextBox ID="txtStudentCount" runat="server" Width="80px"
                                                Text='<%# Eval("StudentCount") %>' placeholder="Batch Size"></asp:TextBox>
                                        </td>

                                        <!--  HiddenField -->
                                        <asp:HiddenField ID="hdnCentreID" runat="server" Value='<%# Eval("CentreID") %>' />
                                        <asp:HiddenField ID="hdnCourseID" runat="server" Value='<%# Eval("CourseID") %>' />
                                    </tr>
                                </ItemTemplate>

                                <FooterTemplate>
                                    </table>
                                </FooterTemplate>
                            </asp:Repeater>

                            <%--                            modified Repeater--%>
                            <%--<asp:Repeater ID="rptCentres" runat="server">
                                <HeaderTemplate>
                                    <table width="100%" cellpadding="2" cellspacing="0">
                                </HeaderTemplate>--%>

                            <%--  <ItemTemplate>
                                    <tr>
                                        <td style="width: 50%">--%>
                            <%--                                            <asp:CheckBox ID="chkCentre" runat="server"--%>
                            <%--Text='<%# Eval("CentreName") %>'--%>
                            <%--Text='<%# Eval("CentreName") + " - " + Eval("CourseName") %>'--%>
                            <%--Checked='<%# Convert.ToInt32(Eval("StudentCount") ?? 0) > 0 %>' />--%>
                            <%--                                        </td>--%>

                            <%--<td style="width: 50%; text-align: right;">--%>
                            <%-- <asp:TextBox ID="txtStudentCount" runat="server" Width="80px"--%>
                            <%--Text='<%# Eval("StudentCount") ?? "0" %>'--%>
                            <%-- placeholder="Batch Size"></asp:TextBox>--%>
                            <%--</td>--%>

                            <%--<asp:HiddenField ID="hdnCentreID" runat="server"--%>
                            <%--                                            Value='<%# Eval("CentreID") %>' />--%>
                            <%--</tr>--%>
                            <%--</ItemTemplate>

                                <FooterTemplate>
                                    </table>
                                </FooterTemplate>
                            </asp:Repeater>--%>
                        </asp:Panel>
                        <br />
                        <asp:Button ID="btnSelectAllCentres" runat="server" Text="Select All"
                            OnClick="btnSelectAllCentres_Click" />
                        <asp:Button ID="btnDeselectAllCentres" runat="server" Text="Deselect All"
                            OnClick="btnDeselectAllCentres_Click" />
                        <asp:Button ID="btnFillBatchSizeForAll" runat="server" Text="Fill Same Batch Size"
                            OnClientClick="copyValueToAll()" />


                    </td>
                </tr>

                <%-- Effective From --%>
                <tr>
                    <td>
                        <asp:Label ID="lblEffectiveFrom" runat="server" Text="Effective From *"></asp:Label>
                    </td>
                    <td>
                        <asp:TextBox ID="txtEffectiveFrom" runat="server" Width="150px"></asp:TextBox>
                        <asp:CalendarExtender ID="calFrom" runat="server" TargetControlID="txtEffectiveFrom"
                            Format="yyyy-MM-dd">
                        </asp:CalendarExtender>
                    </td>
                </tr>

                <%-- Effective To --%>
                <tr>
                    <td>
                        <asp:Label ID="lblEffectiveTo" runat="server" Text="Effective To *"></asp:Label>
                    </td>
                    <td>
                        <asp:TextBox ID="txtEffectiveTo" runat="server" Width="150px"></asp:TextBox>
                        <asp:CalendarExtender ID="calTo" runat="server" TargetControlID="txtEffectiveTo"
                            Format="yyyy-MM-dd">
                        </asp:CalendarExtender>
                    </td>
                </tr>
            </table>

            <div style="text-align: right; margin-top: 10px">
                <asp:Button ID="btnSave" runat="server" Text="Save"
                    OnClientClick="return ValidateFormFields();" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancel" OnClick="btnCancel_Click" />
            </div>
        </asp:View>

    </asp:MultiView>
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
