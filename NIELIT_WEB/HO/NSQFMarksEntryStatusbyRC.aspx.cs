using ClosedXML.Excel;
using EConnect.Connections;
using EConnect.NIELIT;
using EConnect.URM;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using ZXing;

public partial class HO_NSQFMarksEntryStatusbyRC : BasePage
{
    string connectionString = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    SqlDataAdapter da = new SqlDataAdapter();
    int currentRoleId = 0;
    Int32 loginUserNo = 0;
    UserType loginUserType;
    Int64 entityID = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {

            if (IsSessionAlive() == false)
            {
                Response.Redirect("../Index.aspx");
            }

            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);

           //if (!UserManager.HasRight(currentRoleId, enmRight.View))
           //{
           //    Response.Write("Sorry! You don't have rights  to view this page");
           //    Response.End();
           //}

            if (!IsPostBack)
            {
                BindRegionalCenter();
                BindExamYear();

                btnProcessData.Visible = false; //hide
                btnGetReport.Visible = false;// true -show
                btnExcelReport.Visible = false;// true -show
                btnDiv.Visible = false;
                if ((loginUserType == UserType.RegionalCenter))//added restirction to rc for view only 
                {                                           //added restirction to rc for view only 
                    btnProcessData.Visible = false;         //added restirction to rc for view only 
                    btnGetReport.Visible = false;           //added restirction to rc for view only 
                    btnExcelReport.Visible = false;           //added restirction to rc for view only 
                    btnDiv.Visible = false; // Show Button
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void BindExamYear()
    {
        var currentYear = DateTime.Today.Year;
        for (int i = 0; i <= 7; i++)
        {
            ddl_year.Items.Add((currentYear - i).ToString());
        }
    }

    protected void BindRegionalCenter()
    {
        string query = string.Empty;
        try
        {
            switch (loginUserType)
            {
                case UserType.RegionalCenter: // rc
                    query = @"select  id, Name from  Regional_Center where id in (select USER_REF_NO from URM_USER_MASTER where USER_NO = @UserNo and USER_TYPE = 5) order by name asc";
                    break;

                default: //H0
                    query = @"select id, Name from Regional_Center order by Name asc";
                    break;
            }
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                //using (SqlCommand cmd = new SqlCommand("select id, Name from Regional_Center order by Name asc", conn))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.CommandType = CommandType.Text;
                    cmd.Parameters.AddWithValue("@UserNo", loginUserNo);
                    SqlDataAdapter sda = new SqlDataAdapter(cmd);
                    sda.Fill(dt);
                    if (dt.Rows.Count > 0)
                    {
                        ddlRC.Items.Clear();
                        ddlRC.DataSource = dt;
                        ddlRC.DataTextField = "Name";
                        ddlRC.DataValueField = "id";
                        ddlRC.DataBind();
                        ddlRC.Items.Insert(0, new ListItem("-- Select RC --", ""));
                        if ((loginUserType != UserType.RegionalCenter))
                        {
                            ddlRC.Items.Insert(1, new ListItem(" All ", "0"));
                        }
                    }
                    conn.Close();
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void BindCourse()
    {
        DataSet ds = new DataSet();
        int exam_year = Convert.ToInt32(ddl_year.SelectedValue.Trim());
        int exam_month = Convert.ToInt32(ddlMonth.SelectedValue.Trim());
        int RC = Convert.ToInt32(ddlRC.SelectedValue.Trim());

        using (SqlConnection con = new SqlConnection(connectionString))
        {
            using (SqlCommand scCommand = new SqlCommand("usp_nsqf_course_for_final_result", con))
            {
                try
                {
                    scCommand.CommandType = CommandType.StoredProcedure;
                    scCommand.Parameters.Add("@examMonth", SqlDbType.Int).Value = exam_month;
                    scCommand.Parameters.Add("@examYear", SqlDbType.Int).Value = exam_year;
                    scCommand.Parameters.Add("@rcID", SqlDbType.Int).Value = RC;
                    scCommand.CommandTimeout = 0;
                    if (scCommand.Connection.State == ConnectionState.Closed)
                    {
                        scCommand.Connection.Open();
                    }
                    da = new SqlDataAdapter(scCommand);
                    da.Fill(ds);
                    if (ds.Tables[0].Rows.Count > 0)
                    {
                        ddlCourse.DataSource = ds;
                        ddlCourse.DataTextField = "Name";
                        ddlCourse.DataValueField = "ID";
                        ddlCourse.DataBind();
                        ddlCourse.Items.Insert(0, new ListItem("--Select One--", "0"));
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
    }

    protected void ddlMonth_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            BindCourse();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }



    private DataTable GetData()
    {
        DataTable dt = new DataTable();
        int? rc = null;

        if (!string.IsNullOrEmpty(ddlRC.SelectedValue) && ddlRC.SelectedValue != "0")
        {
            rc = Convert.ToInt32(ddlRC.SelectedValue);
        }
        int examMonth = Convert.ToInt32(ddlMonth.SelectedValue);
        int examYear = Convert.ToInt32(ddl_year.SelectedValue);
        int courseId = Convert.ToInt32(ddlCourse.SelectedValue);

        string sql = "usp_nsqf_marks_status_byrc";

        using (SqlConnection con = new SqlConnection(connectionString))
        {
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@rcID", (object)rc ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@examMonth", examMonth);
                cmd.Parameters.AddWithValue("@examYear", examYear);
                cmd.Parameters.AddWithValue("@courseID", courseId);

                con.Open();
                using (SqlDataAdapter adpt = new SqlDataAdapter(cmd))
                {
                    adpt.Fill(dt);
                }
                con.Close();
            }
        }
        return dt;
    }

    protected void btnView_Click(object sender, EventArgs e)
    {
        try
        {
            DataTable dt = GetData();
            if (dt.Rows.Count > 0)
            {
                divReportData.Visible = true;


                gvData.DataSource = dt;
                gvData.DataBind();
                lblError.Visible = false;
                // RC users (UserTypeId = 5) are not allowed to process
                if ((loginUserType == UserType.RegionalCenter))
                {
                    btnProcessData.Visible = false;

                    btnProcessData.Enabled = false;
                    btnDiv.Visible = false;

                }
                else
                {
                    
                    check();
                    btnDiv.Visible = true;
                    GetCountUploadedTheory();
                    GetCountAplliedCandidate();
                    GetCountEnterMarkByRC();
                    GetAlredyPassCandidate();
                }
                // btnGetReport.Enabled = false;

            }
            else
            {
                lblError.Visible = true;
                lblError.Text = "No Record Found!";
                gvData.DataSource = null;
                gvData.DataBind();
                btnProcessData.Visible = false;
                btnGetReport.Enabled = false;
                btnExcelReport.Enabled = false;
                btnDiv.Visible = false;
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
            gvData.DataSource = null;
            gvData.DataBind();
            btnProcessData.Enabled = false;
            btnGetReport.Enabled = false;
            btnExcelReport.Enabled = false;
        }
    }

    protected void btnProcessData_Click(object sender, EventArgs e)
    {

        // RC users (UserTypeId = 5) are not allowed to process
        if ((loginUserType == UserType.RegionalCenter))
        {

            ShowAlert("You are not authorized to process data.", true);
            btnProcessData.Enabled = false;
            return;
        }
        try
        {
            int examMonth = Convert.ToInt32(ddlMonth.SelectedValue);
            int examYear = Convert.ToInt32(ddl_year.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourse.SelectedValue);
            int rc = Convert.ToInt32(ddlRC.SelectedValue);


            // Int32 ExamId = Convert.ToInt32(EConnect.Utils.Data.DbUtility.ExecuteScaller("Select Id from exam where Exam_Month = and Exam_Year  =  and Course_ID =  ", new EConnect.Connections.SqlCon(), null, CommandType.Text, false));

            int examId;
            string sql = "SELECT Id FROM exam WHERE Exam_Month = @ExamMonth AND Exam_Year = @ExamYear AND Course_ID = @CourseId";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@ExamMonth", SqlDbType.Int) { Value = examMonth },
            new SqlParameter("@ExamYear", SqlDbType.Int) { Value = examYear },
            new SqlParameter("@CourseId", SqlDbType.Int) { Value = courseId }
            };

            object result = EConnect.Utils.Data.DbUtility.ExecuteScaller(sql, new EConnect.Connections.SqlCon(), parameters, CommandType.Text, false);
            examId = result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();

                using (SqlCommand cmd1 = new SqlCommand("usp_nsqf_merged_temp_data", con))
                {
                    cmd1.CommandType = CommandType.StoredProcedure;
                    cmd1.Parameters.AddWithValue("@ExamId", examId);
                    cmd1.Parameters.AddWithValue("@examMonth", examMonth);
                    cmd1.Parameters.AddWithValue("@examYear", examYear);
                    cmd1.Parameters.AddWithValue("@courseId", courseId);
                    cmd1.Parameters.AddWithValue("@reginalCenter", rc);
                    cmd1.CommandTimeout = 0;
                    cmd1.ExecuteNonQuery();
                }

                // Call usp_nsqf_merge_to_temp_all_module
                using (SqlCommand cmd1 = new SqlCommand("usp_nsqf_merge_to_temp_all_module", con))
                {
                    cmd1.CommandType = CommandType.StoredProcedure;
                    cmd1.Parameters.AddWithValue("@examMonth", examMonth);
                    cmd1.Parameters.AddWithValue("@examYear", examYear);
                    cmd1.Parameters.AddWithValue("@courseId", courseId);
                    cmd1.Parameters.AddWithValue("@reginalCenter", rc);
                    cmd1.CommandTimeout = 0;
                    cmd1.ExecuteNonQuery();
                }

                //using (SqlCommand cmd1 = new SqlCommand("usp_nsqf_port_data_to_temp_table", con))
                using (SqlCommand cmd1 = new SqlCommand("usp_nsqf_port_data_to_temp_table", con))
                {
                    cmd1.CommandType = CommandType.StoredProcedure;
                    cmd1.Parameters.AddWithValue("@examMonth", examMonth);
                    cmd1.Parameters.AddWithValue("@examYear", examYear);
                    cmd1.Parameters.AddWithValue("@courseId", courseId);
                    cmd1.Parameters.AddWithValue("@reginalCenter", rc);
                    cmd1.CommandTimeout = 0;
                    cmd1.ExecuteNonQuery();
                }

                // Call USP_NSQF_Grade_Calculation
                using (SqlCommand cmd2 = new SqlCommand("USP_NSQF_Grade_Calculation", con))
                {
                    cmd2.CommandType = CommandType.StoredProcedure;
                    cmd2.Parameters.AddWithValue("@examMonth", examMonth);
                    cmd2.Parameters.AddWithValue("@examYear", examYear);
                    cmd2.Parameters.AddWithValue("@courseId", courseId);
                    cmd2.Parameters.AddWithValue("@reginalCenter", rc);
                    cmd2.CommandTimeout = 0;
                    cmd2.ExecuteNonQuery();
                }

                con.Close();
            }

            // Enable Get Report button after successful processing
            btnGetReport.Enabled = true;
            btnGetReport.Visible = true;
            btnExcelReport.Enabled = true;
            btnExcelReport.Visible = true;
            btnProcessData.Visible = false;
            ShowAlert("Data processed successfully!");
        }
        catch (Exception ex)
        {
            ShowAlert("Error processing data: " + ex.Message, true);
            btnGetReport.Enabled = false;
            btnExcelReport.Enabled = false;
        }
    }

    protected void btnGetReport_Click(object sender, EventArgs e)
    {
        // RC users (UserTypeId = 5) are not allowed to process
        if ((loginUserType == UserType.RegionalCenter))
        {
            ShowAlert("You are not authorized to process data.", true);
            return;
        }
        try
        {
            int examMonth = Convert.ToInt32(ddlMonth.SelectedValue);
            int examYear = Convert.ToInt32(ddl_year.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourse.SelectedValue);
            int reginalCenter = Convert.ToInt32(ddlRC.SelectedValue);
            Response.Redirect(EConnect.Utils.Security.QuertStringModule.Encrypt("NSQFFinalResultReport.aspx?examMonth=" + examMonth + "&examYear=" + examYear + "&courseId=" + courseId + "&reginalCenter=" + reginalCenter), true);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void ShowAlert(string message, bool isError = false)
    {
        lblError.Text = message;
        lblError.Visible = true;
        lblError.CssClass = isError ? "error" : "success";
    }


    private void check()
    {

        // Assuming you have a SqlConnection named sqlCon
        SqlConnection sqlCon = new SqlConnection(connectionString);
        using (SqlCommand cmd = new SqlCommand(
                  @"SELECT CASE
                    WHEN EXISTS (
                        SELECT 1 FROM NSQF_Module_Candidate_Marks_ByRC
                        WHERE Course_id = @courseID AND Exam_month = @examMonth AND Exam_year = @examYear
                          AND left( NSQF_roll_no, 2)  LIKE (SELECT Code FROM Regional_Center WHERE ID = @reginalCenter) AND isMarksFinalized = 'Y'
                    ) THEN 1

                    WHEN EXISTS (
                        SELECT 1 FROM NSQF_Theory_Result_Upload r JOIN Exam e ON r.ExamId = e.ID
                        WHERE e.Exam_Month = @examMonth AND e.Exam_Year = @examYear
                          AND r.courseID = @courseID AND left( r.EnrollmentNo, 2)  = (SELECT Code FROM Regional_Center WHERE ID = @reginalCenter)
                          AND NOT EXISTS (
                              SELECT 1 FROM NSQF_Module_Candidate_marks m
                              WHERE m.Registration_no = r.RegistrationNo AND m.Course_id = r.courseID
                                AND m.Module_id = r.module_id AND m.Result = 'Pass')
                    ) THEN 1
	 
                    WHEN EXISTS (
                        SELECT 1 FROM NSQF_Module_Candidate_Marks_ByRC
                        WHERE Course_id = @courseID AND Exam_month = @examMonth AND Exam_year = @examYear
                          AND  left( NSQF_roll_no, 2)  LIKE (SELECT Code FROM Regional_Center WHERE ID = @reginalCenter) AND isMarksFinalized = 'N'
                    ) THEN 0

                    ELSE 2
                END AS IsEditable;", sqlCon))
        {
            cmd.Parameters.AddWithValue("@courseID", Convert.ToInt32(ddlCourse.SelectedValue));
            cmd.Parameters.AddWithValue("@examMonth", Convert.ToInt32(ddlMonth.SelectedValue));
            cmd.Parameters.AddWithValue("@examYear", Convert.ToInt32(ddl_year.SelectedValue));
            cmd.Parameters.AddWithValue("@reginalCenter", Convert.ToInt32(ddlRC.SelectedValue));
            cmd.CommandTimeout = 0;

            sqlCon.Open();
            object result = cmd.ExecuteScalar();
            //var isMarksFinalized = obj != null && obj != DBNull.Value ? Convert.ToInt32(obj) : 0;
            int isMarksFinalized = result != null && result != DBNull.Value ? Convert.ToInt32(result) : 4;
            string text = ddlRC.SelectedItem.Text;
            switch (isMarksFinalized)
            {
                case 0:
                    btnProcessData.Visible = false;
                    lblmsgFinalized.Visible = true;
                    //lblmsgFinalized.InnerText = "You can not proccess Result because RC do not finalized Marks. Please contact with";
                    lblmsgFinalized.InnerText = "You can not proccess Result because RC (" + text + ") do not finalized Marks. Please contact with";
                    lblmsgFinalized.Style["color"] = "Red";
                    break;

                case 1:
                    btnProcessData.Visible = true;
                    lblmsgFinalized.Visible = false;
                    break;

                case 2:
                    btnProcessData.Visible = false;
                    lblmsgFinalized.Visible = true;
                    lblmsgFinalized.InnerText = "Result cannot be processed, Marks entry pending by RC (" + text + ").";//add RC Name from Dropdown

                    lblmsgFinalized.Style["color"] = "Red";
                    break;

                case 4:
                    lblmsgFinalized.Visible = true;
                    btnProcessData.Visible = false;
                    lblmsgFinalized.InnerText = "Something went technically wrong. Please contact the IT team for assistance.";
                    lblmsgFinalized.Style["color"] = "Red";
                    break;
            }

        }
    }



    #region Applied Candidate Section
    protected void ViewAppliedCandidate(object sender, EventArgs e)
    {

        AplliedCandidate();
    }
    private void AplliedCandidate()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);
            DataTable dtGridRCResult = new DataTable();
            using (SqlCommand cmd = new SqlCommand("AppledCandidate", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });

                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });

                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);

                if (dtGridRCResult.Rows.Count > 0)
                {
                    JavaScriptSerializer serializer = new JavaScriptSerializer();

                    System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>> rows = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>();

                    foreach (DataRow dr in dtGridRCResult.Rows)
                    {
                        var row = new System.Collections.Generic.Dictionary<string, object>();

                        foreach (DataColumn col in dtGridRCResult.Columns)
                        {
                            row[col.ColumnName] = dr[col] == DBNull.Value ? null : dr[col];
                        }

                        rows.Add(row);
                    }

                    string jsonData = serializer.Serialize(rows);
                    string script = "bindRCResult(" + jsonData + ");";
                    ClientScript.RegisterStartupScript(this.GetType(), "ShowRCResult", script, true);
                }
                else
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "ShowError", "showErrorMesage();", true);
                }

            }

        }
        catch (Exception ex)
        {

            ShowAlert(ex.Message);
        }

    }
    private void GetCountAplliedCandidate()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);
            DataTable dtGridRCResult = new DataTable();
            using (SqlCommand cmd = new SqlCommand("AppledCandidate", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });
                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);
                //int countUploadedTheory = dtGridRCResult.Rows.Count;
                if (dtGridRCResult.Rows.Count > 0)
                {
                    int countUploadedTheory = dtGridRCResult.AsEnumerable().Select(row => row["Registration_Number"].ToString()).Distinct().Count();
                    BtnViewAplied.Text = "Count: " + countUploadedTheory.ToString();
                }
                else
                {
                    BtnViewAplied.Text = "Count: 0";
                }


            }
        }
        catch (Exception ex)
        {

            ShowAlert(ex.Message);
        }


    }
    #endregion

    #region Enter Module Mark By RC Section
    private void EnterMarkByRC()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);
            DataTable dtGridRCResult = new DataTable();
            using (SqlCommand cmd = new SqlCommand("EnterPracticalMarks", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });
                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);
                if (dtGridRCResult.Rows.Count > 0)
                {
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>> rows = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>();
                    foreach (DataRow dr in dtGridRCResult.Rows)
                    {
                        var row = new System.Collections.Generic.Dictionary<string, object>();

                        foreach (DataColumn col in dtGridRCResult.Columns)
                        {
                            row[col.ColumnName] = dr[col] == DBNull.Value ? null : dr[col];
                        }

                        rows.Add(row);
                    }
                    string jsonData = serializer.Serialize(rows);
                    string script = "bindPracticalResult(" + jsonData + ");";
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "ShowPracticalResult", script, true);
                }
                else
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "ShowError", "showErrorMesage();", true);
                }

            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }
    protected void ViewEnteredPracticalModule(object sender, EventArgs e)
    {

        EnterMarkByRC();
    }
    private void GetCountEnterMarkByRC()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);
            DataTable dtGridRCResult = new DataTable();
            using (SqlCommand cmd = new SqlCommand("EnterPracticalMarks", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });
                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);
                int CountPracticalModule = dtGridRCResult.Rows.Count;
                if (CountPracticalModule > 0)
                {
                    PracticalModule.Text = "Count: " + CountPracticalModule.ToString();
                }
                else
                {
                    PracticalModule.Text = "Count: 0";
                }

            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }
    #endregion

    #region Upload Theory Module 
    private void UploadedTheory()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);
            DataTable dtGridRCResult = new DataTable();
            string sql = @"SELECT   ROW_NUMBER() OVER (ORDER BY u.RegistrationNo) AS [S.No], u.RegistrationNo AS RegistrationNo, u.EnrollmentNo AS EnrollmentNo, u.TestName AS [Theory Module] ,@ExamMonth  AS [Month], @ExamYear AS [Year]
                    FROM NSQF_Theory_Result_Upload u
                    WHERE courseID = @courseId  
                    and LEFT(EnrollmentNo, 2) = (SELECT Code FROM Regional_Center WHERE ID = @regionalCenter)  
                    and ExamId=(select Id from Exam where Exam_Month=@examMonth and Exam_Year=@examYear and Course_ID=@courseId)";
            using (SqlCommand cmd = new SqlCommand(sql, sqlCon))
            {
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });
                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);
                int countUploadedTheory = dtGridRCResult.Rows.Count;
                if (dtGridRCResult.Rows.Count > 0)
                {
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>> rows = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>();
                    foreach (DataRow dr in dtGridRCResult.Rows)
                    {
                        var row = new System.Collections.Generic.Dictionary<string, object>();
                        foreach (DataColumn col in dtGridRCResult.Columns)
                        {
                            row[col.ColumnName] = dr[col] == DBNull.Value ? null : dr[col];
                        }
                        rows.Add(row);
                    }
                    string jsonData = serializer.Serialize(rows);
                    string script = "bindTheoryResult_New(" + jsonData + ");";
                    ClientScript.RegisterStartupScript(this.GetType(), "OpenTheoryUploadPopup_New", script, true);
                }
                else
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "ShowError", "showErrorMesage();", true);
                }

            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void ViewTheoryUpload(object sender, EventArgs e)
    {

        UploadedTheory();
    }
    private void GetCountUploadedTheory()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);
            DataTable dtGridRCResult = new DataTable();
            string sql = @"SELECT   ROW_NUMBER() OVER (ORDER BY u.RegistrationNo) AS [S.No], u.RegistrationNo AS RegistrationNo, u.EnrollmentNo AS EnrollmentNo, u.TestName AS [Theory Module] ,@ExamMonth  AS [Month], @ExamYear AS [Year]
                    FROM NSQF_Theory_Result_Upload u
                    WHERE courseID = @courseId  
                    and LEFT(EnrollmentNo, 2) = (SELECT Code FROM Regional_Center WHERE ID = @regionalCenter)  
                    and ExamId=(select Id from Exam where Exam_Month=@examMonth and Exam_Year=@examYear and Course_ID=@courseId)";
            using (SqlCommand cmd = new SqlCommand(sql, sqlCon))
            {
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });
                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);
                int countUploadedTheory = dtGridRCResult.Rows.Count;
                if (countUploadedTheory > 0)
                {
                    BtbTheoryUpload.Text = "Count: " + countUploadedTheory.ToString();
                }
                else
                {
                    BtbTheoryUpload.Text = "Count: 0";
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    #endregion

    #region Get alredy pass and re-apear Candidate
    private void ProccessingResultModule()
    {
        try
        {
            // ScriptManager.RegisterStartupScript(this,this.GetType(),"ShowNsqfLoader","showNsqfLoader('Result processing...');", true);

            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);


            DataTable dtGridRCResult = new DataTable();

            // Assuming you have a SqlConnection named sqlCon


            using (SqlCommand cmd = new SqlCommand("ProcessingResult", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });

                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });

                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);

                if (dtGridRCResult.Rows.Count > 0)
                {

                    JavaScriptSerializer serializer = new JavaScriptSerializer();

                    System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>> rows = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>();

                    foreach (DataRow dr in dtGridRCResult.Rows)
                    {
                        var row = new System.Collections.Generic.Dictionary<string, object>();

                        foreach (DataColumn col in dtGridRCResult.Columns)
                        {
                            row[col.ColumnName] = dr[col] == DBNull.Value ? null : dr[col];
                        }

                        rows.Add(row);
                    }

                    string jsonData = serializer.Serialize(rows);
                    string script = "bindNsqfResultPopup(" + jsonData + ");";
                    ClientScript.RegisterStartupScript(this.GetType(), "OpenNsqfResultPopup", script, true);
                }
                else
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "ShowError", "showErrorMesage();", true);
                }

            }


            // Header ko preserve karna hai, isliye index 1 se rows remove karo
        }
        catch (Exception ex)
        {

            ShowAlert(ex.Message);
        }
        finally
        {
            //ScriptManager.RegisterStartupScript(this, this.GetType(), "hideNsqfLoader", "hideNsqfLoader();", true);
        }



    }
    protected void ViewProcessingResultModule(object sender, EventArgs e)
    {

        ProccessingResultModule();
    }
    private void GetAlredyPassCandidate()
    {
        try
        {
            // ScriptManager.RegisterStartupScript(this,this.GetType(),"ShowNsqfLoader","showNsqfLoader('Result processing...');", true);

            SqlConnection sqlCon = new SqlConnection(connectionString);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);


            DataTable dtGridRCResult = new DataTable();

            // Assuming you have a SqlConnection named sqlCon


            using (SqlCommand cmd = new SqlCommand("ProcessingResult", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@regionalCenter", rcId));
                cmd.Parameters.Add(new SqlParameter("@courseId", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });

                cmd.Parameters.Add(new SqlParameter("@examMonth", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@examYear", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });

                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dtGridRCResult);
                int CountCandidate = dtGridRCResult.Rows.Count;
                if (CountCandidate > 0)
                {
                    BtnAlredyPassCandidate.Text = "Count: " + CountCandidate.ToString();
                }
                else
                {
                    BtnAlredyPassCandidate.Text = "Count: 0";
                }


            }

        }
        catch (Exception ex)
        {

            ShowAlert(ex.Message);
        }

    }
    #endregion

    /// <summary>
    /// Reset Selection Fielid
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    protected void btnReset_Click(object sender, EventArgs e)
    {
        ddlRC.Items.Clear();
        BindRegionalCenter();
        ddlCourse.Items.Clear();
        ddlCourse.Items.Insert(0, new ListItem("--Select One--", "0"));
        ddlCourse.SelectedValue = "0";
        ddlMonth.SelectedValue = "0";
        ddl_year.SelectedValue = "0";
    }

    #region Execel Download Section
    protected void btnGetExcelReport(object sender, EventArgs e)
    {
        DownloadExcel();
    }
    public void DownloadExcel()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            int regionalCenter = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourse.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourse.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddl_year.SelectedValue) ? (int?)null : Convert.ToInt32(ddl_year.SelectedValue);

            DataTable dt = new DataTable();
            // Assuming you have a SqlConnection named sqlCon
            using (SqlCommand cmd = new SqlCommand("usp_nsqf_final_result_report", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@examMonth", examMonth);
                cmd.Parameters.AddWithValue("@examYear", examYear);
                cmd.Parameters.AddWithValue("@courseId", courseId);
                cmd.Parameters.AddWithValue("@SheetNo", 0);
                cmd.Parameters.AddWithValue("@approvalFlag", 0);
                cmd.Parameters.AddWithValue("@reginalCenter", regionalCenter);
                SqlParameter outParam = new SqlParameter("@nsqLearnHourType", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(outParam);
                int nsqLearnHourType = Convert.ToInt32(outParam.Value);

                cmd.CommandTimeout = 0;
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
                if (dt.Rows.Count > 0)
                {
                    DataTable formattedDt = FormatAndFilterColumns(dt);
                    formattedDt.Columns.Remove("DomainName");
                    formattedDt.Columns.Remove("NCVETQualCode");
                    formattedDt.Columns.Remove("CourseCode");
                    formattedDt.Columns.Remove("Course_Level_DurationHrs");
                    formattedDt.Columns.Remove("TestName");
                    ExportDataTableToExcel(formattedDt);
                }
                else
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "showErrorMesage", "showErrorMesage();", true);
                    
                }

            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
        
    }
    public void ExportDataTableToExcel(DataTable dt)
    {
        try
        {
            //HttpResponse response = HttpContext.Current.Response;
            string courseName = ddlCourse.SelectedItem.ToString();
            string examMonth = ddlMonth.SelectedItem.ToString();
            string examYear = ddl_year.SelectedItem.ToString();
            string timestamp = DateTime.Now.ToString("ddMMyyyy_HHmmss");
            string sheetname = string.Format("VA_{0}_{1}_{2}_{3}", courseName, examMonth, examYear, timestamp);
            using (XLWorkbook workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Data");

                worksheet.Cell(1, 1).InsertTable(dt, "DataTable", true);

                Response.Clear();
                Response.Buffer = true;
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                Response.AddHeader("Content-Disposition", "attachment; filename=\"" + sheetname + ".xlsx\"");


                using (MemoryStream stream = new MemoryStream())
                {
                    // workbook.SaveAs(stream);
                    // byte[] bytes = stream.ToArray();
                    // Response.Clear();
                    // Response.ClearHeaders();
                    // Response.ClearContent();
                    // Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    // Response.AddHeader("Content-Disposition", "attachment; filename=\"" + sheetname + ".xlsx\"");
                    // Response.AddHeader("Content-Length", bytes.Length.ToString());
                    // Response.BinaryWrite(bytes);
                    // Response.Flush();
                    // HttpContext.Current.ApplicationInstance.CompleteRequest();

                    //===========================================================
                    
                    workbook.SaveAs(stream);
                    stream.WriteTo(Response.OutputStream);
                   // ScriptManager.RegisterStartupScript(this, this.GetType(), "hideNsqfLoader ", "document.getElementById('nsqfLoader').style.display = 'none';", true);
                    Response.Flush();
                  
                }

            }
        }
        catch (Exception ex)
        {

            throw ex;
        }

    }
    private DataTable FormatAndFilterColumns(DataTable dt)
    {
        DataTable formatted = dt.Copy();
        List<string> columnsToRemove = new List<string>();
        var columnsToRemove2 = formatted.Columns.Cast<DataColumn>().Where(col => formatted.AsEnumerable().All(row => row.IsNull(col) || string.IsNullOrWhiteSpace(row[col].ToString()))).ToList();

        foreach (var col in columnsToRemove2)
        {
            formatted.Columns.Remove(col);
        }
        return formatted;
    }
    #endregion



    protected void Excel1New(object sender, EventArgs e)
    {
        DataTable dt=new DataTable();

        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
           
            string sql = @"SELECT   * from Module_Type";
            using (SqlCommand cmd = new SqlCommand(sql, sqlCon))
            {

                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dt);

            }

            //HttpResponse response = HttpContext.Current.Response;
            string courseName = ddlCourse.SelectedItem.ToString();
            string examMonth = ddlMonth.SelectedItem.ToString();
            string examYear = ddl_year.SelectedItem.ToString();
            string timestamp = DateTime.Now.ToString("ddMMyyyy_HHmmss");
            string sheetname = string.Format("VA_{0}_{1}_{2}_{3}", courseName, examMonth, examYear, timestamp);
            using (XLWorkbook workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Data");

                worksheet.Cell(1, 1).InsertTable(dt, "DataTable", true);

                Response.Clear();
                Response.Buffer = true;
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                Response.AddHeader("Content-Disposition", "attachment; filename=\"" + sheetname + ".xlsx\"");


                using (MemoryStream stream = new MemoryStream())
                {
                    
                    workbook.SaveAs(stream);
                    stream.WriteTo(Response.OutputStream);
                    // ScriptManager.RegisterStartupScript(this, this.GetType(), "hideNsqfLoader ", "document.getElementById('nsqfLoader').style.display = 'none';", true);
                    Response.Flush();

                }

            }
        }
        catch (Exception ex)
        {

            throw ex;
        }

    }

    protected void Exce2lOld(object sender, EventArgs e)
    {
        DataTable dt = new DataTable();

        try
        {
            SqlConnection sqlCon = new SqlConnection(connectionString);
            
            string sql = @"SELECT   * from Module_Type";
            using (SqlCommand cmd = new SqlCommand(sql, sqlCon))
            {

                cmd.CommandTimeout = 0;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dt);
            }

            //HttpResponse response = HttpContext.Current.Response;
            string courseName = ddlCourse.SelectedItem.ToString();
            string examMonth = ddlMonth.SelectedItem.ToString();
            string examYear = ddl_year.SelectedItem.ToString();
            string timestamp = DateTime.Now.ToString("ddMMyyyy_HHmmss");
            string sheetname = string.Format("VA_{0}_{1}_{2}_{3}", courseName, examMonth, examYear, timestamp);
            using (XLWorkbook workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Data");

                worksheet.Cell(1, 1).InsertTable(dt, "DataTable", true);

                using (MemoryStream stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    byte[] bytes = stream.ToArray();
                    Response.Clear();
                    Response.ClearHeaders();
                    Response.ClearContent();
                    Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    Response.AddHeader("Content-Disposition", "attachment; filename=\"" + sheetname + ".xlsx\"");
                    Response.AddHeader("Content-Length", bytes.Length.ToString());
                    Response.BinaryWrite(bytes);
                    Response.Flush();
                    HttpContext.Current.ApplicationInstance.CompleteRequest();

                }

            }
        }
        catch (Exception ex)
        {

            throw ex;
        }

    }
}