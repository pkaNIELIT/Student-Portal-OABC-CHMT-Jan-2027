using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using EConnect;
using EConnect.URM;
using EConnect.DAL;
using EConnect.NIELIT;
using System.IO;
using Ionic.Zip;
using System.Data.SqlClient;
using System.Data;
using System.Configuration;

public partial class downloadImages : BasePage
    {
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 courseTypeCertificateExam = Convert.ToInt32(enmCourseType.CertificationCourse);
    Int32 currentRoleId = 0;

    private bool IsFolderCreated
        {
        get { return hdnFolderCreated.Value == "true"; }
        set { hdnFolderCreated.Value = value.ToString().ToLower(); }
        }


    private int TotalPhotos
        {
        get { return Convert.ToInt32(hdnTotalPhotos.Value == "" ? "0" : hdnTotalPhotos.Value); }
        set { hdnTotalPhotos.Value = value.ToString(); }
        }


    private int PhotosPerZip
        {
        get { return Convert.ToInt32(hdnPhotosPerZip.Value == "" ? "0" : hdnPhotosPerZip.Value); }
        set { hdnPhotosPerZip.Value = value.ToString(); }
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


    private int NewPhotosCount
        {
        get { return Convert.ToInt32(hdnNewPhotosCount.Value == "" ? "0" : hdnNewPhotosCount.Value); }
        set { hdnNewPhotosCount.Value = value.ToString(); }
        }


    private int ExistingPhotosCount
        {
        get { return Convert.ToInt32(hdnExistingPhotosCount.Value == "" ? "0" : hdnExistingPhotosCount.Value); }
        set { hdnExistingPhotosCount.Value = value.ToString(); }
        }


    private int DeletedPhotosCount
        {
        get { return Convert.ToInt32(hdnDeletedPhotosCount.Value == "" ? "0" : hdnDeletedPhotosCount.Value); }
        set { hdnDeletedPhotosCount.Value = value.ToString(); }
        }


    private string DeletedPhotosFilePath
        {
        get { return hdnDeletedPhotosFilePath.Value; }
        set { hdnDeletedPhotosFilePath.Value = value; }
        }


    private string FolderCreationDate
        {
        get { return hdnFolderCreationDate.Value; }
        set { hdnFolderCreationDate.Value = value; }
        }


    private int ExpectedPhotoCount
        {
        get { return Convert.ToInt32(hdnExpectedPhotoCount.Value == "" ? "0" : hdnExpectedPhotoCount.Value); }
        set { hdnExpectedPhotoCount.Value = value.ToString(); }
        }


    protected void Page_Load(object sender, EventArgs e)
        {
        Lblerror.Text = "";
        Lblerror.Visible = false;
        ddlRc.Enabled = false;
        ddlDownloadType.Enabled = false;
        try
            {
         //   if (IsSessionAlive() == false)
           //     Response.Redirect("../Index.aspx");
           // currentRoleId = Convert.ToInt32(Session["RoleID"]);
            //if (!UserManager.HasRight(currentRoleId, enmRight.View))
               // {
                //  Response.Write("Sorry! You don't have rights  to view this page");
                // Response.End();
               // }
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);
            if (loginUserType == UserType.RegionalCenter || loginUserType == UserType.HeadOffice || loginUserType == UserType.Admin || loginUserType == UserType.ExternalAdmin)
                {
                if (!IsPostBack)
                    {
                    BindCourseCategory();
                    BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Candidate Photographs", "#", ""));
                    }
                }
            else
                {
                BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Candidate Photographs", "#", ""));
                btnView.Visible = false;
                btnReset.Visible = false;
                Lblerror.Text = "You can not download candidate photographs.";
                Lblerror.Visible = true;
                }
            BreadCrumb1.Render();
            }
        catch (Exception ex)
            {
            Lblerror.Text = ex.Message;
            Lblerror.Visible = true;
            }
        }
    protected void BindCourseCategory()
        {
        try
            {
            using (var context = new EConnectContext())
                {
                ListItem lst = new ListItem("--Select One--", "0");

                var courses = from s in context.Courses
                              join m in context.CourseCategories on s.CourseCategoryID equals m.ID
                              where s.CourseTypeID == courseTypeCertificateExam && m.ID != 8 && m.ID != 6 && m.ID != 9
                              select new { ValueField = m.ID, TextField = m.Name };

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseCategry, courses.Distinct(), lst);

                var rc = from s in context.RegionalCenters
                         select new { ValueField = s.ID, TextField = s.Name };
                ListItem lst1 = new ListItem("--All--", "0");
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlRc, rc.OrderBy(c => c.TextField), lst1);
                if (loginUserType == UserType.RegionalCenter)
                    {
                    ddlRc.SelectedValue = entityID.ToString();
                    ddlRc.Enabled = false;
                    }
                }
            }
        catch (Exception ex)
            {
            throw ex;
            }

        }
    protected void ddlCourseCategry_SelectedIndexChanged(object sender, EventArgs e)
        {
        try
            {
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            using (var context = new EConnectContext())
                {
                ListItem lst = new ListItem("--Select One--", "0");
                var courses = from s in context.Courses
                              where s.CourseCategoryID == courseCatId && s.ShowOnWeb == true
                              select new { ValueField = s.ID, TextField = s.Name };
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseName, courses, lst);
                }
            ddlCourseName.SelectedValue = "0";
            ddlCourseName_SelectedIndexChanged(ddlCourseName, EventArgs.Empty);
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
            Int32 cid = Convert.ToInt32(ddlCourseName.SelectedValue);
            ListItem lst = new ListItem("--Select One--", "0");
            using (EConnectContext context = new EConnectContext())
                {
                Course cr = context.Courses.Find(cid);
                if (cr != null)
                    {
                    var ApplicationList = from p in context.ApplicationTypes
                                          where p.CourseTypeID == cr.CourseTypeID && p.Code == "LE"
                                          select new { ValueField = p.ID, TextField = p.Name };
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlAppType, ApplicationList, lst);
                    }
                else
                    {
                    ddlAppType.Items.Clear();
                    ddlAppType.Items.Insert(0, lst);
                    }
                };
            ddlAppType.SelectedValue = "0";
            ddlAppType_SelectedIndexChanged(ddlAppType, EventArgs.Empty);
            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        }
    protected void ddlAppType_SelectedIndexChanged(object sender, EventArgs e)
        {
        try
            {
            ListItem lst = new ListItem("--Select One--", "0");
            Int32 AppTypeId = Convert.ToInt32(ddlAppType.SelectedValue);
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            Int32 CourseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            if (AppTypeId > 0)
                {
                using (EConnectContext context = new EConnectContext())
                    {
                    if (courseCatId == 2 || courseCatId == 6 || courseCatId == 8)
                        {
                        ListItem lst1 = new ListItem("--Select One--", "0");
                        var courses = from s in context.ExaminationCycles
                                      join a in context.ApplicationTypes on s.Course.CourseTypeID equals a.CourseTypeID
                                      where s.CourseID == CourseId
                                      select new { ValueField = s.ID, TextField = s.Name };
                        EConnect.Utils.Common.ControlUtility.BindListObject(ddlExamCycle, courses.Distinct(), lst1);
                        }
                    else
                        {

                        ListItem lst1 = new ListItem("--Select One--", "0");
                        var courses = from s in context.Exams
                                      join a in context.ExaminationCycles on s.ExaminationCycleID equals a.ID
                                      where a.CourseID == CourseId
                                      select new { ValueField = s.ExaminationCycleID, TextField = a.Name };
                        EConnect.Utils.Common.ControlUtility.BindListObject(ddlExamCycle, courses.Distinct(), lst1);




                        }

                    };
                }
            else
                {
                ddlExamCycle.Items.Clear();
                ddlExamCycle.Items.Insert(0, lst);
                ddlExamCycle.SelectedValue = "0";
                ddlExamCycle_SelectedIndexChanged(ddlExamCycle, EventArgs.Empty);
                }
            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        }
    protected void ddlExamCycle_SelectedIndexChanged(object sender, EventArgs e)
        {
        try
            {
            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            int ExamCycleId = Convert.ToInt32(ddlExamCycle.SelectedValue);
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            using (var context = new EConnectContext())
                {
                ListItem lst = new ListItem("--Select One--", "0");
                if (courseId > 0)
                    {
                    Course currentcourse = context.Courses.Find(courseId);

                    if (courseCatId == 2 || courseCatId == 6 || courseCatId == 8 || courseCatId == 9)
                        {


                        var courses = (from s in context.Exams
                                       join c in context.CertificateExamApplications
                                           on s.ID equals c.ExamID
                                       where s.CourseID == courseId && s.ExaminationCycleID == ExamCycleId
                                       select new { ValueField = s.ExamYear, TextField = s.ExamYear }).Distinct();
                        EConnect.Utils.Common.ControlUtility.BindListObject(ddlExamYear, courses, lst);
                        ddlExamYear_SelectedIndexChanged(ddlExamYear, EventArgs.Empty);

                        }
                    else
                        {
                        var courses = (from s in context.Exams
                                       join c in context.CourseExamApplications
                                           on s.ID equals c.ExamID
                                       where s.CourseID == courseId && s.ExaminationCycleID == ExamCycleId
                                       select new { ValueField = s.ExamYear, TextField = s.ExamYear }).Distinct();
                        EConnect.Utils.Common.ControlUtility.BindListObject(ddlExamYear, courses, lst);
                        ddlExamYear_SelectedIndexChanged(ddlExamYear, EventArgs.Empty);

                        }
                    }
                else
                    {
                    ddlExamYear.Items.Clear();
                    ddlExamYear.Items.Insert(0, lst);
                    ddlExamYear.SelectedValue = "0";
                    ddlExamYear_SelectedIndexChanged(ddlExamName, EventArgs.Empty);
                    }
                }
            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        }
    protected void ddlExamYear_SelectedIndexChanged(object sender, EventArgs e)
        {
        try
            {
            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            int ExamCycleId = Convert.ToInt32(ddlExamCycle.SelectedValue);
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
            using (var context = new EConnectContext())
                {
                ListItem lst = new ListItem("--Select One--", "0");
                if (courseId > 0)
                    {
                    var courses = (from s in context.Exams
                                   join c in context.CourseExamApplications
                                       on s.ID equals c.ExamID
                                   where s.CourseID == courseId && s.ExaminationCycleID == ExamCycleId && s.ExamYear == examYear
                                   select new { ValueField = s.ID, TextField = s.Name }).Distinct();
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlExamName, courses, lst);
                    ddlExamName_SelectedIndexChanged(ddlExamName, EventArgs.Empty);


                    }
                else
                    {
                    ddlExamName.Items.Clear();
                    ddlExamName.Items.Insert(0, lst);
                    ddlExamName.SelectedValue = "0";
                    ddlExamName_SelectedIndexChanged(ddlExamName, EventArgs.Empty);
                    }
                }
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


            BreadCrumb1.Render();
            warning.Text = "";
            ddlCourseCategry.SelectedValue = "0";
            ddlCourseName.SelectedValue = "0";
            ddlAppType.SelectedValue = "0";
            ddlExamCycle.SelectedValue = "0";
            ddlExamName.SelectedValue = "0";
            ddlExamYear.SelectedValue = "0";
            ddlDownloadType.SelectedValue = "0";
            chkbatchlist.Items.Clear();
            chkbatchlist.DataBind();
            divbatches.Style.Remove("overflow");
            divbatches.Style.Remove("width");
            divbatches.Style.Remove("height");
            if ((loginUserType != UserType.RegionalCenter) && (loginUserType != UserType.ExternalRegionalCenter))
                {
                ddlRc.SelectedValue = "0";
                }


            IsFolderCreated = false;
            TotalPhotos = 0;
            PhotosPerZip = 0;
            DirectoryName = "";
            TotalZips = 0;


            NewPhotosCount = 0;
            ExistingPhotosCount = 0;
            DeletedPhotosCount = 0;
            DeletedPhotosFilePath = "";


            FolderCreationDate = "";
            ExpectedPhotoCount = 0;


            pnlDownloadOptions.Visible = false;  
            lblImageDetailsCount.Visible = false;
            lblImageDetailsCount.Text = "";
            lblMissingPhotoWarning.Text = "";  



            rptZipFiles.DataSource = null;
            rptZipFiles.DataBind();
            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        }

    protected void ddlExamName_SelectedIndexChanged(object sender, EventArgs e)
        {
        BreadCrumb1.Render();
        try
            {

            Int32 examID = Convert.ToInt32(ddlExamName.SelectedValue);
            Int32 courseID = Convert.ToInt32(ddlCourseName.SelectedValue);
            Int32 paymentPendingID = Convert.ToInt32(enmPaymentStatus.Pending);
            using (EConnectContext context = new EConnectContext())
                {




                var pht1 = context.CourseExamApplications.Where(a => a.ExamID == examID && a.CourseID == courseID && a.FinalSubmitted == true && a.PaymentStatusID != paymentPendingID);
                int count = pht1.Count();
                if (count > 0)
                    {
                    lblImageDetailsCount.Visible = true;
                    lblImageDetailsCount.Text = "Total Number Of Candidate Photographs: " + pht1.Count();
                    }
                };

            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        }
    protected void ddlBatch_SelectedIndexChanged(object sender, EventArgs e)
        {
        try
            {

            List<Int32> Batches = new List<Int32>();
            foreach (ListItem chk in chkbatchlist.Items)
                {
                if (chk.Selected)
                    Batches.Add(Convert.ToInt32(chk.Value));
                }
            ListItem lst = new ListItem("--Select One--", "0");
            using (EConnectContext context = new EConnectContext())
                {
                var applCount = (from p in context.BatchItems
                                 where Batches.Contains(p.BatchID)
                                 select p).Count();

                };
            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        }
    protected void btnView_Click(object sender, EventArgs e)
        {
        try
            {

            IsFolderCreated = false;
            TotalPhotos = 0;
            PhotosPerZip = 0;
            DirectoryName = "";
            TotalZips = 0;

            pnlDownloadOptions.Visible = false;


            string con = ConfigurationManager.AppSettings["SqlConnectionString"].ToString();


            Int32 applType = Convert.ToInt32(ddlAppType.SelectedValue);
            using (EConnectContext context = new EConnectContext())
                {
                context.Database.CommandTimeout = 8000;
                Int32 applTypeID = Convert.ToInt32(ddlAppType.SelectedValue);
                Int32 examID = Convert.ToInt32(ddlExamName.SelectedValue);
                Int32 completed = Convert.ToInt32(enmBatchStatus.Completed);
                Int32 courseID = Convert.ToInt32(ddlCourseName.SelectedValue);
                Int32 regionalCenterID = Convert.ToInt32(ddlRc.SelectedValue);
                Int32 paymentPendingID = Convert.ToInt32(enmPaymentStatus.Pending);
                //
                List<Int32> Batches = new List<Int32>();
                if (chkbatchlist.Items.Count > 0)
                    {
                    foreach (ListItem chk in chkbatchlist.Items)
                        {
                        if (chk.Selected)
                            Batches.Add(Convert.ToInt32(chk.Value));
                        }
                    if (Batches.Count <= 0)
                        {
                        ShowAlert("Please select atleast one batch.", true);
                        return;
                        }

                    }
                else
                    {
                    if (ddlRc.SelectedValue != "0")
                        {
                        Batches = context.Batchs.Where(b => b.ApplicationTypeID == applTypeID && b.ExamID == examID && b.StatusID == completed && b.RegionalCenterID == regionalCenterID).Select(a => a.ID).ToList();
                        }
                    else
                        {
                        Batches = context.Batchs.Where(b => b.ApplicationTypeID == applTypeID && b.ExamID == examID && b.StatusID == completed).Select(a => a.ID).ToList();
                        }

                    }
                String directoryName = ddlExamName.SelectedItem.Text.Replace(" ", "").Replace(",", "") + "_" + context.Courses.Where(s => s.ID == courseID).FirstOrDefault().Code.ToUpper();
                if (ddlRc.SelectedValue != "0")
                    directoryName = ddlRc.SelectedItem.Text.Replace("/", "_") + "_" + directoryName + "_" + ddlNameFormat.SelectedItem;
                else
                    directoryName = "NIELIT_Regional_Centers_" + directoryName + "_" + ddlNameFormat.SelectedItem;

                string currentPhotoName = "";  
                var IsBatchProcessable = context.Exams.Find(examID).IsBatchProcessable;


                int existingPhotoCount = 0;
                string fullDirectoryPath = "";
                bool folderAlreadyExists = false;

                using (SqlConnection conn = new SqlConnection(con))
                    {

                    SqlCommand cmd1 = new SqlCommand("Downloadimages_course");
                    cmd1.CommandType = CommandType.StoredProcedure;
                    cmd1.Connection = conn;

                    cmd1.Parameters.AddWithValue("@ApplTypeID", applTypeID);
                    cmd1.Parameters.AddWithValue("@ExamID", examID);
                    cmd1.Parameters.AddWithValue("@Completed", 3);
                    cmd1.Parameters.AddWithValue("@CourseID", courseID);
                    cmd1.Parameters.AddWithValue("@RegionalCenterID", regionalCenterID);
                    cmd1.Parameters.AddWithValue("@IsBatchprocessable", IsBatchProcessable);
                    cmd1.Parameters.AddWithValue("@Whetherfinalsubmitted", 1);

                    conn.Open();

                    SqlDataReader reader = cmd1.ExecuteReader();

                    if (reader.HasRows)
                        {
                        directoryName = directoryName + "_Photo";
                        fullDirectoryPath = Server.MapPath("~/Download/" + directoryName);


                        if (Directory.Exists(fullDirectoryPath))
                            {
                            string[] existingFiles = Directory.GetFiles(fullDirectoryPath, "*.jpg");
                            existingPhotoCount = existingFiles.Length;
                            folderAlreadyExists = true;


                            warning.Text = "Folder already exists with " + existingPhotoCount + " photos. Checking if we need to add more...";
                            }
                        else
                            {

                            System.IO.Directory.CreateDirectory(fullDirectoryPath);
                            }


                        HashSet<string> dbPhotoNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Dictionary<string, byte[]> dbPhotoData = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

                        int totalPhotosFromDB = 0;
                        int photosSkipped = 0;  

                        while (reader.Read())
                            {
                            totalPhotosFromDB++;  


                            byte[] photoData = reader["Photo"] as byte[];
                            if (photoData == null || photoData.Length == 0)
                                {
                                photosSkipped++;
                                continue;
                                }


                            if (ddlNameFormat.SelectedValue == "1")
                                {
                                currentPhotoName = reader["Number"].ToString();
                                }
                            else
                                {
                                if (String.IsNullOrEmpty(reader["Roll_Number"].ToString()))
                                    {
                                    currentPhotoName = reader["Number"].ToString();
                                    }
                                else
                                    {
                                    currentPhotoName = reader["Roll_Number"].ToString();
                                    }
                                }


                            if (string.IsNullOrEmpty(currentPhotoName) || string.IsNullOrEmpty(currentPhotoName.Trim()))
                                {
                                photosSkipped++;
                                continue;
                                }


                            if (!dbPhotoNames.Contains(currentPhotoName))
                                {
                                dbPhotoNames.Add(currentPhotoName);
                                dbPhotoData[currentPhotoName] = photoData;
                                }
                            }


                        reader.Close();


                        List<string> newPhotos = new List<string>();
                        List<string> existingPhotos = new List<string>();
                        List<string> deletedPhotos = new List<string>();

                        if (folderAlreadyExists)
                            {

                            HashSet<string> folderPhotoNames = GetPhotoNamesFromFolder(fullDirectoryPath);


                            CategorizePhotos(dbPhotoNames, folderPhotoNames, out newPhotos, out existingPhotos, out deletedPhotos);
                            }
                        else
                            {

                            newPhotos.AddRange(dbPhotoNames);
                            }


                        int photosAdded = 0;
                        foreach (string photoName in newPhotos)
                            {
                            if (dbPhotoData.ContainsKey(photoName))
                                {
                                string photoPath = fullDirectoryPath + "/" + photoName + ".jpg";
                                FileStream fs = null;
                                BinaryWriter bw = null;
                                try
                                    {
                                    fs = File.Create(photoPath);
                                    bw = new BinaryWriter(fs);
                                    bw.Write(dbPhotoData[photoName]);
                                    bw.Flush();
                                    fs.Flush();
                                    photosAdded++;
                                    }
                                catch (Exception photoEx)
                                    {
                                    // Log or handle photo write error
                                    photosSkipped++;
                                    }
                                finally
                                    {
                                    // Ensure proper cleanup of file handles
                                    if (bw != null)
                                        {
                                        try { bw.Close(); bw.Dispose(); } catch { }
                                        }
                                    if (fs != null)
                                        {
                                        try { fs.Close(); fs.Dispose(); } catch { }
                                        }
                                    }
                                }
                            }


                        string[] finalFiles = Directory.GetFiles(fullDirectoryPath, "*.jpg");
                        int finalPhotoCount = finalFiles.Length;


                        IsFolderCreated = true;
                        TotalPhotos = finalPhotoCount;
                        DirectoryName = directoryName;


                        NewPhotosCount = newPhotos.Count;
                        ExistingPhotosCount = existingPhotos.Count;
                        DeletedPhotosCount = deletedPhotos.Count;


                        int displayedTotal = totalPhotosFromDB;  


                        if (!string.IsNullOrEmpty(lblImageDetailsCount.Text))
                            {

                            string labelText = lblImageDetailsCount.Text;
                            string[] parts = labelText.Split(':');
                            if (parts.Length > 1)
                                {
                                int extractedCount = 0;
                                if (int.TryParse(parts[1].Trim(), out extractedCount))
                                    {
                                    displayedTotal = extractedCount;  
                                    }
                                }
                            }

                        if (displayedTotal != finalPhotoCount)
                            {

                            lblMissingPhotoWarning.Text = "NOTE: If some photos are missing, they are either not available in the database or have NULL values.";
                            }
                        else
                            {
                            lblMissingPhotoWarning.Text = "";  
                            }



                        if (folderAlreadyExists)
                            {
                            if (photosAdded > 0)
                                {

                                string msg = "Folder updated! Had " + existingPhotoCount + " photos, added " + photosAdded + " new photos. Total photos: " + finalPhotoCount;
                                if (photosSkipped > 0)
                                    {
                                    msg += "<br/><br/><span style='color: #d9534f; font-weight: bold; font-size: 14px;'>WARNING: " + photosSkipped + " PHOTOS ARE MISSING IN DATABASE!</span>";
                                    msg += "<br/><span style='color: #856404;'>Database has " + totalPhotosFromDB + " records, but " + photosSkipped + " records have NULL or empty photo data.</span>";
                                    msg += "<br/><span style='color: #856404;'>Only " + finalPhotoCount + " valid photos were saved to folder.</span>";
                                    warning.Text = "WARNING: " + photosSkipped + " photos are MISSING/NULL in database!";
                                    }
                                else
                                    {
                                    warning.Text = "";
                                    }

                                }
                            else if (existingPhotoCount == totalPhotosFromDB - photosSkipped)
                                {

                                string msg = "Folder already contains all " + finalPhotoCount + " photos. Ready to create ZIP files.";
                                if (photosSkipped > 0)
                                    {
                                    msg += "<br/><br/><span style='color: #d9534f; font-weight: bold; font-size: 14px;'>WARNING: " + photosSkipped + " PHOTOS ARE MISSING IN DATABASE!</span>";
                                    msg += "<br/><span style='color: #856404;'>Database has " + totalPhotosFromDB + " records, but " + photosSkipped + " records have NULL or empty photo data.</span>";
                                    msg += "<br/><span style='color: #856404;'>Only " + finalPhotoCount + " valid photos are available.</span>";
                                    warning.Text = "WARNING: " + photosSkipped + " photos are MISSING/NULL in database!";
                                    }
                                else
                                    {
                                    warning.Text = "";
                                    }

                                }
                            else if (existingPhotoCount > totalPhotosFromDB - photosSkipped)
                                {

                                string msg = "Folder has " + finalPhotoCount + " photos (more than current selection of " + (totalPhotosFromDB - photosSkipped) + "). Using all existing photos.";
                                if (photosSkipped > 0)
                                    {
                                    msg += "<br/><br/><span style='color: #d9534f; font-weight: bold; font-size: 14px;'>WARNING: " + photosSkipped + " PHOTOS ARE MISSING IN DATABASE!</span>";
                                    msg += "<br/><span style='color: #856404;'>Database has " + totalPhotosFromDB + " records, but " + photosSkipped + " records have NULL or empty photo data.</span>";
                                    warning.Text = "WARNING: " + photosSkipped + " photos are MISSING/NULL in database!";
                                    }
                                else
                                    {
                                    warning.Text = "";
                                    }

                                }
                            else
                                {

                                string msg = "Folder updated with photos. Total photos: " + finalPhotoCount;
                                if (photosSkipped > 0)
                                    {
                                    msg += "<br/><br/><span style='color: #d9534f; font-weight: bold; font-size: 14px;'>WARNING: " + photosSkipped + " PHOTOS ARE MISSING IN DATABASE!</span>";
                                    msg += "<br/><span style='color: #856404;'>Database has " + totalPhotosFromDB + " records, but " + photosSkipped + " records have NULL or empty photo data.</span>";
                                    msg += "<br/><span style='color: #856404;'>Only " + finalPhotoCount + " valid photos were saved to folder.</span>";
                                    warning.Text = "WARNING: " + photosSkipped + " photos are MISSING/NULL in database!";
                                    }
                                else
                                    {
                                    warning.Text = "";
                                    }

                                }
                            }
                        else
                            {

                            string msg = "Successfully created folder with " + finalPhotoCount + " photos!";
                            if (photosSkipped > 0)
                                {

                                msg += "<br/><br/><span style='color: #d9534f; font-weight: bold; font-size: 14px;'>WARNING: " + photosSkipped + " PHOTOS ARE MISSING IN DATABASE!</span>";
                                msg += "<br/><span style='color: #856404;'>Database has " + totalPhotosFromDB + " records, but " + photosSkipped + " records have NULL or empty photo data.</span>";
                                msg += "<br/><span style='color: #856404;'>Only " + finalPhotoCount + " valid photos were saved to folder.</span>";
                                warning.Text = "WARNING: " + photosSkipped + " photos are MISSING/NULL in database!";
                                }
                            else
                                {
                                warning.Text = "";
                                }

                            }



                        const long MAX_ZIP_SIZE_BYTES = 314572800;  
                        long avgPhotoSize = CalculateAveragePhotoSize(fullDirectoryPath);
                        int photosPerZip = (int)(MAX_ZIP_SIZE_BYTES / avgPhotoSize);


                        if (photosPerZip < 1) photosPerZip = 1;
                        if (photosPerZip > 10000) photosPerZip = 10000;


                        int totalZips = (int)Math.Ceiling((double)finalPhotoCount / photosPerZip);


                        PhotosPerZip = photosPerZip;
                        TotalZips = totalZips;

                        // FAST DOWNLOAD FIX: Store CURRENT date/time when Download Photos completes
                        // This ensures Fast Download shows LAST download date, not original folder creation date
                        // (Folder creation date never changes even when you update the folder content)
                        string currentDateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                        FolderCreationDate = currentDateTime;
                        ExpectedPhotoCount = displayedTotal;  

                        // Update folder's last write time to current time (for consistency)
                        Directory.SetLastWriteTime(fullDirectoryPath, DateTime.Now);

                        GenerateZipDownloadLinks(finalPhotoCount, photosPerZip, totalZips);


                        pnlDownloadOptions.Visible = true;
                        lblZipInfo.Text = string.Format("Total ZIP files: {0} (Each ZIP contains approximately {1} photos, ~300MB)", 
                                                       totalZips, photosPerZip);
                        warning.Text = "";


                        }
                    else
                        {
                        ShowAlert("No Data Found!");
                        }
                    };
                };

            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        finally
            {
            btnView.Text = "Download Images";
            }

        }


    protected void btnFastDownload_Click(object sender, EventArgs e)
        {
        try
            {

            warning.Text = "";
            lblMissingPhotoWarning.Text = "";
            pnlDownloadOptions.Visible = false;


            Int32 applTypeID = Convert.ToInt32(ddlAppType.SelectedValue);
            Int32 examID = Convert.ToInt32(ddlExamName.SelectedValue);
            Int32 courseID = Convert.ToInt32(ddlCourseName.SelectedValue);

            string directoryName = "";
            using (var context = new EConnectContext())
                {
                directoryName = ddlExamName.SelectedItem.Text.Replace(" ", "").Replace(",", "") + "_" + context.Courses.Where(s => s.ID == courseID).FirstOrDefault().Code.ToUpper();
                if (ddlRc.SelectedValue != "0")
                    directoryName = ddlRc.SelectedItem.Text.Replace("/", "_") + "_" + directoryName + "_" + ddlNameFormat.SelectedItem;
                else
                    directoryName = "NIELIT_Regional_Centers_" + directoryName + "_" + ddlNameFormat.SelectedItem;
                }

            directoryName = directoryName + "_Photo";
            string fullDirectoryPath = Server.MapPath("~/Download/" + directoryName);


            if (!Directory.Exists(fullDirectoryPath))
                {
                ShowAlert("No photos before. Please click 'Download Photos' button to create the folder first.", true);
                return;
                }


            string[] photoFiles = Directory.GetFiles(fullDirectoryPath, "*.jpg");
            int folderPhotoCount = photoFiles.Length;

            if (folderPhotoCount == 0)
                {
                ShowAlert("No photos before. The folder exists but contains no photos. Please click 'Download Photos' button.", true);
                return;
                }


            int expectedCount = 0;
            if (!string.IsNullOrEmpty(lblImageDetailsCount.Text) && lblImageDetailsCount.Visible)
                {

                string labelText = lblImageDetailsCount.Text;
                string[] parts = labelText.Split(':');
                if (parts.Length > 1)
                    {
                    if (!int.TryParse(parts[1].Trim(), out expectedCount))
                        {
                        ShowAlert("Unable to read photo count from display. Please ensure filters are selected and the red box shows the total count.", true);
                        return;
                        }
                    }
                }
            else
                {

                ShowAlert("Please select all filters first (Course Category, Course Name, Exam Name, etc.) and wait for the red box to display 'Total Number Of Candidate Photographs' before using Fast Download.", true);
                return;
                }


            if (expectedCount == 0)
                {
                ShowAlert("Unable to determine expected photo count. Please select filters and ensure the red box displays the total count.", true);
                return;
                }


            if (folderPhotoCount != expectedCount)
                {
                string msg = string.Format(
                    "Photo count mismatch!<br/>" +
                    "Expected (from database): {0} photos<br/>" +
                    "Found in folder: {1} photos<br/><br/>" +
                    "Please click 'Download Photos' button to sync the folder with the database.",
                    expectedCount, folderPhotoCount);
                ShowAlert(msg, true);
                return;
                }


            DateTime folderCreationDate = Directory.GetCreationTime(fullDirectoryPath);
            string creationDateStr = folderCreationDate.ToString("yyyy-MM-dd HH:mm:ss");


            IsFolderCreated = true;
            TotalPhotos = folderPhotoCount;
            DirectoryName = directoryName;
            FolderCreationDate = creationDateStr;
            ExpectedPhotoCount = expectedCount;


            const long MAX_ZIP_SIZE_BYTES = 314572800;  
            long avgPhotoSize = CalculateAveragePhotoSize(fullDirectoryPath);
            int photosPerZip = (int)(MAX_ZIP_SIZE_BYTES / avgPhotoSize);


            if (photosPerZip < 1) photosPerZip = 1;
            if (photosPerZip > 10000) photosPerZip = 10000;

            int totalZips = (int)Math.Ceiling((double)folderPhotoCount / photosPerZip);


            PhotosPerZip = photosPerZip;
            TotalZips = totalZips;


            GenerateZipDownloadLinks(folderPhotoCount, photosPerZip, totalZips);


            pnlDownloadOptions.Visible = true;
            lblZipInfo.Text = string.Format(
                "Total ZIP files: {0} (Each ZIP contains approximately {1} photos, ~300MB)<br/>" +
                "<span style='color: #28a745; font-size: 11pt;'><b>✔ Fast Download Mode:</b><br/>" +
                "Using existing folder (last downloaded on: <b>{2}</b>)<br/>" +
                "If you need the latest photos, click 'Download Photos' button to refresh from database.</span>",
                totalZips, photosPerZip, creationDateStr);

            warning.Text = "Fast Download: Using existing folder (last updated: " + creationDateStr + ") to avoid database locks.";
            }
        catch (Exception ex)
            {
            ShowAlert("Fast Download Error: " + ex.Message, true);
            }
        }


    protected void ddlDownloadType_SelectedIndexChanged(object sender, EventArgs e)
        {
        try
            {
            BreadCrumb1.Render();
            using (var context = new EConnectContext())
                {
                chkbatchlist.Items.Clear();
                chkbatchlist.DataBind();
                if (ddlDownloadType.SelectedIndex == 1)
                    {
                    Int32 applType = Convert.ToInt32(ddlAppType.SelectedValue);
                    Int32 examID = Convert.ToInt32(ddlExamName.SelectedValue);
                    Int32 completed = Convert.ToInt32(enmBatchStatus.Completed);
                    ListItem lst = new ListItem("--Select One--", "0");
                    var batches = from b in context.Batchs
                                  where b.ApplicationTypeID == applType && b.ExamID == examID && b.StatusID == completed
                                  select new { ValueField = b.ID, TextField = b.Number, RegionalCenterID = b.RegionalCenterID };
                    if (ddlRc.SelectedValue != "0")
                        {
                        Int32 regionalCentreID = Convert.ToInt32(ddlRc.SelectedValue);
                        batches = batches.Where(b => b.RegionalCenterID == regionalCentreID);
                        }
                    EConnect.Utils.Common.ControlUtility.BindListObject(chkbatchlist, batches.ToList());
                    if (chkbatchlist.Items.Count <= 0)
                        {
                        ShowAlert("Batches does not exist in this category.", true);
                        ddlDownloadType.SelectedIndex = 0;
                        return;
                        }
                    }
                else
                    {
                    divbatches.Style.Remove("overflow");
                    divbatches.Style.Remove("width");
                    divbatches.Style.Remove("height");
                    }
                chkbatchlist.Visible = (chkbatchlist.Items.Count > 0);
                if (chkbatchlist.Items.Count > 6)
                    {
                    divbatches.Style.Add("overflow", "scroll");
                    divbatches.Style.Add("width", "750px");
                    divbatches.Style.Add("height", "90px");
                    chkbatchlist.RepeatColumns = 10;
                    }
                }
            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        }

    public void ZippedFile(string directoryName)
        {

        string p = Server.MapPath("~/download/" + directoryName);
        if (Directory.Exists(p))
            {
            using (ZipFile zipFile = new ZipFile())
                {
                zipFile.AddDirectory(Server.MapPath("~/Download/" + directoryName));
                Response.Clear();
                zipFile.CompressionMethod = CompressionMethod.None;
                zipFile.CompressionLevel = Ionic.Zlib.CompressionLevel.None;
                Response.ContentType = "application/zip";
                Response.AddHeader("content-disposition", "filename=" + directoryName + ".zip");
                zipFile.Save(Response.OutputStream);
                };

            }
        else
            {
            ShowAlert("Data not available for this category.", true);
            return;
            }
        }


    private bool CheckFolderAndCountPhotos(string directoryName, out int photoCount)
        {
        photoCount = 0;
        try
            {
            string fullPath = Server.MapPath("~/Download/" + directoryName);
            if (Directory.Exists(fullPath))
                {
                string[] photoFiles = Directory.GetFiles(fullPath, "*.jpg");
                photoCount = photoFiles.Length;
                return true;
                }
            return false;
            }
        catch (Exception ex)
            {
            // If any error occurs, treat as folder doesn't exist
            return false;
            }
        }
    
    private void CreateBatchZipFileForSubset(string directoryName, int zipNumber, int totalZips, 
                                             string[] photoFiles, int startIndex, int endIndex, string zipPrefix)
        {
        try
            {

            if (startIndex < 0 || startIndex >= photoFiles.Length)
                {
                throw new Exception("Invalid start index: " + startIndex);
                }


            if (endIndex >= photoFiles.Length)
                {
                endIndex = photoFiles.Length - 1;
                }


            string zipFileName = string.Format("Download_{0}_out_of_{1}.zip", zipNumber, totalZips);

            // Use GUID to create unique temp file name to prevent file locking conflicts
            string uniqueTempFileName = "Temp_" + Guid.NewGuid().ToString("N") + "_" + zipFileName;
            string tempZipPath = Server.MapPath("~/Download/" + uniqueTempFileName);

            try
                {

                using (ZipFile zipFile = new ZipFile())
                    {

                    for (int i = startIndex; i <= endIndex; i++)
                        {
                        string photoPath = photoFiles[i];
                        zipFile.AddFile(photoPath, "");
                        }


                    zipFile.CompressionMethod = CompressionMethod.Deflate;
                    zipFile.CompressionLevel = Ionic.Zlib.CompressionLevel.BestSpeed;

                    zipFile.Save(tempZipPath);
                    }


                FileInfo fileInfo = new FileInfo(tempZipPath);
                long fileSize = fileInfo.Length;


                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();
                Response.Buffer = false; 
                Response.ContentType = "application/zip";


                Response.AppendHeader("Content-Disposition", "attachment; filename=\"" + zipFileName + "\"");
                Response.AppendHeader("Content-Length", fileSize.ToString());
                Response.AppendHeader("Accept-Ranges", "bytes"); 


                const int bufferSize = 65536; 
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


                if (File.Exists(tempZipPath))
                    {
                    try
                        {
                        File.Delete(tempZipPath);
                        }
                    catch
                        {

                        }
                    }


                HttpContext.Current.ApplicationInstance.CompleteRequest();
                }
            catch (Exception ex)
                {
                // Clean up temp file with retry logic
                SafeDeleteTempFile(tempZipPath);
                throw new Exception("Error creating ZIP file: " + ex.Message, ex);
                }
            }
        catch (Exception ex)
            {
            throw new Exception("Error creating ZIP file: " + ex.Message, ex);
            }
        }

    private void CreateBatchZipFile(string directoryName, int zipNumber, int totalZips, int startIndex, int endIndex)
        {
        try
            {
            string fullPath = Server.MapPath("~/Download/" + directoryName);

            if (!Directory.Exists(fullPath))
                {
                throw new Exception("Photo folder not found: " + directoryName);
                }


            string[] allPhotoFiles = Directory.GetFiles(fullPath, "*.jpg");
            Array.Sort(allPhotoFiles);

            if (allPhotoFiles.Length == 0)
                {
                throw new Exception("No photos found in folder: " + directoryName);
                }


            if (startIndex < 0 || startIndex >= allPhotoFiles.Length)
                {
                throw new Exception("Invalid start index: " + startIndex);
                }


            if (endIndex >= allPhotoFiles.Length)
                {
                endIndex = allPhotoFiles.Length - 1;
                }

            string zipFileName = string.Format("Download_{0}_out_of_{1}.zip", zipNumber, totalZips);


            string tempZipPath = Server.MapPath("~/Download/Temp_" + zipFileName);

            try
                {

                using (ZipFile zipFile = new ZipFile())
                    {

                    for (int i = startIndex; i <= endIndex; i++)
                        {
                        string photoPath = allPhotoFiles[i];
                        zipFile.AddFile(photoPath, "");
                        }

                    zipFile.CompressionMethod = CompressionMethod.Deflate;
                    zipFile.CompressionLevel = Ionic.Zlib.CompressionLevel.BestSpeed;


                    zipFile.Save(tempZipPath);
                    }


                FileInfo fileInfo = new FileInfo(tempZipPath);
                long fileSize = fileInfo.Length;


                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();
                Response.Buffer = false; 
                Response.ContentType = "application/zip";


                Response.AppendHeader("Content-Disposition", "attachment; filename=\"" + zipFileName + "\"");
                Response.AppendHeader("Content-Length", fileSize.ToString());
                Response.AppendHeader("Accept-Ranges", "bytes"); 

                const int bufferSize = 65536; 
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


                // Clean up temp file with retry logic (CreateBatchZipFile success path)
                SafeDeleteTempFile(tempZipPath);


                HttpContext.Current.ApplicationInstance.CompleteRequest();
                }
            catch (Exception ex)
                {
                // Clean up temp file with retry logic (CreateBatchZipFile error path)
                SafeDeleteTempFile(tempZipPath);
                throw new Exception("Error creating batch ZIP file: " + ex.Message, ex);
                }
            }
        catch (Exception ex)
            {
            throw new Exception("Error creating batch ZIP file: " + ex.Message, ex);
            }
        }

    private void GenerateZipDownloadLinks(int totalPhotos, int photosPerZip, int totalZips)
        {
        var zipList = new List<object>();


        for (int zipNum = 1; zipNum <= totalZips; zipNum++)
            {
            int startPhoto = (zipNum - 1) * photosPerZip + 1;
            int endPhoto = Math.Min(zipNum * photosPerZip, totalPhotos);
            int photosInThisZip = endPhoto - startPhoto + 1;
            int sizeMB = Math.Min(300, (int)Math.Ceiling(photosInThisZip * 200.0 / 1024));

            zipList.Add(new
                {
                IsHeader = false,
                HeaderText = "",
                ZipNumber = zipNum,
                FileName = string.Format("Download_{0}_out_of_{1}.zip", zipNum, totalZips),
                StartPhoto = startPhoto,
                EndPhoto = endPhoto,
                SizeMB = sizeMB,
                IsNewPhoto = false,
                IsDeletedLink = false
                });
            }

        rptZipFiles.DataSource = zipList;
        rptZipFiles.DataBind();
        }

    protected void lnkDownloadZip_Click(object sender, EventArgs e)
        {
        try
            {
            LinkButton lnk = (LinkButton)sender;
            string[] args = lnk.CommandArgument.Split('|');
            int zipNumber = int.Parse(args[0]);
            bool isNewPhoto = bool.Parse(args[1]);


            if (string.IsNullOrEmpty(DirectoryName) || TotalPhotos <= 0 || PhotosPerZip <= 0)
                {
                ShowAlert("Invalid state. Please start the download process again.", true);
                return;
                }

            string fullPath = Server.MapPath("~/Download/" + DirectoryName);

            if (!Directory.Exists(fullPath))
                {
                ShowAlert("Photo folder not found. Please create the folder first.", true);
                return;
                }


            string[] allPhotoFiles = Directory.GetFiles(fullPath, "*.jpg");
            Array.Sort(allPhotoFiles);

            if (allPhotoFiles.Length == 0)
                {
                ShowAlert("No photos found in folder.", true);
                return;
                }


            string[] targetPhotoFiles = allPhotoFiles;
            int totalCount = allPhotoFiles.Length;
            string zipPrefix = "";


            int startIndex = (zipNumber - 1) * PhotosPerZip;
            int endIndex = Math.Min(startIndex + PhotosPerZip - 1, targetPhotoFiles.Length - 1);


            if (startIndex >= targetPhotoFiles.Length)
                {
                ShowAlert(string.Format("ZIP file {0} is beyond the available photos.", zipNumber), true);
                return;
                }


            int totalZipsForThisType = (int)Math.Ceiling((double)totalCount / PhotosPerZip);
            CreateBatchZipFileForSubset(DirectoryName, zipNumber, totalZipsForThisType, targetPhotoFiles, startIndex, endIndex, zipPrefix);
            }
        catch (Exception ex)
            {
            ShowAlert("Error downloading ZIP file: " + ex.Message, true);
            }
        }

    private long CalculateAveragePhotoSize(string folderPath)
        {
        try
            {
            string[] photoFiles = Directory.GetFiles(folderPath, "*.jpg");
            if (photoFiles.Length == 0)
                return 200000;  

            long totalSize = 0;
            int sampledFiles = 0;
            int maxSample = Math.Min(photoFiles.Length, 100);  


            int step = photoFiles.Length / maxSample;
            if (step == 0) step = 1;

            for (int i = 0; i < photoFiles.Length; i += step)
                {
                FileInfo fi = new FileInfo(photoFiles[i]);
                totalSize += fi.Length;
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

    private HashSet<string> GetPhotoNamesFromFolder(string folderPath)
        {

        HashSet<string> photoNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
            {
            if (!Directory.Exists(folderPath))
                return photoNames;  

            string[] photoFiles = Directory.GetFiles(folderPath, "*.jpg");
            foreach (string filePath in photoFiles)
                {
                string fileName = Path.GetFileNameWithoutExtension(filePath);

                if (!string.IsNullOrEmpty(fileName) && !string.IsNullOrEmpty(fileName.Trim()))
                    {
                    photoNames.Add(fileName);
                    }
                }
            }
        catch (Exception ex)
            {

            warning.Text = "Warning: Error scanning folder - " + ex.Message;
            }

        return photoNames;
        }

    private void CategorizePhotos(
        HashSet<string> dbPhotoNames, 
        HashSet<string> folderPhotoNames,
        out List<string> newPhotos,
        out List<string> existingPhotos,
        out List<string> deletedPhotos)
        {
        newPhotos = new List<string>();
        existingPhotos = new List<string>();
        deletedPhotos = new List<string>();


        foreach (string dbPhoto in dbPhotoNames)
            {
            if (!folderPhotoNames.Contains(dbPhoto))
                {
                newPhotos.Add(dbPhoto);
                }
            else
                {
                existingPhotos.Add(dbPhoto);
                }
            }


        foreach (string folderPhoto in folderPhotoNames)
            {
            if (!dbPhotoNames.Contains(folderPhoto))
                {
                deletedPhotos.Add(folderPhoto);
                }
            }
        }
    
    protected void rptZipFiles_ItemCommand(object source, RepeaterCommandEventArgs e)
    {

    }

    // Helper method to safely delete temp files with retry logic
    private void SafeDeleteTempFile(string filePath, int maxRetries = 3, int delayMs = 100)
        {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return;

        for (int i = 0; i < maxRetries; i++)
            {
            try
                {
                File.Delete(filePath);
                return; // Success
                }
            catch (IOException)
                {
                if (i == maxRetries - 1)
                    {
                    // Log error but don't throw - temp file cleanup failure shouldn't break the download
                    // The file will be cleaned up later by Windows or manual cleanup
                    }
                else
                    {
                    System.Threading.Thread.Sleep(delayMs);
                    }
                }
            catch
                {
                // Other exceptions - just return
                return;
                }
            }
        }
}