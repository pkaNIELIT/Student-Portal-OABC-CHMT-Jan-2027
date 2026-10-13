<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true" CodeFile="NSQFMarksEntryByRC.aspx.cs" Inherits="HO_NSQFResultProcessing_RC" %>

<%@ Register Src="../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        .mt-3 {
        }

        #divGrid {
            text-align: right;
        }

        .auto-style1 {
            text-align: left;
        }

        .auto-style3 {
            height: 29px;
        }
    </style>
        
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    NSQF Module-Wise Marks Entry 
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <script type="text/javascript">

        //document.addEventListener("DOMContentLoaded", function () {}); // page load

       

        function validateMarksEntry(ddl) {
            var row = ddl.closest("tr");
            var txtMarks = row.querySelector("input[type='text']");
            var checkbox = row.querySelector("input[type='checkbox']");

            // Fetch maxMarks and passingMarks from data attributes
            var maxMarks = parseInt(row.getAttribute("data-max-marks"), 10);
            var passingMarks = parseInt(row.getAttribute("data-passing-marks"), 10);

            // Ensure values are valid
            if (isNaN(maxMarks) || maxMarks <= 0) {
                console.error("Invalid maxMarks: " + maxMarks);
                maxMarks = 0; // Default to 0 if invalid
            }
            if (isNaN(passingMarks) || passingMarks < 0) {
                console.error("Invalid passingMarks: " + passingMarks);
                passingMarks = 0; // Default to 0 if invalid
            }

            var selectedValue = ddl.value;

            if (selectedValue === "Pass") {
                debugger;
                //alert("pass")
                txtMarks.setAttribute("min", passingMarks);
                txtMarks.setAttribute("max", maxMarks);
                txtMarks.disabled = false;
                txtMarks.placeholder = "" + passingMarks + " - " + maxMarks;
                checkbox.disabled = false;
                let failMarks = txtMarks.value;
                if (passingMarks > failMarks && failMarks !="")
                {
                    alert("Please enter marks between " + passingMarks + " and " + maxMarks);
                    txtMarks.value = "";
                }
                
            }
            else if (selectedValue === "Fail") {
                
                txtMarks.setAttribute("min", 0);
                txtMarks.setAttribute("max", passingMarks - 1);
                txtMarks.disabled = false;
                txtMarks.placeholder = "0 - " + (passingMarks - 1);
                checkbox.disabled = false;
                let Marks = txtMarks.value;
                if (Marks > passingMarks - 1)
                {
                    let maxMarks = passingMarks - 1
                    alert("Please enter marks between " + 0 + " and " + maxMarks);
                    txtMarks.value="";
                }
            }
            else if (selectedValue === "Absent") {
                txtMarks.value = ""; // Clear value
                txtMarks.disabled = true;
                txtMarks.placeholder = "No marks allowed";
                checkbox.disabled = false;
            }
            else {
                txtMarks.disabled = true;
                txtMarks.placeholder = "";
                checkbox.disabled = true
                txtMarks.value = ""
                checkbox.checked = false
               // txtMarks.placeholder = "Enter marks";
            }
        }

        document.addEventListener("blur", function (event) {
            if (event.target.matches("input[type='text']")) {
                var txtMarks = event.target;

                var min = parseInt(txtMarks.getAttribute("min"), 10) || 0;
                var max = parseInt(txtMarks.getAttribute("max"), 10) || 100;
                var value = txtMarks.value.trim(); // Get the entered value as a string

                if (value === "") {
                    return;
                }

                var numericValue = parseInt(value, 10);

                // Validate only if it's a valid number and out of range
                if (!isNaN(numericValue) && (numericValue < min || numericValue > max)) {
                    alert("Please enter marks between " + min + " and " + max);
                    txtMarks.value = "";
                }
            }
        }, true);

        function validateGrid() {
            var grid = document.getElementById('<%= grdData.ClientID %>');
            if (!grid) return true;

            var rows = grid.getElementsByTagName("tr");

            for (var i = 1; i < rows.length; i++) {
                var row = rows[i];

                var chkSelect = row.querySelector("input[type='checkbox']");
                var ddlResult = row.querySelector("select");
                var txtMarks = row.querySelector("input[type='text']");

                // if (!chkSelect || !ddlResult) continue;

                var resultValue = ddlResult.value.trim();
                var marksValue = txtMarks ? txtMarks.value.trim() : "";

                // === CASE 1: If result is "Absent" ===
                if (resultValue === "Absent") {
                    if (!chkSelect.checked) {
                        alert("Please check the checkbox for Absent result.");
                        chkSelect.focus();
                        return false;
                    }
                    // Do not check marks textbox
                }

                // === CASE 2: If result is "Pass" or "Fail" ===
                else if (resultValue === "Pass" || resultValue === "Fail") {
                    if (!chkSelect.checked) {
                        alert("Please check the checkbox for the entered result.");
                        chkSelect.focus();
                        return false;
                    }

                    if (txtMarks && !txtMarks.disabled && !txtMarks.readOnly && marksValue === "") {
                        alert("Please enter marks for the selected result.");
                        txtMarks.focus();
                        return false;
                    }
                }

                // === CASE 3: If result or marks is filled but checkbox is not checked ===
                else if ((resultValue !== "" || marksValue !== "") && !chkSelect.checked) {
                    alert("Please check the checkbox for the entered data.");
                    chkSelect.focus();
                    return false;
                }

                
            }

            var chkDeclaration = document.getElementById('<%= chkDeclaration.ClientID %>');
            if (!chkDeclaration.checked) {
                alert("Please confirm the declaration before saving.");
                chkDeclaration.focus();
                return false;
            }
            return true;
        }


    </script>

    <script type="text/javascript">
        function ShowLoader() {

            document.getElementById('<%= loader.ClientID %>').style.display = 'block';
            document.getElementById('panalLoader').style.pointerEvents = 'none';
            document.getElementById('panalLoader').style.opacity = '0.5';

            return true;
        }
    </script>
  

    <div id="panalLoader"  >
        <table align="center" class="sample3" border="0" cellpadding="0" cellspacing="0" width="977px" style="margin-bottom: 20px">
            <tr colspan="2" class="gdalternate1">
                <td colspan="2" class="auto-style1">
                    <asp:UpdatePanel ID="UpdatePanelMessage" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>
                            <asp:Label ID="lblMessage" runat="server" ForeColor="Red" CssClass="mt-2" Font-Bold="false" Font-Size="18px"></asp:Label>
                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="btnSave" EventName="Click" />
                        </Triggers>
                    </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdrow1">
                <td>
                    <asp:Label ID="lblRC" runat="server" SkinID="CaptionLabel" Text="Regional Centre &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                </td>
                <td>
                    <asp:UpdatePanel ID="UpdatePanel4" runat="server">
                        <ContentTemplate>
                            <asp:DropDownList ID="ddlRC" runat="server" Height="22px" Width="220px" AutoPostBack="true" SkinID="ddl250" OnSelectedIndexChanged="ddlRC_SelectedIndexChanged">
                                <asp:ListItem Value="0">--Select One--</asp:ListItem>
                            </asp:DropDownList>
                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="ddlRC" EventName="SelectedIndexChanged" />
                        </Triggers>
                    </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td class="auto-style3">
                    <asp:Label ID="lblExamMonth" runat="server" SkinID="CaptionLabel" Text="Exam Month "></asp:Label>
                </td>
                <td class="auto-style3">
                    <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                        <ContentTemplate>
                            <asp:DropDownList ID="ddlExamMonth" runat="server" Height="22px" AutoPostBack="true" EnableViewState="true" Width="220px" SkinID="ddl250" OnSelectedIndexChanged="ddlExamMonth_SelectedIndexChanged">
                                <asp:ListItem Value="0">--Select One--</asp:ListItem>
                            </asp:DropDownList>
                        </ContentTemplate>
                        <%-- <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="ddlRC" EventName="SelectedIndexChanged" />
                        </Triggers>--%>
                    </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdrow1">
                <td>
                    <asp:Label ID="lblExamYear" runat="server" SkinID="CaptionLabel" Text="Exam Year "></asp:Label>
                </td>
                <td>
                    <asp:UpdatePanel ID="UpdatePanel2" runat="server">
                        <ContentTemplate>
                            <asp:DropDownList ID="ddlExamYear" runat="server" Height="22px" Width="220px" AutoPostBack="true" EnableViewState="true" SkinID="ddl250" OnSelectedIndexChanged="ddlExamYear_SelectedIndexChanged">
                                <asp:ListItem Value="0">--Select One--</asp:ListItem>
                            </asp:DropDownList>
                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="ddlExamMonth" EventName="SelectedIndexChanged" />
                        </Triggers>
                    </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td>
                    <asp:Label ID="lblCourseName" runat="server" SkinID="CaptionLabel" Text="Course Name "></asp:Label>
                </td>
                <td>
                    <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                        <ContentTemplate>
                            <asp:DropDownList ID="ddlCourseName" runat="server" Height="22px" Width="220px" AutoPostBack="true" EnableViewState="true" SkinID="ddl250" OnSelectedIndexChanged="ddlCourseName_SelectedIndexChanged">
                                <asp:ListItem Value="0">--Select One--</asp:ListItem>
                            </asp:DropDownList>
                        </ContentTemplate>
                    </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdrow1">
                <td>
                    <asp:Label ID="lblInstituteName" runat="server" SkinID="CaptionLabel" Text="Institute Name "></asp:Label>
                </td>
                <td>
                    <asp:UpdatePanel ID="UpdatePanel5" runat="server">
                        <ContentTemplate>
                            <asp:DropDownList ID="ddlInstituteName" runat="server" Height="22px" Width="220px" AutoPostBack="true" EnableViewState="true" SkinID="ddl250">
                                <asp:ListItem Value="0">--Select One--</asp:ListItem>
                            </asp:DropDownList>
                        </ContentTemplate>
                    </asp:UpdatePanel>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td colspan="2" style="text-align: right">
                    <asp:Button ID="btnShow" runat="server" Text="Show Data" OnClick="btnShow_Click"  OnClientClick="return ShowLoader();"  Height="25px" Width="96px"/>
                </td>
            </tr>
        </table>
    </div>
    <div id="divGrid">
        <asp:Image runat="server" ID="loader" ImageUrl="~/images/loading.gif"  Style="display:none; position:absolute; left:250px; top:150px;" />

        <asp:UpdatePanel ID="UpdatePanel6" runat="server">
            <ContentTemplate>

 

                <div style="margin-top: 20px; padding: 15px; border: 2px solid #ccc; background-color: white; border-radius: 10px; text-align: left;">

                    <strong>Declaration:</strong>
                    <br />
                    <br />

                    <asp:CheckBox ID="chkDeclaration" runat="server"
                        AutoPostBack="true"
                        OnCheckedChanged="chkDeclaration_CheckedChanged"
                        Text=" I hereby certify that the results of all candidates have been personally verified and that absentees have been correctly marked before submission. The Centre shall be held responsible for any discrepancies identified thereafter." />

                </div>

                <br />
                <%--<table align="center" class="sample3"  border="0" cellpadding="0" cellspacing="0" width="977px" style="margin-bottom:20px"> 
             <tr>
                 <td>--%>
                <asp:Button ID="btnSave" runat="server" Text="Save" CssClass="btn btn-primary mt-3" OnClick="btnSave_Click" OnClientClick="return validateGrid();" Visible="false" Height="25px" Width="93px" />

                <%--<asp:Button ID="btnFinalize" runat="server" Text="Finalize" CssClass="btn btn-primary mt-3"  OnClientClick="return validateGrid();" Visible="false" OnClick="btnFinalize_Click"  />--%>
                <%-- </td>
           
   </table>--%>
                <asp:GridView ID="grdData" ClientIDMode="Static" runat="server" AutoGenerateColumns="False" CssClass="table table-bordered" Visible="false"
                    DataKeyNames="Course_ID,Module_Id,Module_Type_ID,Institute_ID,Exam_Month_id,Exam_Year" OnRowDataBound="grdData_RowDataBound">
                <Columns>
                        <asp:BoundField DataField="SrNo" HeaderText="Sr No" SortExpression="SerialNumber" ItemStyle-HorizontalAlign="Center" ItemStyle-Width="50" />
                        <asp:BoundField DataField="Registration_Number" HeaderText="Registration No" ItemStyle-Width="100" ItemStyle-HorizontalAlign="left" />
                        <asp:BoundField DataField="NSQF_Roll_no" HeaderText="NSQF Roll No" ItemStyle-Width="150" ItemStyle-HorizontalAlign="left" />
                        <asp:BoundField DataField="Short_Name" HeaderText="Short  Name" ItemStyle-Width="80" ItemStyle-HorizontalAlign="left" />
                        <asp:BoundField DataField="Course_Name" HeaderText="Course Name" ItemStyle-Width="200" ItemStyle-HorizontalAlign="left" />
                        <asp:BoundField DataField="Module_Name" HeaderText="Module Name" ItemStyle-Width="100" ItemStyle-HorizontalAlign="left" />

                        <asp:TemplateField HeaderText="Result" ItemStyle-Width="5px">
                            <ItemTemplate>
                                <asp:DropDownList ID="ddlResult" runat="server" CssClass="form-control" AutoPostBack="false" Width="70px">
                                    <asp:ListItem Text="Select" Value=""></asp:ListItem>
                                    <asp:ListItem Text="Pass" Value="Pass"></asp:ListItem>
                                    <asp:ListItem Text="Fail" Value="Fail"></asp:ListItem>
                                    <asp:ListItem Text="Absent" Value="Absent"></asp:ListItem>
                                </asp:DropDownList>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Marks" ItemStyle-Width="5px">
                            <ItemTemplate>
                                <asp:TextBox ID="txtMarks" runat="server" CssClass="form-control txtMarks"  Width="50px"></asp:TextBox>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Chk"  ItemStyle-Width="1px">
                            <ItemTemplate>
                                <asp:CheckBox ID="chkSelect" CssClass="checkboxs" runat="server" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </ContentTemplate>
        </asp:UpdatePanel>

    </div>
    <div id="divNavigation" runat="server">
        <asp:UpdatePanel ID="UpdatePanel7" runat="server">
            <ContentTemplate>
                <uc3:PagingBar ID="PagingBar1" runat="server" OnPageIndexChanged="PageIndexChanged" />
            </ContentTemplate>
        </asp:UpdatePanel>
    </div>

</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>

