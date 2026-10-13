 <%@ Page Title="Exam Venue Details" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true" CodeFile="ExamVenueDetails.aspx.cs" Inherits="HO_ExamVenueDetails" %>

 <asp:Content ID="Content1" ContentPlaceHolderID="head" Runat="Server" debug="false">
    <style type="text/css">
        /* Aggressive overrides to bypass master page height restrictions */
        body, form, html {
            height: auto !important;
            min-height: 100% !important;
            overflow-y: visible !important;
            overflow-x: hidden !important;
        }

        /* Override all content containers */
        #cphContents, 
        div[id*="cphContents"],
        div[id*="ContentPlaceHolder"],
        .content-wrapper,
        .main-content,
        #MainContent,
        div[id*="MainContent"],
        div[id*="UpdatePanel"] {
            height: auto !important;
            max-height: none !important;
            min-height: 1200px !important;
            overflow: visible !important;
        }

        /* Force all parent divs to expand */
        div {
            overflow: visible !important;
        }

        /* Override master page table constraints */
        table {
            height: auto !important;
        }

        /* Make the GridView scrollable container larger */
        .gridview-scroll-container {
            margin-top: 20px;
            margin-bottom: 30px;
            border: 1px solid #ccc;
            background-color: white;
            min-height: 600px !important;
            max-height: none !important;
            width: 100%;
            position: relative;
            overflow: visible !important;
        }

        /* GridView column alignment and wrapping fixes */
        .sample3 {
            width: 100% !important;
            border-collapse: collapse !important;
            table-layout: fixed !important;
        }

        .sample3 th {
            text-align: center !important;
            vertical-align: middle !important;
            padding: 10px 5px !important;
            background-color: #5499c7 !important;
            color: white !important;
            font-weight: bold !important;
            border: 1px solid #ddd !important;
        }

        .sample3 td {
            text-align: center !important;
            vertical-align: middle !important;
            padding: 8px 5px !important;
            border: 1px solid #ddd !important;
            word-wrap: break-word !important;
            overflow-wrap: break-word !important;
        }

        /* Force word wrap for long text columns */
        .sample3 td div {
            white-space: normal !important;
            word-wrap: break-word !important;
            overflow-wrap: break-word !important;
            max-width: 100% !important;
        }

        /* Specific column width enforcement */
        .sample3 col {
            min-width: inherit !important;
        }

        /* Ensure the pager row is always visible and positioned properly */
        .gridview-scroll-container .pager {
            position: relative !important;
            bottom: 0 !important;
            z-index: 10 !important;
        }

        /* Ensure footer doesn't overlap */
        footer, 
        .footer,
        div[class*="footer"],
        div[id*="footer"],
        div[id*="Footer"] {
            position: relative !important;
            bottom: auto !important;
            margin-top: 30px !important;
            clear: both !important;
        }

        /* Pagination controls visibility */
        .navigator,
        table.navigator,
        div[id*="PagingBar"] {
            position: relative !important;
            z-index: 100 !important;
            visibility: visible !important;
            display: table !important;
            margin: 10px auto !important;
        }

        /* Ensure all buttons in navigator are visible */
        .navigator input[type="submit"],
        .navigator input[type="button"],
        .navigator button {
            visibility: visible !important;
            display: inline-block !important;
            position: relative !important;
            z-index: 101 !important;
        }

        /* Add bottom padding to content area */
        #cphContents {
            padding-bottom: 150px !important;
            min-height: 1200px !important;
        }

        /* Force UpdatePanel to expand */
        div[id*="UpdatePanel"] {
            height: auto !important;
            min-height: 1200px !important;
        }

        /* Excel Loading Overlay Styles */
        .loading-overlay {
            position: fixed;
            top: 0;
            left: 0;
            width: 100%;
            height: 100%;
            background-color: rgba(0, 0, 0, 0.5);
            z-index: 9999;
            display: flex;
            justify-content: center;
            align-items: center;
        }
        .loading-content {
            background-color: white;
            padding: 30px;
            border-radius: 8px;
            box-shadow: 0 4px 6px rgba(0, 0, 0, 0.3);
            text-align: center;
        }
        .spinner {
            border: 4px solid #f3f3f3;
            border-top: 4px solid #3498db;
            border-radius: 50%;
            width: 40px;
            height: 40px;
            animation: spin 1s linear infinite;
            margin: 0 auto 15px auto;
        }
        @keyframes spin {
            0% { transform: rotate(0deg); }
            100% { transform: rotate(360deg); }
        }
        .loading-text {
            font-size: 16px;
            font-weight: bold;
            color: #333;
        }
        .time-counter {
            font-size: 14px;
            color: #666;
            margin-top: 10px;
        }

        /* GridView Pager Styling */
        .pager {
            margin-top: 20px !important;
            margin-bottom: 15px !important;
            padding: 12px !important;
            background-color: #f5f5f5 !important;
            border: 1px solid #ddd !important;
            border-radius: 4px !important;
            clear: both !important;
            display: block !important;
            width: 100% !important;
            text-align: center !important;
        }
        .pager table {
            margin: 0 auto !important;
            width: auto !important;
        }
        .pager td {
            padding: 5px !important;
        }
        .pager a {
            text-decoration: none !important;
            padding: 8px 16px !important;
            margin: 0 5px !important;
            border: 1px solid #007bff !important;
            background-color: #007bff !important;
            color: white !important;
            border-radius: 4px !important;
            display: inline-block !important;
            font-weight: 500 !important;
            min-width: 80px !important;
        }
        .pager a:hover {
            background-color: #0056b3 !important;
            border-color: #0056b3 !important;
        }
        .pager span {
            padding: 8px 16px !important;
            margin: 0 5px !important;
            border: 1px solid #ccc !important;
            background-color: #e9ecef !important;
            color: #6c757d !important;
            border-radius: 4px !important;
            display: inline-block !important;
            min-width: 80px !important;
            cursor: not-allowed !important;
        }

        /* Custom Pager Container */
        .custom-pager-container {
            margin-top: 20px;
            margin-bottom: 15px;
            padding: 15px;
            background-color: #f5f5f5;
            border: 1px solid #ddd;
            border-radius: 4px;
            text-align: center;
        }

        .pager-button {
            padding: 8px 16px;
            margin: 0 5px;
            border: 1px solid #007bff;
            background-color: #007bff;
            color: white;
            border-radius: 4px;
            cursor: pointer;
            font-weight: 500;
            min-width: 80px;
        }

        .pager-button:hover {
            background-color: #0056b3;
            border-color: #0056b3;
        }

        .pager-button:disabled {
            background-color: #e9ecef;
            border-color: #ccc;
            color: #6c757d;
            cursor: not-allowed;
        }

        .pager-button-go {
            padding: 8px 12px;
            margin: 0 5px;
            border: 1px solid #28a745;
            background-color: #28a745;
            color: white;
            border-radius: 4px;
            cursor: pointer;
            font-weight: 500;
            min-width: 50px;
        }

        .pager-button-go:hover {
            background-color: #218838;
            border-color: #218838;
        }

        .page-info {
            display: inline-block;
            margin: 0 10px;
            font-weight: 500;
            color: #333;
        }

        .page-textbox {
            width: 50px;
            text-align: center;
            padding: 6px;
            margin: 0 5px;
            border: 1px solid #007bff;
            border-radius: 4px;
            font-weight: bold;
            color: #007bff;
        }

        .page-textbox:focus {
            outline: none;
            border-color: #0056b3;
            box-shadow: 0 0 0 0.2rem rgba(0, 123, 255, 0.25);
        }

        .total-pages {
            font-weight: bold;
            color: #007bff;
        }

        /* Hide default GridView pager */
        .pager-hidden {
            display: none !important;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" Runat="Server">
    Exam Venue Details
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" Runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" Runat="Server">
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" Runat="Server">
    <script type="text/javascript">
        function bypassMasterPageLimits() {
            // Force remove height restrictions from ALL parent elements
            var gridContainer = document.getElementById('gridViewScrollContainer');
            if (gridContainer) {
                var parent = gridContainer.parentElement;
                var iterations = 0;

                // Traverse up to body, removing all height/overflow restrictions
                while (parent && parent.tagName !== 'BODY' && iterations < 30) {
                    parent.style.height = 'auto';
                    parent.style.maxHeight = 'none';
                    parent.style.minHeight = '1200px';
                    parent.style.overflow = 'visible';
                    parent.style.overflowY = 'visible';
                    parent.style.overflowX = 'hidden';

                    // Also fix any table elements that might constrain height
                    if (parent.tagName === 'TD' || parent.tagName === 'TR' || parent.tagName === 'TABLE') {
                        parent.style.height = 'auto';
                    }

                    parent = parent.parentElement;
                    iterations++;
                }

                // Also fix body and form
                document.body.style.height = 'auto';
                document.body.style.minHeight = '1200px';
                document.body.style.overflow = 'visible';
                document.documentElement.style.height = 'auto';
                document.documentElement.style.minHeight = '1200px';
                document.documentElement.style.overflow = 'visible';

                var form = document.forms[0];
                if (form) {
                    form.style.height = 'auto';
                    form.style.minHeight = '1200px';
                    form.style.overflow = 'visible';
                }

                // Fix all tables on the page
                var tables = document.getElementsByTagName('table');
                for (var i = 0; i < tables.length; i++) {
                    tables[i].style.height = 'auto';
                }
            }
        }

        function setGridViewHeight() {
            // First, bypass master page limits
            bypassMasterPageLimits();

            var gridContainer = document.getElementById('gridViewScrollContainer');
            if (gridContainer) {
                // Remove any height restriction - let it grow naturally
                gridContainer.style.maxHeight = 'none';
                gridContainer.style.height = 'auto';
                gridContainer.style.overflow = 'visible';
                gridContainer.style.minHeight = '600px';

                // Only add scroll if content is really large (more than 1000px)
                setTimeout(function() {
                    var gridHeight = gridContainer.scrollHeight;
                    if (gridHeight > 1000) {
                        gridContainer.style.maxHeight = '1000px';
                        gridContainer.style.overflowY = 'auto';
                    } else {
                        gridContainer.style.maxHeight = 'none';
                        gridContainer.style.overflow = 'visible';
                    }
                }, 200);
            }
        }

        // Run on page load
        window.addEventListener('load', function() {
            bypassMasterPageLimits();
            setTimeout(setGridViewHeight, 100);
            setTimeout(bypassMasterPageLimits, 300); // Run again to ensure
            // Make sure loading overlay is hidden on page load
            HideExcelLoading();
        });

        // Run after UpdatePanel postback
        if (typeof Sys !== 'undefined') {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function() {
                bypassMasterPageLimits();
                setTimeout(setGridViewHeight, 100);
                setTimeout(bypassMasterPageLimits, 300);
                // Always hide Excel loading overlay after any postback
                HideExcelLoading();
            });
        }

        // Adjust on window resize
        window.addEventListener('resize', function() {
            bypassMasterPageLimits();
            setGridViewHeight();
        });

        function Validation() {
            if (!isSelected('<%= ddlCourseCategory.ClientID %>', "Course Category"))
                return false;
            if (!isSelected('<%= ddlCourse.ClientID %>', "Course"))
                return false;
            if (!isSelected('<%= ddlExamMonth.ClientID %>', "Exam Month"))
                return false;
            if (!isSelected('<%= ddlExamYear.ClientID %>', "Exam Year"))
                return false;
            return true;
        }
        function isSelected(clientId, name) {
            var e = document.getElementById(clientId);
            if (e != null) {
                if (e.options[e.selectedIndex].value == "0" || e.options[e.selectedIndex].value == "") {
                    alert("Please select " + name);
                    e.focus();
                    return false;
                }
            }
            return true;
        }

        // ========== EXCEL DOWNLOAD FUNCTIONALITY - START ==========
        var excelLoadingInterval;
        var secondsElapsed = 0;

        function ShowExcelLoading() {
            if (!Validation()) {
                return false;
            }

            // Show loading overlay
            document.getElementById('excelLoadingOverlay').style.display = 'flex';
            secondsElapsed = 0;
            document.getElementById('timeElapsed').innerText = '0';

            // Start timer
            excelLoadingInterval = setInterval(function () {
                secondsElapsed++;
                document.getElementById('timeElapsed').innerText = secondsElapsed;
            }, 1000);

            // Hide loading after 15 seconds (safety timeout)
            setTimeout(function () {
                HideExcelLoading();
            }, 15000);

            return true;
        }

        function HideExcelLoading() {
            clearInterval(excelLoadingInterval);
            var overlay = document.getElementById('excelLoadingOverlay');
            if (overlay) {
                overlay.style.display = 'none';
            }
        }

        // Auto-hide when page unloads (Excel download completes)
        window.addEventListener('beforeunload', function () {
            HideExcelLoading();
        });
        // ========== EXCEL DOWNLOAD FUNCTIONALITY - END ==========

        // ========== CUSTOM PAGE NAVIGATION - START ==========
        function handlePageEnter(event) {
            if (event.keyCode === 13 || event.which === 13) {
                event.preventDefault();
                // Trigger the hidden Go button
                var goButton = document.getElementById('<%= btnGoToPageBottom.ClientID %>');
                if (goButton) {
                    goButton.click();
                }
                return false;
            }
            // Allow only numbers
            var charCode = (event.which) ? event.which : event.keyCode;
            if (charCode > 31 && (charCode < 48 || charCode > 57)) {
                return false;
            }
            return true;
        }
        // ========== CUSTOM PAGE NAVIGATION - END ==========
    </script>

    <asp:UpdatePanel ID="UpdatePanel1" runat="server">
        <ContentTemplate>
            <table class="sample2" cellpadding="0" cellspacing="0" width="100%">
                <tr>
                    <td style="width:20%">
                        <asp:Label ID="lblCourseCategory" runat="server" Font-Bold="true" Text="Course Category &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlCourseCategory" runat="server" Height="20px" Width="200px" AutoPostBack="true" OnSelectedIndexChanged="ddlCourseCategory_SelectedIndexChanged">
                            <asp:ListItem Value="0">-- Select One --</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblCourse" runat="server" Font-Bold="true" Text="Course &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlCourse" runat="server" Height="20px" Width="200px">
                            <asp:ListItem Value="0">-- Select One --</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblExamMonth" runat="server" Font-Bold="true" Text="Exam Month &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlExamMonth" runat="server" Height="20px" Width="200px">
                            <asp:ListItem Value="0">-- Select One --</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblExamYear" runat="server" Font-Bold="true" Text="Exam Year &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlExamYear" runat="server" Height="20px" Width="200px">
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td style="width:20%">
                        <asp:Label ID="Label6" runat="server" Font-Bold="true" Text="Exam Mode"></asp:Label>
                    </td>
                    <td style="width:30%">
                        <asp:DropDownList ID="ddlExamMode" runat="server" Height="20px" Width="200px" OnSelectedIndexChanged="ddlExamMode_SelectedIndexChanged">
                            <asp:ListItem Value="0">-- Select All --</asp:ListItem>
                            <asp:ListItem Value="Online">Online</asp:ListItem>
                            <asp:ListItem Value="Offline">Offline</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblExamType" runat="server" Font-Bold="true" Text="Module Type"></asp:Label>
                    </td>
                    <td style="width:30%">
                        <asp:DropDownList ID="ddlExamType" runat="server" Height="20px" Width="200px">
                            <asp:ListItem Value="0">-- Select All --</asp:ListItem>
                            <asp:ListItem Value="Theory">Theory</asp:ListItem>
                            <asp:ListItem Value="Practical">Practical</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td colspan="2" style="text-align: center">
                        <asp:Button ID="btnShowData" runat="server" Height="25px" Text="Show Details" Width="130px"
                            OnClick="btnShowData_Click" OnClientClick="return Validation(); " />
                        <asp:Button ID="btnReset" runat="server" Height="25px" Text="Reset" Width="130px"
                            OnClick="btnReset_Click" style="margin-left: 10px;" />
                        <asp:Button ID="btnExportToExcel" runat="server" Height="25px" Text="Export to Excel" Width="130px"
                            OnClick="btnExportToExcel_Click" OnClientClick="return ShowExcelLoading(); " style="margin-left: 10px;" />
                    </td>
                </tr>
            </table>

            <!-- Excel Loading Overlay with Timer -->
            <div id="excelLoadingOverlay" class="loading-overlay" style="display: none;">
                <div class="loading-content">
                    <div class="spinner"></div>
                    <div class="loading-text">📊 Generating Excel File...</div>
                    <div class="time-counter">Time elapsed: <span id="timeElapsed">0</span> seconds</div>
                </div>
            </div>

            <div id="gridViewScrollContainer" class="gridview-scroll-container" style="display: none;">
                <asp:GridView ID="gvExamVenueDetails" runat="server" AutoGenerateColumns="False"
                    CssClass="sample3" Width="100%" CellPadding="4" EmptyDataText="No Data Found"
                    OnRowDataBound="gvExamVenueDetails_RowDataBound" style="table-layout: fixed;"
                    AllowPaging="True" PageSize="7" OnPageIndexChanging="gvExamVenueDetails_PageIndexChanging">
                    <HeaderStyle CssClass="head1" Wrap="false" HorizontalAlign="Center" />
                    <AlternatingRowStyle CssClass="gdalternate1" />
                    <RowStyle CssClass="gdrow1" HorizontalAlign="Center" />
                    <PagerStyle CssClass="pager-hidden" />
                    <PagerSettings Mode="NextPreviousFirstLast" 
                        Position="Top" />
                    <Columns>
                        <asp:BoundField DataField="Venue Code" HeaderText="Venue Code"
                            HeaderStyle-Wrap="false" ItemStyle-Wrap="false" ItemStyle-Width="100px" HeaderStyle-Width="100px" 
                            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="Exam Venue" HeaderText="Exam Venue"
                            HeaderStyle-Wrap="false" ItemStyle-Wrap="true" ItemStyle-Width="180px" HeaderStyle-Width="180px" 
                            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
                        <asp:TemplateField HeaderText="Venue Address">
                            <ItemTemplate>
                                <div style="white-space: normal; word-wrap: break-word; padding: 5px; line-height: 1.4; text-align: left;">
                                    <%# Eval("Venue Address") %>
                                </div>
                            </ItemTemplate>
                            <ItemStyle Width="200px" VerticalAlign="Top" HorizontalAlign="Left" />
                            <HeaderStyle Width="200px" HorizontalAlign="Center" />
                        </asp:TemplateField>
                        <asp:BoundField DataField="Candidate Count" HeaderText="Candidate Count"
                            HeaderStyle-Wrap="false" ItemStyle-Wrap="false" ItemStyle-Width="120px" HeaderStyle-Width="120px" 
                            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="ExamMode" HeaderText="Exam Mode"
                            HeaderStyle-Wrap="false" ItemStyle-Wrap="false" ItemStyle-Width="100px" HeaderStyle-Width="100px" 
                            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
                        <asp:TemplateField HeaderText="Course Names">
                            <ItemTemplate>
                                <div style="white-space: normal; word-wrap: break-word; padding: 5px; line-height: 1.4; text-align: left;">
                                    <%# Eval("Course Names") %>
                                </div>
                            </ItemTemplate>
                            <ItemStyle Width="180px" VerticalAlign="Top" HorizontalAlign="Left" />
                            <HeaderStyle Width="180px" HorizontalAlign="Center" />
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Preview">
                            <HeaderStyle Wrap="false" Width="80px" HorizontalAlign="Center" />
                            <ItemStyle Wrap="false" HorizontalAlign="Center" Width="80px" />
                            <ItemTemplate>
                                <asp:HyperLink ID="lnkViewAdmitCard" runat="server" Text="Preview"
                                    ForeColor="Blue" Font-Underline="true"></asp:HyperLink>
                                <asp:HiddenField ID="hdnFirstAppID" runat="server"
                                    Value='<%# ((System.Data.DataRowView)Container.DataItem).Row.Table.Columns.Contains("FirstAppID") ? Eval("FirstAppID") : "" %>' />
                                <asp:HiddenField ID="hdnCourseID" runat="server"
                                    Value='<%# ((System.Data.DataRowView)Container.DataItem).Row.Table.Columns.Contains("CourseID") ? Eval("CourseID") : "" %>' />
                                <asp:HiddenField ID="hdnExamMode" runat="server"
                                    Value='<%# ((System.Data.DataRowView)Container.DataItem).Row.Table.Columns.Contains("ExamMode") ? Eval("ExamMode") : "" %>' />
                                <asp:HiddenField ID="hdnExamType" runat="server"
                                    Value='<%# ((System.Data.DataRowView)Container.DataItem).Row.Table.Columns.Contains("ExamType") ? Eval("ExamType") : "" %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

            <!-- Custom Page Navigator - Bottom -->
            <div id="customPagerBottom" class="custom-pager-container" style="display: none;">
                <asp:Button ID="btnFirstBottom" runat="server" Text="First" OnClick="btnFirst_Click" CssClass="pager-button" />
                <asp:Button ID="btnPreviousBottom" runat="server" Text="Previous" OnClick="btnPrevious_Click" CssClass="pager-button" />
                <span class="page-info">
                    Page 
                    <asp:TextBox ID="txtPageNumberBottom" runat="server" CssClass="page-textbox" Text="1" onkeypress="return handlePageEnter(event);" />
                    of 
                    <asp:Label ID="lblTotalPagesBottom" runat="server" Text="1" CssClass="total-pages" />
                </span>
                <asp:Button ID="btnNextBottom" runat="server" Text="Next" OnClick="btnNext_Click" CssClass="pager-button" />
                <asp:Button ID="btnLastBottom" runat="server" Text="Last" OnClick="btnLast_Click" CssClass="pager-button" />
                <asp:Button ID="btnGoToPageBottom" runat="server" Text="Go" OnClick="btnGoToPage_Click" CssClass="pager-button-go" style="display:none;" />
            </div>
        </ContentTemplate>
        <Triggers>
            <asp:PostBackTrigger ControlID="btnExportToExcel" />
        </Triggers>
    </asp:UpdatePanel>

</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" Runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" Runat="Server">
</asp:Content>

