// COMPARISON WITH THE ORIGINAL FILE
// Lines removed: none. Original code lines changed: none.
// Added (comments marked [NEW]):
//   1. using System.Security.Cryptography
//   2. The "Duplicate image check" region above btnView_Click
//   3. The call to CheckDuplicateImages inside btnView_Click
// Blank lines, braces and already commented-out code have no extra comment.

using System;  // Basic .NET types
using System.Collections.Generic;  // List<T>
using System.Linq;  // LINQ queries
using System.Web.UI.WebControls;  // Web controls such as ListItem
using EConnect;  // Project library
using EConnect.URM;  // User / rights classes
using EConnect.DAL;  // Data access (EConnectContext)
using EConnect.NIELIT;  // NIELIT classes
using System.IO;  // File operations
using Ionic.Zip;  // Zip library (not used on this page)
using System.Data.Objects;  // Entity Framework types
using System.Text;  // StringBuilder
using System.Web.UI;  // Web page types
using System.Data;  // DataTable, DataRow
using System.Data.OleDb;  // Writes to the Access file
using EConnect.Utils.Data;  // DbUtility helper
using System.Data.SqlClient;  // SqlParameter
using System.Configuration;  // Configuration settings
using System.Security.Cryptography;  // [NEW] MD5 hashing


public partial class DownloadDataForCertificate : BasePage  // Code-behind class of the page
{
    UserType loginUserType;  // Type of logged-in user
    Int64 entityID = 0;  // Entity of logged-in user
    Int32 courseTypeCertificateExam = Convert.ToInt32(enmCourseType.CertificationExam);  // Course type id for certification exams
    Int32 currentRoleId = 0;  // Role of logged-in user
    Int32 loginUserNo = 0;  // User number

    protected void Page_Load(object sender, EventArgs e)  // Runs on every page request
    {
        Lblerror.Text = "";  // Clear old error
        Lblerror.Visible = false;  // Hide error label
        lblNoRecord.Text = "";  // Clear message
        lblNoRecord.Visible = false;  // Hide message

        try  // Start of protected block
        {
            //if (IsSessionAlive() == false)
            //    Response.Redirect("../Index.aspx");
            //currentRoleId = Convert.ToInt32(Session["RoleID"]);
            //loginUserNo = Convert.ToInt32(Session["UserID"]);
            //if (!UserManager.HasRight(currentRoleId, enmRight.View))
            //{
            //    Response.Write("Sorry! You don't have rights  to view this page");
            //    Response.End();
            //}
            //loginUserType = (UserType)Session["UserType"];
            //entityID = Convert.ToInt64(Session["EntityID"]);
            //if (loginUserType == UserType.RegionalCenter || loginUserType == UserType.HeadOffice || loginUserType == UserType.Admin || loginUserType == UserType.ExternalAdmin)
            //{
                if (!IsPostBack)  // Only on first load
                {
                    BindCourseCategory();  // Fill category dropdown
                    ddlCourseCategry.SelectedValue = "6";  // Fix category to 6
                    BindDataDownloadedSequence();  // Fill sequence dropdown
                    //  BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Photographs For Certificate", "Admin/DownloadImagesForCertificate.aspx", ""));

                    lblNoRecord.Text = "";  // Clear message
                    lblNoRecord.Visible = false;  // Hide message
                }
            //}
            //else
            //{
            //    //  BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Photographs For Certificate", "#", ""));
            //    //  BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Photographs For Certificate", "Admin/DownloadImagesForCertificate.aspx", ""));
            //    btnView.Visible = false;
            //    btnReset.Visible = false;
            //    Lblerror.Text = "You can not download candidate photographs.";
            //    Lblerror.Visible = true;
            //}
            // BreadCrumb1.Render();
        }
        catch (Exception ex)  // Handle any error
        {
            Lblerror.Text = ex.Message;  // Put error text in the label
            Lblerror.Visible = true;  // Show the label
        }
    }
    protected void BindCourseCategory()  // Loads the course category
    {
        try  // Start of protected block
        {
            using (var context = new EConnectContext())  // Open database context
            {
                ListItem lst = new ListItem("--Select One--", "0");  // Default dropdown entry
                var CourseList = from p in context.CourseCategories  // Query course categories
                                 where p.ID == 6  // Filter
                                 orderby (p.Name)  // Sort order
                                 select new { ValueField = p.ID, TextField = p.Name };  // Value and text for the dropdown
                CourseList = CourseList.Distinct();  // Remove duplicates
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseCategry, CourseList, lst);  // Bind results to the dropdown
                //ddlCourseCategry.SelectedValue = "6";
            }
        }
        catch (Exception ex)  // Handle any error
        {
            throw ex;  // Pass the error to the caller (this resets the stack trace)
        }

    }
    protected void ddlCourseCategry_SelectedIndexChanged(object sender, EventArgs e)  // Category change event (body is fully commented out)
    {
        try  // Start of protected block
        {
            //BreadCrumb1.Render();
            //lblNoRecord.Text = "";
            //int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            //using (var context = new EConnectContext())
            //{
            //    ListItem lst = new ListItem("--Select One--", "0");
            //    if (courseCatId > 0)
            //    {

            //        var DataDownloadedSequence = from p in context.NSQFCertPhasePrintDetails
            //                                     join c in context.CourseMappingWithNSQFCoursecodes on p.course_code equals c.NSQFCourseCode
            //                                     join k in context.Courses on c.CourseID equals k.ID
            //                                     where k.CourseCategoryID == courseCatId && p.data_downloaded_sequence != null
            //                                     orderby (p.data_downloaded_sequence)
            //                                     select new { ValueField = p.data_downloaded_sequence, TextField = p.data_downloaded_sequence };

            //        DataDownloadedSequence= DataDownloadedSequence.Distinct().Take(20);
            //        DataDownloadedSequence = DataDownloadedSequence.Distinct().OrderByDescending(a=>a.TextField);
            //        EConnect.Utils.Common.ControlUtility.BindListObject(ddlDataDownloadedSequence, DataDownloadedSequence, lst);
            //    }
            //    else
            //    {
            //        ddlDataDownloadedSequence.Items.Clear();
            //        ddlDataDownloadedSequence.Items.Insert(0, lst);
            //    }
            //    ddlDataDownloadedSequence.SelectedValue = "0";
            //    ddlDataDownloadedSequence_SelectedIndexChanged(ddlDataDownloadedSequence, EventArgs.Empty);
            //};

        }
        catch (Exception ex)  // Handle any error
        {
            ShowAlert(ex.Message, true);  // Show error popup
        }
    }
    protected void ddlDataDownloadedSequence_SelectedIndexChanged(object sender, EventArgs e)  // Sequence changed: reload courses
    {
        try  // Start of protected block
        {
            BreadCrumb1.Render();  // Redraw breadcrumb
            lblNoRecord.Text = "";  // Clear message
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);  // Selected category id
            int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);  // Selected sequence number
            using (var context = new EConnectContext())  // Open database context
            {
                ListItem lst = new ListItem("-- All --", "0");  // Default dropdown entry
                if (courseCatId > 0 && DataDownloadSequenceId > 0)  // Only when a valid selection exists
                {
                    var courses = from p in context.NSQFCertPhasePrintDetails  // Query courses in this sequence
                                  join c in context.CourseMappingWithNSQFCoursecodes on p.course_code equals c.NSQFCourseCode  // Join course mapping / course
                                  join k in context.Courses on c.CourseID equals k.ID  // Join course / mapping
                                  where k.CourseCategoryID == courseCatId && p.data_downloaded_sequence != null  // Filter
                                  && p.data_downloaded_sequence == DataDownloadSequenceId  // Extra filter: selected sequence
                                  select new { ValueField = c.CourseID, TextField = k.Name + " (" + c.NSQFCourseCode + ")" };  // Value and text for the dropdown
                    courses = courses.Distinct();  // Remove duplicates
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseName, courses, lst);  // Bind results to the dropdown
                }
                else  // Otherwise
                {
                    ddlCourseName.Items.Clear();  // Empty course list
                    ddlCourseName.Items.Insert(0, lst);  // Add default entry
                }
                ddlCourseName.SelectedValue = "0";  // Select default
                ddlCourseName_SelectedIndexChanged(ddlCourseName, EventArgs.Empty);  // Reload phases
            };
        }
        catch (Exception ex)  // Handle any error
        {
            ShowAlert(ex.Message, true);  // Show error popup
        }
    }
    protected void ddlCourseName_SelectedIndexChanged(object sender, EventArgs e)  // Course changed: reload phases
    {
        try  // Start of protected block
        {
            BreadCrumb1.Render();  // Redraw breadcrumb
            ddlPhaseNumber.Items.Clear();  // Empty phase list
            lblNoRecord.Text = "";  // Clear message
            Int32 cid = Convert.ToInt32(ddlCourseName.SelectedValue);  // Selected course id
            int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);  // Selected sequence number
            ListItem lst = new ListItem("-- All --", "0");  // Default dropdown entry
            using (EConnectContext context = new EConnectContext())  // Open database context
            {
                if (cid != null)  // Always true, an int cannot be null
                {
                    var PhaseNumberList = from p in context.NSQFCertPhasePrintDetails  // Query phases of this course
                                          join k in context.CourseMappingWithNSQFCoursecodes on p.course_code equals k.NSQFCourseCode  // Join course / mapping
                                          where k.CourseID == cid && p.data_downloaded_sequence != null  // Filter
                                          && p.data_downloaded_sequence == DataDownloadSequenceId  // Extra filter: selected sequence
                                          select new { ValueField = p.phase, TextField = p.phase };  // Value and text for the dropdown
                    PhaseNumberList = PhaseNumberList.Distinct();  // Remove duplicates
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlPhaseNumber, PhaseNumberList, lst);  // Bind results to the dropdown
                }
                else  // Otherwise
                {
                    ddlPhaseNumber.Items.Clear();  // Empty phase list
                    ddlPhaseNumber.Items.Insert(0, lst);  // Add default entry
                }
                ddlPhaseNumber.SelectedValue = "0";  // Select default
            };
        }
        catch (Exception ex)  // Handle any error
        {
            ShowAlert(ex.Message, true);  // Show error popup
        }
    }
    protected void BindDataDownloadedSequence()  // Loads sequence numbers
    {
        try  // Start of protected block
        {
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);  // Selected category id
            BreadCrumb1.Render();  // Redraw breadcrumb
            lblNoRecord.Text = "";  // Clear message
            using (var context = new EConnectContext())  // Open database context
            {
                ListItem lst = new ListItem("--Select One--", "0");  // Default dropdown entry
                if (courseCatId > 0)  // Only when a valid selection exists
                {

                    var DataDownloadedSequence = from p in context.NSQFCertPhasePrintDetails  // Query download sequences
                                                 where p.phase > 10 && p.data_downloaded_sequence != null  // Filter
                                                 orderby p.phase, p.course_code, p.registration_no  // Sort order
                                                 select new { ValueField = p.data_downloaded_sequence, TextField = p.data_downloaded_sequence };  // Value and text for the dropdown

                    // DataDownloadedSequence = DataDownloadedSequence.Distinct().Take(20);
                    DataDownloadedSequence = DataDownloadedSequence.Distinct().OrderByDescending(a => a.TextField);  // Unique values, newest first
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlDataDownloadedSequence, DataDownloadedSequence, lst);  // Bind results to the dropdown
                }
                else  // Otherwise
                {
                    ddlDataDownloadedSequence.Items.Clear();  // Empty sequence list
                    ddlDataDownloadedSequence.Items.Insert(0, lst);  // Add default entry
                }
                ddlDataDownloadedSequence.SelectedValue = "0";  // Select default
                ddlDataDownloadedSequence_SelectedIndexChanged(ddlDataDownloadedSequence, EventArgs.Empty);  // Reload courses
            };
        }
        catch (Exception ex)  // Handle any error
        {
            throw ex;  // Pass the error to the caller (this resets the stack trace)
        }
    }
    protected void btnReset_Click(object sender, EventArgs e)  // Reset button: set dropdowns back to default
    {
        try  // Start of protected block
        {
            BreadCrumb1.Render();  // Redraw breadcrumb
            ddlCourseCategry.SelectedValue = "0";  // Reset category
            ddlDataDownloadedSequence.SelectedValue = "0";  // Select default
            ddlCourseName.SelectedValue = "0";  // Select default
            ddlPhaseNumber.SelectedValue = "0";  // Select default

        }
        catch (Exception ex)  // Handle any error
        {
            ShowAlert(ex.Message, true);  // Show error popup
        }
    }

    #region Duplicate image check  // [NEW] Start of the new duplicate check code

    private const int CandidateBatchSize = 200;  // [NEW] Images are read 200 candidates at a time
    private const int MinimumImageBytes = 100;  // [NEW] Anything smaller is not a real image

    // Returns true when the download may continue. Any error is thrown,
    // so the download never continues without a completed check.
    private bool CheckDuplicateImages(int downloadSequence, int courseId, int phaseNo, int certificateType)  // [NEW] True = continue download, False = duplicates found
    {
        SqlParameter[] parameters = new SqlParameter[3];  // [NEW] Three stored procedure parameters
        parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // [NEW] Parameter: download sequence
        parameters[0].Value = downloadSequence;  // [NEW] Pass the sequence
        parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);  // [NEW] Parameter: course id
        parameters[1].Value = courseId == 0 ? (object)DBNull.Value : courseId;  // [NEW] Course, or NULL for all
        parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);  // [NEW] Parameter: phase number
        parameters[2].Value = phaseNo == 0 ? (object)DBNull.Value : phaseNo;  // [NEW] Phase, or NULL for all

        string procedure = certificateType == 1 ? "NSQFCertificateDataNCVET" : "NSQFCertificateDataNonNCVET";  // [NEW] Same procedure the export uses
        DataTable candidates = DbUtility.GetDataTable(procedure, new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);  // [NEW] Candidates that are about to be downloaded

        // Nothing to export, so nothing to check.
        if (candidates.Rows.Count == 0)  // [NEW] No candidates
            return true;  // [NEW] Allow download

        DataTable hashes = BuildImageHashTable(candidates);  // [NEW] Calculate hashes of their images

        SqlParameter hashParameter = new SqlParameter("@Images", SqlDbType.Structured);  // [NEW] Send all hashes to SQL in one table
        hashParameter.TypeName = "dbo.CertImageHashList";  // [NEW] SQL table type name
        hashParameter.Value = hashes;  // [NEW] Attach the hashes
        SqlParameter sequenceParameter = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // [NEW] Sequence number, for the log
        sequenceParameter.Value = downloadSequence;  // [NEW] Set it

        DataTable result = DbUtility.GetDataTable("usp_Cert_CheckImageHash", new EConnect.Connections.SqlCon(),  // [NEW] SQL compares and registers the hashes
            new SqlParameter[] { hashParameter, sequenceParameter }, CommandType.StoredProcedure, false);  // [NEW] Parameters and call type

        // The procedure always returns at least one row.
        if (result.Rows.Count == 0)  // [NEW] No answer means the check did not run
            throw new ApplicationException("Duplicate image check returned no result. Download stopped.");  // [NEW] Stop the download

        if (result.Rows[0]["Status"].ToString() == "OK")  // [NEW] No duplicates
            return true;  // [NEW] Allow download

        ShowDuplicates(result);  // [NEW] List the duplicates on screen
        return false;  // [NEW] Block download
    }

    private DataTable BuildImageHashTable(DataTable candidates)  // [NEW] Reads each image and calculates its MD5
    {
        // Column order must match dbo.CertImageHashList.
        DataTable hashes = new DataTable();  // [NEW] Result table
        hashes.Columns.Add("ExamID", typeof(long));  // [NEW] Column of the SQL table type
        hashes.Columns.Add("CandidateKey", typeof(string));  // [NEW] Column of the SQL table type
        hashes.Columns.Add("RegistrationNo", typeof(string));  // [NEW] Column of the SQL table type
        hashes.Columns.Add("ImageType", typeof(string));  // [NEW] Column of the SQL table type
        hashes.Columns.Add("ImageHash", typeof(byte[]));  // [NEW] Column of the SQL table type

        List<string> notFound = new List<string>();  // [NEW] Candidates missing from the application table

        using (MD5 md5 = MD5.Create())  // [NEW] Create the MD5 calculator
        {
            for (int start = 0; start < candidates.Rows.Count; start += CandidateBatchSize)  // [NEW] Process in batches
            {
                // Column order must match dbo.CertCandidateList.
                DataTable list = new DataTable();  // [NEW] Candidate list for one batch
                list.Columns.Add("RegistrationNo", typeof(string));  // [NEW] Column of the SQL table type
                list.Columns.Add("ApplicationNo", typeof(string));  // [NEW] Column of the SQL table type
                list.Columns.Add("RollNumber", typeof(string));  // [NEW] Column of the SQL table type
                foreach (DataRow candidate in candidates.Rows.Cast<DataRow>().Skip(start).Take(CandidateBatchSize))  // [NEW] Each candidate in this batch
                    list.Rows.Add(candidate["registration_no"].ToString().Trim(),  // [NEW] Add registration number
                        candidate["application_no"].ToString().Trim(),  // [NEW] Application number
                        candidate["rollno"].ToString().Trim());  // [NEW] Roll number

                SqlParameter listParameter = new SqlParameter("@Candidates", SqlDbType.Structured);  // [NEW] Table parameter
                listParameter.TypeName = "dbo.CertCandidateList";  // [NEW] SQL table type name
                listParameter.Value = list;  // [NEW] Attach the list

                DataTable images = DbUtility.GetDataTable("usp_Cert_GetCandidateImages", new EConnect.Connections.SqlCon(),  // [NEW] Get Exam_ID and images from SQL
                    new SqlParameter[] { listParameter }, CommandType.StoredProcedure, false);  // [NEW] Parameters and call type

                // The procedure returns rows for every candidate, matched or not.
                if (images.Rows.Count == 0)  // [NEW] Nothing came back
                    throw new ApplicationException("Candidate images could not be read. Download stopped.");  // [NEW] Stop the download

                foreach (DataRow row in images.Rows)  // [NEW] Each image row
                {
                    if (row["ExamID"] == DBNull.Value)  // [NEW] Candidate was not matched
                    {
                        notFound.Add(row["RegistrationNo"].ToString());  // [NEW] Remember the candidate
                        continue;  // [NEW] Skip to the next row
                    }

                    byte[] content = ReadImage(row);  // [NEW] Get image bytes
                    if (content == null)  // [NEW] No image of this type
                        continue;  // [NEW] Skip to the next row

                    hashes.Rows.Add(Convert.ToInt64(row["ExamID"]), row["CandidateKey"].ToString(),  // [NEW] Store exam, candidate and type
                        row["RegistrationNo"].ToString(), row["ImageType"].ToString(), md5.ComputeHash(content));  // [NEW] with the MD5 hash
                }
            }
        }

        List<string> missing = notFound.Distinct().ToList();  // [NEW] Unique missing candidates
        if (missing.Count > 0)  // [NEW] Any missing?
            throw new ApplicationException(string.Format(  // [NEW] Stop with a message
                "{0} candidate(s) not found in Certificate_Exam_Application, for example registration {1}. Download stopped.",  // [NEW] Message text
                missing.Count, string.Join(", ", missing.Take(5).ToArray())));  // [NEW] Count and first five examples

        if (hashes.Rows.Count == 0)  // [NEW] Nothing to compare
            throw new ApplicationException("No candidate images found for duplicate check. Download stopped.");  // [NEW] Stop the download

        return hashes;  // [NEW] Return all hashes
    }

    // Uses ImageData (stored in database) if present, otherwise FilePath (stored on disk).
    // Returns null when the candidate has no image of this type.
    private byte[] ReadImage(DataRow row)  // [NEW] Gets image bytes from database or disk
    {
        if (row["ImageData"] != DBNull.Value)  // [NEW] Image stored in database?
        {
            byte[] data = (byte[])row["ImageData"];  // [NEW] Read the bytes
            // A few bytes (such as 0x0123) is a placeholder, not an image.
            // Hashing it would report every such candidate as a duplicate.
            if (data.Length > 0 && data.Length < MinimumImageBytes)  // [NEW] Placeholder such as 0x0123
                throw new ApplicationException(string.Format("Invalid {1} for registration {0} ({2} bytes only). Download stopped.",  // [NEW] Stop with a message
                    row["RegistrationNo"], row["ImageType"], data.Length));  // [NEW] Message values
            if (data.Length > 0)  // [NEW] Real data
                return data;  // [NEW] Use it
        }

        string path = row["FilePath"] == DBNull.Value ? "" : row["FilePath"].ToString().Trim();  // [NEW] File path, if any
        if (path.Length == 0)  // [NEW] No image
            return null;  // [NEW] Nothing to hash

        bool isFullPath = path.StartsWith(@"\\") || (path.Length > 2 && path[1] == ':');  // [NEW] Network or drive path?
        if (!isFullPath)  // [NEW] Website-relative path
            path = Server.MapPath(path.StartsWith("~") ? path : "~/" + path.TrimStart('/', '\\'));  // [NEW] Convert to a disk path

        if (!File.Exists(path))  // [NEW] File missing
            throw new FileNotFoundException(string.Format("Image file missing for registration {0} ({1}). Download stopped.",  // [NEW] Stop the download
                row["RegistrationNo"], row["ImageType"]));  // [NEW] Message values

        byte[] content = File.ReadAllBytes(path);  // [NEW] Read the file
        if (content.Length == 0)  // [NEW] Empty file
            throw new ApplicationException(string.Format("Empty image file for registration {0} ({1}). Download stopped.",  // [NEW] Stop the download
                row["RegistrationNo"], row["ImageType"]));  // [NEW] Message values

        return content;  // [NEW] Return bytes
    }

    private void ShowDuplicates(DataTable duplicates)  // [NEW] Writes duplicate matches to the error label
    {
        const int maxShown = 20;  // [NEW] Show at most 20
        StringBuilder message = new StringBuilder();  // [NEW] Builds the message
        message.AppendFormat("Download stopped. {0} duplicate image match(es) found:<br/>", duplicates.Rows.Count);  // [NEW] Heading with the count

        foreach (DataRow row in duplicates.Rows.Cast<DataRow>().Take(maxShown))  // [NEW] Each match shown
        {
            message.AppendFormat("Exam ID {0}: {1} of {2} is same as {3} of {4}<br/>",  // [NEW] One line per match
                row["ExamID"],  // [NEW] Exam id
                Server.HtmlEncode(row["ImageType"].ToString()),  // [NEW] Encoded value for safe display
                Server.HtmlEncode(row["RegistrationNo"].ToString()),  // [NEW] Encoded value for safe display
                Server.HtmlEncode(row["MatchedImageType"].ToString()),  // [NEW] Encoded value for safe display
                Server.HtmlEncode(row["MatchedRegistrationNo"].ToString()));  // [NEW] Encoded value for safe display
        }

        if (duplicates.Rows.Count > maxShown)  // [NEW] More than shown
            message.Append("Full list is in table CertImageDuplicateLog.");  // [NEW] Point to the log table

        Lblerror.Text = message.ToString();  // [NEW] Show the message
        Lblerror.Visible = true;  // [NEW] Show the label
    }

    #endregion  // [NEW] End of the new code

    protected void btnView_Click(object sender, EventArgs e)  // Download Data button: builds and sends the Access file
    {

        OleDbConnection connection = new OleDbConnection();  // Connection to the Access file
        OleDbCommand command = new OleDbCommand();  // Command for the Access file
        string mdbFilePath = "";  // Server path of the output file
        String filename = "";  // Output file name

        try  // Start of protected block
        {
            using (EConnectContext context = new EConnectContext())  // Open database context
            {

                int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);//6  // Selected category id
                int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);  // Selected sequence number
                Int32 courseID = Convert.ToInt32(ddlCourseName.SelectedValue);  // Selected course (0 = all)
                int PhaseNumber = Convert.ToInt32(ddlPhaseNumber.SelectedValue);  // Selected phase (0 = all)
                int CertificateType = Convert.ToInt32(ddlCertType.SelectedValue);  // 1 = NCVET, 2 or 0 = Non NCVET
                //--Course currentCourse = context.Courses.Find(courseID);

                // Duplicate Photo / Signature / Thumb check (MD5, per Exam ID).
                // Runs before the .mdb is created; any duplicate stops the whole download.
                if (DataDownloadSequenceId != 0 && !(courseID == 0 && PhaseNumber != 0))  // [NEW] Only for combinations that export data
                {
                    if (!CheckDuplicateImages(DataDownloadSequenceId, courseID, PhaseNumber, CertificateType))  // [NEW] Run the check before creating the file
                        return;  // [NEW] Duplicates: stop, no file is made
                }

                String SqlStrSub = "";  // Affidavit date helper text

                if (CertificateType == 0 || CertificateType == 2)  // Non NCVET file setup
                {

                    filename = "Phase_Detail" + "_" + DataDownloadSequenceId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".accdb";  // Build file name with sequence and time

                    mdbFilePath = Server.MapPath("~/Download/" + filename);  // Full path in the Download folder
                    if (System.IO.File.Exists(mdbFilePath))  // If a file with this name exists
                        System.IO.File.Delete(mdbFilePath);  // delete it

                    //System.IO.File.Copy(Server.MapPath("~/Download/nsqf_Certificate_file_format.accdb"), mdbFilePath);
                    System.IO.File.Copy(Server.MapPath("~/Download/nsqf_Certificate_file_format.mdb"), mdbFilePath);  // Copy the empty template database

                    //string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
                    string connect = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";  // Access connection text (Jet needs a 32-bit app pool)
                    connection.ConnectionString = connect;  // Set connection text
                    connection.Open();  // Open the Access file
                    // command = new OleDbCommand("delete from  [MS Access;Database=" + mdbFilePath + "].[CERT]", connection);
                    command = new OleDbCommand("delete from  [CERT]", connection);  // Clear template rows from CERT
                    command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath);  // Extra parameter, not used by the delete
                }

                if (CertificateType == 1)  // NCVET file setup
                {

                    //filename = "Certificate_Detail" + "_" + DataDownloadSequenceId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".accdb";

                    filename = "Certificate_Detail" + "_" + DataDownloadSequenceId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".mdb";  // Build file name with sequence and time

                    mdbFilePath = Server.MapPath("~/Download/" + filename);  // Full path in the Download folder
                    if (System.IO.File.Exists(mdbFilePath))  // If a file with this name exists
                        System.IO.File.Delete(mdbFilePath);  // delete it

                    //System.IO.File.Copy(Server.MapPath("~/Download/Certificate_Detail_NCVET.accdb"), mdbFilePath);
                    System.IO.File.Copy(Server.MapPath("~/Download/Certificate_Detail_NCVET.mdb"), mdbFilePath);  // Copy the empty template database

                   // string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
                    string connect = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";  // Access connection text (Jet needs a 32-bit app pool)
                    connection.ConnectionString = connect;  // Set connection text
                    connection.Open();  // Open the Access file
                    command = new OleDbCommand("delete from [CERT]", connection);  // Clear template rows from CERT
                    command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath);  // Extra parameter, not used by the delete
                }

                command.ExecuteNonQuery();  // Run the SQL on the Access file
                command.Dispose();  // Release the command
                
                String sqlStr = "";  // SQL text for inserts
                String sql = "";  // Not used



                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber != 0 && (CertificateType == 2 || CertificateType == 0))  // Case: one course, one phase, Non NCVET
                {
                    DataTable dtTb2 = new DataTable();  // Holds rows from the database

                    // Old SQL kept for reference. It is commented out and does not run.
                    /*     sql = " select application_no, registration_no, rollno,p.name,f_name,m_name,G_NAME g_name,dob d_o_b,inst_name, [grade_code] grade," +
                                 " case exam_month when 1 then 'JANUARY'when 2 then 'FEBRUARY'when 3 then 'MARCH'when 4 then 'APRIL'when 5 then 'MAY'when 6 then 'JUNE'when 7 then 'JULY'when 8 then 'AUGUST'when 9 then 'SEPTEMBER'when 10 then 'OCTOBER'when 11 then 'NOVEMBER'when 12 then 'DECEMBER' end as exam_month ," +
                                 "  exam_year,exam_type,[course_code] coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre," +
                                 " affidavit_srno,affidavit_date,pan_no,tp_name,'' as sponsor,address1,address2,address3,address_city,address_state,address_pin," +
                                 " '' as course_start_on ,course_end_on  from NSQF_Cert_Phase_Print_Detail p,  CourseMappingWithNSQFCoursecode c, Course k where p.phase > 10 and " +
                                 " p.course_code = c.NSQFCourseCode and c.CourseID = k.ID and  p.data_downloaded_SEQUENCE = '" + DataDownloadSequenceId + "' and c.CourseID = '" + courseID + "'and p.phase ='" + PhaseNumber + "'" +
                                 " and (select top 1 d.credits from NIELIT.dbo.CourseLevelDuration d where Course_ID =c.CourseID   " +
                                 " and (( SELECT top 1  MAX(Commencement_From_Date) FROM Registration_detail  ) between Effective_From_Date and " +
                                 " isnull(Effective_To_Date,CURRENT_TIMESTAMP))) is null and Credits  is  null  ";*/

                    SqlParameter[] parameters = new SqlParameter[3];  // Three stored procedure parameters

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // Parameter: download sequence
                    if (DataDownloadSequenceId != null)  // Always true for an int
                    {
                        parameters[0].Value = DataDownloadSequenceId;  // Pass the sequence
                    }
                    else  // Otherwise
                    {
                        parameters[0].Value = DBNull.Value;  // Pass NULL
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);  // Parameter: course id
                    if (courseID != null)  // Always true for an int
                    {
                        parameters[1].Value = courseID;  // Pass the course
                    }
                    else  // Otherwise
                    {
                        parameters[1].Value = DBNull.Value;  // NULL means all courses
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);  // Parameter: phase number
                    if (PhaseNumber != null)  // Always true for an int
                    {
                        parameters[2].Value = PhaseNumber;  // Pass the phase
                    }
                    else  // Otherwise
                    {
                        parameters[2].Value = DBNull.Value;  // NULL means all phases
                    }

                    dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);  // Get Non NCVET data
                    if (dtTb2.Rows.Count > 0)  // If rows were returned
                    {
                        for (int i = 0; i < dtTb2.Rows.Count; i++)  // Loop over each candidate
                        {

                            if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)  // If rows were returned
                            {
                                SqlStrSub = "NULL,'";  // Set helper text (never equals exactly "NULL")
                            }
                            else  // Otherwise
                            {
                                SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";  // Set helper text (never equals exactly "NULL")
                            }

                            string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString();  // Encrypted APAAR ID from database
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);  // Decrypt it
                            // Old SQL kept for reference. It is commented out and does not run.
                            /*  sqlStr = " insert into [MS Access;Database=" + mdbFilePath + "].[CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on";
                              sqlStr += "      ) " +
                                              " values('" + dtTb2.Rows[i]["application_no"] + "', '" + dtTb2.Rows[i]["registration_no"] + "', '" + dtTb2.Rows[i]["rollno"] + "','" + dtTb2.Rows[i]["name"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''") + "',#" +
                                              dtTb2.Rows[i]["d_o_b"].ToString() + "#, '" + dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''") + "', '" + dtTb2.Rows[i]["grade"] + "','" + dtTb2.Rows[i]["exam_month"].ToString() + "', '" + dtTb2.Rows[i]["exam_year"].ToString() + "', '" + dtTb2.Rows[i]["exam_type"].ToString() + "', '" + dtTb2.Rows[i]["coursename"].ToString() + "','" + dtTb2.Rows[i]["Aadhaar"].ToString() + "','" +
                                              dtTb2.Rows[i]["Aadhaar_Enrl"].ToString() + "','" + dtTb2.Rows[i]["grade_legends_desc"].ToString() + "','" + dtTb2.Rows[i]["Remarks"].ToString() + "','" + dtTb2.Rows[i]["regional_centre"].ToString() + "','" + dtTb2.Rows[i]["affidavit_srno"].ToString() + "'," + SqlStrSub + dtTb2.Rows[i]["pan_no"].ToString() + "','" + dtTb2.Rows[i]["tp_name"].ToString() +
                                              "','" + dtTb2.Rows[i]["sponsor"].ToString() + "','" + dtTb2.Rows[i]["address1"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address2"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address3"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address_state"] + "','" + dtTb2.Rows[i]["address_pin"] + "',#" +
                                              dtTb2.Rows[i]["course_end_on"].ToString() + "#    ";
                              sqlStr += ")";*/

                            sqlStr = " insert into CERT (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";  // Start of the INSERT statement
                            sqlStr += "      ) " +  // INSERT statement continues
                                            " values(@application_no, @registration_no, @rollno,@name,@f_name,@m_name,@g_name,@d_o_b, @inst_name,@grade,@exam_month,@exam_year,@exam_type,@coursename,@Aadhaar," +  // INSERT statement text continues
                                            " @Aadhaar_Enrl,@grade_legends_desc,@Remarks,@regional_centre,@affidavit_srno,@affidavit_date,@pan_no,@tp_name,@sponsor,@address1,@address2,@address3" + ",@address_city,@address_state,@address_pin,@course_end_on, @decryptedApaarID  ";  // INSERT statement text continues
                            sqlStr += ")";  // Close the statement
                            command = new OleDbCommand(sqlStr, connection);  // Create the insert command

                            command.Parameters.Clear();  // Clear parameters
                            // command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath1);
                            command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);  // Value for @application_no
                            command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);  // Value for @registration_no
                            command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);  // Value for @rollno
                            command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));  // Value for @name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));  // Value for @f_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));  // Value for @m_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));  // Value for @g_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"].ToString()));  // Value for @d_o_b
                            command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));  // Value for @inst_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);  // Value for @grade
                            command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"].ToString());  // Value for @exam_month
                            command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"].ToString());  // Value for @exam_year
                            command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"].ToString());  // Value for @exam_type
                            command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"].ToString());  // Value for @coursename
                            command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"].ToString());  // Value for @Aadhaar
                            command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"].ToString());  // Value for @Aadhaar_Enrl
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"].ToString());  // Value for @grade_legends_desc
                            command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"].ToString());  // Value for @Remarks
                            command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"].ToString());  // Value for @regional_centre
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"].ToString());  // Value for @affidavit_srno
                            command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb2.Rows[i]["affidavit_date"]); // Handle NULL condition);  // Value for @affidavit_date (the NULL test is never true here)
                            command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"].ToString());  // Value for @pan_no
                            command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"].ToString());  // Value for @tp_name
                            command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"].ToString());  // Value for @sponsor
                            command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));  // Value for @address1 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));  // Value for @address2 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));  // Value for @address3 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));  // Value for @address_city (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);  // Value for @address_state
                            command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);  // Value for @address_pin
                            command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"].ToString()));  // Value for @course_end_on
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);  // Decrypted APAAR ID (matched by position, not name)
                            command.ExecuteNonQuery();  // Run the SQL on the Access file

                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber != 0 && CertificateType == 1)  // Case: one course, one phase, NCVET
                {
                    DataTable dtTb3 = new DataTable();  // Holds rows from the database
                  
                    SqlParameter[] parameters = new SqlParameter[3];  // Three stored procedure parameters
                    
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // Parameter: download sequence
                    if (DataDownloadSequenceId != null)  // Always true for an int
                    {
                        parameters[0].Value = DataDownloadSequenceId;  // Pass the sequence
                    }
                    else  // Otherwise
                    {
                        parameters[0].Value = DBNull.Value;  // Pass NULL
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);  // Parameter: course id
                    if (courseID != null)  // Always true for an int
                    {
                        parameters[1].Value = courseID;  // Pass the course
                    }
                    else  // Otherwise
                    {
                        parameters[1].Value = DBNull.Value;  // NULL means all courses
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);  // Parameter: phase number
                    if (PhaseNumber != null)  // Always true for an int
                    {
                        parameters[2].Value = PhaseNumber;  // Pass the phase
                    }
                    else  // Otherwise
                    {
                        parameters[2].Value = DBNull.Value;  // NULL means all phases
                    }


                    dtTb3 = DbUtility.GetDataTable("NSQFCertificateDataNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);  // Get NCVET data
                    if (dtTb3.Rows.Count > 0)  // If rows were returned
                    {
                        for (int i = 0; i < dtTb3.Rows.Count; i++)  // Loop over each candidate
                        {

                            //SqlStrSub = " cast ((CASE LEN(LTRIM(RTRIM('" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "'))) WHEN 0 THEN NULL ELSE '" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "' END) as date) ";

                            string affidavitDateValue = dtTb3.Rows[i]["affidavit_date"].ToString().Trim().Length == 0 ? "NULL" : "#" + Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]).ToString("MM/dd/yyyy") + "#";  // Formatted date (not used later)

                            string encryptedApaarID = dtTb3.Rows[i]["apaarID"].ToString();  // Encrypted APAAR ID from database
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);  // Decrypt it

                            sqlStr = "INSERT INTO [CERT] " +  // Start of the INSERT statement
                                           "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, coursename, exam_month, exam_year, name, d_o_b, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +  // INSERT statement text continues
                                           "phase, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +  // INSERT statement text continues
                                           "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +  // INSERT statement text continues
                                           "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename,@exam_month',@exam_year,@name, @d_o_b, " +  // WARNING: stray ' after @exam_month breaks this SQL
                                           "@f_name, @m_name,@g_name,@affidavit_srno,@affidavit_date,@phase,@phase_generation_date,@course_code,@Final_grade_for_qualification" +  // INSERT statement text continues
                                           ",@overall_percentage,@application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode" + "@sectorShortCode,@tp_name,@inst_address,@inst_name,@Traning_center_name_district,@Traning_center_name_state,@sponsor,@regional_centre,@grade_legends_desc, 'New Delhi',"+ "@Remarks,@credits,@decryptedApaarID );";  // WARNING: comma missing before @sectorShortCode


                            command = new OleDbCommand(sqlStr, connection);  // Create the insert command
                            command.Parameters.Clear();  // Clear parameters
                            command.Parameters.AddWithValue("@NCVET_sr_no", dtTb3.Rows[i]["NCVET_sr_no"]);  // Value for @NCVET_sr_no
                            command.Parameters.AddWithValue("@registration_no", dtTb3.Rows[i]["registration_no"]);  // Value for @registration_no
                            command.Parameters.AddWithValue("@rollno", dtTb3.Rows[i]["rollno"]);  // Value for @rollno
                            command.Parameters.AddWithValue("@exam_type", dtTb3.Rows[i]["exam_type"]);  // Value for @exam_type
                            command.Parameters.AddWithValue("@course_type", dtTb3.Rows[i]["course_type"]);  // Value for @course_type
                            command.Parameters.AddWithValue("@coursename", dtTb3.Rows[i]["coursename"]);  // Value for @coursename
                            command.Parameters.AddWithValue("@exam_month", dtTb3.Rows[i]["exam_month"]);  // Value for @exam_month
                            command.Parameters.AddWithValue("@exam_year", dtTb3.Rows[i]["exam_year"]);  // Value for @exam_year
                            command.Parameters.AddWithValue("@name", dtTb3.Rows[i]["name"]);  // Value for @name
                            command.Parameters.AddWithValue("@d_o_b",Convert.ToDateTime(dtTb3.Rows[i]["d_o_b"]));  // Value for @d_o_b
                            command.Parameters.AddWithValue("@f_name", dtTb3.Rows[i]["f_name"]);  // Value for @f_name
                            command.Parameters.AddWithValue("@m_name", dtTb3.Rows[i]["m_name"]);  // Value for @m_name
                            command.Parameters.AddWithValue("@g_name", dtTb3.Rows[i]["g_name"]);  // Value for @g_name
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb3.Rows[i]["affidavit_srno"]);  // Value for @affidavit_srno
                            command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb3.Rows[i]["affidavit_date"]); // Handle NULL condition);  // Value for @affidavit_date (the NULL test is never true here)
                            command.Parameters.AddWithValue("@phase", dtTb3.Rows[i]["phase"]);  // Value for @phase
                            command.Parameters.AddWithValue("@phase_generation_date",Convert.ToDateTime(dtTb3.Rows[i]["phase_generation_date"]));  // Value for @phase_generation_date
                            command.Parameters.AddWithValue("@course_code", dtTb3.Rows[i]["course_code"]);  // Value for @course_code
                            command.Parameters.AddWithValue("@Final_grade_for_qualification", dtTb3.Rows[i]["Final_grade_for_qualification"]);  // Value for @Final_grade_for_qualification
                            command.Parameters.AddWithValue("@overall_percentage", dtTb3.Rows[i]["overall_percentage"]);  // Value for @overall_percentage
                            command.Parameters.AddWithValue("@application_no", dtTb3.Rows[i]["application_no"]);  // Value for @application_no
                            command.Parameters.AddWithValue("@course_duration_for_qualification_in_hours", dtTb3.Rows[i]["course_duration_for_qualification_in_hours"]);  // Value for @course_duration_for_qualification_in_hours
                            command.Parameters.AddWithValue("@NSQF_Framwork_Level_for_qualification", dtTb3.Rows[i]["NSQF_Framwork_Level_for_qualification"]);  // Value for @NSQF_Framwork_Level_for_qualification
                            command.Parameters.AddWithValue("@NCVETQualCode", dtTb3.Rows[i]["NCVETQualCode"]);  // Value for @NCVETQualCode
                            command.Parameters.AddWithValue("@sectorShortCode", dtTb3.Rows[i]["sectorShortCode"]);  // Value for @sectorShortCode
                            command.Parameters.AddWithValue("@tp_name", dtTb3.Rows[i]["tp_name"]);  // Value for @tp_name
                            command.Parameters.AddWithValue("@inst_address", dtTb3.Rows[i]["inst_address"]);  // Value for @inst_address
                            command.Parameters.AddWithValue("@inst_name", dtTb3.Rows[i]["inst_name"]);  // Value for @inst_name
                            command.Parameters.AddWithValue("@Traning_center_name_district", dtTb3.Rows[i]["Traning_center_name_district"]);  // Value for @Traning_center_name_district
                            command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);  // Value for @Traning_center_name_state
                            command.Parameters.AddWithValue("@sponsor", dtTb3.Rows[i]["sponsor"]);  // Value for @sponsor
                            command.Parameters.AddWithValue("@regional_centre", dtTb3.Rows[i]["regional_centre"]);  // Value for @regional_centre
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb3.Rows[i]["grade_legends_desc"]);  // Value for @grade_legends_desc
                            command.Parameters.AddWithValue("@Remarks", dtTb3.Rows[i]["Remarks"]);  // Value for @Remarks
                            command.Parameters.AddWithValue("@credits", dtTb3.Rows[i]["credits"]);  // Value for @credits
                            command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);  // WARNING: added twice; OleDb goes by position, so apaarId gets this value
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);  // Decrypted APAAR ID (matched by position, not name)

                            command.ExecuteNonQuery();  // Run the SQL on the Access file
                        }
                    }
                }


              

                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber == 0 && (CertificateType == 2 || CertificateType == 0))  // Case: one course, all phases, Non NCVET
                {
                    DataTable dtTb2 = new DataTable();  // Holds rows from the database

                    // Old SQL kept for reference. It is commented out and does not run.
                    /*   sql = " select application_no, registration_no, rollno,p.name,f_name,m_name,G_NAME g_name,dob d_o_b,inst_name, [grade_code] grade," +
                              " case exam_month when 1 then 'JANUARY'when 2 then 'FEBRUARY'when 3 then 'MARCH'when 4 then 'APRIL'when 5 then 'MAY'when 6 then 'JUNE'when 7 then 'JULY'when 8 then 'AUGUST'when 9 then 'SEPTEMBER'when 10 then 'OCTOBER'when 11 then 'NOVEMBER'when 12 then 'DECEMBER' end as exam_month ," +
                              "  exam_year,exam_type,[course_code] coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre," +
                              " affidavit_srno,affidavit_date,pan_no,tp_name,'' as sponsor,address1,address2,address3,address_city,address_state,address_pin," +
                              " '' as course_start_on ,course_end_on  from NSQF_Cert_Phase_Print_Detail p,  CourseMappingWithNSQFCoursecode c, Course k where p.phase > 10 and " +
                              " p.course_code = c.NSQFCourseCode and c.CourseID = k.ID and  p.data_downloaded_SEQUENCE = '" + DataDownloadSequenceId + "' and c.CourseID = '" + courseID + "'" +
                              " and (select top 1 d.credits from NIELIT.dbo.CourseLevelDuration d where Course_ID =c.CourseID   " +
                              "  and (( SELECT top 1  MAX(Commencement_From_Date) FROM Registration_detail  ) between Effective_From_Date and " +
                              " isnull(Effective_To_Date,CURRENT_TIMESTAMP))) is  null and Credits  is  null  ";*/


                    SqlParameter[] parameters = new SqlParameter[3];  // Three stored procedure parameters

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // Parameter: download sequence
                    if (DataDownloadSequenceId != null)  // Always true for an int
                    {
                        parameters[0].Value = DataDownloadSequenceId;  // Pass the sequence
                    }
                    else  // Otherwise
                    {
                        parameters[0].Value = DBNull.Value;  // Pass NULL
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);  // Parameter: course id
                    if (courseID != null)  // Always true for an int
                    {
                        parameters[1].Value = courseID;  // Pass the course
                    }
                    else  // Otherwise
                    {
                        parameters[1].Value = DBNull.Value;  // NULL means all courses
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);                      // Parameter: phase number
                    parameters[2].Value = DBNull.Value;  // NULL means all phases
                  

                    // Call the stored procedure and pass the parameters
                    dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);  // Get Non NCVET data
                    if (dtTb2.Rows.Count > 0)  // If rows were returned
                    {
                        for (int i = 0; i < dtTb2.Rows.Count; i++)  // Loop over each candidate
                        {

                            if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)  // If rows were returned
                            {
                                SqlStrSub = "NULL,'";  // Set helper text (never equals exactly "NULL")
                            }
                            else  // Otherwise
                            {
                                SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";  // Set helper text (never equals exactly "NULL")
                            }


                            string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString();  // Encrypted APAAR ID from database
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);  // Decrypt it
                            sqlStr = " insert into [CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";  // Start of the INSERT statement
                            sqlStr += "      ) " +  // INSERT statement continues
                                            " VALUES (@application_no, @registration_no, @rollno, @name, @f_name, @m_name, @g_name, @d_o_b, @inst_name, @grade, @exam_month, @exam_year, @exam_type, @coursename, " +  // INSERT statement text continues
         "@Aadhaar, @Aadhaar_Enrl, @grade_legends_desc, @Remarks, @regional_centre, @affidavit_srno, @affidavit_date, @pan_no, @tp_name, @sponsor, @address1, @address2, @address3, " +  // INSERT statement text continues
         "@address_city, @address_state, @address_pin, @course_end_on, @apaarId);";  // INSERT statement text continues
                           // sqlStr += ")";
                            command = new OleDbCommand(sqlStr, connection);  // Create the insert command
                            command.Parameters.Clear();  // Clear parameters
                            command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);  // Value for @application_no
                            command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);  // Value for @registration_no
                            command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);  // Value for @rollno
                            command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));  // Value for @name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));  // Value for @f_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));  // Value for @m_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));  // Value for @g_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"]));  // Value for @d_o_b
                            command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));  // Value for @inst_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);  // Value for @grade
                            command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"]);  // Value for @exam_month
                            command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"]);  // Value for @exam_year
                            command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"]);  // Value for @exam_type
                            command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"]);  // Value for @coursename
                            command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"]);  // Value for @Aadhaar
                            command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"]);  // Value for @Aadhaar_Enrl
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"]);  // Value for @grade_legends_desc
                            command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"]);  // Value for @Remarks
                            command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"]);  // Value for @regional_centre
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"]);  // Value for @affidavit_srno
                            command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb2.Rows[i]["affidavit_date"]);  // Value for @affidavit_date (the NULL test is never true here)
                            command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"]);  // Value for @pan_no
                            command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"]);  // Value for @tp_name
                            command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"]);  // Value for @sponsor
                            command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));  // Value for @address1 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));  // Value for @address2 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));  // Value for @address3 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));  // Value for @address_city (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);  // Value for @address_state
                            command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);  // Value for @address_pin
                            command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"]));  // Value for @course_end_on
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);  // Decrypted APAAR ID (matched by position, not name)
                            command.ExecuteNonQuery();  // Run the SQL on the Access file
                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber == 0 && CertificateType == 1)  // Case: one course, all phases, NCVET
                {
                    DataTable dtTb3 = new DataTable();  // Holds rows from the database

                  

                    // Old SQL kept for reference. It is commented out and does not run.
                    /* sql = "select NCVET_sr_no,registration_no,rollno,exam_type, course_type,course_code coursename,exam_month,exam_year,p.name,dob d_o_b, " +
                             "f_name,m_name,G_NAME,affidavit_srno,affidavit_date,phase,phase_date phase_generation_date, course_code, " +
                             "grade_code [Final_grade_for_qualification],percentage overall_percentage,application_no,course_duration_for_qualification_in_hours, " +
                             "[NSQF_Framwork_Level_for_qualification],NCVETQualCode,sectorShortCode,tp_name,inst_address,inst_name,[Traning_center_name_district], " +
                             "[Traning_center_name_state],sponsor,regional_centre,grade_legends_desc, 'New Delhi' [Place_of_issue], Remarks,credits " +
                             "from  NSQF_Cert_Phase_Print_Detail p JOIN  CourseMappingWithNSQFCoursecode c ON p.course_code = c.NSQFCourseCode  JOIN  Course k  ON c.CourseID = k.ID   where " +
                             "phase > 10  AND data_downloaded_SEQUENCE= '" + DataDownloadSequenceId + "' and c.CourseID = '" + courseID + "'  and Credits  is  not  null ";*/

                    SqlParameter[] parameters = new SqlParameter[3];  // Three stored procedure parameters

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // Parameter: download sequence
                    if (DataDownloadSequenceId != null)  // Always true for an int
                    {
                        parameters[0].Value = DataDownloadSequenceId;  // Pass the sequence
                    }
                    else  // Otherwise
                    {
                        parameters[0].Value = DBNull.Value;  // Pass NULL
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);  // Parameter: course id
                    if (courseID != null)  // Always true for an int
                    {
                        parameters[1].Value = courseID;  // Pass the course
                    }
                    else  // Otherwise
                    {
                        parameters[1].Value = DBNull.Value;  // NULL means all courses
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);  // Parameter: phase number

                    parameters[2].Value = DBNull.Value;  // NULL means all phases


                    // Call the stored procedure and pass the parameters
                    dtTb3 = DbUtility.GetDataTable("NSQFCertificateDataNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);  // Get NCVET data

                    if (dtTb3.Rows.Count > 0)  // If rows were returned
                    {
                        for (int i = 0; i < dtTb3.Rows.Count; i++)  // Loop over each candidate
                        {

                            //SqlStrSub = " cast ((CASE LEN(LTRIM(RTRIM('" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "'))) WHEN 0 THEN NULL ELSE '" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "' END) as date) ";

                            string affidavitDateValue = dtTb3.Rows[i]["affidavit_date"].ToString().Trim().Length == 0 ? "NULL" : "#" + Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]).ToString("MM/dd/yyyy") + "#";  // Formatted date (not used later)


                             string encryptedApaarID = dtTb3.Rows[i]["apaarID"].ToString();  // Encrypted APAAR ID from database
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);  // Decrypt it

                            sqlStr = "INSERT INTO [CERT] " +  // Start of the INSERT statement
                                           "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, coursename, exam_month, exam_year, name, d_o_b, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +  // INSERT statement text continues
                                           "phase, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +  // INSERT statement text continues
                                           "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +  // INSERT statement text continues
                                          "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename, @exam_month, @exam_year, @name, @d_o_b, @f_name, @m_name, @g_name, @affidavit_srno, @affidavit_date, " +  // INSERT statement text continues
                "@phase, @phase_generation_date, @course_code, @Final_grade_for_qualification, @overall_percentage, @application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode, " +  // INSERT statement text continues
                "@sectorShortCode, @tp_name, @inst_address, @inst_name, @Traning_center_name_district, @Traning_center_name_state, @sponsor, @regional_centre, @grade_legends_desc, @Place_of_issue, @Remarks, @credits, @apaarId);";  // INSERT statement text continues

                            command = new OleDbCommand(sqlStr, connection);  // Create the insert command

                            command.Parameters.AddWithValue("@NCVET_sr_no", dtTb3.Rows[i]["NCVET_sr_no"]);  // Value for @NCVET_sr_no
                            command.Parameters.AddWithValue("@registration_no", dtTb3.Rows[i]["registration_no"]);  // Value for @registration_no
                            command.Parameters.AddWithValue("@rollno", dtTb3.Rows[i]["rollno"]);  // Value for @rollno
                            command.Parameters.AddWithValue("@exam_type", dtTb3.Rows[i]["exam_type"].ToString().Replace("'", "''"));  // Value for @exam_type (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@course_type", dtTb3.Rows[i]["course_type"].ToString().Replace("'", "''"));  // Value for @course_type (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@coursename", dtTb3.Rows[i]["coursename"].ToString().Replace("'", "''"));  // Value for @coursename (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@exam_month", dtTb3.Rows[i]["exam_month"]);  // Value for @exam_month
                            command.Parameters.AddWithValue("@exam_year", dtTb3.Rows[i]["exam_year"]);  // Value for @exam_year
                            command.Parameters.AddWithValue("@name", dtTb3.Rows[i]["name"].ToString().Replace("'", "''"));  // Value for @name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb3.Rows[i]["d_o_b"]));  // Value for @d_o_b
                            command.Parameters.AddWithValue("@f_name", dtTb3.Rows[i]["f_name"].ToString().Replace("'", "''"));  // Value for @f_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@m_name", dtTb3.Rows[i]["m_name"].ToString().Replace("'", "''"));  // Value for @m_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@g_name", dtTb3.Rows[i]["g_name"].ToString().Replace("'", "''"));  // Value for @g_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb3.Rows[i]["affidavit_srno"]);  // Value for @affidavit_srno

                            // Handle affidavit_date with conditional null
                            if (string.IsNullOrEmpty(dtTb3.Rows[i]["affidavit_date"].ToString()))  // Is the affidavit date empty?
                                command.Parameters.AddWithValue("@affidavit_date", DBNull.Value);  // Value for @affidavit_date
                            else  // Otherwise
                                command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]));  // Value for @affidavit_date

                            command.Parameters.AddWithValue("@phase", dtTb3.Rows[i]["phase"]);  // Value for @phase
                            command.Parameters.AddWithValue("@phase_generation_date", Convert.ToDateTime(dtTb3.Rows[i]["phase_generation_date"]));  // Value for @phase_generation_date
                            command.Parameters.AddWithValue("@course_code", dtTb3.Rows[i]["course_code"]);  // Value for @course_code
                            command.Parameters.AddWithValue("@Final_grade_for_qualification", dtTb3.Rows[i]["Final_grade_for_qualification"]);  // Value for @Final_grade_for_qualification
                            command.Parameters.AddWithValue("@overall_percentage", dtTb3.Rows[i]["overall_percentage"]);  // Value for @overall_percentage
                            command.Parameters.AddWithValue("@application_no", dtTb3.Rows[i]["application_no"]);  // Value for @application_no
                            command.Parameters.AddWithValue("@course_duration_for_qualification_in_hours", dtTb3.Rows[i]["course_duration_for_qualification_in_hours"]);  // Value for @course_duration_for_qualification_in_hours
                            command.Parameters.AddWithValue("@NSQF_Framwork_Level_for_qualification", dtTb3.Rows[i]["NSQF_Framwork_Level_for_qualification"]);  // Value for @NSQF_Framwork_Level_for_qualification
                            command.Parameters.AddWithValue("@NCVETQualCode", dtTb3.Rows[i]["NCVETQualCode"]);  // Value for @NCVETQualCode
                            command.Parameters.AddWithValue("@sectorShortCode", dtTb3.Rows[i]["sectorShortCode"]);  // Value for @sectorShortCode
                            command.Parameters.AddWithValue("@tp_name", dtTb3.Rows[i]["tp_name"].ToString().Replace("'", "''"));  // Value for @tp_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@inst_address", dtTb3.Rows[i]["inst_address"].ToString().Replace("'", "''"));  // Value for @inst_address (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@inst_name", dtTb3.Rows[i]["inst_name"].ToString().Replace("'", "''"));  // Value for @inst_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@Traning_center_name_district", dtTb3.Rows[i]["Traning_center_name_district"]);  // Value for @Traning_center_name_district
                            command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);  // Value for @Traning_center_name_state
                            command.Parameters.AddWithValue("@sponsor", dtTb3.Rows[i]["sponsor"]);  // Value for @sponsor
                            command.Parameters.AddWithValue("@regional_centre", dtTb3.Rows[i]["regional_centre"]);  // Value for @regional_centre
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb3.Rows[i]["grade_legends_desc"]);  // Value for @grade_legends_desc
                            command.Parameters.AddWithValue("@Place_of_issue", "New Delhi");  // Value for @Place_of_issue
                            command.Parameters.AddWithValue("@Remarks", dtTb3.Rows[i]["Remarks"]);  // Value for @Remarks
                            command.Parameters.AddWithValue("@credits", dtTb3.Rows[i]["credits"]);  // Value for @credits
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);  // Decrypted APAAR ID (matched by position, not name)


                            command.ExecuteNonQuery();  // Run the SQL on the Access file
                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID == 0 && PhaseNumber == 0 && (CertificateType == 2 || CertificateType == 0))  // Case: all courses, Non NCVET
                {
                    DataTable dtTb2 = new DataTable();  // Holds rows from the database

                    // Old SQL kept for reference. It is commented out and does not run.
                    /* sql = " select application_no, registration_no, rollno,p.name,f_name,m_name,G_NAME g_name,dob d_o_b,inst_name, [grade_code] grade," +
                            " case exam_month when 1 then 'JANUARY'when 2 then 'FEBRUARY'when 3 then 'MARCH'when 4 then 'APRIL'when 5 then 'MAY'when 6 then 'JUNE'when 7 then 'JULY'when 8 then 'AUGUST'when 9 then 'SEPTEMBER'when 10 then 'OCTOBER'when 11 then 'NOVEMBER'when 12 then 'DECEMBER' end as exam_month ," +
                            "  exam_year,exam_type,[course_code] coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre," +
                            " affidavit_srno,affidavit_date,pan_no,tp_name,'' as sponsor,address1,address2,address3,address_city,address_state,address_pin," +
                            " '' as course_start_on ,course_end_on  from NSQF_Cert_Phase_Print_Detail p,  CourseMappingWithNSQFCoursecode c, Course k where p.phase > 10 and " +
                            " p.course_code = c.NSQFCourseCode and c.CourseID = k.ID and  p.data_downloaded_SEQUENCE = '" + DataDownloadSequenceId + "'" +
                            " and (select top 1 d.credits from NIELIT.dbo.CourseLevelDuration d where Course_ID =c.CourseID   " +
                            "  and (( SELECT top 1  MAX(Commencement_From_Date) FROM Registration_detail  ) between Effective_From_Date and " +
                            " isnull(Effective_To_Date,CURRENT_TIMESTAMP))) is  null and Credits  is  null  ";*/
                    SqlParameter[] parameters = new SqlParameter[3];  // Three stored procedure parameters

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // Parameter: download sequence
                    if (DataDownloadSequenceId != null)  // Always true for an int
                    {
                        parameters[0].Value = DataDownloadSequenceId;  // Pass the sequence
                    }
                    else  // Otherwise
                    {
                        parameters[0].Value = DBNull.Value;  // Pass NULL
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);  // Parameter: course id

                    parameters[1].Value = DBNull.Value;  // NULL means all courses


                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);  // Parameter: phase number

                    parameters[2].Value = DBNull.Value;  // NULL means all phases


                    // Call the stored procedure and pass the parameters
                    dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);  // Get Non NCVET data
                    if (dtTb2.Rows.Count > 0)  // If rows were returned
                    {
                        for (int i = 0; i < dtTb2.Rows.Count; i++)  // Loop over each candidate
                        {

                            if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)  // If rows were returned
                            {
                                SqlStrSub = "NULL,'";  // Set helper text (never equals exactly "NULL")
                            }
                            else  // Otherwise
                            {
                                SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";  // Set helper text (never equals exactly "NULL")
                            }


                            string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString().Trim();  // Encrypted APAAR ID from database
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);  // Decrypt it
                            sqlStr = " insert into  [CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";  // Start of the INSERT statement
                            sqlStr += "      ) " +  // INSERT statement continues
                                            "VALUES (@application_no, @registration_no, @rollno, @name, @f_name, @m_name, @g_name, @d_o_b, @inst_name, @grade, @exam_month, @exam_year, @exam_type, @coursename, @Aadhaar, @Aadhaar_Enrl, @grade_legends_desc, @Remarks, @regional_centre, @affidavit_srno, @affidavit_date, @pan_no, @tp_name, @sponsor, @address1, @address2, @address3, @address_city, @address_state, @address_pin, @course_end_on, @apaarId);";  // INSERT statement text continues

                            command = new OleDbCommand(sqlStr, connection);  // Create the insert command
                            command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);  // Value for @application_no
                            command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);  // Value for @registration_no
                            command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);  // Value for @rollno
                            command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));  // Value for @name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));  // Value for @f_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));  // Value for @m_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));  // Value for @g_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"]));  // Value for @d_o_b
                            command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));  // Value for @inst_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);  // Value for @grade
                            command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"]);  // Value for @exam_month
                            command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"]);  // Value for @exam_year
                            command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"]);  // Value for @exam_type
                            command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"]);  // Value for @coursename
                            command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"]);  // Value for @Aadhaar
                            command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"]);  // Value for @Aadhaar_Enrl
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"]);  // Value for @grade_legends_desc
                            command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"]);  // Value for @Remarks
                            command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"]);  // Value for @regional_centre
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"]);  // Value for @affidavit_srno

                            // Handle affidavit_date with conditional null
                            if (string.IsNullOrEmpty(dtTb2.Rows[i]["affidavit_date"].ToString()))  // Is the affidavit date empty?
                                command.Parameters.AddWithValue("@affidavit_date", DBNull.Value);  // Value for @affidavit_date
                            else  // Otherwise
                                command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(dtTb2.Rows[i]["affidavit_date"]));  // Value for @affidavit_date

                            command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"]);  // Value for @pan_no
                            command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"]);  // Value for @tp_name
                            command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"]);  // Value for @sponsor
                            command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));  // Value for @address1 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));  // Value for @address2 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));  // Value for @address3 (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));  // Value for @address_city (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);  // Value for @address_state
                            command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);  // Value for @address_pin
                            command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"]));  // Value for @course_end_on
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);  // Decrypted APAAR ID (matched by position, not name)
                            command.ExecuteNonQuery();  // Run the SQL on the Access file
                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID == 0 && PhaseNumber == 0 && CertificateType == 1)  // Case: all courses, NCVET
                {
                    DataTable dtTb3 = new DataTable();  // Holds rows from the database
             
                    // Old SQL kept for reference. It is commented out and does not run.
                    /*sql = "select NCVET_sr_no,registration_no,rollno,exam_type, course_type,course_code coursename,exam_month,exam_year,p.name,dob d_o_b, " +
                            "f_name,m_name,G_NAME,affidavit_srno,affidavit_date,phase,phase_date phase_generation_date, course_code, " +
                            "grade_code [Final_grade_for_qualification],percentage overall_percentage,application_no,course_duration_for_qualification_in_hours, " +
                            "[NSQF_Framwork_Level_for_qualification],NCVETQualCode,sectorShortCode,tp_name,inst_address,inst_name,[Traning_center_name_district], " +
                            "[Traning_center_name_state],sponsor,regional_centre,grade_legends_desc, 'New Delhi' [Place_of_issue], Remarks,credits " +
                            "from  NSQF_Cert_Phase_Print_Detail p JOIN  CourseMappingWithNSQFCoursecode c ON p.course_code = c.NSQFCourseCode  JOIN  Course k  ON c.CourseID = k.ID   where " +
                            "phase > 10  AND data_downloaded_SEQUENCE ='" + DataDownloadSequenceId + "'  and Credits  is  not  null ";*/



                    SqlParameter[] parameters = new SqlParameter[3];  // Three stored procedure parameters

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);  // Parameter: download sequence
                    if (DataDownloadSequenceId != null)  // Always true for an int
                    {
                        parameters[0].Value = DataDownloadSequenceId;  // Pass the sequence
                    }
                    else  // Otherwise
                    {
                        parameters[0].Value = DBNull.Value;  // Pass NULL
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);  // Parameter: course id
                    if (courseID != null)  // Always true for an int

                        parameters[1].Value = DBNull.Value;  // NULL means all courses


                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);  // Parameter: phase number
                    if (PhaseNumber != null)  // Always true for an int

                        parameters[2].Value = DBNull.Value;  // NULL means all phases


                    // Call the stored procedure and pass the parameters
                    dtTb3 = DbUtility.GetDataTable("NSQFCertificateDataNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);  // Get NCVET data
                    if (dtTb3.Rows.Count > 0)  // If rows were returned
                    {
                        for (int i = 0; i < dtTb3.Rows.Count; i++)  // Loop over each candidate
                        {

                            //SqlStrSub = " cast ((CASE LEN(LTRIM(RTRIM('" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "'))) WHEN 0 THEN NULL ELSE '" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "' END) as date) ";

                            //string affidavitDateValue = dtTb3.Rows[i]["affidavit_date"].ToString().Trim().Length == 0 ? "NULL" : "#" + Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]).ToString("MM/dd/yyyy") + "#";

                            //if (dtTb3.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                            //{
                            //   // SqlStrSub = "NULL,'";
                            //    SqlStrSub = "";
                            //}
                            //else
                            //{
                            //    //SqlStrSub = "'" + dtTb3.Rows[i]["affidavit_date"] + "','";
                            //    SqlStrSub = dtTb3.Rows[i]["affidavit_date"].ToString();
                            //}

                            DateTime parsedAffidavitDate;  // Holds parsed date
                            object affidavitDateValue;  // Date or NULL

                            if (DateTime.TryParse(dtTb3.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))  // Try to read the date
                            {
                                affidavitDateValue = parsedAffidavitDate;  // Use the date
                            }
                            else  // Otherwise
                            {
                                affidavitDateValue = DBNull.Value;  // Use NULL
                            }

                            string encryptedApaarID = dtTb3.Rows[i]["apaarID"].ToString();  // Encrypted APAAR ID from database
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);  // Decrypt it
                            sqlStr = "INSERT INTO [CERT] " +  // Start of the INSERT statement
                                           "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, coursename, exam_month, exam_year, name, d_o_b, f_name, m_name, g_name, affidavit_srno,affidavit_date, " +  // INSERT statement text continues
                                           "phase, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +  // INSERT statement text continues
                                           "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +  // INSERT statement text continues
                                           "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename, @exam_month, @exam_year, @name, @d_o_b, @f_name, @m_name, @g_name, @affidavit_srno,@affidavit_date, " +  // INSERT statement text continues
                "@phase, @phase_generation_date, @course_code, @Final_grade_for_qualification, @overall_percentage, @application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode, " +  // INSERT statement text continues
                "@sectorShortCode, @tp_name, @inst_address, @inst_name, @Traning_center_name_district, @Traning_center_name_state, @sponsor, @regional_centre, @grade_legends_desc, @Place_of_issue, @Remarks, @credits, @apaarId);";  // INSERT statement text continues



                            command = new OleDbCommand(sqlStr, connection);  // Create the insert command
                            command.Parameters.AddWithValue("@NCVET_sr_no", dtTb3.Rows[i]["NCVET_sr_no"]);  // Value for @NCVET_sr_no
                            command.Parameters.AddWithValue("@registration_no", dtTb3.Rows[i]["registration_no"]);  // Value for @registration_no
                            command.Parameters.AddWithValue("@rollno", dtTb3.Rows[i]["rollno"]);  // Value for @rollno
                            command.Parameters.AddWithValue("@exam_type", dtTb3.Rows[i]["exam_type"].ToString().Replace("'", "''"));  // Value for @exam_type (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@course_type", dtTb3.Rows[i]["course_type"].ToString().Replace("'", "''"));  // Value for @course_type (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@coursename", dtTb3.Rows[i]["coursename"].ToString().Replace("'", "''"));  // Value for @coursename (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@exam_month", dtTb3.Rows[i]["exam_month"]);  // Value for @exam_month
                            command.Parameters.AddWithValue("@exam_year", dtTb3.Rows[i]["exam_year"]);  // Value for @exam_year
                            command.Parameters.AddWithValue("@name", dtTb3.Rows[i]["name"].ToString().Replace("'", "''"));  // Value for @name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb3.Rows[i]["d_o_b"]));  // Value for @d_o_b
                            command.Parameters.AddWithValue("@f_name", dtTb3.Rows[i]["f_name"].ToString().Replace("'", "''"));  // Value for @f_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@m_name", dtTb3.Rows[i]["m_name"].ToString().Replace("'", "''"));  // Value for @m_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@g_name", dtTb3.Rows[i]["g_name"].ToString().Replace("'", "''"));  // Value for @g_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb3.Rows[i]["affidavit_srno"]);  // Value for @affidavit_srno
                           // command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(SqlStrSub));
                             //Handle affidavit_date with conditional null
                            //if (string.IsNullOrEmpty(dtTb3.Rows[i]["affidavit_date"].ToString()))
                            //    command.Parameters.AddWithValue("@affidavit_date", DBNull.Value);
                            //else
                            //    command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]));
                            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;  // Pass affidavit date as a Date type
                            command.Parameters.AddWithValue("@phase", dtTb3.Rows[i]["phase"]);  // Value for @phase
                            command.Parameters.AddWithValue("@phase_generation_date", Convert.ToDateTime(dtTb3.Rows[i]["phase_generation_date"]));  // Value for @phase_generation_date
                            command.Parameters.AddWithValue("@course_code", dtTb3.Rows[i]["course_code"]);  // Value for @course_code
                            command.Parameters.AddWithValue("@Final_grade_for_qualification", dtTb3.Rows[i]["Final_grade_for_qualification"]);  // Value for @Final_grade_for_qualification
                            command.Parameters.AddWithValue("@overall_percentage", dtTb3.Rows[i]["overall_percentage"]);  // Value for @overall_percentage
                            command.Parameters.AddWithValue("@application_no", dtTb3.Rows[i]["application_no"]);  // Value for @application_no
                            command.Parameters.AddWithValue("@course_duration_for_qualification_in_hours", dtTb3.Rows[i]["course_duration_for_qualification_in_hours"]);  // Value for @course_duration_for_qualification_in_hours
                            command.Parameters.AddWithValue("@NSQF_Framwork_Level_for_qualification", dtTb3.Rows[i]["NSQF_Framwork_Level_for_qualification"]);  // Value for @NSQF_Framwork_Level_for_qualification
                            command.Parameters.AddWithValue("@NCVETQualCode", dtTb3.Rows[i]["NCVETQualCode"]);  // Value for @NCVETQualCode
                            command.Parameters.AddWithValue("@sectorShortCode", dtTb3.Rows[i]["sectorShortCode"]);  // Value for @sectorShortCode
                            command.Parameters.AddWithValue("@tp_name", dtTb3.Rows[i]["tp_name"].ToString().Replace("'", "''"));  // Value for @tp_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@inst_address", dtTb3.Rows[i]["inst_address"].ToString().Replace("'", "''"));  // Value for @inst_address (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@inst_name", dtTb3.Rows[i]["inst_name"].ToString().Replace("'", "''"));  // Value for @inst_name (doubles apostrophes; not needed with parameters)
                            command.Parameters.AddWithValue("@Traning_center_name_district", dtTb3.Rows[i]["Traning_center_name_district"]);  // Value for @Traning_center_name_district
                            command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);  // Value for @Traning_center_name_state
                            command.Parameters.AddWithValue("@sponsor", dtTb3.Rows[i]["sponsor"]);  // Value for @sponsor
                            command.Parameters.AddWithValue("@regional_centre", dtTb3.Rows[i]["regional_centre"]);  // Value for @regional_centre
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb3.Rows[i]["grade_legends_desc"]);  // Value for @grade_legends_desc
                            command.Parameters.AddWithValue("@Place_of_issue", "New Delhi");  // Value for @Place_of_issue
                            command.Parameters.AddWithValue("@Remarks", dtTb3.Rows[i]["Remarks"]);  // Value for @Remarks
                            command.Parameters.AddWithValue("@credits", dtTb3.Rows[i]["credits"]);  // Value for @credits
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);  // Decrypted APAAR ID (matched by position, not name)


                            command.ExecuteNonQuery();  // Run the SQL on the Access file
                            command.Dispose();  // Release the command
                        }
                    }
                }


               
               // command.Dispose();
                connection.Close();  // Close the Access file
                connection.Dispose();  // Release the connection
                Response.AddHeader("content-disposition", "attachment;filename=" + filename);  // Tell browser to download with this name
                Response.ContentType = "application/octet-stream";  // Binary file
                Response.Charset = "UTF-8";  // Character set
                Response.WriteFile(mdbFilePath);  // Send the file (no Response.End, so page HTML follows it)
            }
        }


        catch (Exception ex)  // Handle any error
        {
            ShowAlert(ex.Message, true);  // Show error popup
            if (connection.State == ConnectionState.Open)  // If still open
                connection.Close();  // Close the Access file
        }

    }
}