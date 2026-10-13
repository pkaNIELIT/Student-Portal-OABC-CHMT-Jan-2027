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

public partial class HO_BookletGenerateDLC : System.Web.UI.Page

{
    private string message = string.Empty;
    DataTable dt = new DataTable();
    protected void Page_Load(object sender, EventArgs e)
    {
        Response.CacheControl = "no-cache";
        Response.AddHeader("Progra", "no-cache");
        Response.Expires = -1500;
        
    }

    //protected DataTable BindDatatable()
    //{
    //    SqlConnection cnn = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext1"].ConnectionString);
    //    EConnect.Connections.SqlCon con = new EConnect.Connections.SqlCon();
    //    cnn.Open(); 
    //   // string connetionString;
    //   // SqlConnection cnn;
    //  //  connetionString = @"Data Source=localhost;Initial Catalog=doeacc_accr;User ID=sa;Password=nielit@12";
    //   // cnn = new SqlConnection(connetionString);
    //    using (SqlCommand cmd = new SqlCommand("select Name,Address1,Address2,Address3,Pin,City,State,Std,Phone1,Phone2,Email,Fax,O_Status,O_Accr,convert(varchar(10),O_Validity,103) as O_Validity,A_Status,A_Accr,convert(varchar(12),A_Validity,103) as A_Validity,B_Status,B_Accr,convert(varchar(12),B_Validity,103) as B_Validity,C_Status,C_Accr,convert(varchar(12),C_Validity,105) as C_Validity,convert(varchar(10),AsOnDate,105) as AsOnDate from [doeacc_accr].dbo.approved_accr"))
    //    {
    //        using (SqlDataAdapter sda = new SqlDataAdapter())
    //        {
    //            cmd.Connection = cnn;
    //            sda.SelectCommand = cmd;
    //            using (DataTable dt = new DataTable())
    //            {
    //                sda.Fill(dt);
    //                return dt;
    //            }
    //        }
    //    }
    //}

    //public override void VerifyRenderingInServerForm(Control control)
    //{
    //    //required to avoid the runtime error "  
    //    //Control 'GridView1' of type 'GridView' must be placed inside a form tag with runat=server."  
    //}  
    //protected void btnUpload_Click(object sender, EventArgs e)
    //{
    //    SqlConnection cnn = new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext1"].ConnectionString);
    //    EConnect.Connections.SqlCon con = new EConnect.Connections.SqlCon();
    //    cnn.Open(); 
    //   // string connetionString;
    //   // SqlConnection cnn;
    //  //  connetionString = @"Data Source=localhost;Initial Catalog=doeacc_accr;User ID=sa;Password=nielit@12";
    //   // cnn = new SqlConnection(connetionString);
    //   // cnn.Open();    
    //    try
    //    {
    //        SqlCommand cmd = new SqlCommand("BookletGeneration", cnn);
    //        cmd.CommandType = CommandType.StoredProcedure;
    //        cmd.Parameters.Add("@pError", SqlDbType.Int, 1);
    //        cmd.Parameters["@pError"].Direction = ParameterDirection.Output;
    //        cmd.ExecuteNonQuery();
    //       //Convert.ToInt16(message)=cmd.Parameters["@pError"].Value;
    //        cnn.Close();


    //    DataTable dt = BindDatatable();
    //    GridView excel = new GridView();
    //    excel.DataSource = dt;
    //    excel.DataBind();  

    //    Response.Clear();
    //    Response.Buffer = true;
    //    Response.ClearContent();
    //    Response.ClearHeaders();
    //    Response.Charset = "";
    //    string FileName = "BookletOABC_" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
    //    StringWriter strwritter = new StringWriter();
    //    HtmlTextWriter htmltextwrtter = new HtmlTextWriter(strwritter);
    //    Response.Cache.SetCacheability(HttpCacheability.NoCache);
    //    Response.ContentType = "application/vnd.ms-excel";
    //    Response.AddHeader("Content-Disposition", "attachment;filename=" + FileName);
    //    excel.GridLines = GridLines.Both;
    //    excel.HeaderStyle.Font.Bold = true;
    //    excel.RenderControl(htmltextwrtter);
    //    Response.WriteFile(strwritter.ToString());      
    //    Response.End();  
    //    Lblmessage.Text = "Successful data porting in table website_a_institute_details!!";
    //    Lblmessage.ForeColor = System.Drawing.Color.Red;
    //    //Response.End();
    //}

    //    catch (Exception ex)
    //    {
    //        Lblmessage.Text = ex.Message;
    //        Lblmessage.ForeColor = System.Drawing.Color.Red;
    //    }
    //    finally
    //    {
    //        // context.Dispose();
    //    }
    //}
    protected DataTable BindDatatable()
    {
        DataTable dt = new DataTable();
        string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

        using (SqlConnection cnn = new SqlConnection(connStr))
        {
            cnn.Open();
            string query = "EXEC usp_PopulateWebsiteInstituteDetailsDLC; SELECT * FROM #website_a_institute_detailsDLC";

            using (SqlCommand cmd = new SqlCommand(query, cnn))
            {
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
        }


        DataTable formattedDt = dt.Clone();


        foreach (DataColumn col in formattedDt.Columns)
        {
            if (col.DataType == typeof(DateTime))
                col.DataType = typeof(string);
        }


        foreach (DataRow row in dt.Rows)
        {
            DataRow newRow = formattedDt.NewRow();
            foreach (DataColumn col in dt.Columns)
            {
                if (col.DataType == typeof(DateTime))
                {
                    if (row[col] != DBNull.Value)
                        newRow[col.ColumnName] = ((DateTime)row[col]).ToString("dd-MM-yyyy");
                }
                else
                {
                    newRow[col.ColumnName] = row[col];
                }
            }
            formattedDt.Rows.Add(newRow);
        }

        return formattedDt;
    }

    public override void VerifyRenderingInServerForm(Control control)
    {

    }

    protected void btnUpload_Click(object sender, EventArgs e)
    {
        try
        {
            DataTable dt = BindDatatable();

            GridView grid = new GridView();
            grid.DataSource = dt;
            grid.DataBind();

            Response.Clear();
            Response.Buffer = true;
            Response.Charset = "";
            string fileName = "InstituteDetails_" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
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

            Lblmessage.Text = "Institute data exported successfully!";
            Lblmessage.ForeColor = System.Drawing.Color.Green;
        }
        catch (Exception ex)
        {
            Lblmessage.Text = "Error: " + ex.Message;
            Lblmessage.ForeColor = System.Drawing.Color.Red;
        }
    }
}





