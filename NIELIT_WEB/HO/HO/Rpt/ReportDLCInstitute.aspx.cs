using DocumentFormat.OpenXml.Spreadsheet;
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

public partial class HO_Rpt_ReportDLCInstitute : System.Web.UI.Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        Response.CacheControl = "no-cache";
        Response.AddHeader("Pragma", "no-cache");
        Response.Expires = -15000;     

    }

    protected DataTable GetData()
    {
        DataTable dt = new DataTable();
        string connectionstring = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
        using (SqlConnection con = new SqlConnection(connectionstring))
        {
            using (SqlCommand cmd = new SqlCommand("sp_GetCCCMaster", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 20000;
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }

            }
        }
        // Add S.No column
        if (!dt.Columns.Contains("S.No"))
        {
            dt.Columns.Add("S.No", typeof(int));
            dt.Columns["S.No"].SetOrdinal(0);
        }

        for (int i = 0; i < dt.Rows.Count; i++)
        {
            dt.Rows[i]["S.No"] = i + 1;
        }
        // Apply search filter
        string searchString = ucSearchBar.SearchText.Trim().ToUpper();
        
        if (!string.IsNullOrEmpty(searchString))
        {
            var dv = dt.DefaultView;
            dv.RowFilter = "CCC_No LIKE '%" + searchString + "%' " +                          
                           "OR CITY LIKE '%" + searchString + "%'";
            dt = dv.ToTable();
        }

        return dt;
    }  

    public void BindGrid()
    {
        btnshowdata.Visible = false;
        btnexport.Visible = true;

        DataTable dt = GetData();
       
        PagingBar1.Bind(dataSource: dt, sourceGridView: ref grdemployee);

        uPnlGrid.Update();
        uPnlNavigation.Update();

        btnexport.Visible = dt.Rows.Count > 0;
        if (dt.Rows.Count == 0)
        {
            btnexport.Visible = false;
            lblerrormsg.Text = "No data to export.";
        }
        else
        {
            btnexport.Visible = true;
            lblerrormsg.Text = "";
        }
    }

    protected void SearchBar_ApplySearch(object sender, EventArgs e)
    {
        try
        {
            PagingBar1.CurrentPageIndex = 0;
            grdemployee.PageIndex = PagingBar1.CurrentPageIndex;
        }
        catch (Exception ex)
        {
          //  ShowAlert(ex.Message, true);
        }
    }

    protected void SearchBar_Reset(object sender, EventArgs e)
    {
        try
        {
            PagingBar1.CurrentPageIndex = 0;
            grdemployee.PageIndex = PagingBar1.CurrentPageIndex;
        }
        catch (Exception ex)
        {
          //  ShowAlert(ex.Message, true);
        }
    }

    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            grdemployee.PageIndex = PagingBar1.CurrentPageIndex;
            BindGrid();
        }
        catch (Exception ex)
        {
           // ShowAlert(ex.Message, true);
        }
    }

    public override void VerifyRenderingInServerForm(System.Web.UI.Control control)
    {

    }

    protected void btnexport_Click(object sender, EventArgs e)
    {
        try
        {
            DataTable dt = GetData();

            if (dt.Rows.Count == 0)
            {
                lblerrormsg.Text = "No data to export";
                return;
            }

            GridView grid = new GridView();
            grid.DataSource = dt;
            grid.DataBind();

            Response.Clear();
            Response.Buffer = true;
            Response.Charset = "";

            string fileName = "DLCInstituteData_" + DateTime.Now.ToString("ddMMyyyy") + ".xls";

            Response.ContentType = "application/vnd.ms-excel";
            Response.AddHeader("Content-Disposition", "attachment;filename=" + fileName);

            using (StringWriter sw = new StringWriter())
            {
                using (HtmlTextWriter hw = new HtmlTextWriter(sw))
                {
                    grid.GridLines = GridLines.Both;
                    grid.HeaderStyle.Font.Bold = true;

                    grid.RenderControl(hw);

                    Response.Output.Write(sw.ToString());
                    Response.Flush();
                    Response.End();
                }
            }
        }
        catch (Exception ex)
        {
            lblerrormsg.Text = "Error: " + ex.Message;
            lblerrormsg.ForeColor = System.Drawing.Color.Red;
        }
    }

    protected void btnshowdata_Click(object sender, EventArgs e)
    {
        BindGrid();
    }
}