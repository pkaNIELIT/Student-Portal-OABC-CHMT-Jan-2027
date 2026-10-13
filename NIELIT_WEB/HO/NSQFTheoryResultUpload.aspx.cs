using DocumentFormat.OpenXml.Vml;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using Independentsoft.Office.Diagrams;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Drawing;
using System.IdentityModel.Metadata;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using ZXing;

public partial class HO_NSQFTheoryResultUpload : BasePage
{

    string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    SqlDataAdapter da = new SqlDataAdapter();

    int currentRoleId = 0;
    Int32 loginUserNo = 0;
    UserType loginUserType;
    Int64 entityID = 0;


    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            //if (IsSessionAlive() == false)
            //    Response.Redirect("../Index.aspx");

            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);

            //if (!UserManager.HasRight(currentRoleId, enmRight.View))
            //{
            //    Response.Write("Sorry! You don't have rights  to view this page");
            //    Response.End();
            //}

            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);

            if (!IsPostBack)
            {
                BindExamYear();
                gvMismatchReport.Visible = false;                                                  //added on 9th march 2026
                gvAlreadyUploaded.Visible = false;                                                 //added on 9th march 2026
                PagingBar1.Visible = false;                                                       //added on 9th march 2026
            }                                                                                      //added on 9th march 2026

        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void BindExamYear()
    {

        var currentYear = DateTime.Today.Year ;
        for (int i = 0; i <= 7; i++)
        {
            ddl_year.Items.Add((currentYear - i).ToString());
        }
        //ddl_year.Items.Insert(0, new ListItem("--Select One--", "--Select One--"));
    }
    protected void ddl_year_SelectedIndexChanged1(object sender, EventArgs e)
    {
        //if (Convert.ToInt32(ddl_year.SelectedValue.Trim()) != 0 && Convert.ToInt32(ddl_exam_month.SelectedValue.Trim()) != 0)
        //{
        //    bind_course_Name();
        //} 
        ddl_exam_month.Enabled = true;
        ddl_year.Enabled = false;
    }
    protected void ddl_exam_month_SelectedIndexChanged(object sender, EventArgs e)
    {
        //if (Convert.ToInt32(ddl_year.SelectedValue.Trim()) != 0 && Convert.ToInt32(ddl_exam_month.SelectedValue.Trim()) != 0)
        //{
        //    bind_course_Name();
        //}           

        ddl_exam_month.Enabled = false;
        ddl_course_type.Enabled = true;
    }
    protected void ddl_course_name_SelectedIndexChanged(object sender, EventArgs e)
    {
        ddl_course_name.Enabled = true;
        ddl_course_type.Enabled = false;
    }
    protected void ddl_course_type_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindCourseName();
        ddl_course_type.Enabled = false;
        ddl_course_name.Enabled = true;
    }
    protected void BindCourseName()
    {
        DataSet ds = new DataSet();
        int exam_year = Convert.ToInt32(ddl_year.SelectedValue.Trim());
        int exam_month = Convert.ToInt32(ddl_exam_month.SelectedValue.Trim());
        int course_type = Convert.ToInt32(ddl_course_type.SelectedValue.Trim());
        SqlConnection con = new SqlConnection(constr);
        using (SqlCommand scCommand = new SqlCommand("NSQF_Course_Name", con))
        {
            try
            {
                scCommand.CommandType = CommandType.StoredProcedure;
                scCommand.Parameters.Add("@Pexam_month", SqlDbType.Int).Value = exam_month;
                scCommand.Parameters.Add("@Pexam_year", SqlDbType.Int).Value = exam_year;
                scCommand.Parameters.Add("@Option", SqlDbType.Int).Value = course_type;
                //scCommand.Parameters.Add("@course_id", SqlDbType.Int).Value = -1;
                scCommand.CommandTimeout = 50000;
                if (scCommand.Connection.State == ConnectionState.Closed)
                {
                    scCommand.Connection.Open();
                }
                da = new SqlDataAdapter(scCommand);
                da.Fill(ds);
                if (ds.Tables[0].Rows.Count > 0)
                {
                    ddl_course_name.DataSource = ds;
                    ddl_course_name.DataTextField = "Name";
                    ddl_course_name.DataValueField = "ID";
                    ddl_course_name.DataBind();
                    ddl_course_name.Items.Insert(0, new ListItem("--Select One--", "0"));
                    //ddl_course_name.Items.Insert(1, new ListItem("All course in excel sheet", "01"));
                }
            }
            catch (Exception ex)
            {
                ShowAlert(ex.Message, true);
            }
            finally
            {
                scCommand.Connection.Close();
            }
        }
    }
    private bool ContainsInvalidCharacters(string str, char[] invalidChars)
    {       
        return str.IndexOfAny(invalidChars) != -1;
    }
    private bool ValidateData(DataTable table, out int errorRow, out string errorColumn, out List<string> errorMessages)
    {
        errorRow = -1;
        errorColumn = "";
        errorMessages = new List<string>();        

        char[] invalidChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".ToCharArray();
        
        for (int rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            DataRow row = table.Rows[rowIndex];
            //String courseId = ddl_course_name.SelectedValue;
            //Int32 MaxMarks = Convert.ToInt32(EConnect.Utils.Data.DbUtility.ExecuteScaller("select TheoryPaperMaxMarks  from NSQFTotalPapers t  inner  join  CourseMappingWithNSQFCoursecode c on  t.NSQFLearnHourType = c.NSQFLearnHourType where   c.CourseID =  " + courseId , new EConnect.Connections.SqlCon(), null, CommandType.Text, false));

            String courseId = row["CourseID"].ToString(); // add by ravi
            Int32 MaxMarks = Convert.ToInt32(EConnect.Utils.Data.DbUtility.ExecuteScaller("select top 1 Max_Marks from Module where Module_Type_ID=1 and Course_ID=" + courseId, new EConnect.Connections.SqlCon(), null, CommandType.Text, false));//// add by ravi


            // if (row["Status"] != DBNull.Value && string.Equals(row["Status"].ToString(), "ABSENT", StringComparison.OrdinalIgnoreCase))
            if (row["TestStatus"] != DBNull.Value && string.Equals(row["TestStatus"].ToString(), "ABSENT", StringComparison.OrdinalIgnoreCase))
            {
                if (row["Score Obtained"] != DBNull.Value)
                {
                    string scoreObt = row["Score Obtained"].ToString().Trim();
                    if (scoreObt != "-NA-")
                    {
                        errorRow = rowIndex + 1;
                        errorMessages.Add("Error in Row " + errorRow + ": Marks could not be entered for for Absent candidate.The data must be corrected and re-uploaded.");
                        return false;
                    }
                }
            }
            //else
           // {              
                for (int columnIndex = 0; columnIndex < table.Columns.Count;  columnIndex++)
                {
                    DataColumn column = table.Columns[columnIndex];

                   // if (row[column] != DBNull.Value)
                   // {
                        string strValue = row[column].ToString().Trim();
                       
                        decimal tempValue ;
                        if (!string.IsNullOrWhiteSpace(strValue)) 
                        {
                            if (column.ColumnName.Equals("Registration No", StringComparison.OrdinalIgnoreCase))
                            {
                                if (ContainsInvalidCharacters(strValue, invalidChars) || !decimal.TryParse(strValue, out tempValue))
                                {
                                    errorRow = rowIndex + 1;
                                    errorColumn = column.ColumnName;
                                    errorMessages.Add("Error in Row " + errorRow + ", Column " + errorColumn + ": Invalid characters found in Registration No.The data must be corrected and re-uploaded.");
                                    return false;
                                }

                                // 🔹 2. Ensure Registration No is numeric
                                //if (!decimal.TryParse(strValue, out _))
                                //{
                                //    errorRow = rowIndex + 1;
                                //    errorColumn = column.ColumnName;
                                //    errorMessages.Add("Error in Row " + errorRow + ", Column " + errorColumn + ": Registration No must be numeric.");
                                //    return false;
                                //}
                            }
                        }

                    if (column.ColumnName.Equals("Score Obtained", StringComparison.OrdinalIgnoreCase))
                    {
                        if (decimal.TryParse(strValue, out tempValue))
                        {
                            if (tempValue < 0 || tempValue > MaxMarks)
                            {
                                errorRow = rowIndex + 1;
                                errorColumn = column.ColumnName;
                                errorMessages.Add("Error in Row " + errorRow + ", Column " + errorColumn + ": Score Obtained should be between 0 and"+ MaxMarks+".The data must be corrected and re-uploaded.");
                                return false;
                            }
                        }
                    }
                    if (column.ColumnName.Equals("Maximum Score", StringComparison.OrdinalIgnoreCase) )
                    {

                        if (decimal.TryParse(strValue, out tempValue))
                        {
                            if (tempValue != MaxMarks)
                            {
                                errorRow = rowIndex + 1;
                                errorColumn = column.ColumnName;
                                errorMessages.Add("Error in Row " + errorRow + ", Column " + errorColumn + ":Maximum  score could  not  be other  than  100.The data must be corrected and re-uploaded.");
                                return false;
                            }
                        }
                    }
                        //}
                   // }   
                }               
           // }
        }
        if (errorMessages.Count > 0)
        {
            ShowAlert(string.Join("<br/>", errorMessages), true);
            return false;
        }
        return true;
    }
    protected void btnUpload_Click(object sender, EventArgs e)
    {
       // Int64 tempTableCount = 0;
        bool isValid = true;
        try
        {
            int cgetCourseID = 0;
            int ExamId = 0;
            Int32 ExamMonth = Convert.ToInt32(ddl_exam_month.SelectedValue);
            Int32 ExamYear = Convert.ToInt32(ddl_year.SelectedValue);
            Int32 CourseId = Convert.ToInt32(ddl_course_name.SelectedValue);
            string CourseCode = string.Empty;
            string filepath = Server.MapPath("../UploadedFiles");
            string fileName = "fl" + DateTime.Now.ToString("ddMMyyyyhhhhss") + "_" + flUpload.FileName;
            flUpload.SaveAs(filepath + "/" + fileName);
            string _path = (filepath + "/" + fileName);
            string ext = System.IO.Path.GetExtension(this.flUpload.PostedFile.FileName);
            string excelConnectionString = "";

            if (ext.ToUpper() == ".XLS")
                excelConnectionString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0; data Source={0}; Extended Properties=\"Excel 8.0;HDR=Yes;IMEX=1\";", _path);
            else if (ext.ToUpper() == ".XLSX")
                excelConnectionString = string.Format("Provider=Microsoft.ACE.OLEDB.12.0;Data Source={0};Extended Properties=\"Excel 12.0 Xml;HDR=Yes;IMEX=1\";", _path);
            else
            {
                ShowAlert("Please Choose .XLS/.XLSX Extension File", true);
            }

            OleDbConnection Econ = new OleDbConnection(excelConnectionString);
            //string Query = string.Format("Select [Candidate_Name],[Enrollment_No],[Registration_No],Domain,[Course],[Test_Name],[Exam_Date],[Submission_Date],[Test_Start_Time],[Test_End_Time],[Questions_Attempted],[Correct_Attempts],[Maximum_Score],[Score_Obtained],Status FROM [{0}]", "Sheet1$");
            string Query = string.Format("SELECT * FROM [Sheet1$]");
            OleDbCommand Ecom = new OleDbCommand(Query, Econ);
            Econ.Open();

            DataSet ds = new DataSet();
           
            OleDbDataAdapter oda = new OleDbDataAdapter(Query, Econ);
            oda.Fill(ds);
            Econ.Close();
            DataTable Exceldt = ds.Tables[0];

            Exceldt.AcceptChanges();
            
            
            Exceldt.Columns.Add("UploadedFileName", typeof(string));
            Exceldt.Columns.Add("WhetherProcessed", typeof(int));
            Exceldt.Columns.Add("ExamId", typeof(int));
            Exceldt.Columns.Add("RcId", typeof(string));
            Exceldt.Columns.Add("ModuleShortName", typeof(string));
            Exceldt.Columns.Add("CourseCode", typeof(string));
            Exceldt.Columns.Add("EnterBy", typeof(Int64));                   //added these two columns in table
            Exceldt.Columns.Add("EnterDate", typeof(DateTime));             //added these two columns in table
            Exceldt.Columns.Add("CourseID", typeof(int));
            foreach (DataRow row in Exceldt.Rows)
            {

                string testName = row["Test Name"].ToString().Trim();
                CourseCode = testName.Length >= 4 ? testName.Substring(0, 4).ToUpper() : "";
                string ModuleShortName = testName.Length >= 10 ? testName.Substring(0, 10).ToUpper() : "";
                //string enrollmentNo = row["Enrollment No"].ToString().Trim();
                string enrollmentNo = row["Roll Number"].ToString().Trim();
                string rcCode = enrollmentNo.Length >= 2 ? enrollmentNo.Substring(0, 2).ToUpper() : "";
               
                var courseCodeParameters = new List<SqlParameter> { new SqlParameter("@CourseCode", CourseCode) };
                cgetCourseID = Convert.ToInt32(EConnect.Utils.Data.DbUtility.ExecuteScaller("select CourseID from  CourseMappingWithNSQFCoursecode where NSQFCourseCode=@CourseCode", new EConnect.Connections.SqlCon(), courseCodeParameters.ToArray(), CommandType.Text, false)); // add by ravi 
                var parameters = new List<SqlParameter>
                {
                    new SqlParameter("@ExamMonth", ExamMonth),
                    new SqlParameter("@ExamYear", ExamYear),
                    new SqlParameter("@CourseId", CourseId)
                    //new SqlParameter("@CourseId", cgetCourseID)
                };
                ExamId = Convert.ToInt32(EConnect.Utils.Data.DbUtility.ExecuteScaller("select ID from exam where Exam_Month =@ExamMonth and exam_year =@ExamYear  and Course_ID = @CourseId ", new EConnect.Connections.SqlCon(), parameters.ToArray(), CommandType.Text, false));
                
                row["CourseCode"] = CourseCode;
                row["UploadedFileName"] = fileName;
                row["WhetherProcessed"] = 0;
                row["ExamId"] = ExamId;                                                 
                row["RcId"] = rcCode;
                row["ModuleShortName"] = ModuleShortName;
                row["EnterBy"] = entityID;               // from session  //added these two columns in table
                row["EnterDate"] = DateTime.Now;
                row["CourseID"] = cgetCourseID; //added these two columns in table

            }

            DataTable mismatchData = new DataTable();
            mismatchData.Columns.Add("EnrollmentNo", typeof(string));
            mismatchData.Columns.Add("RegistrationNo", typeof(string));
            mismatchData.Columns.Add("CourseCode", typeof(string));          
            mismatchData.Columns.Add("ModuleShortName", typeof(string));
                   
            using (SqlConnection sqlConnection = new SqlConnection(constr))
            {
                sqlConnection.Open();
                
                using (SqlBulkCopy sqlBulkCopy = new SqlBulkCopy(sqlConnection))
                {
                    sqlBulkCopy.DestinationTableName = "nsqf_theory_result_upload";

                    int errorRow;
                    string errorColumn;
                    List<string> errorMessages;
                    isValid = ValidateData(Exceldt, out errorRow, out errorColumn, out errorMessages);

                    if (!isValid)
                    {                       
                        string errorMessageString = string.Join("<br/>", errorMessages);
                        ShowAlert(errorMessageString, true);
                        return;
                    }

                    else
                    {
                        var columnMappings = new Dictionary<string, string>
                        {
                            { "Name of the Candidate", "CandidateName" },
                            { "Roll Number", "EnrollmentNo" },
                            { "Registration No", "RegistrationNo" },
                            { "Father Name", "Father_Name" },
                            { "Mother Name", "Mother" },
                            { "Guardian Name", "Guardian_Name" },
                            { "Sex", "Sex" },
                            { "Date of Birth", "DOB" },
                            { "Contact Number", "Contact_Number" },
                            { "EmailID", "EmailID" },
                            { "DomainName", "Domain" },
                            { "CourseCode", "CourseCode" },
                            { "Course", "Course" },
                            { "Test Name", "TestName" },
                            { "Exam Date", "ExamDate" },
                            { "Submission Date", "SubmissionDate" },
                            { "Test Start Time", "TestStartTime" },
                            { "Test End Time", "TestEndTime" },
                            { "Questions Attempted", "QuestionAttempted" },
                            { "No of Correct Attempts", "CorrectAttempt" },
                            { "Maximum Score", "MaximumScore" },
                            { "Score Obtained", "ScoreObtained" },
                            { "TestStatus", "Status" },
                            { "UploadedFileName", "UploadedFileName" },
                            { "WhetherProcessed", "WhetherProcessed" },
                            { "ExamId", "ExamId" },
                            { "RcId", "RcId" },
                            { "ModuleShortName", "ModuleShortName" },
                            { "EnterBy", "EnterBy" },
                            { "EnterDate", "EnterDate" },
                            { "courseID", "courseID" },

                            // { "Candidate Name", "CandidateName" },
                            // { "Enrollment No", "EnrollmentNo" },
                            // { "Registration No", "RegistrationNo" },                         
                            // { "Domain", "Domain" },
                            // { "CourseCode", "CourseCode" },
                            // // { "Course Code", "courseCode" },                            
                            // { "Course", "Course" },
                            // { "Test Name", "TestName" },
                            // { "Exam Date", "ExamDate" },
                            // { "Submission Date", "SubmissionDate" },
                            // { "Test Start Time", "TestStartTime" },
                            // { "Test End Time", "TestEndTime" },
                            // { "Questions Attempted", "QuestionAttempted" },
                            // { "Correct Attempts", "CorrectAttempt" },
                            // { "Maximum Score", "MaximumScore" },
                            // { "Score Obtained", "ScoreObtained" },
                            // { "Status", "Status" },
                            // { "UploadedFileName", "UploadedFileName" },
                            // { "WhetherProcessed", "WhetherProcessed" },
                            // { "ExamId", "ExamId" },
                            // { "RcId", "RcId" },
                            // { "ModuleShortName", "ModuleShortName" },
                            // { "EnterBy", "EnterBy" },
                            // { "EnterDate", "EnterDate" },

                        };

                        foreach (var mapping in columnMappings)
                            sqlBulkCopy.ColumnMappings.Add(mapping.Key, mapping.Value);

                        string selectedCourseCode = "";
                        string courseId = ddl_course_name.SelectedValue;
                        
                        List<Tuple<string, string>> missingRegistrations = new List<Tuple<string, string>>();
                        int validRegistrationCount = 0;
                        int alreadyUploadedCount = 0;


                        if (!string.IsNullOrEmpty(courseId))
                        {
                            var ccParameters = new List<SqlParameter>
                            {
                                new SqlParameter("@courseId", courseId)
                            };

                            object result = EConnect.Utils.Data.DbUtility.ExecuteScaller(
                                "select  NSQFCourseCode  from  CourseMappingWithNSQFCoursecode  where  CourseID= @courseId",
                                new EConnect.Connections.SqlCon(), ccParameters.ToArray(), CommandType.Text, false
                            );

                            if (result != null)
                            {
                                selectedCourseCode = result.ToString();  
                            }
                        }
                      
                            // this point get select course by dropdown
                          var   courseRows = Exceldt.AsEnumerable()
                                .Where(row => row["CourseCode"] != DBNull.Value &&
                                                row["CourseCode"].ToString().Trim().Normalize() == selectedCourseCode.Trim().Normalize())
                                                .ToList();

                        //ExamYear ExamMonth
                        courseRows = courseRows.AsEnumerable()
                                .Where(row => row["Exam Month"] != DBNull.Value &&
                                                row["Exam Month"].ToString().Trim().Normalize() == ExamMonth.ToString().Trim().Normalize()
                                                && row["Exam Year"] != DBNull.Value &&
                                                row["Exam Year"].ToString().Trim().Normalize() == ExamYear.ToString().Trim().Normalize())
                                                .ToList();

                        if (!courseRows.Any())
                        {
                            throw new Exception("No data found for the selected course.");
                        }

                        DataTable filteredTable = courseRows.CopyToDataTable(); 
                        DataTable validTable = Exceldt.Clone();
                        DataTable invalidTable = Exceldt.Clone();
                        DataTable alreadyUploadedTable = Exceldt.Clone();

                        Int64 uploadedResultRecordsCount = courseRows.Count();

                        Int64 appliedCandidateCount = 0;

                        var candidateCountParams = new List<SqlParameter>
                            {
                                new SqlParameter("@ExamMonth", ExamMonth),
                                new SqlParameter("@ExamYear", ExamYear),
                                new SqlParameter("@CourseId", CourseId)
                            };

                        //string appliedQuery = @"
                        //SELECT d.Registration_Number as RegistrationNo,  ( select Short_Name from  module m  where  m.ID = d.Module_ID) as ModuleCode 
                        //FROM Course_Exam_Application_Detail d inner join Course_Exam_Application c on  c.ID =  d.Course_Exam_Appl_ID
                        //WHERE d.Course_ID = @CourseId
                        //    AND d.Exam_ID = (
                        //        SELECT ID 
                        //        FROM exam 
                        //        WHERE Exam_Month = @ExamMonth 
                        //        AND exam_year = @ExamYear 
                        //        AND Course_ID = @CourseId
                        //    )
                        //    AND d.NSQF_Roll_no IS NOT NULL
                        //    AND EXISTS (
                        //        SELECT 1 
                        //        FROM Demand_Note dn  
                        //        where c.Demand_Note_ID = dn.ID                                     
                        //        AND dn.Status_ID in (2,4)
                        //    )";

                        string appliedQuery = @"
                        SELECT d.Registration_Number as RegistrationNo, d.NSQF_Roll_no as EnrollmentNo,  m.Short_Name  as ModuleCode 
                        FROM Course_Exam_Application_Detail d inner join Course_Exam_Application c on  c.ID =  d.Course_Exam_Appl_ID
						join Module m on m.ID = d.Module_ID
                        WHERE d.Course_ID = @CourseId and m.Module_Type_ID = 1
                            AND d.Exam_ID = (
                                SELECT ID 
                                FROM exam 
                                WHERE Exam_Month = @ExamMonth 
                                AND exam_year = @ExamYear 
                                AND Course_ID = @CourseId
                            )
                            AND d.NSQF_Roll_no IS NOT NULL
                            AND EXISTS (
                                SELECT 1 
                                FROM Demand_Note dn  
                                where c.Demand_Note_ID = dn.ID                                     
                                AND dn.Status_ID in (2,4)
                            )";

                        DataTable appliedData = new DataTable();
                        ////using (SqlConnection sqlConn = new EConnect.Connections.SqlCon())
                        //using (SqlConnection sqlConn = new SqlConnection(new EConnect.Connections.SqlCon().ConnectionString))
                        using (SqlConnection sqlConn = new SqlConnection(constr)) 
                        {
                            sqlConn.Open();
                            using (SqlCommand cmd = new SqlCommand(appliedQuery, sqlConn))
                            {
                                cmd.Parameters.AddRange(candidateCountParams.ToArray());
                                SqlDataAdapter da = new SqlDataAdapter(cmd);
                                da.Fill(appliedData);
                            }
                        }

                        appliedCandidateCount = appliedData.Rows.Count;


                        //    string appliedQuery = "   SELECT d.Registration_Number as RegistrationNo," +
                        //    "                                            (SELECT Short_Name FROM module m WHERE m.ID = d.Module_ID) as ModuleCode " +
                        //    "                                            FROM Course_Exam_Application_Detail d" +
                        //    "                                               INNER JOIN Course_Exam_Application c ON c.ID = d.Course_Exam_Appl_ID" +
                        //    "                                               WHERE d.Course_ID = @CourseId" +
                        //    "                                               AND d.Exam_ID = (" +
                        //    "                                                   SELECT ID " +
                        //    "                                                   FROM exam " +
                        //    "                                                   WHERE Exam_Month = @ExamMonth " +
                        //    "                                                     AND exam_year = @ExamYear " +
                        //    "                                                     AND Course_ID = @CourseId" +
                        //    "                                               )" +
                        //    "                                               AND d.NSQF_Roll_no IS NOT NULL" +
                        //    "                                               AND EXISTS (" +
                        //    "                                                   SELECT 1 " +
                        //    "                                                   FROM Demand_Note dn  " +
                        //    "                                                   WHERE c.Demand_Note_ID = dn.ID   " +
                        //    "                                                    AND dn.Status_ID IN (2,4))";


                        //var appliedCandidateCount = 0;
                        //DataTable appliedData = new DataTable();
                        ////string constr = ConfigurationManager.ConnectionStrings["EConnectContext1"].ConnectionString;
                        //using (SqlConnection sqlConn = new SqlConnection(constr))
                        //{
                        //    sqlConn.Open();

                        //    using (SqlCommand cmd = new SqlCommand(appliedQuery, sqlConn))
                        //    {
                        //        cmd.Parameters.AddWithValue("ExamMonth", ExamMonth);
                        //        cmd.Parameters.AddWithValue("ExamYear", ExamYear);
                        //        cmd.Parameters.AddWithValue("CourseId", CourseId);

                        //        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        //        da.Fill(appliedData);

                        //          appliedCandidateCount= appliedData.Rows.Count;
                        //    }
                        //}

                     

                        if (appliedCandidateCount != uploadedResultRecordsCount)
                        {
                            btnMismatch.Visible = true;
                            lblCount.Visible = true;
                            lblCount.Text = "<span style='color: purple; font-family: Arial, sans-serif; font-size: 14px;'>" +
                                            "Uploaded Result Records Count for selected Exam Month, Year, and Course: <b>" + uploadedResultRecordsCount + "</b><br/>" +
                                            "Applied Candidate Records Count for same selection: <b>" + appliedCandidateCount + "</b>" +
                                            "</span><br/>";
                        }
                        else
                        { 
                            btnMismatch.Visible = false;
                            lblCount.Visible = false;
                        }
                       

                        foreach (var row in courseRows)
                        {   
                            string registrationNo = row["Registration No"].ToString();
                            string currentCourseCode = row["CourseCode"].ToString();
                            //string EnrollmentNo = row["Enrollment No"].ToString();
                            string EnrollmentNo = row["Roll Number"].ToString();
                            string moduleShortName = row["ModuleShortName"].ToString();                           
                            
                            if (IsRegistrationValid(registrationNo, currentCourseCode, EnrollmentNo, moduleShortName) == 1)
                            {
                                validTable.ImportRow(row);
                                validRegistrationCount++;
                            }
                            if (IsRegistrationValid(registrationNo, currentCourseCode, EnrollmentNo, moduleShortName) == 0)
                            {
                                invalidTable.ImportRow(row);
                                // missingRegistrations.Add(registrationNo); 
                                missingRegistrations.Add(new Tuple<string, string>(registrationNo, moduleShortName));
                            }
                            if (IsRegistrationValid(registrationNo, currentCourseCode, EnrollmentNo, moduleShortName) == 2)
                            {
                                alreadyUploadedTable.ImportRow(row);
                                alreadyUploadedCount++;
                            }

                            DataRow mismatchRow = mismatchData.NewRow();
                             
                            mismatchRow["RegistrationNo"] = registrationNo;
                            mismatchRow["CourseCode"] = currentCourseCode;
                            mismatchRow["EnrollmentNo"] = EnrollmentNo;
                            mismatchRow["ModuleShortName"] = moduleShortName;                            
                            mismatchData.Rows.Add(mismatchRow);
                            Int64 regNo =  Convert.ToInt64(registrationNo);
//                                                        
                        }
                        Session["AlreadyUploadedData"] = alreadyUploadedTable;
                        if (alreadyUploadedTable.Rows.Count > 0)
                        {
                            btnAlreadyUploaded.Visible = true;
                        }
                        else
                            btnAlreadyUploaded.Visible = false;



                            Session["MismatchData"] = mismatchData;
                        Session["AppliedData"] = appliedData;
                        Session["ExamId"] = ExamId;

                        string successMessage = "";
                        string errorMessage = "";
                        if (validTable.Rows.Count > 0 && alreadyUploadedTable.Rows.Count == 0 )
                        {
                            HandleDataTypeConversion(validTable);

                            if (sqlConnection.State != ConnectionState.Open)
                            {
                                sqlConnection.Open();
                            }
                            sqlBulkCopy.WriteToServer(validTable);
                            successMessage = "<span style='color:green;' font-family: Arial, sans-serif; font-size: 14px;'>✅ NSQF Theory marks for course <b>" + selectedCourseCode + "</b> have been imported successfully for <b>" + validTable.Rows.Count + "</b> records.</span><br/>";
                        }
                        else if (validTable.Rows.Count > 0 && alreadyUploadedTable.Rows.Count > 0)
                        {
                            // Case 2: Valid records exist, some are already uploaded
                            HandleDataTypeConversion(validTable);

                            if (sqlConnection.State != ConnectionState.Open)
                            {
                                sqlConnection.Open();
                            }
                            sqlBulkCopy.WriteToServer(validTable);
                            successMessage = "<span style='color:green;' font-family: Arial, sans-serif; font-size: 14px;'>✅ NSQF Theory marks for course <b>" + selectedCourseCode + "</b> have been imported successfully for <b>" + validTable.Rows.Count + "</b> records. Note: <b>" + alreadyUploadedTable.Rows.Count + "</b> records were already uploaded and not re-imported.</span><br/>";
                        }
                        else if (validTable.Rows.Count == 0 && alreadyUploadedTable.Rows.Count > 0)
                        {
                            // Case 3: No valid records, some are already uploaded
                            successMessage = "<span style='color: purple; font-family: Arial, sans-serif; font-size: 14px;'>⚠️ No new valid records found to import. <b>" + alreadyUploadedTable.Rows.Count + "</b> records were already uploaded for course <b>" + selectedCourseCode + "</b>.</span><br/>";
                        }
                        else
                        {
                            // Case 4: No valid records, none are already uploaded
                            successMessage = "<span style='color:purple;' font-family: Arial, sans-serif; font-size: 14px;'>⚠️ No valid records found to import. Please review your file.</span><br/>";
                        }

                        if (missingRegistrations.Any())
                        {
                            
                            List<string> errorLines = new List<string>();
                            foreach (var item in missingRegistrations)
                            {
                                errorLines.Add("- Registration No: " + item.Item1 + ", Module: " + item.Item2);
                            }
                            errorMessage = "<span style='color:red;'>❌ The following Registration Numbers are invalid for Course Code <b>" + selectedCourseCode + "</b> for the selected exam month and year:<br/>" +
                                           string.Join("<br/>", errorLines.ToArray()) +
                                           "<br/>These records could not be imported. Please verify and correct these records.</span>";

                        }
                        lblMessage.Visible = true;
                        lblMessage.Text = successMessage + errorMessage;
                        //else
                        //{
                        //    sqlBulkCopy.WriteToServer(filteredTable);
                        //    lblMessage.Visible = true;
                        //    lblMessage.Text = "NSQF Theory marks for course " + selectedCourseCode + " have been imported successfully for " + validRegistrationCount + " candidates.";
                        //    lblMessage.ForeColor = System.Drawing.Color.Green;
                        //}
                    }
                }         
            }
        }
        catch (Exception ex)
        {
            ShowAlert("Data has not been Imported due to " + ex.Message + " Not Imported");
        }
    }
    private Int32 IsRegistrationValid(string registrationNo, string courseCode, string EnrollmentNo , string moduleShortName)
    {
        using (var context = new EConnectContext())
        {
            //var examId = context.CourseExamApplications
            //         .Where(a => a.RegistrationNumber == registrationNo)
            //         .Select(a => a.ExamId)
            //         .FirstOrDefault();

            string query = @"usp_nsqf_result_upload_validations";
            
            using (SqlConnection sqlConnection = new SqlConnection(constr))
            {
                sqlConnection.Open();
                using (SqlCommand cmd = new SqlCommand(query, sqlConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@RegistrationNo", registrationNo);
                    cmd.Parameters.AddWithValue("@ExamMonth", ddl_exam_month.SelectedValue);
                    cmd.Parameters.AddWithValue("@ExamYear", ddl_year.SelectedValue);
                    cmd.Parameters.AddWithValue("@CourseCode", courseCode);
                    cmd.Parameters.AddWithValue("@EnrollmentNo", EnrollmentNo);
                    cmd.Parameters.AddWithValue("@moduleShortName", moduleShortName);
                    SqlParameter outP = new SqlParameter("@Output", SqlDbType.Int);
                    outP.Direction = ParameterDirection.Output;
                    cmd.Parameters.Add(outP);

                    cmd.ExecuteNonQuery();

                    int result = Convert.IsDBNull(outP.Value) ? 0 : Convert.ToInt32(outP.Value);

                    // return result > 0;
                    return result;
                }
            }
        }
    }
    private void HandleDataTypeConversion(DataTable table)
    {
        if (table == null || table.Rows.Count == 0)
        {
            throw new Exception("No data available after filtering.");
        }

        DateTime defaultDate = new DateTime(1900, 1, 1);
        int defaultInt = 0;
        DateTime examDate, subDate;
        int qAttempted, cAttempted, maxScore, score;

        foreach (DataRow row in table.Rows)
        {
            row["Exam Date"] = DateTime.TryParse(row["Exam Date"].ToString(), out examDate) ? examDate : defaultDate;
            row["Submission Date"] = DateTime.TryParse(row["Submission Date"].ToString(), out subDate) ? subDate : defaultDate;
            row["Questions Attempted"] = int.TryParse(row["Questions Attempted"].ToString(), out qAttempted) ? qAttempted : defaultInt;
            //row["Correct Attempts"] = int.TryParse(row["Correct Attempts"].ToString(), out cAttempted) ? cAttempted : defaultInt;
            row["No of Correct Attempts"] = int.TryParse(row["No of Correct Attempts"].ToString(), out cAttempted) ? cAttempted : defaultInt;
            row["Maximum Score"] = int.TryParse(row["Maximum Score"].ToString(), out maxScore) ? maxScore : defaultInt;
            row["Score Obtained"] = int.TryParse(row["Score Obtained"].ToString(), out score) ? score : defaultInt;
        }      
    }
    protected void btnReset_Click(object sender, EventArgs e)
    {
        ddl_exam_month.SelectedValue = "0";
        ddl_year.SelectedValue = "0";
        ddl_course_type.SelectedValue = "0";
        ddl_course_name.SelectedValue = "0";
        ddl_exam_month.Enabled = true;
        ddl_year.Enabled = true;
        ddl_course_type.Enabled = true;
        ddl_course_name.Enabled = true;
        lblCount.Visible = false;
        gvMismatchReport.Visible = false;
        btnMismatch.Visible = false;
        lblMessage.Visible = false;
        
    }   
    private bool HasPassedPreviously(string registrationNo, string moduleShortName)
    {
        string query = @"SELECT COUNT(*) FROM NSQF_Module_Candidate_marks 
                     WHERE Registration_no = @registrationNo 
                     AND  Module_code = (
							SELECT code
							FROM module
							WHERE Short_Name = @moduleShortName
							)
                     AND Result = 'Pass'";

        using (SqlConnection sqlConnection = new SqlConnection(constr))
        {
            sqlConnection.Open();
            using (SqlCommand cmd = new SqlCommand(query, sqlConnection))
            {
                cmd.Parameters.AddWithValue("@RegistrationNo", registrationNo);
                cmd.Parameters.AddWithValue("@ModuleShortName", moduleShortName);
                
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }
    }
    protected void btnMismatch_Click(object sender, EventArgs e)
    {
        try
        {
            
            Session["ActiveReport"] = "Mismatch";
            PagingBar1.Visible = false;
            gvAlreadyUploaded.Visible = false;  //added on 9th march, 2026
            BindMismatchReport();
          //  Response.Redirect("DownloadExcel.aspx?type=Mismatch",true);
            ScriptManager.RegisterStartupScript(this, GetType(), "download", "window.open('DownloadExcel.aspx?type=Mismatch');", true);

        }
        catch ( Exception  ex )
        {
            lblMessage.Text = "Error generating mismatch report: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
            lblMessage.Visible = true;
        }
    }
    //protected void btnDublicate_Click(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        DataTable mismatchResults = new DataTable();           
    //        mismatchResults.Columns.Add("RegistrationNo", typeof(string));

    //    }
    //    catch ( Exception ex) 
    //    { 

    //    }
    //}


    private void BindMismatchReport()
    {
        try
        {
            DataTable mismatchResults = new DataTable();
            mismatchResults.Columns.Add("SrNo", typeof(int));
            mismatchResults.Columns.Add("EnrollmentNo", typeof(string)); // Roll Number
            mismatchResults.Columns.Add("RegistrationNo", typeof(string));
            mismatchResults.Columns.Add("ModuleShortName", typeof(string));
            mismatchResults.Columns.Add("Remarks", typeof(string));

            DataTable mismatchData = Session["MismatchData"] as DataTable;
            DataTable appliedData = Session["AppliedData"] as DataTable;

            if (mismatchData != null && appliedData != null)
            {
                var appliedSet = new HashSet<string>();
                foreach (DataRow row in appliedData.Rows)
                    appliedSet.Add(row["RegistrationNo"] + "_" + row["ModuleCode"]);

                var uploadedSet = new HashSet<string>();
                foreach (DataRow row in mismatchData.Rows)
                    uploadedSet.Add(row["RegistrationNo"] + "_" + row["ModuleShortName"]);

                int srNo = 1;

                // Extra in uploaded
                foreach (string key in uploadedSet.Except(appliedSet))
                {
                    var parts = key.Split('_');

                    // get EnrollmentNo from mismatchData (Excel)
                    var row = mismatchData.AsEnumerable()
                        .FirstOrDefault(r => r["RegistrationNo"].ToString() == parts[0] &&
                                             r["ModuleShortName"].ToString() == parts[1]);

                    string enrollmentNo = row != null ? row["EnrollmentNo"].ToString() : "";

                    mismatchResults.Rows.Add(srNo++, enrollmentNo, parts[0], parts[1],
                        "Candidate has not applied. It could be the case that Registration No is wrong.");
                }

                // Extra in applied
                foreach (string key in appliedSet.Except(uploadedSet))
                {
                    var parts = key.Split('_');

                    // get EnrollmentNo from appliedData (DB RollNo)
                    var appliedRow = appliedData.AsEnumerable()
                        .FirstOrDefault(r => r["RegistrationNo"].ToString() == parts[0] &&
                                             r["ModuleCode"].ToString() == parts[1]);

                    string enrollmentNo = appliedRow != null ? appliedRow["EnrollmentNo"].ToString() : "";

                    string remarks = HasPassedPreviously(parts[0], parts[1])
                        ? "The candidate has already passed this module."
                        : "Please check with exam team.";

                    mismatchResults.Rows.Add(srNo++, enrollmentNo, parts[0], parts[1], remarks);
                }

                if (mismatchResults.Rows.Count > 0)
                {
                     Session["MismatchResults"] = mismatchResults as DataTable;
                   

                    var data = mismatchResults.AsEnumerable()
                        .Select(r => new
                        {
                            SrNo = r.Field<int>("SrNo"),
                            EnrollmentNo = r.Field<string>("EnrollmentNo"),
                            RegistrationNo = r.Field<string>("RegistrationNo"),
                            ModuleShortName = r.Field<string>("ModuleShortName"),
                            Remarks = r.Field<string>("Remarks")
                        });

                    PagingBar1.Bind(data, ref gvMismatchReport);
                    PagingBar1.Visible = true;
                    gvMismatchReport.Visible = true;
                   // DownloadExcel(mismatchResults, "MismatchReport");
                }
                else
                {
                    gvMismatchReport.Visible = false;
                    PagingBar1.Visible = false;
                }
            }
            else
            {
                gvMismatchReport.Visible = false;
                lblMessage.Text = "No mismatch data available.";
                lblMessage.ForeColor = Color.Red;
                lblMessage.Visible = true;
            }
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error: " + ex.Message;
            lblMessage.ForeColor = Color.Red;
            lblMessage.Visible = true;
        }
    }

    //protected void gvMismatchReport_PageIndexChanging(object sender, GridViewPageEventArgs e)  //Commented out on 23/12/25
    //{                                                                                          //Commented out on 23/12/25
    //    gvMismatchReport.PageIndex = e.NewPageIndex;                                           //Commented out on 23/12/25
    //    BindMismatchReport(); // Rebind data with new page                                     //Commented out on 23/12/25
    //Commented out on 23/12/25
    //}                                                                                          //Commented out on 23/12/25
    //protected void PageIndexChanged(Int32 NewPageIndex)                                         //added on 23/12/25
    //{                                                                                           //added on 23/12/25
    //    gvMismatchReport.PageIndex = PagingBar1.CurrentPageIndex;                               //added on 23/12/25
    //    BindMismatchReport();                                                                   //added on 23/12/25
    //}                                                                                           //added on 23/12/25


    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        if (Session["ActiveReport"] != null)
        {
            string reportType = Session["ActiveReport"].ToString();

            if (reportType == "Mismatch")
            {
                gvMismatchReport.PageIndex = PagingBar1.CurrentPageIndex;
                BindMismatchReport();
            }
            else if (reportType == "Uploaded")
            {
                gvAlreadyUploaded.PageIndex = PagingBar1.CurrentPageIndex;
                btnAlreadyUploaded_Click(null, null);
            }
        }
    }


    protected void gvMismatchReport_RowDataBound(object sender, GridViewRowEventArgs e)         //added on 23/12/25
    {                                                                                           //added on 23/12/25
        if (e.Row.RowType == DataControlRowType.DataRow)                                        //added on 23/12/25
        {                                                                                       //added on 23/12/25
            e.Row.Cells[0].Text =                                                               //added on 23/12/25
                ((e.Row.RowIndex + 1) +                                                         //added on 23/12/25
                 (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex))                    //added on 23/12/25
                .ToString();                                                                    //added on 23/12/25
        }                                                                                       //added on 23/12/25
    }

    protected void gvAlreadyUploaded_RowDataBound(object sender, GridViewRowEventArgs e)         //added on 23/12/25
    {                                                                                           //added on 23/12/25
        if (e.Row.RowType == DataControlRowType.DataRow)                                        //added on 23/12/25
        {                                                                                       //added on 23/12/25
            e.Row.Cells[0].Text =                                                               //added on 23/12/25
                ((e.Row.RowIndex + 1) +                                                         //added on 23/12/25
                 (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex))                    //added on 23/12/25
                .ToString();                                                                    //added on 23/12/25
        }                                                                                       //added on 23/12/25
    }



    protected void btnAlreadyUploaded_Click(object sender, EventArgs e)
    {
        Session["ActiveReport"] = "Uploaded";
        PagingBar1.Visible = false;
        gvMismatchReport.Visible = false;                   //added on 9th march, 2026
        if (Session["AlreadyUploadedData"] != null)
        {
            DataTable dt = (DataTable)Session["AlreadyUploadedData"];
            if (dt.Rows.Count > 0)
            {
                var data = dt.AsEnumerable().Select((r, index) => new
                {
                    SrNo = index + 1,
                    //EnrollmentNo = r["Enrollment No"].ToString(),
                    EnrollmentNo = r["Roll Number"].ToString(),
                    RegistrationNo = r["Registration No"].ToString(),
                    ModuleShortName = r["ModuleShortName"].ToString()
                });

                PagingBar1.Bind(data, ref gvAlreadyUploaded);
                PagingBar1.Visible = true;                                          //added on 23/12/25
                gvAlreadyUploaded.Visible = true;

                
            }
          else
            {
                gvAlreadyUploaded.Visible = false;
                PagingBar1.Visible = false;
            }


            ScriptManager.RegisterStartupScript(this, GetType(), "download",
         "window.open('DownloadExcel.aspx?type=AlreadyUploaded');", true);

        }
    }

    //private void DownloadExcel(DataTable dt, string fileName)
    //{
    //    Response.Clear();
    //    Response.Buffer = true;
    //    Response.AddHeader("content-disposition", "attachment;filename=" + fileName + ".xls");
    //    Response.Charset = "";
    //    Response.ContentType = "application/vnd.ms-excel";

    //    StringWriter sw = new StringWriter();
    //    HtmlTextWriter hw = new HtmlTextWriter(sw);

    //    GridView gv = new GridView();
    //    gv.DataSource = dt;
    //    gv.DataBind();

    //    gv.RenderControl(hw);

    //    Response.Output.Write(sw.ToString());
    //    Response.Flush();
    //    HttpContext.Current.ApplicationInstance.CompleteRequest();
    //}
}