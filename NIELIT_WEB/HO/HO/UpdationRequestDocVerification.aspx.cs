using DocumentFormat.OpenXml.Spreadsheet;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Org.BouncyCastle.Asn1.Ocsp;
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


public partial class HO_UpdationRequestDocVerification : BasePage
{
    String strMessage = "";
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 currentRoleId = 0;
    Int32 loginUserNo = 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        Response.CacheControl = "no-cache";
        Response.AddHeader("Progra", "no-cache");
        Response.Expires = -1500;

        try
        {
            //if (IsSessionAlive() == false)
            //    Response.Redirect("../Index.aspx");
            loginUserNo = Convert.ToInt32(Session["UserID"]);
            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            //if (!UserManager.HasRight(currentRoleId, enmRight.View))
            //{
            //    Response.Write("Sorry! You don't have rights  to view this page");
            //    Response.End();
            //}

            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);
            btnMode.Visible = false;
            if (!Page.IsPostBack)
            {
                BindGridView();
                //BindCourse();
                //if (Session["CourseID"] != null)
                //{
                //    ddlCourse.SelectedValue = Session["CourseID"].ToString();
                //}

                //if (Session["Annexure"] != null)
                //{
                //    ddlAnnexure.SelectedValue = Session["Annexure"].ToString();
                //}
                BreadCrumb2.AddNewBreadCrumbItem(new BreadCrumbItem("Document Verification for Candidate Updation Request", "HO/UpdationRequestDocVerification.aspx", ""));

                if (!string.IsNullOrEmpty(Request.QueryString["Key"]))
                {
                    LoadVerificationDetails();
                    LoadVerifiedDetails();
                    SetFinalSubmitVisibility();
                    SetsentApprovalVisibility();
                    SetDownloadDocumentsVisibility();
                    SetHoldMailVisibility();


                }
                else if (Request.QueryString["Back"] == "1")
                {
                    BindGridView();
                }
                else
                {
                    lblHeading.Text = "Document Verification for Candidate Updation Request";
                }
                if (!string.IsNullOrWhiteSpace(Request.QueryString["msg"]))
                    ShowAlert(Request.QueryString["msg"].ToString());

                if (Session["FlashMessage"] != null)
                {
                    ShowAlert(Session["FlashMessage"].ToString());
                    Session.Remove("FlashMessage"); // clear after showing
                }
            }

            BreadCrumb2.Render();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }

    }


    protected void BindGridView()
    {
        try
        {
            string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            string searchString = ucSearchBar.SearchText.Trim().ToUpper();
            string sortOrder = ViewState["SortOrder"] != null ? ViewState["SortOrder"].ToString() : "ASC";
            string sortField = ViewState["SortField"] != null ? ViewState["SortField"].ToString() : "requestNo";

            // default sorting safeguard
            if (string.IsNullOrEmpty(sortField)) sortField = "requestNo";
            if (string.IsNullOrEmpty(sortOrder)) sortOrder = "ASC";

            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("UpdationRequestDocument_display", con)) // Using stored procedure
            {
                cmd.CommandType = CommandType.StoredProcedure;
                //cmd.Parameters.AddWithValue("@CourseID", courseID);
                //cmd.Parameters.AddWithValue("@Annx_nmber", AnnexureNumber);
                cmd.Parameters.AddWithValue("@EntityID", Convert.ToInt64(Session["EntityID"]));

                con.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            // Apply sorting in memory
            string sortExpression = sortField + " " + sortOrder;
            dt.DefaultView.Sort = sortExpression;
            dt = dt.DefaultView.ToTable();

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var dv = dt.DefaultView;

                string searchValue = searchString.Trim().Replace("'", "''");

                dv.RowFilter =
                    "Convert(AnnxNumb, 'System.String') LIKE '%" + searchValue + "%' " +
                    "OR Status LIKE '%" + searchValue + "%'";

                dt = dv.ToTable();
            }

            // Add Serial Number Column if missing
            if (!dt.Columns.Contains("SNo"))
            {
                dt.Columns.Add("SNo", typeof(int));
            }

            int pageSize = PagingBar1.CurrentPageSize;
            int pageIndex = PagingBar1.CurrentPageIndex;

            DataTable dtPaged;

            if (pageSize == 0) // "All" selected
            {
                dtPaged = dt.Copy(); // take all rows
                for (int i = 0; i < dtPaged.Rows.Count; i++)
                {
                    dtPaged.Rows[i]["SNo"] = i + 1;
                }
            }
            else
            {
                int startRow = pageIndex * pageSize;
                int endRow = startRow + pageSize;

                dtPaged = dt.Clone();
                for (int i = startRow; i < endRow && i < dt.Rows.Count; i++)
                {
                    DataRow newRow = dtPaged.NewRow();
                    newRow.ItemArray = dt.Rows[i].ItemArray;
                    newRow["SNo"] = i + 1;
                    dtPaged.Rows.Add(newRow);
                }
            }

            PagingBar1.Bind(dt, ref gvMain);
            gvMain.DataSource = dtPaged;
            gvMain.DataBind();

            uPnlGrid.Update();
            uPnlNavigation.Update();
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    protected void SearchBar_ApplySearch(object sender, EventArgs e)
    {
        try
        {
            PagingBar1.CurrentPageIndex = 0;
            gvMain.PageIndex = PagingBar1.CurrentPageIndex;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void SearchBar_Reset(object sender, EventArgs e)
    {
        try
        {
            PagingBar1.CurrentPageIndex = 0;
            gvMain.PageIndex = PagingBar1.CurrentPageIndex;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    private void LoadVerificationDetails()
    {
        try
        {
            btnMode.ViewMode = ToggleView.Mode.List;
            mltvTab.ActiveViewIndex = 1;
            ucSearchBar.Visible = false;
            btnFinalSubmit.Text = "Final Submit";
            lblHeading.Text = "Document Verification for Candidate Updation Request";
            DataTable dt = new DataTable();
            string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("GetUpdateRequestVerificationDetails", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@RequestNo", Convert.ToInt32(Request.QueryString["Key"]));
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }

            if (dt.Rows.Count > 0)
            {
                lblregnNumber.Text = dt.Rows[0]["regnNo"].ToString();
                lblRequestNo.Text = dt.Rows[0]["requestNo"].ToString();
                lblAnnexureNumber.Text = dt.Rows[0]["annx_number"].ToString();
                lblCourseLevel.Text = dt.Rows[0]["courseName"].ToString();
                ViewState["CandidateID"] = dt.Rows[0]["candID"];
                if (Convert.ToInt32(dt.Rows[0]["requestStatusID"]) == (int)enmCandidateUpdateRequestStatus.KeptinAbeyance)
                {
                    ShowAlert("This record has been kept on hold.");
                    lblErrorMsg.Visible = true;
                    lblErrorMsg.Text = "This record has been kept on hold.";
                }
                gvDocuments.DataSource = dt;
                gvDocuments.DataBind();
            }
            BreadCrumb2.AddNewBreadCrumbItem(new BreadCrumbItem("Request Number - " + lblRequestNo.Text, "#", ""));
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    private void LoadVerifiedDetails()
    {
        try
        {
            DataTable dt = new DataTable();
            string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("GetverifiedRecordForUpdatioRequest", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@RequestNo", Convert.ToInt32(Request.QueryString["Key"]));
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
            gvVerifiedDocuments.DataSource = dt;
            gvVerifiedDocuments.DataBind();

        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void gvDocuments_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        try
        {
            Int32 App_Status_Verified = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationVerified);
            Int32 App_Status_Rejected = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationRejected);
            Int32 App_Status_keptinHold = Convert.ToInt32(enmCandidateUpdateRequestStatus.KeptinAbeyance);
            if (e.CommandName == "Verify")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                long entityID = Convert.ToInt64(Session["EntityID"]);

                string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(@"
                                                         UPDATE candUpdateRequest
                                                         SET docsVerified = 1,
                                                             docsVerifiedOn = GETDATE(),
                                                             docsVerifiedBy = @EntityID,
                                                             holdDate = null,
                                                             requestStatusID = @StatusID,
                                                             UploadbyHO = 0,
                                                         remarks = @Remarks
                                                         WHERE ID = @ID", con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = id;
                    cmd.Parameters.Add("@EntityID", SqlDbType.BigInt).Value = entityID;
                    cmd.Parameters.Add("@StatusID", SqlDbType.Int).Value = App_Status_Verified;
                    cmd.Parameters.Add("@Remarks", SqlDbType.VarChar, 100).Value = "Document Accepted";
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
                LoadVerifiedDetails();
                LoadVerificationDetails();
                
            }

            if (e.CommandName == "Reject")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                long entityID = Convert.ToInt64(Session["EntityID"]);

                GridViewRow row = ((Button)e.CommandSource).NamingContainer as GridViewRow;
                TextBox txtRemark = (TextBox)row.FindControl("txtRemark");

                string remark = txtRemark.Text.Trim();

                if (string.IsNullOrWhiteSpace(remark))
                {
                    ScriptManager.RegisterStartupScript(this, GetType(), "msg",
                        "alert('Please enter rejection remark.');", true);
                    return;
                }

                string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(@"
                                                         UPDATE candUpdateRequest
                                                         SET docsVerified = 0,
                                                             docsVerifiedOn = NULL,
                                                             docsVerifiedBy = NULL,
                                                             requestStatusID = @StatusID,
                                                             remarks = @Remarks
                                                         WHERE ID = @ID", con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = id;
                    cmd.Parameters.Add("@Remarks", SqlDbType.VarChar, 100).Value = remark;
                    cmd.Parameters.Add("@StatusID", SqlDbType.Int).Value = App_Status_Rejected;

                    con.Open();
                    cmd.ExecuteNonQuery();
                    long RegistrtionNumber = Convert.ToInt64(lblregnNumber.Text);
                    long requestNumber = Convert.ToInt64(lblRequestNo.Text);
                    SendRegistrationUpdationRejectionMail(RegistrtionNumber, requestNumber);
                }

                LoadVerifiedDetails();
                LoadVerificationDetails();
            }

            if (e.CommandName == "Hold")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                long entityID = Convert.ToInt64(Session["EntityID"]);

                // Check whether this particular field was re-uploaded by HO
                string connStr1 = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connStr1))
                using (SqlCommand checkCmd = new SqlCommand(@"
                                                              SELECT COUNT(1)
                                                             FROM candUpdateRequest
                                                             WHERE ID = @ID
                                                               AND ISNULL(UploadbyHO, 0) = 1
                                                               AND ISNULL(reUploadDocument, 0) = 3", con))
                {
                    checkCmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = id;

                    con.Open();

                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (count > 0)
                    {                       
                        ScriptManager.RegisterStartupScript(this, GetType(), "msg",
                            "alert('This document has been re-uploaded by HO and cannot be put on hold again.');",
                            true);
                        return;
                    }
                }

                GridViewRow row = ((Button)e.CommandSource).NamingContainer as GridViewRow;
                TextBox txtRemark = (TextBox)row.FindControl("txtRemark");

                string remark = txtRemark.Text.Trim();

                if (string.IsNullOrWhiteSpace(remark))
                {
                    ScriptManager.RegisterStartupScript(this, GetType(), "msg",
                        "alert('Please enter hold remark.');", true);
                    return;
                }

                string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(@"
                                                         UPDATE candUpdateRequest
                                                         SET docsVerified = NULL,
                                                             docsVerifiedOn = NULL,
                                                             docsVerifiedBy = NULL,
                                                              holdDate = getdate(),
                                                              reUploadDocument = CASE
                                WHEN ISNULL(reUploadDocument, 0) = 1 THEN 2
                                ELSE 0
                            END,
                                                                UploadbyHO = 0,
                                                             requestStatusID = @StatusID,
                                                             remarks = @Remarks
                                                         WHERE ID = @ID", con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = id;
                    cmd.Parameters.Add("@Remarks", SqlDbType.VarChar, 100).Value = remark;
                    cmd.Parameters.Add("@StatusID", SqlDbType.Int).Value = App_Status_keptinHold;

                    con.Open();
                    cmd.ExecuteNonQuery();
                    //long RegistrtionNumber = Convert.ToInt64(lblregnNumber.Text);
                    //long requestNumber = Convert.ToInt64(lblRequestNo.Text);
                    //SendRegistrationUpdationHoldMail(RegistrtionNumber, requestNumber);
                }

                LoadVerifiedDetails();
                LoadVerificationDetails();
            }
            SetsentApprovalVisibility();
            SetFinalSubmitVisibility();
            SetHoldMailVisibility();


        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    #region[PageSorting]
    protected void gvMain_Sorting(object sender, GridViewSortEventArgs e)
    {
        try
        {
            ViewState["SortField"] = e.SortExpression;

            // Default to ASC if SortOrder is null
            if (ViewState["SortOrder"] == null || ViewState["SortOrder"].ToString() == "DESC")
                ViewState["SortOrder"] = "ASC";
            else
                ViewState["SortOrder"] = "DESC";

            BindGridView();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    #endregion

    #region[PageIndexChange]
    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            gvMain.PageIndex = PagingBar1.CurrentPageIndex;
            BindGridView();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    #endregion

    protected void ToggleViewMode_Changed(object sender, EventArgs e)
    {
        if (btnMode.ViewMode == ToggleView.Mode.New)
        {
            //if (!UserManager.HasRight(currentRoleId, enmRight.New))
            //{

            //    ShowAlert("Sorry! You don't have rights to add new record.", true);
            //    return;
            //}
            BreadCrumb2.Render();
            btnMode.ViewMode = ToggleView.Mode.List;
            mltvTab.ActiveViewIndex = 1;
            //Change the heading text as required
            lblHeading.Text = "Document Verification Form";

            BreadCrumb2.AddNewBreadCrumbItem(new BreadCrumbItem("Document Verification", "#", ""));
        }
        else
        {
            Response.Redirect("UpdationRequestDocVerification.aspx", true);
        }
    }

    protected void gvMain_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        try
        {
            //if (e.Row.RowType == DataControlRowType.DataRow)
            //{
            //    // Set serial number considering paging
            //    e.Row.Cells[0].Text = ((e.Row.RowIndex + 1) +
            //        (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex)).ToString();

            //    // Action image binding
            //    Image imgAction = (Image)e.Row.FindControl("imgAction");
            //    if (imgAction != null)
            //        imgAction.ID = "imgAction_" + gvMain.DataKeys[e.Row.RowIndex].Values[0].ToString();

            //    // Checkbox binding
            //    CheckBox chk = (CheckBox)e.Row.FindControl("chk");
            //    if (chk != null)
            //        chk.ID = "chk_" + gvMain.DataKeys[e.Row.RowIndex].Values[0].ToString();

            //    object effToObj = DataBinder.Eval(e.Row.DataItem, "EndDate");
            //    if (effToObj != null && effToObj != DBNull.Value)
            //    {
            //        DateTime effectiveTo;
            //        if (DateTime.TryParse(effToObj.ToString(), out effectiveTo))
            //        {


            //            if (effectiveTo.Date < DateTime.Now.Date)
            //            {
            //                // Mark expired rows red
            //                //e.Row.ForeColor = System.Drawing.Color.Red;
            //                int effToColumnIndex = 4; // replace with actual index
            //                e.Row.Cells[effToColumnIndex].ForeColor = System.Drawing.Color.Gray;

            //                // Disable Edit button/link (if it exists)
            //                LinkButton lnkEdit = e.Row.FindControl("lnkEdit") as LinkButton;
            //                if (lnkEdit != null)
            //                {
            //                    lnkEdit.Enabled = true;
            //                    lnkEdit.ForeColor = System.Drawing.Color.Gray;
            //                    lnkEdit.OnClientClick = "alert('This record has expired and cannot be Updated.'); return false;";
            //                }

            //                //Optional: disable selection click if using row command
            //                e.Row.Attributes["onclick"] = "alert('This record has expired and cannot be Updated.'); return false;";
            //            }

            //        }


            //    }

            //}
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }


    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("UpdationRequestDocVerification.aspx?Back=1");
    }

    protected void btnFinalSubmit_Click(object sender, EventArgs e)
    {
        try
        {
            Int64 requestNo = Convert.ToInt32(Request.QueryString["Key"]);

            // Check E-file Number
            if (string.IsNullOrWhiteSpace(txtEfileNumber.Text))
            {
                ShowAlert("Please enter E-file Number.", true);
                txtEfileNumber.Focus();
                return;
            }

            // Validate E-file Number
            string efileNumber = txtEfileNumber.Text.Trim();

            // E-file Number: only letters, numbers, / and -
            if (!System.Text.RegularExpressions.Regex.IsMatch(efileNumber, @"^[A-Za-z0-9/-]+$"))
            { 
                ShowAlert("Please enter a valid E-file Number.", true);
                txtEfileNumber.Focus();
                return;
            }

            // Check Approval Date
            if (string.IsNullOrWhiteSpace(txtApprovalDate.Text))
            {
                ShowAlert("Please enter Approval Date.", true);
                txtApprovalDate.Focus();
                return;
            }

            // Validate Approval Date
            DateTime approvalDate; 
            if (!DateTime.TryParse(txtApprovalDate.Text.Trim(), out approvalDate))
            { 
                ShowAlert("Please enter a valid Approval Date.", true);
                txtApprovalDate.Focus();
                return; 
            }

            int result = 0;

            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand("updationRequestProcess", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@RequestNo", Convert.ToInt64(Request.QueryString["Key"]));
                cmd.Parameters.AddWithValue("@candidateID", Convert.ToInt64(ViewState["CandidateID"]));

                con.Open();

                result = Convert.ToInt32(cmd.ExecuteScalar());
            }

            if (result == 1)
            {
                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "Rejected",
                    "alert('Entire request has been rejected.');window.location='UpdationRequestDocVerification.aspx';",
                    true);

                return;
            }

            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE candUpdateRequest
                    SET 
                        Efile_Number = @Efile_Number,
                        approvalDate = @approvalDate
                    WHERE requestNo = @RequestNo
                                    ", con))
                    {
                        cmd.Parameters.AddWithValue("@Efile_Number", txtEfileNumber.Text.Trim());
                        cmd.Parameters.AddWithValue("@approvalDate", approvalDate);
                        cmd.Parameters.AddWithValue("@RequestNo", requestNo);
                    
                        con.Open();
                        cmd.ExecuteNonQuery();
                    }

            ScriptManager.RegisterStartupScript(
                this,
                this.GetType(),
                "Success",
                "alert('Candidate details updated successfully.');window.location='UpdationRequestDocVerification.aspx';",
                true);

            LoadVerifiedDetails();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    private void SetsentApprovalVisibility()
    {
        string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

        using (SqlConnection con = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(@"
        SELECT 
            COUNT(*) AS TotalRecords,
            SUM(CASE 
                    WHEN ISNULL(docsVerified, 0) = 1 
                         AND requestStatusID = @VerifiedStatus
                    THEN 1 
                    ELSE 0 
                END) AS VerifiedRecords,
            SUM(CASE 
                    WHEN ISNULL(sentForApproval, 0) = 1 
                    THEN 1 
                    ELSE 0 
                END) AS SentRecords
        FROM candUpdateRequest
        WHERE RequestNo = @RequestNo
          AND requestFinalised = 1
          AND ISNULL(whetherDiscarded, 0) = 0", con))
        {
            cmd.Parameters.Add("@RequestNo", SqlDbType.BigInt).Value =
                Convert.ToInt64(Request.QueryString["Key"]);

            cmd.Parameters.Add("@VerifiedStatus", SqlDbType.Int).Value =
                Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationVerified);

            con.Open();

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    int totalRecords = Convert.ToInt32(reader["TotalRecords"]);
                    int verifiedRecords = reader["VerifiedRecords"] == DBNull.Value
                        ? 0
                        : Convert.ToInt32(reader["VerifiedRecords"]);

                    int sentRecords = reader["SentRecords"] == DBNull.Value
                        ? 0
                        : Convert.ToInt32(reader["SentRecords"]);

                    if (totalRecords > 0 &&
                        totalRecords == verifiedRecords &&
                        sentRecords == 0)
                    {
                        btnSentApproval.Visible = true;
                    }
                    else
                    {
                        btnSentApproval.Visible = false;
                    }
                }
                else
                {
                    btnSentApproval.Visible = false;
                }
            }
        }
    }

    private void SetFinalSubmitVisibility()
    {
        string connStr = ConfigurationManager
            .ConnectionStrings["EConnectContext"]
            .ConnectionString;

        using (SqlConnection con = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(@"
        SELECT  
            COUNT(*) AS TotalRecords, 
            SUM(CASE 
                    WHEN ISNULL(sentForApproval, 0) = 1 
                    THEN 1 
                    ELSE 0 
                END) AS SentRecords 
        FROM candUpdateRequest 
        WHERE RequestNo = @RequestNo
          AND requestFinalised = 1
          AND ISNULL(whetherDiscarded, 0) = 0;", con))
        {
            cmd.Parameters.AddWithValue(
                "@RequestNo",
                Convert.ToInt64(Request.QueryString["Key"])
            );

            con.Open();

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    int totalRecords = Convert.ToInt32(reader["TotalRecords"]);
                    int sentRecords = Convert.ToInt32(reader["SentRecords"]);

                    bool allSentForApproval =
                        totalRecords > 0 &&
                        totalRecords == sentRecords;
                    btnFinalSubmit.Visible = allSentForApproval;                   
                    pnlApprovalDetails.Visible = allSentForApproval;
                }
            }
        }
    }

    private void SendRegistrationUpdationRejectionMail(long candidateID, long requestNumber)
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                bool allowSendingEmail = false;

                //var evnt = context.NotificationEvent.Find(
                   // Convert.ToInt32(enmNotificationEvents.AftersubmittingtheRegistrationUpdationCorrectionform));

                //if (evnt != null && evnt.SendEmail)
                    allowSendingEmail = true;

                if (!allowSendingEmail)
                    return;

                var candidate = (from c in context.Candidates
                                 join cd in context.CandidateContactDetails
                                    on c.ID equals cd.CandidateID
                                 join r in context.candidateUpdateRequest
                                    on c.ID equals r.candID
                                    join u in context.UpdateRegnMasters
                                    on r.updateFieldID equals u.ID
                                 where c.ID == candidateID
                                       && r.requestNo == requestNumber && r.requestFinalised == true
                                 select new
                                 {
                                     Name = c.Salutation + " " + c.Name,
                                     Email = cd.EmailAddress,
                                     RequestNo = r.requestNo,
                                     FieldName = u.fieldName,
                                     Remark = r.remarks,
                                     RequestDate = r.enterdate
                                 }).FirstOrDefault();

                if (candidate != null && !string.IsNullOrWhiteSpace(candidate.Email))
                {
                    string msg =
                        "Dear " + GetInitCap(candidate.Name) + ",<br/><br/>" +
                        "One of the documents submitted as part of your Registration Updation Request has been rejected." +
                        "<br/><br/>" +
                        "<b>Request Number :</b> " + candidate.RequestNo +
                        "<br/><b>Rejected Field :</b> " + candidate.FieldName +
                        "<br/><b>Remark :</b> " + candidate.Remark +
                        "<br/><br/>Kindly review the remark, make the necessary corrections, and submit the request again." +
                        "<br/><br/>Regards,<br/>NIELIT";

                    EConnect.NIELIT.Email mail =
                        new EConnect.NIELIT.Email(
                            "Registration Updation Request - Document Rejected : NIELIT",
                            msg,
                            candidate.Email);

                    mail.Send();
                }
            }
        }
        catch
        {
            // Ignore email failures.
        }
    }

    private bool SendRegistrationUpdationHoldMail(long candidateID, long requestNumber)
    {
        try
        {
            int App_Status_keptinHold = Convert.ToInt32(enmCandidateUpdateRequestStatus.KeptinAbeyance);

            using (EConnectContext context = new EConnectContext())
            {
                bool allowSendingEmail = false;

                var evnt = context.NotificationEvent.Find(Convert.ToInt32(enmNotificationEvents.AftersubmittingtheRegistrationUpdationCorrectionform));

                if (evnt != null && evnt.SendEmail)
                    allowSendingEmail = true;

                if (!allowSendingEmail)
                    return false;


                // Get candidate details
                var candidate = (from c in context.Candidates
                                 join cd in context.CandidateContactDetails
                                    on c.ID equals cd.CandidateID
                                 where c.ID == candidateID
                                 select new
                                 {
                                     Name = c.Salutation + " " + c.Name,
                                     Email = cd.EmailAddress
                                 }).FirstOrDefault();

                if (candidate == null ||
                    string.IsNullOrWhiteSpace(candidate.Email))
                    return false;


                // Get ALL held records which have NOT been mailed
                var heldFields = (from r in context.candidateUpdateRequest
                                  join u in context.UpdateRegnMasters
                                    on r.updateFieldID equals u.ID
                                  where r.candID == candidateID
                                        && r.requestNo == requestNumber
                                        && r.requestFinalised == true
                                        && r.requestStatusID == App_Status_keptinHold                                        
                                  select new
                                  {
                                      ID = r.ID,
                                      FieldName = u.fieldName,
                                      Remark = r.remarks
                                  }).ToList();


                // No pending hold records
                if (heldFields.Count == 0)
                    return false;


                // Build email
                string msg =
                    "Dear " + GetInitCap(candidate.Name) + ",<br/><br/>" +

                    "One or more documents submitted as part of your " +
                    "Registration Updation Request have been kept on hold." +

                    "<br/><br/>" +

                    "<b>Request Number :</b> " +
                    requestNumber +

                    "<br/><br/>" +

                    "<b>Hold Updation Details:</b>" +

                    "<br/><br/>";


                // Add all held fields
                foreach (var field in heldFields)
                {
                    msg +=
                        "<b>Updation Detail :</b> " +
                        field.FieldName +

                        "<br/>" +

                        "<b>Remark :</b> " +
                        field.Remark +

                        "<br/><br/>";
                }


                msg +=
                    "Kindly review the remarks, make the necessary corrections, " +
                    "and submit the required documents again." +

                    "<br/><br/>" +

                    "Regards,<br/>NIELIT";

                // Check candidate
                if (candidate == null)
                {
                    throw new Exception("ERROR: candidate object is NULL.");
                }

                // Check candidate email
                string recipientEmail = candidate.Email;

                if (string.IsNullOrWhiteSpace(recipientEmail))
                {
                    throw new Exception("ERROR: candidate.Email is NULL or empty.");
                }

                // Check message
                if (string.IsNullOrWhiteSpace(msg))
                {
                    throw new Exception("ERROR: msg is NULL or empty.");
                }

                // Remove accidental spaces
                recipientEmail = recipientEmail.Trim();

                // Send email
                EConnect.NIELIT.Email mail =
                    new EConnect.NIELIT.Email(
                        "Registration Updation Request - Documents on Hold : NIELIT",
                        msg,
                        candidate.Email);

                mail.Send();
                context.SaveChanges();

                return true;
            }
        }
        catch
        {
            return false;
        }
    }

    //protected void btnSentApproval_Click(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        long requestNo = Convert.ToInt64(Request.QueryString["Key"]);
    //        Int32 App_Status_verified = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationVerified);
    //        using (var db = new EConnectContext())
    //        {
    //            var records = db.candidateUpdateRequest
    //                .Where(x =>
    //                    x.requestNo == requestNo &&
    //                    x.requestFinalised == true && x.requestStatusID == App_Status_verified && x.docsVerified == true &&
    //                    x.whetherDiscarded == false)
    //                .ToList();

    //            if (records.Count == 0)
    //            {
    //                ShowAlert("No records found for this request.");
    //                return;
    //            }

    //            foreach (var record in records)
    //            {
    //                record.sentForApproval = true;                    
    //            }

    //            db.SaveChanges();
    //            SetFinalSubmitVisibility();
    //            btnSentApproval.Visible = false;
    //            pnlApprovalDetails.Visible = true;
    //            ShowAlert("Request sent for approval successfully.");
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message);
    //    }
    //}

    protected void btnSentApproval_Click(object sender, EventArgs e)
    {
        try
        {
            long requestNo = Convert.ToInt64(Request.QueryString["Key"]);

            int App_Status_verified = Convert.ToInt32(
                enmCandidateUpdateRequestStatus.ApplicationVerified);

            using (var db = new EConnectContext())
            {
                var records = db.candidateUpdateRequest
                    .Where(x =>
                        x.requestNo == requestNo &&
                        x.requestFinalised == true &&
                        x.whetherDiscarded == false)
                    .ToList();

                if (records.Count == 0)
                {
                    ShowAlert("No records found for this request.");
                    return;
                }

                // Check whether ALL records are verified
                bool allVerified = records.All(x =>
                    x.requestStatusID == App_Status_verified &&
                    x.docsVerified == true);

                if (!allVerified)
                {
                    ShowAlert("All documents must be verified before sending the request for approval.");
                    return;
                }

                // Check whether already sent
                if (records.All(x => x.sentForApproval == true))
                {
                    ShowAlert("This request has already been sent for approval.");
                    btnSentApproval.Visible = false;
                    return;
                }

                foreach (var record in records)
                {
                    record.sentForApproval = true;
                    record.requestStatusID = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationsentforApproval);
                }

                db.SaveChanges();                
                SetFinalSubmitVisibility();
                btnDownloadDocuments.Visible = true;
                btnSentApproval.Visible = false;
                pnlApprovalDetails.Visible = true;

                ShowAlert("Request sent for approval successfully.");
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void btnDownloadDocuments_Click(object sender, EventArgs e)
    {
        try
        {
            long requestNo = Convert.ToInt64(Request.QueryString["Key"]);

            using (var db = new EConnectContext())
            {
                var records = db.candidateUpdateRequest
                    .Where(x =>
                        x.requestNo == requestNo &&
                        x.requestFinalised == true &&
                        x.whetherDiscarded == false)
                    .OrderBy(x => x.ID)
                    .ToList();

                if (records.Count == 0)
                {
                    ShowAlert("No documents found for this request.");
                    return;
                }

                // Create temporary PDF
                string tempFile = Path.Combine(
                    Server.MapPath("~/UploadedFiles/"),
                    "Request_" + requestNo + "_Temp.pdf");

                CreateRequestSummaryPdf(records, tempFile);

                // Final PDF will be created in memory
                using (MemoryStream outputStream = new MemoryStream())
                {
                    Document document = new Document();

                    PdfCopy copy = new PdfCopy(
                        document,
                        outputStream);

                    document.Open();


                    AddPdfToCopy(copy, tempFile);

                    foreach (var record in records)
                    {
                        if (string.IsNullOrWhiteSpace(record.FileUploadedPath))
                            continue;

                        string filePath = record.FileUploadedPath.Trim();
                        string physicalPath;

                        // If DB contains a physical path
                        if (Path.IsPathRooted(filePath))
                        {
                            physicalPath = filePath;
                        }
                        else
                        {
                            // If DB contains a virtual path
                            physicalPath = Server.MapPath(filePath);
                        }

                        if (!File.Exists(physicalPath))
                            continue;

                        AddPdfToCopy(copy, physicalPath);
                    }

                    document.Close();

                    // Delete temporary summary PDF
                    if (File.Exists(tempFile))
                        File.Delete(tempFile);

                    // ------------------------------------------------
                    // Download final PDF
                    // ------------------------------------------------

                    byte[] pdfBytes = outputStream.ToArray();

                    Response.Clear();
                    Response.ContentType = "application/pdf";
                    Response.AddHeader(
                        "Content-Disposition",
                        "attachment;filename=Candidate_Update_Request_"
                        + requestNo + ".pdf");

                    Response.OutputStream.Write(
                        pdfBytes,
                        0,
                        pdfBytes.Length);

                    Response.Flush();

                    HttpContext.Current.ApplicationInstance.CompleteRequest();
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert("Error while generating PDF: " + ex.Message);
        }
    }

    private void SetDownloadDocumentsVisibility()
    {
        try
        {
            long requestNo = Convert.ToInt64(Request.QueryString["Key"]);

            int sentForApprovalStatus = Convert.ToInt32(
                enmCandidateUpdateRequestStatus.ApplicationsentforApproval);

            using (EConnectContext db = new EConnectContext())
            {
                bool isSentForApproval = db.candidateUpdateRequest
                    .Any(x =>
                        x.requestNo == requestNo &&
                        x.requestFinalised == true &&
                        x.whetherDiscarded == false &&
                        x.sentForApproval == true &&
                        x.requestStatusID == sentForApprovalStatus);

                btnDownloadDocuments.Visible = isSentForApproval;
            }
        }
        catch
        {
            btnDownloadDocuments.Visible = false;
        }
    }

    private void AddPdfToCopy(
     PdfCopy copy,
     string filePath)
    {
        PdfReader reader = new PdfReader(filePath);

        try
        {
            for (int page = 1; page <= reader.NumberOfPages; page++)
            {
                PdfImportedPage importedPage =
                    copy.GetImportedPage(reader, page);

                copy.AddPage(importedPage);
            }
        }
        finally
        {
            reader.Close();
        }
    }

    private void CreateRequestSummaryPdf(List<EConnect.NIELIT.candUpdateRequest> records, string outputPath)
    {
        using (EConnectContext db = new EConnectContext())
        {
            var courseID = records[0].courseID;

            var courseName = db.Courses
                .Where(x => x.ID == courseID)
                .Select(x => x.Name)
                .FirstOrDefault();

            Document document = new Document(PageSize.A4, 40, 40, 40, 40);

            //PdfWriter.GetInstance(
            //    document,
            //    new FileStream(outputPath, FileMode.Create));

            using (FileStream fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                PdfWriter writer = PdfWriter.GetInstance(document, fs);

                document.Open();

                iTextSharp.text.Font titleFont =
                    FontFactory.GetFont(
                        FontFactory.HELVETICA_BOLD,
                        16);

                Paragraph title =
                    new Paragraph(
                        "CANDIDATE UPDATION REQUEST",
                        titleFont);

                title.Alignment = Element.ALIGN_CENTER;

                document.Add(title);

                document.Add(new Paragraph("\n"));

                // ------------------------------------------------
                // Request Details
                // ------------------------------------------------

                iTextSharp.text.Font headerFont =
                    FontFactory.GetFont(
                        FontFactory.HELVETICA_BOLD,
                        11);

                iTextSharp.text.Font normalFont =
                    FontFactory.GetFont(
                        FontFactory.HELVETICA,
                        10);

                PdfPTable requestTable =
                    new PdfPTable(2);

                requestTable.WidthPercentage = 100;

                requestTable.SetWidths(
                    new float[] { 35f, 65f });

                AddCell(
                    requestTable,
                    "Request No",
                    headerFont);

                AddCell(
                    requestTable,
                    records[0].requestNo.ToString(),
                    normalFont);

                AddCell(
                    requestTable,
                    "Registration Number",
                    headerFont);

                AddCell(
                    requestTable,
                    records[0].regnNo,
                    normalFont);

                AddCell(
                    requestTable,
                    "Course",
                    headerFont);

                AddCell(
                    requestTable,
                    courseName ?? "",
                    normalFont);

                document.Add(requestTable);

                document.Add(
                    new Paragraph("\n"));

                // ------------------------------------------------
                // Updated Details
                // ------------------------------------------------

                Paragraph updatedHeading =
                    new Paragraph(
                        "Requested Updations",
                        headerFont);

                document.Add(updatedHeading);

                document.Add(
                    new Paragraph("\n"));

                PdfPTable updateTable =
                    new PdfPTable(2);

                updateTable.WidthPercentage = 100;

                updateTable.SetWidths(
                    new float[] { 40f, 60f });

                AddCell(
                    updateTable,
                    "Requested Details",
                    headerFont);

                AddCell(
                    updateTable,
                    "Requested Values",
                    headerFont);

                foreach (var record in records)
                {
                    string updateField = "";

                    var field = db.UpdateRegnMasters
                        .FirstOrDefault(
                            x => x.ID == record.updateFieldID);

                    if (field != null)
                    {
                        updateField = field.displayName;
                    }

                    AddCell(
                        updateTable,
                        updateField,
                        normalFont);

                    AddCell(
                        updateTable,
                        record.changedValue,
                        normalFont);
                }

                document.Add(updateTable);

                document.Add(
                    new Paragraph("\n"));

                Paragraph documentHeading =
                    new Paragraph(
                        "Supported Documents",
                        headerFont);

                document.Add(documentHeading);

                document.Add(
                    new Paragraph("\n"));

                PdfPTable documentTable =
                    new PdfPTable(3);

                documentTable.WidthPercentage = 100;

                documentTable.SetWidths(
                    new float[] { 10f, 45f, 45f });

                AddCell(
                    documentTable,
                    "S.No",
                    headerFont);

                AddCell(
                    documentTable,
                    "Request Details",
                    headerFont);

                AddCell(
                    documentTable,
                    "Document",
                    headerFont);

                int serialNo = 1;

                foreach (var record in records)
                {
                    string updateField = "";

                    var field = db.UpdateRegnMasters
                        .FirstOrDefault(
                            x => x.ID == record.updateFieldID);

                    if (field != null)
                    {
                        updateField = field.displayName;
                    }

                    AddCell(
                        documentTable,
                        serialNo.ToString(),
                        normalFont);

                    AddCell(
                        documentTable,
                        updateField,
                        normalFont);

                    string fileName = "";

                    if (!string.IsNullOrWhiteSpace(
                        record.FileUploadedPath))
                    {
                        fileName = Path.GetFileName(
                            record.FileUploadedPath);
                    }

                    AddCell(
                        documentTable,
                        fileName,
                        normalFont);

                    serialNo++;
                }

                document.Add(documentTable);

                document.Close();
            }
        }
    }

    private void AddCell(
    PdfPTable table,
    string text,
    iTextSharp.text.Font font)
    {
        PdfPCell cell = new PdfPCell(
            new Phrase(
                text ?? "",
                font));

        cell.Padding = 5;

        table.AddCell(cell);
    }

    protected void btnSendHoldMail_Click(object sender, EventArgs e)
    {
        try
        {
            long registrationNumber = Convert.ToInt64(lblregnNumber.Text);
            long requestNumber = Convert.ToInt64(lblRequestNo.Text);

            Int64 candID = 0;

            using (EConnectContext context = new EConnectContext())
            {
                // Get candidate details
                var candidate = (from c in context.Candidates
                                 join cd in context.CandidateContactDetails
                                    on c.ID equals cd.CandidateID
                                 join rd in context.RegistrationDetails
                                    on c.ID equals rd.CandidateID
                                 where rd.RegistrationNo == registrationNumber
                                 select new
                                 {
                                     candidateID = c.ID
                                 }).FirstOrDefault();

                if (candidate == null)
                {
                    ScriptManager.RegisterStartupScript(
                        this,
                        GetType(),
                        "msg",
                        "alert('Candidate not found.');",
                        true);

                    return;
                }

                candID = candidate.candidateID;
            }

            bool mailSent = SendRegistrationUpdationHoldMail(candID, requestNumber);

            if (mailSent)
            {
                ScriptManager.RegisterStartupScript(
                    this,
                    GetType(),
                    "msg",
                    "alert('Hold mail sent successfully.');",
                    true);
            }
            else
            {
                ScriptManager.RegisterStartupScript(
                    this,
                    GetType(),
                    "msg",
                    "alert('No pending held documents found, or hold mail has already been sent.');",
                    true);
            }
        }
        catch (Exception ex)
        {
            ScriptManager.RegisterStartupScript(
                this,
                GetType(),
                "msg",
                "alert('Unable to send hold mail.');",
                true);
        }
    }
    private void SetHoldMailVisibility()
    {
        string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

        using (SqlConnection con = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(@"
        SELECT
            COUNT(*) AS TotalRecords,

            SUM(
                CASE
                    WHEN requestStatusID IN (10, 13, 14)
                    THEN 1
                    ELSE 0
                END
            ) AS ActionTakenRecords,

            SUM(
                CASE
                    WHEN requestStatusID = 10
                    THEN 1
                    ELSE 0
                END
            ) AS HoldRecords

        FROM candUpdateRequest
        WHERE RequestNo = @RequestNo
          AND requestFinalised = 1
          AND ISNULL(whetherDiscarded, 0) = 0;
    ", con))
        {
            cmd.Parameters.AddWithValue("@RequestNo", Convert.ToInt64(Request.QueryString["Key"]));

            con.Open();

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    int totalRecords = Convert.ToInt32(reader["TotalRecords"]);

                    int actionTakenRecords = reader["ActionTakenRecords"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ActionTakenRecords"]);

                    int holdRecords = reader["HoldRecords"] == DBNull.Value ? 0 : Convert.ToInt32(reader["HoldRecords"]);

                    bool allActionsTaken = totalRecords > 0 && totalRecords == actionTakenRecords;

                    bool hasHoldRecords = holdRecords > 0;

                    // Show Send Hold Mail only when:
                    // 1. Action has been taken on every field
                    // 2. At least one field is on Hold
                    btnSendHoldMail.Visible = allActionsTaken && hasHoldRecords;
                }
            }
        }
    }
}