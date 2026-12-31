
using DocumentFormat.OpenXml.Spreadsheet;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnectContext = LocalWebFixes.CandidateUpdateContext;
using Org.BouncyCastle.Asn1.Ocsp;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class HO_UpdationHoldDocUpload : BasePage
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
            //btnMode.Visible = false;
            if (!Page.IsPostBack)
            {
                //BindGridView();
              
                BreadCrumb2.AddNewBreadCrumbItem(new BreadCrumbItem("Hold Request Document Upload", "HO/UpdationHoldDocUpload.aspx", ""));
                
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
            string sortOrder = ViewState["SortOrder"] != null ? ViewState["SortOrder"].ToString() : "ASC";
            string sortField = ViewState["SortField"] != null ? ViewState["SortField"].ToString() : "requestNo";

            // default sorting safeguard
            if (string.IsNullOrEmpty(sortField)) sortField = "requestNo";
            if (string.IsNullOrEmpty(sortOrder)) sortOrder = "ASC";

            DataTable dt = new DataTable();
            Int64 RegNo = Convert.ToInt64(txtRegistrationNo.Text);
            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("UpdationDocument_to_be_reuploaded_by_HO", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@regno", RegNo);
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

           // uPnlGrid.Update();
            uPnlNavigation.Update();
        }
        catch (Exception ex)
        {
            throw ex;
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

    protected void btnView_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtRegistrationNo.Text))
        {
            ShowAlert("Please enter Registration Number.");
            txtRegistrationNo.Focus();
            return;
        }

        long RegNo;

        if (!long.TryParse(txtRegistrationNo.Text.Trim(), out RegNo))
        {
            ShowAlert("Please enter a valid Registration Number.");
            txtRegistrationNo.Focus();
            return;
        }

        BindGridView();
    }

    protected void btnReset_Click(object sender, EventArgs e)
    {
        Response.Redirect("UpdationHoldDocUpload.aspx");
    }

    protected void gvMain_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        try
        {
            if (e.CommandName == "Re-UploadDocument")
            {
                int id = Convert.ToInt32(e.CommandArgument);

                GridViewRow row = ((Button)e.CommandSource).NamingContainer as GridViewRow;

                FileUpload fileDocument = (FileUpload)row.FindControl("fileDocument");
                Label lblUploadMessage = (Label)row.FindControl("lblUploadMessage");
                Label lblUploadedFile = (Label)row.FindControl("lblUploadedFile");

                if (fileDocument == null)
                {
                    ShowAlert("Upload control not found.");
                    return;
                }

                if (!fileDocument.HasFile)
                {
                    lblUploadMessage.Text = "Please select a document.";
                    lblUploadMessage.ForeColor = System.Drawing.Color.Red;
                    return;
                }

                string extension = Path.GetExtension(fileDocument.FileName);

                if (!extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    lblUploadMessage.Text = "Please select a valid PDF file.";
                    lblUploadMessage.ForeColor = System.Drawing.Color.Red;
                    return;
                }

                using (var db = new EConnectContext())
                {

                    Int32 App_Status_keptOnHold = Convert.ToInt32(enmCandidateUpdateRequestStatus.KeptinAbeyance);
                    Int64 RegNo = Convert.ToInt64(txtRegistrationNo.Text);

                    var objCandUploadDoc = db.candidateUpdateRequest.SingleOrDefault(c =>
                                                                                         c.ID == id &&
                                                                                         c.regnNo == RegNo.ToString() &&
                                                                                         c.requestFinalised == true &&
                                                                                         c.requestStatusID == App_Status_keptOnHold &&
                                                                                         c.reUploadDocument == 2 &&
                                                                                         c.whetherDiscarded == false);                                  

                    var fieldName = db.UpdateRegnMasters.Where(x => x.ID == objCandUploadDoc.updateFieldID).Select(x => x.fieldName).FirstOrDefault();

                    if (objCandUploadDoc == null)
                    {
                        ShowAlert("No valid re-upload request found.");
                        return;
                    }

                    long entityID = Convert.ToInt64(Session["EntityID"]);

                    string fileName = "HO_" + fieldName + "_" + Path.GetFileName(fileDocument.FileName);              
                    string filePath = Server.MapPath("~/UploadedFiles/Candidate_Update_Req_Docs/" + entityID + "/");

                    if (!Directory.Exists(filePath))
                    {
                        Directory.CreateDirectory(filePath);
                    }

                    string filePathadd = Path.Combine(filePath, fileName);
                    fileDocument.SaveAs(filePathadd);

                    // Save uploaded file path in database
                    objCandUploadDoc.FileUploadedPath = filePathadd;                    
                    objCandUploadDoc.reUploadDocument = 3;
                    objCandUploadDoc.UploadbyHO = true;
                    objCandUploadDoc.requestStatusID = Convert.ToInt32(enmCandidateUpdateRequestStatus.Applicationunderprocess);
                    db.SaveChanges();
                    SetFinalSubmitVisibility(objCandUploadDoc.requestNo);
                    lblUploadedFile.Text = fileName;
                    lblUploadMessage.Text = "Document Re-uploaded successfully.";
                    lblUploadMessage.ForeColor = System.Drawing.Color.Green;

                    Button btnViewDocument = (Button)row.FindControl("btnViewDocument");

                    if (btnViewDocument != null)
                    {
                        btnViewDocument.Visible = true;
                    }
                    //BindGridView();
                    ShowAlert("Document Re-uploaded successfully.");
                    
                }
            }
            else if (e.CommandName == "ViewDocument")
            {
                int id = Convert.ToInt32(e.CommandArgument);

                Int32 App_Status_underProcess =
                    Convert.ToInt32(enmCandidateUpdateRequestStatus.Applicationunderprocess);

                Int32 App_Status_hold =
                    Convert.ToInt32(enmCandidateUpdateRequestStatus.KeptinAbeyance);

                using (var db = new EConnectContext())
                {
                    var file = db.candidateUpdateRequest
                        .Where(c =>
                            c.ID == id &&
                            c.requestFinalised == true &&
                            (c.reUploadDocument == 3 || c.reUploadDocument == 2) &&
                            (c.requestStatusID == App_Status_underProcess ||
                             c.requestStatusID == App_Status_hold))
                        .Select(c => c.FileUploadedPath)
                        .FirstOrDefault();

                    if (!string.IsNullOrEmpty(file) && File.Exists(file))
                    {
                        string rootPath = Server.MapPath("~/");

                        string relativePath = file.Replace(rootPath, "").Replace("\\", "/");

                        string url = ResolveUrl("~/" + relativePath);

                        ScriptManager.RegisterStartupScript(
                            this,
                            GetType(),
                            "OpenPdf_" + id,
                            "window.open('" + url + "','_blank');",
                            true);
                    }
                    else
                    {
                        ShowAlert("No uploaded document found.");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void btnFinalReUpload_Click(object sender, EventArgs e)
    {
        try
        {
            Int32 App_Status_keptOnHold = Convert.ToInt32(enmCandidateUpdateRequestStatus.KeptinAbeyance);

            Int64 RegNo = Convert.ToInt64(txtRegistrationNo.Text);

            using (var db = new EConnectContext())
            {
                var objCandUploadDocs =
                    db.candidateUpdateRequest
                    .Where(c =>
                        c.regnNo == RegNo.ToString() &&
                        c.requestFinalised == true &&
                        c.requestStatusID == App_Status_keptOnHold &&
                        c.reUploadDocument == 2 &&
                        c.whetherDiscarded == false &&
                        c.FileUploadedPath != null &&
                        c.FileUploadedPath != "")
                    .ToList();

                foreach (var objCandUploadDoc in objCandUploadDocs)
                {
                    objCandUploadDoc.reUploadDocument = 3;

                    objCandUploadDoc.UploadbyHO = true;

                    objCandUploadDoc.requestStatusID = Convert.ToInt32(enmCandidateUpdateRequestStatus.Applicationunderprocess);
                }

                db.SaveChanges();

                ShowAlert("All Hold Documents Re-uploaded successfully.");

                BindGridView();
            }

            string redirectUrl =
                EConnect.Utils.Security.QuertStringModule.Encrypt(
                    "../Mainpage.aspx"
                );

            ScriptManager.RegisterStartupScript(
                this,
                this.GetType(),
                "ReUploadSuccess",
                "alert('Re-Uploaded Hold Documents successfully.'); window.location='" +
                redirectUrl +
                "';",
                true
            );
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void SetFinalSubmitVisibility(long requestNo)
    {
        using (var db = new EConnectContext())
        {
            var requestRecords = db.candidateUpdateRequest
                .Where(x =>
                    x.requestNo == requestNo &&
                    x.requestFinalised == true &&
                    x.whetherDiscarded == false)
                .ToList();

            if (!requestRecords.Any())
            {
                btnFinalReUpload.Visible = false;
                return;
            }

            // If even one document is still pending HO re-upload
            bool pendingHOReUpload = requestRecords.Any(x =>
                x.reUploadDocument == 2);

            // If any document is still on hold
            bool pendingHold = requestRecords.Any(x =>
                x.requestStatusID ==
                Convert.ToInt32(
                    enmCandidateUpdateRequestStatus.KeptinAbeyance));

            if (pendingHOReUpload || pendingHold)
            {
                btnFinalReUpload.Visible = false;
            }
            else
            {
                btnFinalReUpload.Visible = true;
            }
        }
    }
}