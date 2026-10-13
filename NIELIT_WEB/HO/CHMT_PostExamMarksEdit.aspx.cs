using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using EConnect.DAL;
using EConnect.URM;
using iTextSharp.text;
using iTextSharp.text.pdf;
using ListItem = System.Web.UI.WebControls.ListItem;

public partial class HO_CHMT_PostExamMarksEdit : BasePage
{
    private string _connectionString = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    private int loginUserNo = 0;
    private int currentRoleId = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            if (IsSessionAlive() == false)
                Response.Redirect("../Index.aspx");

            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);

            // if (!UserManager.HasRight(currentRoleId, enmRight.View))
            // {
            //     Response.Write("Sorry! You don't have rights to view this page");
            //     Response.End();
            // }

            if (!IsPostBack)
            {
                BindCourseCategories();
                BindCourses();
                BindApplicationTypes();
                BindExamYears();
                BindExamMonths();
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void BindApplicationTypes()
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = "SELECT Request_Type_ID, Request_Name FROM PostResultRequestType_Master WHERE Request_Type_ID = 2 ORDER BY Request_Type_ID";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlApplicationType.DataSource = dt;
                    ddlApplicationType.DataTextField = "Request_Name";
                    ddlApplicationType.DataValueField = "Request_Type_ID";
                    ddlApplicationType.DataBind();
                }
            }
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error binding application types: " + ex.Message;
        }
    }

    private void BindCourseCategories()
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = "SELECT ID, Name FROM Course_Category WHERE ID = 3 AND IsActive = 1 ORDER BY Name";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlCourseCategory.DataSource = dt;
                    ddlCourseCategory.DataTextField = "Name";
                    ddlCourseCategory.DataValueField = "ID";
                    ddlCourseCategory.DataBind();

                    if (ddlCourseCategory.Items.FindByValue("3") != null)
                    {
                        ddlCourseCategory.SelectedValue = "3";
                    }
                }
            }
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error binding course categories: " + ex.Message;
        }
    }

    private void BindCourses()
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = "SELECT ID, Name FROM Course WHERE Course_Category_ID = 3 and isactive = 1 ORDER BY Name";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlCourse.DataSource = dt;
                    ddlCourse.DataTextField = "Name";
                    ddlCourse.DataValueField = "ID";
                    ddlCourse.DataBind();

                    ddlCourse.Items.Insert(0, new ListItem("-- Select Course --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error binding courses: " + ex.Message;
        }
    }

    private void BindExamYears()
    {
        try
        {
            ddlExamYear.Items.Clear();
            ddlExamYear.Items.Add(new ListItem("-- All Years --", "0"));

            int currentYear = DateTime.Now.Year;
            for (int yr = currentYear + 1; yr >= currentYear - 1; yr--)
            {
                ddlExamYear.Items.Add(new ListItem(yr.ToString(), yr.ToString()));
            }
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error binding exam years: " + ex.Message;
        }
    }

    private void BindExamMonths()
    {
        try
        {
            ddlExamMonth.Items.Clear();
            ddlExamMonth.Items.Add(new ListItem("-- All Months --", "0"));
            ddlExamMonth.Items.Add(new ListItem("January", "1"));
            ddlExamMonth.Items.Add(new ListItem("July", "7"));
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error binding exam months: " + ex.Message;
        }
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        lblMsg.Text = string.Empty;
        BindGrid();
    }

    private void BindGrid()
    {
        try
        {
            int courseCategoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourse.SelectedValue);
            int requestTypeId = Convert.ToInt32(ddlApplicationType.SelectedValue);
            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
            int examMonth = Convert.ToInt32(ddlExamMonth.SelectedValue);
            int marksChangedFilter = Convert.ToInt32(ddlMarksChangedFilter.SelectedValue);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"
                    SELECT 
                        cead.ID AS DetailID,
                        cpea.ID AS PostExamAppID,
                        cpea.Candidate_id AS CandidateID,
                        cead.Module_ID AS ModuleID,
                        cead.Exam_ID AS ExamID,
                        cpea.Course_Id AS CourseID,
                        ISNULL(cpea.Application_number, cpea.Registration_Number) AS ApplNumber,
                        cpea.Registration_Number AS RegistrationNumber,
                        ISNULL(c.Salutaion, '') + ' ' + ISNULL(c.Name, '') AS CandidateName,
                        ISNULL(m.Short_Name, '') + ' - ' + ISNULL(m.Name, '') AS ModuleName,
                        ISNULL(cead.Theory_marks_out_of_100_new_pattern, 0) AS OrigTheoryMarks,
                        CASE WHEN editLog.ID IS NULL THEN '' ELSE CONVERT(VARCHAR(20), CAST(editLog.New_Theory_Marks_Out_Of_100 AS DECIMAL(5,2))) END AS NewTheoryMarksText,
                        ISNULL(cead.practical_marks_out_of_100_new_pattern, 0) AS PracticalMarks,
                        ISNULL(editLog.Old_Marks_Objective, ISNULL(cead.Marks_Objective, 0)) AS OldObj,
                        ISNULL(editLog.New_Marks_Objective, 0) AS CurrentObj,
                        ISNULL(editLog.Marks_Descriptive, CAST(ROUND(ISNULL(cead.practical_marks_out_of_100_new_pattern, 0) * 0.40, 2) AS DECIMAL(5,2))) AS CurrentDesc,
                        ISNULL(cead.Marks_Grace, 0) AS GraceMarks,
                        ISNULL(editLog.Old_Marks_Total, ISNULL(cead.Marks_Total, 0)) AS OldTotal,
                        ISNULL(editLog.New_Marks_Total, 0) AS CurrentTotal,
                        ISNULL(rgOld.Code, 'NA') + ' (' + ISNULL(rgOld.Description, 'NA') + ')' AS OldGrade,
                        CASE WHEN editLog.ID IS NULL THEN 'NA' ELSE ISNULL(rgNew.Code, 'NA') + ' (' + ISNULL(rgNew.Description, 'NA') + ')' END AS NewGrade,
                        ISNULL(editLog.Remarks, '') AS Remarks,
                        ISNULL(editLog.Higher_Authority_Remarks, '') AS HigherAuthorityRemarks,
                        ISNULL(editLog.Approval_Status_ID, 0) AS ApprovalStatusID,
                        CASE 
                            WHEN editLog.Approval_Status_ID = 1 THEN 'Awaiting Approval'
                            WHEN editLog.Approval_Status_ID = 2 THEN 'Finalized / Approved'
                            WHEN editLog.Approval_Status_ID = 3 THEN 'Revision Needed'
                            ELSE 'Fresh Application'
                        END AS ApprovalStatusName,
                        CASE 
                            WHEN editLog.ID IS NULL THEN 0
                            WHEN editLog.Approval_Status_ID = 3 THEN 0
                            ELSE 1
                        END AS IsAlreadyUpdated
                    FROM course_postexam_application cpea
                    INNER JOIN Course_Exam_Application_Detail cead ON cpea.Candidate_id = cead.Candidate_ID 
                        AND (cpea.Module_ID = cead.Module_ID)
                        AND cpea.Exam_ID = cead.Exam_ID
                     JOIN Course crs ON cpea.Course_Id = crs.ID
                     JOIN Exam e ON cpea.Exam_ID = e.ID
                     JOIN Candidate c ON cpea.Candidate_id = c.ID
                     JOIN Module m ON cead.Module_ID = m.ID
                    LEFT JOIN Course_PostExam_Application_Marks_Edit editLog ON editLog.Course_Exam_Appl_ID = cead.ID
                    LEFT JOIN Result_Grading rgOld ON rgOld.ID = cead.Result_Grade_ID
                    LEFT JOIN Result_Grading rgNew ON rgNew.ID = editLog.New_Result_Grade_ID
                    WHERE crs.Course_Category_ID = @CourseCategoryId
                      AND cpea.Course_Id = @CourseId
                      AND cpea.Request_Type_ID = @RequestTypeId
                      AND (e.Exam_Year = @ExamYear OR @ExamYear = 0)
                      AND (e.Exam_Month = @ExamMonth OR @ExamMonth = 0)
                      AND cpea.Application_Status_ID = 10
                      AND cpea.Payment_Status_ID = 2";

                if (marksChangedFilter == 0)
                {
                    sql += " AND editLog.ID IS NULL";
                }
                else if (marksChangedFilter == 1)
                {
                    sql += " AND editLog.Approval_Status_ID = 1";
                }
                else if (marksChangedFilter == 2)
                {
                    sql += " AND editLog.Approval_Status_ID = 2";
                }
                else if (marksChangedFilter == 3)
                {
                    sql += " AND editLog.Approval_Status_ID = 3";
                }

                sql += " ORDER BY cpea.ID DESC, cead.Module_ID";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CourseCategoryId", courseCategoryId);
                    cmd.Parameters.AddWithValue("@CourseId", courseId);
                    cmd.Parameters.AddWithValue("@RequestTypeId", requestTypeId);
                    cmd.Parameters.AddWithValue("@ExamYear", examYear);
                    cmd.Parameters.AddWithValue("@ExamMonth", examMonth);

                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    gvMarks.DataSource = dt;
                    gvMarks.DataBind();

                    bool isSaveAllowed = (marksChangedFilter != 1 && marksChangedFilter != 2);
                    divSave.Visible = isSaveAllowed && (dt.Rows.Count > 0);
                    lblMsg.Text = "";
                }
            }
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error fetching data: " + ex.Message;
        }
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        int updatedCount = 0;
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (GridViewRow row in gvMarks.Rows)
                        {
                            if (row.RowType == DataControlRowType.DataRow)
                            {
                                CheckBox chkSelect = (CheckBox)row.FindControl("chkSelect");
                                if (chkSelect == null || !chkSelect.Checked)
                                {
                                    continue;
                                }

                                Int64 detailId = Convert.ToInt64(gvMarks.DataKeys[row.RowIndex].Values["DetailID"]);
                                Int64 postExamAppId = Convert.ToInt64(gvMarks.DataKeys[row.RowIndex].Values["PostExamAppID"]);
                                Int64 candidateId = Convert.ToInt64(gvMarks.DataKeys[row.RowIndex].Values["CandidateID"]);
                                int moduleId = Convert.ToInt32(gvMarks.DataKeys[row.RowIndex].Values["ModuleID"]);
                                int examId = Convert.ToInt32(gvMarks.DataKeys[row.RowIndex].Values["ExamID"]);
                                int courseIdVal = Convert.ToInt32(gvMarks.DataKeys[row.RowIndex].Values["CourseID"]);

                                TextBox txtNewTheory = (TextBox)row.FindControl("txtNewTheoryMarks");
                                Label lblOrigTheory = (Label)row.FindControl("lblOrigTheory");
                                Label lblPractical = (Label)row.FindControl("lblPracticalMarks");
                                Label lblGrace = (Label)row.FindControl("lblGraceMarks");
                                TextBox txtRemarks = (TextBox)row.FindControl("txtRemarks");

                                string rawInput = txtNewTheory != null ? txtNewTheory.Text.Trim() : "";
                                decimal origTheory = 0m;
                                decimal newTheory = 0m;
                                decimal practical = 0m;
                                decimal grace = 0m;

                                Decimal.TryParse(lblOrigTheory != null ? lblOrigTheory.Text.Trim() : "0", out origTheory);
                                Decimal.TryParse(lblPractical != null ? lblPractical.Text.Trim() : "0", out practical);
                                Decimal.TryParse(lblGrace != null ? lblGrace.Text.Trim() : "0", out grace);

                                if (string.IsNullOrEmpty(rawInput))
                                {
                                    // If marks are NOT entered for a selected candidate, default to using Old/Original Theory Marks!
                                    newTheory = origTheory;
                                    if (txtNewTheory != null)
                                    {
                                        txtNewTheory.Text = origTheory.ToString("F2");
                                    }
                                }
                                else
                                {
                                    if (!Decimal.TryParse(rawInput, out newTheory) || newTheory < 0m || newTheory > 100m)
                                    {
                                        trans.Rollback();
                                        lblMsg.ForeColor = System.Drawing.Color.Red;
                                        lblMsg.Text = "Invalid Theory Marks (" + rawInput + "). Marks must be a valid number between 0.00 and 100.00.";
                                        return;
                                    }
                                }
                                newTheory = Math.Round(newTheory, 2);

                                decimal origObj = Math.Round(origTheory * 0.60m, 2);
                                decimal newObj = Math.Round(newTheory * 0.60m, 2);
                                decimal desc = Math.Round(practical * 0.40m, 2);
                                decimal origTotal = origObj + desc + grace;
                                decimal newTotal = newObj + desc + grace;

                                bool isOrigTheoryPassed = (origTheory >= 33m);
                                bool isOrigPracticalPassed = (practical >= 33m);
                                int selectedCatId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
                                int oldGradeId = (!isOrigTheoryPassed || !isOrigPracticalPassed) ? GetFailGradeId(selectedCatId, conn, trans) : GetGradeIdByPercentage(selectedCatId, origTotal, conn, trans);

                                bool isNewTheoryPassed = (newTheory >= 33m);
                                bool isNewPracticalPassed = (practical >= 33m);
                                int newGradeId = (!isNewTheoryPassed || !isNewPracticalPassed) ? GetFailGradeId(selectedCatId, conn, trans) : GetGradeIdByPercentage(selectedCatId, newTotal, conn, trans);

                                bool isMarksChanged = (newTheory != origTheory);
                                string remarksText = txtRemarks != null ? txtRemarks.Text.Trim() : "";
                                if (string.IsNullOrEmpty(remarksText) && (string.IsNullOrEmpty(rawInput) || newTheory == origTheory))
                                {
                                    remarksText = "No marks were entered for this candidate manually";
                                    if (txtRemarks != null)
                                    {
                                        txtRemarks.Text = remarksText;
                                    }
                                }

                                string createdByUserId = loginUserNo.ToString();
                                string createdByUserName = loginUserNo.ToString();
                                GetUserInfo(loginUserNo, out createdByUserId, out createdByUserName, conn, trans);

                                // 1. Insert or Update Course_PostExam_Application_Marks_Edit log table (Status 1 = Pending Approval)
                                string logSql = @"
                                    IF EXISTS (
                                        SELECT 1 FROM Course_PostExam_Application_Marks_Edit 
                                        WHERE PostExam_App_ID = @PostExamAppID 
                                          AND Candidate_ID = @CandidateID 
                                          AND Exam_ID = @ExamID 
                                          AND Module_ID = @ModuleID
                                    )
                                    BEGIN
                                        UPDATE Course_PostExam_Application_Marks_Edit SET
                                            Course_Exam_Appl_ID = @DetailID,
                                            Practical_Marks_Out_Of_100 = @Practical,
                                            Marks_Descriptive = @Desc,
                                            Marks_Grace = @Grace,
                                            Old_Theory_Marks_Out_Of_100 = @OrigTheory,
                                            New_Theory_Marks_Out_Of_100 = @NewTheory,
                                            Old_Marks_Objective = @OrigObj,
                                            New_Marks_Objective = @NewObj,
                                            Old_Marks_Total = @OrigTotal,
                                            New_Marks_Total = @NewTotal,
                                            Old_Result_Grade_ID = @OldGradeID,
                                            New_Result_Grade_ID = @NewGradeID,
                                            Is_Marks_Changed = @IsMarksChanged,
                                            Remarks = @Remarks,
                                            Created_By = @CreatedBy,
                                            Created_By_User_ID = @CreatedByUserId,
                                            Created_By_User_Name = @CreatedByUserName,
                                            Created_On = GETDATE(),
                                            Approval_Status_ID = 1,
                                            Higher_Authority_Remarks = NULL,
                                            Approved_By = NULL,
                                            Approved_By_User_ID = NULL,
                                            Approved_By_User_Name = NULL,
                                            Approved_On = NULL
                                        WHERE PostExam_App_ID = @PostExamAppID 
                                          AND Candidate_ID = @CandidateID 
                                          AND Exam_ID = @ExamID 
                                          AND Module_ID = @ModuleID
                                    END
                                    ELSE
                                    BEGIN
                                        INSERT INTO Course_PostExam_Application_Marks_Edit (
                                            Course_Exam_Appl_ID, PostExam_App_ID, Candidate_ID, Registration_Number,
                                            Exam_ID, Course_ID, Module_ID, Request_Type_ID,
                                            Practical_Marks_Out_Of_100, Marks_Descriptive, Marks_Grace,
                                            Old_Theory_Marks_Out_Of_100, New_Theory_Marks_Out_Of_100,
                                            Old_Marks_Objective, New_Marks_Objective,
                                            Old_Marks_Total, New_Marks_Total,
                                            Old_Result_Grade_ID, New_Result_Grade_ID,
                                            Is_Marks_Changed, Remarks, Created_By, Created_By_User_ID, Created_By_User_Name, Created_On,
                                            Approval_Status_ID
                                        ) VALUES (
                                            @DetailID, @PostExamAppID, @CandidateID, @RegNo,
                                            @ExamID, @CourseID, @ModuleID, @RequestTypeID,
                                            @Practical, @Desc, @Grace,
                                            @OrigTheory, @NewTheory,
                                            @OrigObj, @NewObj,
                                            @OrigTotal, @NewTotal,
                                            @OldGradeID, @NewGradeID,
                                            @IsMarksChanged, @Remarks, @CreatedBy, @CreatedByUserId, @CreatedByUserName, GETDATE(),
                                            1
                                        )
                                    END";

                                using (SqlCommand cmdLog = new SqlCommand(logSql, conn, trans))
                                {
                                    cmdLog.Parameters.AddWithValue("@DetailID", detailId);
                                    cmdLog.Parameters.AddWithValue("@PostExamAppID", postExamAppId);
                                    cmdLog.Parameters.AddWithValue("@CandidateID", candidateId);
                                    cmdLog.Parameters.AddWithValue("@RegNo", row.Cells[2].Text.Trim());
                                    cmdLog.Parameters.AddWithValue("@ExamID", examId);
                                    cmdLog.Parameters.AddWithValue("@CourseID", courseIdVal);
                                    cmdLog.Parameters.AddWithValue("@ModuleID", moduleId);
                                    cmdLog.Parameters.AddWithValue("@RequestTypeID", Convert.ToInt32(ddlApplicationType.SelectedValue));
                                    cmdLog.Parameters.AddWithValue("@Practical", practical);
                                    cmdLog.Parameters.AddWithValue("@Desc", desc);
                                    cmdLog.Parameters.AddWithValue("@Grace", grace);
                                    cmdLog.Parameters.AddWithValue("@OrigTheory", origTheory);
                                    cmdLog.Parameters.AddWithValue("@NewTheory", newTheory);
                                    cmdLog.Parameters.AddWithValue("@OrigObj", origObj);
                                    cmdLog.Parameters.AddWithValue("@NewObj", newObj);
                                    cmdLog.Parameters.AddWithValue("@OrigTotal", origTotal);
                                    cmdLog.Parameters.AddWithValue("@NewTotal", newTotal);
                                    cmdLog.Parameters.AddWithValue("@OldGradeID", oldGradeId);
                                    cmdLog.Parameters.AddWithValue("@NewGradeID", newGradeId);
                                    cmdLog.Parameters.AddWithValue("@IsMarksChanged", isMarksChanged ? 1 : 0);
                                    cmdLog.Parameters.AddWithValue("@Remarks", remarksText);
                                    cmdLog.Parameters.AddWithValue("@CreatedBy", loginUserNo);
                                    cmdLog.Parameters.AddWithValue("@CreatedByUserId", createdByUserId);
                                    cmdLog.Parameters.AddWithValue("@CreatedByUserName", createdByUserName);

                                    cmdLog.ExecuteNonQuery();
                                    updatedCount++;
                                }
                            }
                        }

                        if (updatedCount == 0)
                        {
                            trans.Rollback();
                            lblMsg.ForeColor = System.Drawing.Color.Red;
                            lblMsg.Text = "Please select at least one candidate application using the checkbox before saving.";
                            return;
                        }

                        trans.Commit();
                        lblMsg.ForeColor = System.Drawing.Color.Green;
                        lblMsg.Text = "Successfully updated marks for " + updatedCount.ToString() + " module application(s).";
                        BindGrid();
                    }
                    catch (Exception exTrans)
                    {
                        trans.Rollback();
                        throw exTrans;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            lblMsg.ForeColor = System.Drawing.Color.Red;
            lblMsg.Text = "Error saving marks: " + ex.Message;
        }
    }

    private string txtNewTheoryMarksText(TextBox txt)
    {
        return txt != null ? txt.Text.Trim() : "0";
    }

    private int GetFailGradeId(int courseCategoryId, SqlConnection conn, SqlTransaction trans)
    {
        string sql = @"
            SELECT TOP 1 ID 
            FROM Result_Grading 
            WHERE Course_Category_ID = @CourseCatId 
              AND (Code = 'F' OR UPPER(Description) LIKE '%FAIL%')
            ORDER BY ID";

        using (SqlCommand cmd = new SqlCommand(sql, conn, trans))
        {
            cmd.Parameters.AddWithValue("@CourseCatId", courseCategoryId);
            object res = cmd.ExecuteScalar();
            if (res != null && res != DBNull.Value)
            {
                return Convert.ToInt32(res);
            }
        }
        return 0;
    }

    private int GetGradeIdByPercentage(int courseCategoryId, decimal marksTotal, SqlConnection conn, SqlTransaction trans)
    {
        string sql = @"
            SELECT TOP 1 ID 
            FROM Result_Grading 
            WHERE Course_Category_ID = @CourseCatId 
              AND @MarksTotal >= Percentage_From 
              AND @MarksTotal <= Percentage_To
            ORDER BY Percentage_From DESC";

        using (SqlCommand cmd = new SqlCommand(sql, conn, trans))
        {
            cmd.Parameters.AddWithValue("@CourseCatId", courseCategoryId);
            cmd.Parameters.AddWithValue("@MarksTotal", marksTotal);
            object res = cmd.ExecuteScalar();
            if (res != null && res != DBNull.Value)
            {
                return Convert.ToInt32(res);
            }
        }

        // Fallback: If no exact range matched, query top grade or fallback
        string fallbackSql = "SELECT TOP 1 ID FROM Result_Grading WHERE Course_Category_ID = @CourseCatId ORDER BY Percentage_To DESC";
        using (SqlCommand cmdFallback = new SqlCommand(fallbackSql, conn, trans))
        {
            cmdFallback.Parameters.AddWithValue("@CourseCatId", courseCategoryId);
            object resFallback = cmdFallback.ExecuteScalar();
            if (resFallback != null && resFallback != DBNull.Value)
            {
                return Convert.ToInt32(resFallback);
            }
        }
        return 0;
    }

    private void GetUserInfo(int userNo, out string userId, out string userName, SqlConnection conn, SqlTransaction trans = null)
    {
        userId = userNo.ToString();
        userName = userNo.ToString();

        try
        {
            string sql = @"
                SELECT TOP 1 
                    ISNULL(USER_ID, '') AS UserID,
                    ISNULL(USER_NAME, ISNULL(USER_ID, '')) AS UserName
                FROM urm_user_master 
                WHERE USER_NO = @UserNo";

            using (SqlCommand cmd = new SqlCommand(sql, conn, trans))
            {
                cmd.Parameters.AddWithValue("@UserNo", userNo);
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        userId = dr["UserID"].ToString();
                        userName = dr["UserName"].ToString();
                    }
                }
            }
        }
        catch
        {
            // Fallback gracefully
        }
    }

    protected void btnPrintPdf_Click(object sender, EventArgs e)
    {
        try
        {
            lblMsg.Text = string.Empty;
            int courseCategoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourse.SelectedValue);
            int requestTypeId = Convert.ToInt32(ddlApplicationType.SelectedValue);
            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
            int examMonth = Convert.ToInt32(ddlExamMonth.SelectedValue);

            if (courseId <= 0)
            {
                ShowAlert("Please select a valid Course Name before generating the PDF report.");
                return;
            }

            // 1. Batch completeness check
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string checkSql = @"
                    SELECT COUNT(1) 
                    FROM course_postexam_application cpea
                    INNER JOIN Course_Exam_Application_Detail cead ON cpea.Candidate_id = cead.Candidate_ID 
                        AND (cpea.Module_ID = cead.Module_ID)
                        AND cpea.Exam_ID = cead.Exam_ID
                     JOIN Course crs ON cpea.Course_Id = crs.ID
                     JOIN Exam e ON cpea.Exam_ID = e.ID
                    WHERE crs.Course_Category_ID = @CourseCategoryId
                      AND cpea.Course_Id = @CourseId
                      AND cpea.Request_Type_ID = @RequestTypeId
                      AND (e.Exam_Year = @ExamYear OR @ExamYear = 0)
                      AND (e.Exam_Month = @ExamMonth OR @ExamMonth = 0)
                      AND cpea.Application_Status_ID = 10
                      AND cpea.Payment_Status_ID = 2
                      AND NOT EXISTS (
                          SELECT 1 
                          FROM Course_PostExam_Application_Marks_Edit editLog 
                          WHERE editLog.Course_Exam_Appl_ID = cead.ID
                      )";

                using (SqlCommand cmdCheck = new SqlCommand(checkSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@CourseCategoryId", courseCategoryId);
                    cmdCheck.Parameters.AddWithValue("@CourseId", courseId);
                    cmdCheck.Parameters.AddWithValue("@RequestTypeId", requestTypeId);
                    cmdCheck.Parameters.AddWithValue("@ExamYear", examYear);
                    cmdCheck.Parameters.AddWithValue("@ExamMonth", examMonth);

                    conn.Open();
                    int unenteredCount = Convert.ToInt32(cmdCheck.ExecuteScalar());
                    conn.Close();

                    if (unenteredCount > 0)
                    {
                        ShowAlert(unenteredCount.ToString() + " module candidate(s) in this batch is still pending to enter new theory marks.");
                        return;
                    }
                }

                // 2. Fetch full data for PDF report
                DataTable dtReport = new DataTable();
                string dataSql = @"
                    SELECT 
                        cead.ID AS DetailID,
                        ISNULL(cpea.Application_number, cpea.Registration_Number) AS ApplNumber,
                        cpea.Registration_Number AS RegistrationNumber,
                        ISNULL(c.Salutaion, '') + ' ' + ISNULL(c.Name, '') AS CandidateName,
                        ISNULL(m.Short_Name, '') + ' - ' + ISNULL(m.Name, '') AS ModuleName,
                        ISNULL(editLog.Old_Theory_Marks_Out_Of_100, ISNULL(cead.Theory_marks_out_of_100_new_pattern, 0)) AS OldTheory,
                        ISNULL(editLog.New_Theory_Marks_Out_Of_100, 0) AS NewTheory,
                        ISNULL(cead.practical_marks_out_of_100_new_pattern, 0) AS Practical,
                        ISNULL(editLog.Old_Marks_Objective, ISNULL(cead.Marks_Objective, 0)) AS OldObj,
                        ISNULL(editLog.New_Marks_Objective, 0) AS NewObj,
                        ISNULL(editLog.Marks_Descriptive, CAST(ROUND(ISNULL(cead.practical_marks_out_of_100_new_pattern, 0) * 0.40, 2) AS DECIMAL(5,2))) AS DescMarks,
                        ISNULL(cead.Marks_Grace, 0) AS GraceMarks,
                        ISNULL(editLog.Old_Marks_Total, ISNULL(cead.Marks_Total, 0)) AS OldTotal,
                        ISNULL(editLog.New_Marks_Total, 0) AS NewTotal,
                        ISNULL(rgOld.Code, 'NA') AS OldGrade,
                        CASE WHEN editLog.ID IS NULL THEN 'NA' ELSE ISNULL(rgNew.Code, 'NA') END AS NewGrade,
                        CASE WHEN ISNULL(editLog.Is_Marks_Changed, 0) = 1 THEN 'YES' ELSE 'NO' END AS IsChanged,
                        CASE 
                            WHEN editLog.Approval_Status_ID = 1 THEN 'Awaiting Approval'
                            WHEN editLog.Approval_Status_ID = 2 THEN 'Finalized / Approved'
                            WHEN editLog.Approval_Status_ID = 3 THEN 'Revision Needed'
                            ELSE 'Fresh Application'
                        END AS ApprovalStatusName,
                        ISNULL(editLog.Remarks, '') AS Remarks
                    FROM course_postexam_application cpea
                    INNER JOIN Course_Exam_Application_Detail cead ON cpea.Candidate_id = cead.Candidate_ID 
                        AND (cpea.Module_ID = cead.Module_ID)
                        AND cpea.Exam_ID = cead.Exam_ID
                     JOIN Course crs ON cpea.Course_Id = crs.ID
                     JOIN Exam e ON cpea.Exam_ID = e.ID
                     JOIN Candidate c ON cpea.Candidate_id = c.ID
                     JOIN Module m ON cead.Module_ID = m.ID
                    LEFT JOIN Course_PostExam_Application_Marks_Edit editLog ON editLog.Course_Exam_Appl_ID = cead.ID
                    LEFT JOIN Result_Grading rgOld ON rgOld.ID = cead.Result_Grade_ID
                    LEFT JOIN Result_Grading rgNew ON rgNew.ID = editLog.New_Result_Grade_ID
                    WHERE crs.Course_Category_ID = @CourseCategoryId
                      AND cpea.Course_Id = @CourseId
                      AND cpea.Request_Type_ID = @RequestTypeId
                      AND (e.Exam_Year = @ExamYear OR @ExamYear = 0)
                      AND (e.Exam_Month = @ExamMonth OR @ExamMonth = 0)
                      AND cpea.Application_Status_ID = 10
                      AND cpea.Payment_Status_ID = 2
                    ORDER BY cpea.ID DESC, cead.Module_ID";

                using (SqlCommand cmdData = new SqlCommand(dataSql, conn))
                {
                    cmdData.Parameters.AddWithValue("@CourseCategoryId", courseCategoryId);
                    cmdData.Parameters.AddWithValue("@CourseId", courseId);
                    cmdData.Parameters.AddWithValue("@RequestTypeId", requestTypeId);
                    cmdData.Parameters.AddWithValue("@ExamYear", examYear);
                    cmdData.Parameters.AddWithValue("@ExamMonth", examMonth);

                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmdData);
                    da.Fill(dtReport);
                    conn.Close();
                }

                if (dtReport.Rows.Count == 0)
                {
                    lblMsg.ForeColor = System.Drawing.Color.Red;
                    lblMsg.Text = "No applications found to generate PDF report.";
                    return;
                }

                // 3. Generate PDF Document via iTextSharp
                string categoryName = ddlCourseCategory.SelectedItem != null ? ddlCourseCategory.SelectedItem.Text : "CHMT";
                string courseName = ddlCourse.SelectedItem != null ? ddlCourse.SelectedItem.Text : "";
                string appTypeName = ddlApplicationType.SelectedItem != null ? ddlApplicationType.SelectedItem.Text : "";
                string examYearText = ddlExamYear.SelectedItem != null ? ddlExamYear.SelectedItem.Text : "All";
                string examMonthText = ddlExamMonth.SelectedItem != null ? ddlExamMonth.SelectedItem.Text : "All";

                Document doc = new Document(PageSize.A4.Rotate(), 12, 12, 15, 15);
                using (MemoryStream ms = new MemoryStream())
                {
                    PdfWriter writer = PdfWriter.GetInstance(doc, ms);
                    doc.Open();

                    // Fonts
                    Font titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, BaseColor.BLACK);
                    Font subTitleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, BaseColor.DARK_GRAY);
                    Font headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.WHITE);
                    Font cellFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);
                    Font metaFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, BaseColor.BLACK);

                    // Header Paragraphs
                    Paragraph pHeader = new Paragraph("National Institute of Electronics and Information Technology (NIELIT)", titleFont);
                    pHeader.Alignment = Element.ALIGN_CENTER;
                    doc.Add(pHeader);

                    Paragraph pSubHeader = new Paragraph("Post-Exam Re-Totaling & Disclosure Marks Audit Report", subTitleFont);
                    pSubHeader.Alignment = Element.ALIGN_CENTER;
                    pSubHeader.SpacingAfter = 10f;
                    doc.Add(pSubHeader);

                    // Metadata Box Table
                    PdfPTable metaTable = new PdfPTable(3);
                    metaTable.WidthPercentage = 100;
                    metaTable.SetWidths(new float[] { 33f, 33f, 34f });

                    metaTable.AddCell(new PdfPCell(new Phrase("Course Category: " + categoryName, metaFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });
                    metaTable.AddCell(new PdfPCell(new Phrase("Course Name: " + courseName, metaFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });
                    metaTable.AddCell(new PdfPCell(new Phrase("Application Type: " + appTypeName, metaFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });
                    metaTable.AddCell(new PdfPCell(new Phrase("Exam Year: " + examYearText, metaFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });
                    metaTable.AddCell(new PdfPCell(new Phrase("Exam Month: " + examMonthText, metaFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });
                    metaTable.AddCell(new PdfPCell(new Phrase("Report Generated: " + DateTime.Now.ToString("dd-MMM-yyyy hh:mm tt"), metaFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });

                    metaTable.SpacingAfter = 10f;
                    doc.Add(metaTable);

                    // Main Grid Data Table (18 Columns)
                    PdfPTable table = new PdfPTable(18);
                    table.WidthPercentage = 100;
                    table.SetWidths(new float[] { 3f, 7f, 7f, 9f, 9f, 5f, 5f, 5f, 5f, 5f, 5f, 4f, 5f, 5f, 4f, 4f, 5f, 6f });

                    string[] headers = {
                        "S.No.", "App No.", "Reg. No.", "Candidate Name", "Module Name",
                        "Old Theory (100)", "New Theory (100)", "Practical (100)", "Old Theory (60%)", "New Theory (60%)",
                        "Practical (40%)", "Grace", "Old Total", "New Total", "Old Grade", "New Grade", "Changed Status", "Status"
                    };

                    BaseColor headerBg = new BaseColor(41, 128, 185);
                    foreach (string h in headers)
                    {
                        PdfPCell cell = new PdfPCell(new Phrase(h, headerFont));
                        cell.BackgroundColor = headerBg;
                        cell.HorizontalAlignment = Element.ALIGN_CENTER;
                        cell.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell.Padding = 4;
                        table.AddCell(cell);
                    }

                    int sno = 1;
                    foreach (DataRow row in dtReport.Rows)
                    {
                        table.AddCell(new PdfPCell(new Phrase(sno.ToString(), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["ApplNumber"].ToString(), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["RegistrationNumber"].ToString(), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["CandidateName"].ToString(), cellFont)) { Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["ModuleName"].ToString(), cellFont)) { Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["OldTheory"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["NewTheory"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["Practical"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["OldObj"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["NewObj"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["DescMarks"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["GraceMarks"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["OldTotal"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToDecimal(row["NewTotal"]).ToString("F2"), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["OldGrade"].ToString(), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["NewGrade"].ToString(), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["IsChanged"].ToString(), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        table.AddCell(new PdfPCell(new Phrase(row["ApprovalStatusName"].ToString(), cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                        sno++;
                    }

                    doc.Add(table);

                    doc.Close();

                    byte[] bytes = ms.ToArray();
                    Response.Clear();
                    Response.Buffer = true;
                    Response.ContentType = "application/pdf";
                    Response.AddHeader("content-disposition", "attachment;filename=CHMT_PostExamMarks_AuditReport_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".pdf");
                    Response.Cache.SetCacheability(HttpCacheability.NoCache);
                    Response.BinaryWrite(bytes);
                    Response.End();
                }
            }
        }
        catch (Exception ex)
        {
            if (!(ex is System.Threading.ThreadAbortException))
            {
                lblMsg.ForeColor = System.Drawing.Color.Red;
                lblMsg.Text = "Error generating PDF report: " + ex.Message;
            }
        }
    }
}
