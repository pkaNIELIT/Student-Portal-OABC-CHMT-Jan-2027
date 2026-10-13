using EConnect;
using EConnect.Connections;
using EConnect.DAL;
using EConnect.NIELIT;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

public partial class PostExamDisclosureSchedule : BasePage

{
    private const int PAGE_SIZE = 20;
    private const string DISCLOSURE_SMS_TEMPLATE_ID = "REPLACE_WITH_APPROVED_DLT_TEMPLATE_ID";
    private const string SESSION_CANDIDATES_KEY = "DisclosureCandidates_DT";
    private const string SESSION_BASE_CANDIDATES_KEY = "DisclosureBaseCandidates_DT";
    private const string FILTER_SESSION_KEY = "DisclosureFilter_Selection";


    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            if (!IsSessionAlive())
            {
                Response.Redirect("~/index.aspx");
                return;
            }

            if (!Page.IsPostBack)
            {
                LoadExamYears();
                LoadCourseCategories();
                ResetCourseNameDropdown();

                divCandidates.Visible = false;
                btnRegSearch.Enabled = false;
                btnClearRegSearch.Enabled = false;
            }
        }
        catch (Exception ex)
        {
            ShowError("Error: " + ex.Message);
        }
    }

    // LOAD EXAM YEARS
    private void LoadExamYears()
    {
        try
        {
            string sql = @"
                SELECT DISTINCT e.Exam_Year
                FROM Exam e
                WHERE e.Exam_Year IN (
                		YEAR(GETDATE()) - 1
                		,YEAR(GETDATE())
                		,YEAR(GETDATE()) + 1
                		)
                ORDER BY e.Exam_Year DESC";


            DataTable dt =
                EConnect.Utils.Data.DbUtility.GetDataTable(
                    sql,
                    new EConnect.Connections.SqlCon(),
                    null,
                    CommandType.Text,
                    false);


            ddlExamYear.Items.Clear();

            ddlExamYear.Items.Add(
                new ListItem(
                    "-- Select Year --",
                    "0"
                ));


            foreach (DataRow row in dt.Rows)
            {
                string year =
                    row["Exam_Year"].ToString();

                ddlExamYear.Items.Add(
                    new ListItem(
                        year,
                        year
                    ));
            }


            ddlExamMonth.Items.Clear();

            ddlExamMonth.Items.Add(
                new ListItem(
                    "-- Select Month --",
                    "0"
                ));
        }
        catch (Exception ex)
        {
            ShowError(
                "Error loading exam years: " +
                ex.Message
            );
        }
    }


    // ============================================================
    // LOAD EXAM MONTHS
    // ============================================================

    private void LoadExamMonths()
    {
        ddlExamMonth.Items.Clear();

        ddlExamMonth.Items.Add(
            new ListItem(
                "-- Select Month --",
                "0"
            ));


        if (ddlExamYear.SelectedValue == "0")
            return;


        ddlExamMonth.Items.Add(
            new ListItem("January", "1")
        );

        ddlExamMonth.Items.Add(
            new ListItem("July", "7")
        );
    }
    private void LoadCourseCategories()
    {
        try
        {
            ResetCourseCategoryDropdown();

            string sql = @"
                   SELECT DISTINCT
                       cc.ID   AS ID,
                       cc.Name AS Name
                FROM Course_Category cc where Id in (1,3)
                ORDER BY cc.Name";

            DataTable dt =
                EConnect.Utils.Data.DbUtility.GetDataTable(
                    sql,
                    new EConnect.Connections.SqlCon(),
                    null,
                    CommandType.Text,
                    false);

            foreach (DataRow row in dt.Rows)
            {
                ddlCourseCategory.Items.Add(
                    new ListItem(
                        row["Name"].ToString(),
                        row["ID"].ToString()
                    ));
            }
        }
        catch (Exception ex)
        {
            ShowError(
                "Error loading course categories: " +
                ex.Message
            );
        }
    }


    private void ResetCourseCategoryDropdown()
    {
        ddlCourseCategory.Items.Clear();

        ddlCourseCategory.Items.Add(
            new ListItem(
                "-- Select Course Category --",
                "0"
            ));
    }

    private void LoadCourseNames(int courseCategoryId)
    {
        try
        {
            ResetCourseNameDropdown();

            if (courseCategoryId == 0)
                return;

            string sql = @"
            SELECT
                [ID],
                [NAME]
            FROM [Course]
            WHERE [IsActive] = 1
              AND [Course_Category_ID] = @CourseCatId
            ORDER BY [Display_Order]";

            SqlParameter[] parameters =
            {
            new SqlParameter("@CourseCatId", courseCategoryId)
        };

            DataTable dt =
                EConnect.Utils.Data.DbUtility.GetDataTable(
                    sql,
                    new EConnect.Connections.SqlCon(),
                    parameters,
                    CommandType.Text,
                    false);

            foreach (DataRow row in dt.Rows)
            {
                ddlCourseName.Items.Add(
                    new ListItem(
                        row["NAME"].ToString(),
                        row["ID"].ToString()
                    ));
            }
        }
        catch (Exception ex)
        {
            ShowError(
                "Error loading courses: " + ex.Message
            );
        }
    }

    private void ResetCourseNameDropdown()
    {
        ddlCourseName.Items.Clear();

        ddlCourseName.Items.Add(
            new ListItem(
                "-- Select Course --",
                "0"
            ));
    }


    protected void ddlExamYear_SelectedIndexChanged(
        object sender,
        EventArgs e)
    {
        try
        {
            LoadExamMonths();
        }
        catch (Exception ex)
        {
            ShowError("Error: " + ex.Message);
        }
    }
    protected void ddlCourseCategory_SelectedIndexChanged(
        object sender,
        EventArgs e)
    {
        try
        {
            int categoryId =
                Convert.ToInt32(
                    ddlCourseCategory.SelectedValue
                );

            LoadCourseNames(categoryId);
        }
        catch (Exception ex)
        {
            ShowError("Error: " + ex.Message);
        }
    }
    protected void btnLoadCandidates_Click(
        object sender,
        EventArgs e)
    {
        try
        {
            ClearMessage();


            if (!ValidateFilters())
                return;


            var filter = new FilterSelection
            {
                CourseCategoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue),
                CourseId = Convert.ToInt32(ddlCourseName.SelectedValue),
                ExamYear = Convert.ToInt32(ddlExamYear.SelectedValue),
                ExamMonth = Convert.ToInt32(ddlExamMonth.SelectedValue),
                RegistrationNumber = null
            };

            Session[FILTER_SESSION_KEY] = filter;

            txtRegNo.Text = "";

            gvCandidates.PageIndex = 0;

            LoadCandidates();
        }
        catch (Exception ex)
        {
            ShowError(
                "Error loading candidates: " +
                ex.Message
            );
        }
    }


 
    private bool ValidateFilters()
    {
        if (ddlExamYear.SelectedValue == "0")
        {
            ShowError("Please select Exam Year.");
            return false;
        }


        if (ddlExamMonth.SelectedValue == "0")
        {
            ShowError("Please select Exam Month.");
            return false;
        }


        if (ddlCourseCategory.SelectedValue == "0")
        {
            ShowError("Please select Course Category.");
            return false;
        }

        if (ddlCourseName.SelectedValue == "0")
        {
            ShowError("Please select Course Name.");
            return false;
        }


        return true;
    }

    protected void btnRegSearch_Click(object sender, EventArgs e)
    {
        try
        {
            ClearMessage();

            string regNo = (txtRegNo.Text ?? "").Trim();

            if (string.IsNullOrEmpty(regNo))
            {
                ShowError("Please enter a Registration Number to search.");
                return;
            }

            if (!ValidateFilters())
            {
                return;
            }

            DataTable loadedDt =
                Session[SESSION_BASE_CANDIDATES_KEY] as DataTable;

            if (loadedDt == null)
            {
                ShowError(
                    "Please select Course Category, Course Name, Exam Year " +
                    "and Exam Month, then click 'Show Candidates' first."
                );
                return;
            }

            FilterSelection loadedFilter =
                Session[FILTER_SESSION_KEY] as FilterSelection;

            if (loadedFilter == null ||
                loadedFilter.CourseCategoryId !=
                    Convert.ToInt32(ddlCourseCategory.SelectedValue) ||
                loadedFilter.CourseId !=
                    Convert.ToInt32(ddlCourseName.SelectedValue) ||
                loadedFilter.ExamYear !=
                    Convert.ToInt32(ddlExamYear.SelectedValue) ||
                loadedFilter.ExamMonth !=
                    Convert.ToInt32(ddlExamMonth.SelectedValue))
            {
                ShowError(
                    "The selected filters have changed. " +
                    "Please click 'Show Candidates' again before searching by Registration Number."
                );
                return;
            }

            string escapedRegNo = regNo.Replace("'", "''");

            DataView view = loadedDt.DefaultView;

            // Exact Registration Number match.
            view.RowFilter =
                "RegistrationNo = '" + escapedRegNo + "'";

            DataTable filteredDt = view.ToTable();

            if (filteredDt.Rows.Count == 0)
            {
                gvCandidates.DataSource = null;
                gvCandidates.DataBind();

                divCandidates.Visible = true;

                lblCandidateCount.Text = "";

                lblFilterSummary.Text =
                    "<b>Registration No:</b> " +
                    Server.HtmlEncode(regNo);

                btnSave.Enabled = false;
                btnApplyDate.Enabled = false;
                btnApplyTime.Enabled = false;

                ShowError(
                    "No candidate with Registration Number " +
                    Server.HtmlEncode(regNo) +
                    " was found in the loaded candidate list."
                );

                return;
            }

            loadedFilter.RegistrationNumber = regNo;
            Session[FILTER_SESSION_KEY] = loadedFilter;

            gvCandidates.PageIndex = 0;

            BindCandidateDataTable(filteredDt);
        }
        catch (Exception ex)
        {
            ShowError(
                "Error searching by Registration Number: " +
                ex.Message
            );
        }
    }


    protected void btnClearRegSearch_Click(
        object sender,
        EventArgs e)
    {
        try
        {
            ClearMessage();

            txtRegNo.Text = "";

            if (ValidateFilters())
            {
                var filter = new FilterSelection
                {
                    CourseCategoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue),
                    CourseId = Convert.ToInt32(ddlCourseName.SelectedValue),
                    ExamYear = Convert.ToInt32(ddlExamYear.SelectedValue),
                    ExamMonth = Convert.ToInt32(ddlExamMonth.SelectedValue),
                    RegistrationNumber = null
                };

                Session[FILTER_SESSION_KEY] = filter;

                gvCandidates.PageIndex = 0;

                LoadCandidates();
            }
            else
            {
                ClearMessage();
                Session[FILTER_SESSION_KEY] = null;
                Session[SESSION_CANDIDATES_KEY] = null;
                Session[SESSION_BASE_CANDIDATES_KEY] = null;
                divCandidates.Visible = false;
            }
        }
        catch (Exception ex)
        {
            ShowError(
                "Error clearing Registration Number search: " +
                ex.Message
            );
        }
    }


    private int SafeToInt(string value)
    {
        int result;
        return int.TryParse(value, out result) ? result : 0;
    }


    private DataTable GetCandidates(FilterSelection filter)
    {
        string sql =
            BuildCandidateSelectSql(@"
            
            AND cpa.Course_ID          = @CourseID
            AND e.Exam_Year            = @ExamYear
            AND e.Exam_Month           = @ExamMonth")
            + "\n ORDER BY cand.ID";

        SqlParameter[] parameters =
        {
        new SqlParameter("@CourseCategoryID", filter.CourseCategoryId),
        new SqlParameter("@CourseID", filter.CourseId),
        new SqlParameter("@ExamYear", filter.ExamYear),
        new SqlParameter("@ExamMonth", filter.ExamMonth)
    };

        return EConnect.Utils.Data.DbUtility.GetDataTable(
            sql,
            new EConnect.Connections.SqlCon(),
            parameters,
            CommandType.Text,
            false
        );
    }


    private string BuildCandidateSelectSql(string extraWhereClause)
    {
        return @"
           
                SELECT cpa.ID AS ApplicationID
                	,cpa.Application_Number AS ApplicationNo
                	,cpa.Registration_Number AS RegistrationNo
                	--,cea.Candidate_ID AS CandidateID
                	,cand.Name AS CandidateName
                	--,cea.Roll_Number AS RollNumber
                	,c.Name AS CourseName
                	--,cpa.Module_ID AS ModuleID
                	,m.Name AS ModuleName
                	,cpa.Contact_Number AS ContactNumber
                	,cpa.Email AS Email
                	,cpa.Disclosure_Date AS Disclosure_Date
                	,CASE 
                		WHEN cpa.Disclosure_Date IS NOT NULL
                			THEN ISNULL(cpa.Disclosure_Time, '')
                		ELSE ''
                		END AS Disclosure_Time
                	,ISNULL(cpa.Email_Status, '') AS Email_Status
                	,ISNULL(cpa.Sms_Status, '') AS Sms_Status
                	,
                
                	ISNULL(cpa.Disclosure_Status, 'Pending') AS Disclosure_Status
                FROM Course_PostExam_Application cpa
                --INNER JOIN Course_Exam_Application cea ON cea.ID = cpa.Course_Exam_Appl_ID
                INNER JOIN Candidate cand ON cand.ID = cpa.Candidate_ID
                INNER JOIN Course c ON c.ID = cpa.Course_ID
                INNER JOIN Exam e ON e.ID = cpa.Exam_ID
                INNER JOIN Module m ON m.ID = cpa.Module_ID
                	AND cpa.Payment_Status_ID = 2 -- Paid
                	AND cpa.Application_Status_ID = 10
                	AND cpa.Request_Type_ID = 2 -- Disclosure request type
                
                	AND (
                		ISNULL(cpa.Email, '') <> ''
                		OR ISNULL(cpa.Contact_Number, '') <> ''
                		) "
            + extraWhereClause;
    }

    private void BindCandidateDataTable(DataTable dt)
    {
        // Helper columns used by the markup / RowDataBound / Save logic.
        if (!dt.Columns.Contains("DisclosureDateStr"))
            dt.Columns.Add("DisclosureDateStr", typeof(string));

        if (!dt.Columns.Contains("IsLocked"))
            dt.Columns.Add("IsLocked", typeof(bool));

        foreach (DataRow row in dt.Rows)
        {
      
            bool isAssigned = string.Equals(
                row["Disclosure_Status"].ToString(),
                "Assigned",
                StringComparison.OrdinalIgnoreCase);

            bool hasDate = row["Disclosure_Date"] != DBNull.Value;
            bool hasTime = row["Disclosure_Time"] != DBNull.Value
                           && !string.IsNullOrEmpty(row["Disclosure_Time"].ToString());

            if (hasDate)
            {
                DateTime d = Convert.ToDateTime(row["Disclosure_Date"]);
                row["DisclosureDateStr"] = d.ToString("yyyy-MM-dd");
            }
            else
            {
                row["DisclosureDateStr"] = "";
            }

            row["IsLocked"] = isAssigned || (hasDate && hasTime);
        }

        // Aliases matching the markup's DataField names.
        if (!dt.Columns.Contains("DisclosureTime"))
        {
            dt.Columns.Add(
                "DisclosureTime",
                typeof(string)
            ).Expression = "Disclosure_Time";
        }

        if (!dt.Columns.Contains("EmailStatus"))
        {
            dt.Columns.Add(
                "EmailStatus",
                typeof(string)
            ).Expression = "Email_Status";
        }

        if (!dt.Columns.Contains("SmsStatus"))
        {
            dt.Columns.Add(
                "SmsStatus",
                typeof(string)
            ).Expression = "Sms_Status";
        }

        // Store the currently displayed dataset.
        Session[SESSION_CANDIDATES_KEY] = dt;

        divCandidates.Visible = true;

        if (dt.Rows.Count == 0)
        {
            btnRegSearch.Enabled = false;
            btnClearRegSearch.Enabled = false;

            gvCandidates.DataSource = null;
            gvCandidates.DataBind();

            lblCandidateCount.Text =
                "No candidates found.";

            lblFilterSummary.Text =
                "No records found for the selected criteria.";

            btnSave.Enabled = false;
            btnApplyDate.Enabled = false;
            btnApplyTime.Enabled = false;

            txtCommonDate.Enabled = false;
            fsMasterTime.Attributes["disabled"] = "disabled";

            return;
        }


        btnRegSearch.Enabled = true;
        btnClearRegSearch.Enabled = true;

        gvCandidates.DataSource = dt;
        gvCandidates.DataBind();

        int distinctCandidateCount =
            dt.AsEnumerable()
              .Select(r => r["RegistrationNo"] == DBNull.Value ? string.Empty : r["RegistrationNo"].ToString())
              .Distinct(StringComparer.OrdinalIgnoreCase)
              .Count();

        lblCandidateCount.Text =
            "Total Candidates: " +
            distinctCandidateCount.ToString();

        int distinctModuleCount =
            dt.AsEnumerable()
              .Select(r => r["ModuleName"] == DBNull.Value ? string.Empty : r["ModuleName"].ToString())
              .Distinct()
              .Count();

        FilterSelection filter =
            Session[FILTER_SESSION_KEY] as FilterSelection;

        if (filter != null &&
            !string.IsNullOrWhiteSpace(filter.RegistrationNumber))
        {
            lblFilterSummary.Text =
                "<div class='summary-grid'>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Registration No</span>" +
                "<span class='s-value'>" + Server.HtmlEncode(filter.RegistrationNumber) + "</span>" +
                "</div>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Candidate</span>" +
                "<span class='s-value'>" + Server.HtmlEncode(dt.Rows[0]["CandidateName"].ToString()) + "</span>" +
                "</div>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Total Modules</span>" +
                "<span class='s-value'>" + distinctModuleCount + "</span>" +
                "</div>" +

                "</div>";
        }
        else if (filter != null)
        {
            string monthName =
                CultureInfo.CurrentCulture
                    .DateTimeFormat
                    .GetMonthName(filter.ExamMonth);

            lblFilterSummary.Text =
                "<div class='summary-grid'>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Exam Period</span>" +
                "<span class='s-value'>" + monthName + " " + filter.ExamYear + "</span>" +
                "</div>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Course Category</span>" +
                "<span class='s-value'>" + Server.HtmlEncode(ddlCourseCategory.SelectedItem.Text) + "</span>" +
                "</div>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Course</span>" +
                "<span class='s-value'>" + Server.HtmlEncode(ddlCourseName.SelectedItem.Text) + "</span>" +
                "</div>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Total Candidates</span>" +
                "<span class='s-value'>" + distinctCandidateCount + "</span>" +
                "</div>" +

                "<div class='summary-item'>" +
                "<span class='s-label'>Total Modules</span>" +
                "<span class='s-value'>" + distinctModuleCount + "</span>" +
                "</div>" +

                "</div>";
        }

        // A row is locked only when BOTH Disclosure_Date AND non-empty Disclosure_Time are saved.
        bool allLocked =
            dt.Rows.Count > 0 &&
            dt.AsEnumerable()
              .All(r => r["Disclosure_Date"] != DBNull.Value
                     && r["Disclosure_Time"] != DBNull.Value
                     && !string.IsNullOrEmpty(r["Disclosure_Time"].ToString()));

        btnSave.Enabled = !allLocked;
        btnApplyDate.Enabled = !allLocked;
        btnApplyTime.Enabled = !allLocked;

        txtCommonDate.Enabled = !allLocked;

        txtCommonDate.Attributes["min"] =
            DateTime.Today.ToString("yyyy-MM-dd");

        if (allLocked)
        {
            fsMasterTime.Attributes["disabled"] =
                "disabled";

            ShowSuccess(
                "All candidates in this list have already been assigned a " +
                "Disclosure Date & Time and notified. No further changes are allowed."
            );
        }
        else
        {
            fsMasterTime.Attributes.Remove("disabled");
        }
    }

    // resetPage=true (default) is used by "Show Candidates" and paging;
    // resetPage=false is used by btnSave_Click to stay on the same page after save.
    private void LoadCandidates(bool resetPage = true)
    {
        var filter =
            Session[FILTER_SESSION_KEY] as FilterSelection;

        if (filter == null)
        {
            ShowError(
                "Your session has expired. Please select the filters " +
                "and click Load Candidates again."
            );

            divCandidates.Visible = false;
            return;
        }



        DataTable dt = GetCandidates(filter);

     
        Session[SESSION_BASE_CANDIDATES_KEY] = dt;

        if (resetPage)
            gvCandidates.PageIndex = 0;

        BindCandidateDataTable(dt);
    }


    protected void gvCandidates_PageIndexChanging(
        object sender,
        GridViewPageEventArgs e)
    {
        try
        {
            gvCandidates.PageIndex = e.NewPageIndex;

            FilterSelection filter =
                Session[FILTER_SESSION_KEY] as FilterSelection;

            if (filter != null &&
                !string.IsNullOrWhiteSpace(filter.RegistrationNumber))
            {
                DataTable filteredDt =
                    Session[SESSION_CANDIDATES_KEY] as DataTable;

                if (filteredDt == null)
                {
                    ShowError(
                        "The candidate search result is no longer available. " +
                        "Please click 'Show Candidates' again."
                    );
                    return;
                }

                BindCandidateDataTable(filteredDt);
            }
            else
            {
                LoadCandidates(false);
            }
        }
        catch (Exception ex)
        {
            ShowError(
                "Error changing page: " +
                ex.Message
            );
        }
    }


    protected void gvCandidates_RowDataBound(
        object sender,
        GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        DataRowView drv = e.Row.DataItem as DataRowView;

        if (drv == null)
            return;

        bool isLocked =
            drv["IsLocked"] != DBNull.Value &&
            Convert.ToBoolean(drv["IsLocked"]);

        if (!isLocked)
            return;

        TextBox txtDate = e.Row.FindControl("txtDisclosureDate") as TextBox;
        HtmlInputControl txtTime = e.Row.FindControl("txtDisclosureTime") as HtmlInputControl;
        HtmlGenericControl timeCellDiv = e.Row.FindControl("timeCellDiv") as HtmlGenericControl;
        HtmlGenericControl lblDateLocked = e.Row.FindControl("lblDateLocked") as HtmlGenericControl;
        HtmlGenericControl lblTimeLocked = e.Row.FindControl("lblTimeLocked") as HtmlGenericControl;
        HtmlGenericControl lockedBadgeDate = e.Row.FindControl("lockedBadgeDate") as HtmlGenericControl;
        HtmlGenericControl lockedBadgeTime = e.Row.FindControl("lockedBadgeTime") as HtmlGenericControl;

        // ---- Date column ----
        if (txtDate != null)
        {
            txtDate.Visible = false;
        }

        if (lblDateLocked != null)
        {
            string dateStr = drv["DisclosureDateStr"] != null ? drv["DisclosureDateStr"].ToString() : "";
            DateTime parsedDate;
            lblDateLocked.InnerText =
                DateTime.TryParseExact(dateStr, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out parsedDate)
                    ? parsedDate.ToString("dd-MMM-yyyy")
                    : dateStr;
            lblDateLocked.Visible = true;
        }

        if (lockedBadgeDate != null)
            lockedBadgeDate.Visible = true;

        // ---- Time column ----
        if (timeCellDiv != null)
        {
            timeCellDiv.Visible = false;
        }

        if (lblTimeLocked != null)
        {
            string timeStr = txtTime != null ? txtTime.Value : "";
            DateTime parsedTime;
            lblTimeLocked.InnerText =
                DateTime.TryParseExact(timeStr, "HH:mm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out parsedTime)
                    ? parsedTime.ToString("hh:mm tt")
                    : timeStr;
            lblTimeLocked.Visible = true;
        }

        if (lockedBadgeTime != null)
            lockedBadgeTime.Visible = true;

  
    }


    protected void btnSave_Click(
        object sender,
        EventArgs e)
    {
        try
        {
            ClearMessage();

            DataTable sessionDt =
                Session[SESSION_CANDIDATES_KEY] as DataTable;

            if (sessionDt == null)
            {
                ShowError(
                    "Your session has expired. Please reload the candidates and try again."
                );
                return;
            }

            if (gvCandidates.Rows.Count == 0)
            {
                ShowError("There are no candidates to save.");
                return;
            }

            int selectedCount = 0;
            int savedCount = 0;
            int emailSentCount = 0;
            int smsSentCount = 0;
            int skippedLockedCount = 0;

       
            int rowsWithDateOnly = 0;
            int rowsWithTimeOnly = 0;
            int rowsWithNeither = 0;

            StringBuilder rowErrors =
                new StringBuilder();

            for (int i = 0; i < gvCandidates.Rows.Count; i++)
            {
                GridViewRow gvRow = gvCandidates.Rows[i];

                if (gvRow.RowType != DataControlRowType.DataRow)
                    continue;

                TextBox txtDate =
                    gvRow.FindControl("txtDisclosureDate") as TextBox;
                HtmlInputControl hdnDate =
                    gvRow.FindControl("hdnDisclosureDate") as HtmlInputControl;

                HtmlInputControl txtTime =
                    gvRow.FindControl("txtDisclosureTime") as HtmlInputControl;

                string dateValue =
                    hdnDate != null && !string.IsNullOrWhiteSpace(hdnDate.Value)
                        ? hdnDate.Value.Trim()
                        : (txtDate != null ? (txtDate.Text ?? "").Trim() : "");

                string timeValue =
                    txtTime != null ? (txtTime.Value ?? "").Trim() : "";

                bool hasDate =
                    !string.IsNullOrWhiteSpace(dateValue);

                bool hasTime =
                    !string.IsNullOrWhiteSpace(timeValue);

              
                System.Diagnostics.Debug.WriteLine(
                    "DISCLOSURE SAVE | Row=" + (i + 1) +
                    " | hdnDate=" + (hdnDate != null ? "found" : "NULL") +
                    " | TimeControl=" + (txtTime != null ? "found" : "NULL") +
                    " | hdnDateValue=\"" + (hdnDate != null ? hdnDate.Value : "") + "\"" +
                    " | txtDateText=\"" + (txtDate != null ? txtDate.Text : "") + "\"" +
                    " | DateValue=\"" + dateValue + "\"" +
                    " | TimeValue=\"" + timeValue + "\""
                );

                if (!hasDate || !hasTime)
                {
                    if (hasDate && !hasTime)
                        rowsWithDateOnly++;
                    else if (hasTime && !hasDate)
                        rowsWithTimeOnly++;
                    else
                        rowsWithNeither++;

                    continue;
                }

                selectedCount++;

                // Get the ApplicationID only once.
                int applicationId =
                    Convert.ToInt32(
                        gvCandidates.DataKeys[i].Value
                    );

                System.Diagnostics.Debug.WriteLine(
                    "DISCLOSURE SAVE | Row=" + (i + 1) +
                    " | ApplicationID=" + applicationId +
                    " | Date=" + dateValue +
                    " | Time=" + timeValue
                );

                DataRow[] matches =
                    sessionDt.Select(
                        "ApplicationID = " + applicationId
                    );

                if (matches.Length == 0)
                {
                    rowErrors.AppendLine(
                        "Row " + (i + 1) +
                        ": Candidate record not found."
                    );
                    continue;
                }

                DataRow dataRow = matches[0];

                bool isLocked =
                    string.Equals(
                        dataRow["Disclosure_Status"].ToString(),
                        "Assigned",
                        StringComparison.OrdinalIgnoreCase) ||
                    (
                        dataRow["Disclosure_Date"] != DBNull.Value &&
                        dataRow["Disclosure_Time"] != DBNull.Value &&
                        !string.IsNullOrEmpty(dataRow["Disclosure_Time"].ToString())
                    );

                if (isLocked)
                {
                    skippedLockedCount++;
                    continue;
                }

                string candidateName =
                    dataRow["CandidateName"] != DBNull.Value
                        ? dataRow["CandidateName"].ToString()
                        : "";

                DateTime disclosureDate;

                if (!DateTime.TryParseExact(
                        dateValue,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out disclosureDate))
                {
                    rowErrors.AppendLine(
                        candidateName +
                        ": Invalid disclosure date."
                    );
                    continue;
                }

                if (!IsValidFourDigitYear(disclosureDate.Year))
                {
                    rowErrors.AppendLine(
                        candidateName +
                        ": Disclosure Date year must be a 4-digit year."
                    );
                    continue;
                }

                if (disclosureDate.Date < DateTime.Today)
                {
                    rowErrors.AppendLine(
                        candidateName +
                        ": Disclosure Date cannot be in the past."
                    );
                    continue;
                }

                DateTime parsedTime;

                if (!DateTime.TryParseExact(
                        timeValue,
                        "HH:mm",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out parsedTime))
                {
                    rowErrors.AppendLine(
                        candidateName +
                        ": Invalid disclosure time. Please choose Hour, Minute and AM/PM."
                    );
                    continue;
                }

                if (disclosureDate.Date == DateTime.Today &&
                    parsedTime.TimeOfDay < DateTime.Now.TimeOfDay)
                {
                    rowErrors.AppendLine(
                        candidateName +
                        ": Disclosure Time cannot be in the past for today's date."
                    );
                    continue;
                }

                string displayDate =
                    disclosureDate.ToString("dd-MMM-yyyy");

                string displayTime =
                    FormatDisplayTime(timeValue);

                string email =
                    dataRow["Email"] != DBNull.Value
                        ? dataRow["Email"].ToString().Trim()
                        : "";

                string contact =
                    dataRow["ContactNumber"] != DBNull.Value
                        ? dataRow["ContactNumber"].ToString().Trim()
                        : "";

                string courseName =
                    dataRow["CourseName"] != DBNull.Value
                        ? dataRow["CourseName"].ToString()
                        : "";

                string moduleName =
                    dataRow["ModuleName"] != DBNull.Value
                        ? dataRow["ModuleName"].ToString()
                        : "";

                string registrationNo =
                    dataRow["RegistrationNo"] != DBNull.Value
                        ? dataRow["RegistrationNo"].ToString()
                        : "";

                try
                {
                    SaveCandidate(
                        applicationId,
                        disclosureDate.Date,
                        timeValue
                    );

                    savedCount++;
                }
                catch (Exception ex)
                {
                    rowErrors.AppendLine(
                        candidateName +
                        ": Save failed - " +
                        ex.Message
                    );

      
                    continue;
                }

   
                string emailStatus = "Not Sent";
                string smsStatus = "Not Sent";

                if (!string.IsNullOrWhiteSpace(email))
                {
                    try
                    {
                        string emailMessage =
                            "Dear " + GetInitCap(candidateName) +
                            ",<br/><br/>" +

                            "The Disclosure of Answer sheet for your application (" +
                            courseName +
                            (string.IsNullOrWhiteSpace(moduleName) ? "" : " - " + moduleName) +
                            ") has been scheduled on <b>" +
                            displayDate +
                            "</b> at <b>" +
                            displayTime +
                            "</b>.<br/><br/>" +

                            "Registration Number: " + registrationNo + "<br/><br/>" +

                            "Please visit NIELIT Bhawan, Plot No. 3, PSP Pocket, Sector-8, Dwarka, New Delhi-110077 at the scheduled Date & time " +
                            "to view your disclosure of your answer sheet.<br/><br/>" +

                            "Regards,<br/>NIELIT";

                        EConnect.NIELIT.Email mail =
                            new EConnect.NIELIT.Email(
                                "Disclosure Date & Time Intimation : NIELIT",
                                emailMessage,
                                email
                            );

                        mail.Send();

                        emailSentCount++;
                        emailStatus = "Sent";
                    }
                    catch (Exception ex)
                    {
                        rowErrors.AppendLine(
                            candidateName +
                            ": Email failed - " +
                            ex.Message
                        );

                        emailStatus = "Failed";
                    }
                }

       
                if (!string.IsNullOrWhiteSpace(contact) &&
                    contact != "0")
                {
                    string cleanContact =
                        new string(
                            contact.Where(char.IsDigit).ToArray()
                        );

                    if (cleanContact.Length > 10)
                    {
                        cleanContact =
                            cleanContact.Substring(
                                cleanContact.Length - 10
                            );
                    }

                    if (DISCLOSURE_SMS_TEMPLATE_ID ==
                        "REPLACE_WITH_APPROVED_DLT_TEMPLATE_ID")
                    {
                        smsStatus = "Not Sent";
                    }
                    else if (cleanContact.Length != 10)
                    {
                        rowErrors.AppendLine(
                            candidateName +
                            ": SMS skipped - contact number '" +
                            contact +
                            "' is not a valid 10-digit number."
                        );

                        smsStatus = "Failed";
                    }
                    else
                    {
                        try
                        {
                            string smsMessage =
                   "Dear Candidate, your Disclosure of Answer Sheet for " +
                    courseName +
                    (string.IsNullOrWhiteSpace(moduleName)
                        ? ""
                        : " - " +  moduleName) +
                    " is scheduled on " +
                    displayDate +
                    " at " +
                    displayTime +
                    ". Reg No: " +
                    registrationNo +
                    ". Please visit NIELIT Bhawan, Plot No. 3, PSP Pocket, Sector-8, Dwarka, New Delhi-110077 at the scheduled date & time to view your answer sheet. -NIELIT";

                            EConnect.NIELIT.SMS message =
                                new EConnect.NIELIT.SMS(
                                    smsMessage,
                                    cleanContact,
                                    DISCLOSURE_SMS_TEMPLATE_ID,
                                    SmsServiceType.SignleSMS
                                );

                            int sentMessageCount;

                            message.sendSingleSMS(
                                out sentMessageCount
                            );

                            if (sentMessageCount > 0)
                            {
                                smsSentCount++;
                                smsStatus = "Sent";
                            }
                            else
                            {
                                smsStatus = "Failed";
                                rowErrors.AppendLine(
                                    candidateName +
                                    ": SMS was not accepted by the SMS service."
                                );
                            }
                        }
                        catch (Exception ex)
                        {
                            rowErrors.AppendLine(
                                candidateName +
                                ": SMS failed - " +
                                ex.Message
                            );

                            smsStatus = "Failed";
                        }
                    }
                }


                try
                {
                    UpdateNotificationStatus(
                        applicationId,
                        emailStatus,
                        smsStatus
                    );
                }
                catch (Exception ex)
                {
                    rowErrors.AppendLine(
                        candidateName +
                        ": Could not save Email/SMS status - " +
                        ex.Message
                    );
                }
            }

            if (selectedCount == 0)
            {
                string diagDetail;
                if (rowsWithDateOnly > 0 && rowsWithTimeOnly == 0)
                    diagDetail =
                        " Disclosure Date is filled for " + rowsWithDateOnly +
                        " row(s) but the Disclosure Time was not received " +
                        "(the Hour/Minute/AM-PM dropdowns may not have been " +
                        "applied before clicking Save).";
                else if (rowsWithTimeOnly > 0 && rowsWithDateOnly == 0)
                    diagDetail =
                        " Disclosure Time is filled for " + rowsWithTimeOnly +
                        " row(s) but the Disclosure Date is missing - " +
                        "please pick a date using the date picker first.";
                else if (rowsWithDateOnly > 0 || rowsWithTimeOnly > 0)
                    diagDetail =
                        " Some rows have Date only (" + rowsWithDateOnly +
                        ") or Time only (" + rowsWithTimeOnly +
                        "). Both must be filled on the same row.";
                else
                    diagDetail =
                        " No rows on this page have either field filled in.";

                ShowError(
                    "Please enter both Disclosure Date and Disclosure Time " +
                    "for at least one candidate on the current page." +
                    diagDetail
                );
                return;
            }

            FilterSelection currentFilter =
                Session[FILTER_SESSION_KEY] as FilterSelection;

            if (currentFilter != null)
                currentFilter.RegistrationNumber = null;

            Session[FILTER_SESSION_KEY] = currentFilter;

            LoadCandidates(resetPage: false);

            string resultMessage =
                string.Format(
                    "Selected: {0} | Saved: {1} | Emails sent: {2} | SMS sent: {3} | Already locked: {4}",
                    selectedCount,
                    savedCount,
                    emailSentCount,
                    smsSentCount,
                    skippedLockedCount
                );

            if (savedCount > 0)
                ShowSuccess(resultMessage);
            else
                ShowError(resultMessage);

            if (rowErrors.Length > 0)
            {
                ShowError(
                    (savedCount > 0 ? resultMessage + "<br/><br/>" : "") +
                    "Some rows had issues:<br/>" +
                    rowErrors
                        .ToString()
                        .Replace("\r\n", "<br/>")
                        .Replace("\n", "<br/>")
                );
            }

            if (DISCLOSURE_SMS_TEMPLATE_ID == "REPLACE_WITH_APPROVED_DLT_TEMPLATE_ID" &&
                savedCount > 0 &&
                rowErrors.Length == 0)
            {
                ShowSuccess(
                    resultMessage +
                    "<br/><br/><b>Note:</b> SMS notifications were not sent " +
                    "because the DLT SMS template ID has not been configured yet. " +
                    "Set <code>DISCLOSURE_SMS_TEMPLATE_ID</code> to your approved " +
                    "template ID to enable SMS."
                );
            }
        }
        catch (Exception ex)
        {
            ShowError(
                "Error while saving disclosure schedule: " +
                ex.Message
            );
        }
    }
    private void SaveCandidate(
        int applicationId,
        DateTime disclosureDate,
        string disclosureTime)
    {
        SqlParameter[] updParams =
        {
            new SqlParameter("@DisclosureDate", disclosureDate.Date),
            new SqlParameter("@DisclosureTime", disclosureTime),
            new SqlParameter("@ApplicationID",  applicationId)
        };

        EConnect.Utils.Data.DbUtility.ExecuteNonQuery(
            "UPDATE Course_PostExam_Application " +
            "SET Disclosure_Date   = @DisclosureDate, " +
            "    Disclosure_Time   = @DisclosureTime, " +
            "    Disclosure_Status = 'Assigned' " +
            "WHERE ID = @ApplicationID",
            new EConnect.Connections.SqlCon(),
            updParams,
            CommandType.Text,
            false);
    }


    private void UpdateNotificationStatus(
        int applicationId,
        string emailStatus,
        string smsStatus)
    {
        SqlParameter[] updParams =
        {
            new SqlParameter("@EmailStatus",   (object)emailStatus ?? DBNull.Value),
            new SqlParameter("@SmsStatus",     (object)smsStatus   ?? DBNull.Value),
            new SqlParameter("@ApplicationID", applicationId)
        };

        EConnect.Utils.Data.DbUtility.ExecuteNonQuery(
            "UPDATE Course_PostExam_Application " +
            "SET Email_Status = @EmailStatus, Sms_Status = @SmsStatus " +
            "WHERE ID = @ApplicationID",
            new EConnect.Connections.SqlCon(),
            updParams,
            CommandType.Text,
            false);
    }



    protected string GetStatusBadgeHtml(object statusObj)
    {
        string status = statusObj != null ? statusObj.ToString().Trim() : "";
        string cssClass;
        string displayText;

        if (string.Equals(status, "Sent", StringComparison.OrdinalIgnoreCase))
        {
            cssClass = "badge-sent";
            displayText = "Sent";
        }
        else if (string.Equals(status, "Failed", StringComparison.OrdinalIgnoreCase))
        {
            cssClass = "badge-failed";
            displayText = "Failed";
        }
        else
        {
            cssClass = "badge-notsent";
            displayText = "Not Sent";
        }

        return "<span class=\"status-badge " + cssClass + "\">" + displayText + "</span>";
    }


    private string GetInitCap(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        return new CultureInfo("en")
            .TextInfo
            .ToTitleCase(
                value.ToLower()
            );
    }


    private string FormatDisplayTime(string html5Time)
    {
        DateTime t;

        if (DateTime.TryParseExact(
                html5Time,
                "HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out t))
        {
            return t.ToString("hh:mm tt");
        }

        return html5Time;
    }


    private bool IsValidFourDigitYear(int year)
    {
        if (year < 1000 || year > 9999) return false;
        return year.ToString(CultureInfo.InvariantCulture).Length == 4;
    }

    [Serializable]
    private class FilterSelection
    {
        public int CourseCategoryId { get; set; }
        public int CourseId { get; set; }
        public int ExamYear { get; set; }
        public int ExamMonth { get; set; }
        public string RegistrationNumber { get; set; }
    }

    private void ShowError(string message)
    {
        lblMessage.Visible = true;

        lblMessage.CssClass =
            "status-message error-message";

        lblMessage.Text = message;
    }


    private void ShowSuccess(string message)
    {
        lblMessage.Visible = true;

        lblMessage.CssClass =
            "status-message success-message";

        lblMessage.Text = message;
    }


    private void ClearMessage()
    {
        lblMessage.Visible = false;
        lblMessage.Text = "";
    }
}