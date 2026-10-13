using System;
using System.Data;
using System.Linq;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.html.simpleparser;
using System.Web;
using System.Collections.Generic;
using System.Data.Objects;
using System.Data.OleDb;
using System.IO;
using EConnect.Utils.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Security.Cryptography;

public partial class HO_Rpt_MISReportConsolidated : BasePage
{
    string cs = ConfigurationManager.ConnectionStrings["NIELITMISContext"].ConnectionString;
    Int32 currentRoleId = 0;
    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {

            if (!IsSessionAlive())
            {
                Response.Redirect("~/index.aspx");
            }

            currentRoleId = Convert.ToInt32(Session["RoleID"]);

            if (!UserManager.HasRight(currentRoleId, enmRight.View, "HO/Rpt/MISReportConsolidated.aspx"))
            {
                //Testing
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
            }
            if (!IsPostBack)
            {
                LoadProjects();
                loadCategory();
                loadGender();
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void LoadProjects()
    {
        try   
        {
            using (SqlConnection con = new SqlConnection(cs))
            using (SqlCommand cmd = new SqlCommand("nfillprojectsforConsolidatedReport", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                SqlDataReader rdr = cmd.ExecuteReader();
                ddlProjects.DataSource = rdr;
                ddlProjects.DataTextField = "projectName";
                ddlProjects.DataValueField = "ID";
                ddlProjects.DataBind();
                con.Close();
            }

            //ddlProjects.Items.Insert(0, new System.Web.UI.WebControls.ListItem("--Select Project--", "-1"));
            //ddlProjects.Items.Insert(1, new System.Web.UI.WebControls.ListItem("Select All", "0"));

            ddlProjects.Items.Insert(0, new System.Web.UI.WebControls.ListItem("--Select Project--", "0"));
            ddlProjects.Items.Insert(1, new System.Web.UI.WebControls.ListItem("All Projects", "-1"));
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    private void loadCategory()
    {
        try
        {
            using (SqlConnection con = new SqlConnection(cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetCategory", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                SqlDataReader rdr = cmd.ExecuteReader();
                ddlCategory.DataSource = rdr;
                ddlCategory.DataTextField = "code";
                ddlCategory.DataValueField = "id";
                ddlCategory.DataBind();
                con.Close();
            }



            ddlCategory.Items.Insert(0, new System.Web.UI.WebControls.ListItem("--Select Cast Category--", "0"));
            ddlCategory.Items.Insert(1, new System.Web.UI.WebControls.ListItem("All Category", "-1"));
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }


    private void loadGender()
    {
        try
        {
            using (SqlConnection con = new SqlConnection(cs))
            using (SqlCommand cmd = new SqlCommand("nfillGender", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                SqlDataReader rdr = cmd.ExecuteReader();
                ddlGender.DataSource = rdr;
                ddlGender.DataTextField = "name";
                ddlGender.DataValueField = "id";
                ddlGender.DataBind();
                con.Close();
            }



            ddlGender.Items.Insert(0, new System.Web.UI.WebControls.ListItem("--Select Gender--", "0"));
            ddlGender.Items.Insert(1, new System.Web.UI.WebControls.ListItem("All Gender", "-1"));
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }


    protected void ddlProjects_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            chkCentres.Items.Clear();
            lblNoCentres.Visible = false;

            if (ddlProjects.SelectedValue == "-1")
            {
                // Load centres for ALL projects
                using (SqlConnection con = new SqlConnection(cs))
                using (SqlCommand cmd = new SqlCommand("nfillCentresforConsolidatedReport", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    // cmd.Parameters.Add("@project_id", SqlDbType.Int).Value = DBNull.Value; // or special handling in SP

                    con.Open();
                    SqlDataReader rdr = cmd.ExecuteReader();
                    chkCentres.DataSource = rdr;
                    chkCentres.DataTextField = "Name";
                    chkCentres.DataValueField = "ID";
                    chkCentres.DataBind();
                    con.Close();
                }
            }
            else if (ddlProjects.SelectedValue != "0")
            {
                using (SqlConnection con = new SqlConnection(cs))
                using (SqlCommand cmd = new SqlCommand("nfillCentres", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@project_id", SqlDbType.Int).Value = Convert.ToInt32(ddlProjects.SelectedValue);

                    con.Open();

                    SqlDataReader rdr = cmd.ExecuteReader();
                    chkCentres.DataSource = rdr;
                    chkCentres.DataTextField = "Name";
                    chkCentres.DataValueField = "ID";
                    chkCentres.DataBind();
                    con.Close();
                }
                if (chkCentres.Items.Count == 0)
                {
                    lblNoCentres.Text = "No centres found for the selected project.";
                    lblNoCentres.Visible = true;
                }
            }
            btnToggleSelect.Text = "Select All";
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }


    protected void chkCentres_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            chkDistricts.Items.Clear();
            lblNoDistricts.Visible = false;

            List<int> selectedCentreIds = new List<int>();

            // Collect selected centre IDs
            foreach (System.Web.UI.WebControls.ListItem item in chkCentres.Items)
            {
                if (item.Selected)
                    selectedCentreIds.Add(Convert.ToInt32(item.Value));
            }

            if (selectedCentreIds.Count > 0)
            {
                using (SqlConnection con = new SqlConnection(cs))
                using (SqlCommand cmd = new SqlCommand("nfillDistrictsByCentres", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    // Always send selected centre IDs (comma-separated)
                    cmd.Parameters.Add("@centreIds", SqlDbType.VarChar).Value = string.Join(",", selectedCentreIds);

                    con.Open();
                    SqlDataReader rdr = cmd.ExecuteReader();
                    chkDistricts.DataSource = rdr;
                    chkDistricts.DataTextField = "Name"; // SP returns Name
                    chkDistricts.DataValueField = "ID";  // SP returns ID
                    chkDistricts.DataBind();
                    con.Close();
                }

                if (chkDistricts.Items.Count == 0)
                {
                    lblNoDistricts.Text = "No districts found for selected centres.";
                    lblNoDistricts.Visible = true;
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }



    protected void btnToggleSelect_Click(object sender, EventArgs e)
    {
        try
        {
            bool selectAll = btnToggleSelect.Text == "Select All";

            // Toggle selection for all centres
            foreach (System.Web.UI.WebControls.ListItem item in chkCentres.Items)
            {
                item.Selected = selectAll;
            }

            btnToggleSelect.Text = selectAll ? "Deselect All" : "Select All";

            // Reload districts based on current selection
            chkCentres_SelectedIndexChanged(null, null);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }


    protected void btnToggleDistricts_Click(object sender, EventArgs e)
    {
        try
        { 
        bool selectAll = btnToggleDistricts.Text == "Select All";
        foreach (System.Web.UI.WebControls.ListItem item in chkDistricts.Items)
        {
            item.Selected = selectAll;
        }
        btnToggleDistricts.Text = selectAll ? "Deselect All" : "Select All";

        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }



    //protected void btnShowData_Click(object sender, EventArgs e)
    //{
    //    try
    //    {

    //        if (ddlProjects.SelectedValue == "0")
    //        {
    //            ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please select a project.');", true);
    //            return;
    //        }

    //        // Collect selected centres
    //        StringBuilder selectedCentres = new StringBuilder();
    //        foreach (System.Web.UI.WebControls.ListItem item in chkCentres.Items)
    //        {
    //            if (item.Selected)
    //            {
    //                if (selectedCentres.Length > 0)
    //                    selectedCentres.Append(",");
    //                selectedCentres.Append(item.Value);
    //            }
    //        }

    //        if (selectedCentres.Length == 0)
    //        {
    //            ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please select at least one centre.');", true);
    //            return;
    //        }

    //        //ShowAlert("CentreIDs param: " + selectedCentres.ToString());

    //        using (SqlConnection con = new SqlConnection(cs))
    //        using (SqlCommand cmd = new SqlCommand("getMIS_StudentdataforProjects", con))
    //        {
    //            cmd.CommandType = CommandType.StoredProcedure;
    //            cmd.Parameters.Add("@project_id", SqlDbType.Int).Value = Convert.ToInt32(ddlProjects.SelectedValue);

    //            DateTime start, end;

    //            if (DateTime.TryParse(txtStartDate.Text, out start))
    //                cmd.Parameters.Add("@batch_start", SqlDbType.Date).Value = start;
    //            else
    //                cmd.Parameters.Add("@batch_start", SqlDbType.Date).Value = DBNull.Value;

    //            if (DateTime.TryParse(txtEndDate.Text, out end))
    //                cmd.Parameters.Add("@batch_end", SqlDbType.Date).Value = end;
    //            else
    //                cmd.Parameters.Add("@batch_end", SqlDbType.Date).Value = DBNull.Value;
    //            cmd.Parameters.Add("@CentreIDs", SqlDbType.NVarChar).Value = selectedCentres.ToString();

    //            SqlDataAdapter da = new SqlDataAdapter(cmd);
    //            DataTable dt = new DataTable();
    //            da.Fill(dt);

    //            gvReport.DataSource = dt;
    //            gvReport.DataBind();
    //            gvReport.Style["display"] = "none";


    //            //btnExportExcel.Visible = dt.Rows.Count > 0;
    //            //btnExportPDF.Visible = dt.Rows.Count > 0;


    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message);
    //    }
    //}


    protected void btnShowData_Click(object sender, EventArgs e)
    {
        try
        {
            if (ddlProjects.SelectedValue == "0")
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please select a project.');", true);
                return;
            }

            // Collect selected centres
            StringBuilder selectedCentres = new StringBuilder();
            foreach (System.Web.UI.WebControls.ListItem item in chkCentres.Items)
            {
                if (item.Selected)
                {
                    if (selectedCentres.Length > 0)
                        selectedCentres.Append(",");
                    selectedCentres.Append(item.Value);
                }
            }

            if (selectedCentres.Length == 0)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please select at least one centre.');", true);
                return;
            }

            // Collect selected districts
            StringBuilder selectedDistricts = new StringBuilder();
            foreach (System.Web.UI.WebControls.ListItem item in chkDistricts.Items)
            {
                if (item.Selected)
                {
                    if (selectedDistricts.Length > 0)
                        selectedDistricts.Append(",");
                    selectedDistricts.Append(item.Value);
                }
            }
            if (selectedDistricts.Length == 0)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please select at least one District.');", true);
                return;
            }

            if (ddlGender.SelectedIndex == 0)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please select Gender.');", true);
                return;
            }


            int genderId;
            if (!int.TryParse(ddlGender.SelectedValue, out genderId))
                genderId = -1;


            if (ddlCategory.SelectedIndex == 0)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please select Category.');", true);
                return;
            }

            int casteId;
            if (!int.TryParse(ddlCategory.SelectedValue, out casteId))
                casteId = -1;

            DateTime start;
            if (string.IsNullOrWhiteSpace(txtStartDate.Text) || !DateTime.TryParse(txtStartDate.Text, out start))
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please enter a valid Start Date.');", true);
                return;
            }

            DateTime end;
            if (string.IsNullOrWhiteSpace(txtEndDate.Text) || !DateTime.TryParse(txtEndDate.Text, out end))
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('Please enter a valid End Date.');", true);
                return;
            }

            if (end < start)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('End Date cannot be earlier than Start Date.');", true);
                return;
            }


            using (SqlConnection con = new SqlConnection(cs))
            using (SqlCommand cmd = new SqlCommand("getMIS_ConsolidatedReport", con))      
            {
               
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 300;
                cmd.Parameters.Add("@project_id", SqlDbType.Int).Value = Convert.ToInt32(ddlProjects.SelectedValue);

               
                if (DateTime.TryParse(txtStartDate.Text, out start))
                    cmd.Parameters.Add("@batch_start", SqlDbType.Date).Value = start;
                else
                    cmd.Parameters.Add("@batch_start", SqlDbType.Date).Value = DBNull.Value;

                if (DateTime.TryParse(txtEndDate.Text, out end))
                    cmd.Parameters.Add("@batch_end", SqlDbType.Date).Value = end;
                else
                    cmd.Parameters.Add("@batch_end", SqlDbType.Date).Value = DBNull.Value;

                cmd.Parameters.Add("@CentreIDs", SqlDbType.NVarChar).Value = selectedCentres.ToString();
                cmd.Parameters.Add("@Gender", SqlDbType.Int).Value = genderId; // new parameter
                cmd.Parameters.Add("@CastCategory", SqlDbType.Int).Value = casteId; // new parameter
                //cmd.Parameters.Add("@DistrictIDs", SqlDbType.NVarChar).Value = selectedDistricts.ToString();
                cmd.Parameters.Add("@DistrictIDs", SqlDbType.NVarChar).Value =
    string.IsNullOrWhiteSpace(selectedDistricts.ToString()) ? (object)DBNull.Value : selectedDistricts.ToString();


                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.SelectCommand.CommandTimeout = 300;
                DataTable dt = new DataTable();
                da.Fill(dt);

                gvReport.DataSource = dt;
                gvReport.DataBind();
                gvReport.Style["display"] = "none";

                // Optionally enable export buttons if data exists
                // btnExportExcel.Visible = dt.Rows.Count > 0;
                // btnExportPDF.Visible = dt.Rows.Count > 0;
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }




    protected void btnExportExcel_Click(object sender, EventArgs e)
    {
        try
        {
            gvReport.AllowPaging = false;
            btnShowData_Click(null, null);

            if (gvReport.Rows.Count == 0)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('No data available to export.');", true);
                return;
            }


            Response.ClearContent();
            Response.Buffer = true;
            Response.AddHeader("content-disposition", "attachment;filename=StudentReport..xls");
            Response.ContentType = "application/vnd.ms-excel";
            Response.Charset = "";

            using (System.IO.StringWriter sw = new System.IO.StringWriter())
            {
                using (System.Web.UI.HtmlTextWriter hw = new System.Web.UI.HtmlTextWriter(sw))
                {
			 string startDate = txtStartDate.Text.Trim();
                DateTime dStartDate = Convert.ToDateTime(startDate);
                string endDate = txtEndDate.Text.Trim();
                DateTime dendDate = Convert.ToDateTime(endDate);
                string heading = "<div style='font-weight:bold; font-size:14pt; text-align:center; margin-bottom:10px;'>"
             + "Report from " + dStartDate .ToLongDateString() + " to " + dendDate.ToLongDateString()
             + "</div>";

                gvReport.RenderControl(hw);

                // Combine heading + GridView
                string finalHtml = heading + sw.ToString();


                Response.Write(finalHtml);
                Response.End();
                   /* gvReport.RenderControl(hw);

                    Response.Write(sw.ToString());
                    Response.End();*/
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void btnExportPDF_Click(object sender, EventArgs e)
    {
        try
        {
            // Rebind data before exporting
            gvReport.AllowPaging = false;
            btnShowData_Click(null, null);

            if (gvReport.Rows.Count == 0)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('No data available to export.');", true);
                return;
            }


            Response.ContentType = "application/pdf";
            Response.AddHeader("content-disposition", "attachment;filename=StudentReport.pdf");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // Use A3 landscape instead of A4 (wider page)
            Document pdfDoc = new Document(PageSize.A4.Rotate(), 10f, 10f, 10f, 10f);
            PdfWriter.GetInstance(pdfDoc, Response.OutputStream);
            pdfDoc.Open();
//  Add heading before the table
        string startDate = txtStartDate.Text.Trim();
        DateTime dStartDate = Convert.ToDateTime(startDate);
        string endDate = txtEndDate.Text.Trim();
        DateTime dendDate = Convert.ToDateTime(endDate);
        string headingText = "Report from " + dStartDate.ToLongDateString() + " to " + dendDate.ToLongDateString() + "";

        Font headingFont = FontFactory.GetFont("Arial", 12f, Font.BOLD, BaseColor.BLACK);
        Paragraph heading = new Paragraph(headingText, headingFont);
        heading.Alignment = Element.ALIGN_CENTER;
        heading.SpacingAfter = 15f;  // space before table
        pdfDoc.Add(heading);
            // Create table with same number of columns as GridView
            PdfPTable table = new PdfPTable(gvReport.Columns.Count);
            table.WidthPercentage = 100;
            table.HorizontalAlignment = Element.ALIGN_LEFT;

            float[] widths = Enumerable.Repeat(1f, gvReport.Columns.Count).ToArray();
            table.SetWidths(widths);

            Font font = FontFactory.GetFont("Arial", 6f, Font.NORMAL, BaseColor.BLACK);

            foreach (System.Web.UI.WebControls.DataControlField col in gvReport.Columns)
            {
                PdfPCell cell = new PdfPCell(new Phrase(HttpUtility.HtmlDecode(col.HeaderText), font));
                cell.BackgroundColor = BaseColor.LIGHT_GRAY;
                cell.HorizontalAlignment = Element.ALIGN_CENTER;
                table.AddCell(cell);
            }

            foreach (System.Web.UI.WebControls.GridViewRow row in gvReport.Rows)
            {
                foreach (System.Web.UI.WebControls.TableCell gridViewCell in row.Cells)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(HttpUtility.HtmlDecode(gridViewCell.Text), font));
                    cell.HorizontalAlignment = Element.ALIGN_LEFT;
                    table.AddCell(cell);
                }
            }

            pdfDoc.Add(table);
            pdfDoc.Close();
            Response.End();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    public override void VerifyRenderingInServerForm(System.Web.UI.Control control)
    {
        try
        {
            // Required override
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
 
    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        try
        {
            ddlProjects.SelectedIndex = 0;
            chkCentres.Items.Clear();
            chkDistricts.Items.Clear();
            ddlCategory.SelectedIndex = 0;
            ddlGender.SelectedIndex = 0;
            txtStartDate.Text = string.Empty;
            txtEndDate.Text = string.Empty;
            gvReport.DataSource = null;

            gvReport.DataBind();

            gvReport.Visible = false;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
}
