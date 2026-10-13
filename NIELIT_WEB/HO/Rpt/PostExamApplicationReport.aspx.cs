using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class HO_Rpt_PostExamApplicationReport : BasePage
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

            if (!Page.IsPostBack)
            {
                LoadCounts();
                BindGrid(0);
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error loading report: " + ex.Message;
        }
    }

    private void GetParams(out int appTypeId, out int courseCatId, out int courseId,
                          out int examYear, out int examMonth, out int payStatus)
    {
        int.TryParse(Request.QueryString["AppTypeId"], out appTypeId);
        int.TryParse(Request.QueryString["CourseCatId"], out courseCatId);
        int.TryParse(Request.QueryString["CourseId"], out courseId);
        int.TryParse(Request.QueryString["ExamYear"], out examYear);
        int.TryParse(Request.QueryString["ExamMonth"], out examMonth);
        int.TryParse(Request.QueryString["PayStatus"], out payStatus);
    }

    private void LoadCounts()
    {
        try
        {
            int appTypeId, courseCatId, courseId, examYear, examMonth, payStatus;
            GetParams(out appTypeId, out courseCatId, out courseId, out examYear, out examMonth, out payStatus);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string sql1 = @"
                    SELECT COUNT(DISTINCT cpa.Registration_Number)
                    FROM Course_PostExam_Application cpa
                    INNER JOIN Exam e ON e.ID = cpa.Exam_ID
                    LEFT JOIN [Course] c ON c.ID = cpa.Course_Id
                    WHERE cpa.Request_Type_ID = @AppTypeId
                      AND c.Course_Category_ID = @CourseCatId
                      AND c.ID = @CourseId
                      AND e.Exam_Year = @ExamYear
                      AND e.Exam_Month = @ExamMonth
                      AND (@PayStatus = 0 OR cpa.Payment_Status_ID = @PayStatus)";

                using (SqlCommand cmd = new SqlCommand(sql1, conn))
                {
                    cmd.Parameters.AddWithValue("@AppTypeId", appTypeId);
                    cmd.Parameters.AddWithValue("@CourseCatId", courseCatId);
                    cmd.Parameters.AddWithValue("@CourseId", courseId);
                    cmd.Parameters.AddWithValue("@ExamYear", examYear);
                    cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                    cmd.Parameters.AddWithValue("@PayStatus", payStatus);

                    object result = cmd.ExecuteScalar();
                    int candCount = (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : 0;
                    lblTotalCandidateCount.Text = candCount.ToString();
                }

                string sql2 = @"
                    SELECT COUNT(*)
                    FROM Course_PostExam_Application cpa
                    INNER JOIN Exam e ON e.ID = cpa.Exam_ID
                    LEFT JOIN [Course] c ON c.ID = cpa.Course_Id
                    WHERE cpa.Request_Type_ID = @AppTypeId
                      AND c.Course_Category_ID = @CourseCatId
                      AND c.ID = @CourseId
                      AND e.Exam_Year = @ExamYear
                      AND e.Exam_Month = @ExamMonth
                      AND (@PayStatus = 0 OR cpa.Payment_Status_ID = @PayStatus)";

                using (SqlCommand cmd = new SqlCommand(sql2, conn))
                {
                    cmd.Parameters.AddWithValue("@AppTypeId", appTypeId);
                    cmd.Parameters.AddWithValue("@CourseCatId", courseCatId);
                    cmd.Parameters.AddWithValue("@CourseId", courseId);
                    cmd.Parameters.AddWithValue("@ExamYear", examYear);
                    cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                    cmd.Parameters.AddWithValue("@PayStatus", payStatus);

                    object result = cmd.ExecuteScalar();
                    int modCount = (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : 0;
                    lblTotalModuleCount.Text = modCount.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error loading counts: " + ex.Message;
        }
    }

    private void BindGrid(int pageIndex)
    {
        try
        {
            lblError.Visible = false;

            int appTypeId, courseCatId, courseId, examYear, examMonth, payStatus;
            GetParams(out appTypeId, out courseCatId, out courseId, out examYear, out examMonth, out payStatus);

            string appTypeName = GetLookupName("SELECT Request_Name FROM PostResultRequestType_Master WHERE Request_Type_ID = @ID", appTypeId);
            string catName = GetLookupName("SELECT Name FROM Course_Category WHERE ID = @ID", courseCatId);
            string courseName = GetLookupName("SELECT Name FROM [Course] WHERE ID = @ID", courseId);
            string monthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(examMonth);

            string payStatusText = payStatus > 0
                ? GetLookupName("SELECT Name FROM Payment_Status WHERE ID = @ID", payStatus)
                : "All";

            lblSubHeader.Text = string.Format(
                "<b>Application Type:</b> {0} &nbsp;&nbsp; " +
                "<b>Course Category:</b> {1} &nbsp;&nbsp; " +
                "<b>Course:</b> {2} &nbsp;&nbsp; " +
                "<b>Exam Period:</b> {3} {4} &nbsp;&nbsp; " +
                "<b>Payment Status:</b> {5}",
                appTypeName, catName, courseName, monthName, examYear, payStatusText);

            DataTable raw = GetReportData();

            if (raw == null || raw.Rows.Count == 0)
            {
                lblError.Visible = true;
                lblError.Text = "No records found for the selected filter criteria.";
                return;
            }

            DataTable display = BuildDisplayTable(raw);

            gvReport.DataSource = display;
            gvReport.PageIndex = pageIndex;
            gvReport.DataBind();
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Error loading report: " + ex.Message;
        }
    }

    private DataTable GetReportData()
    {
        int appTypeId, courseCatId, courseId, examYear, examMonth, payStatus;
        GetParams(out appTypeId, out courseCatId, out courseId, out examYear, out examMonth, out payStatus);

        string sql = @"
            SELECT  cpa.ID                                              AS ApplicationID,
                    cpa.Registration_Number                             AS RegistrationNo,
                    ISNULL(cpa.Application_number, cpa.Registration_Number) AS ApplicationNo,
                    cand.Name                                           AS CandidateName,
                    ISNULL(cea.Roll_Number, cpa.Registration_Number)    AS RollNumber,
                    cc.Name                                             AS CourseCategory,
                    c.Code                                              AS CourseCode,
                    c.Name                                              AS CourseName,
                    e.Exam_Year                                         AS ExamYear,
                    e.Exam_Month                                        AS ExamMonth,
                    prt.Request_Name                                    AS ApplicationType,
                    ISNULL(m.Short_Name, ISNULL(m.Name, CAST(cpa.Module_ID AS VARCHAR(20)))) AS PaperCodes,
                    cpa.Fee_Amount                                      AS PaymentAmount,
                    cpa.Fee_Amount                                      AS FeeAmount,
                    ISNULL(ps.Name, 'Pending')                           AS PaymentStatus,
                    CAST(cpa.Application_Status_ID AS VARCHAR(10))      AS ApplicationStatus,
                    cpa.Created_On                                      AS AppliedOn,
                    cpa.Created_On                                      AS PaymentDate,
                    ISNULL(CAST(cpa.Demand_Note_ID AS VARCHAR(50)), 'N/A') AS DemandNoteID
            FROM    Course_PostExam_Application     cpa
             LEFT JOIN Course_Exam_Application      cea  ON cea.ID  = cpa.Course_Exam_Appl_ID
             LEFT JOIN Candidate                    cand ON cand.ID = ISNULL(cpa.Candidate_id, cea.Candidate_ID)
             LEFT JOIN [Course]                     c    ON c.ID    = ISNULL(cpa.Course_Id, cea.Course_ID)
             LEFT JOIN Course_Category              cc   ON cc.ID   = c.Course_Category_ID
             LEFT JOIN Exam                         e    ON e.ID    = cpa.Exam_ID
             LEFT JOIN Module                       m    ON m.ID    = cpa.Module_ID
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
                cmd.Parameters.AddWithValue("@PaymentStatus", payStatus);

                conn.Open();
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }
        return dt;
    }

    private DataTable BuildDisplayTable(DataTable raw)
    {
        DataTable dt = new DataTable();
        dt.Columns.Add("SNo", typeof(int));
        dt.Columns.Add("RegistrationNo", typeof(string));
        dt.Columns.Add("ApplicationNo", typeof(string));
        dt.Columns.Add("CandidateName", typeof(string));
        dt.Columns.Add("RollNumber", typeof(string));
        dt.Columns.Add("PaperCodes", typeof(string));
        dt.Columns.Add("AppliedOn", typeof(string));
        dt.Columns.Add("PaymentAmount", typeof(string));
        dt.Columns.Add("PaymentDate", typeof(string));
        dt.Columns.Add("PaymentStatus", typeof(string));
        dt.Columns.Add("CourseCategory", typeof(string));
        dt.Columns.Add("Course", typeof(string));
        dt.Columns.Add("ExamPeriod", typeof(string));
        dt.Columns.Add("FeeAmount", typeof(string));
        dt.Columns.Add("ApplicationStatus", typeof(string));
        dt.Columns.Add("DemandNoteID", typeof(string));

        int sno = 0;
        foreach (DataRow r in raw.Rows)
        {
            sno++;
            DataRow dr = dt.NewRow();
            dr["SNo"] = sno;
            dr["RegistrationNo"] = r["RegistrationNo"].ToString();
            dr["ApplicationNo"] = r["ApplicationNo"].ToString();
            dr["CandidateName"] = r["CandidateName"].ToString();
            dr["RollNumber"] = r["RollNumber"].ToString();
            dr["PaperCodes"] = r["PaperCodes"].ToString();

            DateTime appliedOn;
            dr["AppliedOn"] = DateTime.TryParse(r["AppliedOn"].ToString(), out appliedOn)
                              ? appliedOn.ToString("dd-MMM-yyyy")
                              : r["AppliedOn"].ToString();

            dr["PaymentAmount"] = string.Format("{0:N0}", Convert.ToDecimal(r["PaymentAmount"]));

            DateTime paymentDate;
            dr["PaymentDate"] = DateTime.TryParse(r["PaymentDate"].ToString(), out paymentDate)
                              ? paymentDate.ToString("dd-MMM-yyyy")
                              : r["PaymentDate"].ToString();

            dr["PaymentStatus"] = r["PaymentStatus"].ToString();
            dr["CourseCategory"] = r["CourseCategory"].ToString();
            dr["Course"] = r["CourseCode"].ToString() + " - " + r["CourseName"].ToString();

            int m = Convert.ToInt32(r["ExamMonth"]);
            string mName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m);
            dr["ExamPeriod"] = mName + " " + r["ExamYear"].ToString();

            dr["FeeAmount"] = string.Format("{0:N0}", Convert.ToDecimal(r["FeeAmount"]));
            dr["ApplicationStatus"] = r["ApplicationStatus"].ToString() == "1" ? "Applied" : "Approved";
            dr["DemandNoteID"] = r["DemandNoteID"].ToString();

            dt.Rows.Add(dr);
        }

        return dt;
    }

    protected void gvReport_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        BindGrid(e.NewPageIndex);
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

    protected void imgXL_Click(object sender, ImageClickEventArgs e)
    {
        ExportGrid(BuildExportFileName("xls"), "application/vnd.ms-excel");
    }

    protected void imgDOC_Click(object sender, ImageClickEventArgs e)
    {
        ExportGrid(BuildExportFileName("doc"), "application/vnd.ms-word");
    }

    private string BuildExportFileName(string ext)
    {
        int appTypeId, courseCatId, courseId, examYear, examMonth, payStatus;
        GetParams(out appTypeId, out courseCatId, out courseId, out examYear, out examMonth, out payStatus);

        string courseName = GetLookupName("SELECT Name FROM [Course] WHERE ID = @ID", courseId);
        string appTypeName = GetLookupName("SELECT Request_Name FROM PostResultRequestType_Master WHERE Request_Type_ID = @ID", appTypeId);

        string safeCourse = string.IsNullOrEmpty(courseName) ? "Course" : courseName.Replace(" ", "_");
        string safeType = string.IsNullOrEmpty(appTypeName) ? "PostExam" : appTypeName.Replace(" ", "_");

        return string.Format("PostExamApp_{0}_{1}_{2}_{3}.{4}",
                             safeType, safeCourse, examYear, examMonth, ext);
    }

    private void ExportGrid(string fileName, string contentType)
    {
        try
        {
            gvReport.AllowPaging = false;
            BindGrid(0);

            Response.Clear();
            Response.Buffer = true;
            Response.AddHeader("content-disposition", "attachment;filename=" + fileName);
            Response.Charset = "UTF-8";
            Response.ContentEncoding = System.Text.Encoding.UTF8;
            Response.ContentType = contentType;

            int colCount = gvReport.Columns.Count > 0 ? gvReport.Columns.Count : 10;

            int appTypeId, courseCatId, courseId, examYear, examMonth, payStatus;
            GetParams(out appTypeId, out courseCatId, out courseId, out examYear, out examMonth, out payStatus);

            string appTypeName = GetLookupName("SELECT Request_Name FROM PostResultRequestType_Master WHERE Request_Type_ID = @ID", appTypeId);
            string catName = GetLookupName("SELECT Name FROM Course_Category WHERE ID = @ID", courseCatId);
            string courseName = GetLookupName("SELECT Name FROM [Course] WHERE ID = @ID", courseId);
            string monthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(examMonth);

            string payStatusText = payStatus > 0
                ? GetLookupName("SELECT Name FROM Payment_Status WHERE ID = @ID", payStatus)
                : "All";

            using (StringWriter sw = new StringWriter())
            {
                using (HtmlTextWriter hw = new HtmlTextWriter(sw))
                {
                    Table table = new Table();
                    table.BorderWidth = 1;
                    table.BorderColor = System.Drawing.Color.FromArgb(220, 227, 234);
                    table.CellPadding = 6;
                    table.CellSpacing = 0;
                    table.GridLines = GridLines.Both;

                    // Row 1: Main Title
                    TableRow rowTitle = new TableRow();
                    TableCell cellTitle = new TableCell();
                    cellTitle.ColumnSpan = colCount;
                    cellTitle.Text = "NIELIT - Post-Exam Application Report (" + appTypeName + ")";
                    cellTitle.Font.Bold = true;
                    cellTitle.Font.Size = 13;
                    cellTitle.Font.Name = "Calibri";
                    cellTitle.ForeColor = System.Drawing.Color.White;
                    cellTitle.BackColor = System.Drawing.Color.FromArgb(44, 62, 80);
                    cellTitle.HorizontalAlign = HorizontalAlign.Center;
                    cellTitle.Height = Unit.Pixel(30);
                    rowTitle.Cells.Add(cellTitle);
                    table.Rows.Add(rowTitle);

                    // Row 2: Metadata Subheader
                    TableRow rowMeta1 = new TableRow();
                    TableCell cellMeta1 = new TableCell();
                    cellMeta1.ColumnSpan = colCount;
                    cellMeta1.Text = string.Format(
                        "<b>Application Type:</b> {0} &nbsp;&nbsp;|&nbsp;&nbsp; " +
                        "<b>Category:</b> {1} &nbsp;&nbsp;|&nbsp;&nbsp; " +
                        "<b>Course:</b> {2} &nbsp;&nbsp;|&nbsp;&nbsp; " +
                        "<b>Exam Period:</b> {3} {4} &nbsp;&nbsp;|&nbsp;&nbsp; " +
                        "<b>Payment Status:</b> {5}",
                        appTypeName, catName, courseName, monthName, examYear, payStatusText);
                    cellMeta1.Font.Size = 10;
                    cellMeta1.Font.Name = "Calibri";
                    cellMeta1.BackColor = System.Drawing.Color.FromArgb(240, 244, 248);
                    cellMeta1.HorizontalAlign = HorizontalAlign.Center;
                    cellMeta1.Height = Unit.Pixel(24);
                    rowMeta1.Cells.Add(cellMeta1);
                    table.Rows.Add(rowMeta1);

                    // Row 3: Generation Timestamp
                    TableRow rowMeta2 = new TableRow();
                    TableCell cellMeta2 = new TableCell();
                    cellMeta2.ColumnSpan = colCount;
                    cellMeta2.Text = "<b>Report Generated:</b> " + DateTime.Now.ToString("dd-MMM-yyyy hh:mm tt");
                    cellMeta2.Font.Size = 9;
                    cellMeta2.Font.Name = "Calibri";
                    cellMeta2.BackColor = System.Drawing.Color.FromArgb(240, 244, 248);
                    cellMeta2.HorizontalAlign = HorizontalAlign.Center;
                    cellMeta2.Height = Unit.Pixel(20);
                    rowMeta2.Cells.Add(cellMeta2);
                    table.Rows.Add(rowMeta2);

                    // Row 4: Blank spacing row
                    TableRow rowSpace = new TableRow();
                    TableCell cellSpace = new TableCell();
                    cellSpace.ColumnSpan = colCount;
                    cellSpace.Text = "&nbsp;";
                    cellSpace.Height = Unit.Pixel(8);
                    rowSpace.Cells.Add(cellSpace);
                    table.Rows.Add(rowSpace);

                    // Row 5: Column Headers
                    if (gvReport.HeaderRow != null)
                    {
                        TableRow hRow = new TableRow();
                        foreach (TableCell cell in gvReport.HeaderRow.Cells)
                        {
                            TableCell hCell = new TableCell();
                            hCell.Text = cell.Text;
                            hCell.Font.Bold = true;
                            hCell.Font.Size = 10;
                            hCell.Font.Name = "Calibri";
                            hCell.ForeColor = System.Drawing.Color.White;
                            hCell.BackColor = System.Drawing.Color.FromArgb(44, 62, 80);
                            hCell.HorizontalAlign = HorizontalAlign.Center;
                            hCell.Height = Unit.Pixel(24);
                            hRow.Cells.Add(hCell);
                        }
                        table.Rows.Add(hRow);
                    }

                    // Data Rows
                    bool alt = false;
                    foreach (GridViewRow row in gvReport.Rows)
                    {
                        TableRow dRow = new TableRow();
                        dRow.BackColor = alt ? System.Drawing.Color.FromArgb(248, 250, 252) : System.Drawing.Color.White;
                        alt = !alt;

                        for (int i = 0; i < row.Cells.Count; i++)
                        {
                            TableCell cell = row.Cells[i];
                            TableCell dCell = new TableCell();
                            dCell.Text = cell.Text;
                            dCell.Font.Size = 10;
                            dCell.Font.Name = "Calibri";
                            dCell.HorizontalAlign = cell.HorizontalAlign;

                            // Apply text mode format so Excel doesn't format registration/app numbers as scientific notation
                            if (i == 1 || i == 2 || i == 4)
                            {
                                dCell.Attributes.Add("class", "textmode");
                            }

                            dRow.Cells.Add(dCell);
                        }
                        table.Rows.Add(dRow);
                    }

                    table.RenderControl(hw);

                    string wordLandscapeCss = contentType.Contains("word") ? @"
                    @page WordSection1 {
                        size: 11.0in 8.5in;
                        mso-page-orientation: landscape;
                        margin: 0.5in;
                    }
                    div.WordSection1 { page: WordSection1; }" : "";

                    string style = string.Format(@"<html xmlns:o='urn:schemas-microsoft-com:office:office' xmlns:w='urn:schemas-microsoft-com:office:word' xmlns:x='urn:schemas-microsoft-com:office:excel' xmlns='http://www.w3.org/TR/REC-html40'>
                    <head>
                    <meta http-equiv='Content-Type' content='text/html; charset=utf-8'>
                    <!--[if gte mso 9]>
                    <xml>
                     <w:WordDocument>
                      <w:View>Print</w:View>
                      <w:Zoom>100</w:Zoom>
                      <w:DoNotOptimizeForBrowser/>
                     </w:WordDocument>
                    </xml>
                    <![endif]-->
                    <style>
                    {0}
                    body {{ font-family: Calibri, sans-serif; }}
                    table {{ border-collapse: collapse; font-family: Calibri, sans-serif; width: 100%; table-layout: auto; }}
                    th, td {{ border: 1px solid #dce3ea; padding: 4px 5px; font-size: 8.5pt; font-family: Calibri, sans-serif; word-wrap: break-word; }}
                    .textmode {{ mso-number-format:\@; }}
                    </style>
                    </head>
                    <body><div class='WordSection1'>", wordLandscapeCss);

                    Response.Write(style);
                    Response.Write("\uFEFF"); // Write UTF-8 BOM byte order mark
                    Response.Output.Write(sw.ToString());
                    Response.Write("</div></body></html>");
                    Response.Flush();
                    Response.End();
                }
            }
        }
        catch (Exception ex)
        {
            lblError.Visible = true;
            lblError.Text = "Export Error: " + ex.Message;
        }
    }

    public override void VerifyRenderingInServerForm(Control control) { }
}
