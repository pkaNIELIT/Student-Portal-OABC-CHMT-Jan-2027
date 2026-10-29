<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/FullInfo.master" AutoEventWireup="true" CodeFile="NSQFMarksEntryStatusbyRC.aspx.cs" Inherits="HO_NSQFMarksEntryStatusbyRC" Debug="true" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        .error {
            background-color: #EACFCE;
            padding: 4px;
            color: Red;
            border: 1px solid maroon;
            font-size: 11pt;
        }

        .head1 {
            font: bold 13px arial;
            background-color: #31597C;
            color: #ffffff;
            line-height: 20px;
            padding-left: 2px;
        }

        .gdalternate1 {
            font: normal 12px arial;
            background-color: #E6F0F0;
            color: #000000;
            line-height: 18px;
        }

        .gdrow1 {
            background-color: #c9d7e2;
            font: normal 12px arial;
            color: #000000;
            line-height: 18px;
        }
    </style>



    <style type="text/css">
        /* Background Overlay */
        .popup-overlay {
            position: fixed;
            inset: 0;
            width: 100%;
            height: 100%;
            background: rgba(15, 23, 42, 0.65);
            backdrop-filter: blur(4px);
            z-index: 99999;
            display: flex;
            justify-content: center;
            align-items: center;
            padding: 20px;
            box-sizing: border-box;
        }

        /* Main Popup */
        .popup-container {
            width: 100%;
            max-width: 1200px;
            max-height: 90vh;
            background: #ffffff;
            border-radius: 14px;
            padding: 0;
            overflow: hidden;
            box-shadow: 0 20px 60px rgba(0, 0, 0, 0.25);
            border: 1px solid #e2e8f0;
            animation: popupOpen 0.25s ease-out;
            display: flex;
            flex-direction: column;
        }

        @keyframes popupOpen {
            from {
                opacity: 0;
                transform: translateY(15px) scale(0.98);
            }

            to {
                opacity: 1;
                transform: translateY(0) scale(1);
            }
        }

        /* Popup Header */
        .popup-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 18px 24px;
            background: linear-gradient(135deg, #d81d66, #2563eb, #3b82f6);
            color: #ffffff;
            flex-shrink: 0;
        }

            .popup-header h3 {
                margin: 0;
                font-size: 20px;
                font-weight: 600;
                letter-spacing: 0.3px;
            }

            /* Close Button */
            .popup-header button {
                width: 36px;
                height: 36px;
                border: 1px solid rgba(255,255,255,0.4);
                border-radius: 50%;
                background: rgba(255,255,255,0.12);
                color: #ffffff;
                font-size: 18px;
                cursor: pointer;
                transition: all 0.2s ease;
            }

                .popup-header button:hover {
                    background: #ffffff;
                    color: #1d4ed8;
                    transform: rotate(90deg);
                }

        /* Popup Body */
        .popup-body {
            width: 100%;
            padding: 20px;
            box-sizing: border-box;
            overflow: hidden;
        }

        /* Scrollable Table */
        .table-scroll {
            max-height: 60vh;
            overflow: auto;
            border: 1px solid #dbe3ef;
            border-radius: 9px;
            background: #ffffff;
        }

        /* Table */
        #tblRCResult {
            width: 100%;
            border-collapse: separate;
            border-spacing: 0;
            white-space: nowrap;
            font-family: Arial, sans-serif;
            font-size: 13px;
            color: #334155;
        }

            /* Table Header */
            #tblRCResult th {
                background: #e8efff;
                color: #1e40af;
                font-weight: 700;
                text-align: left;
                padding: 13px 16px;
                border-bottom: 2px solid #c7d7fe;
                border-right: 1px solid #dbe5fa;
                position: sticky;
                top: 0;
                z-index: 2;
            }

            /* Table Cells */
            #tblRCResult td {
                padding: 11px 16px;
                border-bottom: 1px solid #edf0f5;
                border-right: 1px solid #edf0f5;
                text-align: left;
            }

            /* Alternate Row Colors */
            #tblRCResult tbody tr:nth-child(even) {
                background: #f8faff;
            }

            /* Hover Effect */
            #tblRCResult tbody tr:hover {
                background: #eaf2ff;
                transition: background 0.15s ease;
            }

            /* Remove Last Row Border */
            #tblRCResult tbody tr:last-child td {
                border-bottom: none;
            }

        /* Modern Scrollbar */
        .table-scroll::-webkit-scrollbar {
            width: 9px;
            height: 9px;
        }

        .table-scroll::-webkit-scrollbar-track {
            background: #f1f5f9;
            border-radius: 10px;
        }

        .table-scroll::-webkit-scrollbar-thumb {
            background: #94a3b8;
            border-radius: 10px;
            border: 2px solid #f1f5f9;
        }

            .table-scroll::-webkit-scrollbar-thumb:hover {
                background: #64748b;
            }

        /* Responsive Design */
        @media screen and (max-width: 768px) {
            .popup-overlay {
                padding: 10px;
            }

            .popup-container {
                width: 100%;
                max-height: 95vh;
                border-radius: 10px;
            }

            .popup-header {
                padding: 14px 16px;
            }

                .popup-header h3 {
                    font-size: 17px;
                }

            .popup-body {
                padding: 12px;
            }

            .table-scroll {
                max-height: 70vh;
            }

            #tblRCResult th,
            #tblRCResult td {
                padding: 10px 12px;
                font-size: 12px;
            }
        }

    .result-search-applied {
    flex: 1;
    min-width: 180px;
    max-width: 320px;
    padding: 10px 13px;
    border: 1px solid #cbd5e1;
    border-radius: 7px;
    font-size: 13px;
    outline: none;
    background: #fff;
}

 .result-search-applied:focus {
    border-color: #2563eb;
    box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.12);
}
 </style>

 <%--pratical marks--%>
    <style type="text/css">
        
.result-toolbar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 16px;
    padding: 16px 20px;
    background: #f8fafc;
    border-bottom: 1px solid #e2e8f0;
}

.finalization-filters {
    display: flex;
    flex-wrap: wrap;
    gap: 14px;
}

.finalization-filters label,
.group-option {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    color: #334155;
    font-size: 13px;
    font-weight: 600;
    cursor: pointer;
}

.finalization-filters input,
.group-option input {
    accent-color: #2563eb;
    cursor: pointer;
}

.result-search {
    flex: 1;
    min-width: 180px;
    max-width: 320px;
    padding: 10px 13px;
    border: 1px solid #cbd5e1;
    border-radius: 7px;
    font-size: 13px;
    outline: none;
    background: #fff;
}

.result-search:focus {
    border-color: #2563eb;
    box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.12);
}

.result-count {
    padding: 10px 20px 0;
    color: #64748b;
    font-size: 12px;
}


#tblPracticalResult {
    width: 100%;
    border-collapse: collapse;
    table-layout: auto;
}

#tblPracticalResult th,
#tblPracticalResult td {
    border: 1px solid #ccc;
    padding: 8px;
    text-align: left;
}

#tblPracticalResult th {
    background-color: #f2f2f2;
    font-weight: bold;
}

#tblPracticalResult tbody tr:hover {
    background-color: #f9f9f9;
}


@media screen and (max-width: 768px) {
    .result-toolbar {
        align-items: flex-start;
        flex-direction: column;
        gap: 12px;
    }

    .result-search {
        width: 100%;
        max-width: none;
        box-sizing: border-box;
    }
}


    </style>

    <style type="text/css">
/* ===== Theory Upload Table Formatting ===== */
      

#TheoryUploadPopup_New .table-scroll {
    width: 100%;
    max-height: 65vh;
    overflow: auto;
    border: 1px solid #ced7e0;
    border-radius: 6px;
    background: #ffffff;
}

#TheoryUploadPopup_New #tblTheoryUploadResult_New {
    width: 100%;
    min-width: 850px;
    table-layout: auto;
    border-collapse: collapse;
    border-spacing: 0;
    font-family: Arial, sans-serif;
    font-size: 13px;
    background: #ffffff;
}

/* Table Header */
#TheoryUploadPopup_New #tblTheoryUploadResult_New thead th {
    position: sticky;
    top: 0;
    z-index: 5;
    padding: 11px 12px;
    background: #164e7a;
    color: #ffffff;
    font-weight: 600;
    text-align: left;
    vertical-align: middle;
    white-space: nowrap;
    border: 1px solid #0f3d60;
}

/* Table Body */
#TheoryUploadPopup_New #tblTheoryUploadResult_New tbody td {
    padding: 10px 12px;
    color: #333333;
    text-align: left;
    vertical-align: top;
    line-height: 1.5;
    border: 1px solid #d8e0e8;
    white-space: normal;
    overflow-wrap: anywhere;
    word-break: normal;
}

/* Alternate Row Colors */
#TheoryUploadPopup_New #tblTheoryUploadResult_New tbody tr:nth-child(even) {
    background-color: #f2f6fa;
}

#TheoryUploadPopup_New #tblTheoryUploadResult_New tbody tr:nth-child(odd) {
    background-color: #ffffff;
}

/* Hover */
#TheoryUploadPopup_New #tblTheoryUploadResult_New tbody tr:hover {
    background-color: #e4f1ff;
}

/* Registration Number and Roll Number */
#TheoryUploadPopup_New #tblTheoryUploadResult_New th:first-child,
#TheoryUploadPopup_New #tblTheoryUploadResult_New td:first-child {
    min-width: 115px;
}

/* Test / Long Text Columns */
#TheoryUploadPopup_New #tblTheoryUploadResult_New td {
    min-width: 100px;
}

/* Scrollbar */
#TheoryUploadPopup_New .table-scroll::-webkit-scrollbar {
    width: 9px;
    height: 9px;
}

#TheoryUploadPopup_New .table-scroll::-webkit-scrollbar-thumb {
    background: #aab8c5;
    border-radius: 5px;
}

#TheoryUploadPopup_New .table-scroll::-webkit-scrollbar-track {
    background: #f1f3f5;
}
    </style>

 <%-- Processing Result--%>
    <style type="text/css">
     
#nsqfResultPopup {
    position: fixed;
    inset: 0;
    z-index: 10001;
    background: rgba(0, 0, 0, 0.55);
    overflow-y: auto;
    padding: 20px;
    box-sizing: border-box;
}

#nsqfResultPopup .popup-container {
    width: 95%;
    max-width: 1400px;
    margin: 20px auto;
    background: #fff;
    border-radius: 8px;
    padding: 18px;
    box-sizing: border-box;
}

#nsqfResultPopup .popup-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    border-bottom: 1px solid #ddd;
    margin-bottom: 15px;
}

#nsqfResultPopup .popup-header button {
    cursor: pointer;
    border: none;
    background: transparent;
    font-size: 20px;
}

.nsqf-result-toolbar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 14px;
    margin-bottom: 15px;
}

.nsqf-part-filters,
.nsqf-status-filters {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 10px;
    padding: 8px;
    border: 1px solid #ddd;
    border-radius: 5px;
}

.nsqf-group-option {
    white-space: nowrap;
}

.nsqf-result-search {
    min-width: 220px;
    flex: 1;
    padding: 9px;
    border: 1px solid #bbb;
    border-radius: 4px;
}

.nsqf-result-count {
    margin: 10px 0;
    padding: 10px;
    background: #f3f5f7;
    border-radius: 4px;
    font-weight: bold;
}

.nsqf-popup-body {
    width: 100%;
}

.nsqf-table-scroll {
    width: 100%;
    max-height: 43vh;
    overflow: auto;
}

#nsqfTblResult {
    width: 100%;
    border-collapse: collapse;
    min-width: 850px;
}

#nsqfTblResult th,
#nsqfTblResult td {
    border: 1px solid #ddd;
    padding: 9px;
    text-align: left;
    vertical-align: top;
}

#nsqfTblResult thead th {
    position: sticky;
    top: 0;
    background: #e9eef5;
    z-index: 2;
}

#nsqfTblResult .nsqf-registration-heading td {
    background: #e8f2ff;
    font-weight: bold;
}

#nsqfTblResult .nsqf-status-pass {
    color: #198754;
    font-weight: bold;
}

#nsqfTblResult .nsqf-status-notpass {
    color: #c62828;
    font-weight: bold;



}


</style>
<style type="text/css">
    #nsqfLoader {
    position: fixed;
    top: 0;
    left: 0;
    width: 100%;
    height: 100%;
    background: rgba(0, 0, 0, 0.45);
    z-index: 99999;
    display: none;
    align-items: center;
    justify-content: center;
}
    

.nsqf-loader-box {
    background: #fff;
    padding: 25px 35px;
    border-radius: 10px;
    text-align: center;
    box-shadow: 0 4px 20px rgba(0, 0, 0, 0.25);
    font-size: 15px;
    font-weight: 600;
}

.nsqf-spinner {
    width: 45px;
    height: 45px;
    margin: 0 auto 15px;
    border: 5px solid #ddd;
    border-top: 5px solid #007bff;
    border-radius: 50%;
    animation: nsqfSpin 0.8s linear infinite;
}

  #nsqfLoaderMgs {
    position: fixed;
    top: 0;
    left: 0;
    width: 100%;
    height: 100%;
    background: rgba(0, 0, 0, 0.45);
    z-index: 99999;
    display: none;
    align-items: center;
    justify-content: center;
}

  .theory-upload-link {
    display: inline-flex;
    align-items: center;
    gap: 8px;
    padding: 9px 16px;
    background: #eef4ff;
    color: #2457a7 !important;
    border: 1px solid #cbdcff;
    border-radius: 6px;
    text-decoration: none !important;
    font-size: 14px;
    font-weight: 600;
    transition: all 0.2s ease;
}

.theory-upload-link:hover {
    background: #2457a7;
    color: #ffffff !important;
    border-color: #2457a7;
    text-decoration: none !important;
    box-shadow: 0 3px 8px rgba(36, 87, 167, 0.2);
}

.theory-upload-link:focus {
    outline: 2px solid #8bb5ff;
    outline-offset: 2px;
}

@keyframes nsqfSpin {
    100% {
        transform: rotate(360deg);
    }
}

</style>

    <style type="text/css">
   
.btn-excel-report {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 8px;
    padding: 9px 18px;
    background: linear-gradient(135deg, #198754, #146c43);
    color: #fff !important;
    font-size: 14px;
    font-weight: 600;
    text-decoration: none !important;
    border: 1px solid #146c43;
    border-radius: 7px;
    box-shadow: 0 3px 6px rgba(25, 135, 84, 0.18);
    cursor: pointer;
    transition: all 0.25s ease;
}

.btn-excel-report:hover {
    background: linear-gradient(135deg, #146c43, #0f5132);
    color: #fff !important;
    text-decoration: none !important;
    transform: translateY(-2px);
    box-shadow: 0 5px 12px rgba(25, 135, 84, 0.3);
}

.btn-excel-report:active {
    transform: translateY(0);
    box-shadow: 0 1px 3px rgba(25, 135, 84, 0.2);
}

.btn-excel-report:focus {
    outline: 2px solid #75b798;
    outline-offset: 3px;
}

.btn-Process-report {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 8px;
    padding: 9px 18px;
    background: linear-gradient(135deg, #31597C, #31597C);
    color: white !important;
    font-size: 14px;
    font-weight: 600;
    text-decoration: none !important;
    border: 1px solid #31597C;
    border-radius: 7px;
    box-shadow: 0 3px 6px rgba(25, 135, 84, 0.18);
    cursor: pointer;
    transition: all 0.25s ease;
    text-align-last: center;
    
}

    </style>


</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    NSQF Marks Status
   
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphContents" runat="Server">
    <script type="text/javascript">
        function validateDropdowns() {
            /*ShowLoader();*/
            var regionalCentre = document.getElementById('<%= ddlRC.ClientID %>');
            var year = document.getElementById('<%= ddl_year.ClientID %>');
            var month = document.getElementById('<%= ddlMonth.ClientID %>');
            var course = document.getElementById('<%= ddlCourse.ClientID %>');

            if (year.value === "0") {
                alert("Please select Exam Year.");
                year.focus();
                return false;
            }

            if (month.value === "0") {
                alert("Please select Exam Month.");
                month.focus();
                return false;
            }

            if (course.value === "0") {
                alert("Please select the course.");
                course.focus();
                return false;
            }
            return true;
        }

        function checkCheckboxes() {
            var checkboxes = document.querySelectorAll('#<%= gvData.ClientID %> input[type="checkbox"]');
            var checked = false;
            for (var i = 0; i < checkboxes.length; i++) {
                if (checkboxes[i].checked) {
                    checked = true;
                    break;
                }
            }
            document.getElementById('<%= btnProcessData.ClientID %>').disabled = !checked;
        }
    </script>
    <script type="text/javascript">
        function ShowLoader() {

            document.getElementById('<%= loader.ClientID %>').style.display = 'block';
            document.getElementById('pageContent').style.pointerEvents = 'none';
            document.getElementById('pageContent').style.opacity = '0.5';

            return true;
        }
    </script>

    <asp:Label ID="lblError" Width="100%" EnableTheming="false" CssClass="error" Visible="false" runat="server"></asp:Label>

    <div id="pageContent">


        <asp:Image runat="server" ID="loader" ImageUrl="~/images/loading.gif" Style="display: none; position: absolute; left: 250px; top: 150px;" />


        <table id="tbl1" runat="server" cellpadding="0" cellspacing="0" width="100%" class="sample3">
            <tr class="gdalternate1">
                <td>
                    <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Regional Center <b class='mandatory'>*</b>"></asp:Label>
                </td>
                <td>
                    <asp:DropDownList ID="ddlRC" runat="server" Enabled="true" Height="22px" SkinID="ddl250" AutoPostBack="true">
                        <asp:ListItem Value="0">--Select One--</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
            <tr class="gdrow1">
                <td>
                    <asp:Label ID="lblExam" runat="server" SkinID="CaptionLabel" Text="Exam Year <b class='mandatory'>*</b>"></asp:Label>
                </td>
                <td>
                    <asp:DropDownList ID="ddl_year" runat="server" Enabled="true" Height="22px" SkinID="ddl250" AutoPostBack="true">
                        <asp:ListItem Value="0">--Select Year --</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td>
                    <asp:Label ID="lblMonth" runat="server" SkinID="CaptionLabel" Text="Exam Month <b class='mandatory'>*</b>"></asp:Label>
                </td>
                <td>
                    <asp:DropDownList ID="ddlMonth" runat="server" Enabled="true" Height="22px" SkinID="ddl250" AutoPostBack="true" OnSelectedIndexChanged="ddlMonth_SelectedIndexChanged">
                        <asp:ListItem Value="0">--Select Month --</asp:ListItem>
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
            </tr>
            <tr class="gdrow1">
                <td>
                    <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel" Text="Course <b class='mandatory'>*</b>"></asp:Label>
                </td>
                <td>
                    <asp:DropDownList ID="ddlCourse" runat="server" Enabled="true" Height="22px" SkinID="ddl250">
                        <asp:ListItem Value="0">--Select Course --</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td colspan="1"></td>
                <td colspan="1">
                    <%--<asp:Button ID="btnView" runat="server" Text="View" Width="121px" Height="26px" 
                     OnClientClick="if (!validateDropdowns()) return false; return showNsqfLoader('Please wait, Loading...');"  OnClick="btnView_Click" />--%>
                    <%--<asp:Button ID="btnReset" runat="server" Text="Reset" Width="121px" Height="26px"  OnClick="btnReset_Click" />--%>
                     <asp:LinkButton ID="btnView" runat="server" Text="View" Width="85px" Height="15px"  CssClass="btn-Process-report" Style="border-radius: 0px;margin-top: 3px"
  OnClientClick="if (!validateDropdowns()) return false; return showNsqfLoader('Please wait, Loading...');"  OnClick="btnView_Click" >  </asp:LinkButton>
                    <asp:LinkButton ID="btnReset" runat="server" Text="⟳ Reset" Width="85px" Height="15px"  Style="background: linear-gradient(135deg, #ff0000, #ff0000);  margin-top: 3px;  border-radius: 0px;" 
                        CssClass="btn-Process-report" OnClick="btnReset_Click" ></asp:LinkButton>

                </td>
            </tr>

            <tr>
                <td> <asp:LinkButton ID="LinkButton1" runat="server" Text="Excel1New"  Width="85px" Height="15px"  OnClick="Excel1New"></asp:LinkButton></td>

                <td><asp:LinkButton ID="LinkButton2" runat="server" Text="Exce2lOld" Width="85px" Height="15px"  OnClick="Exce2lOld"></asp:LinkButton></td>
            </tr>
        </table>
    </div>

    <div id="divReportData" runat="server" style="width: 100%; height: 465px;">
        <asp:GridView ID="gvData" runat="server" AutoGenerateColumns="false" CssClass="sample3" Width="100%">
            <Columns>

                <asp:TemplateField HeaderText="#" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1">
                    <ItemTemplate>
                        <%# Container.DataItemIndex + 1 %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="RegionalCentre" HeaderText="Regional Centre" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1" />
                <asp:BoundField DataField="RCCode" HeaderText="Regional Centre Code" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1" />

                <asp:BoundField DataField="Applied" HeaderText="Applied Candidates" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1" />



                <asp:BoundField DataField="MarksEntered" HeaderText="Marks Entered" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1" />
                <asp:BoundField DataField="MarksFinalized" HeaderText="Marks Finalized" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1" />
                <asp:BoundField DataField="approve" HeaderText="Result approved" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1" />
                <asp:TemplateField HeaderText="" HeaderStyle-CssClass="head1" ItemStyle-CssClass="gdrow1">
                    <ItemTemplate>
                        <asp:CheckBox ID="chkSelect" runat="server" onclick="checkCheckboxes();" Checked="true" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
            <AlternatingRowStyle CssClass="gdalternate1" />
            <RowStyle CssClass="gdrow1" />
        </asp:GridView>
         <hr />
        <br />
        <div id="btnDiv" runat="server">

        <table id="tblData" style="width: 100%; table-layout: fixed; border-collapse: collapse;">

            <tr style="color: white;
                        background: #31597C;
                        font-weight: bold;
                        text-align: center;">
               <%-- <td style="width: 0.66%;  border: 1px solid #ccc; padding: 6px"></td>--%>
                <td style="width: 17.66%; border: 1px solid #ccc; padding: 6px"></td>
                <td style="width: 24.66%; border: 1px solid #ccc; padding: 6px">Upload Theory Module</td>
                <td style="width: 21.40%; border: 1px solid #ccc; padding: 6px"> Applied Candidates</td>
                <td style="width: 15.66%; border: 1px solid #ccc; padding: 6px"> Entered Module ByRC</td>
                <td style="width: 16.66%; border: 1px solid #ccc; padding: 6px">Already Pass & Re-appear</td>
                <td style="width: 18.66%; border: 1px solid #ccc; padding: 6px"></td>
                <%--<td style="width: 2.66%;  border: 1px solid #ccc; padding: 6px"></td>--%>
            </tr>
            <tr style="text-align: center;">
                <%--<td style="width: 0.66%; border: 1px solid #ccc; padding: 6px"></td>--%>
                <td style="width: 17.66%; border: 1px solid #ccc; padding: 6px"></td>
                <td style="width: 24.66%; border: 1px solid #ccc; padding: 6px">
                    <%--<asp:Button ID="BtbTheoryUpload" runat="server" Text="View Theory Module" OnClick="ViewTheoryUpload" OnClientClick="return showNsqfLoader();"/>--%>
                   <asp:LinkButton  ID="BtbTheoryUpload" runat="server" CssClass="theory-upload-link"  OnClick="ViewTheoryUpload" OnClientClick="return showNsqfLoader('Please wait, processing...');"></asp:LinkButton>
                </td>
                <td style="width: 21.40%; border: 1px solid #ccc; padding: 6px"> 
                    <%--<asp:Button ID="BtnViewAplied" runat="server" Text="View Candidates" OnClick="ViewAppliedCandidate" OnClientClick="return showNsqfLoader();"/> --%>
                    <asp:LinkButton ID="BtnViewAplied" runat="server"  CssClass="theory-upload-link" OnClick="ViewAppliedCandidate" OnClientClick="return showNsqfLoader('Please wait, processing...');"></asp:LinkButton>
                </td>
                <td style="width: 15.66%; border: 1px solid #ccc; padding: 6px"> 
                    <%--<asp:Button ID="PracticalModule" runat="server" Text="View Module" OnClick="ViewEnteredPracticalModule" OnClientClick="return showNsqfLoader();" />--%>
                   <asp:LinkButton ID="PracticalModule" runat="server"  CssClass="theory-upload-link" OnClick="ViewEnteredPracticalModule" OnClientClick="return showNsqfLoader('Please wait, processing...');" ></asp:LinkButton>
                </td>
                <td style="width: 16.66%; border: 1px solid #ccc; padding: 6px">
                    
                    <%--<asp:Button ID="BtnProcessingResult" runat="server" Text="View Module" OnClick="ViewProcessingResultModule" OnClientClick="return showNsqfLoader();" />--%>
                     <asp:LinkButton ID="BtnAlredyPassCandidate" runat="server" CssClass="theory-upload-link" OnClick="ViewProcessingResultModule" OnClientClick="return showNsqfLoader('Please wait, processing...');" ></asp:LinkButton>
                </td>
                
                <td style="width: 18.66%; border: 1px solid #ccc; padding: 6px"></td>
                <%--<td style="width: 2.66%; border: 1px solid #ccc; padding: 6px"></td>--%>
            </tr>


        </table>
        </div>
        
        <br />
        <label id="lblmsgFinalized" runat="server"></label>
        <br />


       <%-- <asp:Button ID="btnProcessData" runat="server" Text="Process Data" Width="150px" Height="26px" Visible="false" OnClick="btnProcessData_Click" OnClientClick="return ShowLoader();" />--%>
       <%--  <asp:Button ID="btnExcelReport" runat="server" Text="Exel Report" Width="150px" Height="26px" Visible="false" OnClick="btnGetExcelReport_Click" />--%>
       <%-- <asp:Button ID="btnGetReport" runat="server" Text="📄 Get Report" CssClass="btn-excel-report" Width="150px" Height="26px" Visible="false" OnClick="btnGetReport_Click" />--%>
      

        <asp:LinkButton ID="btnProcessData" runat="server" Text="Process Data" Width="85px" Height="18px" CssClass="btn-Process-report" Visible="false" OnClick="btnProcessData_Click" OnClientClick="return showNsqfLoader('Please wait, Result processing...');" ></asp:LinkButton>
        <asp:LinkButton ID="btnGetReport" runat="server" Text="📄 Get Report" CssClass="btn-Process-report" Width="100px" Height="19px" Visible="false" OnClick="btnGetReport_Click" OnClientClick="return showNsqfLoader('Please wait, Report getting...');" > </asp:LinkButton>
        <asp:LinkButton  ID="btnExcelReport"  runat="server" Text="📊 Excel Report"  CssClass="btn-excel-report" Visible="false" OnClick="btnGetExcelReport" ></asp:LinkButton> <%--OnClientClick="return showNsqfLoader('Please wait, Excel Downloading...');"--%>
 </div>

<!-- Loader Overlay -->
<div id="nsqfLoader" style="display:none;">
    <div class="nsqf-loader-box">
        <div class="nsqf-spinner"></div>
        <div id="nsqfLoaderText">Please wait, processing...</div>
    </div>
</div>

<div id="nsqfLoaderMgs" style="display:none;">
      
    <div class="nsqf-loader-box" style=" height: 15%;width: 25%; position:relative;">
          <button type="button" onclick="closeNsqfLoader()"
            style="position:absolute; top:0px; right: 0px; 
           border:none; background:transparent; 
           font-size:22px; font-weight:bold; 
           cursor:pointer; color:#f53b00;">
     &times;
</button>
        <div id="nsqfLoaderTextMsg">Not Found !</div>
    </div>
</div>
        <%--start Applied --%>

        <div id="resultPopup" class="popup-overlay" style="display: none;">
            <div class="popup-container">

                <div class="popup-header">
                    <h3>NSQF: Applied Candidate</h3>
                    <label style="display: flex; align-items: center; gap: 8px; color: white; margin-right: auto; margin-left: 2%;">
                        <input type="checkbox" id="chkGroupCandidates"  checked="checked" onchange="toggleCandidateGrouping()" /> 
   

                        Group Candidates
   
                    </label>

                   <input type="text" id="txtAppliedSearch" class="result-search-applied" placeholder="Search any keyword..." style="margin-right: auto;" oninput="renderRCResultTable()" />
                    <button type="button" onclick="closeResultPopup()">✖</button>
                </div>
                <div class="result-count" id="AppliedResultCount"></div>

                <div class="popup-body">
                    <div class="table-scroll">
                        <table id="tblRCResult">
                            <thead id="tblRCResultHead"></thead>
                            <tbody id="tblRCResultBody"></tbody>
                        </table>
                    </div>
                </div>

            </div>
        </div>
        <script type="text/jscript">

            var rcResultData = [];
            var isCandidateGrouped = true;

            function bindRCResult(data) {
                rcResultData = data || [];

                var checkbox = document.getElementById("chkGroupCandidates");

                isCandidateGrouped = checkbox ? checkbox.checked : true;

                renderRCResultTable();
            }

            function toggleCandidateGrouping() {
                var checkbox = document.getElementById("chkGroupCandidates");

                isCandidateGrouped = checkbox.checked;

                renderRCResultTable();
            }

            function renderRCResultTable() {
                var head = document.getElementById("tblRCResultHead");
                var body = document.getElementById("tblRCResultBody");
                var searchText = document.getElementById("txtAppliedSearch").value.trim().toLowerCase();




                var groupedColumns = [
                    "Registration_Number",
                    "NSQF_Roll_no",
                    "Exam_Month",
                    "Exam_Year",
                    "S.No"
                ];


                head.innerHTML = "";
                body.innerHTML = "";

                if (!rcResultData.length) {
                    body.innerHTML = "<tr><td>No records found</td></tr>";
                    document.getElementById("AppliedResultCount").textContent = "0 records";
                    return;
                }

                if (!rcResultData || rcResultData.length === 0) {
                    head.innerHTML = "<tr><th>Message</th></tr>";
                    body.innerHTML = "<tr><td>No records found</td></tr>";

                    document.getElementById("resultPopup").style.display = "flex";
                    return;
                }

                var columns = Object.keys(rcResultData[0]);

                var allColumns = Object.keys(rcResultData[0]);



                var columns = isCandidateGrouped ? allColumns.filter(function (column) {
                    return groupedColumns.includes(column);
                }) : allColumns;

                // Registration number column identify karo
                //  var registrationColumn = columns.find(function (column) {
                //      return column.toLowerCase().replace(/[^a-z]/g, "").includes("registration");
                //  });
                //
                //  if (!registrationColumn) {
                //      registrationColumn = columns.find(function (column) {
                //          return column.toLowerCase().replace(/[^a-z]/g, "").includes("registration");
                //      });
                //  }

                var registrationColumn = allColumns.find(function (column) {
                    return column.toLowerCase().replace(/[^a-z]/g, "").includes("registration");
                });

                // search
                var filteredData = rcResultData;

                if (searchText) {
                    filteredData = filteredData.filter(function (item) {
                        return allColumns.some(function (col) {
                            var value = item[col] == null ? "" : String(item[col]);
                            return value.toLowerCase().includes(searchText);
                        });
                    });
                }

                //var displayData = rcResultData;
                var displayData = filteredData;

                // Grouping enabled ho to har candidate ka ek record dikhao
                if (isCandidateGrouped && registrationColumn) {
                    var uniqueCandidates = new Map();

                    // rcResultData.forEach(function (item) {
                    filteredData.forEach(function (item) {
                        var key = item[registrationColumn];

                        if (key !== null && key !== undefined && key !== "") {
                            if (!uniqueCandidates.has(String(key))) {
                                uniqueCandidates.set(String(key), item);
                            }
                        } else {
                            // Empty registration numbers ko alag records rakho
                            uniqueCandidates.set(
                                "__empty_" + uniqueCandidates.size,
                                item
                            );
                        }
                    });

                    displayData = Array.from(uniqueCandidates.values());
                }

                // Table headers
                var headerRow = document.createElement("tr");

                columns.forEach(function (column) {
                    var th = document.createElement("th");
                    th.textContent = column;
                    headerRow.appendChild(th);
                });

                head.appendChild(headerRow);



                // Table rows
                displayData.forEach(function (item, index) {
                    var tr = document.createElement("tr");

                    columns.forEach(function (column) {
                        var td = document.createElement("td");

                        if (isCandidateGrouped && column === "S.No") {
                            // Sirf grouping ke case mein S.No 1, 2, 3...
                            td.textContent = index + 1;
                        }
                        else {
                            // Grouping OFF: original value
                            td.textContent = item[column] == null ? "" : item[column];
                        }

                        tr.appendChild(td);
                    });

                    body.appendChild(tr);
                });
                var totalCount = displayData.length;
                // document.getElementById("AppliedResultCount").textContent = "Showing " + filteredData.length + " records" + (isCandidateGrouped ? " (grouped by registration number)" : "");
                document.getElementById("AppliedResultCount").textContent = "Showing " + totalCount + " records" + (isCandidateGrouped ? " (grouped by registration number)" : "");

                document.getElementById("resultPopup").style.display = "flex";

            }

            function closeResultPopup() {
                document.getElementById("resultPopup").style.display = "none";
            }


        </script>
        <%--end Applied --%>

  <%--Start Enter marks by RC--%>
 <div id="practicalResultPopup" class="popup-overlay" style="display:none;">
    <div class="popup-container">

        <div class="popup-header">
            <h3>NSQF: Practical Result Details</h3>

            <button type="button"onclick="closePracticalResultPopup()">✖ </button>
        </div>

        <div class="result-toolbar">

            <div class="finalization-filters">
                <label>
                    <input type="radio" name="finalizedFilter" value="Y" onchange="renderPracticalTable()" />
                    Finalized (Y)
                </label>

                <label>
                    <input type="radio" name="finalizedFilter" value="N" onchange="renderPracticalTable()" />
                    Not Finalized (N)
                </label>

                <label>
                    <input type="radio" name="finalizedFilter"
                           value="ALL" checked="checked"
                           onchange="renderPracticalTable()" />
                    All Records
                </label>
            </div>

            <label class="group-option">
                <input type="checkbox" id="chkGroupRegistration"  onchange="renderPracticalTable()" />
                Group by Registration No.
            </label>

            <input type="text"
                   id="txtPracticalSearch"
                   class="result-search"
                   placeholder="Search any keyword..."
                   oninput="renderPracticalTable()" />

        </div>

        <div class="result-count" id="practicalResultCount"></div>

        <div class="popup-body">
            <div class="table-scroll">
                <table id="tblPracticalResult">
                    <thead id="tblPracticalResultHead"></thead>
                    <tbody id="tblPracticalResultBody"></tbody>
                </table>
            </div>
        </div>

    </div>
</div>
<%--End Enter marks by RC--%>
    <script type="text/javascript">


        var practicalResultData = [];

        function bindPracticalResult(data) {
            practicalResultData = data || [];

            // Har baar popup open hone par filters reset karo
            document.getElementById("txtPracticalSearch").value = "";
            //document.getElementById("chkGroupRegistration").checked = false;
            document.getElementById("chkGroupRegistration").checked = true;

            document.querySelector('input[name="finalizedFilter"][value="ALL"]').checked = true;

            renderPracticalTable();

            document.getElementById("practicalResultPopup").style.display = "flex";
        }

        function renderPracticalTable() {
            var head = document.getElementById("tblPracticalResultHead");
            var body = document.getElementById("tblPracticalResultBody");
            var searchText = document.getElementById("txtPracticalSearch").value.trim().toLowerCase();

            var groupEnabled = document.getElementById("chkGroupRegistration").checked;

            var selectedFilter = document.querySelector('input[name="finalizedFilter"]:checked').value;

            var groupedColumns = [
                "S.No",
                "Registration No",
                "NSQF Roll No",
                "Month",
                "Year",
                "isFinalized"
            ];

            head.innerHTML = "";
            body.innerHTML = "";

            if (!practicalResultData.length) {
                body.innerHTML = "<tr><td>No records found</td></tr>";
                document.getElementById("practicalResultCount").textContent = "0 records";
                return;
            }

            var allColumns = Object.keys(practicalResultData[0]);

            var columnsToDisplay = groupEnabled ? allColumns.filter(function (col) {
                return groupedColumns.includes(col);
            }) : allColumns;

            // Column name ko normalize karo:
            // isFinalized, Is_Filanized, isFilanized etc.
            function normalizeName(name) {
                return name.toLowerCase().replace(/[^a-z0-9]/g, "");
            }

            var registrationColumn = allColumns.find(function (col) {
                return normalizeName(col).includes("registration");
            });

            var finalizedColumn = allColumns.find(function (col) {
                var name = normalizeName(col);
                return name.includes("finalized") || name.includes("filanized");
            });

            var serialColumn = allColumns.find(function (col) {
                return normalizeName(col) === "sno";
            });

            // 1. Finalization filter
            var filteredData = practicalResultData.filter(function (item) {
                if (selectedFilter === "ALL") {
                    return true;
                }

                if (!finalizedColumn) {
                    return false;
                }

                var value = String(item[finalizedColumn] ?? "").trim().toUpperCase();

                return value === selectedFilter;
            });

            // 2. Search all columns
            if (searchText) {
                filteredData = filteredData.filter(function (item) {
                    return allColumns.some(function (col) {
                        var value = item[col] == null ? "" : String(item[col]);
                        return value.toLowerCase().includes(searchText);
                    });
                });
            }

            // 3. Group by Registration Number
            // Ek Registration Number ka ek record display hoga
            if (groupEnabled && registrationColumn) {
                var uniqueRecords = new Map();

                filteredData.forEach(function (item, index) {
                    var registrationNo = item[registrationColumn];

                    if (registrationNo == null || String(registrationNo).trim() === "") {
                        uniqueRecords.set("__empty_" + index, item);
                    } else {
                        var key = String(registrationNo).trim();

                        if (!uniqueRecords.has(key)) {
                            uniqueRecords.set(key, item);
                        }
                    }
                });

                filteredData = Array.from(uniqueRecords.values());
            }

            // Table headers
            var headerRow = document.createElement("tr");

            columnsToDisplay.forEach(function (col) {
                var th = document.createElement("th");
                th.textContent = col;
                headerRow.appendChild(th);
            });

            head.appendChild(headerRow);

            // Table rows
            filteredData.forEach(function (item, index) {
                var tr = document.createElement("tr");

                columnsToDisplay.forEach(function (col) {
                    var td = document.createElement("td");

                    // Group mode mein S.No ko 1,2,3... reset karo
                    if (groupEnabled && serialColumn && col === serialColumn) {
                        td.textContent = index + 1;
                    } else {
                        td.textContent = item[col] == null ? "" : item[col];
                    }

                    tr.appendChild(td);
                });

                body.appendChild(tr);
            });

            document.getElementById("practicalResultCount").textContent ="Showing " + filteredData.length + " records" + (groupEnabled ? " (grouped by registration number)" : "");
        }

        function closePracticalResultPopup() {
            document.getElementById("practicalResultPopup").style.display = "none";
        }


    </script>



<%--start Theory Upload --%>
<div id="TheoryUploadPopup_New" class="popup-overlay" style="display: none;">
    <div class="popup-container">

        <div class="popup-header">
            <h3>NSQF: Uploaded Theory Module</h3>

            <label style="display:flex; align-items:center; gap:8px;
                          color:white; margin-right:auto; margin-left:2%;">
                <input type="checkbox"
                       id="chkGroupTheoryUpload_New"
                       checked="checked"
                       onchange="toggleTheoryUpload_New()" />
                Group Candidates
            </label>

            <input type="text"
                   id="txtTheoryUpload_New"
                   class="result-search-applied"
                   placeholder="Search any keyword..."
                   style="margin-right:auto;"
                   oninput="renderTheoryUploadTable_New()" />

            <span id="lblTheoryUploadCount_New"
                  style="color:white; white-space:nowrap; margin-right:10px;">
                 Total Records: 0
            </span>

            <button type="button" onclick="closeTheoryUploadPopup_New()">✖</button>
        </div>

        <div class="popup-body">
            <div class="table-scroll">
                <table id="tblTheoryUploadResult_New">
                    <thead id="tblTheoryUploadResultHead_New"></thead>
                    <tbody id="tblTheoryUploadResultBody_New"></tbody>
                </table>
            </div>
        </div>

    </div>
</div>

   <script type="text/jscript">



var theoryUploadData_New = [];
var theoryUploadGrouped_New = true;

function bindTheoryResult_New(data) {

    theoryUploadData_New = data || [];

    var checkbox = document.getElementById("chkGroupTheoryUpload_New");

    theoryUploadGrouped_New = checkbox  ? checkbox.checked : true;

    // Har baar popup open hone par search clear
    document.getElementById("txtTheoryUpload_New").value = "";

    renderTheoryUploadTable_New();

    document.getElementById(
        "TheoryUploadPopup_New"
    ).style.display = "flex";
}

function toggleTheoryUpload_New() {

    var checkbox = document.getElementById(
        "chkGroupTheoryUpload_New"
    );

    theoryUploadGrouped_New = checkbox.checked;

    renderTheoryUploadTable_New();
}

function renderTheoryUploadTable_New() {

    var head = document.getElementById(
        "tblTheoryUploadResultHead_New"
    );

    var body = document.getElementById(
        "tblTheoryUploadResultBody_New"
    );

    var searchBox = document.getElementById(
        "txtTheoryUpload_New"
    );

    var countLabel = document.getElementById(
        "lblTheoryUploadCount_New"
    );

    var searchText = searchBox.value.trim().toLowerCase();

    head.innerHTML = "";
    body.innerHTML = "";

    if (!theoryUploadData_New ||
        theoryUploadData_New.length === 0) {

        head.innerHTML = "<tr><th>Message</th></tr>";
        body.innerHTML = "<tr><td>No records found</td></tr>";

        countLabel.textContent =
            "Total Records: 0 | Displayed: 0";

        return;
    }

    var allColumns = Object.keys(theoryUploadData_New[0]);

    var groupedColumns = [
        "S.No",
        "RegistrationNo",
        "EnrollmentNo",
        "Month",
        "Year"
    ];

    var columns = theoryUploadGrouped_New ? allColumns.filter(function(col) {
            return groupedColumns.some(function(selected) {
                return col.toLowerCase() === selected.toLowerCase();
            });
        })   : allColumns;

    // Registration number column find karo
    var registrationColumn = allColumns.find(function (column) {

        return column.toLowerCase().replace(/[^a-z]/g, "").includes("registration");
    });

    // Search across all columns
    var filteredData = theoryUploadData_New.filter(function (item) {

        return allColumns.some(function (column) {

            var value = item[column] == null  ? "" : String(item[column]);

            return value.toLowerCase().includes(searchText);
        });
    });

    var displayData = filteredData;

    // Group by Registration Number
    if (theoryUploadGrouped_New && registrationColumn) {

        var uniqueCandidates = new Map();

        filteredData.forEach(function (item) {

            var registrationNo = item[registrationColumn];

            if (registrationNo !== null &&
                registrationNo !== undefined &&
                String(registrationNo).trim() !== "") {

                var key = String(registrationNo).trim();

                if (!uniqueCandidates.has(key)) {
                    uniqueCandidates.set(key, item);
                }

            } else {

                uniqueCandidates.set("__empty_" + uniqueCandidates.size,
                    item
                );
            }
        });

        displayData = Array.from(uniqueCandidates.values());
    }

    // Record count
    
    countLabel.textContent = "Total Records: " + displayData.length;

    // Table header
    var headerRow = document.createElement("tr");

    columns.forEach(function (column) {

        var th = document.createElement("th");
        th.textContent = column;

        headerRow.appendChild(th);
    });

    head.appendChild(headerRow);

 
    // Table body
    if (displayData.length === 0) {
        body.innerHTML =
            "<tr><td colspan='" + (allColumns.length) +
            "'>No records found</td></tr>";
        return;
    }

    displayData.forEach(function(item, index) {

        var tr = document.createElement("tr");

        columns.forEach(function(column) {

            var td = document.createElement("td");

            // Grouping ON: S.No ko 1, 2, 3... generate karo
            if (theoryUploadGrouped_New && column === "S.No") {
                td.textContent = index + 1;
            }
            else {
                td.textContent = item[column] == null ? "" : item[column];
            }

            tr.appendChild(td);
        });

        body.appendChild(tr);
    });
}

function closeTheoryUploadPopup_New() {

    document.getElementById(
        "TheoryUploadPopup_New"
    ).style.display = "none";
}

   </script>
   <%--end Theory Upload --%>



    <%--Proceesing Result--%>
    
<div id="nsqfResultPopup" class="popup-overlay" style="display:none;">
    <div class="popup-container">

        <div class="popup-header">
            <h3>NSQF: Already Pass & Re-appear Candidates</h3>

            <button type="button" onclick="closeNsqfResultPopup()">✖</button>
        </div>

        <!-- HO / RC Filter -->
        <div class="nsqf-result-toolbar">

            <div class="nsqf-part-filters">
                <label>
                    <input type="radio" name="nsqfPartFilter"
                           value="HO" onchange="renderNsqfResultTable()" />
                    HO
                </label>

                <label>
                    <input type="radio" name="nsqfPartFilter"
                           value="RC" onchange="renderNsqfResultTable()" />
                    RC
                </label>

                <label>
                    <input type="radio" name="nsqfPartFilter"
                           value="ALL" checked="checked"
                           onchange="renderNsqfResultTable()" />
                     Both(HO+RC)
                    
                </label>
            </div>

            <!-- HO Pass Filter -->
            <div id="nsqfHoPassFilters" class="nsqf-status-filters">
                <strong>HO Result:</strong>

                <label>
                    <input type="radio" name="nsqfHoStatus"
                           value="PASS" onchange="renderNsqfResultTable()" />
                    Pass
                </label>

                <label>
                    <input type="radio" name="nsqfHoStatus"
                           value="NOTPASS" onchange="renderNsqfResultTable()" />
                    Not Pass
                </label>

                <label>
                    <input type="radio" name="nsqfHoStatus"
                           value="ALL" checked="checked"
                           onchange="renderNsqfResultTable()" />
                    Both
                </label>
            </div>

            <!-- RC Pass Filter -->
            <div id="nsqfRcPassFilters" class="nsqf-status-filters">
                <strong>RC Result:</strong>

                <label>
                    <input type="radio" name="nsqfRcStatus"
                           value="PASS" onchange="renderNsqfResultTable()" />
                    Pass
                </label>

                <label>
                    <input type="radio" name="nsqfRcStatus"
                           value="NOTPASS" onchange="renderNsqfResultTable()" />
                    Not Pass
                </label>

                <label>
                    <input type="radio" name="nsqfRcStatus"
                           value="ALL" checked="checked"
                           onchange="renderNsqfResultTable()" />
                    Both
                </label>
            </div>

            <!-- Group By -->
            <label class="nsqf-group-option">
                <input type="checkbox" id="nsqfChkGroupRegistration"
                       onchange="renderNsqfResultTable()" />
                Group by Registration No.
            </label>

            <!-- Search -->
            <input type="text"
                   id="nsqfTxtResultSearch"
                   class="nsqf-result-search"
                   placeholder="Search any keyword..."
                   oninput="renderNsqfResultTable()" />

        </div>

        <!-- Record Count -->
        <div id="nsqfResultCount" class="nsqf-result-count"></div>

        <!-- Table -->
        <div class="nsqf-popup-body">
            <div class="nsqf-table-scroll">

                <table id="nsqfTblResult">
                    <thead id="nsqfTblResultHead"></thead>
                    <tbody id="nsqfTblResultBody"></tbody>
                </table>

            </div>
        </div>

    </div>
</div>

    <script type="text/javascript">

var nsqfResultData = [];

function bindNsqfResultPopup(data)
{

    nsqfResultData = Array.isArray(data) ? data : [];

    // Har baar popup khulne par default filters
    document.querySelector('input[name="nsqfPartFilter"][value="ALL"]').checked = true;

    document.querySelector('input[name="nsqfHoStatus"][value="ALL"]'
    ).checked = true;

    document.querySelector('input[name="nsqfRcStatus"][value="ALL"]').checked = true;

    document.getElementById("nsqfChkGroupRegistration").checked = false;
    document.getElementById("nsqfTxtResultSearch").value = "";

    document.getElementById("nsqfResultPopup").style.display = "block";

    renderNsqfResultTable();
}

function closeNsqfResultPopup() {
    document.getElementById("nsqfResultPopup").style.display = "none";
    //hideNsqfLoader();
}

function nsqfGetRadioValue(name) {
    var selected = document.querySelector('input[name="' + name + '"]:checked');

    return selected ? selected.value : "ALL";
}

function nsqfNormalize(value) {
    return value == null ? "" : String(value).trim().toUpperCase();
}

function nsqfEscapeHtml(value) {
    return String(value == null ? "" : value).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;").replace(/'/g, "&#39;");
}

function nsqfIsPass(row) {
    return nsqfNormalize(row["Is Already Pass"]) === "PASS";
}

function nsqfMatchesStatus(row, status) {
    if (status === "ALL") {
        return true;
    }

    var passed = nsqfIsPass(row);

    if (status === "PASS") {
        return passed;
    }

    if (status === "NOTPASS") {
        return !passed;
    }

    return true;
}

function renderNsqfResultTable() {
    var part = nsqfGetRadioValue("nsqfPartFilter");
    var hoStatus = nsqfGetRadioValue("nsqfHoStatus");
    var rcStatus = nsqfGetRadioValue("nsqfRcStatus");
    var serialNo = 0;
    

    var search = nsqfNormalize(document.getElementById("nsqfTxtResultSearch").value);

    var groupByRegistration = document.getElementById("nsqfChkGroupRegistration").checked;

    // Selected Part ke hisaab se status filters show karo
    document.getElementById("nsqfHoPassFilters").style.display = part === "RC" ? "none" : "flex";

    document.getElementById("nsqfRcPassFilters").style.display =part === "HO" ? "none" : "flex";

    var filtered = nsqfResultData.filter(function (row)
    {
      
        var rowPart = nsqfNormalize(row["Part"]);

        // HO / RC filter
         if (part !== "ALL" && rowPart !== part) {
             return false;
         }

        // Part-wise Pass / Not Pass filter
        // if (rowPart === "HO" && !nsqfMatchesStatus(row, hoStatus)) {
        //     return false;
        // }
        //
        // if (rowPart === "RC" && !nsqfMatchesStatus(row, rcStatus)) {
        //     return false;
        // }



        // Part-wise Pass / Not Pass filter
         // if (part === "ALL") {
         //     // ALL selected: RC ya HO ka Pass filter
         //     // selected status ke according records filter honge
         //     if (hoStatus !== "ALL" && rcStatus === "ALL") {
         //         if (!nsqfMatchesStatus(row, hoStatus)) {
         //             return false;
         //         }
         //     }

         //     if (rcStatus !== "ALL" && hoStatus === "ALL") {
         //         if (!nsqfMatchesStatus(row, rcStatus)) {
         //             return false;
         //         }
         //     }

         //     if (hoStatus !== "ALL" && rcStatus !== "ALL") {
         //         if (!nsqfMatchesStatus(row, rowPart === "HO" ? hoStatus : rcStatus)) {
         //             return false;
         //         }
         //     }


         // }
         // else
         // {
         //     if (rowPart === "HO" && !nsqfMatchesStatus(row, hoStatus)) {
         //         return false;
         //     }

         //     if (rowPart === "RC" && !nsqfMatchesStatus(row, rcStatus)) {
         //         return false;
         //     }
         // }


        if (part === "ALL") {
            // ALL selected: RC ya HO ka Pass filter
            // selected status ke according records filter honge
            if (hoStatus === "PASS" && rcStatus === "ALL") {
                if (!nsqfMatchesStatus(row, hoStatus)) {
                    return false;
                }
            }

            if (hoStatus === "NOTPASS" && rcStatus === "ALL") {
                if (!nsqfMatchesStatus(row, hoStatus)) {
                    return false;
                }
            }

            if (hoStatus === "ALL" && rcStatus === "ALL") {
                if (!nsqfMatchesStatus(row, hoStatus)) {
                    return false;
                }
            }

            // RC
            if (rcStatus !== "PASS" && hoStatus === "ALL") {
                if (!nsqfMatchesStatus(row, rcStatus)) {
                    return false;
                }
            }
            if (rcStatus === "PASS" && hoStatus === "ALL") {
                if (!nsqfMatchesStatus(row, rcStatus)) {
                    return false;
                }
            }

            if (hoStatus === "ALL" && rcStatus !== "ALL") {
                if (!nsqfMatchesStatus(row, hoStatus)) {
                    return false;
                }
            }


        }
        else {
            if (rowPart === "HO" && !nsqfMatchesStatus(row, hoStatus)) {
                return false;
            }

            if (rowPart === "RC" && !nsqfMatchesStatus(row, rcStatus)) {
                return false;
            }
        }



        // Keyword search: saare columns mein
        if (search) {
            var found = Object.keys(row).some(function (key) {
                return nsqfNormalize(row[key]).indexOf(search) !== -1;
            });

            if (!found) {
                return false;
            }
        }

        return true;
    });

    // Registration No. ke hisaab se sorting
    if (groupByRegistration) {
        filtered.sort(function (a, b) {
            return nsqfNormalize(a["RegistrationNo"]).localeCompare(
                nsqfNormalize(b["RegistrationNo"]),
                undefined,
                { numeric: true }
            );
        });
    }

    // Record count
    var registrationSet = {};

     filtered.forEach(function (row) {
         registrationSet[nsqfNormalize(row["RegistrationNo"])] = true;
     });

   

    var registrationCount = Object.keys(registrationSet).length;

    document.getElementById("nsqfResultCount").textContent =
        "Total Records: " + filtered.length +
        " | Unique Registrations: " + registrationCount;

    var thead = document.getElementById("nsqfTblResultHead");
    var tbody = document.getElementById("nsqfTblResultBody");

    thead.innerHTML = "";
    tbody.innerHTML = "";

    // DataTable se column names lo
    var columns = nsqfResultData.length ? Object.keys(nsqfResultData[0])
        : [
            "RegistrationNo",
            "EnrollmentNo",
            "Module",
            "Module Name",
            "Month",
            "Year",
            "Is Already Pass",
            "Part"
        ];

    var headerRow = document.createElement("tr");

    columns.forEach(function (column) {
        var th = document.createElement("th");
        th.textContent = column;
        headerRow.appendChild(th);
    });

    thead.appendChild(headerRow);

    if (filtered.length === 0) {
        var emptyRow = document.createElement("tr");
        var emptyCell = document.createElement("td");

        emptyCell.colSpan = columns.length;
        emptyCell.textContent = "No records found.";
        emptyCell.style.textAlign = "center";

        emptyRow.appendChild(emptyCell);
        tbody.appendChild(emptyRow);
        return;
    }

    var previousRegistration = null;

    filtered.forEach(function (row) {
        var registration = nsqfNormalize(row["RegistrationNo"]);

        // Registration-wise group heading
        if (groupByRegistration && registration !== previousRegistration) {

            serialNo = 0; // add new line

            var groupRow = document.createElement("tr");
            groupRow.className = "nsqf-registration-heading";

            var groupCell = document.createElement("td");
            groupCell.colSpan = columns.length;

            groupCell.textContent =
                "Registration No.: " + (row["RegistrationNo"] || "-") +
                " | Enrollment No.: " + (row["EnrollmentNo"] || "-");

            groupRow.appendChild(groupCell);
            tbody.appendChild(groupRow);

            previousRegistration = registration;
        }
        serialNo++; // add new
        var tr = document.createElement("tr");

        columns.forEach(function (column) {
            var td = document.createElement("td");
            var value = row[column];

            // S.No. ko group ke andar sequence mein dikhana
            if (column.toUpperCase() === "S.No.") {

                serialNo++;
                value = serialNo;
            }

            // Result column highlight
            if (column === "Is Already Pass") {
                td.className = nsqfIsPass(row)  ? "nsqf-status-pass"  : "nsqf-status-notpass";
            }

            td.textContent = value == null ? "" : String(value);
            tr.appendChild(td);

            if (!groupByRegistration) { // add new
                previousRegistration = registration;
            }
        });

        tbody.appendChild(tr);
    });




        }



    </script>

    <script type="text/javascript">
function showNsqfLoader(message) {
            var loader = document.getElementById("nsqfLoader");

            //document.getElementById("nsqfLoaderText").textContent = message || "Please wait, processing...";
           // document.getElementById("nsqfLoaderText").textContent = "Please wait, processing...";
            document.getElementById("nsqfLoaderText").textContent = message;
            loader.style.display = "flex";
        }

function hideNsqfLoader()
{
    alert("Hello")
    document.getElementById("nsqfLoader").style.display = "none";
}

function showErrorMesage() {
    var loader = document.getElementById("nsqfLoaderMgs");

    document.getElementById("nsqfLoaderTextMsg").textContent = "Not found Record!";
    loader.style.display = "flex";
}

function closeNsqfLoader() {
            document.getElementById("nsqfLoaderMgs").style.display = "none";
        }
    </script>

</asp:Content>

