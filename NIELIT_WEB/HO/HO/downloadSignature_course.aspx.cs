using System;
using System.Collections.Generic;
using System.Linq;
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

public partial class HO_downloadSignature_course : BasePage
    {
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 courseTypeCertificateExam = Convert.ToInt32(enmCourseType.CertificationCourse);
    Int32 currentRoleId = 0;


    private const long MAX_ZIP_SIZE_BYTES = 314572800; // 300MB

    private bool IsFolderCreated
        {
        get { return Convert.ToBoolean(hdnFolderCreated.Value == "" ? "false" : hdnFolderCreated.Value); }
        set { hdnFolderCreated.Value = value.ToString(); }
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


    protected void Page_Load(object sender, EventArgs e)
        {
        Lblerror.Text = "";
        Lblerror.Visible = false;
        ddlRc.Enabled = false;
        ddlDownloadType.Enabled = false;
        try
            {
            if (IsSessionAlive() == false)
                Response.Redirect("../Index.aspx");
            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            if (!UserManager.HasRight(currentRoleId, enmRight.View))
                {
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
                }
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);
            if (loginUserType == UserType.RegionalCenter || loginUserType == UserType.HeadOffice || loginUserType == UserType.Admin || loginUserType == UserType.ExternalAdmin)
                {
                if (!IsPostBack)
                    {
                    BindCourseCategory();
                    BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Candidate Signatures", "#", ""));
                    }
                }
            else
                {
                BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Candidate Signatures", "#", ""));
                btnView.Visible = false;
                btnReset.Visible = false;
                Lblerror.Text = "You can not download candidate signatures.";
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


            pnlDownloadOptions.Visible = false;
            lblImageDetailsCount.Visible = false;
            lblImageDetailsCount.Text = "";
            lblMissingPhotoWarning.Text = "";

            // Clear ZIP file repeater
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



                var pht1 = context.CourseExamApplications.AsNoTracking().Where(a => a.ExamID == examID && a.CourseID == courseID && a.FinalSubmitted == true && a.PaymentStatusID != paymentPendingID);
                int count = pht1.Count();
                if (count > 0)
                    {
                    lblImageDetailsCount.Visible = true;
                    lblImageDetailsCount.Text = "Total Number Of Candidate Signatures: " + pht1.Count();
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

                string photoName = "";
                var IsBatchProcessable = context.Exams.Find(examID).IsBatchProcessable;


                Dictionary<string, byte[]> signaturesDict = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                int totalSignaturesFromDB = 0;

                using (SqlConnection conn = new SqlConnection(con))
                    {

                    SqlCommand cmd1 = new SqlCommand("DownloadSign_course");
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


                    // foreach (var photo in photos)
                    if (reader.HasRows)
                        {
                        directoryName = directoryName + "_Sign";

                        // ===== NEW: Load all signatures into Dictionary first =====
                        while (reader.Read())
                            {
                            if (ddlNameFormat.SelectedValue == "1")
                                {
                                photoName = reader["Number"].ToString();
                                }
                            else
                                {
                                if (String.IsNullOrEmpty(reader["Roll_Number"].ToString()))
                                    {
                                    photoName = reader["Number"].ToString();
                                    }
                                else
                                    {
                                    photoName = reader["Roll_Number"].ToString();
                                    }
                                }

                            byte[] photoData = reader["Signature"] as byte[];
                            if (photoData != null && !string.IsNullOrEmpty(photoName))
                                {
                                // Store in dictionary (key = filename without extension)
                                if (!signaturesDict.ContainsKey(photoName))
                                    {
                                    signaturesDict.Add(photoName, photoData);
                                    totalSignaturesFromDB++;
                                    }
                                }
                            }

                        reader.Close();
                        }
                    else
                        {
                        ShowAlert("No Data Found!");
                        return;
                        }
                    };


                string fullPath = Server.MapPath("~/Download/" + directoryName);

                if (Directory.Exists(fullPath))
                    {

                    HashSet<string> folderPhotos = GetPhotoNamesFromFolder(fullPath);
                    HashSet<string> dbPhotos = new HashSet<string>(signaturesDict.Keys, StringComparer.OrdinalIgnoreCase);

                    List<string> newPhotos, existingPhotos, deletedPhotos;
                    CategorizePhotos(dbPhotos, folderPhotos, out newPhotos, out existingPhotos, out deletedPhotos);


                    NewPhotosCount = newPhotos.Count;
                    ExistingPhotosCount = existingPhotos.Count;
                    DeletedPhotosCount = deletedPhotos.Count;


                    foreach (var signEntry in signaturesDict)
                        {
                        if (newPhotos.Contains(signEntry.Key))
                            {

                            string filePath = Path.Combine(fullPath, signEntry.Key + ".jpg");
                            File.WriteAllBytes(filePath, signEntry.Value);
                            }

                        }

                    warning.Text = string.Format("Smart Sync: {0} existing, {1} new, {2} orphaned signatures.", 
                        existingPhotos.Count, newPhotos.Count, deletedPhotos.Count);
                    }
                else
                    {

                    System.IO.Directory.CreateDirectory(fullPath);

                    foreach (var signEntry in signaturesDict)
                        {
                        string filePath = Path.Combine(fullPath, signEntry.Key + ".jpg");
                        File.WriteAllBytes(filePath, signEntry.Value);
                        }

                    NewPhotosCount = signaturesDict.Count;
                    ExistingPhotosCount = 0;
                    DeletedPhotosCount = 0;

                    warning.Text = string.Format("Created new folder with {0} signatures.", signaturesDict.Count);
                    }


                int avgPhotoSize = CalculateAveragePhotoSize(fullPath);
                int photosPerZip = (int)(MAX_ZIP_SIZE_BYTES / avgPhotoSize);


                if (photosPerZip < 1) photosPerZip = 1;
                if (photosPerZip > 10000) photosPerZip = 10000;


                string[] allFiles = Directory.GetFiles(fullPath, "*.jpg");
                int totalPhotos = allFiles.Length;
                int totalZips = (int)Math.Ceiling((double)totalPhotos / photosPerZip);


                IsFolderCreated = true;
                TotalPhotos = totalPhotos;
                PhotosPerZip = photosPerZip;
                DirectoryName = directoryName;
                TotalZips = totalZips;


                GenerateZipDownloadLinks(totalPhotos, photosPerZip, totalZips);


                pnlDownloadOptions.Visible = true;
                lblZipInfo.Text = string.Format("Total: {0} signatures split into {1} ZIP files (~300MB each)", 
                    totalPhotos, totalZips);


                lblImageDetailsCount.Visible = true;
                lblImageDetailsCount.Text = string.Format("Total Number Of Candidate Signatures: {0}", totalSignaturesFromDB);

                };
            }
        catch (Exception ex)
            {
            ShowAlert(ex.Message, true);
            }
        finally
            {
            btnView.Text = "Download Signatures";
            }

        }



    private int CalculateAveragePhotoSize(string directoryPath)
        {
        try
            {
            string[] allFiles = Directory.GetFiles(directoryPath, "*.jpg");

            if (allFiles.Length == 0)
                return 200 * 1024; // Default 200KB

            int sampleSize = Math.Min(100, allFiles.Length);
            Random random = new Random();
            long totalSize = 0;

            for (int i = 0; i < sampleSize; i++)
                {
                int randomIndex = random.Next(allFiles.Length);
                FileInfo fileInfo = new FileInfo(allFiles[randomIndex]);
                totalSize += fileInfo.Length;
                }

            int avgSize = (int)(totalSize / sampleSize);

            if (avgSize < 50 * 1024) avgSize = 50 * 1024;
            if (avgSize > 5 * 1024 * 1024) avgSize = 5 * 1024 * 1024;

            return avgSize;
            }
        catch
            {
            return 200 * 1024;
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


    private HashSet<string> GetPhotoNamesFromFolder(string folderPath)
        {
        HashSet<string> photoNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(folderPath))
            {
            string[] files = Directory.GetFiles(folderPath, "*.jpg");
            foreach (string filePath in files)
                {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                photoNames.Add(fileName);
                }
            }

        return photoNames;
        }


    private void CategorizePhotos(HashSet<string> dbPhotoNames, HashSet<string> folderPhotoNames,
        out List<string> newPhotos, out List<string> existingPhotos, out List<string> deletedPhotos)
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


    protected void lnkDownloadZip_Click(object sender, EventArgs e)
        {
        try
            {
            LinkButton lnk = (LinkButton)sender;
            string[] args = lnk.CommandArgument.Split('|');
            int zipNumber = int.Parse(args[0]);
            bool isNewPhoto = bool.Parse(args[1]);


            if (string.IsNullOrEmpty(DirectoryName) || TotalPhotos <= 0)
                {
                ShowAlert("Invalid state. Please start download again.", true);
                return;
                }

            string fullPath = Server.MapPath("~/Download/" + DirectoryName);

            if (!Directory.Exists(fullPath))
                {
                ShowAlert("Signature folder not found.", true);
                return;
                }


            string[] allPhotoFiles = Directory.GetFiles(fullPath, "*.jpg");
            Array.Sort(allPhotoFiles);

            if (allPhotoFiles.Length == 0)
                {
                ShowAlert("No signatures found in folder.", true);
                return;
                }


            string[] targetPhotoFiles = allPhotoFiles;
            int totalCount = allPhotoFiles.Length;
            string zipPrefix = "";


            int startIndex = (zipNumber - 1) * PhotosPerZip;
            int endIndex = Math.Min(startIndex + PhotosPerZip - 1, targetPhotoFiles.Length - 1);

            if (startIndex >= targetPhotoFiles.Length)
                {
                ShowAlert(string.Format("ZIP file {0} is beyond available signatures.", zipNumber), true);
                return;
                }


            CreateBatchZipFileForSubset(DirectoryName, zipNumber, TotalZips, 
                targetPhotoFiles, startIndex, endIndex, zipPrefix);
            }
        catch (Exception ex)
            {
            ShowAlert("Error downloading ZIP: " + ex.Message, true);
            }
        }


    private void CreateBatchZipFileForSubset(string directoryName, int zipNumber, int totalZips,
        string[] photoFiles, int startIndex, int endIndex, string zipPrefix)
        {
        try
            {

            if (startIndex < 0 || startIndex >= photoFiles.Length)
                return;

            if (endIndex >= photoFiles.Length)
                {
                endIndex = photoFiles.Length - 1;
                }


            string zipFileName = string.Format("Download_{0}_out_of_{1}.zip", zipNumber, totalZips);


            string tempZipPath = Server.MapPath("~/Download/Temp_" + zipFileName);

            try
                {

                using (ZipFile zipFile = new ZipFile())
                    {
                    for (int i = startIndex; i <= endIndex; i++)
                        {
                        string photoPath = photoFiles[i];
                        string photoFileName = Path.GetFileName(photoPath);
                        zipFile.AddFile(photoPath, "");
                        }

                    zipFile.Save(tempZipPath);
                    }


                Response.Clear();
                Response.ContentType = "application/zip";
                Response.AppendHeader("Content-Disposition", 
                    "attachment; filename=" + zipFileName);
                Response.TransmitFile(tempZipPath);
                Response.Flush();


                if (File.Exists(tempZipPath))
                    {
                    File.Delete(tempZipPath);
                    }

                Response.End();
                }
            catch
                {

                if (File.Exists(tempZipPath))
                    {
                    File.Delete(tempZipPath);
                    }
                throw;
                }
            }
        catch (Exception ex)
            {
            warning.Text = "Error creating ZIP: " + ex.Message;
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


    }