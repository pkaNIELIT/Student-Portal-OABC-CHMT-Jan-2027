using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using EConnect.DAL;
using EConnect.URM;

public partial class HO_Rpt_NSQFAlreadyPassedModules : BasePage
{
    Table tbl = new Table();
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 loginUserNo = 0;
    Int32 currentRoleId = 0;
    string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    protected void Page_Load(object sender, EventArgs e)
    {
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

            if (!IsPostBack)
            {
                BindExamYear();
                BindExamMonth();
                tbl.CssClass = "sample3";
                tbl.BorderStyle = BorderStyle.Solid;
                tbl.CellPadding = 2;
                tbl.CellSpacing = 1;
                tbl.Width = Unit.Percentage(100);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void BindExamYear()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                var exams = (from e in context.Exams
                             where e.ExamYear >= 2020
                             select new { ExamYear = e.ExamYear }).ToList().Distinct();

                drpYear.DataSource = exams;
                drpYear.DataTextField = "ExamYear";  
                drpYear.DataValueField = "ExamYear"; 
                drpYear.DataBind();
             
                drpYear.Items.Insert(0, new ListItem("--Select Year--", ""));
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void BindExamMonth()
    {
        try
        {
            Dictionary<int, string> months = new Dictionary<int, string>
            {
                { 0, "-- Select One --" },
                { 1, "January" },
                { 2, "February" },
                { 3, "March" },
                { 4, "April" },
                { 5, "May" },
                { 6, "June" },
                { 7, "July" },
                { 8, "August" },
                { 9, "September" },
                { 10, "October" },
                { 11, "November" },
                { 12, "December" }

            };          
            
            drpExamMonth.DataSource = months;
            drpExamMonth.DataTextField = "Value"; // Display Month Name
            drpExamMonth.DataValueField = "Key";  // Value as Month Number
            drpExamMonth.DataBind();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void BindRegionalCentre()
    {
        try
        {
            DataTable dt = new DataTable();

            int examMonth = Convert.ToInt16(drpExamMonth.SelectedValue) ;
            int  examYear  =  Convert.ToInt16(drpYear.SelectedValue) ;
            using (SqlConnection con = new SqlConnection(constr))
            {
                using (SqlCommand cmd =  new SqlCommand("USP_check_already_passed_module_RC_info_for_DropDown", con))
                {
                    cmd.Connection = con;
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add(new SqlParameter("@exam_month", examMonth));
                    cmd.Parameters.Add(new SqlParameter("@exam_year",examYear));

                    SqlDataAdapter sda = new SqlDataAdapter(cmd);
                    con.Open(); 
                    sda.Fill(dt);

                    if (dt.Rows.Count > 0)
                    {
                        drpRegionalCentre.Items.Clear();
                        drpRegionalCentre.DataSource = dt;
                        drpRegionalCentre.DataTextField = "RC_Name";  
                        drpRegionalCentre.DataValueField = "RC_ID";  

                        drpRegionalCentre.DataBind();
                        drpRegionalCentre.Items.Insert(0, new ListItem("-- Select RC --", ""));
                    }

                    con.Close();
                }
            }

           
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
   /* protected void BindCourse()
    {
        try
        {
            {
                DataTable dt = new DataTable();

                int examMonth = Convert.ToInt16(drpExamMonth.SelectedValue);
                int examYear = Convert.ToInt16(drpYear.SelectedValue);
                int rcId  = Convert.ToInt16(drpRegionalCentre.SelectedValue);
                using (SqlConnection con = new SqlConnection(constr))
                {
                    using (SqlCommand cmd = new SqlCommand("USP_check_already_passed_module_Course_info_for_DropDown", con))
                    {
                        cmd.Connection = con;
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add(new SqlParameter("@exam_month", examMonth));
                        cmd.Parameters.Add(new SqlParameter("@exam_year", examYear));
                        cmd.Parameters.Add(new SqlParameter("@RC_id", rcId));

                        SqlDataAdapter sda = new SqlDataAdapter(cmd);
                        sda.Fill(dt);
                        if (dt.Rows.Count > 0)
                        {
                            drpCourse.Items.Clear();
                            drpCourse.DataSource = dt;
                            drpCourse.DataTextField = "CName";
                            drpCourse.DataValueField = "CID";

                            drpCourse.DataBind();
                            drpCourse.Items.Insert(0, new ListItem("-- Select Course--", ""));
                        }

                        con.Close();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }*/
protected void BindCourse()
{
     try
     {
         {
             DataTable dt = new DataTable();

             int examMonth = Convert.ToInt16(drpExamMonth.SelectedValue);
             int examYear = Convert.ToInt16(drpYear.SelectedValue);
             //int rcId  = Convert.ToInt16(drpRegionalCentre.SelectedValue);
             int? rcId = string.IsNullOrEmpty(drpRegionalCentre.SelectedValue) || drpRegionalCentre.SelectedValue == "0"
                     ? (int?)null
                     : Convert.ToInt32(drpRegionalCentre.SelectedValue);
             using (SqlConnection con = new SqlConnection(constr))
             {
                 using (SqlCommand cmd = new SqlCommand("USP_check_already_passed_module_Course_info_for_DropDown", con))
                 {
                     cmd.Connection = con;
                     cmd.CommandType = CommandType.StoredProcedure;
                     cmd.Parameters.Add(new SqlParameter("@exam_month", examMonth));
                     cmd.Parameters.Add(new SqlParameter("@exam_year", examYear));
                     //cmd.Parameters.Add(new SqlParameter("@RC_id", rcId));
                     cmd.Parameters.Add(new SqlParameter("@RC_id", SqlDbType.Int) { Value = rcId ?? (object)DBNull.Value });

                     SqlDataAdapter sda = new SqlDataAdapter(cmd);
                     sda.Fill(dt);
                     if (dt.Rows.Count > 0)
                     {
                         drpCourse.Items.Clear();
                         drpCourse.DataSource = dt;
                         drpCourse.DataTextField = "CName";
                         drpCourse.DataValueField = "CID";

                         drpCourse.DataBind();
                         drpCourse.Items.Insert(0, new ListItem("-- Select Course--", ""));
                     }

                     con.Close();
                 }
             }
         }
     }
     catch (Exception ex)
     {
         ShowAlert(ex.Message);
     }
}
    protected void ShowTableHeader()
    {
        if (drpExamMonth.SelectedValue == "0")
        {
            ShowAlert("Please Select Exam Month!!");
            return;
        }
        if (drpYear.SelectedValue == "0")
        {
            ShowAlert("Please Select Exam Year!!");
            return;
        }
        try
        {
          
            TableHeaderRow th2 = new TableHeaderRow();
            th2.CssClass = "head1";

            TableHeaderRow th1 = new TableHeaderRow();
            th1.CssClass = "head1";

            TableHeaderCell tc1 = new TableHeaderCell();
            tc1.Width = Unit.Percentage(100);
            tc1.ColumnSpan = 6;
            //tc1.Text = "<font size = '4'><b>National Institute of Electronics and Information Technology (NIELIT)</b></font><br/>" + "<font size = '2'><b>Institutes Applied For Free NSQF Accreditation From </b></font><p style='text-align:right;'>" + "Date: " + System.DateTime.Now.ToLongDateString() + "</p>";

            tc1.HorizontalAlign = HorizontalAlign.Center;
            th1.Cells.Add(tc1);
            tbl.Rows.Add(th1);

            TableHeaderRow th = new TableHeaderRow();
            // th.CssClass = "head2";

            TableHeaderCell tcCol = new TableHeaderCell();
            tcCol.Width = Unit.Percentage(1);
            tcCol.Text = "#";
            tcCol.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol);


            TableHeaderCell tcCol2 = new TableHeaderCell();
            tcCol2.Width = Unit.Percentage(2);
            tcCol2.Text = "Exam Month";
            tcCol2.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol2);

            TableHeaderCell tcCol2a = new TableHeaderCell();
            tcCol2a.Width = Unit.Percentage(4);
            tcCol2a.Text = "Exam Year";
            tcCol2a.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol2a);

            TableHeaderCell tcCol3 = new TableHeaderCell();
            tcCol3.Width = Unit.Percentage(5);
            tcCol3.Text = "Registration No";
            tcCol3.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol3);

            TableHeaderCell tdRow113 = new TableHeaderCell();
            tdRow113.Width = Unit.Percentage(5);
            tdRow113.Text = "Exam Date";
            tdRow113.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tdRow113);

            TableHeaderCell tcCol4 = new TableHeaderCell();
            tcCol4.Width = Unit.Percentage(10);
            tcCol4.Text = "Course Name";
            tcCol4.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol4);

            TableHeaderCell tcCol5 = new TableHeaderCell();
            tcCol5.Width = Unit.Percentage(10);
            tcCol5.Text = "Module Short Name";
            tcCol5.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol5);

            TableHeaderCell tcCol6 = new TableHeaderCell();
            tcCol6.Width = Unit.Percentage(10);
            tcCol6.Text = "Module Name";
            tcCol6.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol6);

            TableHeaderCell tcCol7 = new TableHeaderCell();
            tcCol7.Width = Unit.Percentage(10);
            tcCol7.Text = "NSQF Roll No";
            tcCol7.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol7);

            TableHeaderCell tcCol8 = new TableHeaderCell();
            tcCol8.Width = Unit.Percentage(10);
            tcCol8.Text = "Total Marks";
            tcCol8.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol8);

            TableHeaderCell tcCol9 = new TableHeaderCell();
            tcCol9.Width = Unit.Percentage(10);
            tcCol9.Text = "Result";
            tcCol9.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol9);

            TableHeaderCell tcCol10 = new TableHeaderCell();
            tcCol10.Width = Unit.Percentage(10);
            tcCol10.Text = "Sheet No";
            tcCol10.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol10);


            TableHeaderCell tcCol11 = new TableHeaderCell();
            tcCol11.Width = Unit.Percentage(10);
            tcCol11.Text = "Result Approval Date";
            tcCol11.HorizontalAlign = HorizontalAlign.Center;
            th.Cells.Add(tcCol11);

            tbl.Rows.Add(th);
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void getData()
    {
        try
        {

            ShowTableHeader();

            if (drpExamMonth.SelectedValue == "0")
            {
                ShowAlert("Please Select Exam Month!!");
                return;
            }
            if (drpYear.SelectedValue == "0")
            {
                ShowAlert("Please Select Exam Year!!");
                return;
            }

            
            int examMonth = Convert.ToInt32(drpExamMonth.SelectedValue);
            int examYear = Convert.ToInt32(drpYear.SelectedValue);
            int? regionalCentreId = string.IsNullOrEmpty(drpRegionalCentre.SelectedValue) || drpRegionalCentre.SelectedValue == "0"
                         ? (int?)null
                         : Convert.ToInt32(drpRegionalCentre.SelectedValue);

            int? courseId = string.IsNullOrEmpty(drpCourse.SelectedValue) || drpCourse.SelectedValue == "0"
                            ? (int?)null
                            : Convert.ToInt32(drpCourse.SelectedValue);


            
            SqlConnection con = new SqlConnection(constr);
            con.Open();
            SqlCommand scCommand = new SqlCommand("USP_check_already_passed_module", new SqlConnection(con.ConnectionString));
            scCommand.CommandType = CommandType.StoredProcedure;

            scCommand.Parameters.Add(new SqlParameter("@exam_month", SqlDbType.Int));
            scCommand.Parameters["@exam_month"].Value = examMonth;
            scCommand.Parameters.Add(new SqlParameter("@exam_year", SqlDbType.Int));
            scCommand.Parameters["@exam_year"].Value = examYear;
            scCommand.Parameters.Add(new SqlParameter("@RC_id", SqlDbType.Int) { Value = regionalCentreId ?? (object)DBNull.Value });
            scCommand.Parameters.Add(new SqlParameter("@course_id", SqlDbType.Int) { Value = courseId ?? (object)DBNull.Value });
         
            scCommand.CommandTimeout = 50000;
            if (scCommand.Connection.State == ConnectionState.Closed)
            {
                scCommand.Connection.Open();
            }

            SqlDataAdapter da = new SqlDataAdapter(scCommand);
            DataSet ds = new DataSet();

            da.Fill(ds);
            int TotalRecord = 0;
            TotalRecord = Convert.ToInt32(ds.Tables[0].Rows.Count);
            if (ds.Tables[0].Rows.Count > 0)
            {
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
                    tdRow2.Width = Unit.Percentage(2);
                    tdRow2.Text = ds.Tables[0].Rows[i]["Selected Exam Month"].ToString();
                    tdRow2.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow2);

                    TableCell tdRow2a = new TableCell();
                    tdRow2a.Width = Unit.Percentage(2);
                    tdRow2a.Text = ds.Tables[0].Rows[i]["Selected Exam Year"].ToString();
                    tdRow2a.HorizontalAlign = HorizontalAlign.Left;

                    tr.Cells.Add(tdRow2a);


                    TableCell tdRow3 = new TableCell();
                    tdRow3.Width = Unit.Percentage(5);
                    tdRow3.Text = ds.Tables[0].Rows[i]["Registration_no"].ToString() ;
                    tdRow3.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow3);


                    TableCell tdRow16 = new TableCell();
                    tdRow16.Width = Unit.Percentage(5);
                    tdRow16.Text = ds.Tables[0].Rows[i]["Exam_date"].ToString();
                    tdRow16.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow16);

                    TableCell tdRow4 = new TableCell();
                    tdRow4.Width = Unit.Percentage(50);
                    tdRow4.Text = ds.Tables[0].Rows[i]["Course Name"].ToString();
                    tdRow4.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow4);


                    TableCell tdRow5 = new TableCell();
                    tdRow5.Width = Unit.Percentage(20);
                    tdRow5.Text = ds.Tables[0].Rows[i]["Module Short Name"].ToString();
                    tdRow5.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow5);


                    TableCell tdRow6 = new TableCell();
                    tdRow6.Width = Unit.Percentage(20);
                    tdRow6.Text = ds.Tables[0].Rows[i]["Module Full Name"].ToString();
                    tdRow6.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow6);

                    TableCell tdRow7 = new TableCell();
                    tdRow7.Width = Unit.Percentage(20);
                    tdRow7.Text = ds.Tables[0].Rows[i]["NSQF_roll_no"].ToString();
                    tdRow7.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow7);

                    TableCell tdRow8 = new TableCell();
                    tdRow8.Width = Unit.Percentage(20);
                    tdRow8.Text = ds.Tables[0].Rows[i]["Total_Marks"].ToString();
                    tdRow8.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow8);

                    TableCell tdRow9 = new TableCell();
                    tdRow9.Width = Unit.Percentage(20);
                    tdRow9.Text = ds.Tables[0].Rows[i]["Result"].ToString();
                    tdRow9.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow9);

                    TableCell tdRow10 = new TableCell();
                    tdRow10.Width = Unit.Percentage(20);
                    tdRow10.Text = ds.Tables[0].Rows[i]["sheet_no"].ToString();
                    tdRow10.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow10);

                    TableCell tdRow11 = new TableCell();
                    tdRow11.Width = Unit.Percentage(20);
                    tdRow11.Text = ds.Tables[0].Rows[i]["Result_Approval_Date"].ToString();
                    tdRow11.HorizontalAlign = HorizontalAlign.Center;

                    tr.Cells.Add(tdRow11);

                    tbl.Rows.Add(tr);
                }
                  
                TableRow trNew = new TableRow();
                if (i % 2 == 0)
                    trNew.CssClass = "gdalternate1";
                else
                    trNew.CssClass = "gdrow1";

                TableCell tdNewRow2 = new TableCell();
                tdNewRow2.Width = Unit.Percentage(8);
                tdNewRow2.Height = Unit.Percentage(15);
              //  tdNewRow2.Text = "<font size = '2'> <b>Total : </b>" + TotalRecord.ToString() + "</font>";
                tdNewRow2.ColumnSpan = 5;
                tdNewRow2.HorizontalAlign = HorizontalAlign.Left;
                tdNewRow2.BorderWidth = 1;
                tdNewRow2.BorderColor = System.Drawing.Color.White;
                trNew.Cells.Add(tdNewRow2);

                tbl.Rows.Add(trNew);

            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }   
    protected void btnReport_Click(object sender, EventArgs e)
    {
        try
        {
            System.IO.StringWriter StringWrite = new System.IO.StringWriter();
            Html32TextWriter htmlWrite;
		if (drpExamMonth.SelectedValue == "0" || drpExamMonth.SelectedValue =="")
            {
                ShowAlert("Please Select Exam Month!!");
                return;
            }
            if (drpYear.SelectedValue == "0" || drpYear.SelectedValue == "")
            {
                ShowAlert("Please Select Exam Year!!");
                return;
            }
            divReportData.Visible = true;
            getData();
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

            Response.AddHeader("content-disposition", "attachment;filename=NSQFPassedModulesReport.xls");
            Response.Charset = "";
            Response.ContentType = "application/vnd.xls";
            htmlWrite = new Html32TextWriter(StringWrite);
            htmlWrite.AddAttribute("border", "2");
            divReportData.RenderControl(htmlWrite);
            //Response.Write(StringWrite.ToString());
            byte[] fileBytes = System.Text.Encoding.UTF8.GetBytes(StringWrite.ToString());
            Response.OutputStream.Write(fileBytes, 0, fileBytes.Length);
           
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
        finally
        {
            Response.End();
        }
    }
    protected void drpYear_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {

          //  drpCourse.SelectedIndex = 0;
            BindRegionalCentre();
            BindCourse();
        }
        catch(Exception ex) 
        {
            ShowAlert(ex.Message);
        }
    }
    protected void drpRegionalCentre_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {           
            BindCourse();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    protected void drpExamMonth_SelectedIndexChanged(object sender, EventArgs e)
    {
        drpYear.SelectedIndex = 0;
        drpRegionalCentre.SelectedIndex = 0;
        drpCourse.SelectedIndex = 0;
    }
}