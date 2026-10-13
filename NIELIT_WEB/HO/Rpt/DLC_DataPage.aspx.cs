using DocumentFormat.OpenXml.Spreadsheet;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class DLC_DataPage : BasePage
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
            using (SqlCommand cmd = new SqlCommand("sp_getDLCdata", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 20000;
                cmd.Parameters.AddWithValue("@CCC_NO", txtccc_no.Text);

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
        return dt;
    }

    public void BindGrid()
    {
        DataTable dt = GetData();
        PagingBar1.Bind(dataSource: dt, sourceGridView: ref grddlcdata);

        uPnlGrid.Update();
        uPnlNavigation.Update();

        btnexport.Visible = dt.Rows.Count > 0;

        grddlcdata.DataSource = dt;
        grddlcdata.DataBind();
       
    }

    protected void btnsearch_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtccc_no.Text))
        {
            lblError.Visible = true;
            lblError.Text = "Please enter CCC Number.";

            grddlcdata.DataSource = null;
            grddlcdata.DataBind();
            return;
        }
        else
        {
            btnexport.Visible = true;
            lblError.Visible = false;
            lblError.Text = "";
        }

        DataTable dt = GetData();
        if (dt.Rows.Count == 0)
        {
            lblError.Visible = true;
            lblError.Text = "No data found for this record.";
            btnexport.Visible = false;
            grddlcdata.DataSource = null;
        }
        else
        {
            lblError.Visible = false;
            grddlcdata.DataSource = dt;
        }
        grddlcdata.DataBind();

    }

    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            grddlcdata.PageIndex = PagingBar1.CurrentPageIndex;
            BindGrid();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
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
                lblError.Text = "No data to export";
                return;
            }

            GridView grid = new GridView();
            grid.DataSource = dt;
            grid.DataBind();

            Response.Clear();
            Response.Buffer = true;
            Response.Charset = "";

            string fileName = "DLCData_" + DateTime.Now.ToString("ddMMyyyy") + ".xls";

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
            lblError.Text = "Error: " + ex.Message;
            lblError.ForeColor = System.Drawing.Color.Red;
        }
    }



}


