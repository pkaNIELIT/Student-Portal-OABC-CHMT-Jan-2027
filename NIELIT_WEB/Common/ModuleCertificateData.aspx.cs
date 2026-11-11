using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Web;
using System.Transactions;
using System.Web.UI.WebControls;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;
using Ionic.Zip;
using System.Configuration;
using System.Data.SqlClient;


public partial class ModuleCertificateData : BasePage
{
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 currentRoleId = 0;
    Int32 loginUserNo = 0;

    // Server controls are generated automatically from ModuleCertificateData.aspx.

    // ---- Batch-wise ZIP download state (kept in hidden fields so it survives the postback of a ZIP link click) ----
    private const long MAX_ZIP_SIZE_BYTES = 314572800;      // 300 MB per ZIP
    private const int ACCDB_ROWS_PER_FILE = 25000;          // rows per .accdb part (Module / Personal data) - tune if needed
    private const string ManifestFileName = "_manifest.txt";
    private const string PrefixModule = "C_M_D_";
    private const string PrefixPersonal = "C_P_D_";
    private const string PrefixPhoto = "C_Photo_";

    private int TotalFiles
    {
        get { return Convert.ToInt32(hdnTotalFiles.Value == "" ? "0" : hdnTotalFiles.Value); }
        set { hdnTotalFiles.Value = value.ToString(); }
    }

    private int FilesPerZip
    {
        get { return Convert.ToInt32(hdnFilesPerZip.Value == "" ? "0" : hdnFilesPerZip.Value); }
        set { hdnFilesPerZip.Value = value.ToString(); }
    }

    private string DirectoryName
    {
        get { return hdnDirectoryName.Value; }
        set { hdnDirectoryName.Value = value; }
    }

    private int TotalZips
    {
        get { return Convert.ToInt32(hdnTotalZips.Value == "" ? "0" : hdnTotalZips.Value); }
        set { hdnTotalZips.Value = value.ToString(); }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            if (IsSessionAlive() == false)
                Response.Redirect("../Index.aspx");
            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);
            if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
            }
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);
            if (!IsPostBack)
            {
                ModuleCertificateRequestEntryAuto();
                BindCourseLevel();
                BindNewRequest();
            }
        }
        catch (Exception) { }
    }

    void ModuleCertificateRequestEntryAuto()
    {
        try
        {
            string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection Conn = new SqlConnection(constr))
            {
                using (SqlCommand cmd = new SqlCommand("ModuleCertificateRequestEntryAuto", Conn))
                {
                    Conn.Open();
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }

    }

    protected void BindCourseLevel()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {

                ListItem lst = new ListItem("--Select One--", "0");
                var level = from p in context.Courses
                            where p.CourseCategoryID == 1
                            orderby (p.ID)
                            select new { ValueField = p.ID, TextField = p.Code };

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseName, level.Distinct(), lst);
            }
            ;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void BindNewRequest()
    {
        try
        {
            using (var context = new EConnectContext())
            {
                btnProcess.Visible = false; ;
                Int32 PayStatus = Convert.ToInt32(enmPaymentStatus.Paid);
                var application = (from p in context.ModuleCertificateRequests
                                   where (p.PaymentStatusID == PayStatus || p.PaymentStatusID == 5)
                                   && p.BatchID == null && p.IsBlocked != true
                                   group p by new { p.CourseID, p.Course.Name } into c
                                   select new { CourseId = c.Key.CourseID, CourseName = c.Key.Name, RequestCount = c.Count(p => p.BatchID == null) });
                application = application.OrderBy(p => p.CourseId);
                PagingBar1.Bind(application, ref gbapplicant);
                uPnlGrid1.Update();
                uPnlNavigation.Update();

                if (application.Count() > 0)
                { btnProcess.Visible = true; }
            }
        }
        catch (Exception ex) { ShowAlert(ex.Message); }
    }

    protected void ModuleBatchAssignment(Int32 CourseId)
    {
        //int BatchId = 0;
        //Int32 PayStatus = Convert.ToInt32(enmPaymentStatus.Paid);
        //using (TransactionScope scope = new TransactionScope())
        //{
        //    using (var context = new EConnectContext())
        //    {
        //        //var unaggignedrequest = (from p in context.ModuleCertificateRequests
        //        //                         where p.BatchID == null
        //        //                         && p.CourseID == CourseId
        //        //                         && p.PaymentStatusID == PayStatus
        //        //                         select p).ToList();

        //        var unaggignedrequest = (from p in context.ModuleCertificateRequests
        //                                 where p.BatchID == null
        //                                 && p.CourseID == CourseId
        //                                 && (p.PaymentStatusID == PayStatus || p.PaymentStatusID==5 )
        //                                 && p.IsBlocked ==  false
        //                                 select p).ToList();

        //        if (unaggignedrequest.Count() > 0)
        //        {
        //            ModuleCertificateBatch newbatch = new ModuleCertificateBatch();
        //            newbatch.CourseID = CourseId;
        //            newbatch.Size = unaggignedrequest.Count();
        //            newbatch.CreatedDate = DateTime.Now;
        //            context.ModuleCertificateBatchs.Add(newbatch);
        //            context.SaveChanges();

        //            BatchId = newbatch.ID;

        //            for (int i = 0; i < unaggignedrequest.Count(); i++)
        //            {
        //                ModuleCertificateRequest AssignBatch = context.ModuleCertificateRequests.Find(unaggignedrequest[i].ID);
        //                AssignBatch.BatchID = BatchId;
        //                context.Entry(AssignBatch).State = System.Data.Entity.EntityState.Modified;
        //            }
        //            context.SaveChanges();
        //        } scope.Complete();
        //    }
        //}

        try
        {
            string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection Conn = new SqlConnection(constr))
            {
                using (SqlCommand cmd = new SqlCommand("Module_certificate_batch_assign", Conn))
                {
                    Conn.Open();
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@course_id", CourseId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void ddlCourseName_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                Int32 level = Convert.ToInt32(ddlCourseName.SelectedValue);
                ListItem lst = new ListItem("--Select One--", "0");
                var batch = (context.ModuleCertificateBatchs
                            .Where(p => p.CourseID == level)
                            .OrderByDescending(p => p.ID)).ToList();

                var cbatch = batch.Select(s => new { ValueField = s.ID, TextField = string.Format("{0,-15} (count:{1,7})", s.ID, s.Size) });

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlBatchNumber, cbatch, lst);
            }
            ;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    // "Download Data": builds the files for the selected Data File (Module / Personal / Photo) in batches and lists the ZIP links
    protected void btnDownload_Click(object sender, EventArgs e)
    {
        try
        {
            ResetDownloadState();

            Int32 batchId = Convert.ToInt32(ddlBatchNumber.SelectedValue);
            Int32 courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            string courseCode = ddlCourseName.SelectedItem.Text;
            string dataFile = ddlDataFile.SelectedValue;

            if (dataFile != "1" && dataFile != "2" && dataFile != "3")
            {
                ShowAlert("Please select Data File.", true);
                return;
            }

            if (dataFile == "3")
                PreparePhotoFolder(courseId, batchId, courseCode);
            else
                PrepareAccdbFolder(dataFile, courseId, batchId, courseCode);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void btnProcess_Click(object sender, EventArgs e)
    {
        using (var context = new EConnectContext())
        {
            Int32 CourseId = 0;

            for (int i = 0; i < gbapplicant.Rows.Count; i++)
            {
                CheckBox cbx = (CheckBox)gbapplicant.Rows[i].FindControl("chkchild");
                if (cbx != null)
                {
                    if (cbx.Checked)
                    {
                        CourseId = Convert.ToInt32(gbapplicant.DataKeys[i].Value);
                        if (CourseId != 0)
                            ModuleBatchAssignment(CourseId);
                    }
                }
            }
            BindNewRequest();
        }
    }
    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            gbapplicant.PageIndex = PagingBar1.CurrentPageIndex;
            BindNewRequest();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void gbapplicant_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        try
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                e.Row.Cells[0].Text = ((e.Row.RowIndex + 1) + (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex)).ToString();
            }
        }
        catch (Exception ex) { ShowAlert(ex.Message); }
    }


    // =====================================================================================
    //  BATCH-WISE ZIP DOWNLOAD  (Candidate Module Data / Candidate Personal Data / Candidate Photo)
    //  Same logic as downloadImages_course: files are first created in a folder under ~/Download,
    //  then ZIPs of ~300MB are built on demand when the user clicks a link.
    //    Module / Personal data -> split into several .accdb parts (ACCDB_ROWS_PER_FILE rows each)
    //    Photo                  -> one .jpg per candidate
    // =====================================================================================

    private string PrefixFor(string dataFile)
    {
        if (dataFile == "1") return PrefixModule;
        if (dataFile == "2") return PrefixPersonal;
        return PrefixPhoto;
    }

    private bool IsPhotoFolder(string directoryName)
    {
        return directoryName != null && directoryName.StartsWith(PrefixPhoto, StringComparison.Ordinal);
    }

    private string FilePatternFor(string directoryName)
    {
        return IsPhotoFolder(directoryName) ? "*.jpg" : "*.accdb";
    }

    private string ItemLabelFor(string directoryName)
    {
        return IsPhotoFolder(directoryName) ? "Photos" : "Files";
    }

    private string DataFileTitle(string dataFile)
    {
        if (dataFile == "1") return "Candidate Module Data";
        if (dataFile == "2") return "Candidate Personal Data";
        return "Candidate Photo";
    }

    // Folder name is deterministic (no timestamp) so Fast Download / later runs can re-use it.
    private string BuildDirectoryName(string dataFile, int batchId, string courseCode)
    {
        string safeCode = string.Join("_", (courseCode ?? "").Split(Path.GetInvalidFileNameChars())).Replace(' ', '_');
        return PrefixFor(dataFile) + batchId + "_" + safeCode;
    }

    // DirectoryName lives in a hidden field (client can edit it), so never trust it blindly.
    private bool IsSafeDirectoryName(string name)
    {
        return !string.IsNullOrEmpty(name)
            && (name.StartsWith(PrefixModule, StringComparison.Ordinal)
                || name.StartsWith(PrefixPersonal, StringComparison.Ordinal)
                || name.StartsWith(PrefixPhoto, StringComparison.Ordinal))
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
            && !name.Contains("..");
    }

    // Fresh parameter objects every time (a SqlParameter cannot be shared between two commands)
    private SqlParameter[] NewParams(int courseId, int batchId)
    {
        SqlParameter courseParam = new SqlParameter("@CourseId", SqlDbType.Int);
        courseParam.Value = courseId;
        SqlParameter batchParam = new SqlParameter("@Batch", SqlDbType.Int);
        batchParam.Value = batchId;
        return new SqlParameter[] { courseParam, batchParam };
    }

    private void ResetDownloadState()
    {
        TotalFiles = 0;
        FilesPerZip = 0;
        TotalZips = 0;
        DirectoryName = "";
        pnlDownloadOptions.Visible = false;
        lblZipInfo.Text = "";
        lblDownloadStatus.Text = "";
        lblDownloadWarning.Text = "";
        rptZipFiles.DataSource = null;
        rptZipFiles.DataBind();
    }

    // ------------------------------------------------------------------ SQL (unchanged from the original page)

    private string GetModuleSql()
    {
        return "select a.Registration_Number as 'registration_no'," +
                                    "case a.Course_ID  when 1 then 'O' when 2 then 'A' when 3 then 'B' when 4 then 'C' end  as 'level_code'," +
                                    "b.Short_Name  module_code ,b.Name  module_desc,isnull(b.NumberOfHours, '') hours,isnull(b.NumberOfCredits, '') credits," +
                                    "DateName( month , DateAdd( month , a.exam_month , -1 ) ) as 'passing_month'," +
                                    "a.Exam_Year as 'passing_year', r.Code as 'grade', '' as 'module_remarks', 'Y' as 'whether_module_certificate',(select  top 1 apaar_id from  nielit.dbo.course_registration_application cra  " +
                                     " where  cra.Course_ID = m.Course_ID  and a.Module_ID = m.Module_ID and a.Candidate_ID = cra.Candidate_ID) as apaarID" +
                                    " from Course_Exam_Application_Detail a , Module b, ModuleCertificateRequest m , Result_Grading r " +
                                    "where m.Is_Blocked = 0 and a.Registration_Number =m.Registration_No and a.Course_ID = m.Course_ID " +
                                    "and a.Module_ID = b.ID and b.ID = m.Module_ID and ((a.Result_Grade_ID = r.ID and r.Description = 'Pass') OR (a.Is_Canceled = 1 and a.Old_Result_Grade_ID = r.ID and r.Description = 'Pass'))  and a.Course_ID = @CourseId" + " and m.Batch_ID =@Batch " +
                                   "and not exists (select 1 from Candidate c, Course_Exam_Application_Detail rd, course_registration_application cra where rd.Candidate_ID =c.id and rd.Registration_Number =a.Registration_Number and cra.Candidate_ID =c.id and ((c.Guardian_Name is not null and cra.affidavitNo is null )  ))";
    }

    private string GetPersonalSql()
    {
        return "select '' certificate_no, a.Registration_No as 'registration_no', b.Name as 'Name'," +
                                "b.Father_Name as 'f_name', b.Mother_Name as 'm_name', b.Guardian_Name as 'g_Name'," +
                                "cra.affidavitNo as 'affidavit_srno', cra.affidavitDate as 'affidavit_date', b.Dob as 'd_o_b'," +
                                "'0' as 'phase_no', cast(GETDATE() as date) as 'phase_generation_date','January' as 'phase_month','1900' as 'phase_year'," +
                                "case a.Course_ID  when 1 then 'O' when 2 then 'A' when 3 then 'B' when 4 then 'C' end  as 'level_code', " +
                                "'' as 'final_grade', '0' as 'overall_percentage', '' as 'address1' , '' as 'address2', '' as 'address3','' as 'city','' as 'State','' as 'pin', '' as 'remarks', cra.Apaar_ID apaarID" +
                                " from  ModuleCertificateRequest m ,Registration_Detail a join Candidate b on a.Candidate_ID =b.ID left join " +
                                "course_registration_application cra  on  cra.Candidate_ID =b.id and cra.id =(select max(cra1.id)  from course_registration_application cra1 where cra1.Candidate_ID  = b.id and cra1.Course_ID =a.Course_ID ) and ((b.Guardian_Name is not null and cra.affidavitNo is not null ) ) where " +
                               "  a.Registration_No = m.Registration_No and a.Course_ID =@CourseId and m.Batch_ID = @Batch and m.Is_Blocked = 0 ";
    }

    private string GetAccdbSql(string dataFile)
    {
        return dataFile == "1" ? GetModuleSql() : GetPersonalSql();
    }

    // ------------------------------------------------------------------ Candidate Module / Personal data (.accdb parts)

    private void PrepareAccdbFolder(string dataFile, int courseId, int batchId, string courseCode)
    {
        string directoryName = BuildDirectoryName(dataFile, batchId, courseCode);
        string fullDirectoryPath = Server.MapPath("~/Download/" + directoryName);

        DataTable dtTbl = DbUtility.GetDataTable(GetAccdbSql(dataFile), new EConnect.Connections.SqlCon(), NewParams(courseId, batchId), CommandType.Text, false);
        if (dtTbl == null || dtTbl.Rows.Count == 0)
        {
            ShowAlert("No Data Found!");
            return;
        }

        Directory.CreateDirectory(fullDirectoryPath);
        DeleteOldAccdbParts(fullDirectoryPath);          // parts are always rebuilt from the database

        int totalRows = dtTbl.Rows.Count;
        int parts = BuildAccdbParts(dataFile, dtTbl, fullDirectoryPath, directoryName);

        File.WriteAllText(Path.Combine(fullDirectoryPath, ManifestFileName), totalRows + "|" + parts);
        Directory.SetLastWriteTime(fullDirectoryPath, DateTime.Now);

        string status = DataFileTitle(dataFile) + " - folder created. Total records: " + totalRows
                      + " split into " + parts + " file(s) (max " + ACCDB_ROWS_PER_FILE + " records per file; one candidate's records are never split across files).";

        ShowZipPanel(directoryName, fullDirectoryPath, parts, status, "");
    }

    private void DeleteOldAccdbParts(string folderPath)
    {
        List<string> oldFiles = new List<string>(Directory.GetFiles(folderPath, "*.accdb"));
        oldFiles.Add(Path.Combine(folderPath, ManifestFileName));

        foreach (string file in oldFiles)
        {
            if (!File.Exists(file)) continue;
            SafeDeleteTempFile(file);
            if (File.Exists(file))
                throw new Exception("Existing files for this batch are currently in use (another download may be running). Please try again in a moment.");
        }
    }

    // Splits the rows into chunks (all rows of one registration number stay together) and writes one .accdb per chunk.
    private int BuildAccdbParts(string dataFile, DataTable dt, string folderPath, string baseName)
    {
        DataView view = new DataView(dt);
        view.Sort = "registration_no";

        List<List<DataRow>> chunks = new List<List<DataRow>>();
        List<DataRow> current = new List<DataRow>();
        string lastReg = null;

        foreach (DataRowView drv in view)
        {
            DataRow row = drv.Row;
            string reg = Convert.ToString(row["registration_no"]);

            if (current.Count >= ACCDB_ROWS_PER_FILE && reg != lastReg)
            {
                chunks.Add(current);
                current = new List<DataRow>();
            }
            current.Add(row);
            lastReg = reg;
        }
        if (current.Count > 0)
            chunks.Add(current);

        string templatePath = Server.MapPath(dataFile == "1"
            ? "~/StandardFileFormat/Standard_OABC_module_detail.accdb"
            : "~/StandardFileFormat/Standard_OABC_personal_detail.accdb");

        try
        {
            for (int i = 0; i < chunks.Count; i++)
            {
                string partPath = Path.Combine(folderPath, baseName + "_part" + (i + 1).ToString("D3") + ".accdb");
                WriteAccdbPart(dataFile, templatePath, partPath, chunks[i]);
            }
        }
        finally
        {
            // release OleDb pooled connections so the .accdb files are not kept locked
            OleDbConnection.ReleaseObjectPool();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        return chunks.Count;
    }

    private void WriteAccdbPart(string dataFile, string templatePath, string partPath, List<DataRow> rows)
    {
        File.Copy(templatePath, partPath, true);
        File.SetAttributes(partPath, FileAttributes.Normal);

        string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + partPath + ";Persist Security Info=False;";

        string insertSql;
        if (dataFile == "1")
        {
            insertSql = " insert into [CERT] (registration_no, level_code, module_code, module_desc, hours, credits, passing_month, " +
                        " passing_year, grade, module_remarks, whether_module_certificate,ApaarId" +
                        "      ) " +
                        " values(@registration_no, @level_code, @module_code,@module_desc ,@hours,@credits, @passing_month, " +
                        "@passing_year, @grade,@module_remarks,@whether_module_certificate,@decryptedApaarID )";
        }
        else
        {
            insertSql = " insert into [CERT] (certificate_no, registration_no, Name, f_name, m_name, g_name, " +
                        " affidavit_srno, affidavit_date, d_o_b, phase_no, phase_generation_date, phase_month, phase_year, level_code, final_grade, " +
                        " overall_percentage, address1, address2, address3, city, State, pin, remarks,ApaarId" +
                        "      ) " +
                        " values(@certificate_no, @registration_no, @Name,@f_name, @m_name,@g_name,@affidavit_srno,@affidavit_date, @d_o_b,@phase_no,@phase_generation_date" +
                        ", @phase_month,@phase_year,@level_code,@final_grade,@overall_percentage,@address1,@address2,@address3,@city,@State,@pin,@remarks,@decryptedApaarID)";
        }

        using (OleDbConnection connection = new OleDbConnection(connect))
        {
            connection.Open();

            using (OleDbCommand clear = new OleDbCommand("delete from [CERT]", connection))
                clear.ExecuteNonQuery();

            // one transaction per part file -> far faster than committing every single row
            using (OleDbTransaction tx = connection.BeginTransaction())
            using (OleDbCommand command = new OleDbCommand(insertSql, connection, tx))
            {
                foreach (DataRow row in rows)
                {
                    command.Parameters.Clear();
                    if (dataFile == "1")
                        AddModuleParameters(command, row);
                    else
                        AddPersonalParameters(command, row);
                    command.ExecuteNonQuery();
                }
                tx.Commit();
            }
        }
    }

    private string DecryptApaar(DataRow row)
    {
        return EncryptDecrypt.DecryptString(Convert.ToString(row["apaarID"]));
    }

    // OleDb parameters are positional: keep the same order as the VALUES(...) list
    private void AddModuleParameters(OleDbCommand command, DataRow row)
    {
        command.Parameters.AddWithValue("@registration_no", row["registration_no"]);
        command.Parameters.AddWithValue("@level_code", row["level_code"]);
        command.Parameters.AddWithValue("@module_code", row["module_code"]);
        command.Parameters.AddWithValue("@module_desc", row["module_desc"]);
        command.Parameters.AddWithValue("@hours", row["hours"]);
        command.Parameters.AddWithValue("@credits", row["credits"]);
        command.Parameters.AddWithValue("@passing_month", row["passing_month"]);
        command.Parameters.AddWithValue("@passing_year", row["passing_year"]);
        command.Parameters.AddWithValue("@grade", row["grade"]);
        command.Parameters.AddWithValue("@module_remarks", row["module_remarks"]);
        command.Parameters.AddWithValue("@whether_module_certificate", row["whether_module_certificate"]);
        command.Parameters.AddWithValue("@decryptedApaarID", DecryptApaar(row));
    }

    private void AddPersonalParameters(OleDbCommand command, DataRow row)
    {
        command.Parameters.AddWithValue("@certificate_no", row["certificate_no"]);
        command.Parameters.AddWithValue("@registration_no", row["registration_no"]);
        command.Parameters.AddWithValue("@Name", row["Name"]);
        command.Parameters.AddWithValue("@f_name", row["f_name"]);
        command.Parameters.AddWithValue("@m_name", row["m_name"]);
        command.Parameters.AddWithValue("@g_name", row["g_name"]);
        command.Parameters.AddWithValue("@affidavit_srno", row["affidavit_srno"]);
        command.Parameters.AddWithValue("@affidavit_date", row["affidavit_date"]);
        command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(row["d_o_b"]));
        command.Parameters.AddWithValue("@phase_no", row["phase_no"]);
        command.Parameters.AddWithValue("@phase_generation_date", Convert.ToDateTime(row["phase_generation_date"]));
        command.Parameters.AddWithValue("@phase_month", row["phase_month"]);
        command.Parameters.AddWithValue("@phase_year", row["phase_year"]);
        command.Parameters.AddWithValue("@level_code", row["level_code"]);
        command.Parameters.AddWithValue("@final_grade", row["final_grade"]);
        command.Parameters.AddWithValue("@overall_percentage", row["overall_percentage"]);
        command.Parameters.AddWithValue("@address1", row["address1"]);
        command.Parameters.AddWithValue("@address2", row["address2"]);
        command.Parameters.AddWithValue("@address3", row["address3"]);
        command.Parameters.AddWithValue("@city", row["city"]);
        command.Parameters.AddWithValue("@State", row["State"]);
        command.Parameters.AddWithValue("@pin", row["pin"]);
        command.Parameters.AddWithValue("@remarks", row["remarks"]);
        command.Parameters.AddWithValue("@decryptedApaarID", DecryptApaar(row));
    }

    private bool ReadManifest(string folderPath, out int totalRows, out int parts)
    {
        totalRows = 0;
        parts = 0;
        try
        {
            string path = Path.Combine(folderPath, ManifestFileName);
            if (!File.Exists(path)) return false;
            string[] bits = File.ReadAllText(path).Split('|');
            return bits.Length == 2 && int.TryParse(bits[0], out totalRows) && int.TryParse(bits[1], out parts);
        }
        catch
        {
            return false;
        }
    }

    // light COUNT query - no data rows are transferred
    private int GetExpectedRowCount(string dataFile, int courseId, int batchId)
    {
        string sql = "select count(*) from (" + GetAccdbSql(dataFile) + ") t";
        DataTable dt = DbUtility.GetDataTable(sql, new EConnect.Connections.SqlCon(), NewParams(courseId, batchId), CommandType.Text, false);
        return (dt != null && dt.Rows.Count > 0) ? Convert.ToInt32(dt.Rows[0][0]) : 0;
    }

    // ------------------------------------------------------------------ Candidate Photo (.jpg files)

    private void PreparePhotoFolder(Int32 courseId, Int32 batchId, string courseCode)
    {
        string directoryName = BuildDirectoryName("3", batchId, courseCode);
        string fullDirectoryPath = Server.MapPath("~/Download/" + directoryName);

        string sqlphotoId = "select distinct uf.Uploaded_File as 'Photo' ,mcr.Registration_No as 'RegistrationNo' from Uploaded_File uf, Regn_I_Card_Candidate_Photos ricp, ModuleCertificateRequest mcr where mcr.Registration_No =ricp.Registration_No and ricp.Photo_uploaded_file_Id =uf.ID and mcr.Batch_ID = @Batch  ";
        DataTable dtTbl = DbUtility.GetDataTable(sqlphotoId, new EConnect.Connections.SqlCon(), NewParams(courseId, batchId), CommandType.Text, false);

        if (dtTbl == null || dtTbl.Rows.Count == 0)
        {
            ShowAlert("No Data Found!");
            return;
        }

        Directory.CreateDirectory(fullDirectoryPath);
        HashSet<string> folderNames = GetPhotoNamesFromFolder(fullDirectoryPath);

        HashSet<string> allRegistrations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> validPhotoNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int newPhotos = 0;
        int existingPhotos = 0;

        foreach (DataRow row in dtTbl.Rows)
        {
            string photoName = Convert.ToString(row["RegistrationNo"]);
            allRegistrations.Add(photoName);

            byte[] photoData = row["Photo"] as byte[];          // DBNull -> null
            if (photoData == null || photoData.Length == 0)
                continue;                                        // NULL / empty photo in DB

            if (!validPhotoNames.Add(photoName))
                continue;                                        // same registration already handled

            if (folderNames.Contains(photoName))
            {
                existingPhotos++;                                // already on disk - leave alone
                continue;
            }

            WritePhotoFile(fullDirectoryPath, photoName, photoData);
            newPhotos++;
        }

        int photosMissingInDb = allRegistrations.Count - validPhotoNames.Count;
        int extraInFolder = folderNames.Count(n => !validPhotoNames.Contains(n));   // in folder but not in DB (not deleted)

        int finalPhotoCount = Directory.GetFiles(fullDirectoryPath, "*.jpg").Length;
        if (finalPhotoCount == 0)
        {
            ShowAlert("No valid photos found for the selected batch.", true);
            return;
        }

        Directory.SetLastWriteTime(fullDirectoryPath, DateTime.Now);

        string status = (newPhotos == 0 && existingPhotos > 0 ? "Folder already up to date. " : "Folder updated. ")
                      + "Total photos: " + finalPhotoCount
                      + " (new: " + newPhotos + ", already present: " + existingPhotos + ")";

        string warningText = "";
        if (photosMissingInDb > 0)
            warningText = "WARNING: " + photosMissingInDb + " photo(s) are MISSING/NULL in database! Only "
                        + validPhotoNames.Count + " valid photos were saved.";
        if (extraInFolder > 0)
            warningText += (warningText.Length > 0 ? "<br/>" : "") + "NOTE: " + extraInFolder
                         + " photo(s) exist in the folder but not in the database for this batch (they are not deleted).";

        ShowZipPanel(directoryName, fullDirectoryPath, finalPhotoCount, status, warningText);
    }

    private int GetExpectedPhotoCount(Int32 batchId)
    {
        string sql = "select count(distinct mcr.Registration_No) from Uploaded_File uf, Regn_I_Card_Candidate_Photos ricp, ModuleCertificateRequest mcr " +
                     "where mcr.Registration_No =ricp.Registration_No and ricp.Photo_uploaded_file_Id =uf.ID and mcr.Batch_ID = @Batch " +
                     "and uf.Uploaded_File is not null and DATALENGTH(uf.Uploaded_File) > 0";

        SqlParameter batchParam = new SqlParameter("@Batch", SqlDbType.Int);
        batchParam.Value = batchId;

        DataTable dt = DbUtility.GetDataTable(sql, new EConnect.Connections.SqlCon(), new SqlParameter[] { batchParam }, CommandType.Text, false);
        return (dt != null && dt.Rows.Count > 0) ? Convert.ToInt32(dt.Rows[0][0]) : 0;
    }

    // Writes to a .part file first and then renames, so a ZIP being built by another user never sees a half-written .jpg
    private void WritePhotoFile(string folderPath, string photoName, byte[] data)
    {
        string finalPath = Path.Combine(folderPath, photoName + ".jpg");
        string partPath = Path.Combine(folderPath, photoName + ".part");

        File.WriteAllBytes(partPath, data);
        try
        {
            File.Move(partPath, finalPath);
        }
        catch (IOException)
        {
            SafeDeleteTempFile(partPath);       // another request created the same file in the meantime
        }
    }

    // File names (without .jpg) already present in the folder
    private HashSet<string> GetPhotoNamesFromFolder(string folderPath)
    {
        HashSet<string> photoNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(folderPath))
            return photoNames;

        foreach (string filePath in Directory.GetFiles(folderPath, "*.jpg"))
        {
            string fileName = Path.GetFileNameWithoutExtension(filePath);
            if (!string.IsNullOrEmpty(fileName) && !string.IsNullOrEmpty(fileName.Trim()))
                photoNames.Add(fileName);
        }

        return photoNames;
    }

    // ------------------------------------------------------------------ Fast Download (re-use existing folder)

    protected void btnFastDownload_Click(object sender, EventArgs e)
    {
        try
        {
            ResetDownloadState();

            string dataFile = ddlDataFile.SelectedValue;
            if (dataFile != "1" && dataFile != "2" && dataFile != "3")
            {
                ShowAlert("Please select Data File.", true);
                return;
            }

            Int32 batchId = Convert.ToInt32(ddlBatchNumber.SelectedValue);
            Int32 courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            string directoryName = BuildDirectoryName(dataFile, batchId, ddlCourseName.SelectedItem.Text);
            string fullDirectoryPath = Server.MapPath("~/Download/" + directoryName);

            if (!Directory.Exists(fullDirectoryPath))
            {
                ShowAlert("Folder not found. Please run 'Download Data' first.", true);
                return;
            }

            string pattern = FilePatternFor(directoryName);
            int folderCount = Directory.GetFiles(fullDirectoryPath, pattern).Length;
            if (folderCount == 0)
            {
                ShowAlert("No files found in the folder. Please run 'Download Data' first.", true);
                return;
            }

            string status;
            if (dataFile == "3")
            {
                // expected count comes from a light COUNT query (no photo binaries are read)
                int expectedCount = GetExpectedPhotoCount(batchId);
                if (folderCount != expectedCount)
                {
                    ShowAlert("Folder has " + folderCount + " photos but " + expectedCount
                            + " are expected for this batch. Please run 'Download Data' first.", true);
                    return;
                }
                status = "Using existing folder (last downloaded on "
                       + Directory.GetLastWriteTime(fullDirectoryPath).ToString("dd-MMM-yyyy HH:mm")
                       + "). Total photos: " + folderCount;
            }
            else
            {
                int manifestRows, manifestParts;
                if (!ReadManifest(fullDirectoryPath, out manifestRows, out manifestParts) || manifestParts != folderCount)
                {
                    ShowAlert("Existing files are incomplete. Please run 'Download Data' first.", true);
                    return;
                }

                int expectedRows = GetExpectedRowCount(dataFile, courseId, batchId);
                if (manifestRows != expectedRows)
                {
                    ShowAlert("Existing files have " + manifestRows + " records but " + expectedRows
                            + " are expected now. Please run 'Download Data' first.", true);
                    return;
                }

                status = DataFileTitle(dataFile) + " - using existing folder (last downloaded on "
                       + Directory.GetLastWriteTime(fullDirectoryPath).ToString("dd-MMM-yyyy HH:mm")
                       + "). Total records: " + manifestRows + " in " + manifestParts + " file(s).";
            }

            ShowZipPanel(directoryName, fullDirectoryPath, folderCount, status, "");
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void btnReset_Click(object sender, EventArgs e)
    {
        try
        {
            ddlCourseName.SelectedValue = "0";
            ddlBatchNumber.Items.Clear();
            ddlBatchNumber.Items.Add(new ListItem("--Select One--", "0"));
            ddlDataFile.SelectedValue = "0";
            ResetDownloadState();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    // ------------------------------------------------------------------ ZIP links + on-demand ZIP creation

    // Calculates files-per-ZIP from the real average file size, saves state and shows the blue panel.
    private void ShowZipPanel(string directoryName, string fullDirectoryPath, int fileCount, string statusText, string warningText)
    {
        string pattern = FilePatternFor(directoryName);
        string itemLabel = ItemLabelFor(directoryName);

        long avgFileSize = CalculateAverageFileSize(fullDirectoryPath, pattern);
        if (avgFileSize <= 0) avgFileSize = 200000;

        int filesPerZip = (int)(MAX_ZIP_SIZE_BYTES / avgFileSize);
        if (filesPerZip < 1) filesPerZip = 1;
        if (filesPerZip > 10000) filesPerZip = 10000;

        int totalZips = (int)Math.Ceiling((double)fileCount / filesPerZip);

        DirectoryName = directoryName;
        TotalFiles = fileCount;
        FilesPerZip = filesPerZip;
        TotalZips = totalZips;

        GenerateZipDownloadLinks(directoryName, fileCount, filesPerZip, totalZips, avgFileSize, itemLabel);

        pnlDownloadOptions.Visible = true;
        lblDownloadStatus.Text = statusText;
        lblZipInfo.Text = string.Format("Total ZIP files: {0} (Each ZIP contains approximately {1} {2}, ~300MB)", totalZips, filesPerZip, itemLabel.ToLower());
        lblDownloadWarning.Text = warningText;
    }

    private string ZipFileName(string directoryName, int zipNumber, int totalZips)
    {
        return string.Format("{0}_Download_{1}_out_of_{2}.zip", directoryName, zipNumber, totalZips);
    }

    private void GenerateZipDownloadLinks(string directoryName, int totalItems, int itemsPerZip, int totalZips, long avgFileSize, string itemLabel)
    {
        var zipList = new List<object>();

        for (int zipNum = 1; zipNum <= totalZips; zipNum++)
        {
            int startItem = (zipNum - 1) * itemsPerZip + 1;
            int endItem = Math.Min(zipNum * itemsPerZip, totalItems);
            int itemsInThisZip = endItem - startItem + 1;
            int sizeMB = Math.Max(1, (int)Math.Ceiling(itemsInThisZip * (double)avgFileSize / (1024 * 1024)));

            zipList.Add(new
            {
                ZipNumber = zipNum,
                FileName = ZipFileName(directoryName, zipNum, totalZips),
                ItemLabel = itemLabel,
                StartItem = startItem,
                EndItem = endItem,
                SizeMB = sizeMB
            });
        }

        rptZipFiles.DataSource = zipList;
        rptZipFiles.DataBind();
    }

    // A ZIP link was clicked: build only that slice of files and stream it to the browser.
    protected void lnkDownloadZip_Click(object sender, EventArgs e)
    {
        try
        {
            LinkButton lnk = (LinkButton)sender;
            int zipNumber;
            if (!int.TryParse(lnk.CommandArgument, out zipNumber) || zipNumber < 1)
            {
                ShowAlert("Invalid ZIP number.", true);
                return;
            }

            if (!IsSafeDirectoryName(DirectoryName) || TotalFiles <= 0 || FilesPerZip <= 0)
            {
                ShowAlert("Invalid state. Please start the download process again.", true);
                return;
            }

            string fullPath = Server.MapPath("~/Download/" + DirectoryName);
            if (!Directory.Exists(fullPath))
            {
                ShowAlert("Folder not found. Please run 'Download Data' again.", true);
                return;
            }

            string[] allFiles = Directory.GetFiles(fullPath, FilePatternFor(DirectoryName));
            Array.Sort(allFiles, StringComparer.OrdinalIgnoreCase);

            if (allFiles.Length == 0)
            {
                ShowAlert("No files found in folder.", true);
                return;
            }

            int startIndex = (zipNumber - 1) * FilesPerZip;
            int endIndex = Math.Min(startIndex + FilesPerZip - 1, allFiles.Length - 1);

            if (startIndex >= allFiles.Length)
            {
                ShowAlert(string.Format("ZIP file {0} is beyond the available files.", zipNumber), true);
                return;
            }

            int totalZips = (int)Math.Ceiling((double)allFiles.Length / FilesPerZip);
            CreateBatchZipFileForSubset(DirectoryName, zipNumber, totalZips, allFiles, startIndex, endIndex);
        }
        catch (Exception ex)
        {
            ShowAlert("Error downloading ZIP file: " + ex.Message, true);
        }
    }

    private void CreateBatchZipFileForSubset(string directoryName, int zipNumber, int totalZips, string[] files, int startIndex, int endIndex)
    {
        string zipFileName = ZipFileName(directoryName, zipNumber, totalZips);

        // unique temp name (GUID) -> no file-locking conflicts when several users download at once
        string tempZipPath = Server.MapPath("~/Download/Temp_" + Guid.NewGuid().ToString("N") + ".zip");

        try
        {
            using (ZipFile zipFile = new ZipFile())
            {
                for (int i = startIndex; i <= endIndex; i++)
                    zipFile.AddFile(files[i], "");

                zipFile.CompressionMethod = CompressionMethod.Deflate;
                zipFile.CompressionLevel = Ionic.Zlib.CompressionLevel.BestSpeed;
                zipFile.Save(tempZipPath);
            }

            long fileSize = new FileInfo(tempZipPath).Length;

            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();
            Response.Buffer = false;
            Response.ContentType = "application/zip";
            Response.AppendHeader("Content-Disposition", "attachment; filename=\"" + zipFileName + "\"");
            Response.AppendHeader("Content-Length", fileSize.ToString());
            Response.AppendHeader("Accept-Ranges", "bytes");

            const int bufferSize = 65536;   // stream in 64 KB chunks
            byte[] buffer = new byte[bufferSize];

            using (FileStream fileStream = new FileStream(tempZipPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                int bytesRead;
                while ((bytesRead = fileStream.Read(buffer, 0, bufferSize)) > 0 && Response.IsClientConnected)
                {
                    Response.OutputStream.Write(buffer, 0, bytesRead);
                    Response.Flush();
                }
            }

            Response.SuppressContent = true;    // do not append the rendered page to the ZIP
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            throw new Exception("Error creating ZIP file: " + ex.Message, ex);
        }
        finally
        {
            SafeDeleteTempFile(tempZipPath);
        }
    }

    // Samples up to 100 files to estimate the average size (used to size the ZIPs)
    private long CalculateAverageFileSize(string folderPath, string pattern)
    {
        try
        {
            string[] files = Directory.GetFiles(folderPath, pattern);
            if (files.Length == 0)
                return 200000;

            long totalSize = 0;
            int sampledFiles = 0;
            int maxSample = Math.Min(files.Length, 100);

            int step = files.Length / maxSample;
            if (step == 0) step = 1;

            for (int i = 0; i < files.Length; i += step)
            {
                totalSize += new FileInfo(files[i]).Length;
                sampledFiles++;
                if (sampledFiles >= maxSample) break;
            }

            return totalSize / sampledFiles;
        }
        catch
        {
            return 200000;
        }
    }

    // Deletes a file with retries (handles short-lived file locks)
    private void SafeDeleteTempFile(string filePath, int maxRetries = 3, int delayMs = 100)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return;

        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                File.Delete(filePath);
                return;
            }
            catch (IOException)
            {
                if (i < maxRetries - 1)
                    System.Threading.Thread.Sleep(delayMs);
            }
            catch
            {
                return;
            }
        }
    }
}