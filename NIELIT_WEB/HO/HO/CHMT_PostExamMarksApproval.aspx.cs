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

public partial class HO_CHMT_PostExamMarksApproval : BasePage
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

            if (!IsPostBack)
            {
                BindCourseCategories();
                BindCourses();
                BindApplicationTypes();
                BindExamYears();
                BindExamMonths();
                txtApprovalDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            }
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error loading page: " + ex.Message;
        }
    }

    private void BindCourseCategories()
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

                ddlCourseCategory.DataTextField = "Name";
                ddlCourseCategory.DataValueField = "ID";
                ddlCourseCategory.DataSource = dt;
                ddlCourseCategory.DataBind();

                if (ddlCourseCategory.Items.FindByValue("3") != null)
                {
                    ddlCourseCategory.SelectedValue = "3";
                }
            }
        }
    }

    protected void ddlCourseCategory_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindCourses();
    }

    private void BindCourses()
    {
        try
        {
            int categoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = "SELECT ID, Name FROM Course WHERE Course_Category_ID = @CategoryId AND IsActive = 1 ORDER BY Name";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CategoryId", categoryId);
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlCourse.DataTextField = "Name";
                    ddlCourse.DataValueField = "ID";
                    ddlCourse.DataSource = dt;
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

    private void BindExamYears()
    {
        ddlExamYear.Items.Clear();
        ddlExamYear.Items.Add(new ListItem("-- All Years --", "0"));
        int currentYear = DateTime.Now.Year;
        for (int y = currentYear + 1; y >= currentYear - 1; y--)
        {
            ddlExamYear.Items.Add(new ListItem(y.ToString(), y.ToString()));
        }
    }

    private void BindExamMonths()
    {
        ddlExamMonth.Items.Clear();
        ddlExamMonth.Items.Add(new ListItem("-- All Months --", "0"));
        ddlExamMonth.Items.Add(new ListItem("January", "1"));
        ddlExamMonth.Items.Add(new ListItem("July", "7"));
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindGrid();
    }

    private void BindGrid()
    {
        try
        {
            if (ddlCourse.SelectedValue == "0" || string.IsNullOrEmpty(ddlCourse.SelectedValue))
            {
                gvApproval.DataSource = null;
                gvApproval.DataBind();
                divActions.Visible = false;
                lblMsg.Text = "";
                return;
            }

            int courseCategoryId = !string.IsNullOrEmpty(ddlCourseCategory.SelectedValue) ? Convert.ToInt32(ddlCourseCategory.SelectedValue) : 3;
            int courseId = !string.IsNullOrEmpty(ddlCourse.SelectedValue) ? Convert.ToInt32(ddlCourse.SelectedValue) : 0;
            int requestTypeId = !string.IsNullOrEmpty(ddlApplicationType.SelectedValue) ? Convert.ToInt32(ddlApplicationType.SelectedValue) : 0;
            int examYear = !string.IsNullOrEmpty(ddlExamYear.SelectedValue) ? Convert.ToInt32(ddlExamYear.SelectedValue) : 0;
            int examMonth = !string.IsNullOrEmpty(ddlExamMonth.SelectedValue) ? Convert.ToInt32(ddlExamMonth.SelectedValue) : 0;
            int statusFilter = !string.IsNullOrEmpty(ddlStatusFilter.SelectedValue) ? Convert.ToInt32(ddlStatusFilter.SelectedValue) : -1;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"
                    SELECT 
                        editLog.ID AS EditLogID,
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
                        ISNULL(editLog.Old_Theory_Marks_Out_Of_100, ISNULL(cead.Theory_marks_out_of_100_new_pattern, 0)) AS OldTheoryMarks,
                        ISNULL(editLog.New_Theory_Marks_Out_Of_100, 0) AS NewTheoryMarks,
                        ISNULL(cead.practical_marks_out_of_100_new_pattern, 0) AS PracticalMarks,
                        ISNULL(editLog.Old_Marks_Objective, ISNULL(cead.Marks_Objective, 0)) AS OldObj,
                        ISNULL(editLog.New_Marks_Objective, 0) AS NewObj,
                        ISNULL(editLog.Marks_Descriptive, CAST(ROUND(ISNULL(cead.practical_marks_out_of_100_new_pattern, 0) * 0.40, 2) AS DECIMAL(5,2))) AS CurrentDesc,
                        ISNULL(cead.Marks_Grace, 0) AS GraceMarks,
                        ISNULL(editLog.Old_Marks_Total, ISNULL(cead.Marks_Total, 0)) AS OldTotal,
                        ISNULL(editLog.New_Marks_Total, 0) AS NewTotal,
                        ISNULL(rgOld.Code, 'NA') + ' (' + ISNULL(rgOld.Description, 'NA') + ')' AS OldGrade,
                        CASE WHEN editLog.ID IS NULL THEN 'NA' ELSE ISNULL(rgNew.Code, 'NA') + ' (' + ISNULL(rgNew.Description, 'NA') + ')' END AS NewGrade,
                        ISNULL(editLog.Is_Marks_Changed, 0) AS IsMarksChanged,
                        ISNULL(editLog.Remarks, '') AS Remarks,
                        ISNULL(editLog.Higher_Authority_Remarks, '') AS HigherAuthorityRemarks,
                        ISNULL(editLog.Approval_Status_ID, 0) AS ApprovalStatusID,
                        ISNULL(editLog.Created_On, GETDATE()) AS CreatedOn,
                        CASE 
                            WHEN editLog.Approval_Status_ID = 1 THEN 'Awaiting Approval'
                            WHEN editLog.Approval_Status_ID = 2 THEN 'Finalized / Approved'
                            WHEN editLog.Approval_Status_ID = 3 THEN 'Revision Needed'
                            ELSE 'Fresh Application'
                        END AS ApprovalStatusName
                    FROM Course_PostExam_Application_Marks_Edit editLog
                    INNER JOIN Course_Exam_Application_Detail cead ON editLog.Course_Exam_Appl_ID = cead.ID
                    INNER JOIN course_postexam_application cpea ON editLog.PostExam_App_ID = cpea.ID
                     JOIN Course crs ON cpea.Course_Id = crs.ID
                     JOIN Exam e ON cpea.Exam_ID = e.ID
                     JOIN Candidate c ON cpea.Candidate_id = c.ID
                     JOIN Module m ON cead.Module_ID = m.ID
                    LEFT JOIN Result_Grading rgOld ON rgOld.ID = editLog.Old_Result_Grade_ID
                    LEFT JOIN Result_Grading rgNew ON rgNew.ID = editLog.New_Result_Grade_ID
                    WHERE crs.Course_Category_ID = @CourseCategoryId
                      AND cpea.Course_Id = @CourseId
                      AND cpea.Request_Type_ID = @RequestTypeId
                      AND (e.Exam_Year = @ExamYear OR @ExamYear = 0)
                      AND (e.Exam_Month = @ExamMonth OR @ExamMonth = 0)
                      AND (editLog.Approval_Status_ID = @StatusFilter OR @StatusFilter = -1)";

                sql += " ORDER BY editLog.ID DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CourseCategoryId", courseCategoryId);
                    cmd.Parameters.AddWithValue("@CourseId", courseId);
                    cmd.Parameters.AddWithValue("@RequestTypeId", requestTypeId);
                    cmd.Parameters.AddWithValue("@ExamYear", examYear);
                    cmd.Parameters.AddWithValue("@ExamMonth", examMonth);
                    cmd.Parameters.AddWithValue("@StatusFilter", statusFilter);

                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    gvApproval.DataSource = dt;
                    gvApproval.DataBind();

                    bool isActionAllowed = (statusFilter == -1 || statusFilter == 1);
                    divActions.Visible = isActionAllowed && (dt.Rows.Count > 0);
                    lblMsg.Text = "";
                }
            }
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error fetching data: " + ex.Message;
        }
    }

    private bool ValidateApprovalDate(out DateTime approvalDate, out string validationError)
    {
        approvalDate = DateTime.Now;
        validationError = string.Empty;

        if (txtApprovalDate == null || string.IsNullOrEmpty(txtApprovalDate.Text.Trim()))
        {
            validationError = "Please select a valid Approval Date.";
            return false;
        }

        if (!DateTime.TryParse(txtApprovalDate.Text.Trim(), out approvalDate))
        {
            validationError = "Invalid Approval Date format. Please select a valid date.";
            return false;
        }

        if (approvalDate.Date > DateTime.Now.Date)
        {
            validationError = "Approval Date cannot be in the future. Selected date: " + approvalDate.ToString("dd-MMM-yyyy") + ", Current Date: " + DateTime.Now.ToString("dd-MMM-yyyy") + ".";
            return false;
        }

        bool atLeastOneSelected = false;
        foreach (GridViewRow row in gvApproval.Rows)
        {
            if (row.RowType == DataControlRowType.DataRow)
            {
                CheckBox chkSelect = (CheckBox)row.FindControl("chkSelect");
                if (chkSelect != null && chkSelect.Checked)
                {
                    atLeastOneSelected = true;
                    object createdOnObj = gvApproval.DataKeys[row.RowIndex].Values["CreatedOn"];
                    if (createdOnObj != null && createdOnObj != DBNull.Value)
                    {
                        DateTime createdOn = Convert.ToDateTime(createdOnObj);
                        if (approvalDate.Date < createdOn.Date)
                        {
                            string regNo = row.Cells[2].Text.Trim();
                            validationError = "Approval Date (" + approvalDate.ToString("dd-MMM-yyyy") + ") cannot be earlier than Application Creation Date (" + createdOn.ToString("dd-MMM-yyyy") + ") for Registration No. " + regNo + ".";
                            return false;
                        }
                    }
                }
            }
        }

        if (!atLeastOneSelected)
        {
            validationError = "Please select at least one application using the checkbox.";
            return false;
        }

        return true;
    }

    protected void btnApprove_Click(object sender, EventArgs e)
    {
        int approvedCount = 0;
        try
        {
            DateTime approvalDate;
            string valError;
            if (!ValidateApprovalDate(out approvalDate, out valError))
            {
                ShowAlert(valError);
                lblMsg.ForeColor = System.Drawing.Color.Red;
                lblMsg.Text = valError;
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                foreach (GridViewRow row in gvApproval.Rows)
                {
                    if (row.RowType == DataControlRowType.DataRow)
                    {
                        CheckBox chkSelect = (CheckBox)row.FindControl("chkSelect");
                        if (chkSelect != null && chkSelect.Checked)
                        {
                            Int64 editLogId = Convert.ToInt64(gvApproval.DataKeys[row.RowIndex].Values["EditLogID"]);
                            Int64 detailId = Convert.ToInt64(gvApproval.DataKeys[row.RowIndex].Values["DetailID"]);
                            TextBox txtAuthorityRemarks = (TextBox)row.FindControl("txtAuthorityRemarks");
                            string authorityRemarks = txtAuthorityRemarks != null ? txtAuthorityRemarks.Text.Trim() : "";

                            using (SqlTransaction trans = conn.BeginTransaction())
                            {
                                try
                                {
                                    string approvedUserId = loginUserNo.ToString();
                                    string approvedUserName = loginUserNo.ToString();
                                    GetUserInfo(loginUserNo, out approvedUserId, out approvedUserName, conn, trans);

                                    // Check if marks were actually changed for this edit log
                                    bool isMarksChanged = false;
                                    string checkChangedSql = "SELECT ISNULL(Is_Marks_Changed, 0) FROM Course_PostExam_Application_Marks_Edit WHERE ID = @EditLogID";
                                    using (SqlCommand cmdCheckChanged = new SqlCommand(checkChangedSql, conn, trans))
                                    {
                                        cmdCheckChanged.Parameters.AddWithValue("@EditLogID", editLogId);
                                        object objChanged = cmdCheckChanged.ExecuteScalar();
                                        if (objChanged != null && objChanged != DBNull.Value)
                                        {
                                            isMarksChanged = Convert.ToBoolean(objChanged);
                                        }
                                    }

                                    if (isMarksChanged)
                                    {
                                        // 1. Save snapshot of old/current cead record into Course_Exam_Application_Detail_CHMT_Disclosure_Marks_History_Before_Edit BEFORE update!
                                        string historySql = @"
                                            INSERT INTO Course_Exam_Application_Detail_CHMT_Disclosure_Marks_History_Before_Edit (
                                                Course_Exam_Appl_ID, Candidate_ID, Exam_ID, Module_ID,
                                                Theory_marks_out_of_100_new_pattern, practical_marks_out_of_100_new_pattern,
                                                Marks_Objective, Marks_Descriptive, Marks_Grace, Marks_Total, Result_Grade_ID,
                                                PostExam_App_ID, EditLog_ID, Action_Type, Created_On, Created_By,
                                                Created_By_User_ID, Created_By_User_Name
                                            )
                                            SELECT 
                                                cead.ID, cead.Candidate_ID, cead.Exam_ID, cead.Module_ID,
                                                cead.Theory_marks_out_of_100_new_pattern, cead.practical_marks_out_of_100_new_pattern,
                                                cead.Marks_Objective, cead.Marks_Descriptive, cead.Marks_Grace, cead.Marks_Total, cead.Result_Grade_ID,
                                                editLog.PostExam_App_ID, editLog.ID, 'PRE_MARKS_EDIT_APPROVAL', GETDATE(), @ApprovedBy,
                                                @ApprovedByUserId, @ApprovedByUserName
                                            FROM Course_Exam_Application_Detail cead
                                            INNER JOIN Course_PostExam_Application_Marks_Edit editLog ON editLog.Course_Exam_Appl_ID = cead.ID
                                            WHERE editLog.ID = @EditLogID AND ISNULL(editLog.Is_Marks_Changed, 0) = 1";

                                        using (SqlCommand cmdHist = new SqlCommand(historySql, conn, trans))
                                        {
                                            cmdHist.Parameters.AddWithValue("@ApprovedBy", loginUserNo);
                                            cmdHist.Parameters.AddWithValue("@ApprovedByUserId", approvedUserId);
                                            cmdHist.Parameters.AddWithValue("@ApprovedByUserName", approvedUserName);
                                            cmdHist.Parameters.AddWithValue("@EditLogID", editLogId);
                                            cmdHist.ExecuteNonQuery();
                                        }
                                    }

                                    // 2. Update Approval Status in Course_PostExam_Application_Marks_Edit (Status 2 = Approved)
                                    string updateLogSql = @"
                                        UPDATE Course_PostExam_Application_Marks_Edit SET
                                            Approval_Status_ID = 2,
                                            Higher_Authority_Remarks = @AuthorityRemarks,
                                            Approved_By = @ApprovedBy,
                                            Approved_By_User_ID = @ApprovedByUserId,
                                            Approved_By_User_Name = @ApprovedByUserName,
                                            Approved_On = @ApprovedOn,
                                            Finalized_On = GETDATE()
                                        WHERE ID = @EditLogID";

                                    using (SqlCommand cmdLog = new SqlCommand(updateLogSql, conn, trans))
                                    {
                                        cmdLog.Parameters.AddWithValue("@AuthorityRemarks", authorityRemarks);
                                        cmdLog.Parameters.AddWithValue("@ApprovedBy", loginUserNo);
                                        cmdLog.Parameters.AddWithValue("@ApprovedByUserId", approvedUserId);
                                        cmdLog.Parameters.AddWithValue("@ApprovedByUserName", approvedUserName);
                                        cmdLog.Parameters.AddWithValue("@ApprovedOn", approvalDate);
                                        cmdLog.Parameters.AddWithValue("@EditLogID", editLogId);
                                        cmdLog.ExecuteNonQuery();
                                    }

                                    if (isMarksChanged)
                                    {
                                        // 3. Update main table Course_Exam_Application_Detail with new marks and new grade!
                                        string updateMainSql = @"
                                            UPDATE cead SET
                                                cead.Theory_marks_out_of_100_new_pattern = editLog.New_Theory_Marks_Out_Of_100,
                                                cead.Marks_Objective = editLog.New_Marks_Objective,
                                                cead.Marks_Descriptive = editLog.Marks_Descriptive,
                                                cead.Marks_Total = editLog.New_Marks_Total,
                                                cead.Result_Grade_ID = editLog.New_Result_Grade_ID
                                            FROM Course_Exam_Application_Detail cead
                                            INNER JOIN Course_PostExam_Application_Marks_Edit editLog ON editLog.Course_Exam_Appl_ID = cead.ID
                                            WHERE editLog.ID = @EditLogID AND ISNULL(editLog.Is_Marks_Changed, 0) = 1";

                                        using (SqlCommand cmdMain = new SqlCommand(updateMainSql, conn, trans))
                                        {
                                            cmdMain.Parameters.AddWithValue("@EditLogID", editLogId);
                                            cmdMain.ExecuteNonQuery();
                                        }

                                        // 4a. Save backup of current CHMT_OLevel_FinalResult row BEFORE updating it
                                        string finalResultHistorySql = @"
                                            INSERT INTO CHMT_OLevel_FinalResult_Disclosure_History_Before_Edit (
                                                PostExam_App_ID, EditLog_ID, Action_Type, Snapshot_On,
                                                Snapshot_By, Snapshot_By_User_ID, Snapshot_By_User_Name,
                                                exam_paper_id, exam_id, level_code, registration_no, course_id,
                                                roll_no, module_code, exam_date, module_type, absent_flag,
                                                project_title, Course_Project_Application_Detail_id,
                                                marks_objective, marks_descriptive, grace_marks, total_marks,
                                                grade_code, result, remark, institute_id, exam_centre_id,
                                                exam_venue_id, umc_identity, umc_flag, umc_decision,
                                                remarks_cancel, user_id_cancel, entry_date_cancel,
                                                user_id_result_compile, date_result_compile,
                                                practical_marks_out_of_100, theory_marks_out_of_100
                                            )
                                            SELECT
                                                editLog.PostExam_App_ID, editLog.ID, 'PRE_MARKS_EDIT_APPROVAL', GETDATE(),
                                                @ApprovedBy, @ApprovedByUserId, @ApprovedByUserName,
                                                fr.exam_paper_id, fr.exam_id, fr.level_code, fr.registration_no, fr.course_id,
                                                fr.roll_no, fr.module_code, fr.exam_date, fr.module_type, fr.absent_flag,
                                                fr.project_title, fr.Course_Project_Application_Detail_id,
                                                fr.marks_objective, fr.marks_descriptive, fr.grace_marks, fr.total_marks,
                                                fr.grade_code, fr.result, fr.remark, fr.institute_id, fr.exam_centre_id,
                                                fr.exam_venue_id, fr.umc_identity, fr.umc_flag, fr.umc_decision,
                                                fr.remarks_cancel, fr.user_id_cancel, fr.entry_date_cancel,
                                                fr.user_id_result_compile, fr.date_result_compile,
                                                fr.practical_marks_out_of_100, fr.theory_marks_out_of_100
                                            FROM CHMT_OLevel_FinalResult fr
                                            INNER JOIN Course_PostExam_Application_Marks_Edit editLog ON editLog.ID = @EditLogID
                                            INNER JOIN course_postexam_application cpea ON editLog.PostExam_App_ID = cpea.ID
                                            INNER JOIN Module m ON editLog.Module_ID = m.ID
                                            WHERE CAST(fr.registration_no AS varchar(20)) = CAST(cpea.Registration_Number AS varchar(20))
                                              AND fr.exam_id = editLog.Exam_ID
                                              AND CAST(fr.module_code AS varchar(20)) = CAST(m.Code AS varchar(20))
                                              AND ISNULL(editLog.Is_Marks_Changed, 0) = 1";

                                        using (SqlCommand cmdFinalHist = new SqlCommand(finalResultHistorySql, conn, trans))
                                        {
                                            cmdFinalHist.Parameters.AddWithValue("@ApprovedBy", loginUserNo);
                                            cmdFinalHist.Parameters.AddWithValue("@ApprovedByUserId", approvedUserId);
                                            cmdFinalHist.Parameters.AddWithValue("@ApprovedByUserName", approvedUserName);
                                            cmdFinalHist.Parameters.AddWithValue("@EditLogID", editLogId);
                                            cmdFinalHist.ExecuteNonQuery();
                                        }

                                        // 4b. Update the final results table CHMT_OLevel_FinalResult directly from Course_PostExam_Application_Marks_Edit
                                        string updateFinalResultSql = @"
                                        UPDATE fr SET
                                            fr.marks_objective = editLog.New_Marks_Objective,
                                            fr.marks_descriptive = editLog.Marks_Descriptive,
                                            fr.grace_marks = editLog.Marks_Grace,
                                            fr.total_marks = editLog.New_Marks_Total,
                                            fr.theory_marks_out_of_100 = editLog.New_Theory_Marks_Out_Of_100,
                                            fr.practical_marks_out_of_100 = editLog.Practical_Marks_Out_Of_100,
                                            fr.grade_code = rg.Code,
                                            fr.result = CASE WHEN rg.Code = 'F' THEN 'Fail' ELSE 'Pass' END
                                        FROM CHMT_OLevel_FinalResult fr
                                        INNER JOIN Course_PostExam_Application_Marks_Edit editLog ON editLog.ID = @EditLogID
                                        INNER JOIN course_postexam_application cpea ON editLog.PostExam_App_ID = cpea.ID
                                        INNER JOIN Module m ON editLog.Module_ID = m.ID
                                        LEFT JOIN Result_Grading rg ON rg.ID = editLog.New_Result_Grade_ID
                                        WHERE fr.registration_no = editLog.Registration_Number
                                          AND fr.exam_id = editLog.Exam_ID
                                          AND fr.module_code = m.Code
                                          AND ISNULL(editLog.Is_Marks_Changed, 0) = 1";

                                        using (SqlCommand cmdFinal = new SqlCommand(updateFinalResultSql, conn, trans))
                                        {
                                            cmdFinal.Parameters.AddWithValue("@EditLogID", editLogId);
                                            cmdFinal.ExecuteNonQuery();
                                        }
                                    }

                                    trans.Commit();
                                    approvedCount++;
                                }
                                catch
                                {
                                    trans.Rollback();
                                    throw;
                                }
                            }
                        }
                    }
                }
            }

            if (approvedCount > 0)
            {
                ShowAlert("Successfully approved " + approvedCount + " application(s). Main exam results table updated.");
                BindGrid();
            }
            else
            {
                ShowAlert("Please select at least one application to approve.");
            }
        }
        catch (Exception ex)
        {
            ShowAlert("Error approving applications: " + ex.Message);
        }
    }

    protected void btnReject_Click(object sender, EventArgs e)
    {
        int rejectedCount = 0;
        try
        {
            DateTime approvalDate;
            string valError;
            if (!ValidateApprovalDate(out approvalDate, out valError))
            {
                ShowAlert(valError);
                lblMsg.ForeColor = System.Drawing.Color.Red;
                lblMsg.Text = valError;
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                foreach (GridViewRow row in gvApproval.Rows)
                {
                    if (row.RowType == DataControlRowType.DataRow)
                    {
                        CheckBox chkSelect = (CheckBox)row.FindControl("chkSelect");
                        if (chkSelect != null && chkSelect.Checked)
                        {
                            Int64 editLogId = Convert.ToInt64(gvApproval.DataKeys[row.RowIndex].Values["EditLogID"]);
                            TextBox txtAuthorityRemarks = (TextBox)row.FindControl("txtAuthorityRemarks");
                            string authorityRemarks = txtAuthorityRemarks != null ? txtAuthorityRemarks.Text.Trim() : "";

                            string approvedUserId = loginUserNo.ToString();
                            string approvedUserName = loginUserNo.ToString();
                            GetUserInfo(loginUserNo, out approvedUserId, out approvedUserName, conn);

                            string updateLogSql = @"
                                UPDATE Course_PostExam_Application_Marks_Edit SET
                                    Approval_Status_ID = 3,
                                    Higher_Authority_Remarks = @AuthorityRemarks,
                                    Approved_By = @ApprovedBy,
                                    Approved_By_User_ID = @ApprovedByUserId,
                                    Approved_By_User_Name = @ApprovedByUserName,
                                    Approved_On = @ApprovedOn,
                                    Finalized_On = GETDATE()
                                WHERE ID = @EditLogID";

                            using (SqlCommand cmdLog = new SqlCommand(updateLogSql, conn))
                            {
                                cmdLog.Parameters.AddWithValue("@AuthorityRemarks", authorityRemarks);
                                cmdLog.Parameters.AddWithValue("@ApprovedBy", loginUserNo);
                                cmdLog.Parameters.AddWithValue("@ApprovedByUserId", approvedUserId);
                                cmdLog.Parameters.AddWithValue("@ApprovedByUserName", approvedUserName);
                                cmdLog.Parameters.AddWithValue("@ApprovedOn", approvalDate);
                                cmdLog.Parameters.AddWithValue("@EditLogID", editLogId);
                                cmdLog.ExecuteNonQuery();
                            }
                            rejectedCount++;
                        }
                    }
                }
            }

            if (rejectedCount > 0)
            {
                ShowAlert("Successfully sent back " + rejectedCount + " application(s) for revision.");
                BindGrid();
            }
            else
            {
                ShowAlert("Please select at least one application to send back.");
            }
        }
        catch (Exception ex)
        {
            ShowAlert("Error sending back applications: " + ex.Message);
        }
    }

    protected void btnPrintPdf_Click(object sender, EventArgs e)
    {
        try
        {
            int courseCategoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourse.SelectedValue);
            int requestTypeId = Convert.ToInt32(ddlApplicationType.SelectedValue);
            int examYear = Convert.ToInt32(ddlExamYear.SelectedValue);
            int examMonth = Convert.ToInt32(ddlExamMonth.SelectedValue);
            int statusFilter = Convert.ToInt32(ddlStatusFilter.SelectedValue);

            if (courseId <= 0)
            {
                ShowAlert("Please select a valid Course Name before generating the PDF report.");
                return;
            }

            DataTable dtReport = new DataTable();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"
                    SELECT 
                        editLog.ID AS EditLogID,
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
                        ISNULL(editLog.Remarks, '') AS Remarks,
                        editLog.Approved_On AS ApprovedOn
                    FROM Course_PostExam_Application_Marks_Edit editLog
                    INNER JOIN Course_Exam_Application_Detail cead ON editLog.Course_Exam_Appl_ID = cead.ID
                    INNER JOIN course_postexam_application cpea ON editLog.PostExam_App_ID = cpea.ID
                     JOIN Course crs ON cpea.Course_Id = crs.ID
                     JOIN Exam e ON cpea.Exam_ID = e.ID
                     JOIN Candidate c ON cpea.Candidate_id = c.ID
                     JOIN Module m ON cead.Module_ID = m.ID
                    LEFT JOIN Result_Grading rgOld ON rgOld.ID = editLog.Old_Result_Grade_ID
                    LEFT JOIN Result_Grading rgNew ON rgNew.ID = editLog.New_Result_Grade_ID
                    WHERE crs.Course_Category_ID = @CourseCategoryId
                      AND cpea.Course_Id = @CourseId
                      AND cpea.Request_Type_ID = @RequestTypeId
                      AND (e.Exam_Year = @ExamYear OR @ExamYear = 0)
                      AND (e.Exam_Month = @ExamMonth OR @ExamMonth = 0)
                      AND (editLog.Approval_Status_ID = @StatusFilter OR @StatusFilter = -1)
                    ORDER BY editLog.ID DESC";

                using (SqlCommand cmdData = new SqlCommand(sql, conn))
                {
                    cmdData.Parameters.AddWithValue("@CourseCategoryId", courseCategoryId);
                    cmdData.Parameters.AddWithValue("@CourseId", courseId);
                    cmdData.Parameters.AddWithValue("@RequestTypeId", requestTypeId);
                    cmdData.Parameters.AddWithValue("@ExamYear", examYear);
                    cmdData.Parameters.AddWithValue("@ExamMonth", examMonth);
                    cmdData.Parameters.AddWithValue("@StatusFilter", statusFilter);

                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmdData);
                    da.Fill(dtReport);
                }
            }

            if (dtReport.Rows.Count == 0)
            {
                ShowAlert("No application records found matching the selected filters to generate PDF report.");
                return;
            }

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

                Font titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, BaseColor.BLACK);
                Font subTitleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, BaseColor.DARK_GRAY);
                Font headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.WHITE);
                Font cellFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);
                Font metaFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, BaseColor.BLACK);

                Paragraph pHeader = new Paragraph("National Institute of Electronics and Information Technology (NIELIT)", titleFont);
                pHeader.Alignment = Element.ALIGN_CENTER;
                doc.Add(pHeader);

                Paragraph pSubHeader = new Paragraph("Post-Exam Re-Totaling & Disclosure Marks Approval Final Report", subTitleFont);
                pSubHeader.Alignment = Element.ALIGN_CENTER;
                pSubHeader.SpacingAfter = 10f;
                doc.Add(pSubHeader);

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

                PdfPTable table = new PdfPTable(19);
                table.WidthPercentage = 100;
                table.SetWidths(new float[] { 3f, 7f, 7f, 9f, 9f, 5f, 5f, 5f, 5f, 5f, 5f, 4f, 5f, 5f, 4f, 4f, 5f, 6f, 7f });

                string[] headers = {
                    "S.No.", "App No.", "Reg. No.", "Candidate Name", "Module Name",
                    "Old Theory (100)", "New Theory (100)", "Practical (100)", "Old Theory (60%)", "New Theory (60%)",
                    "Practical (40%)", "Grace", "Old Total", "New Total", "Old Grade", "New Grade", "Changed Status", "Status", "Approval Date"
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
                    string approvedOnText = (row["ApprovedOn"] != DBNull.Value && row["ApprovedOn"] != null)
                        ? Convert.ToDateTime(row["ApprovedOn"]).ToString("dd-MMM-yyyy")
                        : "--";
                    table.AddCell(new PdfPCell(new Phrase(approvedOnText, cellFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 3 });
                    sno++;
                }

                doc.Add(table);


                doc.Close();

                byte[] bytes = ms.ToArray();
                Response.Clear();
                Response.Buffer = true;
                Response.ContentType = "application/pdf";
                Response.AddHeader("content-disposition", "attachment;filename=CHMT_PostExamMarks_ApprovalReport_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".pdf");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.BinaryWrite(bytes);
                Response.End();
            }
        }
        catch (Exception ex)
        {
            if (!(ex is System.Threading.ThreadAbortException))
            {
                ShowAlert("Error generating PDF report: " + ex.Message);
            }
        }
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
}
