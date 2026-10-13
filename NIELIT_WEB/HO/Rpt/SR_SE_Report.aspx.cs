using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;
using Ionic.Zip;
using iTextSharp.text;
using iTextSharp.text.html.simpleparser;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Objects;
using System.Data.OleDb;
using System.Data .SqlClient ;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class SR_SE_Report : BasePage
{
    Table tbl = new Table();
    
    EConnectContext context;
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 applicantTypeID = 0;
    private int courseId;

    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            if (!IsSessionAlive())
            {
                Response.Redirect("~/index.aspx");
            }
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);           

            if (!Page.IsPostBack)
            {
                LoadExamYears(courseId);
                LoadCourses();
                tbl.CssClass = "sample3";
                tbl.BorderStyle  = BorderStyle .Solid ;               
                
                tbl.CellPadding = 2;
                tbl.CellSpacing = 1;
                tbl.Width = Unit.Percentage(100);             
                divReportData.Controls.Add(tbl);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void LoadExamYears(int courseId)
    {
        try
        {
            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"]
                .ConnectionString;

            using (SqlConnection con = new SqlConnection(connStr))
            {
                string query = @"
                SELECT DISTINCT Exam_Year
                FROM Exam
                WHERE Course_Category_ID = 1
                ORDER BY Exam_Year DESC";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        ddlExamYear.DataSource = dr;
                        ddlExamYear.DataTextField = "Exam_Year";
                        ddlExamYear.DataValueField = "Exam_Year";
                        ddlExamYear.DataBind();
                    }
                }
            }

            ddlExamYear.Items.Insert(
                0,
                new System.Web.UI.WebControls.ListItem("-- Select Exam Year --", "0")
            );
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void LoadExamNames(int courseId, int examYear)
    {
        try
        {
            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"]
                .ConnectionString;

            using (SqlConnection con = new SqlConnection(connStr))
            {
                string query = @"
                SELECT ID, Name
                FROM Exam
                WHERE Course_Category_ID = 1
                  AND Course_ID = @CourseID
                  AND Exam_Year = @ExamYear
                ORDER BY ID";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@CourseID", courseId);
                    cmd.Parameters.AddWithValue("@ExamYear", examYear);

                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        ddlExamName.DataSource = dr;
                        ddlExamName.DataTextField = "Name";
                        ddlExamName.DataValueField = "ID";
                        ddlExamName.DataBind();
                    }
                }
            }

            ddlExamName.Items.Insert(
                0,
                new System.Web.UI.WebControls.ListItem("-- Select Exam Name --", "0")
            );
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void ddlExamYear_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            if (ddlExamYear.SelectedValue == "0")
            {
                ddlExamName.Items.Clear();

                ddlExamName.Items.Insert(
                    0,
                    new System.Web.UI.WebControls.ListItem("-- Select Exam Name --", "0")
                );

                return;
            }

            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);

            LoadExamNames(courseId, examYear);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void LoadCourses()
    {
        try
        {
            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"]
                .ConnectionString;

            using (SqlConnection con = new SqlConnection(connStr))
            {
                string query = @"
                SELECT ID, Name
                FROM Course
                WHERE ID IN (1, 2, 3, 4)
                ORDER BY ID";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        ddlCourseName.DataSource = dr;
                        ddlCourseName.DataTextField = "Name";
                        ddlCourseName.DataValueField = "ID";
                        ddlCourseName.DataBind();
                    }
                }
            }

            ddlCourseName.Items.Insert(
                0,
                new System.Web.UI.WebControls.ListItem("-- Select Course --", "0")
            );
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void ddlCourseName_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            ddlExamYear.Items.Clear();
            ddlExamName.Items.Clear();

            ddlExamName.Items.Insert(
                0,
                new System.Web.UI.WebControls.ListItem("-- Select Exam Name --", "0")
            );

            if (ddlCourseName.SelectedValue != "0")
            {
                int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);

                LoadExamYears(courseId);
            }
        }        
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void ExportToExcel(DataTable dt, int courseId, int examYear, long examId, int sendForApproval)
    {
        try
        {
            string approvalText = sendForApproval == 1 ? "Y" : "N";
            string fileName = "SpecialRegistration/ExtensionCandidates_" + courseId + "_" + examYear + "_" + approvalText + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".xls";
            Response.Clear();
            Response.Buffer = true;
            Response.AddHeader("content-disposition", "attachment;filename=" + fileName);
            Response.Charset = "";
            Response.ContentType = "application/vnd.ms-excel";

            using (StringWriter sw = new StringWriter())
            {
                using (HtmlTextWriter hw = new HtmlTextWriter(sw))
                {
                    GridView gv = new GridView();

                    gv.DataSource = dt;
                    gv.DataBind();

                    gv.RenderControl(hw);

                    Response.Write(sw.ToString());
                    Response.Flush();
                    Response.End();
                }
            }
        }
        catch (ThreadAbortException)
        {
            // Response.End() causes ThreadAbortException
        }
    }

    protected void btnExportToExcel_Click(object sender, EventArgs e)
    {
        try
        {
            if (ddlCourseName.SelectedValue == "0")
            {
                ShowAlert("Please select Course.");
                return;
            }

            if (ddlExamYear.SelectedValue == "0")
            {
                ShowAlert("Please select Exam Year.");
                return;
            }

            if (ddlExamName.SelectedValue == "0")
            {
                ShowAlert("Please select Exam Name.");
                return;
            }

            if (ddlSendForApproval.SelectedValue == "-1")
            {
                ShowAlert("Please select Send For Approval.");
                return;
            }

            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
            long examId = Convert.ToInt64(ddlExamName.SelectedValue);
            int sendForApproval = Convert.ToInt32(ddlSendForApproval.SelectedValue);
            string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            DataTable dt = new DataTable();
            using (SqlConnection con = new SqlConnection(connStr))
            {
                using (SqlCommand cmd = new SqlCommand("sp_GetMercyCandidatesForExcel", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@CourseID", courseId);
                    cmd.Parameters.AddWithValue("@ExamYear", examYear);
                    cmd.Parameters.AddWithValue("@ExamID", examId);
                    cmd.Parameters.AddWithValue("@SendForApproval", sendForApproval);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }

            if (dt.Rows.Count == 0)
            {
                ShowAlert("No candidate records found.");
                return;
            }

            ExportToExcel(dt, courseId, examYear, examId, sendForApproval);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private DataTable GetMercyDocuments(int courseId, int examYear, long examId, int sendForApproval)
    {
        string connStr =ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
        DataTable dt = new DataTable();
        using (SqlConnection con = new SqlConnection(connStr))
        {
            using (SqlCommand cmd = new SqlCommand("sp_GetMercyDocumentsForDownload", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@CourseID", SqlDbType.Int).Value =
                    courseId;

                cmd.Parameters.Add("@ExamYear", SqlDbType.Int).Value =
                    examYear;

                cmd.Parameters.Add("@ExamID", SqlDbType.BigInt).Value =
                    examId;

                cmd.Parameters.Add("@SendForApproval", SqlDbType.Int).Value =
                    sendForApproval;

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
        }

        return dt;
    }

    private void DownloadMercyDocuments(DataTable dt)
    {
        string directoryName = "SpecialRegistration/ExtensionCandidatesDocuments_" + Guid.NewGuid().ToString("N");

        string rootPath = Server.MapPath("~/Download/" + directoryName);

        try
        {
            Directory.CreateDirectory(rootPath);
            foreach (DataRow row in dt.Rows)
            {
                if (row["Uploaded_File"] == DBNull.Value)
                    continue;

                long candidateId = Convert.ToInt64(row["Candidate_ID"]);

                string candidateFolder = Path.Combine(rootPath, candidateId.ToString());
                Directory.CreateDirectory(candidateFolder);
                string originalFileName = Convert.ToString(row["Original_File_Name"]);
                string extension = Convert.ToString(row["Extension"]);
                string docType = Convert.ToString(row["Doc_Type"]);
                string fileName;

                if (!string.IsNullOrEmpty(originalFileName))
                {
                    fileName = originalFileName;
                }
                else
                {
                    fileName = docType + extension;
                }

                fileName = MakeSafeFileName(fileName);

                string filePath = Path.Combine(candidateFolder, fileName);

                // Avoid duplicate filenames
                if (File.Exists(filePath))
                {
                    string nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);

                    string ext = Path.GetExtension(fileName);

                    fileName = nameWithoutExtension + "_" + Convert.ToString(row["DocumentID"]) + ext;

                    filePath = Path.Combine(candidateFolder, fileName);
                }

                byte[] fileBytes = (byte[])row["Uploaded_File"];

                File.WriteAllBytes(filePath, fileBytes);
            }

            using (ZipFile zipFile = new ZipFile())
            {
                zipFile.AddDirectory(rootPath);

                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();

                Response.ContentType = "application/zip";

                Response.AddHeader("Content-Disposition", "attachment; filename=SpecialRegistration/ExtensionCandidatesDocuments.zip");

                zipFile.Save(Response.OutputStream);

                Response.Flush();

                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
        }
        finally
        {
            // Delete temporary directory
            if (Directory.Exists(rootPath))
            {
                try
                {
                    Directory.Delete(rootPath, true);
                }
                catch
                {
                   
                }
            }
        }
    }

    protected void btnDownloadDocuments_Click(object sender, EventArgs e)
    {
        try
        {
            if (ddlCourseName.SelectedValue == "0")
            {
                ShowAlert("Please select Course.");
                return;
            }

            if (ddlExamYear.SelectedValue == "0")
            {
                ShowAlert("Please select Exam Year.");
                return;
            }

            if (ddlExamName.SelectedValue == "0")
            {
                ShowAlert("Please select Exam Name.");
                return;
            }

            if (ddlSendForApproval.SelectedValue == "-1")
            {
                ShowAlert("Please select Send For Approval.");
                return;
            }

            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);

            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);

            long examId =  Convert.ToInt64(ddlExamName.SelectedValue);

            int sendForApproval = Convert.ToInt32(ddlSendForApproval.SelectedValue);

            DataTable dt = GetMercyDocuments(courseId, examYear, examId, sendForApproval);

            if (dt.Rows.Count == 0)
            {
                ShowAlert("No documents found.");
                return;
            }
            DownloadMercyDocuments(dt);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private string MakeSafeFileName(string fileName)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(c.ToString(), "_");
        }

        return fileName;
    }   
    public override void VerifyRenderingInServerForm(Control control)
    {
        /* Verifies that the control is rendered */
    }
   
}