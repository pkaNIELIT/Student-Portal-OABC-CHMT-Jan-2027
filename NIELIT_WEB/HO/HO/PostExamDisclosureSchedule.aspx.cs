using EConnect;
using EConnect.Connections;
using EConnect.DAL;
using EConnect.NIELIT;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

public partial class PostExamDisclosureSchedule : BasePage

{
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
                regSearchPanel.Visible = false;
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
    // Months are read from the database for the selected year and only from
    // eligible Disclosure applications. No months are hard-coded.
    // ============================================================
    // Exam Month: only two fixed options (no database query)
    private void LoadExamMonths()
    {
        ddlExamMonth.Items.Clear();
        ddlExamMonth.Items.Add(new ListItem("-- Select Month --", "0"));
        ddlExamMonth.Items.Add(new ListItem("January", "1"));
        ddlExamMonth.Items.Add(new ListItem("July", "7"));
    }
    private void LoadCourseCategories()
    {
        try
        {
            ResetCourseCategoryDropdown();

            // Only categories having at least one eligible Disclosure application
            // are shown. This removes hard-coded category IDs and allows categories
            // such as Hardware Technology to appear when their data exists.
            string sql = @"
                SELECT DISTINCT
                       cc.ID AS ID,
                       cc.Name AS Name
                FROM Course_Category cc
                INNER JOIN Course c
                    ON c.Course_Category_ID = cc.ID
                   AND c.IsActive = 1
                INNER JOIN Course_PostExam_Application cpa
                    ON cpa.Course_ID = c.ID
                WHERE cpa.Payment_Status_ID = 2
                  AND cpa.Application_Status_ID = 10
                  AND cpa.Request_Type_ID = 2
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
                    )
                );
            }
        }
        catch (Exception ex)
        {
            ShowError("Error loading course categories: " + ex.Message);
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
                SELECT DISTINCT
                       c.ID,
                       c.NAME
                FROM Course c
                INNER JOIN Course_PostExam_Application cpa
                    ON cpa.Course_ID = c.ID
                WHERE c.IsActive = 1
                  AND c.Course_Category_ID = @CourseCatId
                  AND cpa.Payment_Status_ID = 2
                  AND cpa.Application_Status_ID = 10
                  AND cpa.Request_Type_ID = 2
                ORDER BY c.NAME";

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
                    )
                );
            }
        }
        catch (Exception ex)
        {
            ShowError("Error loading courses: " + ex.Message);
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
    protected void btnResetFilters_Click(object sender, EventArgs e)
    {
        try
        {
            ClearMessage();

            ddlCourseCategory.SelectedIndex = 0;
            ResetCourseNameDropdown();
            ddlExamYear.SelectedIndex = 0;
            LoadExamMonths();

            txtRegNo.Text = "";
            Session[FILTER_SESSION_KEY] = null;
            Session[SESSION_CANDIDATES_KEY] = null;
            Session[SESSION_BASE_CANDIDATES_KEY] = null;

            divCandidates.Visible = false;
            regSearchPanel.Visible = false;
            btnRegSearch.Enabled = false;
            btnClearRegSearch.Enabled = false;
            gvCandidates.DataSource = null;
            gvCandidates.DataBind();
            PagingBar1.CurrentPageIndex = 0;
            gvCandidates.PageIndex = 0;
        }
        catch (Exception ex)
        {
            ShowError("Error resetting filters: " + ex.Message);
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

            PagingBar1.CurrentPageIndex = 0;
            gvCandidates.PageIndex = 0;
            regSearchPanel.Visible = true;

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

        int examYear = SafeToInt(ddlExamYear.SelectedValue);
        if (!IsValidFourDigitYear(examYear))
        {
            ShowError("Exam Year must be a valid 4-digit year.");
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
            view.RowFilter = "RegistrationNo = '" + escapedRegNo + "'";
            DataTable filteredDt = view.ToTable();

            if (filteredDt.Rows.Count == 0)
            {
                gvCandidates.DataSource = null;
                gvCandidates.DataBind();
                divCandidates.Visible = true;
                lblCandidateCount.Text = "No candidates found.";
                lblModuleCount.Text = "No modules found.";
                btnSave.Enabled = false;
                btnSendNotification.Enabled = false;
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

            PagingBar1.CurrentPageIndex = 0;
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

            FilterSelection filter = Session[FILTER_SESSION_KEY] as FilterSelection;
            if (filter != null)
            {
                filter.RegistrationNumber = null;
                Session[FILTER_SESSION_KEY] = filter;
                PagingBar1.CurrentPageIndex = 0;
                gvCandidates.PageIndex = 0;
                LoadCandidates();
            }
            else
            {
                divCandidates.Visible = false;
                regSearchPanel.Visible = false;
            }
        }
        catch (Exception ex)
        {
            ShowError("Error clearing Registration Number search: " + ex.Message);
        }
    }

    private int SafeToInt(string value)
    {
        int result;
        return int.TryParse(value, out result) ? result : 0;
    }


    private DataTable GetCandidates(FilterSelection filter)
    {
        // Ordered by candidate, application and module so that all modules of one
        // candidate are adjacent and paging is deterministic.
        string sql =
            BuildCandidateSelectSql(@"
                AND c.Course_Category_ID = @CourseCategoryID
                AND cpa.Course_ID = @CourseID
                AND e.Exam_Year = @ExamYear
                AND e.Exam_Month = @ExamMonth")
            + "\nORDER BY cand.ID, cpa.ID, cpa.Module_ID";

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
            SELECT
                cpa.ID AS ApplicationID,
                cpa.Module_ID AS ModuleID,
                cpa.Application_Number AS ApplicationNo,
                cpa.Registration_Number AS RegistrationNo,
                cand.Name AS CandidateName,
                c.Name AS CourseName,
                m.Name AS ModuleName,
                cpa.Contact_Number AS ContactNumber,
                cpa.Email AS Email,
                cpa.Disclosure_Date AS Disclosure_Date,
                CASE
                    WHEN cpa.Disclosure_Date IS NOT NULL
                        THEN ISNULL(cpa.Disclosure_Time, '')
                    ELSE ''
                END AS Disclosure_Time,
                ISNULL(cpa.Email_Status, '') AS Email_Status,
                ISNULL(cpa.Disclosure_Status, 'Pending') AS Disclosure_Status
            FROM Course_PostExam_Application cpa
            INNER JOIN Candidate cand
                ON cand.ID = cpa.Candidate_ID
            INNER JOIN Course c
                ON c.ID = cpa.Course_ID
            INNER JOIN Exam e
                ON e.ID = cpa.Exam_ID
            INNER JOIN Module m
                ON m.ID = cpa.Module_ID
            WHERE cpa.Payment_Status_ID = 2
              AND cpa.Application_Status_ID = 10
              AND cpa.Request_Type_ID = 2
              AND (
                    ISNULL(cpa.Email, '') <> ''
                    OR ISNULL(cpa.Contact_Number, '') <> ''
                  ) " + extraWhereClause;
    }

    private DataTable ApplyCurrentDisplayFilters(DataTable baseDt)
    {
        if (baseDt == null)
            return null;

        DataTable working = baseDt.Copy();
        FilterSelection filter = Session[FILTER_SESSION_KEY] as FilterSelection;

        if (filter != null && !string.IsNullOrWhiteSpace(filter.RegistrationNumber))
        {
            string regNo = filter.RegistrationNumber.Replace("'", "''");
            DataView view = working.DefaultView;
            view.RowFilter = "RegistrationNo = '" + regNo + "'";
            working = view.ToTable();
        }

        return working;
    }

    private void BindCandidateDataTable(DataTable dt)
    {
        // A successful bind means any earlier transient paging/session message is stale.
        // The save / notification handlers write their final message after this method returns.
        ClearMessage();

        if (dt == null)
            dt = new DataTable();

        // Helper columns used by the markup / RowDataBound / Save logic.
        if (!dt.Columns.Contains("DisclosureDateStr"))
            dt.Columns.Add("DisclosureDateStr", typeof(string));

        if (!dt.Columns.Contains("IsLocked"))
            dt.Columns.Add("IsLocked", typeof(bool));

        foreach (DataRow row in dt.Rows)
        {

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

            row["IsLocked"] = hasDate && hasTime;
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

        // Store the currently displayed dataset.
        Session[SESSION_CANDIDATES_KEY] = dt;


        divCandidates.Visible = true;

        if (dt.Rows.Count == 0)
        {
            btnRegSearch.Enabled = true;
            btnClearRegSearch.Enabled = true;

            gvCandidates.DataSource = null;
            gvCandidates.DataBind();

            lblCandidateCount.Text =
                "No candidates found.";
            lblModuleCount.Text =
                "No modules found.";

            btnSave.Enabled = false;
            btnSendNotification.Enabled = false;
            btnApplyDate.Enabled = false;
            btnApplyTime.Enabled = false;

            txtCommonDate.Enabled = false;
            fsMasterTime.Attributes["disabled"] = "disabled";

            return;
        }


        btnRegSearch.Enabled = true;
        btnClearRegSearch.Enabled = true;

        // CertificateCourse.aspx uses the custom PagingBar instead of GridView's
        // built-in paging. Keep the complete filtered DataTable in Session, then
        // let PagingBar bind only the current 20-row page to the GridView.
        List<DisclosureGridRow> gridRows =
            dt.AsEnumerable()
              .Select(r => new DisclosureGridRow
              {
                  ApplicationID = Convert.ToInt32(r["ApplicationID"]),
                  ModuleID = Convert.ToInt32(r["ModuleID"]),
                  ApplicationNo = r["ApplicationNo"] == DBNull.Value ? "" : r["ApplicationNo"].ToString(),
                  RegistrationNo = r["RegistrationNo"] == DBNull.Value ? "" : r["RegistrationNo"].ToString(),
                  CandidateName = r["CandidateName"] == DBNull.Value ? "" : r["CandidateName"].ToString(),
                  CourseName = r["CourseName"] == DBNull.Value ? "" : r["CourseName"].ToString(),
                  ModuleName = r["ModuleName"] == DBNull.Value ? "" : r["ModuleName"].ToString(),
                  Email = r["Email"] == DBNull.Value ? "" : r["Email"].ToString(),
                  ContactNumber = r["ContactNumber"] == DBNull.Value ? "" : r["ContactNumber"].ToString(),
                  DisclosureDateStr = r["DisclosureDateStr"] == DBNull.Value ? "" : r["DisclosureDateStr"].ToString(),
                  DisclosureTime = r["DisclosureTime"] == DBNull.Value ? "" : r["DisclosureTime"].ToString(),
                  EmailStatus = r["EmailStatus"] == DBNull.Value ? "" : r["EmailStatus"].ToString(),
                  IsLocked = r["IsLocked"] != DBNull.Value && Convert.ToBoolean(r["IsLocked"])
              })
              .ToList();

        PagingBar1.Bind(gridRows.AsQueryable(), ref gvCandidates);

        int distinctCandidateCount =
            dt.AsEnumerable()
              .Select(r => r["RegistrationNo"] == DBNull.Value ? string.Empty : r["RegistrationNo"].ToString())
              .Distinct(StringComparer.OrdinalIgnoreCase)
              .Count();

        int distinctModuleCount =
            dt.AsEnumerable()
              .Select(r => r["ModuleName"] == DBNull.Value ? string.Empty : r["ModuleName"].ToString())
              .Distinct(StringComparer.OrdinalIgnoreCase)
              .Count();

        lblCandidateCount.Text =
            "Total Candidates: " +
            distinctCandidateCount.ToString();

        lblModuleCount.Text =
            "Total Modules: " +
            distinctModuleCount.ToString();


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

        // "Send Notification" stays available even when every row is locked,
        // because saved rows may still be waiting for their e-mail.
        btnSendNotification.Enabled = true;

        txtCommonDate.Enabled = !allLocked;

        txtCommonDate.Attributes["min"] =
            DateTime.Today.ToString("yyyy-MM-dd");

        if (allLocked)
        {
            fsMasterTime.Attributes["disabled"] =
                "disabled";

            ShowSuccess(
                "All candidates in this list have already been assigned a " +
                "Disclosure Date & Time. No further changes are allowed. " +
                "Use 'Send Notification' to email candidates who have not been notified yet."
            );
        }
        else
        {
            fsMasterTime.Attributes.Remove("disabled");
        }
    }

    // resetPage=true (default) is used by "Show Candidates" and paging;
    // resetPage=false is used by the save / notification handlers to stay on the same page.
    private void LoadCandidates(bool resetPage = true)
    {
        FilterSelection filter = Session[FILTER_SESSION_KEY] as FilterSelection;

        if (filter == null)
        {
            ShowError(
                "Your session has expired. Please select the filters and click 'Show Candidates' again."
            );
            divCandidates.Visible = false;
            regSearchPanel.Visible = false;
            return;
        }

        regSearchPanel.Visible = true;

        DataTable baseDt = GetCandidates(filter);
        Session[SESSION_BASE_CANDIDATES_KEY] = baseDt;

        if (resetPage)
        {
            PagingBar1.CurrentPageIndex = 0;
            gvCandidates.PageIndex = 0;
        }

        // The four top filters always start a fresh result set. The optional
        // Registration Number search is then applied to that in-memory dataset.
        DataTable displayDt = ApplyCurrentDisplayFilters(baseDt);
        BindCandidateDataTable(displayDt);
    }

    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            gvCandidates.PageIndex = PagingBar1.CurrentPageIndex;

            DataTable currentDt =
                Session[SESSION_CANDIDATES_KEY] as DataTable;

            // The custom PagingBar can raise this event during an intermediate
            // postback. Do not show a false error if the base result is still available.
            if (currentDt == null)
            {
                DataTable baseDt =
                    Session[SESSION_BASE_CANDIDATES_KEY] as DataTable;

                if (baseDt == null)
                    return;

                currentDt = ApplyCurrentDisplayFilters(baseDt);
            }

            ClearMessage();
            BindCandidateDataTable(currentDt);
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

        DisclosureGridRow drv = e.Row.DataItem as DisclosureGridRow;

        if (drv == null)
            return;

        bool isLocked = drv.IsLocked;

        if (!isLocked)
            return;

        TextBox txtDate = e.Row.FindControl("txtDisclosureDate") as TextBox;
        HtmlInputControl txtTime = e.Row.FindControl("txtDisclosureTime") as HtmlInputControl;
        HtmlGenericControl timeCellDiv = e.Row.FindControl("timeCellDiv") as HtmlGenericControl;
        HtmlGenericControl lblDateLocked = e.Row.FindControl("lblDateLocked") as HtmlGenericControl;
        HtmlGenericControl lblTimeLocked = e.Row.FindControl("lblTimeLocked") as HtmlGenericControl;
        HtmlGenericControl lockedBadgeDate = e.Row.FindControl("lockedBadgeDate") as HtmlGenericControl;
        HtmlGenericControl lockedBadgeTime = e.Row.FindControl("lockedBadgeTime") as HtmlGenericControl;
        Button btnRowSave = e.Row.FindControl("btnRowSave") as Button;
        HtmlGenericControl spnRowSaved = e.Row.FindControl("spnRowSaved") as HtmlGenericControl;

        // ---- Date column ----
        if (txtDate != null)
        {
            txtDate.Visible = false;
        }

        if (lblDateLocked != null)
        {
            string dateStr = drv.DisclosureDateStr ?? "";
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

        // ---- Save column: an already saved module cannot be saved again ----
        if (btnRowSave != null)
            btnRowSave.Visible = false;

        if (spnRowSaved != null)
            spnRowSaved.Visible = true;
    }


    // ============================================================
    // STEP 1a - SAVE (bottom button)
    // Saves every row of the current page that has both Disclosure
    // Date and Disclosure Time filled in. NO email is sent here.
    // ============================================================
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

            List<GridViewRow> rows =
                gvCandidates.Rows
                    .Cast<GridViewRow>()
                    .Where(r => r.RowType == DataControlRowType.DataRow)
                    .ToList();

            SaveResult result = SaveRows(rows, sessionDt);

            FinishSave(result, false);
        }
        catch (Exception ex)
        {
            ShowError(
                "Error while saving disclosure schedule: " +
                ex.Message
            );
        }
    }


    // ============================================================
    // STEP 1b - SAVE (button in the last column of each module row)
    // Saves only that Application + Module. NO email is sent here.
    // ============================================================
    protected void gvCandidates_RowCommand(
        object sender,
        GridViewCommandEventArgs e)
    {
        if (e.CommandName != "SaveRow")
            return;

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

            Control source = e.CommandSource as Control;
            GridViewRow gvRow =
                source != null ? source.NamingContainer as GridViewRow : null;

            if (gvRow == null || gvRow.RowType != DataControlRowType.DataRow)
            {
                ShowError("Could not identify the selected row. Please try again.");
                return;
            }

            SaveResult result =
                SaveRows(new List<GridViewRow> { gvRow }, sessionDt);

            FinishSave(result, true);
        }
        catch (Exception ex)
        {
            ShowError(
                "Error while saving disclosure schedule: " +
                ex.Message
            );
        }
    }


    // ============================================================
    // Shared by both Save buttons.
    // Validates each given grid row and updates Course_PostExam_Application
    // by ApplicationID + ModuleID. Does not send any email.
    // ============================================================
    private SaveResult SaveRows(
        List<GridViewRow> rows,
        DataTable sessionDt)
    {
        SaveResult result = new SaveResult();

        foreach (GridViewRow gvRow in rows)
        {
            int rowNo = gvRow.RowIndex + 1;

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

            bool hasDate = !string.IsNullOrWhiteSpace(dateValue);
            bool hasTime = !string.IsNullOrWhiteSpace(timeValue);

            if (!hasDate || !hasTime)
            {
                if (hasDate && !hasTime)
                    result.RowsWithDateOnly++;
                else if (hasTime && !hasDate)
                    result.RowsWithTimeOnly++;
                else
                    result.RowsWithNeither++;

                continue;
            }

            result.Selected++;

            // Composite key: one application can contain several modules.
            int applicationId =
                Convert.ToInt32(gvCandidates.DataKeys[gvRow.RowIndex].Values["ApplicationID"]);
            int moduleId =
                Convert.ToInt32(gvCandidates.DataKeys[gvRow.RowIndex].Values["ModuleID"]);

            DataRow[] matches =
                sessionDt.Select(
                    "ApplicationID = " + applicationId +
                    " AND ModuleID = " + moduleId
                );

            if (matches.Length == 0)
            {
                result.Errors.AppendLine(
                    "Row " + rowNo +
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
                result.SkippedLocked++;
                continue;
            }

            string candidateName =
                dataRow["CandidateName"] != DBNull.Value
                    ? dataRow["CandidateName"].ToString()
                    : "";

            string moduleName =
                dataRow["ModuleName"] != DBNull.Value
                    ? dataRow["ModuleName"].ToString()
                    : "";

            // Label used in error messages so the admin can tell modules apart.
            string rowLabel =
                candidateName +
                (string.IsNullOrWhiteSpace(moduleName) ? "" : " (" + moduleName + ")");

            DateTime disclosureDate;

            if (!DateTime.TryParseExact(
                    dateValue,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out disclosureDate))
            {
                result.Errors.AppendLine(rowLabel + ": Invalid disclosure date.");
                continue;
            }

            if (!IsValidFourDigitYear(disclosureDate.Year))
            {
                result.Errors.AppendLine(
                    rowLabel + ": Disclosure Date year must be a 4-digit year.");
                continue;
            }

            if (disclosureDate.Date < DateTime.Today)
            {
                result.Errors.AppendLine(
                    rowLabel + ": Disclosure Date cannot be in the past.");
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
                result.Errors.AppendLine(
                    rowLabel +
                    ": Invalid disclosure time. Please choose Hour, Minute and AM/PM.");
                continue;
            }

            if (disclosureDate.Date == DateTime.Today &&
                parsedTime.TimeOfDay < DateTime.Now.TimeOfDay)
            {
                result.Errors.AppendLine(
                    rowLabel +
                    ": Disclosure Time cannot be in the past for today's date.");
                continue;
            }

            try
            {
                SaveCandidate(
                    applicationId,
                    moduleId,
                    disclosureDate.Date,
                    timeValue
                );

                result.Saved++;
            }
            catch (Exception ex)
            {
                result.Errors.AppendLine(
                    rowLabel + ": Save failed - " + ex.Message);
            }
        }

        return result;
    }


    // Final message after a Save click.
    private void FinishSave(SaveResult result, bool singleRow)
    {
        if (result.Selected == 0)
        {
            string diagDetail;

            if (result.RowsWithDateOnly > 0 && result.RowsWithTimeOnly == 0)
                diagDetail =
                    " Disclosure Date is filled for " + result.RowsWithDateOnly +
                    " row(s) but the Disclosure Time was not received " +
                    "(the Hour/Minute/AM-PM dropdowns may not have been " +
                    "applied before clicking Save).";
            else if (result.RowsWithTimeOnly > 0 && result.RowsWithDateOnly == 0)
                diagDetail =
                    " Disclosure Time is filled for " + result.RowsWithTimeOnly +
                    " row(s) but the Disclosure Date is missing - " +
                    "please pick a date using the date picker first.";
            else if (result.RowsWithDateOnly > 0 || result.RowsWithTimeOnly > 0)
                diagDetail =
                    " Some rows have Date only (" + result.RowsWithDateOnly +
                    ") or Time only (" + result.RowsWithTimeOnly +
                    "). Both must be filled on the same row.";
            else
                diagDetail =
                    singleRow
                        ? " This row has neither field filled in."
                        : " No rows on this page have either field filled in.";

            ShowError(
                singleRow
                    ? "Please enter both Disclosure Date and Disclosure Time for this module." + diagDetail
                    : "Please enter both Disclosure Date and Disclosure Time " +
                      "for at least one candidate on the current page." + diagDetail
            );
            return;
        }

        // Refresh from DB but preserve the active Registration Number
        // and the current page so the admin stays in the same view.
        LoadCandidates(resetPage: false);

        string resultMessage =
            string.Format(
                "Selected: {0} | Saved: {1} | Already locked: {2}",
                result.Selected,
                result.Saved,
                result.SkippedLocked
            );

        if (result.Saved > 0)
            ShowSuccess(
                resultMessage +
                "<br/>Click 'Send Notification' to email the candidates."
            );
        else
            ShowError(resultMessage);

        if (result.Errors.Length > 0)
        {
            ShowError(
                (result.Saved > 0 ? resultMessage + "<br/><br/>" : "") +
                "Some rows had issues:<br/>" +
                result.Errors
                    .ToString()
                    .Replace("\r\n", "<br/>")
                    .Replace("\n", "<br/>")
            );
        }
    }


    // ============================================================
    // STEP 2 - SEND NOTIFICATION
    // 1. Reads from the database (all pages of the loaded filter, not
    //    only the visible page) every module that has a Disclosure Date
    //    and Time assigned and whose email has NOT been sent yet.
    // 2. Groups those modules per candidate (Registration Number + Email).
    // 3. Sends ONE email per candidate listing all of those modules.
    // 4. Marks exactly those module rows as Sent / Failed.
    // ============================================================
    protected void btnSendNotification_Click(
        object sender,
        EventArgs e)
    {
        try
        {
            ClearMessage();

            FilterSelection filter =
                Session[FILTER_SESSION_KEY] as FilterSelection;

            if (filter == null)
            {
                ShowError(
                    "Your session has expired. Please select the filters and click 'Show Candidates' again."
                );
                return;
            }

            DataTable pendingDt = GetPendingNotifications(filter);

            if (pendingDt.Rows.Count == 0)
            {
                LoadCandidates(resetPage: false);
                ShowSuccess(
                    "No pending notifications. Every candidate with an assigned " +
                    "Disclosure Date & Time has already been emailed."
                );
                return;
            }

            // ---- Group modules per candidate ----
            List<PendingMail> mails = new List<PendingMail>();
            Dictionary<string, PendingMail> index =
                new Dictionary<string, PendingMail>(StringComparer.OrdinalIgnoreCase);

            int skippedNoEmail = 0;

            foreach (DataRow r in pendingDt.Rows)
            {
                string email =
                    r["Email"] != DBNull.Value ? r["Email"].ToString().Trim() : "";

                string registrationNo =
                    r["RegistrationNo"] != DBNull.Value ? r["RegistrationNo"].ToString().Trim() : "";

                if (string.IsNullOrWhiteSpace(email))
                {
                    skippedNoEmail++;
                    continue;
                }

                string key = registrationNo + "|" + email;

                PendingMail pm;
                if (!index.TryGetValue(key, out pm))
                {
                    pm = new PendingMail
                    {
                        CandidateName = r["CandidateName"] != DBNull.Value ? r["CandidateName"].ToString() : "",
                        Email = email,
                        RegistrationNo = registrationNo,
                        CourseName = r["CourseName"] != DBNull.Value ? r["CourseName"].ToString() : ""
                    };
                    index[key] = pm;
                    mails.Add(pm);
                }

                DateTime d = Convert.ToDateTime(r["Disclosure_Date"]);
                string timeValue = r["Disclosure_Time"].ToString().Trim();

                pm.Slots.Add(new MailSlot
                {
                    ApplicationId = Convert.ToInt32(r["ApplicationID"]),
                    ModuleId = Convert.ToInt32(r["ModuleID"]),
                    ApplicationNo = r["ApplicationNo"] != DBNull.Value ? r["ApplicationNo"].ToString() : "",
                    ModuleName = r["ModuleName"] != DBNull.Value ? r["ModuleName"].ToString() : "",
                    DisplayDate = d.ToString("dd-MMM-yyyy"),
                    DisplayTime = FormatDisplayTime(timeValue)
                });
            }

            // ---- Send one email per candidate ----
            int candidatesNotified = 0;
            int modulesNotified = 0;
            int candidatesFailed = 0;
            StringBuilder errors = new StringBuilder();

            foreach (PendingMail pm in mails)
            {
                string status;

                try
                {
                    SendDisclosureMail(pm);
                    status = "Sent";
                    candidatesNotified++;
                    modulesNotified += pm.Slots.Count;
                }
                catch (Exception ex)
                {
                    status = "Failed";
                    candidatesFailed++;
                    errors.AppendLine(
                        pm.CandidateName + " (" + pm.RegistrationNo + "): Email failed - " + ex.Message);
                }

                // Status is stored on every module row that was part of this mail.
                foreach (MailSlot s in pm.Slots)
                {
                    try
                    {
                        UpdateNotificationStatus(s.ApplicationId, s.ModuleId, status);
                    }
                    catch (Exception ex)
                    {
                        errors.AppendLine(
                            pm.CandidateName + " (" + s.ModuleName +
                            "): Could not save Email status - " + ex.Message);
                    }
                }
            }

            // Refresh the grid so the Email Status column shows the new values.
            LoadCandidates(resetPage: false);

            string message =
                string.Format(
                    "Candidates emailed: {0} ({1} module(s)) | Failed: {2} | Skipped (no email address): {3}",
                    candidatesNotified,
                    modulesNotified,
                    candidatesFailed,
                    skippedNoEmail
                );

            if (candidatesFailed == 0 && errors.Length == 0)
            {
                ShowSuccess(message);
            }
            else
            {
                ShowError(
                    message + "<br/><br/>Some notifications had issues:<br/>" +
                    errors.ToString()
                          .Replace("\r\n", "<br/>")
                          .Replace("\n", "<br/>")
                );
            }
        }
        catch (Exception ex)
        {
            ShowError(
                "Error while sending notifications: " +
                ex.Message
            );
        }
    }


    // Rows that have Disclosure Date + Time assigned and whose email is not sent yet.
    // Email_Status is treated as "not sent" when it is empty/NULL, 'Not Sent', '0',
    // 'False' or 'Failed' (so failed emails are retried). 'Sent' rows are never picked up again.
    // If a Registration Number search is active, only that candidate is notified.
    private DataTable GetPendingNotifications(FilterSelection filter)
    {
        string sql = @"
            SELECT
                cpa.ID AS ApplicationID,
                cpa.Module_ID AS ModuleID,
                cpa.Application_Number AS ApplicationNo,
                cpa.Registration_Number AS RegistrationNo,
                cand.Name AS CandidateName,
                c.Name AS CourseName,
                m.Name AS ModuleName,
                cpa.Email AS Email,
                cpa.Disclosure_Date AS Disclosure_Date,
                cpa.Disclosure_Time AS Disclosure_Time
            FROM Course_PostExam_Application cpa
            INNER JOIN Candidate cand
                ON cand.ID = cpa.Candidate_ID
            INNER JOIN Course c
                ON c.ID = cpa.Course_ID
            INNER JOIN Exam e
                ON e.ID = cpa.Exam_ID
            INNER JOIN Module m
                ON m.ID = cpa.Module_ID
            WHERE cpa.Payment_Status_ID = 2
              AND cpa.Application_Status_ID = 10
              AND cpa.Request_Type_ID = 2
              AND c.Course_Category_ID = @CourseCategoryID
              AND cpa.Course_ID = @CourseID
              AND e.Exam_Year = @ExamYear
              AND e.Exam_Month = @ExamMonth
              AND cpa.Disclosure_Date IS NOT NULL
              AND ISNULL(cpa.Disclosure_Time, '') <> ''
              AND ISNULL(cpa.Email_Status, '') IN ('', 'Not Sent', 'Failed', '0', 'False')";

        List<SqlParameter> parameters = new List<SqlParameter>
        {
            new SqlParameter("@CourseCategoryID", filter.CourseCategoryId),
            new SqlParameter("@CourseID", filter.CourseId),
            new SqlParameter("@ExamYear", filter.ExamYear),
            new SqlParameter("@ExamMonth", filter.ExamMonth)
        };

        if (!string.IsNullOrWhiteSpace(filter.RegistrationNumber))
        {
            sql += "\n              AND cpa.Registration_Number = @RegNo";
            parameters.Add(new SqlParameter("@RegNo", filter.RegistrationNumber.Trim()));
        }

        sql += "\nORDER BY cpa.Registration_Number, cpa.Application_Number, cpa.Module_ID";

        return EConnect.Utils.Data.DbUtility.GetDataTable(
            sql,
            new EConnect.Connections.SqlCon(),
            parameters.ToArray(),
            CommandType.Text,
            false
        );
    }


    // Builds and sends the single email that lists every pending module of one candidate.
    private void SendDisclosureMail(PendingMail pm)
    {
        StringBuilder rowsHtml = new StringBuilder();

        foreach (MailSlot s in pm.Slots)
        {
            rowsHtml.Append(
                "<tr>" +
                "<td>" + Server.HtmlEncode(s.ApplicationNo) + "</td>" +
                "<td>" + Server.HtmlEncode(s.ModuleName) + "</td>" +
                "<td>" + s.DisplayDate + "</td>" +
                "<td>" + s.DisplayTime + "</td>" +
                "</tr>");
        }

        string body =
            "Dear " + Server.HtmlEncode(GetInitCap(pm.CandidateName)) + ",<br/><br/>" +
            "The Disclosure of Answer sheet for your application (" +
            Server.HtmlEncode(pm.CourseName) +
            ") has been scheduled as follows:<br/><br/>" +
            "<table border='1' cellpadding='6' cellspacing='0' style='border-collapse:collapse;'>" +
            "<tr style='background:#eeeeee;'>" +
            "<th>Application No.</th><th>Module</th><th>Date</th><th>Time</th></tr>" +
            rowsHtml.ToString() +
            "</table><br/>" +
            "Registration Number: " + Server.HtmlEncode(pm.RegistrationNo) + "<br/><br/>" +
            "Please visit NIELIT Bhawan, Plot No. 3, PSP Pocket, Sector-8, Dwarka, " +
            "New Delhi-110077 at the scheduled Date &amp; Time " +
            "to view the disclosure of your answer sheet.<br/><br/>" +
            "Regards,<br/>NIELIT";

        EConnect.NIELIT.Email mail =
            new EConnect.NIELIT.Email(
                "Disclosure Date & Time Intimation : NIELIT",
                body,
                pm.Email
            );

        mail.Send();
    }


    // Updates exactly one module of one application.
    private void SaveCandidate(
        int applicationId,
        int moduleId,
        DateTime disclosureDate,
        string disclosureTime)
    {
        SqlParameter[] updParams =
        {
            new SqlParameter("@DisclosureDate", disclosureDate.Date),
            new SqlParameter("@DisclosureTime", disclosureTime),
            new SqlParameter("@ApplicationID",  applicationId),
            new SqlParameter("@ModuleID",       moduleId)
        };

        EConnect.Utils.Data.DbUtility.ExecuteNonQuery(
            "UPDATE Course_PostExam_Application " +
            "SET Disclosure_Date   = @DisclosureDate, " +
            "    Disclosure_Time   = @DisclosureTime, " +
            "    Disclosure_Status = 'Assigned' " +
            "WHERE ID = @ApplicationID " +
            "  AND Module_ID = @ModuleID",
            new EConnect.Connections.SqlCon(),
            updParams,
            CommandType.Text,
            false);
    }


    private void UpdateNotificationStatus(
        int applicationId,
        int moduleId,
        string emailStatus)
    {
        SqlParameter[] updParams =
        {
            new SqlParameter("@EmailStatus", (object)emailStatus ?? DBNull.Value),
            new SqlParameter("@ApplicationID", applicationId),
            new SqlParameter("@ModuleID", moduleId)
        };

        EConnect.Utils.Data.DbUtility.ExecuteNonQuery(
            "UPDATE Course_PostExam_Application " +
            "SET Email_Status = @EmailStatus " +
            "WHERE ID = @ApplicationID " +
            "  AND Module_ID = @ModuleID",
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
    private class DisclosureGridRow
    {
        public int ApplicationID { get; set; }
        public int ModuleID { get; set; }
        public string ApplicationNo { get; set; }
        public string RegistrationNo { get; set; }
        public string CandidateName { get; set; }
        public string CourseName { get; set; }
        public string ModuleName { get; set; }
        public string Email { get; set; }
        public string ContactNumber { get; set; }
        public string DisclosureDateStr { get; set; }
        public string DisclosureTime { get; set; }
        public string EmailStatus { get; set; }
        public bool IsLocked { get; set; }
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

    // One module that is waiting to be included in a candidate's email.
    private class MailSlot
    {
        public int ApplicationId { get; set; }
        public int ModuleId { get; set; }
        public string ApplicationNo { get; set; }
        public string ModuleName { get; set; }
        public string DisplayDate { get; set; }
        public string DisplayTime { get; set; }
    }

    // All pending modules of one candidate => exactly one email.
    private class PendingMail
    {
        public string CandidateName { get; set; }
        public string Email { get; set; }
        public string RegistrationNo { get; set; }
        public string CourseName { get; set; }
        public List<MailSlot> Slots = new List<MailSlot>();
    }

    // Counters and errors collected while saving.
    private class SaveResult
    {
        public int Selected;
        public int Saved;
        public int SkippedLocked;
        public int RowsWithDateOnly;
        public int RowsWithTimeOnly;
        public int RowsWithNeither;
        public StringBuilder Errors = new StringBuilder();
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