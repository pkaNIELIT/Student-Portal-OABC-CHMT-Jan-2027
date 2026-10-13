using DocumentFormat.OpenXml.Spreadsheet;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity.SqlServer;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Transactions;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class HO_CentreWiseBatchSize : BasePage
{
   
    String strMessage = string.Empty;
    EConnectContext context;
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
            if (IsSessionAlive() == false)
                Response.Redirect("../Index.aspx");

            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            loginUserNo = Convert.ToInt32(Session["UserID"]);

            if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
            }

            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);


            if (!Page.IsPostBack)  
            {

                BindGridView();
                BindFilterCourse();
                BindFilterProject();
                BindFilterCentre();
                BindProject();

                lblExpired.Text = "Note: Records having EffectiveTo date earlier than current date are expired records and cannot be edited.";
                lblExpired.Visible = true;
                LabelBatchNew.Text = "New Batch Size for Existing Project - Course - Centre can be defined only after expiry of Existing Record( When EffectiveTo date is earlier than today ).";
                LabelBatchNew.Visible = true;



                BreadCrumb3.AddNewBreadCrumbItem(new BreadCrumbItem("Centre Batch Size", "HO/CentreWiseBatchSize.aspx", ""));



                if (!string.IsNullOrWhiteSpace(Request.QueryString["Key"]))
                {
                    ShowEditMode();
                }
                else
                {
                    lblHeading.Text = "Batch Size";
                }


                if (Session["FlashMessage"] != null)
                {
                    ShowAlert(Session["FlashMessage"].ToString());
                    Session.Remove("FlashMessage"); // clear after showing
                }
            }

            BreadCrumb3.Render();

        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }


    private void BindProject()
    {
        try
        {
            string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("nfillprojectsforConsolidatedReport", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                //cmd.Parameters.AddWithValue("@EntityID", entityID);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                ddlProject.DataSource = dr;
                ddlProject.DataTextField = "projectName";
                ddlProject.DataValueField = "ID";
                ddlProject.DataBind();
            }
            ddlProject.Items.Insert(0, new System.Web.UI.WebControls.ListItem("--Select--", "0"));

        }
        catch (Exception ex)
        {
            ShowAlert("Error while binding faculty: " + ex.Message, true);
        }
    }



    private void BindFilterProject()
    {
        try
        {
            string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("nfillprojectsforConsolidatedReport", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                //cmd.Parameters.AddWithValue("@EntityID", entityID);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                ddlFilterProject.DataSource = dr;
                ddlFilterProject.DataTextField = "projectName";
                ddlFilterProject.DataValueField = "ID";
                ddlFilterProject.DataBind();
            }
            ddlFilterProject.Items.Insert(0, new System.Web.UI.WebControls.ListItem("--Select--", "0"));

        }
        catch (Exception ex)
        {
            ShowAlert("Error while binding faculty: " + ex.Message, true);
        }
    }

    protected void ddlProject_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            BindDdlCourse();
        }
        catch
        {

        }
    }
    protected void BindDdlCourse()
    {
        try
        {
            // Reset dependent controls
            ddlCourse.Items.Clear();
            chkAllCourses.Checked = false;
            ddlCourse.Enabled = true;
            rptCentres.DataSource = null;
            rptCentres.DataBind();

            lblNoCentres.Visible = false;

            if (ddlProject.SelectedValue != "0")
            {
                //  Load courses for the selected project
                string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
                using (SqlConnection con = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand("nfillCoursesByProject", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@project_id", SqlDbType.Int).Value = Convert.ToInt32(ddlProject.SelectedValue);

                    con.Open();
                    SqlDataReader rdr = cmd.ExecuteReader();

                    ddlCourse.DataSource = rdr;
                    ddlCourse.DataTextField = "CourseName";
                    ddlCourse.DataValueField = "ID";
                    ddlCourse.DataBind();
                    con.Close();
                }

                ddlCourse.Items.Insert(0, new ListItem("-- Select Course --", "0"));
            }
            else
            {
                ddlCourse.Items.Insert(0, new ListItem("-- Select Course --", "0"));
                lblNoCentres.Text = "Please select a valid project.";
                lblNoCentres.Visible = true;
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    //protected void chkAllCourses_CheckedChanged(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        if (chkAllCourses.Checked)
    //        {
    //            // When "Select All Courses" is checked
    //            ddlCourse.ClearSelection();
    //            ddlCourse.Enabled = false;

    //            //  Optionally load all centres across all courses for the selected project
    //            if (ddlProject.SelectedValue != "0" )
    //            {
    //                LoadCentres(Convert.ToInt32(ddlProject.SelectedValue), -99); // -99 = all courses
    //            }
    //        }
    //        else
    //        {
    //            ddlCourse.Enabled = true;
    //            rptCentres.DataSource = null;
    //            rptCentres.DataBind();
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message);
    //    }
    //}


    protected void chkAllCourses_CheckedChanged(object sender, EventArgs e)
    {
        try
        {
            if (chkAllCourses.Checked)
            {
                // When "Select All Courses" is checked
                ddlCourse.ClearSelection();
                ddlCourse.Enabled = false;

                //  ADD THIS: Store all course IDs in HiddenField
                hfAllCourses.Value = string.Join(",",
                    ddlCourse.Items.Cast<ListItem>()
                        .Where(i => i.Value != "0")
                        .Select(i => i.Value));

                // Optionally load all centres across all courses for the selected project
                if (ddlProject.SelectedValue != "0")
                {
                    LoadCentres(Convert.ToInt32(ddlProject.SelectedValue), -99); // -99 = all courses
                }
            }
            else
            {
                ddlCourse.Enabled = true;

                //   Reset hidden field
                hfAllCourses.Value = "";

                rptCentres.DataSource = null;
                rptCentres.DataBind();
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }



    protected void ddlCourse_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            rptCentres.DataSource = null;
            rptCentres.DataBind();

            if (ddlCourse.SelectedValue != "0")
            {
                int projectId = Convert.ToInt32(ddlProject.SelectedValue);
                int courseId = Convert.ToInt32(ddlCourse.SelectedValue);
                LoadCentres(projectId, courseId);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }



    private void LoadCentres(int projectId, int courseId)
    {
        string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;

        using (SqlConnection con = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("nfillCentresByProjectCourse", con))
        {
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.Add("@project_id", SqlDbType.Int).Value = projectId;

            // If courseId = -99 → All courses 
            if (courseId == -99)
                cmd.Parameters.Add("@course_id", SqlDbType.Int).Value = -99;
            else
                cmd.Parameters.Add("@course_id", SqlDbType.Int).Value = courseId;

            con.Open();
            SqlDataReader rdr = cmd.ExecuteReader();

            rptCentres.DataSource = rdr;
            rptCentres.DataBind();
        }
    }



    protected void btnSelectAllCentres_Click(object sender, EventArgs e)
    {
        foreach (RepeaterItem item in rptCentres.Items)
        {
            CheckBox chk = item.FindControl("chkCentre") as CheckBox;
            if (chk != null)
                chk.Checked = true;
        }
    }

    protected void btnDeselectAllCentres_Click(object sender, EventArgs e)
    {
        foreach (RepeaterItem item in rptCentres.Items)
        {
            CheckBox chk = item.FindControl("chkCentre") as CheckBox;
            if (chk != null)
                chk.Checked = false;
        }
    }



    protected void gvMain_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        try
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                // Set serial number considering paging
                e.Row.Cells[0].Text = ((e.Row.RowIndex + 1) +
                    (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex)).ToString();

                // Action image binding
                Image imgAction = (Image)e.Row.FindControl("imgAction");
                if (imgAction != null)
                    imgAction.ID = "imgAction_" + gvMain.DataKeys[e.Row.RowIndex].Values[0].ToString();

                // Checkbox binding
                CheckBox chk = (CheckBox)e.Row.FindControl("chk");
                if (chk != null)
                    chk.ID = "chk_" + gvMain.DataKeys[e.Row.RowIndex].Values[0].ToString();


                object effToObj = DataBinder.Eval(e.Row.DataItem, "EffectiveTo");

                if (effToObj != null && effToObj != DBNull.Value)
                {
                    DateTime effectiveTo;

                    if (DateTime.TryParse(effToObj.ToString(), out effectiveTo))
                    {
                        if (effectiveTo.Date < DateTime.Now.Date) // expired
                        {
                            e.Row.ForeColor = System.Drawing.Color.Gray;

                            // Disable clicking of row
                            e.Row.Attributes["onclick"] =
                                "alert('This record has expired and cannot be Updated.'); return false;";

                            // Disable hyperlink navigation inside this row
                            foreach (TableCell cell in e.Row.Cells)
                            {
                                //foreach (Control c in cell.Controls)
                                foreach (System.Web.UI.Control c in cell.Controls)

                                {
                                    // compatible cast instead of pattern matching
                                    HyperLink link = c as HyperLink;

                                    if (link != null)
                                    {
                                        link.NavigateUrl = "";
                                        link.ForeColor = System.Drawing.Color.Gray;
                                    }
                                }
                            }
                        }
                    }
                }


            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    protected void ToggleViewMode_Changed(object sender, EventArgs e)
    {
        if (btnMode.ViewMode == ToggleView.Mode.New)
        {
            //if (!UserManager.HasRight(currentRoleId, enmRight.New))
            //{

            //    ShowAlert("Sorry! You don't have rights to add new record.", true);
            //    return;
            //}
            //BreadCrumb2.Render();
            btnMode.ViewMode = ToggleView.Mode.List;
            mltvTab.ActiveViewIndex = 1;
            pnlFilter.Visible = false;
            ucSearchBar.Visible = false;
            //Change the heading text as required
            lblHeading.Text = "Batch Size";
            //Updating Breadcrumb
            //Educa1.AddNewBreadCrumbItem(new BreadCrumbItem("New Exam Centre", "#", ""));

            BreadCrumb3.AddNewBreadCrumbItem(new BreadCrumbItem("New batch Size Allotment", "#", ""));
        }

        else
        {
            Response.Redirect("CentreWiseBatchSize.aspx", true);
        }
    }
   

    protected void BindGridView()
    {
        try
        {
            string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;

            string searchString = ucSearchBar.SearchText.Trim().ToUpper();
            string sortOrder = ViewState["SortOrder"] != null ? ViewState["SortOrder"].ToString() : "ASC";
            string sortField = ViewState["SortField"] != null ? ViewState["SortField"].ToString() : "ID";

            // default sorting safeguard
            if (string.IsNullOrEmpty(sortField)) sortField = "ID";
            if (string.IsNullOrEmpty(sortOrder)) sortOrder = "ASC";

            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("CentreWiseBatch_Display", con)) // stored procedure
            {
                cmd.CommandType = CommandType.StoredProcedure;
                //cmd.Parameters.AddWithValue("@EntityID", Convert.ToInt64(Session["EntityID"]));



                con.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            // Apply filter panel selections
            if (ddlFilterProject != null && ddlFilterCourse != null)
            {
                DataView dv = dt.DefaultView;
                string filterExp = "1=1";

                // Project filter
                if (ddlFilterProject.SelectedValue != "0" && ddlFilterProject.SelectedValue != "")
                    filterExp += " AND ProjectID = " + ddlFilterProject.SelectedValue;

                // Course filter
                if (ddlFilterCourse.SelectedValue != "0" && ddlFilterCourse.SelectedValue != "")
                    filterExp += " AND CourseID = " + ddlFilterCourse.SelectedValue;

                //centre filter
                if (ddlFilterCentre.SelectedValue != "0" && ddlFilterCentre.SelectedValue != "")
                    filterExp += " AND CentreID = " + ddlFilterCentre.SelectedValue;


                dv.RowFilter = filterExp;
                dt = dv.ToTable();
            }



            if (!string.IsNullOrEmpty(searchString))
            {
                var dv = dt.DefaultView;
                dv.RowFilter = "ProjectName LIKE '%" + searchString + "%' OR " +
                               "CourseName LIKE '%" + searchString + "%'";
                dt = dv.ToTable();
            }


            //  Sorting 
            string sortExpression = sortField + " " + sortOrder;
            dt.DefaultView.Sort = sortExpression;
            dt = dt.DefaultView.ToTable();

            //  Serial Number Column 
            if (!dt.Columns.Contains("SNo"))
            {
                dt.Columns.Add("SNo", typeof(int));
            }

            int pageSize = PagingBar1.CurrentPageSize;
            int pageIndex = PagingBar1.CurrentPageIndex;
            DataTable dtPaged;

            if (pageSize == 0) // all selected
            {
                dtPaged = dt.Copy();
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

            //  Paging Bar and Grid Binding 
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




    //protected void ShowEditMode()
    //{
    //    try
    //    {
    //        btnMode.ViewMode = ToggleView.Mode.List;
    //        mltvTab.ActiveViewIndex = 1;
    //        pnlFilter.Visible = false;
    //        ucSearchBar.Visible = false;
    //        btnSave.Text = "Update";
    //        lblHeading.Text = "Edit Batch Size";

    //        string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
    //        using (SqlConnection con = new SqlConnection(connStr))
    //        using (SqlCommand cmd = new SqlCommand("Get_FacultyCourse_for_update", con))
    //        {
    //            cmd.CommandType = CommandType.StoredProcedure;
    //            cmd.Parameters.AddWithValue("@ID", Convert.ToInt32(Request.QueryString["Key"]));

    //            con.Open();
    //            SqlDataReader dr = cmd.ExecuteReader();
    //            if (dr.Read())
    //            {
    //                // Preselect Faculty
    //                if (ddlProject.Items.FindByValue(dr["FacultyId"].ToString()) != null)
    //                    ddlProject.SelectedValue = dr["FacultyId"].ToString();

    //                // Preselect Course
    //                //if (ddlCourse.Items.FindByValue(dr["CourseId"].ToString()) != null)
    //                //{
    //                //    ddlCourse.SelectedValue = dr["CourseId"].ToString();
    //                //    BindModule(Convert.ToInt32(dr["CourseId"]));
    //                //}

    //                // Preselect Module
    //                //if (ddlModule.Items.FindByValue(dr["ModuleId"].ToString()) != null)
    //                //    ddlModule.SelectedValue = dr["ModuleId"].ToString();

    //                // Dates
    //                txtEffectiveFrom.Text = Convert.ToDateTime(dr["EffectiveFrom"]).ToString("yyyy-MM-dd");
    //                //txtEffectiveTo.Text = Convert.ToDateTime(dr["EffectiveTo"]).ToString("yyyy-MM-dd");
    //                txtEffectiveTo.Text = dr["EffectiveTo"] != DBNull.Value
    //? Convert.ToDateTime(dr["EffectiveTo"]).ToString("yyyy-MM-dd")
    //: string.Empty;
    //            }

    //            // Disable fields AFTER data is bound
    //            ddlProject.Enabled = false;
    //            ddlCourse.Enabled = false;
    //           // ddlModule.Enabled = false;
    //            txtEffectiveFrom.Enabled = false;

    //            // Breadcrumb
    //            BreadCrumb3.AddNewBreadCrumbItem(
    //                new BreadCrumbItem(ddlProject.SelectedItem.Text, "#", "")
    //            );
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message, true);
    //    }
    //}


    protected void ShowEditMode()
    {
        try
        {
            btnMode.ViewMode = ToggleView.Mode.List;
            mltvTab.ActiveViewIndex = 1;
            pnlFilter.Visible = false;
            ucSearchBar.Visible = false;

            btnSave.Text = "Update";
            lblHeading.Text = "Edit Batch Size";

            string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("Get_BatchSize_for_update", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ID", Convert.ToInt32(Request.QueryString["Key"]));

                DataTable dt = new DataTable();
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);

                if (dt.Rows.Count == 0)
                {
                    ShowAlert("No record found.", true);
                    return;
                }

                DataRow dr = dt.Rows[0];

                // Project
                if ((dr["projectID"].ToString()) != null)
                    ddlProject.SelectedValue = dr["projectID"].ToString();


                // Course
                BindDdlCourse();
                if ((dr["CourseId"].ToString()) != null)
                    ddlCourse.SelectedValue = dr["CourseId"].ToString();

                // Bind record into repeater
                rptCentres.DataSource = dt;
                rptCentres.DataBind();

                // Dates
                txtEffectiveFrom.Text = Convert
                    .ToDateTime(dr["EffectiveFrom"])
                    .ToString("yyyy-MM-dd");

                txtEffectiveTo.Text = dr["EffectiveTo"] != DBNull.Value
                    ? Convert.ToDateTime(dr["EffectiveTo"]).ToString("yyyy-MM-dd")
                    : string.Empty;

                // Disable fields
                ddlProject.Enabled = false;
                ddlCourse.Enabled = false;
                txtEffectiveFrom.Enabled = false;
                // Disable the checkbox for Select All Courses
                chkAllCourses.Enabled = false;


                // Disable repeater controls
                foreach (RepeaterItem item in rptCentres.Items)
                {
                    CheckBox chk = (CheckBox)item.FindControl("chkCentre");
                    TextBox txt = (TextBox)item.FindControl("txtStudentCount");

                    chk.Checked = true;
                    chk.Enabled = false;
                    txt.Enabled = false;
                }
                chkAllCourses.Enabled = false;
                btnSelectAllCentres.Visible = false;
                btnDeselectAllCentres.Visible = false;
                btnFillBatchSizeForAll.Visible = false;

                BreadCrumb3.AddNewBreadCrumbItem(
                    new BreadCrumbItem(ddlProject.SelectedItem.Text, "#", "")
                );
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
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


    protected void ResetFilterPanel(object sender, EventArgs e)
    {
        try
        {
            ddlFilterProject.SelectedValue = "0"; //Reset Project
            ddlFilterCourse.SelectedValue = "0";  // Reset course
            ddlFilterCentre.SelectedValue = "0"; //Reset Centre
            PagingBar1.CurrentPageIndex = 0;
            gvMain.PageIndex = PagingBar1.CurrentPageIndex;
            BindGridView();   // Refresh after reset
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


    protected void AllyFilter(object sender, EventArgs e)
    {
        try
        {
            PagingBar1.CurrentPageIndex = 0;
            gvMain.PageIndex = PagingBar1.CurrentPageIndex;
            BindGridView();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);


        }
    }

    private void BindFilterCourse()
    {
        try
        {
            string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connStr))


            using (SqlCommand cmd = new SqlCommand("getCourses", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                //cmd.Parameters.AddWithValue("@EntityID", entityID);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                ddlFilterCourse.DataSource = dr;
                ddlFilterCourse.DataTextField = "CourseName";
                ddlFilterCourse.DataValueField = "ID";
                ddlFilterCourse.DataBind();
                ddlFilterCourse.Items.Insert(0, new ListItem("-- All Courses --", "0"));
            }
        }
        catch (Exception ex)
        {
            ShowAlert("Error loading courses: " + ex.Message, true);
        }
    }


    private void BindFilterCentre()
    {
        try
        {
            string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connStr))


            using (SqlCommand cmd = new SqlCommand("getAllNIELITCentres", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                //cmd.Parameters.AddWithValue("@EntityID", entityID);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                ddlFilterCentre.DataSource = dr;
                ddlFilterCentre.DataTextField = "CentreName";
                ddlFilterCentre.DataValueField = "CentreId";
                ddlFilterCentre.DataBind();
                ddlFilterCentre.Items.Insert(0, new ListItem("-- All Centres --", "0"));
            }
        }
        catch (Exception ex)
        {
            ShowAlert("Error loading Centres: " + ex.Message, true);
        }
    }





    protected void btnSave_Click(object sender, EventArgs e)
    {
        try
        {


            string connStr = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
            Int64 enterBy = Convert.ToInt64(Session["UserID"]);


            if (ddlProject.SelectedIndex == 0 || string.IsNullOrEmpty(ddlProject.SelectedValue))
            {
                ShowAlert("Please select a Project.", true);
                return;
            }

            if (ddlCourse.Enabled)   // Only when course dropdown is enabled
            {
                if (ddlCourse.SelectedIndex == 0 || string.IsNullOrEmpty(ddlCourse.SelectedValue))
                {
                    ShowAlert("Please select a Course.", true);
                    return;
                }
            }

            bool centreSelected = false;
            foreach (RepeaterItem item in rptCentres.Items)
            {
                CheckBox chkCentre = (CheckBox)item.FindControl("chkCentre");
                if (chkCentre != null && chkCentre.Checked)
                {
                    centreSelected = true;
                    break;
                }
            }

            if (!centreSelected)
            {
                ShowAlert("Please select at least one Centre.", true);
                return;
            }

            DateTime effFrom, effTo;

            if (!DateTime.TryParse(txtEffectiveFrom.Text.Trim(), out effFrom))
            {
                ShowAlert("Please enter a valid Effective From date.", true);
                return;
            }

            bool hasEffTo = DateTime.TryParse(txtEffectiveTo.Text.Trim(), out effTo);

            if (hasEffTo && effTo <= effFrom)
            {
                ShowAlert("Effective To date must be greater than Effective From date.", true);
                return;
            }
            var message = "";
            Int16? count = 0;

            using (SqlConnection con = new SqlConnection(connStr))
            {
                con.Open();

                
                //string selectedCourseId = ddlCourse.Enabled ? ddlCourse.SelectedValue : "-99";
                
                foreach (RepeaterItem item in rptCentres.Items)
                {
                    CheckBox chkCentre = (CheckBox)item.FindControl("chkCentre");
                    TextBox txtStudentCount = (TextBox)item.FindControl("txtStudentCount");
                    HiddenField hdnCentreID = (HiddenField)item.FindControl("hdnCentreID");

                    if (chkCentre != null && chkCentre.Checked)
                    {
                        //int centreID = Convert.ToInt32(hdnCentreID.Value);
                        //int studentCount = 0;
                        //int.TryParse(txtStudentCount.Text.Trim(), out studentCount);

                        int centreID = Convert.ToInt32(hdnCentreID.Value);
                        string value = txtStudentCount.Text.Trim();
                        int studentCount;

                        if (
                            string.IsNullOrEmpty(value) ||          // empty
                            !int.TryParse(value, out studentCount) || // not integer
                            studentCount <= 0                       // zero or negative
                        )

                        {
                            ShowAlert("Please enter a valid Student Count for selected Centre(s).", true);
                            return;
                        }


                        using (SqlCommand cmd = new SqlCommand("Fill_batchSize", con))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;

                            if (string.IsNullOrEmpty(Request.QueryString["Key"]))
                                cmd.Parameters.Add("@Action", SqlDbType.NVarChar, 10).Value = "Insert";
                            else
                            {
                                cmd.Parameters.Add("@Action", SqlDbType.NVarChar, 10).Value = "Update";
                                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = Convert.ToInt32(Request.QueryString["Key"]);
                            }

                            cmd.Parameters.AddWithValue("@ProjectId", ddlProject.SelectedValue);


                            //cmd.Parameters.AddWithValue("@CourseId", selectedCourseId);


                            string rowCourseID = ((HiddenField)item.FindControl("hdnCourseID")).Value;

                            cmd.Parameters.AddWithValue("@CourseId", rowCourseID);


                            cmd.Parameters.AddWithValue("@CentreId", centreID);
                            cmd.Parameters.AddWithValue("@BatchSize", studentCount);
                            cmd.Parameters.AddWithValue("@EffectiveFrom", SqlDbType.Date).Value = effFrom;

                            // OUTPUT parameter
                            SqlParameter outputParam = new SqlParameter("@Message", SqlDbType.Int);
                            outputParam.Direction = ParameterDirection.Output;
                            cmd.Parameters.Add(outputParam);

                            if (hasEffTo)
                                cmd.Parameters.Add("@EffectiveTo", SqlDbType.Date).Value = effTo;
                            else
                                cmd.Parameters.Add("@EffectiveTo", SqlDbType.Date).Value = DBNull.Value;

                            cmd.Parameters.Add("@enterBy", SqlDbType.BigInt).Value = enterBy;

                            cmd.ExecuteNonQuery();

                            //if (Convert.ToInt16(outputParam.Value) == 1)
                            if (outputParam.Value != DBNull.Value && Convert.ToInt16(outputParam.Value) == 1)
                            {
                                count += 1;
                            }

                        }
                        
                    }
                }
            }
            if (count == 0)
            {
                message = "New Batch Data saved successfully.";
            }
            else
            {
                message = "Batch Size for Project-Centre which has already been defined will not be updated. Only New Records will be inserted. ";

            }

            string msg = string.IsNullOrEmpty(Request.QueryString["Key"])
                    ? message
                    : "Batch Size updated successfully.";

            Session["FlashMessage"] = msg;
            Response.Redirect("CentreWiseBatchSize.aspx", true);
        }
        catch (Exception ex)
        {
            ShowAlert("Error while saving: " + ex.Message, true);
        }
    }


    protected void btnCancel_Click(object sender, EventArgs e)
    {
        try
        {
            Response.Redirect("CentreWiseBatchSize.aspx");
        }
        catch (Exception ex)
        {
            ShowAlert("Error while cancelling: " + ex.Message, true);
        }
    }


    //protected void btnFillBatchSizeForAll_Click(object sender, EventArgs e)
    //{

    //}
}

