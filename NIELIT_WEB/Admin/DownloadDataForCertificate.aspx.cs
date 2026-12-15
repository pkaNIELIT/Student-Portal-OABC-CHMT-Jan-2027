/* ======================================================================================
   CHANGE LOG  (this file  vs  DownloadDataForCertificate_Original.aspx.cs)
   ======================================================================================
   Purpose of the change : CCC duplicate Photo (LR-P) / Signature (LR-S) / Thumb (LR-T)
                           check using MD5 per Exam_ID, with a ZIP download that keeps
                           duplicate files out of the normal folder.

   CHANGE 1  rblViewMode_SelectedIndexChanged : 6 lines added after the first line.
             When the 3rd tab (ActiveViewIndex == 2) is chosen, the Exam ID dropdown is
             filled by LoadDupExamIds() (only once).
   CHANGE 2  New code block added at the END of the class (all members named *Dup*,
             btnCheckDup_Click, btnDownloadDup_Click, RunDuplicateCheck,
             BuildDuplicateZip, CleanOldDupZips, TryGetDupExamId, SetDupMessage, ...).

   NOT CHANGED (identical to Original):
      - using list, class declaration, fields, Page_Load, every existing method
        (NSQF btnView_Click, NAD btnDwnldNAD_Click / ExportToCSV, Range methods, etc.)
      - No existing line was edited or deleted.

   Database  : run CCC_DuplicateDocumentHash.sql once (new table CCC_Exam_Document_Hash
               + 3 stored procedures). Existing tables are only READ, never modified.
   Setup     : set DupConnName (CHANGE 2) to your Web.config connection-string name.
   ====================================================================================== */
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;
using Ionic.Zip;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Objects;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;


public partial class DownloadDataForCertificate : BasePage
{
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 courseTypeCertificateExam = Convert.ToInt32(enmCourseType.CertificationExam);
    Int32 currentRoleId = 0;
    Int32 loginUserNo = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        Lblerror.Text = "";
        Lblerror.Visible = false;
        lblNoRecord.Text = "";
        lblNoRecord.Visible = false;

        try
        {
            if (IsSessionAlive() == false)
                Response.Redirect("../Index.aspx");
            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);
            if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                //Response.Write("Sorry! You don't have rights  to view this page");
                //Response.End();
            }
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);
            if (loginUserType == UserType.RegionalCenter || loginUserType == UserType.HeadOffice || loginUserType == UserType.Admin || loginUserType == UserType.ExternalAdmin)
            {
                if (!IsPostBack)
                {
                    BindCourseCategory();
                    ddlCourseCategry.SelectedValue = "6";
                    BindDataDownloadedSequence();
                    //  BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Photographs For Certificate", "Admin/DownloadImagesForCertificate.aspx", ""));
                    BindYear();

                    BindCourseCategoryRange();
                    if (ddlCourseCategry_Range.Items.FindByValue("6") != null)
                        ddlCourseCategry_Range.SelectedValue = "6";
                    BindDataDownloadedSequenceRange();
                    BindYearRange();

                    lblNoRecord.Text = "";
                    lblNoRecord.Visible = false;
                }
            }
            else
            {
                //  BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Photographs For Certificate", "#", ""));
                //  BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Photographs For Certificate", "Admin/DownloadImagesForCertificate.aspx", ""));
                btnView.Visible = false;
                btnReset.Visible = false;
                Lblerror.Text = "You can not download candidate photographs.";
                Lblerror.Visible = true;
            }
            // BreadCrumb1.Render();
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
                var CourseList = from p in context.CourseCategories
                                 where p.ID == 6
                                 orderby (p.Name)
                                 select new { ValueField = p.ID, TextField = p.Name };
                CourseList = CourseList.Distinct();
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseCategry, CourseList, lst);
                //ddlCourseCategry.SelectedValue = "6";
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }

    }
    protected void BindYear()
    {
        try
        {
            BindYearRange();
        }
        catch (Exception ex)
        {
            throw new Exception("some thing went wrong" + ex);
        }
    }
    protected void ddlCourseCategry_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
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
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void ddlDataDownloadedSequence_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            BreadCrumb1.Render();
            lblNoRecord.Text = "";
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);
            using (var context = new EConnectContext())
            {
                ListItem lst = new ListItem("-- All --", "0");
                if (courseCatId > 0 && DataDownloadSequenceId > 0)
                {
                    var courses = from p in context.NSQFCertPhasePrintDetails
                                  join c in context.CourseMappingWithNSQFCoursecodes on p.course_code equals c.NSQFCourseCode
                                  join k in context.Courses on c.CourseID equals k.ID
                                  where k.CourseCategoryID == courseCatId && p.data_downloaded_sequence != null
                                  && p.data_downloaded_sequence == DataDownloadSequenceId
                                  select new { ValueField = c.CourseID, TextField = k.Name + " (" + c.NSQFCourseCode + ")" };
                    courses = courses.Distinct();
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseName, courses, lst);
                }
                else
                {
                    ddlCourseName.Items.Clear();
                    ddlCourseName.Items.Insert(0, lst);
                }
                ddlCourseName.SelectedValue = "0";
                ddlCourseName_SelectedIndexChanged(ddlCourseName, EventArgs.Empty);
            }
            ;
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
            BreadCrumb1.Render();
            ddlPhaseNumber.Items.Clear();
            lblNoRecord.Text = "";
            Int32 cid = Convert.ToInt32(ddlCourseName.SelectedValue);
            int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);
            ListItem lst = new ListItem("-- All --", "0");
            using (EConnectContext context = new EConnectContext())
            {
                if (cid != null)
                {
                    var PhaseNumberList = from p in context.NSQFCertPhasePrintDetails
                                          join k in context.CourseMappingWithNSQFCoursecodes on p.course_code equals k.NSQFCourseCode
                                          where k.CourseID == cid && p.data_downloaded_sequence != null
                                          && p.data_downloaded_sequence == DataDownloadSequenceId
                                          select new { ValueField = p.phase, TextField = p.phase };
                    PhaseNumberList = PhaseNumberList.Distinct();
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlPhaseNumber, PhaseNumberList, lst);
                }
                else
                {
                    ddlPhaseNumber.Items.Clear();
                    ddlPhaseNumber.Items.Insert(0, lst);
                }
                ddlPhaseNumber.SelectedValue = "0";
            }
            ;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void BindDataDownloadedSequence()
    {
        try
        {
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            BreadCrumb1.Render();
            lblNoRecord.Text = "";
            using (var context = new EConnectContext())
            {
                ListItem lst = new ListItem("--Select All--", "0");
                if (courseCatId > 0)
                {

                    var DataDownloadedSequence = from p in context.NSQFCertPhasePrintDetails
                                                 where p.phase > 10 && p.data_downloaded_sequence != null
                                                 orderby p.phase, p.course_code, p.registration_no
                                                 select new { ValueField = p.data_downloaded_sequence, TextField = p.data_downloaded_sequence };

                    // DataDownloadedSequence = DataDownloadedSequence.Distinct().Take(20);
                    DataDownloadedSequence = DataDownloadedSequence.Distinct().OrderByDescending(a => a.TextField);
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlDataDownloadedSequence, DataDownloadedSequence, lst);
                }
                else
                {
                    ddlDataDownloadedSequence.Items.Clear();
                    ddlDataDownloadedSequence.Items.Insert(0, lst);
                }
                ddlDataDownloadedSequence.SelectedValue = "0";
                ddlDataDownloadedSequence_SelectedIndexChanged(ddlDataDownloadedSequence, EventArgs.Empty);
            }
            ;
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }
    protected void btnReset_Click(object sender, EventArgs e)
    {
        try
        {
            BreadCrumb1.Render();
            //ddlCourseCategry.SelectedValue = "0";
            ddlDataDownloadedSequence.SelectedValue = "0";
            ddlCourseName.SelectedValue = "0";
            ddlPhaseNumber.SelectedValue = "0";

        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void btnView_Click(object sender, EventArgs e)
    {

        OleDbConnection connection = new OleDbConnection();
        OleDbCommand command = new OleDbCommand();
        string mdbFilePath = "";
        String filename = "";

        try
        {
            using (EConnectContext context = new EConnectContext())
            {

                int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);//6
                int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);
                Int32 courseID = Convert.ToInt32(ddlCourseName.SelectedValue);
                int PhaseNumber = Convert.ToInt32(ddlPhaseNumber.SelectedValue);
                int CertificateType = Convert.ToInt32(ddlCertType.SelectedValue);
                Course currentCourse = context.Courses.Find(courseID);
                String SqlStrSub = "";

                if (CertificateType == 0 || CertificateType == 2)
                {

                    filename = "Phase_Detail" + "_" + DataDownloadSequenceId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".accdb";

                    mdbFilePath = Server.MapPath("~/Download/" + filename);
                    if (System.IO.File.Exists(mdbFilePath))
                        System.IO.File.Delete(mdbFilePath);

                    System.IO.File.Copy(Server.MapPath("~/Download/nsqf_Certificate_file_format.accdb"), mdbFilePath);

                    string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
                    connection.ConnectionString = connect;
                    connection.Open();
                    // command = new OleDbCommand("delete from  [MS Access;Database=" + mdbFilePath + "].[CERT]", connection);
                    command = new OleDbCommand("delete from  [CERT]", connection);
                    command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath);
                }

                if (CertificateType == 1)
                {

                    filename = "Certificate_Detail" + "_" + DataDownloadSequenceId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".accdb";

                    mdbFilePath = Server.MapPath("~/Download/" + filename);
                    if (System.IO.File.Exists(mdbFilePath))
                        System.IO.File.Delete(mdbFilePath);

                    System.IO.File.Copy(Server.MapPath("~/Download/Certificate_Detail_NCVET.accdb"), mdbFilePath);

                    string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
                    connection.ConnectionString = connect;
                    connection.Open();
                    command = new OleDbCommand("delete from [CERT]", connection);
                    command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath);
                }

                command.ExecuteNonQuery();
                command.Dispose();
                String sqlStr = "";
                String sql = "";



                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber != 0 && (CertificateType == 2 || CertificateType == 0))
                {
                    DataTable dtTb2 = new DataTable();

                    /*     sql = " select application_no, registration_no, rollno,p.name,f_name,m_name,G_NAME g_name,dob d_o_b,inst_name, [grade_code] grade," +
                                 " case exam_month when 1 then 'JANUARY'when 2 then 'FEBRUARY'when 3 then 'MARCH'when 4 then 'APRIL'when 5 then 'MAY'when 6 then 'JUNE'when 7 then 'JULY'when 8 then 'AUGUST'when 9 then 'SEPTEMBER'when 10 then 'OCTOBER'when 11 then 'NOVEMBER'when 12 then 'DECEMBER' end as exam_month ," +
                                 "  exam_year,exam_type,[course_code] coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre," +
                                 " affidavit_srno,affidavit_date,pan_no,tp_name,'' as sponsor,address1,address2,address3,address_city,address_state,address_pin," +
                                 " '' as course_start_on ,course_end_on  from NSQF_Cert_Phase_Print_Detail p,  CourseMappingWithNSQFCoursecode c, Course k where p.phase > 10 and " +
                                 " p.course_code = c.NSQFCourseCode and c.CourseID = k.ID and  p.data_downloaded_SEQUENCE = '" + DataDownloadSequenceId + "' and c.CourseID = '" + courseID + "'and p.phase ='" + PhaseNumber + "'" +
                                 " and (select top 1 d.credits from NIELIT.dbo.CourseLevelDuration d where Course_ID =c.CourseID   " +
                                 " and (( SELECT top 1  MAX(Commencement_From_Date) FROM Registration_detail  ) between Effective_From_Date and " +
                                 " isnull(Effective_To_Date,CURRENT_TIMESTAMP))) is null and Credits  is  null  ";*/

                    SqlParameter[] parameters = new SqlParameter[3];

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                    if (DataDownloadSequenceId != null)
                    {
                        parameters[0].Value = DataDownloadSequenceId;
                    }
                    else
                    {
                        parameters[0].Value = DBNull.Value;
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                    if (courseID != null)
                    {
                        parameters[1].Value = courseID;
                    }
                    else
                    {
                        parameters[1].Value = DBNull.Value;
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);
                    if (PhaseNumber != null)
                    {
                        parameters[2].Value = PhaseNumber;
                    }
                    else
                    {
                        parameters[2].Value = DBNull.Value;
                    }

                    dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                    if (dtTb2.Rows.Count > 0)
                    {
                        for (int i = 0; i < dtTb2.Rows.Count; i++)
                        {

                            //if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                            //{
                            //    SqlStrSub = "NULL,'";
                            //}
                            //else
                            //{
                            //    SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";
                            //}

                            DateTime parsedAffidavitDate;
                            object affidavitDateValue;

                            if (DateTime.TryParse(dtTb2.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                            {
                                affidavitDateValue = parsedAffidavitDate;
                            }
                            else
                            {
                                affidavitDateValue = DBNull.Value;
                            }


                            string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                            /*  sqlStr = " insert into [MS Access;Database=" + mdbFilePath + "].[CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on";
                              sqlStr += "      ) " +
                                              " values('" + dtTb2.Rows[i]["application_no"] + "', '" + dtTb2.Rows[i]["registration_no"] + "', '" + dtTb2.Rows[i]["rollno"] + "','" + dtTb2.Rows[i]["name"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''") + "',#" +
                                              dtTb2.Rows[i]["d_o_b"].ToString() + "#, '" + dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''") + "', '" + dtTb2.Rows[i]["grade"] + "','" + dtTb2.Rows[i]["exam_month"].ToString() + "', '" + dtTb2.Rows[i]["exam_year"].ToString() + "', '" + dtTb2.Rows[i]["exam_type"].ToString() + "', '" + dtTb2.Rows[i]["coursename"].ToString() + "','" + dtTb2.Rows[i]["Aadhaar"].ToString() + "','" +
                                              dtTb2.Rows[i]["Aadhaar_Enrl"].ToString() + "','" + dtTb2.Rows[i]["grade_legends_desc"].ToString() + "','" + dtTb2.Rows[i]["Remarks"].ToString() + "','" + dtTb2.Rows[i]["regional_centre"].ToString() + "','" + dtTb2.Rows[i]["affidavit_srno"].ToString() + "'," + SqlStrSub + dtTb2.Rows[i]["pan_no"].ToString() + "','" + dtTb2.Rows[i]["tp_name"].ToString() +
                                              "','" + dtTb2.Rows[i]["sponsor"].ToString() + "','" + dtTb2.Rows[i]["address1"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address2"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address3"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''") + "','" + dtTb2.Rows[i]["address_state"] + "','" + dtTb2.Rows[i]["address_pin"] + "',#" +
                                              dtTb2.Rows[i]["course_end_on"].ToString() + "#    ";
                              sqlStr += ")";*/

                            sqlStr = " insert into CERT (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";
                            sqlStr += "      ) " +
                                            " values(@application_no, @registration_no, @rollno,@name,@f_name,@m_name,@g_name,@d_o_b, @inst_name,@grade,@exam_month,@exam_year,@exam_type,@coursename,@Aadhaar," +
                                            " @Aadhaar_Enrl,@grade_legends_desc,@Remarks,@regional_centre,@affidavit_srno,@affidavit_date,@pan_no,@tp_name,@sponsor,@address1,@address2,@address3" + ",@address_city,@address_state,@address_pin,@course_end_on, @decryptedApaarID  ";
                            sqlStr += ")";
                            command = new OleDbCommand(sqlStr, connection);

                            command.Parameters.Clear();
                            // command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath1);
                            command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);
                            command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"].ToString()));
                            command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);
                            command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"].ToString());
                            command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"].ToString());
                            command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"].ToString());
                            command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"].ToString());
                            command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"].ToString());
                            command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"].ToString());
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"].ToString());
                            command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"].ToString());
                            command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"].ToString());
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"].ToString());
                            // command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb2.Rows[i]["affidavit_date"]); // Handle NULL condition);
                            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                            command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"].ToString());
                            command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"].ToString());
                            command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"].ToString());
                            command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);
                            command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);
                            command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"].ToString()));
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);
                            command.ExecuteNonQuery();
                            command.Dispose();

                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber != 0 && CertificateType == 1)
                {
                    DataTable dtTb3 = new DataTable();

                    SqlParameter[] parameters = new SqlParameter[3];

                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                    if (DataDownloadSequenceId != null)
                    {
                        parameters[0].Value = DataDownloadSequenceId;
                    }
                    else
                    {
                        parameters[0].Value = DBNull.Value;
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                    if (courseID != null)
                    {
                        parameters[1].Value = courseID;
                    }
                    else
                    {
                        parameters[1].Value = DBNull.Value;
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);
                    if (PhaseNumber != null)
                    {
                        parameters[2].Value = PhaseNumber;
                    }
                    else
                    {
                        parameters[2].Value = DBNull.Value;
                    }


                    dtTb3 = DbUtility.GetDataTable("NSQFCertificateDataNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                    if (dtTb3.Rows.Count > 0)
                    {
                        for (int i = 0; i < dtTb3.Rows.Count; i++)
                        {

                            //SqlStrSub = " cast ((CASE LEN(LTRIM(RTRIM('" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "'))) WHEN 0 THEN NULL ELSE '" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "' END) as date) ";

                            DateTime parsedAffidavitDate;
                            object affidavitDateValue;

                            if (DateTime.TryParse(dtTb3.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                            {
                                affidavitDateValue = parsedAffidavitDate;
                            }
                            else
                            {
                                affidavitDateValue = DBNull.Value;
                            }

                            // string affidavitDateValue = dtTb3.Rows[i]["affidavit_date"].ToString().Trim().Length == 0 ? "NULL" : "#" + Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]).ToString("MM/dd/yyyy") + "#";

                            string encryptedApaarID = dtTb3.Rows[i]["apaarID"].ToString();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);

                            /*  sqlStr = "INSERT INTO [CERT] " +
                                             "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, coursename, exam_month, exam_year, name, d_o_b, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +
                                             "phase, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +
                                             "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +
                                             "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename,@exam_month,@exam_year,@name, @d_o_b, " +
                                             "@f_name, @m_name,@g_name,@affidavit_srno,@affidavit_date,@phase,@phase_generation_date,@course_code,@Final_grade_for_qualification" +
                                             ",@overall_percentage,@application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode," + "@sectorShortCode,@tp_name,@inst_address,@inst_name,@Traning_center_name_district,@Traning_center_name_state,@sponsor,@regional_centre,@grade_legends_desc, 'New Delhi'," + "@Remarks,@credits,@decryptedApaarID );";*/
                            sqlStr = "INSERT INTO [CERT] " +
                "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, Course_Name, exam_month, exam_year, name, candidate_DOB, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +
                "phase_no, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +
                "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +
                "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename,@exam_month,@exam_year,@name, @d_o_b, " +
                "@f_name, @m_name,@g_name,@affidavit_srno,@affidavit_date,@phase,@phase_generation_date,@course_code,@Final_grade_for_qualification" +
                ",@overall_percentage,@application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode," + "@sectorShortCode,@tp_name,@inst_address,@inst_name,@Traning_center_name_district,@Traning_center_name_state,@sponsor,@regional_centre,@grade_legends_desc, 'New Delhi'," + "@Remarks,@credits,@decryptedApaarID );";



                            command = new OleDbCommand(sqlStr, connection);
                            command.Parameters.Clear();
                            command.Parameters.AddWithValue("@NCVET_sr_no", dtTb3.Rows[i]["NCVET_sr_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTb3.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@rollno", dtTb3.Rows[i]["rollno"]);
                            command.Parameters.AddWithValue("@exam_type", dtTb3.Rows[i]["exam_type"]);
                            command.Parameters.AddWithValue("@course_type", dtTb3.Rows[i]["course_type"]);
                            command.Parameters.AddWithValue("@coursename", dtTb3.Rows[i]["coursename"]);
                            command.Parameters.AddWithValue("@exam_month", dtTb3.Rows[i]["exam_month"]);
                            command.Parameters.AddWithValue("@exam_year", dtTb3.Rows[i]["exam_year"]);
                            command.Parameters.AddWithValue("@name", dtTb3.Rows[i]["name"]);
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb3.Rows[i]["d_o_b"]));
                            command.Parameters.AddWithValue("@f_name", dtTb3.Rows[i]["f_name"]);
                            command.Parameters.AddWithValue("@m_name", dtTb3.Rows[i]["m_name"]);
                            command.Parameters.AddWithValue("@g_name", dtTb3.Rows[i]["g_name"]);
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb3.Rows[i]["affidavit_srno"]);
                            //command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb3.Rows[i]["affidavit_date"]); // Handle NULL condition);
                            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                            command.Parameters.AddWithValue("@phase", dtTb3.Rows[i]["phase"]);
                            command.Parameters.AddWithValue("@phase_generation_date", Convert.ToDateTime(dtTb3.Rows[i]["phase_generation_date"]));
                            command.Parameters.AddWithValue("@course_code", dtTb3.Rows[i]["course_code"]);
                            command.Parameters.AddWithValue("@Final_grade_for_qualification", dtTb3.Rows[i]["Final_grade_for_qualification"]);
                            command.Parameters.AddWithValue("@overall_percentage", dtTb3.Rows[i]["overall_percentage"]);
                            command.Parameters.AddWithValue("@application_no", dtTb3.Rows[i]["application_no"]);
                            command.Parameters.AddWithValue("@course_duration_for_qualification_in_hours", dtTb3.Rows[i]["course_duration_for_qualification_in_hours"]);
                            command.Parameters.AddWithValue("@NSQF_Framwork_Level_for_qualification", dtTb3.Rows[i]["NSQF_Framwork_Level_for_qualification"]);
                            command.Parameters.AddWithValue("@NCVETQualCode", dtTb3.Rows[i]["NCVETQualCode"]);
                            command.Parameters.AddWithValue("@sectorShortCode", dtTb3.Rows[i]["sectorShortCode"]);
                            command.Parameters.AddWithValue("@tp_name", dtTb3.Rows[i]["tp_name"]);
                            command.Parameters.AddWithValue("@inst_address", dtTb3.Rows[i]["inst_address"]);
                            command.Parameters.AddWithValue("@inst_name", dtTb3.Rows[i]["inst_name"]);
                            command.Parameters.AddWithValue("@Traning_center_name_district", dtTb3.Rows[i]["Traning_center_name_district"]);
                            command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);
                            command.Parameters.AddWithValue("@sponsor", dtTb3.Rows[i]["sponsor"]);
                            command.Parameters.AddWithValue("@regional_centre", dtTb3.Rows[i]["regional_centre"]);
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb3.Rows[i]["grade_legends_desc"]);
                            command.Parameters.AddWithValue("@Remarks", dtTb3.Rows[i]["Remarks"]);
                            command.Parameters.AddWithValue("@credits", dtTb3.Rows[i]["credits"]);
                            // command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);//commented by shivam on 23042026 
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);

                            command.ExecuteNonQuery();
                            command.Dispose();
                        }
                    }
                }




                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber == 0 && (CertificateType == 2 || CertificateType == 0))
                {
                    DataTable dtTb2 = new DataTable();

                    /*   sql = " select application_no, registration_no, rollno,p.name,f_name,m_name,G_NAME g_name,dob d_o_b,inst_name, [grade_code] grade," +
                              " case exam_month when 1 then 'JANUARY'when 2 then 'FEBRUARY'when 3 then 'MARCH'when 4 then 'APRIL'when 5 then 'MAY'when 6 then 'JUNE'when 7 then 'JULY'when 8 then 'AUGUST'when 9 then 'SEPTEMBER'when 10 then 'OCTOBER'when 11 then 'NOVEMBER'when 12 then 'DECEMBER' end as exam_month ," +
                              "  exam_year,exam_type,[course_code] coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre," +
                              " affidavit_srno,affidavit_date,pan_no,tp_name,'' as sponsor,address1,address2,address3,address_city,address_state,address_pin," +
                              " '' as course_start_on ,course_end_on  from NSQF_Cert_Phase_Print_Detail p,  CourseMappingWithNSQFCoursecode c, Course k where p.phase > 10 and " +
                              " p.course_code = c.NSQFCourseCode and c.CourseID = k.ID and  p.data_downloaded_SEQUENCE = '" + DataDownloadSequenceId + "' and c.CourseID = '" + courseID + "'" +
                              " and (select top 1 d.credits from NIELIT.dbo.CourseLevelDuration d where Course_ID =c.CourseID   " +
                              "  and (( SELECT top 1  MAX(Commencement_From_Date) FROM Registration_detail  ) between Effective_From_Date and " +
                              " isnull(Effective_To_Date,CURRENT_TIMESTAMP))) is  null and Credits  is  null  ";*/


                    SqlParameter[] parameters = new SqlParameter[3];

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                    if (DataDownloadSequenceId != null)
                    {
                        parameters[0].Value = DataDownloadSequenceId;
                    }
                    else
                    {
                        parameters[0].Value = DBNull.Value;
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                    if (courseID != null)
                    {
                        parameters[1].Value = courseID;
                    }
                    else
                    {
                        parameters[1].Value = DBNull.Value;
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);
                    parameters[2].Value = DBNull.Value;


                    // Call the stored procedure and pass the parameters
                    dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                    if (dtTb2.Rows.Count > 0)
                    {
                        for (int i = 0; i < dtTb2.Rows.Count; i++)
                        {

                            //if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                            //{
                            //    SqlStrSub = "NULL,'";
                            //}
                            //else
                            //{
                            //    SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";
                            //}


                            DateTime parsedAffidavitDate;
                            object affidavitDateValue;

                            if (DateTime.TryParse(dtTb2.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                            {
                                affidavitDateValue = parsedAffidavitDate;
                            }
                            else
                            {
                                affidavitDateValue = DBNull.Value;
                            }


                            string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                            sqlStr = " insert into [CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";
                            sqlStr += "      ) " +
                                            " VALUES (@application_no, @registration_no, @rollno, @name, @f_name, @m_name, @g_name, @d_o_b, @inst_name, @grade, @exam_month, @exam_year, @exam_type, @coursename, " +
         "@Aadhaar, @Aadhaar_Enrl, @grade_legends_desc, @Remarks, @regional_centre, @affidavit_srno, @affidavit_date, @pan_no, @tp_name, @sponsor, @address1, @address2, @address3, " +
         "@address_city, @address_state, @address_pin, @course_end_on, @apaarId);";
                            // sqlStr += ")";
                            command = new OleDbCommand(sqlStr, connection);
                            command.Parameters.Clear();
                            command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);
                            command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"]));
                            command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);
                            command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"]);
                            command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"]);
                            command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"]);
                            command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"]);
                            command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"]);
                            command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"]);
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"]);
                            command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"]);
                            command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"]);
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"]);
                            //command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb2.Rows[i]["affidavit_date"]);
                            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                            command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"]);
                            command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"]);
                            command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"]);
                            command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);
                            command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);
                            command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"]));
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);
                            command.ExecuteNonQuery();
                            command.Dispose();
                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber == 0 && CertificateType == 1)
                {
                    DataTable dtTb3 = new DataTable();



                    /* sql = "select NCVET_sr_no,registration_no,rollno,exam_type, course_type,course_code coursename,exam_month,exam_year,p.name,dob d_o_b, " +
                             "f_name,m_name,G_NAME,affidavit_srno,affidavit_date,phase,phase_date phase_generation_date, course_code, " +
                             "grade_code [Final_grade_for_qualification],percentage overall_percentage,application_no,course_duration_for_qualification_in_hours, " +
                             "[NSQF_Framwork_Level_for_qualification],NCVETQualCode,sectorShortCode,tp_name,inst_address,inst_name,[Traning_center_name_district], " +
                             "[Traning_center_name_state],sponsor,regional_centre,grade_legends_desc, 'New Delhi' [Place_of_issue], Remarks,credits " +
                             "from  NSQF_Cert_Phase_Print_Detail p JOIN  CourseMappingWithNSQFCoursecode c ON p.course_code = c.NSQFCourseCode  JOIN  Course k  ON c.CourseID = k.ID   where " +
                             "phase > 10  AND data_downloaded_SEQUENCE= '" + DataDownloadSequenceId + "' and c.CourseID = '" + courseID + "'  and Credits  is  not  null ";*/

                    SqlParameter[] parameters = new SqlParameter[3];

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                    if (DataDownloadSequenceId != null)
                    {
                        parameters[0].Value = DataDownloadSequenceId;
                    }
                    else
                    {
                        parameters[0].Value = DBNull.Value;
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                    if (courseID != null)
                    {
                        parameters[1].Value = courseID;
                    }
                    else
                    {
                        parameters[1].Value = DBNull.Value;
                    }

                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);

                    parameters[2].Value = DBNull.Value;


                    // Call the stored procedure and pass the parameters
                    dtTb3 = DbUtility.GetDataTable("NSQFCertificateDataNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);

                    if (dtTb3.Rows.Count > 0)
                    {
                        for (int i = 0; i < dtTb3.Rows.Count; i++)
                        {

                            //SqlStrSub = " cast ((CASE LEN(LTRIM(RTRIM('" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "'))) WHEN 0 THEN NULL ELSE '" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "' END) as date) ";

                            // string affidavitDateValue = dtTb3.Rows[i]["affidavit_date"].ToString().Trim().Length == 0 ? "NULL" : "#" + Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]).ToString("MM/dd/yyyy") + "#";

                            DateTime parsedAffidavitDate;
                            object affidavitDateValue;

                            if (DateTime.TryParse(dtTb3.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                            {
                                affidavitDateValue = parsedAffidavitDate;
                            }
                            else
                            {
                                affidavitDateValue = DBNull.Value;
                            }
                            string encryptedApaarID = dtTb3.Rows[i]["apaarID"].ToString();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);

                            //            sqlStr = "INSERT INTO [CERT] " +
                            //                           "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, coursename, exam_month, exam_year, name, d_o_b, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +
                            //                           "phase, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +
                            //                           "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +
                            //                          "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename, @exam_month, @exam_year, @name, @d_o_b, @f_name, @m_name, @g_name, @affidavit_srno, @affidavit_date, " +
                            //"@phase, @phase_generation_date, @course_code, @Final_grade_for_qualification, @overall_percentage, @application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode, " +
                            //"@sectorShortCode, @tp_name, @inst_address, @inst_name, @Traning_center_name_district, @Traning_center_name_state, @sponsor, @regional_centre, @grade_legends_desc, @Place_of_issue, @Remarks, @credits, @apaarId);";

                            sqlStr = "INSERT INTO [CERT] " +
               "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, Course_Name, exam_month, exam_year, name, candidate_DOB, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +
               "phase_no, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +
               "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +
              "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename, @exam_month, @exam_year, @name, @d_o_b, @f_name, @m_name, @g_name, @affidavit_srno, @affidavit_date, " +
"@phase, @phase_generation_date, @course_code, @Final_grade_for_qualification, @overall_percentage, @application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode, " +
"@sectorShortCode, @tp_name, @inst_address, @inst_name, @Traning_center_name_district, @Traning_center_name_state, @sponsor, @regional_centre, @grade_legends_desc, @Place_of_issue, @Remarks, @credits, @apaarId);";


                            command = new OleDbCommand(sqlStr, connection);

                            command.Parameters.AddWithValue("@NCVET_sr_no", dtTb3.Rows[i]["NCVET_sr_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTb3.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@rollno", dtTb3.Rows[i]["rollno"]);
                            command.Parameters.AddWithValue("@exam_type", dtTb3.Rows[i]["exam_type"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@course_type", dtTb3.Rows[i]["course_type"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@coursename", dtTb3.Rows[i]["coursename"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@exam_month", dtTb3.Rows[i]["exam_month"]);
                            command.Parameters.AddWithValue("@exam_year", dtTb3.Rows[i]["exam_year"]);
                            command.Parameters.AddWithValue("@name", dtTb3.Rows[i]["name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb3.Rows[i]["d_o_b"]));
                            command.Parameters.AddWithValue("@f_name", dtTb3.Rows[i]["f_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@m_name", dtTb3.Rows[i]["m_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@g_name", dtTb3.Rows[i]["g_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb3.Rows[i]["affidavit_srno"]);

                            // Handle affidavit_date with conditional null
                            //if (string.IsNullOrEmpty(dtTb3.Rows[i]["affidavit_date"].ToString()))
                            //    command.Parameters.AddWithValue("@affidavit_date", DBNull.Value);
                            //else
                            //    command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]));
                            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                            command.Parameters.AddWithValue("@phase", dtTb3.Rows[i]["phase"]);
                            command.Parameters.AddWithValue("@phase_generation_date", Convert.ToDateTime(dtTb3.Rows[i]["phase_generation_date"]));
                            command.Parameters.AddWithValue("@course_code", dtTb3.Rows[i]["course_code"]);
                            command.Parameters.AddWithValue("@Final_grade_for_qualification", dtTb3.Rows[i]["Final_grade_for_qualification"]);
                            command.Parameters.AddWithValue("@overall_percentage", dtTb3.Rows[i]["overall_percentage"]);
                            command.Parameters.AddWithValue("@application_no", dtTb3.Rows[i]["application_no"]);
                            command.Parameters.AddWithValue("@course_duration_for_qualification_in_hours", dtTb3.Rows[i]["course_duration_for_qualification_in_hours"]);
                            command.Parameters.AddWithValue("@NSQF_Framwork_Level_for_qualification", dtTb3.Rows[i]["NSQF_Framwork_Level_for_qualification"]);
                            command.Parameters.AddWithValue("@NCVETQualCode", dtTb3.Rows[i]["NCVETQualCode"]);
                            command.Parameters.AddWithValue("@sectorShortCode", dtTb3.Rows[i]["sectorShortCode"]);
                            command.Parameters.AddWithValue("@tp_name", dtTb3.Rows[i]["tp_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@inst_address", dtTb3.Rows[i]["inst_address"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@inst_name", dtTb3.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@Traning_center_name_district", dtTb3.Rows[i]["Traning_center_name_district"]);
                            command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);
                            command.Parameters.AddWithValue("@sponsor", dtTb3.Rows[i]["sponsor"]);
                            command.Parameters.AddWithValue("@regional_centre", dtTb3.Rows[i]["regional_centre"]);
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb3.Rows[i]["grade_legends_desc"]);
                            command.Parameters.AddWithValue("@Place_of_issue", "New Delhi");
                            command.Parameters.AddWithValue("@Remarks", dtTb3.Rows[i]["Remarks"]);
                            command.Parameters.AddWithValue("@credits", dtTb3.Rows[i]["credits"]);
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);


                            command.ExecuteNonQuery();
                            command.Dispose();
                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID == 0 && PhaseNumber == 0 && (CertificateType == 2 || CertificateType == 0))
                {
                    DataTable dtTb2 = new DataTable();

                    /* sql = " select application_no, registration_no, rollno,p.name,f_name,m_name,G_NAME g_name,dob d_o_b,inst_name, [grade_code] grade," +
                            " case exam_month when 1 then 'JANUARY'when 2 then 'FEBRUARY'when 3 then 'MARCH'when 4 then 'APRIL'when 5 then 'MAY'when 6 then 'JUNE'when 7 then 'JULY'when 8 then 'AUGUST'when 9 then 'SEPTEMBER'when 10 then 'OCTOBER'when 11 then 'NOVEMBER'when 12 then 'DECEMBER' end as exam_month ," +
                            "  exam_year,exam_type,[course_code] coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre," +
                            " affidavit_srno,affidavit_date,pan_no,tp_name,'' as sponsor,address1,address2,address3,address_city,address_state,address_pin," +
                            " '' as course_start_on ,course_end_on  from NSQF_Cert_Phase_Print_Detail p,  CourseMappingWithNSQFCoursecode c, Course k where p.phase > 10 and " +
                            " p.course_code = c.NSQFCourseCode and c.CourseID = k.ID and  p.data_downloaded_SEQUENCE = '" + DataDownloadSequenceId + "'" +
                            " and (select top 1 d.credits from NIELIT.dbo.CourseLevelDuration d where Course_ID =c.CourseID   " +
                            "  and (( SELECT top 1  MAX(Commencement_From_Date) FROM Registration_detail  ) between Effective_From_Date and " +
                            " isnull(Effective_To_Date,CURRENT_TIMESTAMP))) is  null and Credits  is  null  ";*/
                    SqlParameter[] parameters = new SqlParameter[3];

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                    if (DataDownloadSequenceId != null)
                    {
                        parameters[0].Value = DataDownloadSequenceId;
                    }
                    else
                    {
                        parameters[0].Value = DBNull.Value;
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);

                    parameters[1].Value = DBNull.Value;


                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);

                    parameters[2].Value = DBNull.Value;


                    // Call the stored procedure and pass the parameters
                    dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                    if (dtTb2.Rows.Count > 0)
                    {
                        for (int i = 0; i < dtTb2.Rows.Count; i++)
                        {

                            //if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                            //{
                            //    SqlStrSub = "NULL,'";
                            //}
                            //else
                            //{
                            //    SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";
                            //}

                            DateTime parsedAffidavitDate;
                            object affidavitDateValue;

                            if (DateTime.TryParse(dtTb2.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                            {
                                affidavitDateValue = parsedAffidavitDate;
                            }
                            else
                            {
                                affidavitDateValue = DBNull.Value;
                            }


                            string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString().Trim();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                            sqlStr = " insert into  [CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";
                            sqlStr += "      ) " +
                                            "VALUES (@application_no, @registration_no, @rollno, @name, @f_name, @m_name, @g_name, @d_o_b, @inst_name, @grade, @exam_month, @exam_year, @exam_type, @coursename, @Aadhaar, @Aadhaar_Enrl, @grade_legends_desc, @Remarks, @regional_centre, @affidavit_srno, @affidavit_date, @pan_no, @tp_name, @sponsor, @address1, @address2, @address3, @address_city, @address_state, @address_pin, @course_end_on, @apaarId);";

                            command = new OleDbCommand(sqlStr, connection);
                            command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);
                            command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"]));
                            command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);
                            command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"]);
                            command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"]);
                            command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"]);
                            command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"]);
                            command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"]);
                            command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"]);
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"]);
                            command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"]);
                            command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"]);
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"]);

                            // Handle affidavit_date with conditional null
                            //if (string.IsNullOrEmpty(dtTb2.Rows[i]["affidavit_date"].ToString()))
                            //    command.Parameters.AddWithValue("@affidavit_date", DBNull.Value);
                            //else
                            //    command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(dtTb2.Rows[i]["affidavit_date"]));
                            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                            command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"]);
                            command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"]);
                            command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"]);
                            command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);
                            command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);
                            command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"]));
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);
                            command.ExecuteNonQuery();
                            command.Dispose();
                        }
                    }
                }

                if (DataDownloadSequenceId != 0 && courseID == 0 && PhaseNumber == 0 && CertificateType == 1)
                {
                    DataTable dtTb3 = new DataTable();

                    /*sql = "select NCVET_sr_no,registration_no,rollno,exam_type, course_type,course_code coursename,exam_month,exam_year,p.name,dob d_o_b, " +
                            "f_name,m_name,G_NAME,affidavit_srno,affidavit_date,phase,phase_date phase_generation_date, course_code, " +
                            "grade_code [Final_grade_for_qualification],percentage overall_percentage,application_no,course_duration_for_qualification_in_hours, " +
                            "[NSQF_Framwork_Level_for_qualification],NCVETQualCode,sectorShortCode,tp_name,inst_address,inst_name,[Traning_center_name_district], " +
                            "[Traning_center_name_state],sponsor,regional_centre,grade_legends_desc, 'New Delhi' [Place_of_issue], Remarks,credits " +
                            "from  NSQF_Cert_Phase_Print_Detail p JOIN  CourseMappingWithNSQFCoursecode c ON p.course_code = c.NSQFCourseCode  JOIN  Course k  ON c.CourseID = k.ID   where " +
                            "phase > 10  AND data_downloaded_SEQUENCE ='" + DataDownloadSequenceId + "'  and Credits  is  not  null ";*/



                    SqlParameter[] parameters = new SqlParameter[3];

                    // Assign the parameters, ensuring compatibility with older .NET versions
                    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                    if (DataDownloadSequenceId != null)
                    {
                        parameters[0].Value = DataDownloadSequenceId;
                    }
                    else
                    {
                        parameters[0].Value = DBNull.Value;
                    }

                    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                    if (courseID != null)

                        parameters[1].Value = DBNull.Value;


                    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);
                    if (PhaseNumber != null)

                        parameters[2].Value = DBNull.Value;


                    // Call the stored procedure and pass the parameters
                    dtTb3 = DbUtility.GetDataTable("NSQFCertificateDataNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                    if (dtTb3.Rows.Count > 0)
                    {
                        for (int i = 0; i < dtTb3.Rows.Count; i++)
                        {

                            //SqlStrSub = " cast ((CASE LEN(LTRIM(RTRIM('" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "'))) WHEN 0 THEN NULL ELSE '" + dtTb3.Rows[i]["affidavit_date"].ToString().Replace("'", "''") + "' END) as date) ";
                            DateTime parsedAffidavitDate;
                            object affidavitDateValue;

                            if (DateTime.TryParse(dtTb3.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                            {
                                affidavitDateValue = parsedAffidavitDate;
                            }
                            else
                            {
                                affidavitDateValue = DBNull.Value;
                            }



                            //string affidavitDateValue = dtTb3.Rows[i]["affidavit_date"].ToString().Trim().Length == 0 ? "NULL" : "#" + Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]).ToString("MM/dd/yyyy") + "#";
                            string encryptedApaarID = dtTb3.Rows[i]["apaarID"].ToString();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                            //            sqlStr = "INSERT INTO [CERT] " +
                            //                           "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, coursename, exam_month, exam_year, name, d_o_b, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +
                            //                           "phase, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +
                            //                           "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +
                            //                           "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename, @exam_month, @exam_year, @name, @d_o_b, @f_name, @m_name, @g_name, @affidavit_srno, @affidavit_date, " +
                            //"@phase, @phase_generation_date, @course_code, @Final_grade_for_qualification, @overall_percentage, @application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode, " +
                            //"@sectorShortCode, @tp_name, @inst_address, @inst_name, @Traning_center_name_district, @Traning_center_name_state, @sponsor, @regional_centre, @grade_legends_desc, @Place_of_issue, @Remarks, @credits, @apaarId);";
                            sqlStr = "INSERT INTO [CERT] " +
               "(NCVET_sr_no, registration_no, rollno, exam_type, course_type, Course_Name, exam_month, exam_year, name, candidate_DOB, f_name, m_name, g_name, affidavit_srno, affidavit_date, " +
               "phase_no, phase_generation_date, course_code, Final_grade_for_qualification, overall_percentage, application_no, course_duration_for_qualification_in_hours, NSQF_Framwork_Level_for_qualification, NCVETQualCode, " +
               "sectorShortCode, tp_name, inst_address, inst_name, Traning_center_name_district, Traning_center_name_state, sponsor, regional_centre, grade_legends_desc, Place_of_issue, Remarks, credits,apaarId) " +
               "VALUES (@NCVET_sr_no, @registration_no, @rollno, @exam_type, @course_type, @coursename, @exam_month, @exam_year, @name, @d_o_b, @f_name, @m_name, @g_name, @affidavit_srno, @affidavit_date, " +
"@phase, @phase_generation_date, @course_code, @Final_grade_for_qualification, @overall_percentage, @application_no, @course_duration_for_qualification_in_hours, @NSQF_Framwork_Level_for_qualification, @NCVETQualCode, " +
"@sectorShortCode, @tp_name, @inst_address, @inst_name, @Traning_center_name_district, @Traning_center_name_state, @sponsor, @regional_centre, @grade_legends_desc, @Place_of_issue, @Remarks, @credits, @apaarId);";





                            command = new OleDbCommand(sqlStr, connection);
                            command.Parameters.AddWithValue("@NCVET_sr_no", dtTb3.Rows[i]["NCVET_sr_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTb3.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@rollno", dtTb3.Rows[i]["rollno"]);
                            command.Parameters.AddWithValue("@exam_type", dtTb3.Rows[i]["exam_type"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@course_type", dtTb3.Rows[i]["course_type"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@coursename", dtTb3.Rows[i]["coursename"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@exam_month", dtTb3.Rows[i]["exam_month"]);
                            command.Parameters.AddWithValue("@exam_year", dtTb3.Rows[i]["exam_year"]);
                            command.Parameters.AddWithValue("@name", dtTb3.Rows[i]["name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb3.Rows[i]["d_o_b"]));
                            command.Parameters.AddWithValue("@f_name", dtTb3.Rows[i]["f_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@m_name", dtTb3.Rows[i]["m_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@g_name", dtTb3.Rows[i]["g_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@affidavit_srno", dtTb3.Rows[i]["affidavit_srno"]);

                            // Handle affidavit_date with conditional null
                            //if (string.IsNullOrEmpty(dtTb3.Rows[i]["affidavit_date"].ToString()))
                            //    command.Parameters.AddWithValue("@affidavit_date", DBNull.Value);
                            //else
                            //    command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(dtTb3.Rows[i]["affidavit_date"]));
                            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                            command.Parameters.AddWithValue("@phase", dtTb3.Rows[i]["phase"]);
                            command.Parameters.AddWithValue("@phase_generation_date", Convert.ToDateTime(dtTb3.Rows[i]["phase_generation_date"]));
                            command.Parameters.AddWithValue("@course_code", dtTb3.Rows[i]["course_code"]);
                            command.Parameters.AddWithValue("@Final_grade_for_qualification", dtTb3.Rows[i]["Final_grade_for_qualification"]);
                            command.Parameters.AddWithValue("@overall_percentage", dtTb3.Rows[i]["overall_percentage"]);
                            command.Parameters.AddWithValue("@application_no", dtTb3.Rows[i]["application_no"]);
                            command.Parameters.AddWithValue("@course_duration_for_qualification_in_hours", dtTb3.Rows[i]["course_duration_for_qualification_in_hours"]);
                            command.Parameters.AddWithValue("@NSQF_Framwork_Level_for_qualification", dtTb3.Rows[i]["NSQF_Framwork_Level_for_qualification"]);
                            command.Parameters.AddWithValue("@NCVETQualCode", dtTb3.Rows[i]["NCVETQualCode"]);
                            command.Parameters.AddWithValue("@sectorShortCode", dtTb3.Rows[i]["sectorShortCode"]);
                            command.Parameters.AddWithValue("@tp_name", dtTb3.Rows[i]["tp_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@inst_address", dtTb3.Rows[i]["inst_address"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@inst_name", dtTb3.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                            command.Parameters.AddWithValue("@Traning_center_name_district", dtTb3.Rows[i]["Traning_center_name_district"]);
                            command.Parameters.AddWithValue("@Traning_center_name_state", dtTb3.Rows[i]["Traning_center_name_state"]);
                            command.Parameters.AddWithValue("@sponsor", dtTb3.Rows[i]["sponsor"]);
                            command.Parameters.AddWithValue("@regional_centre", dtTb3.Rows[i]["regional_centre"]);
                            command.Parameters.AddWithValue("@grade_legends_desc", dtTb3.Rows[i]["grade_legends_desc"]);
                            command.Parameters.AddWithValue("@Place_of_issue", "New Delhi");
                            command.Parameters.AddWithValue("@Remarks", dtTb3.Rows[i]["Remarks"]);
                            command.Parameters.AddWithValue("@credits", dtTb3.Rows[i]["credits"]);
                            command.Parameters.AddWithValue("@apaarId", decryptedApaarID);


                            command.ExecuteNonQuery();
                            command.Dispose();
                        }
                    }
                }



                command.Dispose();
                connection.Close();
                connection.Dispose();
                Response.AddHeader("content-disposition", "attachment;filename=" + filename);
                Response.ContentType = "application/octet-stream";
                Response.Charset = "UTF-8";
                Response.WriteFile(mdbFilePath);
            }
        }


        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
            if (connection.State == ConnectionState.Open)
                connection.Close();
        }

    }

    protected void btnDwnldNAD_Click(object sender, EventArgs e)
    {

        OleDbConnection connection = new OleDbConnection();
        OleDbCommand command = new OleDbCommand();
        string mdbFilePath = "";
        String filename = "";

        try
        {
            using (EConnectContext context = new EConnectContext())
            {

                int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);//6
                int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);
                Int32 courseID = Convert.ToInt32(ddlCourseName.SelectedValue);
                int PhaseNumber = Convert.ToInt32(ddlPhaseNumber.SelectedValue);
                int Year = (DdlYear_Range != null && DdlYear_Range.SelectedValue != "") ? Convert.ToInt32(DdlYear_Range.SelectedValue) : 0;

                int CertificateType = Convert.ToInt32(ddlCertType.SelectedValue);
                Course currentCourse = context.Courses.Find(courseID);
                /*commented shivam
                if (CertificateType == 0 || CertificateType == 2)
                {

                    filename = "Phase_Detail" + "_" + DataDownloadSequenceId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".accdb";

                    mdbFilePath = Server.MapPath("~/Download/" + filename);
                    if (System.IO.File.Exists(mdbFilePath))
                        System.IO.File.Delete(mdbFilePath);

                    System.IO.File.Copy(Server.MapPath("~/Download/nsqf_Certificate_file_format.accdb"), mdbFilePath);

                    string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
                    connection.ConnectionString = connect;
                    connection.Open();
                    // command = new OleDbCommand("delete from  [MS Access;Database=" + mdbFilePath + "].[CERT]", connection);
                    command = new OleDbCommand("delete from  [CERT]", connection);
                    command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath);
                }

                if (CertificateType == 1)
                {

                    filename = "Certificate_Detail" + "_" + DataDownloadSequenceId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".accdb";

                    mdbFilePath = Server.MapPath("~/Download/" + filename);
                    if (System.IO.File.Exists(mdbFilePath))
                        System.IO.File.Delete(mdbFilePath);

                    System.IO.File.Copy(Server.MapPath("~/Download/Certificate_Detail_NCVET.accdb"), mdbFilePath);

                    string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
                    connection.ConnectionString = connect;
                    connection.Open();
                    command = new OleDbCommand("delete from [CERT]", connection);
                    command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath);
                }

                command.ExecuteNonQuery();
                command.Dispose();
                String sqlStr = "";
                String sql = "";*/


                //added shivam begin 
                filename = "NADdetail" + "_DdSequence" + DataDownloadSequenceId + "_";

                //mdbFilePath = Server.MapPath("~/Download/" + filename);

                DataTable dtTb2 = new DataTable();

                SqlParameter[] parameters = new SqlParameter[4];

                // Assign the parameters, ensuring compatibility with older .NET versions
                parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                if (DataDownloadSequenceId != 0)
                {
                    parameters[0].Value = DataDownloadSequenceId;
                }
                else
                {
                    parameters[0].Value = DBNull.Value;
                }

                parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                if (courseID != 0)
                {
                    parameters[1].Value = courseID;
                    filename += "Course" + currentCourse.Code + "_";

                }
                else
                {
                    parameters[1].Value = DBNull.Value;
                }

                parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);
                if (PhaseNumber != 0)
                {
                    parameters[2].Value = PhaseNumber;
                    filename += "PhaseNo" + PhaseNumber + "_";
                }
                else
                {
                    parameters[2].Value = DBNull.Value;
                }

                parameters[3] = new SqlParameter("@exam_year", SqlDbType.Int);
                if (Year != 0)
                {
                    parameters[3].Value = Year;
                    filename += "Year" + Year + "_";
                }
                else
                {
                    parameters[3].Value = DBNull.Value;
                }

                filename += DateTime.Now.ToString("ddMMyyyyHHmm");


                dtTb2 = DbUtility.GetDataTable("NADCertificateData", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                if (dtTb2.Rows.Count > 0)
                {
                    ExportToCSV(dtTb2, filename);
                }
                else
                {
                    ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('No data found');", true);
                    return;
                }
                //added shivam end
                #region
                //if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber != 0 && (CertificateType == 2 || CertificateType == 0)) //commented shivam
                //if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber != 0)
                //{
                //    DataTable dtTb2 = new DataTable();

                //    SqlParameter[] parameters = new SqlParameter[3];

                //    // Assign the parameters, ensuring compatibility with older .NET versions
                //    parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                //    if (DataDownloadSequenceId != null)
                //    {
                //        parameters[0].Value = DataDownloadSequenceId;
                //    }
                //    else
                //    {
                //        parameters[0].Value = DBNull.Value;
                //    }

                //    parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                //    if (courseID != null)
                //    {
                //        parameters[1].Value = courseID;
                //    }
                //    else
                //    {
                //        parameters[1].Value = DBNull.Value;
                //    }

                //    parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);
                //    if (PhaseNumber != null)
                //    {
                //        parameters[2].Value = PhaseNumber;
                //    }
                //    else
                //    {
                //        parameters[2].Value = DBNull.Value;
                //    }

                //    dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                //    if (dtTb2.Rows.Count > 0)
                //    {
                //        /*
                //        for (int i = 0; i < dtTb2.Rows.Count; i++)
                //        {

                //            //if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                //            //{
                //            //    SqlStrSub = "NULL,'";
                //            //}
                //            //else
                //            //{
                //            //    SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";
                //            //}

                //            DateTime parsedAffidavitDate;
                //            object affidavitDateValue;

                //            if (DateTime.TryParse(dtTb2.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                //            {
                //                affidavitDateValue = parsedAffidavitDate;
                //            }
                //            else
                //            {
                //                affidavitDateValue = DBNull.Value;
                //            }


                //            string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString();
                //            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);


                //            sqlStr = " insert into CERT (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";
                //            sqlStr += "      ) " +
                //                            " values(@application_no, @registration_no, @rollno,@name,@f_name,@m_name,@g_name,@d_o_b, @inst_name,@grade,@exam_month,@exam_year,@exam_type,@coursename,@Aadhaar," +
                //                            " @Aadhaar_Enrl,@grade_legends_desc,@Remarks,@regional_centre,@affidavit_srno,@affidavit_date,@pan_no,@tp_name,@sponsor,@address1,@address2,@address3" + ",@address_city,@address_state,@address_pin,@course_end_on, @decryptedApaarID  ";
                //            sqlStr += ")";
                //            command = new OleDbCommand(sqlStr, connection);

                //            command.Parameters.Clear();
                //            // command.Parameters.AddWithValue("@mdbFilePath", mdbFilePath1);
                //            command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);
                //            command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);
                //            command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);
                //            command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"].ToString()));
                //            command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);
                //            command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"].ToString());
                //            command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"].ToString());
                //            command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"].ToString());
                //            command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"].ToString());
                //            command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"].ToString());
                //            command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"].ToString());
                //            command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"].ToString());
                //            command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"].ToString());
                //            command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"].ToString());
                //            command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"].ToString());
                //            // command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb2.Rows[i]["affidavit_date"]); // Handle NULL condition);
                //            command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                //            command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"].ToString());
                //            command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"].ToString());
                //            command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"].ToString());
                //            command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));
                //            command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);
                //            command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);
                //            command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"].ToString()));
                //            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);
                //            command.ExecuteNonQuery();
                //            command.Dispose();

                //        }*/
                //    }
                //}


                //       //if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber == 0 && (CertificateType == 2 || CertificateType == 0))//commented shivam
                //       if (DataDownloadSequenceId != 0 && courseID != 0 && PhaseNumber == 0)
                //       {
                //           DataTable dtTb2 = new DataTable();


                //           SqlParameter[] parameters = new SqlParameter[3];

                //           // Assign the parameters, ensuring compatibility with older .NET versions
                //           parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                //           if (DataDownloadSequenceId != null)
                //           {
                //               parameters[0].Value = DataDownloadSequenceId;
                //           }
                //           else
                //           {
                //               parameters[0].Value = DBNull.Value;
                //           }

                //           parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);
                //           if (courseID != null)
                //           {
                //               parameters[1].Value = courseID;
                //           }
                //           else
                //           {
                //               parameters[1].Value = DBNull.Value;
                //           }

                //           parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);
                //           parameters[2].Value = DBNull.Value;


                //           // Call the stored procedure and pass the parameters
                //           dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                //           /*
                //           if (dtTb2.Rows.Count > 0)
                //           {
                //               for (int i = 0; i < dtTb2.Rows.Count; i++)
                //               {

                //                   //if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                //                   //{
                //                   //    SqlStrSub = "NULL,'";
                //                   //}
                //                   //else
                //                   //{
                //                   //    SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";
                //                   //}


                //                   DateTime parsedAffidavitDate;
                //                   object affidavitDateValue;

                //                   if (DateTime.TryParse(dtTb2.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                //                   {
                //                       affidavitDateValue = parsedAffidavitDate;
                //                   }
                //                   else
                //                   {
                //                       affidavitDateValue = DBNull.Value;
                //                   }


                //                   string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString();
                //                   string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                //                   sqlStr = " insert into [CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";
                //                   sqlStr += "      ) " +
                //                                   " VALUES (@application_no, @registration_no, @rollno, @name, @f_name, @m_name, @g_name, @d_o_b, @inst_name, @grade, @exam_month, @exam_year, @exam_type, @coursename, " +
                //"@Aadhaar, @Aadhaar_Enrl, @grade_legends_desc, @Remarks, @regional_centre, @affidavit_srno, @affidavit_date, @pan_no, @tp_name, @sponsor, @address1, @address2, @address3, " +
                //"@address_city, @address_state, @address_pin, @course_end_on, @apaarId);";
                //                   // sqlStr += ")";
                //                   command = new OleDbCommand(sqlStr, connection);
                //                   command.Parameters.Clear();
                //                   command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);
                //                   command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);
                //                   command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);
                //                   command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"]));
                //                   command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);
                //                   command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"]);
                //                   command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"]);
                //                   command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"]);
                //                   command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"]);
                //                   command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"]);
                //                   command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"]);
                //                   command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"]);
                //                   command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"]);
                //                   command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"]);
                //                   command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"]);
                //                   //command.Parameters.AddWithValue("@affidavit_date", SqlStrSub == "NULL" ? (object)DBNull.Value : dtTb2.Rows[i]["affidavit_date"]);
                //                   command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                //                   command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"]);
                //                   command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"]);
                //                   command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"]);
                //                   command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);
                //                   command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);
                //                   command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"]));
                //                   command.Parameters.AddWithValue("@apaarId", decryptedApaarID);
                //                   command.ExecuteNonQuery();
                //                   command.Dispose();
                //               }
                //           }*/
                //       }

                //       //if (DataDownloadSequenceId != 0 && courseID == 0 && PhaseNumber == 0 && (CertificateType == 2 || CertificateType == 0))//commented shivam
                //       if (DataDownloadSequenceId != 0 && courseID == 0 && PhaseNumber == 0)
                //       {
                //           DataTable dtTb2 = new DataTable();


                //           SqlParameter[] parameters = new SqlParameter[3];

                //           // Assign the parameters, ensuring compatibility with older .NET versions
                //           parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int);
                //           if (DataDownloadSequenceId != null)
                //           {
                //               parameters[0].Value = DataDownloadSequenceId;
                //           }
                //           else
                //           {
                //               parameters[0].Value = DBNull.Value;
                //           }

                //           parameters[1] = new SqlParameter("@courseId", SqlDbType.Int);

                //           parameters[1].Value = DBNull.Value;


                //           parameters[2] = new SqlParameter("@phaseNo", SqlDbType.Int);

                //           parameters[2].Value = DBNull.Value;


                //           // Call the stored procedure and pass the parameters
                //           dtTb2 = DbUtility.GetDataTable("NSQFCertificateDataNonNCVET", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);
                //           /*if (dtTb2.Rows.Count > 0)
                //           {
                //               for (int i = 0; i < dtTb2.Rows.Count; i++)
                //               {

                //                   //if (dtTb2.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                //                   //{
                //                   //    SqlStrSub = "NULL,'";
                //                   //}
                //                   //else
                //                   //{
                //                   //    SqlStrSub = "'" + dtTb2.Rows[i]["affidavit_date"] + "','";
                //                   //}

                //                   DateTime parsedAffidavitDate;
                //                   object affidavitDateValue;

                //                   if (DateTime.TryParse(dtTb2.Rows[i]["affidavit_date"].ToString(), out parsedAffidavitDate))
                //                   {
                //                       affidavitDateValue = parsedAffidavitDate;
                //                   }
                //                   else
                //                   {
                //                       affidavitDateValue = DBNull.Value;
                //                   }


                //                   string encryptedApaarID = dtTb2.Rows[i]["apaarID"].ToString().Trim();
                //                   string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                //                   sqlStr = " insert into  [CERT] (application_no, registration_no,rollno,name,f_name,m_name,g_name,d_o_b,inst_name,grade,exam_month,exam_year,exam_type,coursename,Aadhaar,Aadhaar_Enrl,grade_legends_desc,Remarks,regional_centre,affidavit_srno,affidavit_date,pan_no,tp_name,sponsor,address1,address2,address3,address_city,address_state,address_pin,course_end_on,apaarId";
                //                   sqlStr += "      ) " +
                //                                   "VALUES (@application_no, @registration_no, @rollno, @name, @f_name, @m_name, @g_name, @d_o_b, @inst_name, @grade, @exam_month, @exam_year, @exam_type, @coursename, @Aadhaar, @Aadhaar_Enrl, @grade_legends_desc, @Remarks, @regional_centre, @affidavit_srno, @affidavit_date, @pan_no, @tp_name, @sponsor, @address1, @address2, @address3, @address_city, @address_state, @address_pin, @course_end_on, @apaarId);";

                //                   command = new OleDbCommand(sqlStr, connection);
                //                   command.Parameters.AddWithValue("@application_no", dtTb2.Rows[i]["application_no"]);
                //                   command.Parameters.AddWithValue("@registration_no", dtTb2.Rows[i]["registration_no"]);
                //                   command.Parameters.AddWithValue("@rollno", dtTb2.Rows[i]["rollno"]);
                //                   command.Parameters.AddWithValue("@name", dtTb2.Rows[i]["name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@f_name", dtTb2.Rows[i]["f_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@m_name", dtTb2.Rows[i]["m_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@g_name", dtTb2.Rows[i]["g_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTb2.Rows[i]["d_o_b"]));
                //                   command.Parameters.AddWithValue("@inst_name", dtTb2.Rows[i]["inst_name"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@grade", dtTb2.Rows[i]["grade"]);
                //                   command.Parameters.AddWithValue("@exam_month", dtTb2.Rows[i]["exam_month"]);
                //                   command.Parameters.AddWithValue("@exam_year", dtTb2.Rows[i]["exam_year"]);
                //                   command.Parameters.AddWithValue("@exam_type", dtTb2.Rows[i]["exam_type"]);
                //                   command.Parameters.AddWithValue("@coursename", dtTb2.Rows[i]["coursename"]);
                //                   command.Parameters.AddWithValue("@Aadhaar", dtTb2.Rows[i]["Aadhaar"]);
                //                   command.Parameters.AddWithValue("@Aadhaar_Enrl", dtTb2.Rows[i]["Aadhaar_Enrl"]);
                //                   command.Parameters.AddWithValue("@grade_legends_desc", dtTb2.Rows[i]["grade_legends_desc"]);
                //                   command.Parameters.AddWithValue("@Remarks", dtTb2.Rows[i]["Remarks"]);
                //                   command.Parameters.AddWithValue("@regional_centre", dtTb2.Rows[i]["regional_centre"]);
                //                   command.Parameters.AddWithValue("@affidavit_srno", dtTb2.Rows[i]["affidavit_srno"]);

                //                   // Handle affidavit_date with conditional null
                //                   //if (string.IsNullOrEmpty(dtTb2.Rows[i]["affidavit_date"].ToString()))
                //                   //    command.Parameters.AddWithValue("@affidavit_date", DBNull.Value);
                //                   //else
                //                   //    command.Parameters.AddWithValue("@affidavit_date", Convert.ToDateTime(dtTb2.Rows[i]["affidavit_date"]));
                //                   command.Parameters.Add("@affidavit_date", OleDbType.Date).Value = affidavitDateValue;
                //                   command.Parameters.AddWithValue("@pan_no", dtTb2.Rows[i]["pan_no"]);
                //                   command.Parameters.AddWithValue("@tp_name", dtTb2.Rows[i]["tp_name"]);
                //                   command.Parameters.AddWithValue("@sponsor", dtTb2.Rows[i]["sponsor"]);
                //                   command.Parameters.AddWithValue("@address1", dtTb2.Rows[i]["address1"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address2", dtTb2.Rows[i]["address2"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address3", dtTb2.Rows[i]["address3"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address_city", dtTb2.Rows[i]["address_city"].ToString().Replace("'", "''"));
                //                   command.Parameters.AddWithValue("@address_state", dtTb2.Rows[i]["address_state"]);
                //                   command.Parameters.AddWithValue("@address_pin", dtTb2.Rows[i]["address_pin"]);
                //                   command.Parameters.AddWithValue("@course_end_on", Convert.ToDateTime(dtTb2.Rows[i]["course_end_on"]));
                //                   command.Parameters.AddWithValue("@apaarId", decryptedApaarID);
                //                   command.ExecuteNonQuery();
                //                   command.Dispose();
                //               }
                //           }*/
                //       }

                //command.Dispose();
                //connection.Close();
                //connection.Dispose();
                //Response.AddHeader("content-disposition", "attachment;filename=" + filename);
                //Response.ContentType = "application/octet-stream";
                //Response.Charset = "UTF-8";
                //Response.WriteFile(mdbFilePath);
                #endregion
            }
        }


        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
            if (connection.State == ConnectionState.Open)
                connection.Close();
        }

    }
    private void ExportToCSV(DataTable dt, string filename)
    {
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < dt.Columns.Count; i++)
        {
            sb.Append(EscapeCsvValue(dt.Columns[i].ColumnName));

            if (i < dt.Columns.Count - 1)
                sb.Append(",");
        }
        sb.AppendLine();

        foreach (DataRow row in dt.Rows)
        {
            //string apaar = "";
            //string apaarEncrypt = row["ABC_ACCOUNT_ID"].ToString();
            //string candidateName = row["CNAME"].ToString();
            //string gender = row["GENDER"].ToString();
            //string dob = row["DOB"].ToString();

            //if (apaarEncrypt.Length > 0)//validated that apaar is of length 12.
            //{
            //    apaar = EncryptDecrypt.DecryptString(apaarEncrypt);

            //    if (apaar.Length != 12)
            //    {
            //        continue;
            //    }
            //    else
            //    {
            //        if (!validateApaarFromApaarResponseRecd(apaar, candidateName, gender, dob))
            //        {
            //            continue;
            //        }
            //    }

            //}
            //else
            //{
            //    continue;
            //}
            //string dob = row["DOB"].ToString();
            //string gender = row["GENDER"].ToString();
            //string name = row["CNAME"].ToString();

            // bool isValid = FuncValidateApaar(apaar, dob, gender, name);//apaar validation commented.

            //if (!isValid)
            //{
            //    continue; 
            //}

            for (int i = 0; i < dt.Columns.Count; i++)
            {
                string value = row[i].ToString();
                if (i == 1)
                {
                    value = "राष्ट्रीय इलेकट्रॉनिकी एवं सूचना प्रौद्योगिकी संस्थान"; //  AB_NAME_L col will always contain this
                }
                //if (i == 34)
                //{
                //    value = apaar;// to insert decrypted apaar
                //}

                sb.Append(EscapeCsvValue(value));

                if (i < dt.Columns.Count - 1)
                    sb.Append(",");

            }
            sb.AppendLine();
        }

        Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });

        Response.Clear();
        Response.Buffer = true;
        Response.AddHeader("content-disposition", "attachment;filename=" + filename + ".csv");
        Response.ContentType = "text/csv";
        Response.ContentEncoding = Encoding.UTF8;
        Response.HeaderEncoding = Encoding.UTF8;
        Response.BinaryWrite(Encoding.UTF8.GetPreamble());

        Response.Output.Write(sb.ToString());
        Response.Flush();
        Response.End();
    }
    //private bool FuncValidateApaar(string apaar, string dateob, string gender, string name)//commented apaar validation from nadDigilocker as of now 08052026
    //{
    //    try
    //    {

    //        //Validation of apaar
    //        string token = validateApaar.getToken();
    //        if (token == "")
    //        {
    //            return false;
    //        }
    //        string validateData = validateApaar.getApaarData(apaar, token);
    //        if (validateData != null && validateData != "error")
    //        {
    //            apaarResponse apaarReturn = JsonConvert.DeserializeObject<apaarResponse>(validateData);
    //            if (apaarReturn == null || apaarReturn.status == "Token is Invalid")
    //            {
    //                return false;
    //            }

    //            string errorCode = "";
    //            if (apaarReturn.status == "1")
    //            {
    //                return false;
    //            }
    //            if (apaarReturn.status == "0")
    //            {
    //                return false;
    //            }

    //            int result = apaarResponse.saveResponse(apaar, apaarReturn.status, errorCode, apaarReturn.message, apaarReturn.cname, validateData);
    //            if (apaarReturn.status == "0")
    //            {
    //                return false;
    //            }
    //            DateTime dob = Convert.ToDateTime(dateob);
    //            string dateofbirth = dob.ToString("dd/MM/yyyy");

    //            string dateofbirth1 = apaarReturn.dob;
    //            if (dateofbirth1.Length < 10)
    //            {
    //                string[] s = dateofbirth1.Split('/');
    //                if (s[0].Length < 2)
    //                    s[0] = "0" + s[0];

    //                if (s[1].Length < 2)
    //                    s[1] = "0" + s[1];

    //                dateofbirth1 = s[0] + "/" + s[1] + "/" + s[2];
    //            }
    //            if (dateofbirth1 != dateofbirth)
    //            {
    //                return false;
    //            }
    //            if (!string.Equals(apaarReturn.cname.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase))
    //            {
    //                return false;
    //            }
    //            if (!string.Equals(apaarReturn.gender, gender.Trim(), StringComparison.OrdinalIgnoreCase))
    //            {
    //                return false;
    //            }
    //            return true;
    //        }
    //        else
    //        {
    //            return false;
    //        }

    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message);
    //        return false;
    //    }

    //}
    private string EscapeCsvValue(string value)
    {
        if (value.Contains("\""))
            value = value.Replace("\"", "\"\"");
        //if (value.Contains(",") || value.Contains("\n") || value.Contains("\r") || value.Contains("\"") || value.Contains("[") || value.Contains("]"))
        //    value = "\"" + Regex.Replace(value, @"[\r\n]+", " ") + "\"";
        if (value.Contains(",") || value.Contains("\n") || value.Contains("\r"))
            value = Regex.Replace(value, @"[\r\n]+", " ");

        return "\"" + value.Trim() + "\"";
    }
    //private bool validateApaarFromApaarResponseRecd(string abcid, string CandName, string GenderOfCand, string DobOfCand)
    //{
    //    bool isValid = false;

    //    try
    //    {
    //        string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    //        using (SqlConnection con = new SqlConnection(constr))
    //        {
    //            string query = "SELECT  responseContent FROM apaarresponserecd WHERE [message]= 'Records Found Successfully' and abc_account_id =   @abcid";

    //            using (SqlCommand cmd = new SqlCommand(query, con))
    //            {
    //                cmd.Parameters.AddWithValue("@abcid", abcid);

    //                con.Open();

    //                using (SqlDataReader reader = cmd.ExecuteReader())
    //                {
    //                    while (reader.Read())
    //                    {
    //                        string jsonResponse = reader["responseContent"].ToString();
    //                        if (string.IsNullOrWhiteSpace(jsonResponse))
    //                        {
    //                            continue;
    //                        }
    //                        JObject obj = JObject.Parse(jsonResponse);

    //                        //string statusCode = obj["statuscode"] != null ? obj["statuscode"].ToString() : "";
    //                        //string abcAccountId = obj["ABC_ACCOUNT_ID"] != null ? obj["ABC_ACCOUNT_ID"].ToString() : "";
    //                        //string candidateName = obj["CNAME"] != null ? obj["CNAME"].ToString() : "";
    //                        //string gender = obj["GENDER"] != null ? obj["GENDER"].ToString() : "";
    //                        //string dob = obj["DOB"] != null ? obj["DOB"].ToString() : "";

    //                        string statusCode = obj["statuscode"].ToString();
    //                        string abcAccountId = obj["ABC_ACCOUNT_ID"].ToString();
    //                        string candidateName = obj["CNAME"].ToString();
    //                        string gender = obj["GENDER"].ToString();
    //                        string dob = obj["DOB"].ToString();

    //                        if (string.Equals(statusCode, "200") &&
    //                                string.Equals(abcAccountId, abcid) &&
    //                                string.Equals(candidateName, CandName, StringComparison.OrdinalIgnoreCase) &&
    //                                string.Equals(gender.Substring(0, 1), GenderOfCand, StringComparison.OrdinalIgnoreCase) &&
    //                                string.Equals(dob, DobOfCand))
    //                        {
    //                            isValid = true;
    //                            break;
    //                        }
    //                    }
    //                };
    //            };
    //        };
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message);
    //    }

    //    return isValid;
    //}

    protected void rblViewMode_SelectedIndexChanged(object sender, EventArgs e)
    {
        mvDownload.ActiveViewIndex = Convert.ToInt32(rblViewMode.SelectedValue);
        // CHANGE 1 (new vs Original): third tab = CCC duplicate photo/signature/thumb check.
        // Fills the Exam ID dropdown the first time the tab is opened. The 'if (== 1)' block
        // below (NAD range tab) is unchanged from Original.
        if (mvDownload.ActiveViewIndex == 2)
        {
            if (ddlDupExamID.Items.Count <= 1)
                LoadDupExamIds();
        }
        if (mvDownload.ActiveViewIndex == 1)
        {
            if (ddlSeqFrom.Items.Count <= 1)
            {
                BindCourseCategoryRange();
                if (ddlCourseCategry_Range.Items.FindByValue("6") != null)
                    ddlCourseCategry_Range.SelectedValue = "6";
                BindDataDownloadedSequenceRange();
                BindYearRange();
            }
        }
    }

    protected void rblSeqType_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            bool isRange = (rblSeqType.SelectedValue == "1");
            tdSeqToLabel.Visible = isRange;
            tdSeqToControl.Visible = isRange;
            lblSeqFrom_Range.Text = isRange ? "Data Downloaded Seq From <b class='mandatory'>*</b>" : "Data Downloaded Sequence <b class='mandatory'>*</b>";

            ddlSeqRange_SelectedIndexChanged(sender, e);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void BindCourseCategoryRange()
    {
        try
        {
            using (var context = new EConnectContext())
            {
                ListItem lst = new ListItem("--Select One--", "0");
                var CourseList = from p in context.CourseCategories
                                 where p.ID == 6
                                 orderby (p.Name)
                                 select new { ValueField = p.ID, TextField = p.Name };
                CourseList = CourseList.Distinct();
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseCategry_Range, CourseList, lst);
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    protected void BindDataDownloadedSequenceRange()
    {
        try
        {
            int courseCatId = Convert.ToInt32(ddlCourseCategry_Range.SelectedValue != "" && Convert.ToInt32(ddlCourseCategry_Range.SelectedValue) > 0 ? ddlCourseCategry_Range.SelectedValue : "6");
            BreadCrumb1.Render();
            if (lblNoRecord_Range != null)
            {
                lblNoRecord_Range.Text = "";
                lblNoRecord_Range.Visible = false;
            }
            using (var context = new EConnectContext())
            {
                ListItem lst1 = new ListItem("--Select--", "0");
                ListItem lst2 = new ListItem("--Select--", "0");
                if (courseCatId > 0)
                {
                    var DataDownloadedSequence = from p in context.NSQFCertPhasePrintDetails
                                                 where p.phase > 10 && p.data_downloaded_sequence != null
                                                 orderby p.phase, p.course_code, p.registration_no
                                                 select new { ValueField = p.data_downloaded_sequence, TextField = p.data_downloaded_sequence };

                    DataDownloadedSequence = DataDownloadedSequence.Distinct().OrderByDescending(a => a.TextField);
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlSeqFrom, DataDownloadedSequence, lst1);
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlSeqTo, DataDownloadedSequence, lst2);
                }
                else
                {
                    ddlSeqFrom.Items.Clear();
                    ddlSeqFrom.Items.Insert(0, lst1);
                    ddlSeqTo.Items.Clear();
                    ddlSeqTo.Items.Insert(0, lst2);
                }
                ddlSeqFrom.SelectedValue = "0";
                ddlSeqTo.SelectedValue = "0";
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    protected void BindYearRange()
    {
        try
        {
            DdlYear_Range.Items.Clear();
            DdlYear_Range.Items.Add(new ListItem("--Select All--", "0"));
            for (int year = DateTime.Now.Year; year >= 2021; year--)
            {
                DdlYear_Range.Items.Add(year.ToString());
            }
        }
        catch (Exception ex)
        {
            throw new Exception("something went wrong" + ex);
        }
    }

    protected void ddlSeqRange_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            BreadCrumb1.Render();
            lblNoRecord_Range.Text = "";
            lblNoRecord_Range.Visible = false;

            int courseCatId = Convert.ToInt32(ddlCourseCategry_Range.SelectedValue != "" && Convert.ToInt32(ddlCourseCategry_Range.SelectedValue) > 0 ? ddlCourseCategry_Range.SelectedValue : "6");
            bool isRange = (rblSeqType.SelectedValue == "1");
            int seqFrom = Convert.ToInt32(ddlSeqFrom.SelectedValue);
            int seqTo = isRange ? Convert.ToInt32(ddlSeqTo.SelectedValue) : seqFrom;

            if (isRange && seqFrom > 0 && seqTo > 0 && seqFrom > seqTo)
            {
                lblNoRecord_Range.Text = "Data Downloaded Sequence From cannot be greater than Data Downloaded Sequence To.";
                lblNoRecord_Range.Visible = true;
                ddlCourseName_Range.Items.Clear();
                ddlCourseName_Range.Items.Insert(0, new ListItem("--Select All--", "0"));
                ddlPhaseNumber_Range.Items.Clear();
                ddlPhaseNumber_Range.Items.Insert(0, new ListItem("--Select All--", "0"));
                return;
            }

            using (var context = new EConnectContext())
            {
                ListItem lst = new ListItem("--Select All--", "0");
                if (courseCatId > 0 && seqFrom > 0 && (seqTo > 0 || !isRange))
                {
                    var courses = from p in context.NSQFCertPhasePrintDetails
                                  join c in context.CourseMappingWithNSQFCoursecodes on p.course_code equals c.NSQFCourseCode
                                  join k in context.Courses on c.CourseID equals k.ID
                                  where k.CourseCategoryID == courseCatId && p.data_downloaded_sequence != null
                                  && p.data_downloaded_sequence >= seqFrom && p.data_downloaded_sequence <= seqTo
                                  select new { ValueField = c.CourseID, TextField = k.Name + " (" + c.NSQFCourseCode + ")" };
                    courses = courses.Distinct();
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseName_Range, courses, lst);
                }
                else
                {
                    ddlCourseName_Range.Items.Clear();
                    ddlCourseName_Range.Items.Insert(0, lst);
                }
                ddlCourseName_Range.SelectedValue = "0";
                ddlCourseName_Range_SelectedIndexChanged(ddlCourseName_Range, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void ddlCourseName_Range_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            BreadCrumb1.Render();
            ddlPhaseNumber_Range.Items.Clear();
            lblNoRecord_Range.Text = "";
            lblNoRecord_Range.Visible = false;

            Int32 cid = Convert.ToInt32(ddlCourseName_Range.SelectedValue);
            bool isRange = (rblSeqType.SelectedValue == "1");
            int seqFrom = Convert.ToInt32(ddlSeqFrom.SelectedValue);
            int seqTo = isRange ? Convert.ToInt32(ddlSeqTo.SelectedValue) : seqFrom;

            ListItem lst = new ListItem("--Select All--", "0");
            using (EConnectContext context = new EConnectContext())
            {
                if (seqFrom > 0 && (seqTo > 0 || !isRange))
                {
                    var PhaseNumberList = from p in context.NSQFCertPhasePrintDetails
                                          join k in context.CourseMappingWithNSQFCoursecodes on p.course_code equals k.NSQFCourseCode
                                          where (cid == 0 || k.CourseID == cid) && p.data_downloaded_sequence != null
                                          && p.data_downloaded_sequence >= seqFrom && p.data_downloaded_sequence <= seqTo
                                          select new { ValueField = p.phase, TextField = p.phase };
                    PhaseNumberList = PhaseNumberList.Distinct();
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlPhaseNumber_Range, PhaseNumberList, lst);
                }
                else
                {
                    ddlPhaseNumber_Range.Items.Clear();
                    ddlPhaseNumber_Range.Items.Insert(0, lst);
                }
                ddlPhaseNumber_Range.SelectedValue = "0";
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void btnReset_Range_Click(object sender, EventArgs e)
    {
        try
        {
            BreadCrumb1.Render();
            lblNoRecord_Range.Text = "";
            lblNoRecord_Range.Visible = false;
            rblSeqType.SelectedValue = "0";
            rblSeqType_SelectedIndexChanged(sender, e);
            ddlSeqFrom.SelectedValue = "0";
            ddlSeqTo.SelectedValue = "0";
            ddlCourseName_Range.SelectedValue = "0";
            ddlPhaseNumber_Range.SelectedValue = "0";
            if (DdlYear_Range.Items.Count > 0)
                DdlYear_Range.SelectedValue = "0";
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }



    protected void btnDwnldNAD_Range_Click(object sender, EventArgs e)
    {
        try
        {
            bool isRange = (rblSeqType.SelectedValue == "1");
            int seqFrom = Convert.ToInt32(ddlSeqFrom.SelectedValue);
            int seqTo = isRange ? Convert.ToInt32(ddlSeqTo.SelectedValue) : seqFrom;

            if (seqFrom == 0 || (isRange && seqTo == 0))
            {
                Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });
                ShowAlert("Please select Data Downloaded Sequence.", true);
                return;
            }

            if (isRange && seqFrom > seqTo)
            {
                Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });
                ShowAlert("Data Downloaded Sequence From cannot be greater than Data Downloaded Sequence To.", true);
                return;
            }

            using (EConnectContext context = new EConnectContext())
            {
                int courseCatId = Convert.ToInt32(ddlCourseCategry_Range.SelectedValue != "" && Convert.ToInt32(ddlCourseCategry_Range.SelectedValue) > 0 ? ddlCourseCategry_Range.SelectedValue : "6");
                Int32 courseID = Convert.ToInt32(ddlCourseName_Range.SelectedValue);
                int PhaseNumber = Convert.ToInt32(ddlPhaseNumber_Range.SelectedValue);
                int Year = Convert.ToInt32(DdlYear_Range.SelectedValue);
                Course currentCourse = courseID > 0 ? context.Courses.Find(courseID) : null;

                String filename = "NADdetail_DdSeq_";
                if (isRange)
                    filename += seqFrom + "_to_" + seqTo + "_";
                else
                    filename += seqFrom + "_";

                if (courseID != 0 && currentCourse != null)
                    filename += "Course" + currentCourse.Code + "_";
                if (PhaseNumber != 0)
                    filename += "PhaseNo" + PhaseNumber + "_";
                if (Year != 0)
                    filename += "Year" + Year + "_";

                filename += DateTime.Now.ToString("ddMMyyyyHHmm");

                SqlParameter[] parameters = new SqlParameter[5];
                parameters[0] = new SqlParameter("@DataDownloadedSeq", SqlDbType.Int) { Value = seqFrom };
                parameters[1] = new SqlParameter("@DataDownloadedSeqTo", SqlDbType.Int) { Value = isRange ? (object)seqTo : DBNull.Value };
                parameters[2] = new SqlParameter("@courseId", SqlDbType.Int) { Value = courseID != 0 ? (object)courseID : DBNull.Value };
                parameters[3] = new SqlParameter("@phaseNo", SqlDbType.Int) { Value = PhaseNumber != 0 ? (object)PhaseNumber : DBNull.Value };
                parameters[4] = new SqlParameter("@exam_year", SqlDbType.Int) { Value = Year != 0 ? (object)Year : DBNull.Value };

                DataTable dtCombined = DbUtility.GetDataTable("NADCertificateData", new EConnect.Connections.SqlCon(), parameters, CommandType.StoredProcedure, false);

                if (dtCombined != null && dtCombined.Rows.Count > 0)
                {
                    ExportToCSV(dtCombined, filename);
                }
                else
                {
                    Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });
                    lblNoRecord_Range.Text = "No data found for the selected sequence selection.";
                    lblNoRecord_Range.Visible = true;
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });
            ShowAlert(ex.Message, true);
        }
    }

    // =====================================================================
    //  CHANGE 2 (new vs Original): EVERYTHING FROM HERE TO THE END OF THE CLASS IS NEW.
    //  No existing method above was modified except the 6-line hook in
    //  rblViewMode_SelectedIndexChanged (CHANGE 1).
    //
    //  CCC DUPLICATE PHOTO (LR-P) / SIGNATURE (LR-S) / THUMB (LR-T) CHECK
    //  Compares MD5 of each document inside the same Exam_ID.
    //  Unique files   -> Unique_Files/...
    //  Duplicate files-> Duplicate_Files/...  + Duplicate_Report.csv
    //  Nothing in Certificate_Exam_Application is changed or deleted.
    //  Requires: CCC_DuplicateDocumentHash.sql (run once).
    //  NOTE: change DupConnName to the connection-string name in Web.config
    //        that points to the NIELIT database.
    // =====================================================================
    // NEW: name of the Web.config connection string pointing to the NIELIT database.
    //      Needed because photos are read with plain SqlConnection/SqlDataReader (binary columns),
    //      not through EConnectContext. CHANGE THIS to your real name.
    private const string DupConnName = "NIELITConnection";   // <-- CHANGE THIS

    // NEW: the three documents checked. Column in Certificate_Exam_Application / document code / ZIP folder.
    //      Photo -> LR-P, Signature -> LR-S, Left_Thumb -> LR-T. Each type is compared only with its own type.
    private static readonly string[] DupDocColumns = { "Photo", "Signature", "Left_Thumb" };
    private static readonly string[] DupDocTypes   = { "LR-P", "LR-S", "LR-T" };
    private static readonly string[] DupDocFolders = { "Photos", "Signatures", "Thumbs" };

    // NEW: reads the connection string above; throws a clear message if the name is not found.
    private static string DupConnStr
    {
        get
        {
            ConnectionStringSettings cs = ConfigurationManager.ConnectionStrings[DupConnName];
            if (cs == null)
                throw new Exception("Connection string '" + DupConnName + "' not found in Web.config. Change DupConnName in DownloadDataForCertificate.aspx.cs.");
            return cs.ConnectionString;
        }
    }

    // NEW: fills ddlDupExamID with distinct Exam_ID values from Certificate_Exam_Application (newest first).
    protected void LoadDupExamIds()
    {
        using (SqlConnection con = new SqlConnection(DupConnStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT DISTINCT Exam_ID FROM dbo.Certificate_Exam_Application " +
            "WHERE Exam_ID IS NOT NULL ORDER BY Exam_ID DESC", con))
        {
            con.Open();
            DataTable dt = new DataTable();
            new SqlDataAdapter(cmd).Fill(dt);
            ddlDupExamID.Items.Clear();
            ddlDupExamID.Items.Add(new ListItem("--Select One--", "0"));
            foreach (DataRow r in dt.Rows)
                ddlDupExamID.Items.Add(new ListItem(r["Exam_ID"].ToString(), r["Exam_ID"].ToString()));
        }
    }

    // NEW: [Check Duplicates] button. Calls RunDuplicateCheck() then shows the per-document summary grid.
    //      Nothing is downloaded and no application data is changed.
    protected void btnCheckDup_Click(object sender, EventArgs e)
    {
        try
        {
            Int64 examId;
            if (!TryGetDupExamId(out examId)) return;

            int hashed = RunDuplicateCheck(examId, chkDupFinalOnly.Checked, rblDupMode.SelectedValue == "1");
            BindDupSummary(examId);
            SetDupMessage("Check complete. " + hashed + " files hashed for Exam ID " + examId + ".", false);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    // NEW: [Check & Download Photos ZIP] button. Re-runs the check, builds the ZIP on disk in ~/Download/,
    //      streams it to the browser, sets the same 'fileDownloadToken' cookie your CSV exports use (hides the loader),
    //      and deletes the temp ZIP afterwards.
    protected void btnDownloadDup_Click(object sender, EventArgs e)
    {
        string tempZip = null;
        try
        {
            Int64 examId;
            if (!TryGetDupExamId(out examId))
            {
                Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });
                return;
            }

            Server.ScriptTimeout = 3600;

            // 1. Always re-check first so the download reflects current data.
            RunDuplicateCheck(examId, chkDupFinalOnly.Checked, rblDupMode.SelectedValue == "1");
            BindDupSummary(examId);

            // 2. Build ZIP on disk (streamed, so photos are not all held in memory).
            string dir = Server.MapPath("~/Download/");
            CleanOldDupZips(dir);
            tempZip = System.IO.Path.Combine(dir, "CCC_DupCheck_" + examId + "_" + Guid.NewGuid().ToString("N") + ".zip");
            BuildDuplicateZip(examId, chkDupFinalOnly.Checked, tempZip);

            // 3. Send to browser.
            string downloadName = "CCC_Exam_" + examId + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".zip";
            Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });
            Response.Clear();
            Response.AddHeader("content-disposition", "attachment;filename=" + downloadName);
            Response.AddHeader("Content-Length", new System.IO.FileInfo(tempZip).Length.ToString());
            Response.ContentType = "application/zip";
            Response.TransmitFile(tempZip);
            Response.Flush();
            System.Web.HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            Response.Cookies.Add(new HttpCookie("fileDownloadToken", "completed") { Path = "/" });
            ShowAlert(ex.Message, true);
        }
        finally
        {
            try { if (tempZip != null && System.IO.File.Exists(tempZip)) System.IO.File.Delete(tempZip); } catch { }
        }
    }

    // ---- Step 1: MD5 of LR-P / LR-S / LR-T, store, mark duplicates ----
    // NEW: reads Photo/Signature/Left_Thumb for the Exam_ID, computes MD5 for each non-empty file,
    //      replaces the rows for that Exam_ID in CCC_Exam_Document_Hash (SqlBulkCopy, one transaction, re-runnable)
    //      and calls usp_CCC_Mark_Duplicates to flag duplicates. Missing/empty files are skipped (never "unique").
    private int RunDuplicateCheck(Int64 examId, bool finalOnly, bool keepFirst)
    {
        DataTable dt = new DataTable();
        dt.Columns.Add("Exam_ID", typeof(Int64));
        dt.Columns.Add("Application_ID", typeof(Int64));
        dt.Columns.Add("Document_Type", typeof(string));
        dt.Columns.Add("File_Hash", typeof(string));
        dt.Columns.Add("File_Size", typeof(Int32));

        string sql =
            "SELECT ID, Photo, Signature, Left_Thumb " +
            "FROM dbo.Certificate_Exam_Application " +
            "WHERE Exam_ID = @Exam_ID " +
            (finalOnly ? "AND Final_Submitted = 1 " : "");

        using (SqlConnection con = new SqlConnection(DupConnStr))
        {
            con.Open();

            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = 0;
                cmd.Parameters.AddWithValue("@Exam_ID", examId);

                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        Int64 appId = Convert.ToInt64(rd["ID"]);
                        for (int i = 0; i < DupDocColumns.Length; i++)
                        {
                            if (rd.IsDBNull(i + 1)) continue;      // missing file: never unique, never duplicate
                            byte[] data = (byte[])rd.GetValue(i + 1);
                            if (data == null || data.Length == 0) continue;

                            dt.Rows.Add(examId, appId, DupDocTypes[i], DupMd5Hex(data), data.Length);
                        }
                    }
                }
            }

            using (SqlTransaction tx = con.BeginTransaction())
            {
                using (SqlCommand del = new SqlCommand(
                    "DELETE FROM dbo.CCC_Exam_Document_Hash WHERE Exam_ID = @Exam_ID", con, tx))
                {
                    del.Parameters.AddWithValue("@Exam_ID", examId);
                    del.ExecuteNonQuery();
                }

                using (SqlBulkCopy bc = new SqlBulkCopy(con, SqlBulkCopyOptions.Default, tx))
                {
                    bc.DestinationTableName = "dbo.CCC_Exam_Document_Hash";
                    bc.BulkCopyTimeout = 0;
                    bc.ColumnMappings.Add("Exam_ID", "Exam_ID");
                    bc.ColumnMappings.Add("Application_ID", "Application_ID");
                    bc.ColumnMappings.Add("Document_Type", "Document_Type");
                    bc.ColumnMappings.Add("File_Hash", "File_Hash");
                    bc.ColumnMappings.Add("File_Size", "File_Size");
                    bc.WriteToServer(dt);
                }

                using (SqlCommand mark = new SqlCommand("dbo.usp_CCC_Mark_Duplicates", con, tx))
                {
                    mark.CommandType = CommandType.StoredProcedure;
                    mark.CommandTimeout = 0;
                    mark.Parameters.AddWithValue("@Exam_ID", examId);
                    mark.Parameters.AddWithValue("@KeepFirst", keepFirst);
                    mark.ExecuteNonQuery();
                }

                tx.Commit();
            }
        }
        return dt.Rows.Count;
    }

    // ---- Step 2: ZIP  (Unique_Files / Duplicate_Files / Duplicate_Report.csv) ----
    // NEW: writes the ZIP (streamed with Ionic.Zip ZipOutputStream, already referenced by this page):
    //      Unique_Files\{Photos|Signatures|Thumbs}, Duplicate_Files\{...} (named G<group>_<applicationId>) and Duplicate_Report.csv.
    private void BuildDuplicateZip(Int64 examId, bool finalOnly, string zipPath)
    {
        // key "appId|LR-P" -> 0 = unique, >0 = duplicate group id
        Dictionary<string, Int64> status = new Dictionary<string, Int64>();

        using (SqlConnection con = new SqlConnection(DupConnStr))
        {
            con.Open();

            using (SqlCommand cmd = new SqlCommand(
                "SELECT Application_ID, Document_Type, IsDuplicate, ISNULL(DuplicateGroupID,0) " +
                "FROM dbo.CCC_Exam_Document_Hash WHERE Exam_ID = @Exam_ID", con))
            {
                cmd.CommandTimeout = 0;
                cmd.Parameters.AddWithValue("@Exam_ID", examId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        bool isDup = Convert.ToBoolean(rd[2]);
                        status[rd[0].ToString() + "|" + rd[1].ToString()] = isDup ? Convert.ToInt64(rd[3]) : 0L;
                    }
                }
            }

            string sql =
                "SELECT ID, Photo, Signature, Left_Thumb, " +
                "       Photo_File_Name, Signature_File_Name, Left_Thumb_File_Name " +
                "FROM dbo.Certificate_Exam_Application " +
                "WHERE Exam_ID = @Exam_ID " +
                (finalOnly ? "AND Final_Submitted = 1 " : "");

            using (System.IO.FileStream fs = new System.IO.FileStream(zipPath, System.IO.FileMode.Create))
            using (Ionic.Zip.ZipOutputStream zos = new Ionic.Zip.ZipOutputStream(fs))
            {
                zos.CompressionLevel = Ionic.Zlib.CompressionLevel.None;   // photos are already compressed

                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.CommandTimeout = 0;
                    cmd.Parameters.AddWithValue("@Exam_ID", examId);

                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string appId = rd["ID"].ToString();

                            for (int i = 0; i < DupDocColumns.Length; i++)
                            {
                                if (rd.IsDBNull(i + 1)) continue;
                                byte[] data = (byte[])rd.GetValue(i + 1);
                                if (data == null || data.Length == 0) continue;

                                Int64 group;
                                if (!status.TryGetValue(appId + "|" + DupDocTypes[i], out group)) continue;

                                string fileName = rd.IsDBNull(i + 4) ? "" : rd.GetString(i + 4);
                                string ext = DupSafeExtension(fileName);

                                string entryPath;
                                if (group > 0)
                                    entryPath = "Duplicate_Files/" + DupDocFolders[i] + "/G" + group + "_" + appId + ext;
                                else
                                    entryPath = "Unique_Files/" + DupDocFolders[i] + "/" + appId + ext;

                                zos.PutNextEntry(entryPath);
                                zos.Write(data, 0, data.Length);
                            }
                        }
                    }
                }

                // Duplicate_Report.csv
                DataTable report = new DataTable();
                using (SqlCommand rcmd = new SqlCommand("dbo.usp_CCC_Get_Duplicate_Report", con))
                {
                    rcmd.CommandType = CommandType.StoredProcedure;
                    rcmd.CommandTimeout = 0;
                    rcmd.Parameters.AddWithValue("@Exam_ID", examId);
                    new SqlDataAdapter(rcmd).Fill(report);
                }
                byte[] csv = new System.Text.UTF8Encoding(true).GetBytes(DupToCsv(report));
                zos.PutNextEntry("Duplicate_Report.csv");
                zos.Write(new byte[] { 0xEF, 0xBB, 0xBF }, 0, 3);
                zos.Write(csv, 0, csv.Length);
            }
        }
    }

    // ---- helpers ----
    /// <summary>MD5 of file bytes as 32-char lowercase hex.
    /// Replace with the existing PhotoHash helper if its output format differs.</summary>
    private static string DupMd5Hex(byte[] data)
    {
        using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
        {
            byte[] h = md5.ComputeHash(data);
            StringBuilder sb = new StringBuilder(32);
            foreach (byte b in h) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }

    // NEW: takes the extension from the *_File_Name column; falls back to .jpg if missing/unsafe.
    private static string DupSafeExtension(string fileName)
    {
        string ext = "";
        try { ext = System.IO.Path.GetExtension(fileName ?? ""); } catch { }
        if (string.IsNullOrEmpty(ext) || ext.Length > 6) return ".jpg";
        foreach (char c in ext.Substring(1))
            if (!char.IsLetterOrDigit(c)) return ".jpg";
        return ext.ToLowerInvariant();
    }

    // NEW: converts the duplicate-report DataTable to CSV text (used for Duplicate_Report.csv).
    private static string DupToCsv(DataTable dt)
    {
        StringBuilder sb = new StringBuilder();
        for (int c = 0; c < dt.Columns.Count; c++)
        {
            if (c > 0) sb.Append(',');
            sb.Append(DupCsvCell(dt.Columns[c].ColumnName));
        }
        sb.AppendLine();
        foreach (DataRow r in dt.Rows)
        {
            for (int c = 0; c < dt.Columns.Count; c++)
            {
                if (c > 0) sb.Append(',');
                sb.Append(DupCsvCell(r[c] == DBNull.Value ? "" : r[c].ToString()));
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    // NEW: CSV quoting + protection against spreadsheet formula injection from user-entered names.
    private static string DupCsvCell(string v)
    {
        // guard against spreadsheet formula injection from user-entered names
        if (v.Length > 0 && (v[0] == '=' || v[0] == '+' || v[0] == '-' || v[0] == '@')) v = "'" + v;
        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }

    // NEW: deletes leftover CCC_DupCheck_*.zip temp files older than 1 hour from ~/Download/.
    private void CleanOldDupZips(string dir)
    {
        try
        {
            foreach (string f in System.IO.Directory.GetFiles(dir, "CCC_DupCheck_*.zip"))
            {
                if (System.IO.File.GetCreationTime(f) < DateTime.Now.AddHours(-1))
                    System.IO.File.Delete(f);
            }
        }
        catch { }
    }

    // NEW: runs usp_CCC_Get_Duplicate_Summary and binds gvDupSummary (files hashed, missing, duplicate groups, flagged files).
    private void BindDupSummary(Int64 examId)
    {
        using (SqlConnection con = new SqlConnection(DupConnStr))
        using (SqlCommand cmd = new SqlCommand("dbo.usp_CCC_Get_Duplicate_Summary", con))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_ID", examId);
            cmd.Parameters.AddWithValue("@FinalOnly", chkDupFinalOnly.Checked);
            DataTable dt = new DataTable();
            new SqlDataAdapter(cmd).Fill(dt);
            gvDupSummary.DataSource = dt;
            gvDupSummary.DataBind();
        }
    }

    // NEW: validates that an Exam ID is selected.
    private bool TryGetDupExamId(out Int64 examId)
    {
        examId = 0;
        if (!Int64.TryParse(ddlDupExamID.SelectedValue, out examId) || examId <= 0)
        {
            ShowAlert("Please select an Exam ID.", true);
            return false;
        }
        return true;
    }

    // NEW: shows a green/red status message in lblDupMsg.
    private void SetDupMessage(string text, bool isError)
    {
        lblDupMsg.ForeColor = isError ? System.Drawing.Color.Red : System.Drawing.Color.Green;
        lblDupMsg.Text = Server.HtmlEncode(text);
    }
}
