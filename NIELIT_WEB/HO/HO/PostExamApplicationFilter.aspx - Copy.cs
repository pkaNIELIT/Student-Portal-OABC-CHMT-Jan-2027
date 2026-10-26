using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class HO_PostExamApplicationFilter : BasePage
{
    private string _connectionString = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    private int loginUserNo = 0;
    private int currentRoleId = 0;
    private int grandTotal = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            if (IsSessionAlive() == false)
            {
                Response.Redirect("~/Index.aspx");
                return;
            }

            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);

            if (currentRoleId <= 0)
            {
                Response.Write("Sorry! You don't have rights to view this page");
                Response.End();
                return;
            }

            if (!IsPostBack)
            {
                BindApplicationTypes();
                BindCourseCategories();
                BindExamYears();
                BindExamMonths();
                BindPaymentStatuses();
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error loading page: " + ex.Message;
        }
    }

    // ── Dropdown Data Binding ───────────────────────────────────────────────────

    private void BindApplicationTypes()
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = "SELECT Request_Type_ID, Request_Name FROM PostResultRequestType_Master ORDER BY Request_Type_ID";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlApplicationType.DataSource = dt;
                    ddlApplicationType.DataTextField = "Request_Name";
                    ddlApplicationType.DataValueField = "Request_Type_ID";
                    ddlApplicationType.DataBind();

                    ddlApplicationType.Items.Insert(0, new ListItem("-- Select Application Type --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error binding application types: " + ex.Message;
        }
    }

    private void BindCourseCategories(bool excludeCategoryId3 = false)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"SELECT ID, Name 
                               FROM Course_Category 
                               WHERE ID IN (1, 3)"
                           + (excludeCategoryId3 ? " AND ID <> 3" : "")
                           + " ORDER BY Name";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlCourseCategory.DataSource = dt;
                    ddlCourseCategory.DataTextField = "Name";
                    ddlCourseCategory.DataValueField = "ID";
                    ddlCourseCategory.DataBind();

                    ddlCourseCategory.Items.Insert(0, new ListItem("-- Select Course Category --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error binding course categories: " + ex.Message;
        }
    }

    private void BindCourses()
    {
        try
        {
            ddlCourseName.Items.Clear();
            ddlCourseName.Items.Add(new ListItem("-- Select Course --", "0"));

            int categoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            if (categoryId <= 0)
                return;

            bool excludeOLevel = IsRetotalingSelected();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"SELECT [ID], [Name]
                               FROM   [Course]
                               WHERE  [IsActive]           = 1
                                  AND  [Course_Category_ID] = @CategoryId
                                  AND  [Course_Type_ID]     = 1"
                            + (excludeOLevel ? " AND [ID] <> 1" : "")
                            + " ORDER BY [Display_Order]";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CategoryId", categoryId);
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlCourseName.DataSource = dt;
                    ddlCourseName.DataTextField = "Name";
                    ddlCourseName.DataValueField = "ID";
                    ddlCourseName.DataBind();

                    ddlCourseName.Items.Insert(0, new ListItem("-- Select Course --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error binding courses: " + ex.Message;
        }
    }

    private void BindExamYears()
    {
        try
        {
            ddlExamYear.Items.Clear();
            ddlExamYear.Items.Add(new ListItem("-- Select Year --", "0"));

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"SELECT DISTINCT Exam_Year
                               FROM Exam e 
                               INNER JOIN Course_PostExam_Application cpea ON e.ID = cpea.Exam_ID
                               ORDER BY Exam_Year DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    foreach (DataRow row in dt.Rows)
                    {
                        string year = row["Exam_Year"].ToString();
                        ddlExamYear.Items.Add(new ListItem(year, year));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error binding exam years: " + ex.Message;
        }
    }

    private void BindExamMonths()
    {
        ddlExamMonth.Items.Clear();
        ddlExamMonth.Items.Add(new ListItem("-- Select Month --", "0"));
        ddlExamMonth.Items.Add(new ListItem("January", "1"));
        ddlExamMonth.Items.Add(new ListItem("July", "7"));
    }

    private void BindPaymentStatuses()
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"SELECT ID, Name
                               FROM Payment_Status
                               WHERE ID IN (1, 2, 4)
                               ORDER BY ID";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlPaymentStatus.DataSource = dt;
                    ddlPaymentStatus.DataTextField = "Name";
                    ddlPaymentStatus.DataValueField = "ID";
                    ddlPaymentStatus.DataBind();

                    ddlPaymentStatus.Items.Insert(0, new ListItem("-- All --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error binding payment statuses: " + ex.Message;
        }
    }

    // ── Dropdown Cascade Events ──────────────────────────────────────────────────

    protected void ddlApplicationType_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            bool isRetotaling = IsRetotalingSelected();
            BindCourseCategories(isRetotaling);

            ddlCourseName.Items.Clear();
            ddlCourseName.Items.Add(new ListItem("-- Select Course --", "0"));
            ddlExamYear.Items.Clear();
            ddlExamYear.Items.Add(new ListItem("-- Select Year --", "0"));
            BindExamYears();
            BindExamMonths();
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error: " + ex.Message;
        }
    }

    protected void ddlCourseCategory_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            BindCourses();
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error: " + ex.Message;
        }
    }

    protected void ddlExamYear_SelectedIndexChanged(object sender, EventArgs e)
    {
    }

    protected void ddlPaymentStatus_SelectedIndexChanged(object sender, EventArgs e)
    {
    }

    private bool IsRetotalingSelected()
    {
        return ddlApplicationType.SelectedValue != "0" &&
               ddlApplicationType.SelectedItem != null &&
               ddlApplicationType.SelectedItem.Text
                   .Replace("-", "").Replace(" ", "")
                   .IndexOf("Retotal", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // ── Search & Show Data ───────────────────────────────────────────────────────

    protected void btnShowReport_Click(object sender, EventArgs e)
    {
        try
        {
            lblError.Visible = false;

            if (!ValidateFilters())
                return;

            string url = ResolveUrl(string.Format(
                "~/HO/Rpt/PostExamApplicationReport.aspx?AppTypeId={0}&CourseCatId={1}&CourseId={2}&ExamYear={3}&ExamMonth={4}&PayStatus={5}",
                ddlApplicationType.SelectedValue,
                ddlCourseCategory.SelectedValue,
                ddlCourseName.SelectedValue,
                ddlExamYear.SelectedValue,
                ddlExamMonth.SelectedValue,
                ddlPaymentStatus.SelectedValue));

            string script = string.Format("window.open('{0}', '_blank');", url);
            ScriptManager.RegisterStartupScript(this, this.GetType(), "OpenReportWindow", script, true);
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error: " + ex.Message;
        }
    }

    private bool ValidateFilters()
    {
        if (ddlApplicationType.SelectedValue == "0")
        {
            lblError.Visible = true;
            lblError.Text = "Please select an Application Type.";
            return false;
        }

        if (ddlCourseCategory.SelectedValue == "0")
        {
            lblError.Visible = true;
            lblError.Text = "Please select a Course Category.";
            return false;
        }

        if (ddlCourseName.SelectedValue == "0")
        {
            lblError.Visible = true;
            lblError.Text = "Please select a Course Name.";
            return false;
        }

        if (ddlExamYear.SelectedValue == "0")
        {
            lblError.Visible = true;
            lblError.Text = "Please select an Exam Year.";
            return false;
        }

        if (ddlExamMonth.SelectedValue == "0")
        {
            lblError.Visible = true;
            lblError.Text = "Please select an Exam Month.";
            return false;
        }

        return true;
    }

    protected void ShowData()
    {
        int appTypeId = Convert.ToInt32(ddlApplicationType.SelectedValue);
        int courseCatId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
        int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
        int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
        int examMonth = Convert.ToInt32(ddlExamMonth.SelectedValue);
        int payStatusId = Convert.ToInt32(ddlPaymentStatus.SelectedValue);

        string appTypeName = GetLookupName("SELECT Request_Name FROM PostResultRequestType_Master WHERE Request_Type_ID = @ID", appTypeId);
        string catName = GetLookupName("SELECT Name FROM Course_Category WHERE ID = @ID", courseCatId);
        string courseName = GetLookupName("SELECT Name FROM [Course] WHERE ID = @ID", courseId);
        string monthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(examMonth);

        lblSubHeader.Text = string.Format(
            "<b>Application Type:</b> {0} &nbsp;&nbsp; " +
            "<b>Course Category:</b> {1} &nbsp;&nbsp; " +
            "<b>Course:</b> {2} &nbsp;&nbsp; " +
            "<b>Exam Period:</b> {3} {4}",
            appTypeName, catName, courseName, monthName, examYear);

        string sql = @"
            SELECT  cpa.ID                                              AS ApplicationID,
                    cpa.Registration_Number                             AS RegistrationNo,
                    cand.Name                                           AS CandidateName,
                    ISNULL(cea.Roll_Number, cpa.Registration_Number)    AS RollNumber,
                    cc.Name                                             AS CourseCategory,
                    c.Code                                              AS CourseCode,
                    c.Name                                              AS CourseName,
                    e.Exam_Year                                         AS ExamYear,
                    e.Exam_Month                                        AS ExamMonth,
                    prt.Request_Name                                    AS ApplicationType,
                    ISNULL(CAST(cpa.Module_ID AS VARCHAR(20)), '')      AS PaperCodes,
                    cpa.Fee_Amount                                      AS FeeAmount,
                    ISNULL(ps.Name, 'Pending')                           AS PaymentStatus,
                    CAST(cpa.Application_Status_ID AS VARCHAR(10))      AS ApplicationStatus,
                    cpa.Created_On                                      AS AppliedOn,
                    ISNULL(CAST(cpa.Demand_Note_ID AS VARCHAR(50)), 'N/A') AS DemandNoteID
            FROM    Course_PostExam_Application     cpa
             LEFT JOIN Course_Exam_Application      cea  ON cea.ID  = cpa.Course_Exam_Appl_ID
             LEFT JOIN Candidate                    cand ON cand.ID = ISNULL(cpa.Candidate_id, cea.Candidate_ID)
             LEFT JOIN [Course]                     c    ON c.ID    = ISNULL(cpa.Course_Id, cea.Course_ID)
             LEFT JOIN Course_Category              cc   ON cc.ID   = c.Course_Category_ID
             LEFT JOIN Exam                         e    ON e.ID    = cpa.Exam_ID
             LEFT JOIN PostResultRequestType_Master prt  ON prt.Request_Type_ID = cpa.Request_Type_ID
             LEFT JOIN Payment_Status               ps   ON ps.ID   = cpa.Payment_Status_ID
            WHERE   cpa.Request_Type_ID    = @AppTypeId
              AND   c.Course_Category_ID   = @CourseCatId
              AND   c.ID                   = @CourseId
              AND   e.Exam_Year            = @ExamYear
              AND   e.Exam_Month           = @ExamMonth
              AND   (@PaymentStatus = 0 OR cpa.Payment_Status_ID = @PaymentStatus)
            ORDER BY cpa.Created_On DESC, cand.Name";

        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@AppTypeId", appTypeId);
                cmd.Parameters.AddWithValue("@CourseCatId", courseCatId);
                cmd.Parameters.AddWithValue("@CourseId", courseId);
                cmd.Parameters.AddWithValue("@ExamYear", examYear);
                cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                cmd.Parameters.AddWithValue("@PaymentStatus", payStatusId);

                conn.Open();
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }

        if (dt == null || dt.Rows.Count == 0)
        {
            lblReportError.Visible = true;
            lblReportError.Text = "No records found for the selected criteria.";
            divResults.Visible = true;
            return;
        }

        BuildTable(dt);
        divResults.Visible = true;
    }

    private void BuildTable(DataTable dt)
    {
        Table tbl = new Table();
        tbl.CssClass = "rpt-table";

        TableRow trHeader = new TableRow();

        string[] headers =
        {
            "S.No.", "Applied On", "Registration No.", "Candidate Name",
            "Roll No.", "Course Category", "Course",
            "Exam Period", "Paper(s)",
            "Fee (₹)", "Payment Status", "Application Status",
            "Demand Note ID"
        };

        foreach (string h in headers)
        {
            TableHeaderCell th = new TableHeaderCell();
            th.Text = h;
            th.HorizontalAlign = HorizontalAlign.Center;
            trHeader.Cells.Add(th);
        }

        tbl.Rows.Add(trHeader);

        int i = 0;
        foreach (DataRow row in dt.Rows)
        {
            i++;
            grandTotal++;

            TableRow tr = new TableRow();
            tr.CssClass = (i % 2 == 0) ? "gdalternate1" : "gdrow1";

            string monthName = CultureInfo.CurrentCulture
                                          .DateTimeFormat
                                          .GetMonthName(Convert.ToInt32(row["ExamMonth"]));
            string examPeriod = string.Format("{0} {1}", monthName, row["ExamYear"]);

            AddCell(tr, i.ToString(), HorizontalAlign.Center, "3%");
            AddCell(tr, FormatDate(row["AppliedOn"]), HorizontalAlign.Center, "7%");
            AddCell(tr, row["RegistrationNo"].ToString(), HorizontalAlign.Left, "8%");
            AddCell(tr, row["CandidateName"].ToString(), HorizontalAlign.Left, "10%");
            AddCell(tr, row["RollNumber"].ToString(), HorizontalAlign.Center, "7%");
            AddCell(tr, row["CourseCategory"].ToString(), HorizontalAlign.Left, "7%");
            AddCell(tr, row["CourseCode"].ToString() + " - " + row["CourseName"].ToString(), HorizontalAlign.Left, "10%");
            AddCell(tr, examPeriod, HorizontalAlign.Center, "7%");
            AddCell(tr, row["PaperCodes"].ToString(), HorizontalAlign.Left, "8%");
            AddCell(tr, string.Format("{0:N0}", Convert.ToDecimal(row["FeeAmount"])), HorizontalAlign.Right, "5%");
            AddCell(tr, row["PaymentStatus"].ToString(), HorizontalAlign.Center, "6%");
            AddCell(tr, row["ApplicationStatus"].ToString() == "1" ? "Applied" : "Approved", HorizontalAlign.Center, "7%");
            AddCell(tr, row["DemandNoteID"].ToString(), HorizontalAlign.Center, "6%");

            tbl.Rows.Add(tr);
        }

        TableRow trFooter = new TableRow();
        trFooter.CssClass = "gdrow1";

        TableCell tcFooter = new TableCell();
        tcFooter.ColumnSpan = 13;
        tcFooter.Text = string.Format("<b>Total Records: {0}</b>", grandTotal);
        tcFooter.HorizontalAlign = HorizontalAlign.Right;
        tcFooter.Style.Add("padding", "10px 8px");
        tcFooter.Style.Add("background", "#f4f6f9");
        tcFooter.Style.Add("font-weight", "bold");

        trFooter.Cells.Add(tcFooter);
        tbl.Rows.Add(trFooter);

        divReportData.Controls.Clear();
        divReportData.Controls.Add(tbl);
    }

    private void AddCell(TableRow tr, string text, HorizontalAlign align, string width)
    {
        TableCell tc = new TableCell();
        tc.Text = text;
        tc.HorizontalAlign = align;
        tc.Width = new Unit(width);
        tr.Cells.Add(tc);
    }

    private string FormatDate(object val)
    {
        if (val == null || val == DBNull.Value)
            return "";

        DateTime dt;
        if (DateTime.TryParse(val.ToString(), out dt))
            return dt.ToString("dd-MMM-yyyy");

        return val.ToString();
    }

    private string GetLookupName(string sql, int id)
    {
        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                object result = cmd.ExecuteScalar();
                return result != null ? result.ToString() : "";
            }
        }
    }
}