using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.IO;
using System.Text;
using EConnect.DAL;
using EConnect.URM;
using EConnect.NIELIT;

public partial class HO_ExamVenueDetails : BasePage
{
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 loginUserNo = 0;
    Int32 currentRoleId = 0;
    string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    /// <summary>
    /// Helper method to add consistent parameters to the stored procedure command
    /// Ensures both display and export use identical parameters
    /// </summary>
    private void AddExamVenueParameters(SqlCommand cmd)
    {
        cmd.Parameters.AddWithValue("@CourseCategoryID", Convert.ToInt32(ddlCourseCategory.SelectedValue));
        cmd.Parameters.AddWithValue("@CourseID", Convert.ToInt32(ddlCourse.SelectedValue));
        cmd.Parameters.AddWithValue("@ExamMonth", Convert.ToInt32(ddlExamMonth.SelectedValue));
        cmd.Parameters.AddWithValue("@ExamYear", Convert.ToInt32(ddlExamYear.SelectedValue));
        cmd.Parameters.AddWithValue("@ExamType", ddlExamType.SelectedValue);
        cmd.Parameters.AddWithValue("@ExamMode", ddlExamMode.SelectedValue);

        // DEBUG: Log parameters
        System.Diagnostics.Debug.WriteLine("===== SP Parameters =====");
        System.Diagnostics.Debug.WriteLine("@CourseCategoryID: " + ddlCourseCategory.SelectedValue);
        System.Diagnostics.Debug.WriteLine("@CourseID: " + ddlCourse.SelectedValue);
        System.Diagnostics.Debug.WriteLine("@ExamMonth: " + ddlExamMonth.SelectedValue);
        System.Diagnostics.Debug.WriteLine("@ExamYear: " + ddlExamYear.SelectedValue);
        System.Diagnostics.Debug.WriteLine("@ExamType: " + ddlExamType.SelectedValue);
        System.Diagnostics.Debug.WriteLine("@ExamMode: " + ddlExamMode.SelectedValue);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
           // if (IsSessionAlive() == false)
           //     Response.Redirect("../Index.aspx");

            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);

          /*  if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
            }*/

            if (!IsPostBack)
            {
                BindCourseCategory();
                BindExamMonth();
                BindExamYear();

                ListItem lst = new ListItem("-- Select One --", "0");
                ddlCourse.Items.Add(lst);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void BindCourseCategory()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                ListItem lst = new ListItem("-- Select One --", "0");
                var Category = (from p in context.CourseCategories
                                where p.IsActive
                                orderby (p.Name)
                                select new { ValueField = p.ID, TextField = p.Name }).Distinct();

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseCategory, Category, lst);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void ddlCourseCategory_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            ddlCourse.Items.Clear();
            ListItem lst = new ListItem("-- Select One --", "0");

            if (ddlCourseCategory.SelectedValue == "0")
            {
                ddlCourse.Items.Add(lst);
                return;
            }

            using (EConnectContext context = new EConnectContext())
            {
                Int32 CourseCategoryID = Convert.ToInt32(ddlCourseCategory.SelectedValue);
                var CourseList = from p in context.Courses
                                 where p.CourseCategoryID == CourseCategoryID
                                 && p.IsActive
                                 select new { ValueField = p.ID, TextField = p.Name + " (" + p.Code + ")" };

                CourseList = CourseList.Distinct();

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourse, CourseList, lst);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void BindExamMonth()
    {
        try
        {
            Dictionary<int, string> months = new Dictionary<int, string>
            {
                { 0, "-- Select One --" },
                { 1, "January" },
                { 2, "February" },
                { 3, "March" },
                { 4, "April" },
                { 5, "May" },
                { 6, "June" },
                { 7, "July" },
                { 8, "August" },
                { 9, "September" },
                { 10, "October" },
                { 11, "November" },
                { 12, "December" }
            };

            ddlExamMonth.DataSource = months;
            ddlExamMonth.DataTextField = "Value";
            ddlExamMonth.DataValueField = "Key";
            ddlExamMonth.DataBind();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void BindExamYear()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                var exams = (from e in context.Exams
                             where e.ExamYear >= 2020
                             select new { ExamYear = e.ExamYear }).ToList().Distinct();

                ddlExamYear.DataSource = exams;
                ddlExamYear.DataTextField = "ExamYear";
                ddlExamYear.DataValueField = "ExamYear";
                ddlExamYear.DataBind();

                ddlExamYear.Items.Insert(0, new ListItem("-- Select Year --", "0"));
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void btnShowData_Click(object sender, EventArgs e)
    {
        try
        {
            if (ddlCourseCategory.SelectedValue == "0" || ddlCourse.SelectedValue == "0" || ddlExamMonth.SelectedValue == "0" || ddlExamYear.SelectedValue == "0")
            {
                ShowAlert("Please select Course Category, Course, Exam Month, and Exam Year.", true);
                return;
            }

            BindGridData();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    private void BindGridData()
    {
        try
        {
            using (SqlConnection con = new SqlConnection(constr))
            {
                using (SqlCommand cmd = new SqlCommand("USP_GetExamVenueDetails", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 300; // 5 minutes timeout

                    // Use helper method to add parameters consistently
                    AddExamVenueParameters(cmd);

                    SqlDataAdapter sda = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    sda.Fill(dt);

                    // DEBUG: Log the actual row count returned from SP
                    System.Diagnostics.Debug.WriteLine("===== BindGridData - USP_GetExamVenueDetails =====");
                    System.Diagnostics.Debug.WriteLine("Rows returned from SP: " + dt.Rows.Count);
                    System.Diagnostics.Debug.WriteLine("GridView PageSize: " + gvExamVenueDetails.PageSize);

                    gvExamVenueDetails.Visible = true;

                    // Show the scroll container and bottom custom pager
                    ScriptManager.RegisterStartupScript(this, GetType(), "ShowGrid", 
                        "document.getElementById('gridViewScrollContainer').style.display='block'; document.getElementById('customPagerBottom').style.display='block'; setTimeout(setGridViewHeight, 100);", true);

                    if (dt.Rows.Count > 0)
                    {
                        gvExamVenueDetails.DataSource = dt;
                        gvExamVenueDetails.DataBind();

                        // DEBUG: Log GridView statistics after binding
                        System.Diagnostics.Debug.WriteLine("After DataBind - PageCount: " + gvExamVenueDetails.PageCount);
                        System.Diagnostics.Debug.WriteLine("After DataBind - Total rows in GridView: " + gvExamVenueDetails.Rows.Count);
                        System.Diagnostics.Debug.WriteLine("Expected total pages: " + Math.Ceiling((double)dt.Rows.Count / gvExamVenueDetails.PageSize));

                        UpdatePagerControls();
                    }
                    else
                    {
                        gvExamVenueDetails.DataSource = dt;
                        gvExamVenueDetails.DataBind();
                        UpdatePagerControls();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    private void UpdatePagerControls()
    {
        int totalPages = gvExamVenueDetails.PageCount;
        int currentPage = gvExamVenueDetails.PageIndex + 1;

        // Update bottom pager
        txtPageNumberBottom.Text = currentPage.ToString();
        lblTotalPagesBottom.Text = totalPages.ToString();

        btnFirstBottom.Enabled = currentPage > 1;
        btnPreviousBottom.Enabled = currentPage > 1;
        btnNextBottom.Enabled = currentPage < totalPages;
        btnLastBottom.Enabled = currentPage < totalPages;
    }

    protected void btnFirst_Click(object sender, EventArgs e)
    {
        gvExamVenueDetails.PageIndex = 0;
        BindGridData();
    }

    protected void btnPrevious_Click(object sender, EventArgs e)
    {
        if (gvExamVenueDetails.PageIndex > 0)
        {
            gvExamVenueDetails.PageIndex--;
            BindGridData();
        }
    }

    protected void btnNext_Click(object sender, EventArgs e)
    {
        if (gvExamVenueDetails.PageIndex < gvExamVenueDetails.PageCount - 1)
        {
            gvExamVenueDetails.PageIndex++;
            BindGridData();
        }
    }

    protected void btnLast_Click(object sender, EventArgs e)
    {
        gvExamVenueDetails.PageIndex = gvExamVenueDetails.PageCount - 1;
        BindGridData();
    }

    protected void btnGoToPage_Click(object sender, EventArgs e)
    {
        try
        {
            // Use the bottom textbox
            string pageText = txtPageNumberBottom.Text;

            int pageNumber;
            if (int.TryParse(pageText, out pageNumber))
            {
                int totalPages = gvExamVenueDetails.PageCount;
                if (pageNumber >= 1 && pageNumber <= totalPages)
                {
                    gvExamVenueDetails.PageIndex = pageNumber - 1;
                    BindGridData();
                }
                else
                {
                    ShowAlert("Please enter a valid page number between 1 and " + totalPages, true);
                    // Reset textbox
                    txtPageNumberBottom.Text = (gvExamVenueDetails.PageIndex + 1).ToString();
                }
            }
            else
            {
                ShowAlert("Please enter a valid page number.", true);
                // Reset textbox
                txtPageNumberBottom.Text = (gvExamVenueDetails.PageIndex + 1).ToString();
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void gvExamVenueDetails_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        try
        {
            gvExamVenueDetails.PageIndex = e.NewPageIndex;
            BindGridData();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        // This method is no longer needed with GridView built-in paging
        // Kept for backward compatibility, but not called anymore
    }

    protected void btnReset_Click(object sender, EventArgs e)
    {
        try
        {
            ddlCourseCategory.SelectedValue = "0";

            ddlCourse.Items.Clear();
            ddlCourse.Items.Insert(0, new ListItem("-- Select One --", "0"));

            ddlExamMonth.SelectedValue = "0";
            ddlExamYear.SelectedValue = "0";
            ddlExamType.SelectedValue = "0";
            ddlExamMode.SelectedValue = "0";

            gvExamVenueDetails.DataSource = null;
            gvExamVenueDetails.DataBind();
            gvExamVenueDetails.Visible = false;

            // Hide the scroll container and custom pager
            ScriptManager.RegisterStartupScript(this, GetType(), "HideGrid", 
                "document.getElementById('gridViewScrollContainer').style.display='none'; document.getElementById('customPagerBottom').style.display='none';", true);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    // Preview Code START
    protected void gvExamVenueDetails_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            HyperLink lnkViewAdmitCard = (HyperLink)e.Row.FindControl("lnkViewAdmitCard");
            HiddenField hdnFirstAppID = (HiddenField)e.Row.FindControl("hdnFirstAppID");
            HiddenField hdnCourseID = (HiddenField)e.Row.FindControl("hdnCourseID");
            HiddenField hdnExamMode = (HiddenField)e.Row.FindControl("hdnExamMode");
            HiddenField hdnExamType = (HiddenField)e.Row.FindControl("hdnExamType");

            if (lnkViewAdmitCard != null && hdnFirstAppID != null && !string.IsNullOrEmpty(hdnFirstAppID.Value))
            {
                // Use the ACTUAL CourseID from the row, not the dropdown filter
                string courseID = !string.IsNullOrEmpty(hdnCourseID.Value) 
                    ? hdnCourseID.Value 
                    : ddlCourse.SelectedValue;  // Fallback to dropdown if CourseID not available

                string appID = hdnFirstAppID.Value;
                string examMode = hdnExamMode.Value;
                string examType = hdnExamType.Value;

                string urlToOpen = "";

                // If they specifically filtered by Practical, open the Practical Admit Card
                if (examType == "Practical")
                {
                    urlToOpen = "../CAND/CoursePracticalAdmitCard_Ver5.aspx?ID=" + courseID + "&Appid=" + appID;
                }
                else
                {
                    // Otherwise default to Theory Admit Card (Online or Offline)
                    if (examMode == "Online")
                    {
                        urlToOpen = "../CAND/OnlineCourseAdmitCard_Ver1.aspx?ID=" + courseID + "&Appid=" + appID;
                    }
                    else
                    {
                        urlToOpen = "../CAND/CourseAdmitCard_Ver8.aspx?ID=" + courseID + "&Appid=" + appID;
                    }
                }

                lnkViewAdmitCard.NavigateUrl = "javascript:window.open('" + urlToOpen + "','Form');";
            }
            else if (lnkViewAdmitCard != null)
            {
                lnkViewAdmitCard.Visible = false;
            }
        }
    }
    // Preview Code END



    // ========== EXCEL DOWNLOAD FUNCTIONALITY - START ==========
    // Updated to match USP_GetExamVenueDetails output columns:
    // Venue Code | Exam Venue | Venue Address | Candidate Count | ExamMode | Course Names

    protected void btnExportToExcel_Click(object sender, EventArgs e)
    {
        try
        {
            // Validate all mandatory fields
            if (ddlCourseCategory.SelectedValue == "0" || ddlCourse.SelectedValue == "0" ||
                ddlExamMonth.SelectedValue == "0" || ddlExamYear.SelectedValue == "0")
            {
                ShowAlert("Please select all mandatory fields.", true);
                return;
            }

            System.Diagnostics.Debug.WriteLine("===== Excel Export Started =====");
            System.Diagnostics.Debug.WriteLine("CourseCategoryID: " + ddlCourseCategory.SelectedValue);
            System.Diagnostics.Debug.WriteLine("CourseID: " + ddlCourse.SelectedValue);
            System.Diagnostics.Debug.WriteLine("ExamMonth: " + ddlExamMonth.SelectedValue);
            System.Diagnostics.Debug.WriteLine("ExamYear: " + ddlExamYear.SelectedValue);
            System.Diagnostics.Debug.WriteLine("ExamType: " + ddlExamType.SelectedValue);
            System.Diagnostics.Debug.WriteLine("ExamMode: " + ddlExamMode.SelectedValue);

            DataTable dt = GetExamVenueDataForExport();

            if (dt == null || dt.Rows.Count == 0)
            {
                ShowAlert("No data found for the selected criteria.", true);
                return;
            }

            System.Diagnostics.Debug.WriteLine("Excel Export - Total rows: " + dt.Rows.Count);

            // ---- Explicitly rename/friendly-fy headers to match SP output ----
            // (Column names already come back as "Venue Code", "Exam Venue", etc.
            //  from the SP's column aliases, so we just confirm/rename Candidate Count
            //  and ExamMode for a cleaner report header if needed.)
            if (dt.Columns.Contains("Candidate Count"))
                dt.Columns["Candidate Count"].ColumnName = "Total Candidates";
            if (dt.Columns.Contains("ExamMode"))
                dt.Columns["ExamMode"].ColumnName = "Exam Mode";

            // Get column indices after renaming
            int venueCodeColIndex = -1;
            int candidateColIndex = -1;

            for (int i = 0; i < dt.Columns.Count; i++)
            {
                if (dt.Columns[i].ColumnName == "Venue Code")
                    venueCodeColIndex = i;
                if (dt.Columns[i].ColumnName == "Total Candidates")
                    candidateColIndex = i;
            }

            GridView GridView1 = new GridView();
            GridView1.AllowPaging = false;
            GridView1.EnableViewState = false;
            GridView1.DataSource = dt;
            GridView1.DataBind();

            Response.Clear();
            Response.Buffer = true;
            Response.AddHeader("content-disposition",
                "attachment;filename=ExamVenueDetails_" + DateTime.Now.ToString("ddMMyyyyHHmmss") + ".xls");
            Response.Charset = "";
            Response.ContentType = "application/vnd.ms-excel";

            StringWriter sw = new StringWriter();
            HtmlTextWriter hw = new HtmlTextWriter(sw);

            // Apply text-mode formatting to the header row so "Venue Code" values
            // that look numeric (e.g. "007") don't lose leading zeros in Excel.
            if (GridView1.HeaderRow != null)
            {
                GridView1.HeaderRow.Attributes.Add("class", "textmode");
            }

            // Apply text-mode to all columns except Total Candidates (keep as numeric for SUM)
            for (int i = 0; i < GridView1.Rows.Count; i++)
            {
                GridViewRow row = GridView1.Rows[i];
                for (int c = 0; c < row.Cells.Count; c++)
                {
                    if (c == candidateColIndex)
                    {
                        // leave as numeric - no textmode class
                        continue;
                    }
                    row.Cells[c].Attributes.Add("class", "textmode");
                }
            }

            GridView1.RenderControl(hw);

            string style = @"<style> .textmode { mso-number-format:\@; } </style>";
            Response.Write(style);
            Response.Output.Write(sw.ToString());
            Response.Flush();
            Response.End();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Excel Export Error: " + ex.ToString());
            ShowAlert("Error exporting to Excel: " + ex.Message, true);
        }
    }

    /// <summary>
    /// Fetches data from Course_Exam_Schedule / Course_Exam_Application tables
    /// via USP_GetExamVenueDetails. Returns DataTable with columns:
    /// Venue Code, Exam Venue, Venue Address, Candidate Count, ExamMode, Course Names
    /// </summary>
    private DataTable GetExamVenueDataForExport()
    {
        DataTable dt = new DataTable();

        try
        {
            using (SqlConnection con = new SqlConnection(constr))
            {
                using (SqlCommand cmd = new SqlCommand("USP_GetExamVenueDetails", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 300;

                    // Use helper method to add parameters consistently
                    AddExamVenueParameters(cmd);

                    System.Diagnostics.Debug.WriteLine("===== Excel Export - Calling USP_GetExamVenueDetails =====");
                    con.Open();
                    SqlDataAdapter sda = new SqlDataAdapter(cmd);
                    sda.Fill(dt);
                    System.Diagnostics.Debug.WriteLine("Excel Export - Rows returned: " + dt.Rows.Count);

                    return dt;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Excel Export Error: " + ex.ToString());
            throw new Exception("Database error: " + ex.Message + " | Stack: " + ex.StackTrace);
        }
    }

    public override void VerifyRenderingInServerForm(Control control)
    {
        // Required for GridView.RenderControl to work in Excel export
    }

    // ========== EXCEL DOWNLOAD FUNCTIONALITY - END ==========


    protected void ddlExamMode_SelectedIndexChanged(object sender, EventArgs e)
    {

    }
}