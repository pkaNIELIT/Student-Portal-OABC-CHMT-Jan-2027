using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;

public partial class Admin_DownloadCCCApplicationswithApaar : BasePage
{

    String strMessage = string.Empty;
    EConnectContext context;
    UserType loginUserType;
    Int64 entityID = 0;   
    Int32 currentRoleId = 0;
    Int32 courseTypeCertificateExam = Convert.ToInt32(enmCourseType.CertificationExam);   
    Int32 paymentPendingStatusID = Convert.ToInt32(enmPaymentStatus.Pending);
    Int32 applInstituteStatusID = Convert.ToInt32(enmCertificateExamApplicationStatus.ApplicationDispatchedByTheInstituteToRegionalCentre);
    Int32 applDirectStatusID = Convert.ToInt32(enmCertificateExamApplicationStatus.FeeDepositedByCandidateButApplicationNotReceivedByRegionalCentre);
   

    protected void Page_Load(object sender, EventArgs e)
    {
        Response.CacheControl = "no-cache";
        Response.AddHeader("Progra", "no-cache");
        Response.Expires = -1500;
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
            if ( loginUserType == UserType.HeadOffice )
            {
                if (!IsPostBack)
                {                   
                    BindCourseCategory();
                   // BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Applications", "#", ""));
                }
            }
            else
            {
               // BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Download Applications", "#", ""));               
                btnReset.Visible = false;
                Lblerror.Text = "You can not download Candidate Applications.";
                Lblerror.Visible = true;
            }
            //BreadCrumb1.Render();
        }
        catch (Exception ex)
        {
            //ShowAlert(ex.Message, true);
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
                //ListItem lst = new ListItem("--Select One--", "0");
                //var courses = from s in context.CourseCategories
                //              join c in context.Courses
                //                  on s.ID equals c.CourseCategoryID
                //              where c.CourseTypeID == courseTypeCertificateExam
                //              select new { ValueField = s.ID, TextField = s.Name };
                //EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseCategry, courses.Distinct(), lst);

                var rc = from s in context.RegionalCenters
                         select new { ValueField = s.ID, TextField = s.Name };
                ListItem lst1 = new ListItem("--All--", "0");
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlRc, rc.OrderBy(c => c.TextField), lst1);
              
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }
    protected void ddlRc_SelectedIndexChanged(object sender, EventArgs e)
    {
        ddlCourseCategry.SelectedValue = "0";
        ddlCourseCategry_SelectedIndexChanged(ddlCourseName, EventArgs.Empty);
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
                              where s.CourseCategoryID == courseCatId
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
                EConnect.NIELIT.Course cr = context.Courses.Find(cid);
                if (cr != null)
                {
                    var ApplicationList = from p in context.ApplicationTypes
                                          where p.CourseTypeID == cr.CourseTypeID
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
            if (AppTypeId > 0)
            {
                using (EConnectContext context = new EConnectContext())
                {
                    Int32 CourseId = Convert.ToInt32(ddlCourseName.SelectedValue);
                    ListItem lst1 = new ListItem("--Select One--", "0");
                    var courses = from s in context.ExaminationCycles
                                  join a in context.ApplicationTypes on s.Course.CourseTypeID equals a.CourseTypeID
                                  where s.CourseID == CourseId
                                  select new { ValueField = s.ID, TextField = s.Name };
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlExamCycle, courses.Distinct(), lst1);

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
            using (var context = new EConnectContext())
            {
                ListItem lst = new ListItem("--Select One--", "0");
                if (courseId > 0)
                {
                    EConnect.NIELIT.Course currentcourse = context.Courses.Find(courseId);
                    var courses = (from s in context.Exams
                                   where s.CourseID == courseId && s.ExaminationCycleID == ExamCycleId
                                   select new { ValueField = s.ExamYear, TextField = s.ExamYear }).Distinct();
                    courses = courses.OrderByDescending(s => s.ValueField);
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlExamYear, courses, lst);
                    ddlExamYear_SelectedIndexChanged(ddlExamYear, EventArgs.Empty);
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
            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
            using (EConnectContext context = new EConnectContext())
            {
                ListItem lst = new ListItem("--Select One--", "0");
                if (courseId > 0)
                {
                    var courses = (from s in context.Exams
                                   where s.CourseID == courseId && s.ExaminationCycleID == ExamCycleId && s.ExamYear == examYear
                                   && s.DateOfPublishingOfTimeTable != null
                                   select new { ValueField = s.ID, TextField = s.Name }).Distinct();
                    courses = courses.OrderByDescending(s => s.ValueField);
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
    protected void ddlExamName_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            //BreadCrumb1.Render();
            if (ddlExamName.SelectedValue != "0")
            {
                using (EConnectContext context = new EConnectContext())
                {
                    Int32 applicationStatus = Convert.ToInt32(enmCertificateExamApplicationStatus.ApplicationVerifiedByRegionalCentreAndForwardedToExaminationWing);
                    Int32 applType = Convert.ToInt32(ddlAppType.SelectedValue);
                    Int32 examID = Convert.ToInt32(ddlExamName.SelectedValue);
                    Int32 courseId = Convert.ToInt32(ddlCourseName.SelectedValue);
                    Int32 regionalCentreID = Convert.ToInt32(ddlRc.SelectedValue);
                    divBatchDetails.Visible = true;
                    if (context.Exams.Find(examID).IsBatchProcessable)
                    {
                      
                        lblApplicationsDetails.Visible = false;
                    
                    }
                    else
                    {
                      
                        var appls = context.CertificateExamApplications.Where(a => a.ExamID == examID && (a.ApplicationStatusID == applDirectStatusID || a.ApplicationStatusID == applInstituteStatusID || a.ApplicationStatusID == applicationStatus) && a.PaymentStatusID != paymentPendingStatusID && a.FinalSubmitted == true && a.DemandNoteID != null
                                     && context.DemandNotes.Any(s => s.ID == a.DemandNoteID && (s.PaymentStatusID == 2 || s.PaymentStatusID == 4) && (s.OnlineTransactionID != null || s.NEFTTransactionID != null || s.CSCTransaction_ID != null)));


                        if (ddlRc.SelectedValue != "0")
                        {
                            appls = appls.Where(b => b.RegionalCenterID == regionalCentreID);
                        }
                        if (appls != null)
                        {
                            

                            lblApplicationsDetails.Text = " Total Number of Applications: " + appls.Count();
                            lblApplicationsDetails.Visible = true;
                           // btnPendingCount.Visible = true;
                            //gvPendingCount.Visible = true;

                            // con.Close();
                        }

                    }
                };
            }
            else
                divBatchDetails.Visible = false;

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
           // BreadCrumb1.Render();
            ddlCourseCategry.SelectedValue = "0";
            ddlCourseName.SelectedValue = "0";
            ddlAppType.SelectedValue = "0";
            ddlExamCycle.SelectedValue = "0";
            ddlExamYear.SelectedValue = "0";
            ddlExamName.SelectedValue = "0";
            ddlRc.SelectedValue = "0";
            lblApplicationsDetails.Visible = false;
           
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void btnDownload_Click(object sender, EventArgs e)
    {
        OleDbConnection connection = new OleDbConnection();
        OleDbCommand command = new OleDbCommand();
        string mdbFilePath = "";
        String filename = "";
        //String directoryName = "";

        try
        {
            context = new EConnectContext();
            DataTable dtTbl = new DataTable();
            Int32 completed = Convert.ToInt32(enmBatchStatus.Completed);
            Int32 applicationStatus = Convert.ToInt32(enmCertificateExamApplicationStatus.ApplicationVerifiedByRegionalCentreAndForwardedToExaminationWing);
            Int32 CourseId = Convert.ToInt32(ddlCourseName.SelectedValue);
            Course currentCourse = context.Courses.Find(CourseId);
            Int32 examId = Convert.ToInt32(ddlExamName.SelectedValue);
            Int32 regCentreId = Convert.ToInt32(ddlRc.SelectedValue);
            if (currentCourse.enmCourseType == enmCourseType.CertificationExam)
            {

                if (regCentreId != 0)
                {
                    string regCentreCode = context.RegionalCenters.Find(regCentreId).Code;
                    string courseCode = currentCourse.Code.ToString();
                    filename = regCentreCode + "_" + courseCode + "_" + ddlExamName.SelectedItem.Text.Replace(" ", "").Replace(",", "_") + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".mdb";
                }
                else
                {
                    string courseCode = currentCourse.Code.ToString();
                    filename = courseCode + "_" + ddlExamName.SelectedItem.Text.Replace(" ", "").Replace(",", "_") + "_" + DateTime.Now.ToString("ddMMyyyyHHmm") + ".mdb";
                }
            }
            mdbFilePath = Server.MapPath("~/Download/" + filename);
            if (System.IO.File.Exists(mdbFilePath))
                System.IO.File.Delete(mdbFilePath);

            System.IO.File.Copy(Server.MapPath("~/Download/Database_format_CCC_for_Cert.mdb"), mdbFilePath);
            string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Jet OLEDB:Database Password=NielitCCC@135!;Persist Security Info=False;";        //for live
           // string connect = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + mdbFilePath + ";Jet OLEDB:Database Password=NielitCCC@135!;Persist Security Info=False;";       // for local  
            connection.ConnectionString = connect;
            connection.Open();
            //command = new OleDbCommand("delete from  [MS Access;Database=" + mdbFilePath + "].[Exam_Database]", connection);
            command = new OleDbCommand("delete from [Exam_Database]", connection);
            command.ExecuteNonQuery();
            String sqlStr = "";
            String sql = "";

            if (context.Exams.Find(examId).IsBatchProcessable)
            {

                sql = " SELECT DISTINCT C.ID AS APPL_ID ,C.DATE AS APPL_DATE ,C.NUMBER AS APPL_NUMBER ,C.ID AS SR_NO," +
                        " UPPER(CYCLE.NAME) AS EXAM_CYCLE_NAME,UPPER(DATENAME(M, STR(EXM.EXAM_MONTH) + '/1/2011')) AS EXAM_MONTH ,EXM.EXAM_YEAR AS EXAM_YEAR," +
                        " UPPER(C.NAME) AS NAME , UPPER(C.FATHER_NAME) AS FNAME , UPPER(C.MOTHER_NAME) AS MNAME ,   UPPER(C.GUARDIAN_NAME) AS GNAME , REPLACE(CONVERT(VARCHAR,C.DOB,106),' ','-') AS DOB," +
                        " CASE C.GENDER WHEN 'MALE' THEN 'M' ELSE 'F' END AS GENDER, EDU.CODE   AS H_Q, UPPER(C.COR_ADDRESS1) AS ADDRESS_LINE1 ,UPPER(C.COR_ADDRESS2) AS ADDRESS_LINE2 ,UPPER(C.COR_ADDRESS3) AS ADDRESS_LINE3 , UPPER(C.COR_CITY_NAME) AS CITY ,UPPER(LOC1.NAME)  AS STATE," +
                        " UPPER(LOC2.NAME) AS DISTRICT,  C.COR_PIN_CODE AS PINCODE ,C.MOBILE AS MOBILE_NO , C.EMAIL AS EMAIL ,CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'DIRECT' ELSE  ACC.ACCREDITATION_NUMBER END AS CCC_NO, CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'DIRECT' ELSE  UPPER(INS.NAME) END AS INSTITUTE_NAME ," +
                        " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'DIRECT' ELSE UPPER(INS.ADDRESS1) + ', ' + ISNULL(UPPER(INS.ADDRESS2),'') + ' ' +ISNULL(UPPER(INS.ADDRESS3),'')+ ' '+ UPPER(INS.CITY_NAME) +',' + UPPER(LOC3.NAME) END AS INSTITUTE_ADDR ," +
                        " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'OTH' ELSE 'AIC' END AS INS_STATUS , " +
                        " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'NA' ELSE (SELECT UPPER(NAME) FROM LOCATION  WHERE ID = INS.State_ID )  END AS INS_STATE , " +
                        " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'NA' ELSE (SELECT UPPER(NAME) FROM LOCATION  WHERE ID = INS.District_ID ) END AS INS_DISTRICT , " +
                        " CENTER1.CODE AS EXAM_CENTER1 ,CENTER2.CODE AS EXAM_CENTER2 ,OCC.CODE AS OCCUPATION,CATG.CODE AS CATEGORY," +
                        " CASE C.ALREADY_APPLIED WHEN 'TRUE' THEN 'Y' ELSE 'N'  END  AS ALREADY_APPLIED , " +
                        " UPPER(PREVEXMCYCLE.NAME) AS PREV_EXAM_CYCLE ,PREVEXM.EXAM_MONTH AS PREV_EXM_MONTH ,PREVEXM.EXAM_YEAR AS PREV_EXM_YEAR, C.PREVIOUS_ROLL_NUMBER AS PREV_ROLL_NUMBER, " +
                        " C.ROLL_NUMBER AS ROLL_NUMBER,C.EXAM_CENTRE_NAME AS EXAM_CENTRE_NAME ,C.EXAM_BATCH_NUMBER AS EXAM_BATCH_NUMBER ," +
                        " C.EXAM_CENTRE_ADDRESS AS EXAM_CENTRE_ADDRESS,C.REPORTING_TIME AS REPORTING_TIME ,C.DATE_OF_EXAM  AS DATE_OF_EXAM ,RES.CODE  AS RESULT, " +
                        " C.IS_DISABILITY AS DISABILITY, DS.NAME AS DISABILITYTYPE, C.DISABILITY_PERCENTAGE AS DISABILITYPERCENT, C.Apaar_ID as ApaarId " +
                        " FROM CERTIFICATE_EXAM_APPLICATION C LEFT OUTER JOIN EXAM PREVEXM ON C.PREVIOUS_EXAM_ID = PREVEXM.ID" +
                        " LEFT OUTER JOIN DISABILITY_TYPE DS ON C.DISABILITY_TYPE_ID = DS.ID " +
                        " LEFT OUTER JOIN   EXAM_CYCLE PREVEXMCYCLE ON PREVEXM.EXAMN_CYCLE_ID = PREVEXMCYCLE.ID LEFT OUTER JOIN INSTITUTE INS ON C.INSTITUTE_ID = INS.ID" +
                        " LEFT OUTER JOIN INTITUTE_ACCREDITATION_DETAIL ACC ON C.COURSE_ID = ACC.COURSE_ID AND  C.INSTITUTE_ID = ACC.INSTITUTE_ID" +
                        " LEFT OUTER JOIN  LOCATION LOC3  ON INS.STATE_ID = LOC3.ID LEFT OUTER JOIN  RESULT_GRADING RES ON C.RESULT_GRADE_ID = RES.ID ,  " +
                        " BATCH_ITEM B,BATCH BAT, EXAM EXM , EXAM_CYCLE CYCLE,EDUCATIONAL_QUALIFICATION EDU," +
                        " LOCATION LOC2 ,  EXAM_CENTER CENTER1 ,EXAM_CENTER CENTER2," +
                        " OCCUPATION OCC ,CAST_CATEGORY CATG,LOCATION LOC1 " +
                        " WHERE C.BATCH_ITEM_ID = B.ID  AND  B.BATCH_ID = BAT.ID AND C.EXAM_ID = EXM.ID AND EXM.EXAMN_CYCLE_ID = CYCLE.ID " +
                        " AND C.EDUCATIONAL_QUALIFICATION_ID =EDU.ID  AND  C.COR_DISTRICT_ID =LOC2.ID" +
                         " AND C.EXAM_ID =" + examId + "";
                if (regCentreId != 0)
                    sql = sql + "AND C.REGIONAL_CENTER_ID = " + regCentreId + "";

                sql = sql + " AND C.APPLICATION_STATUS_ID =" + applicationStatus + " AND C.EXAM_CENTER1_ID = CENTER1.ID AND C.EXAM_CENTER2_ID = CENTER2.ID " +
                   " AND C.OCCUPATION_ID = OCC.ID AND C.CAST_CATEGORY_ID =CATG.ID  AND C.COR_STATE_ID =LOC1.ID " +
                   " AND C.DEMAND_NOTE_ID IS NOT NULL AND EXISTS ( SELECT ID FROM DEMAND_NOTE WHERE ID = DEMAND_NOTE_ID AND STATUS_ID IN ( 2 ,4) AND (ONLINE_TRANSACTION_ID IS NOT NULL OR NEFT_TRANSACTION_ID IS NOT NULL OR CSC_TRANSACTION_ID IS NOT NULL))";

             
            }
            else
            {

                // string sqlUpdateStatus = "UPDATE Certificate_Exam_Application SET Application_Status_ID=" + applicationStatus + " WHERE Course_ID=" + CourseId + " and Application_Status_ID in(" + applInstituteStatusID + "," + applDirectStatusID + ") and Exam_ID=" + examId + " and Regional_Center_ID=" + regCentreId + " and Final_Submitted=1 and Payment_Status_ID !=" + paymentPendingStatusID;
                // context.Database.ExecuteSqlCommand(sqlUpdateStatus);
                SqlParameter[] param1 = { new SqlParameter("@applicationStatus", applicationStatus),
                                            new SqlParameter("@CourseId", CourseId),
                                                new SqlParameter("@applInstituteStatusID", applInstituteStatusID),
                                                    new SqlParameter("@applDirectStatusID", applDirectStatusID),
                                                        new SqlParameter("@examId", examId),
                                                            new SqlParameter("@regCentreId", regCentreId),
                                                                new SqlParameter("@paymentPendingStatusID", paymentPendingStatusID),
                                                };
                string sqlUpdateStatus = "UPDATE Certificate_Exam_Application SET Application_Status_ID=@applicationStatus WHERE Course_ID=@CourseId and Application_Status_ID in(@applInstituteStatusID,@applDirectStatusID) and Exam_ID=@examId and Regional_Center_ID=@regCentreId and Final_Submitted=1 and Payment_Status_ID !=@paymentPendingStatusID ";
                context.Database.ExecuteSqlCommand(sqlUpdateStatus, param1);

                context.SaveChanges();

                sql = " SELECT DISTINCT C.ID AS APPL_ID ,C.DATE AS APPL_DATE ,C.NUMBER AS APPL_NUMBER ,C.ID AS SR_NO," +
                      " UPPER(CYCLE.NAME) AS EXAM_CYCLE_NAME,UPPER(DATENAME(M, STR(EXM.EXAM_MONTH) + '/1/2011')) AS EXAM_MONTH ,EXM.EXAM_YEAR AS EXAM_YEAR," +
                      "  UPPER(C.NAME) AS NAME , UPPER(C.FATHER_NAME) AS FNAME , UPPER(C.MOTHER_NAME) AS MNAME ,   UPPER(C.GUARDIAN_NAME) AS GNAME , REPLACE(CONVERT(VARCHAR,C.DOB,106),' ','-') AS DOB," +
                      " CASE C.GENDER WHEN 'MALE' THEN 'M'  WHEN 'TRANS'  THEN 'T' ELSE 'F' END AS GENDER, EDU.CODE   AS H_Q, UPPER(C.COR_ADDRESS1) AS ADDRESS_LINE1 ,UPPER(C.COR_ADDRESS2) AS ADDRESS_LINE2 ,UPPER(C.COR_ADDRESS3) AS ADDRESS_LINE3 , UPPER(C.COR_CITY_NAME) AS CITY ,UPPER(LOC1.NAME)  AS STATE," +
                      " UPPER(LOC2.NAME) AS DISTRICT,  C.COR_PIN_CODE AS PINCODE ,C.MOBILE AS MOBILE_NO , C.EMAIL AS EMAIL ,CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'DIRECT' ELSE  ACC.ACCREDITATION_NUMBER END AS CCC_NO, CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'DIRECT' ELSE  UPPER(INS.NAME) END AS INSTITUTE_NAME ," +
                      " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'DIRECT' ELSE UPPER(INS.ADDRESS1) + ', ' + ISNULL(UPPER(INS.ADDRESS2),'') + ' ' +ISNULL(UPPER(INS.ADDRESS3),'')+ ' '+ UPPER(INS.CITY_NAME) +',' + UPPER(LOC3.NAME) END AS INSTITUTE_ADDR ," +
                      " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'OTH' ELSE 'AIC' END AS INS_STATUS, " +
                      " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'NA' ELSE (SELECT UPPER(NAME) FROM LOCATION  WHERE ID = INS.State_ID )  END AS INS_STATE, " +
                      " CASE WHEN C.APPLICANT_TYPE_ID = 1 THEN 'NA' ELSE (SELECT UPPER(NAME) FROM LOCATION  WHERE ID = INS.District_ID ) END AS INS_DISTRICT, " +
                      " CENTER1.CODE AS EXAM_CENTER1 ,CENTER2.CODE AS EXAM_CENTER2 ,OCC.CODE AS OCCUPATION,CATG.CODE AS CATEGORY," +
                      " CASE C.ALREADY_APPLIED WHEN 'TRUE' THEN 'Y' ELSE 'N'  END  AS ALREADY_APPLIED , " +
                      " UPPER(PREVEXMCYCLE.NAME) AS PREV_EXAM_CYCLE ,PREVEXM.EXAM_MONTH AS PREV_EXM_MONTH ,PREVEXM.EXAM_YEAR AS PREV_EXM_YEAR, C.PREVIOUS_ROLL_NUMBER AS PREV_ROLL_NUMBER, " +
                      " C.ROLL_NUMBER AS ROLL_NUMBER,C.EXAM_CENTRE_NAME AS EXAM_CENTRE_NAME ,C.EXAM_BATCH_NUMBER AS EXAM_BATCH_NUMBER ," +
                      " C.EXAM_CENTRE_ADDRESS AS EXAM_CENTRE_ADDRESS,C.REPORTING_TIME AS REPORTING_TIME ,C.DATE_OF_EXAM  AS DATE_OF_EXAM ,RES.CODE  AS RESULT, " +
                      " C.IS_DISABILITY AS DISABILITY, DS.NAME AS DISABILITYTYPE, C.DISABILITY_PERCENTAGE AS DISABILITYPERCENT , c.Apaar_ID  As ApaarId" +
                      " FROM CERTIFICATE_EXAM_APPLICATION C LEFT OUTER JOIN EXAM PREVEXM ON C.PREVIOUS_EXAM_ID = PREVEXM.ID " +
                      " LEFT OUTER JOIN DISABILITY_TYPE DS ON C.DISABILITY_TYPE_ID = DS.ID " +
                      " LEFT OUTER JOIN   EXAM_CYCLE PREVEXMCYCLE ON PREVEXM.EXAMN_CYCLE_ID = PREVEXMCYCLE.ID LEFT OUTER JOIN INSTITUTE INS ON C.INSTITUTE_ID = INS.ID" +
                      " LEFT OUTER JOIN INTITUTE_ACCREDITATION_DETAIL ACC ON C.COURSE_ID = ACC.COURSE_ID AND  C.INSTITUTE_ID = ACC.INSTITUTE_ID" +
                      " LEFT OUTER JOIN  LOCATION LOC3  ON INS.STATE_ID = LOC3.ID LEFT OUTER JOIN  RESULT_GRADING RES ON C.RESULT_GRADE_ID = RES.ID ,  " +
                      " EXAM EXM , EXAM_CYCLE CYCLE,EDUCATIONAL_QUALIFICATION EDU," +
                      " LOCATION LOC2 ,  EXAM_CENTER CENTER1 ,EXAM_CENTER CENTER2," +
                      " OCCUPATION OCC ,CAST_CATEGORY CATG,LOCATION LOC1 " +
                      " WHERE C.EXAM_ID = EXM.ID AND EXM.EXAMN_CYCLE_ID = CYCLE.ID " +
                      " AND C.EDUCATIONAL_QUALIFICATION_ID =EDU.ID  AND  C.COR_DISTRICT_ID =LOC2.ID" +
                      " AND c.Exam_ID =" + examId + "";
                if (regCentreId != 0)
                    sql = sql + "AND C.REGIONAL_CENTER_ID = " + regCentreId + "";
                sql = sql + " AND C.APPLICATION_STATUS_ID =" + applicationStatus + " AND C.EXAM_CENTER1_ID = CENTER1.ID AND C.EXAM_CENTER2_ID = CENTER2.ID " +
                " AND C.OCCUPATION_ID = OCC.ID AND C.CAST_CATEGORY_ID =CATG.ID  AND C.COR_STATE_ID =LOC1.ID  " +
                " AND C.DEMAND_NOTE_ID IS NOT NULL AND EXISTS ( SELECT ID FROM DEMAND_NOTE WHERE ID = DEMAND_NOTE_ID AND STATUS_ID IN ( 2 ,4) AND (ONLINE_TRANSACTION_ID IS NOT NULL OR NEFT_TRANSACTION_ID IS NOT NULL OR CSC_TRANSACTION_ID IS NOT NULL))";

                
            }
            dtTbl = DbUtility.GetDataTable(sql, new EConnect.Connections.SqlCon(), null, CommandType.Text, false);
            if (dtTbl.Rows.Count > 0)
            {
                for (int i = 0; i < dtTbl.Rows.Count; i++)
                {
                    string encryptedApaarID = dtTbl.Rows[i]["ApaarId"].ToString();
                    string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);

                    sqlStr = " insert into [MS Access;Database=" + mdbFilePath + "].[Exam_Database] (Application_ID, Application_Date, Application_Number, " +
                                    " sr_no, exam_cycle_name,exam_month,exam_year, NAME, F_NAME, M_NAME, G_Name, D_O_B, SEX, H_Qual, ADD1 ,ADD2,  ADD3," +
                                    " CITY, STATE, District, PINCODE, PH_NO_C, EMAIL_C, CCC_NO, INST_NAME, INST_ADD, INST_STATUS,INST_STATE,INST_DISTRICT, TH_CENT_CH," +
                                    " SEC_TH_CEN,  OCCUPATION,  CATEGORY, Disability, DisabilityType, DisabilityPercent, PREV_APP,prev_exam_cycle_name,  PREV_M,  PREV_YEAR,  PREV_ROLL, " +
                                    " Rollno,cent_allot,cent_add,batch,rep_time,Result,ApaarId ";
                    if (!String.IsNullOrEmpty(dtTbl.Rows[i]["Date_of_Exam"].ToString()))
                        sqlStr += ",examDate ";
                    sqlStr += "      ) " +
                                    " values(val('" + dtTbl.Rows[i]["appl_id"] + "')," +
                                    " #" + dtTbl.Rows[i]["appl_date"] + "#, '" + dtTbl.Rows[i]["appl_number"] + "', val('" + dtTbl.Rows[i]["sr_no"] + "'),'" + dtTbl.Rows[i]["exam_cycle_name"] + "','"
                                    + dtTbl.Rows[i]["exam_month"].ToString() + "','" + dtTbl.Rows[i]["exam_year"].ToString() + "', '" + dtTbl.Rows[i]["name"].ToString().Replace("'", "''") + "', '" + dtTbl.Rows[i]["fname"].ToString().Replace("'", "''") + "', '" + dtTbl.Rows[i]["mname"].ToString().Replace("'", "''") + "','"
                                    + dtTbl.Rows[i]["gname"].ToString().Replace("'", "''") + "', #" + dtTbl.Rows[i]["DOB"].ToString() + "#, '" + dtTbl.Rows[i]["gender"] + "', '" + dtTbl.Rows[i]["H_Q"] + "', '" + dtTbl.Rows[i]["address_line1"].ToString().Replace("'", "''")
                                    + "', '" + dtTbl.Rows[i]["address_line2"].ToString().Replace("'", "''") + "', '" + dtTbl.Rows[i]["address_line3"].ToString().Replace("'", "''") + "', '" + dtTbl.Rows[i]["city"].ToString().Replace("'", "''") + "', '" + dtTbl.Rows[i]["state"]
                                    + "', '" + dtTbl.Rows[i]["district"] + "', val('" + dtTbl.Rows[i]["pincode"] + "'), '" + dtTbl.Rows[i]["mobile_no"].ToString() + "', '"
                                    + dtTbl.Rows[i]["email"] + "','" + dtTbl.Rows[i]["ccc_no"] + "','" + dtTbl.Rows[i]["institute_name"].ToString().Replace("'", "''") + "','"
                                    + dtTbl.Rows[i]["institute_addr"].ToString().Replace("'", "''") + "', '" + dtTbl.Rows[i]["ins_status"] + "', '" + dtTbl.Rows[i]["INS_STATE"].ToString().Trim() + "', '" + dtTbl.Rows[i]["INS_DISTRICT"].ToString().Trim() + "', '" + dtTbl.Rows[i]["exam_center1"].ToString().Trim() + "','" + dtTbl.Rows[i]["exam_center2"].ToString().Trim()
                                    + "', '" + dtTbl.Rows[i]["occupation"] + "', '" + dtTbl.Rows[i]["category"] + "', '" + dtTbl.Rows[i]["Disability"] + "', '" + dtTbl.Rows[i]["DisabilityType"] + "', '" + dtTbl.Rows[i]["DisabilityPercent"] + "', '" + dtTbl.Rows[i]["already_applied"]
                                    + "', '" + dtTbl.Rows[i]["prev_exam_cycle"] + "','" + dtTbl.Rows[i]["prev_exm_month"] + "', '" +
                                    dtTbl.Rows[i]["prev_exm_year"] + "','" + dtTbl.Rows[i]["prev_roll_number"] + "','" + dtTbl.Rows[i]["Roll_Number"] + "',' " +
                                    dtTbl.Rows[i]["Exam_Centre_Name"].ToString().Replace("'", "''").Trim() + "','" + dtTbl.Rows[i]["Exam_Centre_Address"].ToString().Replace("'", "''") + "','" + dtTbl.Rows[i]["Exam_Batch_Number"].ToString().Replace("'", "''") + "','" +
                                    dtTbl.Rows[i]["Reporting_Time"].ToString().Replace("'", "''") + "','" + dtTbl.Rows[i]["Result"].ToString().Replace("'", "''") +
"','" + decryptedApaarID + "'";
                    if (!String.IsNullOrEmpty(dtTbl.Rows[i]["Date_of_Exam"].ToString()))
                        sqlStr += ",#" + dtTbl.Rows[i]["Date_of_Exam"] + "# ";
                    sqlStr += ")";

                    command = new OleDbCommand(sqlStr, connection);
                    command.ExecuteNonQuery();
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
        finally { context.Dispose(); }
    }
}