using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Configuration;
using DocumentFormat.OpenXml.Wordprocessing;
using EConnect.DAL;
using System.ComponentModel;
using EConnect.URM;

public partial class HO_ReportGrid : BasePage
{
    string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 loginUserNo = 0;
    Int32 currentRoleId = 0;
    protected void Page_Load(object sender, EventArgs e)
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
        else
        {

            if (!IsPostBack)
            {
                //BindDrpDown();
                btnShow_Click(sender, e);
                //return;
            }
        }
    }
    //protected void BindDrpDown()
    //{
    //    try
    //    {
    //        using (var context = new EConnectContext())
    //        {
    //            System.Web.UI.WebControls.ListItem lst = new System.Web.UI.WebControls.ListItem("--Select One--", "0");
    //            var DrpDownList = from c in context.CourseCategories
                                
    //                                select new { ValueField = c.ID, TextField = c.Name };
    //            DrpDownList = DrpDownList.Distinct();
    //            EConnect.Utils.Common.ControlUtility.BindListObject(ddlID, DrpDownList, lst);
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        throw ex;
    //    }
    //}

    private DataTable GetData( )
    {
        DataTable dt = new DataTable();

        using (SqlConnection con = new SqlConnection(constr))
        {
            using (SqlCommand cmd = new SqlCommand("USP_CHMTO_project_not_received_by_HQ_user_stats", con))
            {

                cmd.CommandType = CommandType.StoredProcedure;                

                con.Open();

                using (SqlDataAdapter adpt = new SqlDataAdapter(cmd))
                {
                    adpt.Fill(dt);
                }
            }
        }

        return dt;
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        try
        {
            //int ID = Convert.ToInt32(ddlID.SelectedValue);
            //if (ID == 0)
            //{
            //    ShowAlert("Please select a valid Institute.");
            //    return;
            //}
           
            DataTable dt = GetData();
            if (dt != null && dt.Rows.Count > 0)
            {
                divGrid.Visible = true;  
                divGrid.AutoGenerateColumns = true; 
                divGrid.DataSource = dt; 
                divGrid.DataBind(); 
            }
            else
            {
                ShowAlert("No data found for the selected Institute.");
                divGrid.DataSource = null;
                divGrid.DataBind();
            }
        }
        catch (Exception ex)
        { 
             ShowAlert(ex.Message);
        }
    }
}