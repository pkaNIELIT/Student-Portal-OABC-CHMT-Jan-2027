<%@ Page Title="CHMT Re-Totaling & Disclosure Marks Approval" Language="C#" MasterPageFile="~/MasterPages/FullInfo.master"
    AutoEventWireup="true" CodeFile="CHMT_PostExamMarksApproval.aspx.cs" Inherits="HO_CHMT_PostExamMarksApproval" Debug="true"
    EnableViewState="true" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" Runat="Server">
    <style type="text/css">
        .sample3 th, table.sample3 th, tr.head1 th, .head1 th {
            height: auto !important;
            padding-top: 6px !important;
            padding-bottom: 6px !important;
            vertical-align: middle !important;
            white-space: nowrap !important;
            font-size: 11px !important;
        }
        .sample3 td {
            font-size: 11px !important;
            padding: 4px 5px !important;
        }
        .sample2 select {
            width: 96% !important;
        }
        .grid-scroll-wrapper {
            width: 980px !important;
            max-width: 980px !important;
            overflow-x: auto !important;
            display: block !important;
            margin-top: 10px;
            margin-bottom: 10px;
            border: 1px solid #ccc;
            background-color: #ffffff;
        }
        .grid-scroll-wrapper table {
            min-width: 1400px !important;
        }
    </style>
    <script type="text/javascript">
        function SelectAllCheckboxes(chk) {
            var grid = document.getElementById('<%= gvApproval.ClientID %>');
            if (grid) {
                var checkboxes = grid.getElementsByTagName("input");
                for (var i = 0; i < checkboxes.length; i++) {
                    if (checkboxes[i].type == "checkbox" && checkboxes[i].id != chk.id && !checkboxes[i].disabled) {
                        checkboxes[i].checked = chk.checked;
                    }
                }
            }
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" Runat="Server">
    <asp:Label ID="lblHeading" Text="CHMT Post-Exam Re-Totaling & Disclosure Marks Approval" runat="server">
    </asp:Label>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphBreadScrum" Runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphContents" Runat="Server">
    <div style="padding: 10px;">
        <table class="head" width="100%">
            <tr>
                <td style="font-weight: bold; font-size: 14px; color: #333;">
                    CHMT Post-Exam Re-Totaling & Disclosure Marks Approval
                </td>
            </tr>
        </table>
        <br />

        <!-- Filter Panel -->
        <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
            <tr>
                <td style="width: 33%;">
                    <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="Course Category"></asp:Label>
                </td>
                <td style="width: 33%;">
                    <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Course Name"></asp:Label>
                </td>
                <td style="width: 34%;">
                    <asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Application Type"></asp:Label>
                </td>
            </tr>
            <tr class="even">
                <td>
                    <asp:DropDownList ID="ddlCourseCategory" runat="server" Height="22px" SkinID="ddl250" Enabled="false">
                    </asp:DropDownList>
                </td>
                <td>
                    <asp:DropDownList ID="ddlCourse" runat="server" Height="22px" SkinID="ddl250">
                    </asp:DropDownList>
                </td>
                <td>
                    <asp:DropDownList ID="ddlApplicationType" runat="server" Height="22px" SkinID="ddl250">
                    </asp:DropDownList>
                </td>
            </tr>
            <tr>
                <td>
                    <asp:Label ID="Label4" runat="server" SkinID="CaptionLabel" Text="Exam Year"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="Label5" runat="server" SkinID="CaptionLabel" Text="Exam Month"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="Label6" runat="server" SkinID="CaptionLabel" Text="Approval Status Filter"></asp:Label>
                </td>
            </tr>
            <tr class="even">
                <td>
                    <asp:DropDownList ID="ddlExamYear" runat="server" Height="22px" SkinID="ddl250">
                    </asp:DropDownList>
                </td>
                <td>
                    <asp:DropDownList ID="ddlExamMonth" runat="server" Height="22px" SkinID="ddl250">
                    </asp:DropDownList>
                </td>
                <td>
                    <asp:DropDownList ID="ddlStatusFilter" runat="server" Height="22px" SkinID="ddl250">
                        <asp:ListItem Value="-1">-- All Statuses --</asp:ListItem>
                        <asp:ListItem Value="1" Selected="True">Awaiting Approval</asp:ListItem>
                        <asp:ListItem Value="2">Finalized / Approved</asp:ListItem>
                        <asp:ListItem Value="3">Revision Needed</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
        </table>

        <div style="text-align: right; margin-top: 10px; margin-bottom: 10px;">
            <asp:Button ID="btnSearch" runat="server" Text="Search Applications" OnClick="btnSearch_Click" />
            <asp:Button ID="btnPrintPdf" runat="server" Text="Download Final PDF Report" OnClick="btnPrintPdf_Click" Style="margin-left: 10px;" />
        </div>

        <!-- Notification Label -->
        <div style="margin-top: 10px; margin-bottom: 10px;">
            <asp:Label ID="lblMsg" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
        </div>

        <!-- GridView for Higher Authority Approval -->
        <div class="grid-scroll-wrapper">
            <asp:GridView ID="gvApproval" runat="server" AutoGenerateColumns="False"
                DataKeyNames="EditLogID,DetailID,PostExamAppID,CandidateID,ModuleID,ExamID,CourseID,CreatedOn" CssClass="sample3" Width="100%" CellPadding="4"
                EmptyDataText="No marks modification requests found matching the selected filters.">
                <HeaderStyle CssClass="head1" Wrap="false" />
                <AlternatingRowStyle CssClass="gdalternate1" />
                <RowStyle CssClass="gdrow1" />
                <Columns>
                    <asp:TemplateField HeaderText="S.No." ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <%# Container.DataItemIndex + 1 %>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:BoundField DataField="ApplNumber" HeaderText="App No." ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />
                    <asp:BoundField DataField="RegistrationNumber" HeaderText="Registration No." ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />
                    <asp:BoundField DataField="CandidateName" HeaderText="Candidate Name" HeaderStyle-Wrap="false" ItemStyle-Wrap="false" />
                    <asp:BoundField DataField="ModuleName" HeaderText="Module Name / Code" HeaderStyle-Wrap="false" />

                    <asp:BoundField DataField="OldTheoryMarks" HeaderText="Old Theory (100)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="NewTheoryMarks" HeaderText="New Theory (100)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#1a365d" />
                    <asp:BoundField DataField="PracticalMarks" HeaderText="Practical (100)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="OldObj" HeaderText="Old Theory (60%)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="NewObj" HeaderText="New Theory (60%)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="CurrentDesc" HeaderText="Practical (40%)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="GraceMarks" HeaderText="Grace Marks" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="OldTotal" HeaderText="Old Total" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="NewTotal" HeaderText="New Total" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" ItemStyle-Font-Bold="true" />
                    <asp:BoundField DataField="OldGrade" HeaderText="Old Grade" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="NewGrade" HeaderText="New Grade" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" ItemStyle-Font-Bold="true" />

                    <asp:TemplateField HeaderText="Changed Status" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <asp:Label ID="lblIsChanged" runat="server" Text='<%# Convert.ToBoolean(Eval("IsMarksChanged")) ? "YES" : "NO" %>'
                                Font-Bold="true" ForeColor='<%# Convert.ToBoolean(Eval("IsMarksChanged")) ? System.Drawing.Color.Red : System.Drawing.Color.Green %>'></asp:Label>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:BoundField DataField="Remarks" HeaderText="Operator Remarks" HeaderStyle-Wrap="false" />

                    <asp:TemplateField HeaderText="Authority Remarks" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <asp:TextBox ID="txtAuthorityRemarks" runat="server" Width="140px" Text='<%# Eval("HigherAuthorityRemarks") %>'
                                Enabled='<%# Convert.ToInt32(Eval("ApprovalStatusID")) == 1 %>'
                                Placeholder="Approval / Revision remarks"></asp:TextBox>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Approval Status" HeaderStyle-Wrap="false" ItemStyle-HorizontalAlign="Center">
                        <ItemTemplate>
                            <asp:Label ID="lblApprovalStatus" runat="server" Text='<%# Eval("ApprovalStatusName") %>'
                                Font-Bold="true" ForeColor='<%# Convert.ToInt32(Eval("ApprovalStatusID")) == 3 ? System.Drawing.Color.Red : (Convert.ToInt32(Eval("ApprovalStatusID")) == 2 ? System.Drawing.Color.Green : System.Drawing.Color.DarkOrange) %>'></asp:Label>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <HeaderTemplate>
                            <input type="checkbox" id="chkSelectAll" onclick="SelectAllCheckboxes(this);" title="Select All" />
                        </HeaderTemplate>
                        <ItemTemplate>
                            <asp:CheckBox ID="chkSelect" runat="server" Enabled='<%# Convert.ToInt32(Eval("ApprovalStatusID")) == 1 %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataRowStyle ForeColor="#718096" HorizontalAlign="Center" />
            </asp:GridView>
        </div>

        <!-- Action Buttons -->
        <div style="margin-top: 15px; margin-bottom: 20px; text-align: right;" id="divActions" runat="server" visible="false">
            <asp:Label ID="lblApprovalDate" runat="server" Text="Approval Date:" Font-Bold="true" Style="margin-right: 5px;"></asp:Label>
            <asp:TextBox ID="txtApprovalDate" runat="server" TextMode="Date" Width="140px" Style="margin-right: 15px;"></asp:TextBox>
            <asp:Button ID="btnApprove" runat="server" Text="Approve Selected Applications" OnClick="btnApprove_Click"
                OnClientClick="return confirm('Are you sure you want to APPROVE the selected application(s)? This will permanently update the main exam results table.');" />
            <asp:Button ID="btnReject" runat="server" Text="Send Back for Revision" OnClick="btnReject_Click" Style="margin-left: 10px;"
                OnClientClick="return confirm('Are you sure you want to SEND BACK the selected application(s) for revision?');" />
        </div>
    </div>
</asp:Content>
