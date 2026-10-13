<%@ Page Title="CHMT Re-Totaling & Disclosure Marks Edit" Language="C#" MasterPageFile="~/MasterPages/FullInfo.master"
    AutoEventWireup="true" CodeFile="CHMT_PostExamMarksEdit.aspx.cs" Inherits="HO_CHMT_PostExamMarksEdit" Debug="true"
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
                height: 24px !important;
                font-size: 12px !important;
                box-sizing: border-box !important;
            }
            .grid-scroll-wrapper {
                width: 980px !important;
                max-width: 980px !important;
                overflow-x: auto !important;
                display: block !important;
                border: 1px solid #cccccc;
                background-color: #ffffff;
                margin-top: 10px;
            }
        </style>
        <script type="text/javascript">
            function SelectAllCheckboxes(headerChk) {
                var gv = document.getElementById('<%= gvMarks.ClientID %>');
                if (!gv) return;
                var inputs = gv.getElementsByTagName("input");
                var autoFilledCount = 0;
                for (var i = 0; i < inputs.length; i++) {
                    if (inputs[i].type == "checkbox" && inputs[i] != headerChk && !inputs[i].disabled) {
                        inputs[i].checked = headerChk.checked;
                        if (headerChk.checked) {
                            if (AutoFillIfEmpty(inputs[i])) {
                                autoFilledCount++;
                            }
                        }
                    }
                }
                if (headerChk.checked && autoFilledCount > 0) {
                    alert(autoFilledCount + " candidate application(s) had no manual marks entered. Old theory marks (out of 100) and default remark have been inserted automatically.");
                }
            }

            function OnCandidateCheckChanged(chk) {
                if (!chk || !chk.checked) return;
                var row = chk.closest ? chk.closest("tr") : chk.parentNode.parentNode;
                if (!row) return;

                var txtMarks = row.querySelector("input[type='text'][id*='txtNewTheoryMarks']");
                var lblOrig = row.querySelector("span[id*='lblOrigTheory']");
                var txtRemarks = row.querySelector("input[type='text'][id*='txtRemarks']");

                if (txtMarks && (!txtMarks.value || txtMarks.value.trim() === "")) {
                    var origVal = lblOrig ? (lblOrig.innerText || lblOrig.textContent || "0").trim() : "0";
                    var parsedVal = parseFloat(origVal);
                    if (!isNaN(parsedVal)) {
                        txtMarks.value = parsedVal.toFixed(2);
                    } else {
                        txtMarks.value = origVal;
                    }

                    if (txtRemarks && (!txtRemarks.value || txtRemarks.value.trim() === "")) {
                        txtRemarks.value = "No marks were entered for this candidate manually";
                    }

                    var cells = row.getElementsByTagName("td");
                    var candidateInfo = "";
                    if (cells && cells.length > 3) {
                        candidateInfo = (cells[3].innerText || cells[3].textContent || "").trim();
                    }

                    var msg = "No new theory marks were entered manually";
                    if (candidateInfo !== "") {
                        msg += " for Candidate: " + candidateInfo;
                    }
                    msg += ".\nOld theory marks out of 100 (" + txtMarks.value + ") have been automatically inserted with remark: 'No marks were entered for this candidate manually'.";

                    alert(msg);
                }
            }

            function AutoFillIfEmpty(chk) {
                var row = chk.closest ? chk.closest("tr") : chk.parentNode.parentNode;
                if (!row) return false;
                var txtMarks = row.querySelector("input[type='text'][id*='txtNewTheoryMarks']");
                var lblOrig = row.querySelector("span[id*='lblOrigTheory']");
                var txtRemarks = row.querySelector("input[type='text'][id*='txtRemarks']");

                if (txtMarks && (!txtMarks.value || txtMarks.value.trim() === "")) {
                    var origVal = lblOrig ? (lblOrig.innerText || lblOrig.textContent || "0").trim() : "0";
                    var parsedVal = parseFloat(origVal);
                    if (!isNaN(parsedVal)) {
                        txtMarks.value = parsedVal.toFixed(2);
                    } else {
                        txtMarks.value = origVal;
                    }

                    if (txtRemarks && (!txtRemarks.value || txtRemarks.value.trim() === "")) {
                        txtRemarks.value = "No marks were entered for this candidate manually";
                    }
                    return true;
                }
                return false;
            }

            function formatTwoDecimals(input) {
                if (!input || input.value.trim() === "") return;
                var val = parseFloat(input.value);
                if (isNaN(val) || val < 0 || val > 100) {
                    alert("Invalid Marks! Please enter a numeric value between 0.00 and 100.00.");
                    input.value = "0.00";
                    setTimeout(function() { input.focus(); }, 10);
                    return false;
                }
                input.value = val.toFixed(2);
            }

            function ConfirmSaveMarks() {
                var gv = document.getElementById('<%= gvMarks.ClientID %>');
                if (!gv) return false;
                var rows = gv.getElementsByTagName("tr");
                var selectedCount = 0;
                var emptyMarksCount = 0;

                for (var i = 1; i < rows.length; i++) {
                    var chk = rows[i].querySelector("input[type='checkbox'][id*='chkSelect']");
                    if (chk && chk.checked && !chk.disabled) {
                        selectedCount++;
                        var txt = rows[i].querySelector("input[type='text'][id*='txtNewTheoryMarks']");
                        if (!txt || txt.value.trim() === "") {
                            emptyMarksCount++;
                        }
                    }
                }

                if (selectedCount === 0) {
                    alert("Please select at least one application to update.");
                    return false;
                }

                if (emptyMarksCount > 0) {
                    return confirm("For all selected candidates with no manual marks entered, old theory marks will be auto-inserted. Do you want to proceed?");
                }

                return confirm("Are you sure you want to update marks for the selected candidates?");
            }
        </script>
    </asp:Content>

    <asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" Runat="Server">
        <asp:Label ID="lblHeading" Text="CHMT Re-Totaling & Disclosure Marks Editing (Head Office)" runat="server">
        </asp:Label>
    </asp:Content>

    <asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" Runat="Server">
    </asp:Content>

    <asp:Content ID="Content5" ContentPlaceHolderID="cphContents" Runat="Server">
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
                    <asp:Label ID="Label6" runat="server" SkinID="CaptionLabel" Text="Marks Status Filter"></asp:Label>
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
                    <asp:DropDownList ID="ddlMarksChangedFilter" runat="server" Height="22px" SkinID="ddl250">
                        <asp:ListItem Value="-1" Selected="True">-- All Statuses --</asp:ListItem>
                        <asp:ListItem Value="0">Fresh Applications</asp:ListItem>
                        <asp:ListItem Value="1">Awaiting Approval</asp:ListItem>
                        <asp:ListItem Value="2">Finalized / Approved</asp:ListItem>
                        <asp:ListItem Value="3">Revision Needed</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
        </table>

        <div style="text-align: right; margin-top: 10px; margin-bottom: 10px;">
            <asp:Button ID="btnSearch" runat="server" Text="Search Applications" OnClick="btnSearch_Click" />
            <asp:Button ID="btnPrintPdf" runat="server" Text="Download PDF Report" OnClick="btnPrintPdf_Click" Style="margin-left: 10px;" />
        </div>

        <!-- Notification Label -->
        <div style="margin-top: 10px; margin-bottom: 10px;">
            <asp:Label ID="lblMsg" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
        </div>

        <!-- GridView for Marks Editing -->
        <div class="grid-scroll-wrapper">
            <asp:GridView ID="gvMarks" runat="server" AutoGenerateColumns="False"
                DataKeyNames="DetailID,PostExamAppID,CandidateID,ModuleID,ExamID,CourseID" CssClass="sample3" Width="100%" CellPadding="4"
                EmptyDataText="No paid Re-Totaling / Disclosure applications found matching the selected filters.">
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

                    <asp:TemplateField HeaderText="Old Theory (100)" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <asp:Label ID="lblOrigTheory" runat="server" Text='<%# Eval("OrigTheoryMarks") %>'></asp:Label>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Practical (100)" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <asp:Label ID="lblPracticalMarks" runat="server" Text='<%# Eval("PracticalMarks") %>'></asp:Label>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:BoundField DataField="OldObj" HeaderText="Old Theory (60%)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="CurrentObj" HeaderText="New Theory (60%)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="CurrentDesc" HeaderText="Practical (40%)" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:TemplateField HeaderText="Grace Marks" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <asp:Label ID="lblGraceMarks" runat="server" Text='<%# Eval("GraceMarks", "{0:F2}") %>'></asp:Label>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="OldTotal" HeaderText="Old Total" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="CurrentTotal" HeaderText="New Total" ItemStyle-HorizontalAlign="Center" DataFormatString="{0:F2}" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="OldGrade" HeaderText="Old Grade" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" />
                    <asp:BoundField DataField="NewGrade" HeaderText="New Grade" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false" />

                    <asp:TemplateField HeaderText="Approval Status" HeaderStyle-Wrap="false" ItemStyle-HorizontalAlign="Center">
                        <ItemTemplate>
                            <asp:Label ID="lblApprovalStatus" runat="server" Text='<%# Eval("ApprovalStatusName") %>'
                                Font-Bold="true" ForeColor='<%# Convert.ToInt32(Eval("ApprovalStatusID")) == 3 ? System.Drawing.Color.Red : (Convert.ToInt32(Eval("ApprovalStatusID")) == 2 ? System.Drawing.Color.Green : (Convert.ToInt32(Eval("ApprovalStatusID")) == 1 ? System.Drawing.Color.DarkOrange : System.Drawing.Color.Gray)) %>'></asp:Label>
                            <asp:Panel ID="pnlAuthorityRemarks" runat="server" Visible='<%# !string.IsNullOrEmpty(Eval("HigherAuthorityRemarks").ToString()) %>'>
                                <br /><small style="color: #c53030;"><strong>Remark:</strong> <%# Eval("HigherAuthorityRemarks") %></small>
                            </asp:Panel>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Remarks" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <asp:TextBox ID="txtRemarks" runat="server" Width="130px" Text='<%# Eval("Remarks") %>'
                                Enabled='<%# Convert.ToInt32(Eval("IsAlreadyUpdated")) == 0 %>'
                                Placeholder="Optional remarks"></asp:TextBox>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="New Theory (100)" ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <ItemTemplate>
                            <asp:TextBox ID="txtNewTheoryMarks" runat="server" Text='<%# Eval("NewTheoryMarksText") %>'
                                Width="70px" Style="text-align: center;" Placeholder="0.00"
                                Enabled='<%# Convert.ToInt32(Eval("IsAlreadyUpdated")) == 0 %>'
                                onblur="formatTwoDecimals(this);"></asp:TextBox>
                            <asp:RegularExpressionValidator ID="revMarks" runat="server" ControlToValidate="txtNewTheoryMarks"
                                ValidationExpression="^(100(\.00)?|([0-9]{1,2})(\.[0-9]{1,2})?)$"
                                ErrorMessage="0.00 - 100.00 only" ForeColor="Red" Display="Dynamic" Font-Size="11px"></asp:RegularExpressionValidator>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField ItemStyle-HorizontalAlign="Center" HeaderStyle-Wrap="false">
                        <HeaderTemplate>
                            <input type="checkbox" id="chkSelectAll" onclick="SelectAllCheckboxes(this);" title="Select All" />
                        </HeaderTemplate>
                        <ItemTemplate>
                            <asp:CheckBox ID="chkSelect" runat="server" Enabled='<%# Convert.ToInt32(Eval("IsAlreadyUpdated")) == 0 %>' onclick="OnCandidateCheckChanged(this);" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataRowStyle ForeColor="#718096" HorizontalAlign="Center" />
            </asp:GridView>
        </div>

        <div style="margin-top: 15px; margin-bottom: 20px; text-align: right;" id="divSave" runat="server" visible="false">
            <asp:Button ID="btnSave" runat="server" Text="Update & Save Marks" OnClick="btnSave_Click"
                OnClientClick="return ConfirmSaveMarks();" />
        </div>
    </asp:Content>