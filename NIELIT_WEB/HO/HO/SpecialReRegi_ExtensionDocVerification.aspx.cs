using DocumentFormat.OpenXml.Office.Word;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using Microsoft.SqlServer.Server;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IdentityModel.Metadata;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class HO_SpecialReRegi_ExtensionDocVerification : BasePage
{
    String strMessage = string.Empty;   
    Int32 currentRoleId = 0;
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
            string splRegType = Request.QueryString["SplRegType"];

            if (!string.IsNullOrEmpty(splRegType))
            {
                if (splRegType.Equals("SR", StringComparison.OrdinalIgnoreCase))
                {
                    ViewState["SplRegnType"] = 7;
                }
                else if (splRegType.Equals("SE", StringComparison.OrdinalIgnoreCase))
                {
                    ViewState["SplRegnType"] = 8;
                }
            }
            if (!Page.IsPostBack)
            {
               
                if (!String.IsNullOrEmpty(Request.QueryString["Key"]))
                {
                    ShowEditMode();
                }
                else
                {
                    ViewState["SortField"] = "";
                    ViewState["SortOrder"] = "";
                    //FillFilterQualificationLevel();
                    BindGridView();
                    BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Special Re Registration/Extension Status", "/HO/SpecialReRegi_ExtensionDocVerification.aspx", ""));
                }
                if (!string.IsNullOrWhiteSpace(Request.QueryString["msg"]))
                    ShowAlert(Request.QueryString["msg"].ToString());

                FillFilters();
                btnExportExcel.Visible = true;
            }
            BreadCrumb1.Render();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    protected void FillFilters()
    {
        try
        {
            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"]
                .ConnectionString;

            string sql = @"
            SELECT id, name
            FROM nielit.dbo.applicant_type;

            SELECT id, name
            FROM nielit.dbo.course
            WHERE id IN (1, 2, 3, 4);

            SELECT id, name
            FROM Registration_Type
            WHERE id IN (7, 8);";

            DataSet ds = new DataSet();

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                da.Fill(ds);
            }

            // Applicant Type
            BindFilter(
                ddlfilterapplicanttype,
                ds.Tables[0],
                "name",
                "id"
            );

            // Course
            BindFilter(
                ddlfilterCourseLevel,
                ds.Tables[1],
                "name",
                "id"
            );

            // Registration Type
            BindFilter(
                ddlfilterRegistrationType,
                ds.Tables[2],
                "name",
                "id"
            );
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void BindFilter(
        DropDownList ddl,
        DataTable dt,
        string textField,
        string valueField)
    {
        ddl.DataTextField = textField;
        ddl.DataValueField = valueField;
        ddl.DataSource = dt;
        ddl.DataBind();

        ddl.Items.Insert(0, new ListItem("-- All --", "-99"));
    }



    protected void ShowEditMode()
    {
        try
        {
            if (pnlFilter != null) pnlFilter.Visible = false;
            if (ucSearchBar != null) ucSearchBar.Visible = false;
            LoadVerificationDetails();
            LoadVerifiedDetails();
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
            string sortField = ViewState["SortField"] != null ? ViewState["SortField"].ToString() : "Name";

            // default sorting safeguard
            if (string.IsNullOrEmpty(sortField)) sortField = "Name";
            if (string.IsNullOrEmpty(sortOrder)) sortOrder = "ASC";

            // Read filter values (use -99 for "All" as per procedure defaults)
            int courseID = -99;
            if (ddlfilterCourseLevel != null && ddlfilterCourseLevel.SelectedValue != "0" && !string.IsNullOrEmpty(ddlfilterCourseLevel.SelectedValue))
                courseID = Convert.ToInt32(ddlfilterCourseLevel.SelectedValue);

            int splRegnType = -99;
            // If you have a dropdown for Special Registration Type, use it here
            if (ddlfilterRegistrationType != null && ddlfilterRegistrationType.SelectedValue != "0")
                splRegnType = Convert.ToInt32(ddlfilterRegistrationType.SelectedValue);

            int applicantType = -99;
            // If you have a dropdown for Applicant Type, use it here
            if (ddlfilterapplicanttype != null && ddlfilterapplicanttype.SelectedValue != "0")
                applicantType = Convert.ToInt32(ddlfilterapplicanttype.SelectedValue);

            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("getdataforreregistrationcases", con))
           // using (SqlCommand cmd = new SqlCommand("SP_GetDataForRejectedCases", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@CourseID", courseID);
                cmd.Parameters.AddWithValue("@SplRegntype", splRegnType);
                cmd.Parameters.AddWithValue("@applicant_type", applicantType);
                ViewState["SplRegnType"] = splRegnType;

                con.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            // Optional client-side search (if ucSearchBar is present)
            string searchString = string.Empty;
            if (ucSearchBar != null)
                searchString = ucSearchBar.SearchText.Trim().ToUpper();

            if (!string.IsNullOrEmpty(searchString) && dt.Rows.Count > 0)
            {
                DataView dvSearch = dt.DefaultView;
                dvSearch.RowFilter = string.Format(
                    "Convert([Name], 'System.String') LIKE '%{0}%' OR Convert([Regn No], 'System.String') LIKE '%{0}%'",
                    searchString.Replace("'", "''"));
                dt = dvSearch.ToTable();
            }

            // Apply sorting in memory
            if (dt.Rows.Count > 0)
            {
                string sortExpression = sortField + " " + sortOrder;
                try
                {
                    dt.DefaultView.Sort = sortExpression;
                    dt = dt.DefaultView.ToTable();
                }
                catch
                {
                    // fallback if column name does not match
                    dt.DefaultView.Sort = "Name ASC";
                    dt = dt.DefaultView.ToTable();
                }
            }


            PagingBar1.Bind(dt, ref gvMain);


            uPnlGrid.Update();
            uPnlNavigation.Update();
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }
    //protected void BindGridView()
    //{
    //    try
    //    {

    //        string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    //        //Int64 instituteId = Convert.ToInt64(hfAccreID.Value);
    //        //lblError.Visible = false;
    //        using (EConnectContext context = new EConnectContext())
    //        {
    //            string searchString = ucSearchBar.SearchText.Trim().ToUpper();
    //            string sortOrder = ViewState["SortOrder"].ToString();
    //            string sortField = ViewState["SortField"].ToString();
    //            Int32 QualifID =0;

    //            if (ddlfilterCourseLevel.SelectedValue != "0")
    //                QualifID = Convert.ToInt32(ddlfilterCourseLevel.SelectedValue);


    //            var EducationQuali = from s in context.EducationalQualifications
    //                                 orderby s.DisplayOrder
    //                            select new
    //                            {
    //                                ID = s.ID,
    //                                Name = s.Name,
    //                                QualificationLevel = s.QualificationLevel.Name,
    //                                QualificationLevelID=s.QualificationLevelID,
    //                                Code=s.Code

    //                            };

    //            if (!String.IsNullOrEmpty(searchString))
    //            {
    //                EducationQuali = EducationQuali.Where(s => s.Name.ToUpper().Contains(searchString)
    //                                                       || s.Code.ToUpper().Contains(searchString));
    //            }
    //            //if (Activestatus != "")
    //            //{
    //            //    ExamVenue = ExamVenue.Where(s => s.IsActive == Activestatus);
    //            //}
    //            if (QualifID != 0)
    //            {
    //                EducationQuali = EducationQuali.Where(s => s.QualificationLevelID == QualifID);
    //            }
    //            if (!string.IsNullOrEmpty(sortOrder))
    //            {
    //                switch (sortField)
    //                {
    //                    case "ID":
    //                        if (sortOrder == "DESC")
    //                            EducationQuali = EducationQuali.OrderByDescending(s => s.ID);
    //                        else
    //                            EducationQuali = EducationQuali.OrderBy(s => s.ID);
    //                        break;
    //                    case "Name":
    //                        if (sortOrder == "DESC")
    //                            EducationQuali = EducationQuali.OrderByDescending(s => s.Name);
    //                        else
    //                            EducationQuali = EducationQuali.OrderBy(s => s.Name);
    //                        break;
    //                    case "QualificationLevel":
    //                        if (sortOrder == "DESC")
    //                            EducationQuali = EducationQuali.OrderByDescending(s => s.QualificationLevel);
    //                        else
    //                            EducationQuali = EducationQuali.OrderBy(s => s.QualificationLevel);
    //                        break;
    //                    case "Code":
    //                        if (sortOrder == "DESC")
    //                            EducationQuali = EducationQuali.OrderByDescending(s => s.Code);
    //                        else
    //                            EducationQuali = EducationQuali.OrderBy(s => s.Code);
    //                        break;
    //                    default:
    //                        EducationQuali = EducationQuali.OrderBy(s => s.ID);
    //                        break;
    //                }
    //            }
    //            PagingBar1.Bind(EducationQuali, ref gvMain);
    //            uPnlGrid.Update();
    //            uPnlNavigation.Update();
    //            //if (gvMain.Rows.Count <= 0)
    //            //{
    //            //    lblError.Text = "No Record Found";
    //            //    lblError.Visible = true;
    //            //}
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        throw ex;
    //    }
    //}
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
    //protected void ToggleViewMode_Changed(object sender, EventArgs e)
    //{
    //    if (btnMode.ViewMode == ToggleView.Mode.New)
    //    {
    //        //if (!UserManager.HasRight(currentRoleId, enmRight.New))
    //        //{
    //        //    BreadCrumb1.Render();
    //        //    ShowAlert("Sorry! You don't have rights to add new record.",true);
    //        //    return;
    //        //}
    //        //FillQualificationLevel();
    //        btnMode.ViewMode = ToggleView.Mode.List;
    //        mltvTab.ActiveViewIndex = 1;
    //        pnlFilter.Visible = false;
    //        ucSearchBar.Visible = false;
    //        //Change the heading text as required
    //        lblHeading.Text = "Education Qualification";
    //        //Updating Breadcrumb
    //        //BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("New Exam Centre", "#", ""));
    //        BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("New Education Qualification", "#", ""));
    //    }
    //    else
    //    {
    //        Response.Redirect("EducationQualification.aspx", true);
    //    }
    //}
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
    protected void SaveRecord(object sender, EventArgs e)
    {
        //try
        //{
        //    BreadCrumb1.Render();
        //    using (EConnectContext context = new EConnectContext())
        //    {
        //        EducationalQualification objEducationQualification;
        //        string qualfname = txtEdu.Text;
        //        string code = txtCode.Text;
        //        Int32 displayOrder = Convert.ToInt32(txtDisplayOrder.Text);
        //        Int32 qualificationlevelID = Convert.ToInt32(ddlQualificationLevel.SelectedValue);
        //        if (String.IsNullOrEmpty(Request.QueryString["Key"]))
        //        {
        //            if(context.EducationalQualifications.Any(s => s.Name.ToUpper() == qualfname.ToUpper()))
        //            {
        //                throw new Exception("This educational qualification name already exists.");
        //            }
        //            else if(context.EducationalQualifications.Any(s => s.Code.ToUpper() ==code.ToUpper()))
        //            {
        //                throw new Exception("This educational qualification code already exists.");
        //            }
        //            else if(context.EducationalQualifications.Any(s => s.DisplayOrder ==displayOrder))
        //            {
        //                throw new Exception("This educational qualification display order already exists.");
        //            }
        //            else
        //            {
        //                objEducationQualification = new EConnect.EducationalQualification();
        //                objEducationQualification.QualificationLevelID = Convert.ToInt32(ddlQualificationLevel.SelectedValue);
        //                objEducationQualification.Name = Convert.ToString(txtEdu.Text.Trim());
        //                objEducationQualification.Code = txtCode.Text.ToString().Trim();
        //                objEducationQualification.DisplayOrder = Convert.ToInt32(txtDisplayOrder.Text.Trim());
        //                context.EducationalQualifications.Add(objEducationQualification);
        //                context.SaveChanges();
        //                strMessage = "New record saved";

        //            }
        //        }
        //        else
        //        {
        //            Int32 keyID = Convert.ToInt32(Request.QueryString["Key"]);
        //            if (!(context.EducationalQualifications.Any(s => s.Name.ToUpper() == qualfname.ToUpper() && s.Code.ToUpper() == code.ToUpper() && s.ID!=keyID)))
        //            {
        //                objEducationQualification = context.EducationalQualifications.Find(Convert.ToInt32(Request.QueryString["key"]));
        //                objEducationQualification.QualificationLevelID = Convert.ToInt32(ddlQualificationLevel.SelectedValue);
        //                objEducationQualification.Name = Convert.ToString(txtEdu.Text.Trim());
        //                objEducationQualification.Code = txtCode.Text.ToString().ToUpper().Trim();
        //                //objEducationQualification.DisplayOrder = Convert.ToInt32(txtDisplayOrder.Text.Trim());
        //                context.SaveChanges();
        //                strMessage = "Record updated";

        //            }
        //            else
        //            {
        //                throw new Exception("This Educational Qualification Already Exists.");
        //            }
        //        }
        //        Response.Redirect("EducationQualification.aspx?msg="+strMessage);
        //    }
        //}
        //catch (Exception ex)
        //{
        //    ShowAlert(ex.Message,true);
        //}
    }
    protected void AllyFilter(object sender, EventArgs e)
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
    protected void ResetFilterPanel(object sender, EventArgs e)
    {
        try
        {
            //ddlflstates.SelectedValue = "0";
            //ddlficoursecategory.SelectedValue = "0";
            //ddlficoursecategory_SelectedIndexChanged(ddlficoursecategory, EventArgs.Empty);
            //ddlflexcentretype.SelectedValue = "0";
            ddlfilterCourseLevel.SelectedValue = "0";
            PagingBar1.CurrentPageIndex = 0;
            gvMain.PageIndex = PagingBar1.CurrentPageIndex;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void gvMain_Sorting(object sender, GridViewSortEventArgs e)
    {
        try
        {
            ViewState["SortField"] = e.SortExpression;
            if (ViewState["SortOrder"].ToString() == "DESC")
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

    protected void gvMain_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        try
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                //Encryption url of hypelink field
                //HyperLink hl = (HyperLink)e.Row.Cells[1].Controls[0];
                //hl.NavigateUrl = EConnect.Utils.Security.QuertStringModule.Encrypt(hl.NavigateUrl);
                //HyperLink h2 = (HyperLink)e.Row.Cells[2].Controls[0];
                //h2.NavigateUrl =EConnect.Utils.Security.QuertStringModule.Encrypt(h2.NavigateUrl);
                //HyperLink h3 = (HyperLink)e.Row.Cells[3].Controls[0];
                //h3.NavigateUrl =EConnect.Utils.Security.QuertStringModule.Encrypt(h3.NavigateUrl);
                //HyperLink h4 = (HyperLink)e.Row.Cells[4].Controls[0];
                //h4.NavigateUrl = EConnect.Utils.Security.QuertStringModule.Encrypt(h4.NavigateUrl);
                //HyperLink h5 = (HyperLink)e.Row.Cells[5].Controls[0];
                //h5.NavigateUrl = EConnect.Utils.Security.QuertStringModule.Encrypt(h5.NavigateUrl);

                e.Row.Cells[0].Text = ((e.Row.RowIndex + 1) + (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex)).ToString();

            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }
    [System.Web.Services.WebMethod(EnableSession = true)]
    public static String[] GetSearchText(String prefixText, Int32 count)
    {
        EConnectContext context = new EConnectContext();
        try
        {
            if (count <= 0)
                count = 10;

            List<String> items = new List<String>();
            string searchString = prefixText.Trim().ToUpper();

            var EduQuali = from s in context.EducationalQualifications
                           select new { Name = s.Name };


            if (!String.IsNullOrEmpty(searchString))
            {
                EduQuali = EduQuali.Where(s => s.Name.ToUpper().Contains(searchString));
            }
            EduQuali = EduQuali.OrderBy(s => s.Name);

            var EduQuali1 = from s in context.EducationalQualifications
                            select new { Name = s.Code };


            if (!String.IsNullOrEmpty(searchString))
            {
                EduQuali1 = EduQuali1.Where(s => s.Name.ToUpper().Contains(searchString));
            }
            EduQuali1 = EduQuali1.OrderBy(s => s.Name);
            EduQuali = EduQuali.Union(EduQuali1).Take(count);
            foreach (var c in EduQuali)
            {
                items.Add(c.Name);
            }
            return items.ToArray();
        }
        catch (Exception ex)
        {
            throw ex;
        }
        finally { context.Dispose(); }
    }
    protected void btnCancel_Click(object sender, EventArgs e)
    {
        try
        {
            Response.Redirect("EducationQualification.aspx", true);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }


    // VIEW 2 
    //private void LoadVerifiedDetails()
    //{
    //    try
    //    {
    //        if (Request.QueryString["Key"] == null)
    //            return;

    //        DataTable dt = new DataTable();
    //        string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    //        int statusVerified = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationVerified);
    //        int statusRejected = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationRejected);
    //        int statusHold = Convert.ToInt32(enmCandidateUpdateRequestStatus.KeptinAbeyance);

    //        string sql = @"
    //            SELECT 
    //                ID,
    //                candidate_id,
    //                Doc_Type,
    //                Request_Status_Id,
    //                Verified_On,
    //                remarks
    //            FROM MercyCase_UploadedDocs 
    //            WHERE candidate_id IN (
    //                SELECT Candidate_ID 
    //                FROM Course_Registration_Application 
    //                WHERE Registered_Course_Registration_No = @RegnNo 
    //                  AND registration_type_id IN (7, 8)
    //            )
    //            AND Request_Status_Id IN (@StatusVerified, @StatusRejected, @StatusHold)";

    //        using (SqlConnection con = new SqlConnection(connStr))
    //        using (SqlCommand cmd = new SqlCommand(sql, con))
    //        {
    //            cmd.CommandType = CommandType.Text;
    //            cmd.Parameters.AddWithValue("@RegnNo", Convert.ToInt64(Request.QueryString["Key"]));
    //            cmd.Parameters.AddWithValue("@StatusVerified", statusVerified);
    //            cmd.Parameters.AddWithValue("@StatusRejected", statusRejected);
    //            cmd.Parameters.AddWithValue("@StatusHold", statusHold);

    //            SqlDataAdapter da = new SqlDataAdapter(cmd);
    //            da.Fill(dt);
    //        }

    //        if (!dt.Columns.Contains("VerificationStatus"))
    //            dt.Columns.Add("VerificationStatus", typeof(string));

    //        foreach (DataRow row in dt.Rows)
    //        {
    //            int stId = 0;
    //            if (row["Request_Status_Id"] != DBNull.Value)
    //                stId = Convert.ToInt32(row["Request_Status_Id"]);

    //            if (stId == statusVerified)
    //                row["VerificationStatus"] = "Verified";
    //            else if (stId == statusRejected)
    //                row["VerificationStatus"] = "Rejected";
    //            else if (stId == statusHold)
    //                row["VerificationStatus"] = "On Hold";
    //            else
    //                row["VerificationStatus"] = "Pending";
    //        }

    //        gvVerifiedDocuments.DataSource = dt;
    //        gvVerifiedDocuments.DataBind();
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message, true);
    //    }
    //}

    private const int MercyStatusPending = 1;
    private const int MercyStatusVerified = 2;
    private const int MercyStatusRejected = 3;
    private const int MercyStatusHold = 4;

    private void LoadVerifiedDetails()
    {
        try
        {
            if (Request.QueryString["Key"] == null)
                return;

            DataTable dt = new DataTable();

            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"]
                .ConnectionString;

            string sql = @"
            SELECT 
                ID,
                candidate_id,
                Doc_Type,
                Request_Status_Id,
                Verified_On,
                Remarks
            FROM MercyCase_UploadedDocs 
            WHERE candidate_id IN
            (
                SELECT Candidate_ID 
                FROM Course_Registration_Application 
                WHERE Candidate_ID = @Candidate_ID 
                  AND registration_type_id IN (7, 8)
            )
            AND Request_Status_Id IN
            (
                @StatusVerified,
                @StatusRejected                
            )";

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandType = CommandType.Text;

                cmd.Parameters.AddWithValue(
                    "@Candidate_ID",
                    Convert.ToInt64(Request.QueryString["Key"])
                );

                cmd.Parameters.AddWithValue(
                    "@StatusVerified",
                    MercyStatusVerified
                );

                cmd.Parameters.AddWithValue(
                    "@StatusRejected",
                    MercyStatusRejected
                );

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            if (!dt.Columns.Contains("VerificationStatus"))
                dt.Columns.Add("VerificationStatus", typeof(string));

            foreach (DataRow row in dt.Rows)
            {
                int statusId = 0;

                if (row["Request_Status_Id"] != DBNull.Value)
                    statusId = Convert.ToInt32(row["Request_Status_Id"]);

                if (statusId == MercyStatusVerified)
                {
                    row["VerificationStatus"] = "Verified";
                }
                else if (statusId == MercyStatusRejected)
                {
                    row["VerificationStatus"] = "Rejected";
                }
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
            long entityID = Session["EntityID"] != null ? Convert.ToInt64(Session["EntityID"]) : 0;
            string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            //  GridViewRow row = ((Button)e.CommandSource).NamingContainer as GridViewRow;
            if (e.CommandName == "Verify" || e.CommandName == "Reject" || e.CommandName == "Hold")
            {
                long documentId = Convert.ToInt64(e.CommandArgument);
                // Get the row on which button was clicked
                GridViewRow row = (GridViewRow)((Control)e.CommandSource).NamingContainer;
                Button btnVerify = (Button)row.FindControl("btnVerify");
                Button btnReject = (Button)row.FindControl("btnReject");
                Button btnHold = (Button)row.FindControl("btnHold");
                // Get Remark textbox from that row
                TextBox txtRemark = (TextBox)row.FindControl("txtRemark");
                //  GridViewRow row = ((Button)e.CommandSource).NamingContainer as GridViewRow;
                //   TextBox txtRemark = (TextBox)row.FindControl("txtRemark");

                // string remark = txtRemark.Text.Trim();              

                string remark = txtRemark != null ? txtRemark.Text.Trim() : string.Empty;
                // Remark is mandatory only for Reject and Hold
                if ((e.CommandName == "Reject" || e.CommandName == "Hold") && string.IsNullOrWhiteSpace(remark))
                {
                    ScriptManager.RegisterStartupScript(this, GetType(), "msg",
                        "alert('Please enter remark.');", true);
                    return;
                }

                int statusId = 0;

                if (e.CommandName == "Verify")
                {
                    statusId = 2;
                    btnFinalSubmit.Visible = false;
                }
                else if (e.CommandName == "Reject")
                {
                    statusId = 3;
                }
                else if (e.CommandName == "Hold")
                {
                    statusId = 4;
                }

              

                // Get candidate and course
                long candidateID = ViewState["CandidateID"] != null
                    ? Convert.ToInt64(ViewState["CandidateID"])
                    : 0;

                int courseID = ViewState["courseId"] != null
                    ? Convert.ToInt32(ViewState["courseId"])
                    : 0;

                Button btn = (Button)e.CommandSource;

                if (e.CommandName == "Verify")
                {
                    btn.Text = "Verified";
                    btnFinalSubmit.Visible = false;
                    UpdateDocumentStatus(documentId, statusId, remark, entityID);
                    btnSendApproval.Visible = true;
                    btnReject.Enabled = false;
                    btnHold.Enabled = false;
                }
                else if (e.CommandName == "Reject")
                {
                    // RejectDocumentStatus(documentId, statusId, remark);
                    bool rejected = RejectDocumentStatus(documentId, statusId, remark);
       //             btn.Text = "Rejected";
       //             btnFinalSubmit.Visible = false;
       //             btnSendApproval.Visible = true;
       //             btnHold.Enabled = false;
       //             btnVerify.Enabled = false;
       //             int splRegnType = Convert.ToInt32(ViewState["SplRegnType"]);
       //             SendRegistrationUpdationRejectionMail(candidateID, splRegnType);

       //             bool rejected = RejectDocumentStatus(
       //documentId,
       //statusId,
       //remark);

                    if (rejected)
                    {
                        btn.Text = "Rejected";

                        btnFinalSubmit.Visible = false;
                        btnSendApproval.Visible = true;

                        btnHold.Enabled = false;
                        btnVerify.Enabled = false;

                        int splRegnType = Convert.ToInt32(ViewState["SplRegnType"]);

                        SendRegistrationUpdationRejectionMail(candidateID, splRegnType);
                    }
                }
                //else if (e.CommandName == "Hold")
                //{
                //    btn.Text = "On Hold";
                //    btnFinalSubmit.Visible = true;
                //    UpdateDocumentStatusHold(documentId, statusId, remark);
                //    btnSendApproval.Visible = false;
                //}
                else if (e.CommandName == "Hold")
                {
                    bool holdSuccess = UpdateDocumentStatusHold(documentId, statusId, remark);

                    //if (holdSuccess)
                    //{
                    //    btn.Text = "On Hold";
                    //    btnFinalSubmit.Visible = true;
                    //    btnSendApproval.Visible = false;

                    //}
                    if (holdSuccess)
                    {
                        // Get the current GridView row
                      //  GridViewRow row = (GridViewRow)((Control)e.CommandSource).NamingContainer;

                       

                        // First-time Hold:
                        // Verify and Reject should be disabled
                        if (btnVerify != null)
                            btnVerify.Enabled = false;

                        if (btnReject != null)
                            btnReject.Enabled = false;

                        if (btnHold != null)
                        {
                            btnHold.Text = "On Hold";
                            btnHold.Enabled = true;
                        }

                        btnFinalSubmit.Visible = true;
                        btnSendApproval.Visible = false;
                    }
                }
                //  btnFinalSubmit.Visible = false;               
                LoadVerifiedDetails();
                SetSendApprovalVisibility();
                //  BindDocuments();
            }

            //if (e.CommandName == "Verify")
            //{
            //    int id = Convert.ToInt32(e.CommandArgument);

            //    using (SqlConnection con = new SqlConnection(connStr))
            //    using (SqlCommand cmd = new SqlCommand(@"
            //        UPDATE MercyCase_UploadedDocs
            //        SET docsVerifiedOn = GETDATE(),
            //            VerifiedBy = @EntityID,
            //            Request_Status_Id = @StatusID,
            //            remarks = @Remarks
            //        WHERE ID = @ID", con))
            //    {
            //        cmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = id;
            //        cmd.Parameters.Add("@EntityID", SqlDbType.BigInt).Value = entityID;
            //        cmd.Parameters.Add("@StatusID", SqlDbType.Int).Value = statusVerified;
            //        cmd.Parameters.Add("@Remarks", SqlDbType.VarChar, 100).Value = "Document Accepted";

            //        con.Open();
            //        cmd.ExecuteNonQuery();
            //    }

            //    LoadVerifiedDetails();
            //    LoadVerificationDetails();
            //}

            //if (e.CommandName == "Reject")
            //{
            //    int id = Convert.ToInt32(e.CommandArgument);

            //    GridViewRow row = ((Button)e.CommandSource).NamingContainer as GridViewRow;
            //    TextBox txtRemark = (TextBox)row.FindControl("txtRemark");

            //    string remark = txtRemark != null ? txtRemark.Text.Trim() : string.Empty;

            //    if (string.IsNullOrWhiteSpace(remark))
            //    {
            //        ScriptManager.RegisterStartupScript(this, GetType(), "msg",
            //            "alert('Please enter rejection remark.');", true);
            //        return;
            //    }

            //    using (SqlConnection con = new SqlConnection(connStr))
            //    using (SqlCommand cmd = new SqlCommand(@"
            //        UPDATE MercyCase_UploadedDocs
            //        SET docsVerifiedOn = GETDATE(),
            //            VerifiedBy = @EntityID,
            //            Request_Status_Id = @StatusID,
            //            remarks = @Remarks
            //        WHERE ID = @ID", con))
            //    {
            //        cmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = id;
            //        cmd.Parameters.Add("@EntityID", SqlDbType.BigInt).Value = entityID;
            //        cmd.Parameters.Add("@StatusID", SqlDbType.Int).Value = statusRejected;
            //        cmd.Parameters.Add("@Remarks", SqlDbType.VarChar, 100).Value = remark;

            //        con.Open();
            //        cmd.ExecuteNonQuery();
            //    }

            //    long candidateID = ViewState["CandidateID"] != null ? Convert.ToInt64(ViewState["CandidateID"]) : 0;
            //    long regnNo = !string.IsNullOrEmpty(Request.QueryString["Key"]) ? Convert.ToInt64(Request.QueryString["Key"]) : 0;
            //    //if (candidateID > 0 && regnNo > 0)
            //    //{
            //    //    SendRegistrationUpdationRejectionMail(candidateID, regnNo);
            //    //}

            //    LoadVerifiedDetails();
            //    LoadVerificationDetails();
            //}

            //if (e.CommandName == "Hold")
            //{
            //    int id = Convert.ToInt32(e.CommandArgument);

            //    GridViewRow row = ((Button)e.CommandSource).NamingContainer as GridViewRow;
            //    TextBox txtRemark = (TextBox)row.FindControl("txtRemark");

            //    string remark = txtRemark != null ? txtRemark.Text.Trim() : string.Empty;

            //    if (string.IsNullOrWhiteSpace(remark))
            //    {
            //        ScriptManager.RegisterStartupScript(this, GetType(), "msg",
            //            "alert('Please enter hold remark.');", true);
            //        return;
            //    }

            //    using (SqlConnection con = new SqlConnection(connStr))
            //    using (SqlCommand cmd = new SqlCommand(@"
            //        UPDATE MercyCase_UploadedDocs
            //        SET docsVerifiedOn = GETDATE(),
            //            Verified_By = @EntityID,
            //            Request_Status_Id = @StatusID,
            //            remarks = @Remarks
            //        WHERE ID = @ID", con))
            //    {
            //        cmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = id;
            //        cmd.Parameters.Add("@EntityID", SqlDbType.BigInt).Value = entityID;
            //        cmd.Parameters.Add("@StatusID", SqlDbType.Int).Value = statusHold;
            //        cmd.Parameters.Add("@Remarks", SqlDbType.VarChar, 100).Value = remark;

            //        con.Open();
            //        cmd.ExecuteNonQuery();
            //    }

            //    long candidateID = ViewState["CandidateID"] != null ? Convert.ToInt64(ViewState["CandidateID"]) : 0;
            //    long regnNo = !string.IsNullOrEmpty(Request.QueryString["Key"]) ? Convert.ToInt64(Request.QueryString["Key"]) : 0;
            //    //if (candidateID > 0 && regnNo > 0)
            //    //{
            //    //    SendRegistrationUpdationRejectionMail(candidateID, regnNo);
            //    //}

            //    LoadVerifiedDetails();
            //    LoadVerificationDetails();
            //}

         //   SetFinalSubmitVisibility();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    //private void UpdateDocumentStatusHold(long documentId, int statusId, string remark)
    //{
    //    DataTable dt = new DataTable();
    //    using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
    //    {
    //        using (SqlCommand cmd = new SqlCommand("sp_UpdateMercyDocumentStatus_Hold", con))
    //        {
    //            cmd.CommandType = CommandType.StoredProcedure;

    //            cmd.Parameters.AddWithValue("@ID", documentId);
    //            cmd.Parameters.AddWithValue("@Request_Status_Id", statusId);
    //            cmd.Parameters.AddWithValue("@Remarks", remark);
    //            con.Open();
    //            cmd.ExecuteNonQuery();
    //        }
    //    }
    //    gvVerifiedDocuments.DataSource = dt;
    //    gvVerifiedDocuments.DataBind();
    //}

    private bool UpdateDocumentStatusHold(long documentId, int statusId, string remark)
    {
        using (SqlConnection con = new SqlConnection(
            ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
        {
            using (SqlCommand cmd = new SqlCommand(
                "sp_UpdateMercyDocumentStatus_Hold", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@ID", documentId);
                cmd.Parameters.AddWithValue("@Request_Status_Id", statusId);
                cmd.Parameters.AddWithValue("@Remarks", remark);

                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int result = Convert.ToInt32(reader["Result"]);
                        string resultMessage = reader["ResultMessage"].ToString();

                        if (result == 0)
                        {
                            ScriptManager.RegisterStartupScript(
                                this,
                                this.GetType(),
                                "HoldMessage",
                                "alert('" + resultMessage.Replace("'", "\\'") + "');",
                                true);

                            return false;
                        }
                      
                        SendSpecialRegistrationHoldMail(documentId);
                        return true;
                    }
                }
            }
        }

        return false;
    }

    // Send Email For Hold
    private void SendSpecialRegistrationHoldMail(long documentId)
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                bool allowSendingEmail = false;

                var evnt = context.NotificationEvent.Find(Convert.ToInt32(enmNotificationEvents.AfterSendingtheSpecialRegistrationorSpecialExtensionforapprovalasVerified));
                if (evnt != null && evnt.SendEmail)
                    allowSendingEmail = true;

                if (!allowSendingEmail)
                    return;               

                var holdDocument =
                    (from d in context.MercyCase_UploadedDocs
                     join c in context.Candidates
                         on d.Candidate_Id equals c.ID
                     join s in context.MercyDocumentStatus
                         on d.Request_Status_Id equals s.ID
                     join cra in context.CourseRegistrationApplications
                         on c.ID equals cra.CandidateID
                     where d.ID == documentId
                           && d.Request_Status_Id == 4
                           && cra.FinalSubmitted == true

                     orderby cra.ID descending

                     select new
                     {
                         Name = c.Salutation + " " + c.Name,

                         Email = cra.EmailAddress,

                         DocumentName = d.Original_File_Name,
                         DocumentType = d.Doc_Type,
                         Remark = d.Remarks,

                         RegistrationTypeID = cra.RegistrationTypeID,

                         StatusID = s.ID,
                         StatusName = s.StatusName

                     }).FirstOrDefault();


                if (holdDocument == null ||
                    string.IsNullOrWhiteSpace(holdDocument.Email))
                {
                    return;
                }

                string applicationTypeName = "";

                if (holdDocument.RegistrationTypeID == 7)
                {
                    applicationTypeName = "Special Registration";
                }
                else if (holdDocument.RegistrationTypeID == 8)
                {
                    applicationTypeName = "Special Extension";
                }
                else
                {
                    return;
                }
               
                // Email message              

                string msg = "Dear " + GetInitCap(holdDocument.Name) + ",<br/><br/>" +
                    "Your " +
                    applicationTypeName +
                    " application has been kept on hold." +
                    "<br/><br/>" +
                    "<b>Document :</b> " +
                    holdDocument.DocumentName +
                    "<br/><b>Document Type :</b> " +
                    holdDocument.DocumentType +
                    "<br/><b>Remark :</b> " +
                    holdDocument.Remark +
                    "<br/><br/>" +
                    "Please reupload the document within 3 months." +
                    "<br/><br/>" +

                    "Regards,<br/>NIELIT";


                EConnect.NIELIT.Email mail = new EConnect.NIELIT.Email(applicationTypeName + " - Application Kept on Hold : NIELIT", msg, holdDocument.Email);
                mail.Send();
            }
        }
        catch
        {
            // Ignore email failures.
        }
    }

    private void UpdateDocumentStatus(long documentId, int statusId, string remark, long entityID)
    {
        DataTable dt = new DataTable();
        using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
        {
            using (SqlCommand cmd = new SqlCommand("sp_UpdateMercyDocumentStatus", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@ID", documentId);
                cmd.Parameters.AddWithValue("@Request_Status_Id", statusId);
                cmd.Parameters.AddWithValue("@Remarks", remark);
                cmd.Parameters.AddWithValue("@Verified_By", entityID);

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }
        gvVerifiedDocuments.DataSource = dt;
        gvVerifiedDocuments.DataBind();
    }

    //private void RejectDocumentStatus(long documentId, int statusId, string remark)
    //{
    //    DataTable dt = new DataTable();
    //    using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
    //    {
    //        using (SqlCommand cmd = new SqlCommand("[sp_UpdateMercyDocumentStatus_reject]", con))
    //        {
    //            cmd.CommandType = CommandType.StoredProcedure;

    //            cmd.Parameters.AddWithValue("@ID", documentId);
    //            cmd.Parameters.AddWithValue("@Request_Status_Id", statusId);
    //            cmd.Parameters.AddWithValue("@Remarks", remark);


    //            con.Open();
    //            cmd.ExecuteNonQuery();
    //        }
    //    }
    //    gvVerifiedDocuments.DataSource = dt;
    //    gvVerifiedDocuments.DataBind();
    //}

    private bool RejectDocumentStatus(long documentId, int statusId, string remark)
    {
        DataTable dt = new DataTable();

        using (SqlConnection con = new SqlConnection(
            ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
        {
            using (SqlCommand cmd = new SqlCommand(
                "[sp_UpdateMercyDocumentStatus_reject]", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@ID", documentId);
                cmd.Parameters.AddWithValue("@Request_Status_Id", statusId);
                cmd.Parameters.AddWithValue("@Remarks", remark);

                con.Open();

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected > 0)
                {
                    // Keep your existing GridView binding
                    gvVerifiedDocuments.DataSource = dt;
                    gvVerifiedDocuments.DataBind();

                    return true;
                }
            }
        }

        return false;
    }

    //protected void btnSendApproval_Click(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        long candidateId = ViewState["CandidateID"] != null
    //            ? Convert.ToInt64(ViewState["CandidateID"])
    //            : 0;

    //        if (candidateId <= 0)
    //        {
    //            ShowAlert("Candidate information not found.", true);
    //            return;
    //        }

    //        // Double-check before allowing approval
    //        if (!AreAllDocumentsVerified(candidateId))
    //        {
    //            ShowAlert("Please verify all documents before sending for approval.", true);
    //            return;
    //        }

    //        Response.Redirect(
    //            "MercyCasePreview.aspx?CandidateID=" + candidateId,
    //            false);

    //        Context.ApplicationInstance.CompleteRequest();
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message, true);
    //    }
    //}

    protected void btnSendApproval_Click(object sender, EventArgs e)
    {
        try
        {
            long candidateId = ViewState["CandidateID"] != null ? Convert.ToInt64(ViewState["CandidateID"]) : 0;
            int courseId = ViewState["courseId"] != null ? Convert.ToInt32(ViewState["courseId"]) : 0;

            if (candidateId <= 0)
            {
                ShowAlert("Candidate information not found.", true);
                return;
            }

            // Double-check from database
            if (!AreAllDocumentsProcessed(candidateId))
            {
                ShowAlert(
                    "All documents must be verified before sending for approval.",
                    true);

                return;
            }



            // Save Send For Approval status
            pnlApprovalDetails.Visible = true;
            SaveSpecialExtensionRequest(candidateId);
            btnFinalSubmit.Visible = true;
            btnSendApproval.Visible = false;
            btnExportExcel.Visible = false;
            //  ExportMercyCaseToExcel(candidateId, courseId);

        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }




    protected void btnExportExcel_Click(object sender, EventArgs e)
    {
        long candidateId = ViewState["CandidateID"] != null ? Convert.ToInt64(ViewState["CandidateID"]) : 0;
        int courseId = ViewState["courseId"] != null ? Convert.ToInt32(ViewState["courseId"]) : 0;
        ExportMercyCaseToExcel(candidateId, courseId);
    }

    private void SaveSpecialExtensionRequest(long candidateId)
    {
        try
        {
            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"].ConnectionString;

            int courseId = ViewState["courseId"] != null
                ? Convert.ToInt32(ViewState["courseId"])
                : 0;

            string sql = @"
            UPDATE MercyCase_UploadedDocs
            SET SendForApproval = 1
            WHERE Candidate_ID = @CandidateID
              AND Course_ID = @CourseID;

            UPDATE CRA
            SET CRA.Application_Status_ID = 28
            FROM Course_Registration_Application CRA
            INNER JOIN
            (
                SELECT TOP 1 ID
                FROM Course_Registration_Application
                WHERE Candidate_ID = @CandidateID
                  AND Course_ID = @CourseID
                  AND Final_Submitted = 1
                ORDER BY ID DESC
            ) LatestCRA
                ON CRA.ID = LatestCRA.ID;
        ";

            using (SqlConnection con = new SqlConnection(connStr))
            {
                con.Open();

                using (SqlTransaction tran = con.BeginTransaction())
                using (SqlCommand cmd = new SqlCommand(sql, con, tran))
                {
                    cmd.CommandType = CommandType.Text;

                    cmd.Parameters.AddWithValue("@CandidateID", candidateId);
                    cmd.Parameters.AddWithValue("@CourseID", courseId);

                    try
                    {
                        cmd.ExecuteNonQuery();
                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }
        }
        catch
        {
            throw;
        }
    }

    //    private void SaveSpecialExtensionRequest(long candidateId)
    //    {
    //        try
    //        {
    //            string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    //            int courseId = ViewState["courseId"] != null ? Convert.ToInt32(ViewState["courseId"]) : 0;

    //            string sql = @"update MercyCase_UploadedDocs 
    //set sendforapproval = 1
    //where candidate_id = @CandidateID and course_id = @courseId;

    //            /* ============================================
    //          2. Update latest submitted CRA
    //          ============================================ */

    //            update cra
    //            set cra.Application_Status_ID = 28
    //            from Course_Registration_Application cra
    //            inner join
    //            (
    //                select TOP 1 ID
    //                from Course_Registration_Application
    //                where Candidate_ID = @CandidateID
    //                  and Course_ID = @CourseID
    //                  and Final_Submitted = 1
    //                order by id desc
    //            ) LatestCRA
    //                on cra.ID = LatestCRA.ID;
    //            ";

    //            using (SqlConnection con = new SqlConnection(connStr))
    //            using (SqlCommand cmd = new SqlCommand(sql, con))
    //            {
    //                cmd.CommandType = CommandType.Text;
    //                cmd.Parameters.AddWithValue("@CandidateID", candidateId);
    //                cmd.Parameters.AddWithValue("@courseId", courseId);
    //                con.Open();
    //                cmd.ExecuteNonQuery();
    //            }
    //        }
    //        catch
    //        {
    //            throw;
    //        }
    //    }


    private void ExportMercyCaseToExcel(long candidateId, int courseId)
    {
        string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

        DataTable dt = new DataTable();

        using (SqlConnection con = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("sp_get_HOSpecialReRegnExtnExcelData", con))
        {
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.Add("@ID", SqlDbType.BigInt).Value = candidateId;
            cmd.Parameters.Add("@Course_ID", SqlDbType.Int).Value = courseId;

            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                da.Fill(dt);
            }
        }

        if (dt.Rows.Count == 0)
        {
            ShowAlert("No data found for this candidate.", true);
            return;
        }

        GridView gvExcel = new GridView();

        gvExcel.DataSource = dt;
        gvExcel.DataBind();

        using (StringWriter sw = new StringWriter())
        using (HtmlTextWriter hw = new HtmlTextWriter(sw))
        {
            gvExcel.RenderControl(hw);

            Response.Clear();
            Response.ClearContent();
            Response.ClearHeaders();

            Response.Buffer = true;

            Response.AddHeader(
                "Content-Disposition",
                "attachment;filename=SpecialRegistrationExtension_"
                + candidateId + ".xls");

            Response.ContentType = "application/vnd.ms-excel";
            Response.ContentEncoding = System.Text.Encoding.UTF8;
            Response.Charset = "";

            Response.Write(sw.ToString());
            Response.Flush();
            Response.End();

            //Response.Flush();

            //// Important: stop the normal page response
            //HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
    }

   
    private void BindVerifiedDocuments(long candidateId)
    {
        try
        {
            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_GetMercyVerifiedDocuments", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@candidate_id", candidateId);

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        gvVerifiedDocuments.DataSource = dt;
                        gvVerifiedDocuments.DataBind();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Handle exception
        }
    }   

    protected string GetDocumentButtonText(object status, string buttonType)
    {
        if (status == null || status == DBNull.Value)
            return buttonType;

        int statusId = Convert.ToInt32(status);

        if (buttonType == "Verify" && statusId == 2)
            return "Verified";

        if (buttonType == "Reject" && statusId == 3)
            return "Rejected";

        //if (buttonType == "Hold" && statusId == 4)
        //    return "On Hold";

        return buttonType;
    }

    private void LoadVerificationDetails()
    {
        try
        {
            if (Request.QueryString["Key"] == null)
                return;

            //btnMode.ViewMode = ToggleView.Mode.List;
            mltvTab.ActiveViewIndex = 1;
            btnFinalSubmit.Text = "Registration Process";
            lblHeading.Text = "Document Verification for Special Re Registration / Extension Form";

            DataTable dt = new DataTable();
            string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

            string sql = @"
                            SELECT 
    d.[ID],
d.[Course_ID],
    d.[candidate_id],
    d.[Original_File_Name],
    d.[Extension],
    d.[Uploaded_File],
    d.[Uploaded_On],
    d.[Doc_Type],
    d.[Request_Status_Id],
    d.[remarks],
 ISNULL(d.Reupload, 0) AS Reupload
FROM MercyCase_UploadedDocs d
WHERE d.candidate_id = @Candidate_ID;";

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandType = CommandType.Text;
                cmd.Parameters.AddWithValue("@Candidate_ID", Convert.ToInt64(Request.QueryString["Key"]));
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }

            if (dt.Rows.Count > 0)
            {
                ViewState["CandidateID"] = dt.Rows[0]["candidate_id"];
                ViewState["courseId"] = dt.Rows[0]["Course_ID"];

                int firstStatusId = 0;
                if (dt.Columns.Contains("Request_Status_Id") && dt.Rows[0]["Request_Status_Id"] != DBNull.Value)
                    firstStatusId = Convert.ToInt32(dt.Rows[0]["Request_Status_Id"]);
                else if (dt.Columns.Contains("requestStatusID") && dt.Rows[0]["requestStatusID"] != DBNull.Value)
                    firstStatusId = Convert.ToInt32(dt.Rows[0]["requestStatusID"]);

                if (firstStatusId == (int)enmCandidateUpdateRequestStatus.KeptinAbeyance)
                {
                    ShowAlert("This record has been kept on hold.");
                    lblErrorMsg.Visible = true;
                    lblErrorMsg.Text = "This record has been kept on hold.";
                }

                if (!dt.Columns.Contains("docsVerified")) dt.Columns.Add("docsVerified", typeof(bool));
                if (!dt.Columns.Contains("docsRejected")) dt.Columns.Add("docsRejected", typeof(bool));
                if (!dt.Columns.Contains("docsHold")) dt.Columns.Add("docsHold", typeof(bool));
                if (!dt.Columns.Contains("Remark")) dt.Columns.Add("Remark", typeof(string));
                if (!dt.Columns.Contains("requestStatusID")) dt.Columns.Add("requestStatusID", typeof(int));

                int statusVerified = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationVerified);
                int statusRejected = Convert.ToInt32(enmCandidateUpdateRequestStatus.ApplicationRejected);
                int statusHold = Convert.ToInt32(enmCandidateUpdateRequestStatus.KeptinAbeyance);

                foreach (DataRow row in dt.Rows)
                {
                    int statusId = 0;
                    if (dt.Columns.Contains("Request_Status_Id") && row["Request_Status_Id"] != DBNull.Value)
                        statusId = Convert.ToInt32(row["Request_Status_Id"]);
                    else if (row["requestStatusID"] != DBNull.Value)
                        statusId = Convert.ToInt32(row["requestStatusID"]);

                    row["requestStatusID"] = statusId;
                    row["docsVerified"] = (statusId == statusVerified);
                    row["docsRejected"] = (statusId == statusRejected);
                    row["docsHold"] = (statusId == statusHold);

                    if (dt.Columns.Contains("remarks") && row["remarks"] != DBNull.Value)
                        row["Remark"] = row["remarks"].ToString();
                }

                gvDocuments.DataSource = dt;
                gvDocuments.DataBind();
            }
            else
            {
                gvDocuments.DataSource = null;
                gvDocuments.DataBind();
            }

            BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Candidate ID - " + Convert.ToString(Request.QueryString["Key"]), "#", ""));

            //  SetFinalSubmitVisibility();
            SetSendApprovalVisibility();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }

    // Send For Approval   

    private bool AreAllDocumentsProcessed(long candidateId)
    {
        string connStr = ConfigurationManager
            .ConnectionStrings["EConnectContext"]
            .ConnectionString;

        using (SqlConnection con = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(@"
        SELECT COUNT(*)
        FROM MercyCase_UploadedDocs
        WHERE candidate_id = @CandidateID
          AND Request_Status_Id NOT IN (2, 3)
    ", con))
        {
            cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                .Value = candidateId;

            con.Open();

            int unprocessedDocuments = Convert.ToInt32(cmd.ExecuteScalar());

            return unprocessedDocuments == 0;
        }
    }

    private void SetSendApprovalVisibility()
    {
        long candidateId = ViewState["CandidateID"] != null
            ? Convert.ToInt64(ViewState["CandidateID"])
            : 0;

        if (candidateId <= 0)
        {
            btnSendApproval.Visible = false;
            return;
        }

        btnSendApproval.Visible = AreAllDocumentsProcessed(candidateId);
      //  btnSendApproval.Visible = true;
    } 
    private void SendRegistrationUpdationRejectionMail(long candidateID, int splRegnType)
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                bool allowSendingEmail = false;

                var evnt = context.NotificationEvent.Find(Convert.ToInt32(enmNotificationEvents.AfterSendingtheSpecialRegistrationorSpecialExtensionforapprovalasVerified));

                if (evnt != null && evnt.SendEmail)
                    allowSendingEmail = true;

                if (!allowSendingEmail)
                    return;             

                string applicationTypeName = "";

                if (splRegnType == 7)
                {
                    applicationTypeName = "Special Registration";
                }
                else if (splRegnType == 8)
                {
                    applicationTypeName = "Special Extension";
                }
                else
                {
                    return;
                }            

                var rejectedDocument = (from c in context.Candidates
                     join d in context.MercyCase_UploadedDocs
                         on c.ID equals d.Candidate_Id                    
                     join s in context.MercyDocumentStatus
                         on d.Request_Status_Id equals s.ID
                     join cra in context.CourseRegistrationApplications
                         on c.ID equals cra.CandidateID
                     where c.ID == candidateID
                           && d.Request_Status_Id == 3
                           && cra.FinalSubmitted == true
                           && cra.RegistrationTypeID == splRegnType
                     orderby cra.ID descending

                     select new
                     {
                         Name = c.Salutation + " " + c.Name,                      
                         Email = cra.EmailAddress,
                         DocumentName = d.Original_File_Name,
                         DocumentType = d.Doc_Type,
                         Remark = d.Remarks,
                         StatusID = s.ID,
                         StatusName = s.StatusName,
                         CRAID = cra.ID,
                         RegistrationTypeID = cra.RegistrationTypeID

                     }).FirstOrDefault();
               
                // Send email               

                if (rejectedDocument != null && !string.IsNullOrWhiteSpace(rejectedDocument.Email))
                {
                    string msg =  "Dear " + GetInitCap(rejectedDocument.Name) +
                        ",<br/><br/>" +
                        "Your " + applicationTypeName + " application has been rejected." +
                        "<br/><br/>" +
                        "<b>Document :</b> " +
                        rejectedDocument.DocumentName +
                        "<br/><b>Document Type :</b> " +
                        rejectedDocument.DocumentType +
                        "<br/><b>Remark :</b> " +
                        rejectedDocument.Remark +
                        "<br/><br/>" +
                        "Regards,<br/>NIELIT";


                    EConnect.NIELIT.Email mail = new EConnect.NIELIT.Email(applicationTypeName + " - Application Rejected : NIELIT", msg, rejectedDocument.Email);
                    mail.Send();
                }
            }
        }
        catch
        {
            // Ignore email failures.
        }
    }
    protected void btnFinalSubmit_Click(object sender, EventArgs e)
    {
        try
        {
            long candidateID = ViewState["CandidateID"] != null
                ? Convert.ToInt64(ViewState["CandidateID"])
                : 0;
            int CourseID = ViewState["courseId"] != null
                ? Convert.ToInt32(ViewState["courseId"])
                : 0;

            if (candidateID <= 0)
            {
                ShowAlert("Candidate information is missing.", true);
                return;
            }

          //  int splRegnType = ViewState["SplRegnType"] != null    ? Convert.ToInt32(ViewState["SplRegnType"])    : 0;          

            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"]
                .ConnectionString;

            int requestStatusId = 0;
            string Reg_Type = "";
            // -----------------------------------------
            // STEP 1: Get current Mercy document status
            // -----------------------------------------
            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(@"
            SELECT TOP 1 Request_Status_Id, Reg_Type
            FROM MercyCase_UploadedDocs
            WHERE candidate_id = @CandidateID
            ORDER BY ID DESC
        ", con))
            {
                cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                    .Value = candidateID;

                con.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        requestStatusId = Convert.ToInt32(dr["Request_Status_Id"]);

                        Reg_Type = dr["Reg_Type"] != DBNull.Value
                            ? dr["Reg_Type"].ToString()
                            : "";
                    }
                }
            }

            // -----------------------------------------
            // STEP 2: Decide based on status
            // -----------------------------------------
            if (requestStatusId == 4)
            {
                // ================================
                // REJECTED CASE
                // ================================

                using (SqlConnection con = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(@"
                UPDATE MercyCase_UploadedDocs
                SET                   
                    holddate = GETDATE()
                WHERE candidate_id = @CandidateID
                  AND Request_Status_Id = 4
                  AND ISNULL(whether_hold, 0) = 1
            ", con))
                {
                    cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                        .Value = candidateID;

                    con.Open();

                    int rowsUpdated = cmd.ExecuteNonQuery();

                    if (rowsUpdated == 0)
                    {
                        ShowAlert(
                            "On Hold record could not be found or has already been processed.",
                            true);
                        return;
                    }
                }

                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "Completed",
                    "alert('On Hold request has been completed successfully.');" +
                    "window.location='SpecialReRegi_ExtensionDocVerification.aspx';",
                    true);

                return;
            }
            string efileNumber = txtEfileNumber.Text.Trim();

            if (string.IsNullOrEmpty(efileNumber))
            {
                ShowAlert("Please enter E-File Number.", true);
                return;
            }

            DateTime approvalDate;

            if (!DateTime.TryParse(
                txtApprovalDate.Text.Trim(),
                out approvalDate))
            {
                ShowAlert("Please enter a valid Approval Date.", true);
                return;
            }
            //if (requestStatusId == 3)
            //{
            //    // ================================
            //    // REJECTED CASE
            //    // ================================

            //    using (SqlConnection con = new SqlConnection(connStr))
            //    using (SqlCommand cmd = new SqlCommand(@"
            //    UPDATE MercyCase_UploadedDocs
            //    SET                   
            //        efileNumber = @efileNumber,
            //        approvalddate = @approvalddate
            //    WHERE candidate_id = @CandidateID
            //      AND Request_Status_Id = 3
            //      AND ISNULL(whetherDiscarded, 0) = 1
            //", con))
            //    {
            //        cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
            //            .Value = candidateID;

            //        cmd.Parameters.Add("@efileNumber", SqlDbType.VarChar, 100)
            //            .Value = efileNumber;

            //        cmd.Parameters.Add("@approvalddate", SqlDbType.DateTime)
            //            .Value = approvalDate;

            //        con.Open();

            //        int rowsUpdated = cmd.ExecuteNonQuery();

            //        if (rowsUpdated == 0)
            //        {
            //            ShowAlert(
            //                "Rejected record could not be found or has already been processed.",
            //                true);
            //            return;
            //        }
            //    }

            //    ScriptManager.RegisterStartupScript(
            //        this,
            //        this.GetType(),
            //        "Completed",
            //        "alert('Rejected request has been completed successfully.');" +
            //        "window.location='SpecialReRegi_ExtensionDocVerification.aspx';",
            //        true);

            //    return;
            //}           
            if (requestStatusId == 3)
            {
                // ================================
                // REJECTED CASE
                // ================================

                // Get SR / SE registration type
                int splRegnType = 0;

                if (ViewState["SplRegnType"] != null)
                    splRegnType = Convert.ToInt32(ViewState["SplRegnType"]);

                 int courseID = ViewState["courseId"] != null
                    ? Convert.ToInt32(ViewState["courseId"])
                    : 0;

                // Application Status ID for Rejected
                int rejectedStatusId = 27;   


                using (SqlConnection con = new SqlConnection(connStr))
                {
                    con.Open();

                    using (SqlTransaction tran = con.BeginTransaction())
                    {
                        try
                        {
                            // ==========================================
                            // 1. Update MercyCase_UploadedDocs
                            // ==========================================

                            using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE MercyCase_UploadedDocs 
                    SET                    
                        efileNumber = @efileNumber, 
                        approvalddate = @approvalddate 
                    WHERE candidate_id = @CandidateID 
                      AND Request_Status_Id = 3 
                      AND ISNULL(whetherDiscarded, 0) = 1
                ", con, tran))
                            {
                                cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                                    .Value = candidateID;

                                cmd.Parameters.Add("@efileNumber", SqlDbType.VarChar, 100)
                                    .Value = efileNumber;

                                cmd.Parameters.Add("@approvalddate", SqlDbType.DateTime)
                                    .Value = approvalDate;

                                int rowsUpdated = cmd.ExecuteNonQuery();

                                if (rowsUpdated == 0)
                                {
                                    tran.Rollback();

                                    ShowAlert(
                                        "Rejected record could not be found or has already been processed.",
                                        true);

                                    return;
                                }
                            }


                            // ==========================================
                            // 2. Update latest CRA Application_Status_ID
                            // ==========================================

                            using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE CRA
                    SET CRA.Application_Status_ID = @ApplicationStatusID
                    FROM Course_Registration_Application CRA
                    INNER JOIN
                    (
                        SELECT TOP 1 ID
                        FROM Course_Registration_Application
                        WHERE Candidate_ID = @CandidateID
                          AND Course_ID = @CourseID
                          AND Registration_Type_ID = @SplRegnType
                          AND Final_Submitted = 1
                        ORDER BY ID DESC
                    ) LatestCRA
                        ON CRA.ID = LatestCRA.ID;
                ", con, tran))
                            {
                                cmd.Parameters.Add("@ApplicationStatusID", SqlDbType.Int)
                                    .Value = rejectedStatusId;

                                cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                                    .Value = candidateID;

                                cmd.Parameters.Add("@CourseID", SqlDbType.Int)
                                    .Value = courseID;

                                cmd.Parameters.Add("@SplRegnType", SqlDbType.Int)
                                    .Value = splRegnType;

                                int craRowsUpdated = cmd.ExecuteNonQuery();

                                if (craRowsUpdated == 0)
                                {
                                    tran.Rollback();

                                    ShowAlert(
                                        "Rejected document was processed, but the related application record could not be found.",
                                        true);

                                    return;
                                }
                            }


                            // ==========================================
                            // 3. Commit both updates
                            // ==========================================

                            tran.Commit();
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                tran.Rollback();
                            }
                            catch
                            {
                            }

                            throw;
                        }
                    }
                }


                // ==========================================
                // 4. Success message
                // ==========================================

                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "Completed",
                    "alert('Rejected request has been completed successfully.');" +
                    "window.location='SpecialReRegi_ExtensionDocVerification.aspx';",
                    true);

                return;
            }
            else if (requestStatusId == 2)
            {
                // ==========================================
                // VERIFIED CASE
                // ==========================================

                int splRegnType = ViewState["SplRegnType"] != null
                    ? Convert.ToInt32(ViewState["SplRegnType"])
                    : 0;

                int courseID = ViewState["courseId"] != null
                    ? Convert.ToInt32(ViewState["courseId"])
                    : 0;

                //if (splRegnType != 7 && splRegnType != 8)
                //{
                //    ShowAlert("Invalid Special Registration Type.", true);
                //    return;
                //}

                int finalStatus = 0;

                if (splRegnType == 7)
                {
                    // Special Re-Registration
                    finalStatus = 30;
                }
                else if (splRegnType == 8)
                {
                    // Special Extension
                    finalStatus = 31;
                }
                else
                {
                    ShowAlert("Invalid Special Registration Type.", true);
                    return;
                }

                if (courseID <= 0)
                {
                    ShowAlert("Course information is missing.", true);
                    return;
                }


                using (SqlConnection con = new SqlConnection(connStr))
                {
                    con.Open();

                    SqlTransaction tran = con.BeginTransaction();

                    try
                    {
                        // ==================================================
                        // 1. UPDATE MERCY DOCUMENT
                        // ==================================================

                        using (SqlCommand cmd = new SqlCommand(@"
                UPDATE MercyCase_UploadedDocs
                SET
                    Verified_on = GETDATE(),                   
                    efileNumber = @efileNumber,
                    approvalddate = @approvalddate
                WHERE candidate_id = @CandidateID
                  AND Request_Status_Id = 2
                  AND ISNULL(is_verified, 0) = 1
            ", con, tran))
                        {
                            cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                                .Value = candidateID;

                            cmd.Parameters.Add("@efileNumber", SqlDbType.VarChar, 100)
                                .Value = efileNumber;

                            cmd.Parameters.Add("@approvalddate", SqlDbType.DateTime)
                                .Value = approvalDate;

                            int rowsUpdated = cmd.ExecuteNonQuery();

                            if (rowsUpdated == 0)
                            {
                                tran.Rollback();

                                ShowAlert(
                                    "Verified record could not be found or has already been processed.",
                                    true);

                                return;
                            }
                        }

                        // ==================================================
                        // 2. UPDATE Registration_Detail_History 
                        // ==================================================

                        using (SqlCommand cmd = new SqlCommand(@"
    INSERT INTO Registration_Detail_History
    (
        Candidate_ID,
        Course_ID,
        Registration_No,
        Course_Category_ID,
        Registration_Month,
        Registration_Year,
        Registration_Date,
        Commencement_From_Date,
        whether_extension,
        registration_status,
        Valid_Upto_Date,
        REG_TYPE,
        Reg_Type_ID,
        Applicant_Type_ID,
        Institute_ID,       
        Created_On,
        Created_By
    )
    SELECT
        rd.Candidate_ID,
        rd.Course_ID,
        rd.Registration_No,
        rd.Course_Category_ID,
        rd.Registration_Month,
        rd.Registration_Year,
        rd.Registration_Date,
        rd.Commencement_From_Date,
        rd.whether_extension,
        rd.registration_status,
        rd.Valid_Upto_Date,
        rd.REG_TYPE,
        rd.Reg_Type_ID,
        rd.Applicant_Type_ID,
        rd.Institute_ID,       
        GETDATE(),
        @CreatedBy
    FROM Registration_Detail rd
    WHERE rd.Candidate_ID = @CandidateID
      AND rd.Course_ID = @CourseID
      AND ISNULL(rd.REG_TYPE, '') <> 'Can';
", con, tran))
                        {
                            cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                                .Value = candidateID;

                            cmd.Parameters.Add("@CourseID", SqlDbType.Int)
                                .Value = courseID;                          

                            cmd.Parameters.Add("@CreatedBy", SqlDbType.BigInt)
                                .Value = Session["EntityID"] != null
                                    ? Convert.ToInt64(Session["EntityID"])
                                    : 0;

                            cmd.ExecuteNonQuery();
                        }


                        // ==================================================
                        // 3. UPDATE REGISTRATION_DETAIL
                        // ==================================================

                        using (SqlCommand cmd = new SqlCommand(@"

                UPDATE rd
                SET

                    -- ==========================================
                    -- VALIDITY
                    -- SR = ExtensionPeriod from MercyCaseCourses
                    -- SE = 1 year for all courses
                    -- ==========================================

                    rd.Valid_Upto_Date =
                        DATEADD
                        (
                            YEAR,

                            CASE
                                WHEN @SplRegnType = 7
                                    THEN MCC.ExtensionPeriod

                                WHEN @SplRegnType = 8
                                    THEN 1
                            END,

                            rd.Valid_Upto_Date
                        ),

                    -- ==========================================
                    -- REGISTRATION TYPE
                    -- ==========================================

                    rd.REG_TYPE =
                        CASE
                            WHEN @SplRegnType = 7 THEN 'SR'
                            WHEN @SplRegnType = 8 THEN 'SE'
                        END,

                    rd.Reg_Type_ID = @SplRegnType,

                    -- ==========================================
                    -- APPLICANT TYPE
                    -- ==========================================

                    rd.Applicant_Type_ID = CRA.Applicant_type_id,

                    -- ==========================================
                    -- INSTITUTE
                    -- If Direct = 1 → NULL
                    -- If Institute = 2 → CRA Institute ID
                    -- ==========================================

                    rd.Institute_ID =
                        CASE
                            WHEN CRA.Applicant_type_id = 2
                                THEN CRA.Institute_ID
                            ELSE NULL
                        END

                FROM Registration_Detail rd

                -- ==============================================
                -- GET MERCY CONFIGURATION
                -- ==============================================

                INNER JOIN MercyCaseCourses MCC
                    ON MCC.CourseID = rd.Course_ID
                    AND
                    (
                        -- SR gets configuration from master
                        (
                            @SplRegnType = 7
                            AND MCC.MercyRegType = 'SR'
                        )

                        OR

                        -- SE
                        (
                            @SplRegnType = 8
                            AND MCC.MercyRegType = 'SE'
                        )
                    )

                -- ==============================================
                -- GET LATEST CRA RECORD
                -- ==============================================

                CROSS APPLY
                (
                    SELECT TOP 1
                        a.Applicant_type_id,
                        a.Institute_ID

                    FROM Course_Registration_Application a

                    WHERE a.Candidate_ID = rd.Candidate_ID
                      AND a.Course_ID = rd.Course_ID
                      AND a.Registration_Type_ID = @SplRegnType

                    ORDER BY a.ID DESC

                ) CRA

                WHERE rd.Candidate_ID = @CandidateID
                  AND rd.Course_ID = @CourseID

                  -- Do not update cancelled registration
                  AND ISNULL(rd.REG_TYPE, '') <> 'Can'

                  -- Only currently effective Mercy configuration
                  AND
                  (
                      MCC.EffectiveTo IS NULL
                      OR GETDATE() BETWEEN MCC.EffectiveFrom
                                        AND MCC.EffectiveTo
                  )

            ", con, tran))
                        {
                            cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                                .Value = candidateID;

                            cmd.Parameters.Add("@CourseID", SqlDbType.Int)
                                .Value = courseID;

                            cmd.Parameters.Add("@SplRegnType", SqlDbType.Int)
                                .Value = splRegnType;

                            int registrationRowsUpdated = cmd.ExecuteNonQuery();

                            if (registrationRowsUpdated == 0)
                            {
                                tran.Rollback();

                                ShowAlert(
                                    "Registration details could not be updated.",
                                    true);

                                return;
                            }
                        }


                        // ==================================================
                        // 3. COMMIT
                        // ==================================================

                        // ==================================================
                        // 4. UPDATE LATEST CRA APPLICATION STATUS
                        // ==================================================

                        using (SqlCommand cmd = new SqlCommand(@"UPDATE CRA
                SET CRA.Application_Status_ID = @FinalStatus
                FROM Course_Registration_Application CRA
                INNER JOIN
                (
                    SELECT TOP 1 ID
                    FROM Course_Registration_Application
                    WHERE Candidate_ID = @CandidateID
                      AND Course_ID = @CourseID
                      AND Registration_Type_ID = @SplRegnType
                      AND Final_Submitted = 1
                    ORDER BY ID DESC
                ) LatestCRA
                    ON CRA.ID = LatestCRA.ID   
", con, tran))
                        {
                            cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt)
                                .Value = candidateID;

                            cmd.Parameters.Add("@CourseID", SqlDbType.Int)
                                .Value = courseID;

                            cmd.Parameters.Add("@SplRegnType", SqlDbType.Int)
                                .Value = splRegnType;

                            cmd.Parameters.Add("@FinalStatus", SqlDbType.Int)
                                .Value = finalStatus;


                            int craRowsUpdated = cmd.ExecuteNonQuery();

                            if (craRowsUpdated == 0)
                            {
                                tran.Rollback();

                                ShowAlert("Course Registration Application could not be updated.", true);

                                return;
                            }
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }


                // ==================================================
                // 4. SUCCESS
                // ==================================================

                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "Completed",
                    "alert('Verified request has been completed successfully.');" +
                    "window.location='SpecialReRegi_ExtensionDocVerification.aspx';",
                    true);

                return;
            }           
            else
            {
                ShowAlert(
                    "The candidate is not in a valid status for final submission.",
                    true);
                return;
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    } 


    protected void gvDocuments_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        object statusObj = DataBinder.Eval(e.Row.DataItem, "Request_Status_Id");

        if (statusObj == null || statusObj == DBNull.Value)
            return;

        int statusId = Convert.ToInt32(statusObj);

        // Get Reupload value
        object reuploadObj = DataBinder.Eval(e.Row.DataItem, "Reupload");

        int reupload = 0;

        if (reuploadObj != null && reuploadObj != DBNull.Value)
        {
            reupload = Convert.ToInt32(reuploadObj);
        }

        Button btnVerify = (Button)e.Row.FindControl("btnVerify");

        Button btnReject = (Button)e.Row.FindControl("btnReject");

        Button btnHold = (Button)e.Row.FindControl("btnHold");
        // Default: all buttons enabled
        if (btnVerify != null)
            btnVerify.Enabled = true;

        if (btnReject != null)
            btnReject.Enabled = true;

        if (btnHold != null)
            btnHold.Enabled = true;

        // If document is Verified
        if (statusId == 2)
        {
            if (btnVerify != null)
            {
                btnVerify.Text = "Verified";
                btnVerify.Enabled = false;
            }

            if (btnReject != null)
                btnReject.Enabled = false;

            if (btnHold != null)
                btnHold.Enabled = false;

            btnFinalSubmit.Visible = false;
        }
        // If document is Rejected
        else if (statusId == 3)
        {
            if (btnVerify != null)
                btnVerify.Enabled = false;

            if (btnReject != null)
            {
                btnReject.Text = "Rejected";
                btnReject.Enabled = false;
            }

            if (btnHold != null)
                btnHold.Enabled = false;
        }
        // If document is On Hold
        else if (statusId == 4)
        {           
            if (reupload == 0)
            {
                // First time Hold
                btnVerify.Enabled = false;
                btnReject.Enabled = false;

                btnHold.Text = "On Hold";
                btnHold.Enabled = true;
            }
            else
            {
                // Re-uploaded document
                btnVerify.Enabled = true;
                btnReject.Enabled = true;

                btnHold.Text = "On Hold";
                btnHold.Enabled = true;
            }           
        }
    }

    protected void btnback_Click(object sender, EventArgs e)
    {
        Response.Redirect("SpecialReRegi_ExtensionDocVerification.aspx");
    }


    protected void btnShowCand_Click(object sender, EventArgs e)
    {
        try
        {
            long candidateId = 0;
            int courseId = 0;
            int applicantTypeId = 0;
            string appliedAs = "D";
            string examFee = "";
            string examCycle = "";

            // Get Candidate ID
            if (ViewState["CandidateID"] != null &&
                long.TryParse(ViewState["CandidateID"].ToString(), out candidateId) &&
                candidateId > 0)
            {
                // Candidate ID obtained from ViewState
            }
            else if (!string.IsNullOrEmpty(Request.QueryString["Key"]))
            {
                long.TryParse(Request.QueryString["Key"], out candidateId);
            }

            // Get Course ID
            if (ViewState["courseId"] != null)
            {
                int.TryParse(ViewState["courseId"].ToString(), out courseId);
            }

            if (candidateId <= 0)
            {
                ShowAlert("Candidate information not found.");
                return;
            }

            string keyID = Request.QueryString["SplRegType"];
            int registrationTypeId = (keyID == "SR") ? 7 : 8;

            string connStr = ConfigurationManager
                .ConnectionStrings["EConnectContext"]
                .ConnectionString;

            const string sql = @"
          SELECT TOP 1
                cra.Course_ID,
                Applicant_Type_ID,
                Fee_Amt, e.Name as Exam_Cycle
            FROM Course_Registration_Application cra
            left join Exam e on e.id = cra.Exam_ID
            WHERE Candidate_ID = @CandidateID
              AND registration_type_id = @RegistrationTypeId";

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@CandidateID", SqlDbType.BigInt).Value = candidateId;
                cmd.Parameters.Add("@RegistrationTypeId", SqlDbType.Int).Value = registrationTypeId;

                con.Open();

                using (SqlDataReader dr = cmd.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (dr.Read())
                    {
                        if (dr["Fee_Amt"] != DBNull.Value)
                        {
                            examFee = dr["Fee_Amt"].ToString();
                        }

                        if (dr["Exam_Cycle"] != DBNull.Value)
                        {
                            examCycle = dr["Exam_Cycle"].ToString();
                        }

                        if (courseId == 0 && dr["Course_ID"] != DBNull.Value)
                        {
                            courseId = Convert.ToInt32(dr["Course_ID"]);
                        }

                        if (dr["Applicant_Type_ID"] != DBNull.Value)
                        {
                            applicantTypeId = Convert.ToInt32(dr["Applicant_Type_ID"]);

                            if (applicantTypeId == (int)enmApplicantType.Institute)
                            {
                                appliedAs = "I";
                            }
                        }
                    }
                }
            }

            string targetUrl;

            if (keyID == "SR")
            {
                targetUrl = string.Format(
                    "~/CAND/SpecialReRegistrationPreview.aspx" +
                    "?CandidateId={0}" +
                    "&CourseId={1}" +
                    "&applicant_type_id={2}" +
                    "&appliedAs={3}" +
                    "&ExamFee={4}" +
                    "&ExamCycle={5}" +
                    "&Mode=View",
                    candidateId,
                    courseId,
                    applicantTypeId,
                    appliedAs,
                    examFee,
                    examCycle);
            }
            else
            {
                targetUrl = string.Format(
                    "~/CAND/SpecialExtensionPreview.aspx" +
                    "?CandidateId={0}" +
                    "&CourseId={1}" +
                    "&applicant_type_id={2}" +
                    "&appliedAs={3}" +
                    "&ExamFee={4}" +
                    "&ExamCycle={5}" +
                    "&Mode=View",
                    candidateId,
                    courseId,
                    applicantTypeId,
                    appliedAs,
                    examFee,
                    examCycle);
            }

            string resolvedUrl = ResolveUrl(targetUrl);

            string script = string.Format(
                "window.open('{0}', '_blank');",
                resolvedUrl);

            ScriptManager.RegisterStartupScript(
                this,
                GetType(),
                "OpenPreview",
                script,
                true);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }    
}