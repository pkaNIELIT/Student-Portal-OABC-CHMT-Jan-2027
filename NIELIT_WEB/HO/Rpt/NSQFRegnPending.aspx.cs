using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Objects;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;
using System.Data .SqlClient ;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.html.simpleparser;
using System.Web;
using System.Configuration;
using System.Collections.Generic;

using System.Transactions;
using EConnect.Utils.Common;
using System.Drawing;

public partial class NSQFRegnPending : BasePage
{
    Table tbl = new Table();
    
    EConnectContext context;
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 applicantTypeID = 0;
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
            if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
            }
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);
            
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void ShowTableHeader()
    {
            
      
        try
        {
            TableHeaderRow th1 = new TableHeaderRow();
            th1.CssClass = "head1";

            TableHeaderCell tc1 = new TableHeaderCell();
            tc1.Width = Unit.Percentage(100);
        
            
            tc1.ColumnSpan = 6;
           tc1.Text = "  Report of Registrations Pending for NSQF Courses (As on Date)";

            
  
            tc1.HorizontalAlign = HorizontalAlign.Center;
            th1.Cells.Add(tc1);

            tbl.Rows.Add(th1);
            
            TableHeaderRow th2 = new TableHeaderRow();
            th2.CssClass = "head1";

            TableHeaderCell tc2 = new TableHeaderCell();
            tc2.Width = Unit.Percentage(100);

            tc2.ColumnSpan =6;
            tc2.Text = "Report Generated on: " + System.DateTime.Now.ToLongDateString();
            tc2.HorizontalAlign = HorizontalAlign.Right;
            th2.Cells.Add(tc2);

            tbl.Rows.Add(th2);

           
            TableHeaderRow th = new TableHeaderRow();
            th.CssClass = "head1";

            TableHeaderCell tcCol = new TableHeaderCell();
            tcCol.Width = Unit.Percentage(1);
            tcCol.Text = "#";
            tcCol.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol);
        
            TableHeaderCell tcCol2 = new TableHeaderCell();
            tcCol2.Width = Unit.Percentage(10);
            tcCol2.Text = "Course name (Course Code)";
            tcCol2.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol2);

            TableCell tdRow113 = new TableHeaderCell();
            tdRow113.Width = Unit.Percentage(10);
            tdRow113.Text = "Course Status";
            tdRow113.HorizontalAlign = HorizontalAlign.Center;
		th.Cells.Add(tdRow113);

		TableHeaderCell tcCol3 = new TableHeaderCell();
            tcCol3.Width = Unit.Percentage(10);
            tcCol3.Text = "Exam Name";
            tcCol3.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol3);

            TableCell tdRow14 = new TableHeaderCell();
            tdRow14.Width = Unit.Percentage(10);
            tdRow14.Text = "Application Status";
            tdRow14.HorizontalAlign = HorizontalAlign.Center;
		th.Cells.Add(tdRow14);

            TableHeaderCell tcCol6 = new TableHeaderCell();
            tcCol6.Width = Unit.Percentage(15);
            tcCol6.Text = "Pending Registration Forms Count";
            tcCol6.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol6);

            
           

            tbl.Rows.Add(th);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    
    protected void ShowData()
    {      
        try
        {
            
            
            string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            SqlConnection con = new SqlConnection(constr);
            SqlCommand scCommand = new SqlCommand("getNSQFCoursesRegnPending", new SqlConnection(con.ConnectionString));
            scCommand.CommandType = CommandType.StoredProcedure;
           
            scCommand.CommandTimeout = 50000;
            if (scCommand.Connection.State == ConnectionState.Closed)
            {
                scCommand.Connection.Open();
            }
            
            SqlDataAdapter da = new SqlDataAdapter(scCommand);
            DataSet ds = new DataSet();

            da.Fill(ds);

            if (ds.Tables[0].Rows.Count > 0)
            {
               
                ShowTableHeader();
                int i;
                for (i = 0; i < ds.Tables[0].Rows.Count; i++)
                {
                    TableRow tr = new TableRow();
                    if (i % 2 == 0)
                        tr.CssClass = "gdalternate1";
                    else
                        tr.CssClass = "gdrow1";
         
                    TableCell tdRow = new TableCell();
                    tdRow.Width = Unit.Percentage(1);
                    tdRow.Text = (i + 1).ToString();
                    tdRow.HorizontalAlign = HorizontalAlign.Center;
                    tr.Cells.Add(tdRow);


                    TableCell tdRow2 = new TableCell();
                    tdRow2.Width = Unit.Percentage(4);
                    tdRow2.Text = ds.Tables[0].Rows[i]["CourseName"].ToString();
                    tdRow2.HorizontalAlign = HorizontalAlign.Left;

                    tr.Cells.Add(tdRow2);


                    TableCell tdRow3 = new TableCell();
                    tdRow3.Width = Unit.Percentage(5);
                    tdRow3.Text = ds.Tables[0].Rows[i]["CourseStatus"].ToString();// Convert.ToDateTime( .ToString("dd/MMM/yyyy");
                    tdRow3.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow3);

			TableCell tdRow4 = new TableCell();
                    tdRow4.Width = Unit.Percentage(4);
                    tdRow4.Text = ds.Tables[0].Rows[i]["Exam"].ToString();
                    tdRow4.HorizontalAlign = HorizontalAlign.Left;

                    tr.Cells.Add(tdRow4);


                    TableCell tdRow5 = new TableCell();
                    tdRow5.Width = Unit.Percentage(5);
                    tdRow5.Text = ds.Tables[0].Rows[i]["AppStatus"].ToString();// Convert.ToDateTime( .ToString("dd/MMM/yyyy");
                    tdRow5.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow5);

                    TableCell tdRow16 = new TableCell();
                    tdRow16.Width = Unit.Percentage(5);
                    tdRow16.Text = ds.Tables[0].Rows[i]["Pending Regn"].ToString();
                    tdRow16.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow16);

                   
                    tbl.Rows.Add(tr);

                }


            }
            else
            {
                lblError.Visible = true;
                lblError.Text = "No Record Found !";
              
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
                      
   }       

  
   protected void btnReportChoice_Click(object sender, EventArgs e)
   {
       
       tbl.CssClass = "sample3";
       tbl.CellPadding = 2;
       tbl.CellSpacing = 1;
       tbl.Width = Unit.Percentage(100);
       ShowData();
       divReportData.Controls.Add(tbl);
       divReportData.Visible = true;
   }  
  
    
    protected void ibExport_Click(object sender, ImageClickEventArgs e)
    {
        //if (ddlcourse.SelectedValue.ToString().Equals("0"))
        //    return;

        //if (ddlcoursecategory.SelectedValue.ToString().Equals("0"))
        //    return;

        try
        {
            System.IO.StringWriter StringWrite = new System.IO.StringWriter();
            Html32TextWriter htmlWrite;
           
                divReportData.Visible = true;
                //getData();
                ShowData();
                divReportData.Controls.Add(tbl);
		//Added for Audit
            foreach (TableRow row in tbl.Rows)
            {
                foreach (TableCell cell in row.Cells)
                {
                    cell.Text = HttpUtility.HtmlEncode(cell.Text); // Sanitize cell content
                }
            }
                Response.Clear();

                Response.AddHeader("content-disposition", "attachment;filename=NSQFRegnPendingReport.xls");
            Response.Charset = "";
            Response.ContentType = "application/vnd.xls";
            htmlWrite = new Html32TextWriter(StringWrite);
            htmlWrite.AddAttribute("border", "2");
            divReportData.RenderControl(htmlWrite);
            Response.Write(StringWrite.ToString());
            Response.End();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }
    protected void imgPDF_Click(object sender, ImageClickEventArgs e)
    {
        //if (ddlcourse .SelectedValue.ToString ().Equals ("0"))
        //    return;

        //if (ddlcoursecategory.SelectedValue.ToString().Equals("0"))
        //    return;
            
          try
        {        
            StringWriter sw = new StringWriter();
            HtmlTextWriter hw = new HtmlTextWriter(sw);
            hw.AddAttribute("border", "1");
              hw.RenderBeginTag(HtmlTextWriterTag.Font );
              hw.AddStyleAttribute(HtmlTextWriterStyle.FontSize , "9");

            divReportData.Visible = true;
            tbl.BorderStyle = BorderStyle .Solid ;
            tbl.CssClass = "sample3";
            tbl.CellPadding = 2;
            tbl.CellSpacing = 1;
            tbl.Width = Unit.Percentage(200);
                    ShowData();
           
            divReportData.Controls.Add(tbl);
            divReportData.RenderControl(hw);
            hw.RenderEndTag();
            Response.Clear();
            StringReader sr = new StringReader(sw.ToString());
           // Document pdfDoc = new Document(PageSize.A4, 5f, 5f, 5f, 0f);
            Document pdfDoc = new Document(PageSize.A4.Rotate(), 5f, 5f, 5f, 0f);
              
            HTMLWorker htmlparser = new HTMLWorker(pdfDoc);
            PdfWriter.GetInstance(pdfDoc, Response.OutputStream);
            pdfDoc.Open();
            htmlparser.Parse(sr);
            pdfDoc.Close();
            Response.ContentType = "application/pdf";
            Response.AddHeader("content-disposition", "attachment;filename=NSQFRegnPendingReport.pdf");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            
           // Response.Write(pdfDoc);
	  Response.Write(HttpUtility.HtmlEncode (pdfDoc));
            Response.End();           
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
   
  
    
    //public override void VerifyRenderingInServerForm(Control control)
    //{
    //    /* Verifies that the control is rendered */
    //}    
}