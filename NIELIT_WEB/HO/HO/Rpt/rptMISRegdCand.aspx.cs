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
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;


public partial class HO_Rpt_rptMISRegdCand : BasePage
{
    Int32 currentRoleId = 0;
    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            if (IsSessionAlive() == false)
                Response.Redirect("../Index.aspx");

            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                Response.Write("Sorry! You don't have rights  to view this page");
                Response.End();
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }



    //Date Validation Code
    /*
    protected void txtDob_TextChanged(object sender, EventArgs e)
    {
        DateTime todaydate = DateTime.Now;
        DateTime Inputdate = Convert.ToDateTime(txtDob.Text);
        int countAge = DateTime.Compare(todaydate.AddYears(-18), Inputdate);
        string applicantType = RdoUndergngDOEACC.SelectedValue.ToString();
        if (courseType < 5)
            bindDeclaration(applicantType, countAge);

    }
    */



    protected bool isValidForm()
    {
        if (ddlProjectBased.SelectedValue == "0")
        {
            ShowAlert("Kindly choose whether Project based or not");
            return false;
        }

        if (string.IsNullOrWhiteSpace(txtDateFrom.Text) || string.IsNullOrWhiteSpace(txtDateto.Text))
        {
            ShowAlert("Please enter both dates.");
            return false;
        }

        return true;
    }
    
    protected void btnView_Click(object sender, EventArgs e)
    {
        if (!isValidForm())
            return;
        DataTable dt = new DataTable();
        dt = getRegdCanData();
        ddlProjectBased.SelectedIndex = 0;
        rCenter.ClearSelection();
        txtDateFrom.Text = "";
        txtDateto.Text = "";

        Response.Clear();
        Response.Buffer = true;
        Response.AddHeader("content-disposition", "attachment;filename=MISRegdCandData.xls");
        Response.Charset = "";
        Response.ContentType = "application/vnd.ms-excel";

        StringWriter sw = new StringWriter();
        HtmlTextWriter hw = new HtmlTextWriter(sw);
 	GridView GridView1 = new GridView();
                     GridView1.Caption = "<b>NATIONAL INSTITUTE OF ELECTRONICS AND INFORMATION TECHNOLOGY (NIELIT) 	<br/>MIS Registered Candidates Report </b>";
        GridView1.AllowPaging = false;
        GridView1.DataSource = dt;
        GridView1.DataBind(); // Rebind to get all data, not just current page
        GridView1.RenderControl(hw);

        Response.Output.Write(sw.ToString());
        Response.Flush();
        Response.End();

    }
    protected DataTable getRegdCanData()
    {


        DataTable myDt = new DataTable();
        try
        {
            using (var conn = new SqlConnection(ConfigurationManager.ConnectionStrings["NIELITMISContext"].ToString()))
            {
                conn.Open();

                string procName = "";
                string projectBased = ddlProjectBased.SelectedValue;
                string centreBased = rCenter.SelectedValue;

                if (projectBased == "Y" && centreBased == "C")
                    procName = "getProjCentreCourseRegdCount";
                if (projectBased == "N" && centreBased == "C")
                    procName = "getCentreNonProjCourseRegdCount";
                if (centreBased == "T")
                    procName = "getAffInsttNonProjCourseRegdCount";
               

                using (var cmd = new SqlCommand(procName, conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    if (procName == "getAffInsttNonProjCourseRegdCount" && projectBased == "Y")
                        cmd.Parameters.AddWithValue("@pProjectId", 1);
                    if (procName == "getAffInsttNonProjCourseRegdCount" && projectBased == "N")
                        cmd.Parameters.AddWithValue("@pProjectId", -99);
                    cmd.Parameters.AddWithValue("@pStartDate", DateTime.Parse(txtDateFrom.Text));
                    cmd.Parameters.AddWithValue("@pEndDate", DateTime.Parse(txtDateto.Text));
                    using (SqlDataAdapter sda = new SqlDataAdapter(cmd))
                    {
                        sda.Fill(myDt);
                    }

                    return myDt;
                }
            }
        }
        catch (Exception ex)
        {
            return myDt;
        }
    }
}