using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.DataVisualization.Charting;
using System.Web.UI.WebControls;
using EConnect.URM;

public partial class HO_NSQFResultProcessing_RC : BasePage
{
    //string constring = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString.ToString();
    string constring = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString.ToString();

    int currentRoleId = 0;
    Int32 loginUserNo = 0;
    UserType loginUserType;
    Int64 entityID = 0;
    protected void Page_Load(object sender, EventArgs e)
    {
        try {

            //currentRoleId = 5;
            //loginUserNo = 50949; //288246;
            //loginUserType = UserType.RegionalCenter;
            //entityID = 22;



            if (IsSessionAlive() == false)
            { Response.Redirect("../Index.aspx"); }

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
                // in future the rc should come from  login  no  need to  bind rc through  session
                BindRegionalCenter();
                //ViewState["ShowGrid"] = false;
            }


        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void BindRegionalCenter()
    {
        try
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(constring))
            {
                using (SqlCommand cmd = new SqlCommand("select  id, Name from  Regional_Center order by Name asc", conn))
                //using (SqlCommand cmd = new SqlCommand("select  id, Name from  Regional_Center where id in (select USER_REF_NO from URM_USER_MASTER where USER_NO = @UserNo and USER_TYPE = 5) order by name asc", conn))
                {
                    cmd.Connection = conn;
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
                        //ddlRC.SelectedIndex = 0;       //added on 27/02/2026
                        //ddlRC.Enabled = false;         //added on 27/02/2026

                        ddlRC.Items.Insert(0, new ListItem("-- Select RC --", "")); // commented on 27/02/2026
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
    protected void BindDetails()
    {
        try
        {
            string selectedExamMonth = ddlExamMonth.SelectedValue;
            string selectedExamYear = ddlExamYear.SelectedValue;
            string selectedCourse = ddlCourseName.SelectedValue;
            string selectedInstitute = ddlInstituteName.SelectedValue;

            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourseName.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourseName.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlExamMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlExamMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddlExamYear.SelectedValue) ? (int?)null : Convert.ToInt32(ddlExamYear.SelectedValue);
            int? instituteId = string.IsNullOrEmpty(ddlInstituteName.SelectedValue) ? (int?)null : Convert.ToInt32(ddlInstituteName.SelectedValue);
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(constring))
            {
                using (SqlCommand cmd = new SqlCommand("usp_nsqf_result_process_dropdown2", conn))
                {
                    cmd.Connection = conn;
                    cmd.CommandType = CommandType.StoredProcedure;
                    //cmd.Parameters.Add(new SqlParameter("@exam_year", examYear));
                    cmd.Parameters.Add(new SqlParameter("@Prc_id", rcId));
                    cmd.Parameters.Add(new SqlParameter("@PCourse_id", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
                    cmd.Parameters.Add(new SqlParameter("@PInstitute_id", SqlDbType.Int) { Value = instituteId ?? (object)DBNull.Value });
                    cmd.Parameters.Add(new SqlParameter("@PExam_month_id", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                    cmd.Parameters.Add(new SqlParameter("@PExam_year_id", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });
                    //cmd.Parameters.Add(new SqlParameter("@PMsg", SqlDbType.Int) { Value = rcId ?? (object)DBNull.Value });

                    SqlParameter outputParam = new SqlParameter("@PMsg", SqlDbType.NVarChar, 255);
                    outputParam.Direction = ParameterDirection.Output;
                    cmd.Parameters.Add(outputParam);
                    cmd.CommandTimeout = 5000;
                    SqlDataAdapter sda = new SqlDataAdapter(cmd);
                    sda.Fill(dt);
                    if (dt.Rows.Count > 0)
                    {


                        //if (changedDropdown == "RC")
                        //{
                        //    ddlExamMonth.DataSource = dt;
                        //    ddlExamMonth.DataTextField = "Exam_Month_Name";
                        //    ddlExamMonth.DataValueField = "Exam_Month_id";
                        //    ddlExamMonth.DataBind();
                        //}
                        //else if (changedDropdown == "ExamMonth")
                        //{
                        //    ddlExamYear.DataSource = dt;
                        //    ddlExamYear.DataTextField = "Exam_Year";
                        //    ddlExamYear.DataValueField = "Exam_Year";
                        //    ddlExamYear.DataBind();
                        //}
                        //else if (changedDropdown == "ExamYear")
                        //{
                        //    ddlCourseName.DataSource = dt;
                        //    ddlCourseName.DataTextField = "Course_Name";
                        //    ddlCourseName.DataValueField = "Course_ID";
                        //    ddlCourseName.DataBind();
                        //}
                        //else if (changedDropdown == "Course")
                        //{
                        //    ddlInstituteName.DataSource = dt;
                        //    ddlInstituteName.DataTextField = "Institute_Name";
                        //    ddlInstituteName.DataValueField = "Institute_ID";
                        //    ddlInstituteName.DataBind();
                        //}

                        //// Ensure each dropdown has a default item
                        //ddlExamMonth.Items.Insert(0, new ListItem("--Select One--", "0"));
                        //ddlExamYear.Items.Insert(0, new ListItem("--Select One--", "0"));
                        //ddlCourseName.Items.Insert(0, new ListItem("--Select One--", "0"));
                        //ddlInstituteName.Items.Insert(0, new ListItem("--Select One--", "0"                      

                        //if (changedDropdown == "RC" || changedDropdown == "ExamYear")
                        //{

                        //}

                        //if (changedDropdown == "RC" || changedDropdown == "ExamMonth")
                        //{
                        //    BindDropdown(ddlExamMonth, dt, "Exam_Month_Name", "Exam_Month_id", null);
                        //    BindDropdown(ddlExamYear, dt, "Exam_Year", "Exam_Year", null);
                        //    BindDropdown(ddlCourseName, dt, "Course_Name", "Course_ID", null);
                        //    BindDropdown(ddlInstituteName, dt, "Institute_Name", "Institute_ID", null);
                        //}
                        //if (changedDropdown == "ExamYear")
                        //{
                        //    BindDropdown(ddlCourseName, dt, "Course_Name", "Course_ID", null);
                        //    BindDropdown(ddlInstituteName, dt, "Institute_Name", "Institute_ID", null);
                        //}
                        //if (changedDropdown == "Course")
                        //{
                        //    BindDropdown(ddlInstituteName, dt, "Institute_Name", "Institute_ID", null);
                        //}



                        BindDropdown(ddlExamMonth, dt, "Exam_Month_Name", "Exam_Month_id", selectedExamMonth);
                        BindDropdown(ddlExamYear, dt, "Exam_Year", "Exam_Year", selectedExamYear);
                        BindDropdown(ddlCourseName, dt, "Course_Name", "Course_ID", selectedCourse);
                        BindDropdown(ddlInstituteName, dt, "Institute_Name", "Institute_ID", selectedInstitute);

                        //HashSet<int> uniqueMonths = new HashSet<int>();
                        //DataTable distinctTable = dt.Clone(); // Clone structure only

                        //foreach (DataRow row in dt.Rows)
                        //{
                        //    int monthId = Convert.ToInt32(row["Exam_Month_id"]);
                        //    if (uniqueMonths.Add(monthId)) // Add returns false if duplicate
                        //    {
                        //        distinctTable.ImportRow(row);
                        //    }
                        //}

                        //ddlExamMonth.Items.Clear();
                        //ddlExamMonth.DataSource = distinctTable;
                        //ddlExamMonth.DataTextField = "Exam_Month_Name";
                        //ddlExamMonth.DataValueField = "Exam_Month_id";

                        //ddlExamMonth.DataBind();
                        //ddlExamMonth.Items.Insert(0, new ListItem("-- Select Exam Month --", ""));

                        //HashSet<int> uniqueYears = new HashSet<int>();
                        //DataTable distinctYears = dt.Clone(); // Clone structure only

                        //foreach (DataRow row in dt.Rows)
                        //{
                        //    int year = Convert.ToInt32(row["Exam_Year"]);
                        //    if (uniqueYears.Add(year)) // Add returns false if duplicate
                        //    {
                        //        distinctYears.ImportRow(row);
                        //    }
                        //}

                        //ddlExamYear.Items.Clear();
                        //ddlExamYear.DataSource = distinctYears;
                        //ddlExamYear.DataTextField = "Exam_Year";
                        //ddlExamYear.DataValueField = "Exam_Year";

                        //ddlExamYear.DataBind();
                        //ddlExamYear.Items.Insert(0, new ListItem("-- Select Exam Year --", ""));



                        //HashSet<int> uniqueCourses = new HashSet<int>();
                        //DataTable distinctCourses = dt.Clone(); // Clone structure only

                        //foreach (DataRow row in dt.Rows)
                        //{
                        //    int course = Convert.ToInt32(row["Course_ID"]);
                        //    if (uniqueYears.Add(course)) // Add returns false if duplicate
                        //    {
                        //        distinctCourses.ImportRow(row);
                        //    }
                        //}

                        //ddlCourseName.Items.Clear();
                        //ddlCourseName.DataSource = distinctCourses;
                        //ddlCourseName.DataTextField = "Course_Name";
                        //ddlCourseName.DataValueField = "Course_ID";

                        //ddlCourseName.DataBind();
                        //ddlCourseName.Items.Insert(0, new ListItem("-- Select Course --", ""));



                        //HashSet<int> uniqueInstitutes = new HashSet<int>();
                        //DataTable distinctInstitutes = dt.Clone(); // Clone structure only

                        //foreach (DataRow row in dt.Rows)
                        //{
                        //    int course = Convert.ToInt32(row["Institute_ID"]);
                        //    if (uniqueInstitutes.Add(course)) // Add returns false if duplicate
                        //    {
                        //        distinctInstitutes.ImportRow(row);
                        //    }
                        //}

                        //ddlInstituteName.Items.Clear();
                        //ddlInstituteName.DataSource = distinctInstitutes;
                        //ddlInstituteName.DataTextField = "Institute_Name";
                        //ddlInstituteName.DataValueField = "Institute_ID";

                        //ddlInstituteName.DataBind();
                        //ddlInstituteName.Items.Insert(0, new ListItem("-- Select Institute --", ""));

                    }

                    //else
                    //{
                    //    lblMessage.Visible = false;
                    //}

                    conn.Close();
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    private void BindDropdown(DropDownList ddl, DataTable dt, string textField, string valueField, string selectedValue)
    {
        string previousSelection = ddl.SelectedValue;

        HashSet<int> uniqueValues = new HashSet<int>();
        DataTable distinctTable = dt.Clone();

        foreach (DataRow row in dt.Rows)
        {
            string dropDownData = row[valueField].ToString();
            if (!string.IsNullOrEmpty(dropDownData)) // chage  by ravi 04/05/2026
            {
                int value = Convert.ToInt32(row[valueField]);
                if (uniqueValues.Add(value))
                {
                    distinctTable.ImportRow(row);
                }
            }
            
        }

        ddl.Items.Clear();
        ddl.DataSource = distinctTable;
        ddl.DataTextField = textField.Trim();
        ddl.DataValueField = valueField.Trim();
        ddl.DataBind();
        ddl.Items.Insert(0, new ListItem("-- Select " + " " + textField + " " + "   --", ""));

         
        if (!string.IsNullOrEmpty(previousSelection) && ddl.Items.FindByValue(previousSelection) != null)
        {
            ddl.SelectedValue = previousSelection;
        }

        if (!string.IsNullOrEmpty(selectedValue))
        {
            ListItem item = ddl.Items.FindByValue(selectedValue);
            if (item != null)
            {
                ddl.SelectedValue = selectedValue;
            }
        }
    }
    //protected void ddlRC_SelectedIndexChanged(object sender, EventArgs e)     //commented by ashutosh on 12/01/2026
    //{                                                                         //commented by ashutosh on 12/01/2026
    //    try                                                                   //commented by ashutosh on 12/01/2026
    //    {                                                                     //commented by ashutosh on 12/01/2026
    //        BindDetails();                                                    //commented by ashutosh on 12/01/2026
    //    }                                                                     //commented by ashutosh on 12/01/2026
    //    catch (Exception ex)                                                  //commented by ashutosh on 12/01/2026
    //    {                                                                     //commented by ashutosh on 12/01/2026
    //        ShowAlert(ex.Message);                                            //commented by ashutosh on 12/01/2026
    //    }                                                                     //commented by ashutosh on 12/01/2026
    //}

    protected void ddlRC_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            // RESET dependent dropdowns
            ddlExamMonth.Items.Clear();
            ddlExamYear.Items.Clear();
            ddlCourseName.Items.Clear();
            ddlInstituteName.Items.Clear();

            ddlExamMonth.Items.Insert(0, new ListItem("-- Select Exam Month --", ""));
            ddlExamYear.Items.Insert(0, new ListItem("-- Select Exam Year --", ""));
            ddlCourseName.Items.Insert(0, new ListItem("-- Select Course --", ""));
            ddlInstituteName.Items.Insert(0, new ListItem("-- Select Institute --", ""));

            grdData.Visible = false;
            btnSave.Visible = false;

            BindDetails();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void ddlExamMonth_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            ddlExamYear.Items.Clear();
            ddlCourseName.Items.Clear();
            ddlInstituteName.Items.Clear();
            btnSave.Visible = false;
            grdData.Visible = false;
            //UpdatePanel7.Update();
            BindDetails();           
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
           
            ddlCourseName.Items.Clear();
            ddlInstituteName.Items.Clear();
            btnSave.Visible = false;
            grdData.Visible = false;
            //UpdatePanel7.Update();
            BindDetails();            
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
            ddlInstituteName.Items.Clear();
            grdData.Visible = false;
            btnSave.Visible = false;
            //UpdatePanel7.Update();
            BindDetails();
            
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }   
    protected void BindGridView()
    {
        try
        {
            SqlConnection sqlCon = new SqlConnection(constring);
            int rcId = Convert.ToInt32(ddlRC.SelectedValue);
            int? courseId = string.IsNullOrEmpty(ddlCourseName.SelectedValue) ? (int?)null : Convert.ToInt32(ddlCourseName.SelectedValue);
            int? examMonth = string.IsNullOrEmpty(ddlExamMonth.SelectedValue) ? (int?)null : Convert.ToInt32(ddlExamMonth.SelectedValue);
            int? examYear = string.IsNullOrEmpty(ddlExamYear.SelectedValue) ? (int?)null : Convert.ToInt32(ddlExamYear.SelectedValue);
            int? instituteId = string.IsNullOrEmpty(ddlInstituteName.SelectedValue) ? (int?)null : Convert.ToInt32(ddlInstituteName.SelectedValue);
            DataTable dt = new DataTable();

            // Assuming you have a SqlConnection named sqlCon
            using (SqlCommand cmd = new SqlCommand("usp_nsqf_result_process_dropdown_based_data", sqlCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@Prc_id", rcId));
                cmd.Parameters.Add(new SqlParameter("@PCourse_id", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@PInstitute_id", SqlDbType.Int) { Value = instituteId ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@PExam_month_id", SqlDbType.Int) { Value = examMonth ?? (object)DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@PExam_year_id", SqlDbType.Int) { Value = examYear ?? (object)DBNull.Value });
                SqlParameter outputParam = new SqlParameter("@PMsg", SqlDbType.NVarChar, 255);
                outputParam.Direction = ParameterDirection.Output;
                cmd.Parameters.Add(outputParam);

                cmd.CommandTimeout = 5000;
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dt);
                //}

                DataColumn srNoColumn = new DataColumn("SrNo", typeof(int));
                dt.Columns.Add(srNoColumn);

                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    dt.Rows[i]["SrNo"] = i + 1;
                }

                if (dt.Rows.Count > 0)
                {
                   // ViewState["ShowGrid"] = true;
                    grdData.Visible = true;
                    grdData.DataSource = dt;
                    grdData.DataBind();
                    btnSave.Visible = true;
                    lblMessage.Visible = false;
                    PagingBar1.Bind(dt, ref grdData);
                   
                }
                else
                {
                    grdData.Visible = false;
                    btnSave.Visible = false;
                    lblMessage.Visible = true;
                    lblMessage.Text = "No data found.";
                    //PagingBar1.Bind(dt, ref grdData);

                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void btnShow_Click(object sender, EventArgs e)
    {
        try
        {
            BindGridView();
           // ViewState["ShowGrid"] = true;           
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            grdData.PageIndex = (NewPageIndex >= 0) ? NewPageIndex : 0;
            //grdData.PageIndex = PagingBar1.CurrentPageIndex;
            grdData.PageIndex =999;
            //btnShow_Click(null, null);
            BindGridView();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void grdData_RowDataBound(object sender, GridViewRowEventArgs e)
    {

        SqlConnection sqlCon = new SqlConnection(constring);
        Int32 maxMarks=0;
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            CheckBox chkSelect = (CheckBox)e.Row.FindControl("chkSelect");
            DropDownList ddlResult = (DropDownList)e.Row.FindControl("ddlResult");
            TextBox txtMarks = (TextBox)e.Row.FindControl("txtMarks");
           
            // HiddenField hfCourseID = (HiddenField)e.Row.FindControl("hfCourseID");
            
            DataRowView drv = e.Row.DataItem as DataRowView;
            if (drv != null)
            {
                int courseId = drv["Course_ID"] != DBNull.Value ? Convert.ToInt32(drv["Course_ID"]) : 0;
                int moduleId = drv["Module_Id"] != DBNull.Value ? Convert.ToInt32(drv["Module_Id"]) : 0;
                int moduleTypeId = drv["Module_Type_ID"] != DBNull.Value ? Convert.ToInt32(drv["Module_Type_ID"]) : 0;
                int instituteId = drv["Institute_ID"] != DBNull.Value ? Convert.ToInt32(drv["Institute_ID"]) : 0;
                int examMonth = drv["Exam_Month_id"] != DBNull.Value ? Convert.ToInt32(drv["Exam_Month_id"]) : 0;
                int examYear = drv["Exam_Year"] != DBNull.Value ? Convert.ToInt32(drv["Exam_Year"]) : 0;
                int registrationNo = Convert.ToInt32(e.Row.Cells[1].Text); 
                string nsqfRollNo = e.Row.Cells[2].Text;


                String marksText = "";
                string resultText = "";

             
                    using (SqlCommand cmd = new SqlCommand("nsqf_get_existing_candidate_marks", sqlCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@Course_id", courseId);
                        cmd.Parameters.AddWithValue("@Registration_no", registrationNo);
                        cmd.Parameters.AddWithValue("@Institute_id", instituteId);
                        cmd.Parameters.AddWithValue("@Module_id", moduleId);
                        cmd.Parameters.AddWithValue("@Module_type_id", moduleTypeId);
                        cmd.Parameters.AddWithValue("@NSQF_roll_no", nsqfRollNo);
                        cmd.Parameters.AddWithValue("@Exam_month", examMonth);
                        cmd.Parameters.AddWithValue("@Exam_year", examYear);

                        sqlCon.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                            // marksText = reader["Marks"] != DBNull.Value ? Convert.ToInt32(reader["Marks"]) : 0;
                            marksText = reader["Marks"] != DBNull.Value ? reader["Marks"].ToString() : string.Empty;
                            resultText = reader["Result"] != DBNull.Value ? reader["Result"].ToString() : "";
                            }
                        }
                    }
                if (!string.IsNullOrEmpty(resultText))
                {
                    //txtMarks.Text = marksText;
                    txtMarks.Text = (resultText == "Absent" ? "No marks allowed" : marksText);
                    ddlResult.SelectedValue = resultText;
                    chkSelect.Checked = true;
                    txtMarks.Attributes["disabled"] = "disabled";
                    chkSelect.InputAttributes["disabled"] = "disabled";
                    ddlResult.Attributes["disabled"] = "disabled";

                }
                if (string.IsNullOrEmpty(resultText))
                {
                    txtMarks.Attributes["disabled"] = "disabled";
                    chkSelect.InputAttributes["disabled"] = "disabled";

                }


                    using (SqlCommand cmd = new SqlCommand("usp_nsqf_max_marks", sqlCon))
                    {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@courseId", courseId);
                    cmd.Parameters.AddWithValue("@moduleId", moduleId);
                    cmd.Parameters.AddWithValue("@moduleTypeId", moduleTypeId);
                    object result = cmd.ExecuteScalar();
                    sqlCon.Close();

                    if (result != null)
                        maxMarks = Convert.ToInt32(result);
                }
            
                int passingMarks = (int)(maxMarks * 0.5);

                e.Row.Attributes["data-max-marks"] = maxMarks.ToString();
                e.Row.Attributes["data-passing-marks"] = passingMarks.ToString();

                ddlResult.Attributes["onchange"] = "validateMarksEntry(this)";
              
            }
        }
    }
    protected void chkDeclaration_CheckedChanged(object sender, EventArgs e)
    {
        btnSave.Enabled = chkDeclaration.Checked;
    }
    protected void btnSave_Click(object sender, EventArgs e)
    {
        try
        {
            if (chkDeclaration.Checked)
            {


                using (SqlConnection conn = new SqlConnection(constring))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction()) // Start transaction
                    {
                        try
                        {
                            DataTable dt = new DataTable();
                            int savedCount = 0;
                            bool absentFlag = false;
                            string resultOut = "";
                            int marksOut = 0;
                            int UserID = loginUserNo;  //take from  session

                            foreach (GridViewRow row in grdData.Rows)
                            {
                                if (row.RowType == DataControlRowType.DataRow)
                                {

                                    CheckBox chkSelect = (CheckBox)row.FindControl("chkSelect");
                                    DropDownList ddlResult = (DropDownList)row.FindControl("ddlResult");
                                    TextBox txtMarks = (TextBox)row.FindControl("txtMarks");

                                    int registrationNo = Convert.ToInt32(row.Cells[1].Text.Trim()); // 2nd column
                                    string nsqfRollNo = row.Cells[2].Text.Trim(); // 3rd column
                                    string result = ddlResult.SelectedValue;
                                    string marksText = txtMarks.Text.Trim();
                                    if (result == "Absent")
                                        absentFlag = true;
                                    else
                                        absentFlag = false;
                                    if (chkSelect.Checked && chkSelect.Enabled )
                                    {
                                        int courseId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Course_ID"]);
                                        int moduleId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Module_Id"]);
                                        int moduleTypeId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Module_Type_ID"]);
                                        //int instituteId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Institute_ID"]);
                                        int instituteId = grdData.DataKeys[row.RowIndex]["Institute_ID"] != DBNull.Value ? Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Institute_ID"]): 0;

                                        int examMonth = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Exam_Month_id"]);
                                        int examYear = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Exam_Year"]);
                                        bool FinalizeFlag = Convert.ToBoolean(null);

                                        bool isResultEntered = !string.IsNullOrEmpty(result);
                                        bool isMarksEntered = !string.IsNullOrEmpty(marksText);

                                        //if (isResultEntered  && !chkSelect.Checked && chkSelect.Enabled)
                                        //{
                                        //   //ScriptManager.RegisterStartupScript(this, this.GetType(), "alert", ShowAlert("Please check the checkbox and enter marks.", true));

                                        //   ShowAlert("Please check the checkbox and enter marks. ");
                                        //    return;
                                        //}
                                        //if (isMarksEntered && !chkSelect.Checked && chkSelect.Enabled)
                                        //{
                                        //    ShowAlert("Please check the checkbox and select result.");
                                        //    return;
                                        //}
                                        //if ((isMarksEntered && isResultEntered) && !chkSelect.Checked && chkSelect.Enabled)
                                        //{
                                        //    ShowAlert("Please check the checkbox.");
                                        //    return;
                                        //}
                                        if (chkSelect.Checked && chkSelect.Enabled && isResultEntered)
                                        {
                                            int? marks = string.IsNullOrEmpty(marksText) ? 0 : Convert.ToInt32(marksText);
                                            if (!marks.HasValue && isResultEntered && (result == "Pass" || result == "Fail"))
                                            {
                                                //   grdData.Visible = false;
                                                // btnSave.Visible = false;
                                                lblMessage.Visible = true;
                                                lblMessage.Text = "Please enter  the marks for Registration No " + registrationNo;
                                                return;
                                            }

                                            using (SqlCommand cmd = new SqlCommand("usp_nsqf_modulewise_result_byRC", conn, transaction))
                                            {
                                                cmd.CommandType = CommandType.StoredProcedure;
                                                cmd.Parameters.AddWithValue("@Registration_no", registrationNo);
                                                cmd.Parameters.AddWithValue("@Institute_id", instituteId);
                                                cmd.Parameters.AddWithValue("@Course_id", courseId);
                                                cmd.Parameters.AddWithValue("@Module_id", moduleId);
                                                cmd.Parameters.AddWithValue("@Module_type_id", moduleTypeId);
                                                cmd.Parameters.AddWithValue("@Exam_month", examMonth);
                                                cmd.Parameters.AddWithValue("@Exam_year", examYear);
                                                cmd.Parameters.AddWithValue("@NSQF_roll_no", nsqfRollNo);
                                                cmd.Parameters.AddWithValue("@Result", result);
                                                cmd.Parameters.AddWithValue("@Marks", marks);
                                                cmd.Parameters.AddWithValue("@Result_entered_date", DateTime.Now);
                                                cmd.Parameters.AddWithValue("@Result_entered_by", UserID);
                                                cmd.Parameters.AddWithValue("@Absent_flag", absentFlag);
                                                // cmd.Parameters.AddWithValue("@FinalizeFlag", FinalizeFlag);

                                                SqlParameter outputParam = new SqlParameter("@msg", SqlDbType.NVarChar, 255);
                                                outputParam.Direction = ParameterDirection.Output;
                                                cmd.Parameters.Add(outputParam);
                                                cmd.ExecuteNonQuery();
                                                savedCount++;
                                            }
                                        }
                                    }
                                }
                            }

                            if (savedCount > 0)
                            {
                                btnSave.Visible = false;
                                //BindGridView();
                                grdData.Visible = false;
                                lblMessage.Visible = true;
                                lblMessage.Text = savedCount + " records saved successfully!";
                                lblMessage.ForeColor = System.Drawing.Color.Green;
                            }
                            else
                            {
                                lblMessage.Visible = true;
                                lblMessage.Text = savedCount + " record saved.Please enter the marks carefully.";
                                lblMessage.ForeColor = System.Drawing.Color.Red;
                                // grdData.Visible = false;                      
                                // btnSave.Visible = false;
                                //BindGridView();
                            }

                            transaction.Commit();
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            lblMessage.Text = "Error: " + ex.Message;
                            lblMessage.ForeColor = System.Drawing.Color.Red;
                        }
                    }

                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert("Please confirm the declaration before saving. " + ex.Message, true);
        }


    }

    //protected void btnFinalize_Click(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        using (SqlConnection conn = new SqlConnection(constring))
    //        {
    //            conn.Open();
    //            using (SqlTransaction transaction = conn.BeginTransaction()) // Start transaction
    //            {
    //                try
    //                {
    //                    DataTable dt = new DataTable();                                                                      
    //                    int UserID = 9999;  // take from  session

    //                    foreach (GridViewRow row in grdData.Rows)
    //                    {
    //                        if (row.RowType == DataControlRowType.DataRow)
    //                        {

    //                            CheckBox chkSelect = (CheckBox)row.FindControl("chkSelect");
    //                            // DropDownList ddlResult = (DropDownList)row.FindControl("ddlResult");
    //                            //TextBox txtMarks = (TextBox)row.FindControl("txtMarks");

    //                            //int courseId = row["Course_ID"] != DBNull.Value ? Convert.ToInt32(drv["Course_ID"]) : 0;

    //                            int registrationNo = Convert.ToInt32(row.Cells[1].Text.Trim()); // 2nd column
    //                            string nsqfRollNo = row.Cells[2].Text.Trim(); // 3rd column
    //                           //  string result = ddlResult.SelectedValue;
    //                           // string marksText = txtMarks.Text.Trim();                               

    //                            int courseId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Course_ID"]);
    //                            int moduleId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Module_Id"]);
    //                            int moduleTypeId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Module_Type_ID"]);
    //                            int instituteId = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Institute_ID"]);
    //                            int examMonth = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Exam_Month_id"]);
    //                            int examYear = Convert.ToInt32(grdData.DataKeys[row.RowIndex]["Exam_Year"]);

    //                            if (chkSelect.Checked )
    //                            {
    //                                // int marks = marksText != null ? Convert.ToInt32(marksText):0;

    //                                int? marks = string.IsNullOrEmpty(marksText) ? (int?)null : Convert.ToInt32(marksText);
    //                                using (SqlCommand cmd = new SqlCommand("usp_nsqf_modulewise_result_byRC", conn, transaction))
    //                                {
    //                                    cmd.CommandType = CommandType.StoredProcedure;
    //                                    cmd.Parameters.AddWithValue("@Registration_no", registrationNo);
    //                                    cmd.Parameters.AddWithValue("@Institute_id", instituteId);
    //                                    cmd.Parameters.AddWithValue("@Course_id", courseId);
    //                                    cmd.Parameters.AddWithValue("@Module_id", moduleId);
    //                                    cmd.Parameters.AddWithValue("@Module_type_id", moduleTypeId);
    //                                    cmd.Parameters.AddWithValue("@Exam_month", examMonth);
    //                                    cmd.Parameters.AddWithValue("@Exam_year", examYear);
    //                                    cmd.Parameters.AddWithValue("@NSQF_roll_no", nsqfRollNo);
    //                                    cmd.Parameters.AddWithValue("@Result", result);
    //                                    cmd.Parameters.AddWithValue("@Marks", marks);
    //                                    cmd.Parameters.AddWithValue("@Result_entered_date", DateTime.Now);
    //                                    cmd.Parameters.AddWithValue("@Result_entered_by", UserID);
    //                                    cmd.Parameters.AddWithValue("@Absent_flag", absentFlag);


    //                                    SqlParameter outputParam = new SqlParameter("@msg", SqlDbType.NVarChar, 255);
    //                                    outputParam.Direction = ParameterDirection.Output;
    //                                    cmd.Parameters.Add(outputParam); ;

    //                                    cmd.ExecuteNonQuery();
    //                                    savedCount++;
    //                                }
    //                            }
    //                        }
    //                    }

    //                    transaction.Commit();

    //                    //  ViewState["ShowGrid"] = false;
    //                    btnSave.Visible = false;
    //                    //BindGridView();
    //                    grdData.Visible = false;
    //                    lblMessage.Visible = true;
    //                    lblMessage.Text = savedCount + " records saved successfully!";
    //                    lblMessage.ForeColor = System.Drawing.Color.Green;
    //                }
    //                catch (Exception ex)
    //                {
    //                    transaction.Rollback();
    //                    lblMessage.Text = "Error: " + ex.Message;
    //                    lblMessage.ForeColor = System.Drawing.Color.Red;
    //                }
    //            }
    //        }

    //    }
    //    catch(Exception ex) 
    //    {

    //    }
    //} 
}
