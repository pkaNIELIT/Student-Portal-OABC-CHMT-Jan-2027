using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Configuration;
using EConnect.DAL;
using System.ComponentModel;
using EConnect.URM;

public partial class ApaarReportCertificate : BasePage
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

    private DataTable GetData(string pMode )
    {
        DataTable dt = new DataTable();

        using (SqlConnection con = new SqlConnection(constr))
        {
            using (SqlCommand cmd = new SqlCommand("getApaarDetailsforCert", con))
            {

                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@pMode", SqlDbType.VarChar, 1);
                cmd.Parameters["@pMode"].Value = pMode;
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
           
            DataTable dt = GetData("U");
            if (dt != null && dt.Rows.Count > 0)
            {
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    string encryptedApaarID = dt.Rows[i]["ABC_ID"].ToString();
                    string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                    using (SqlConnection con = new SqlConnection(constr))
                    {
                        using (SqlCommand cmd = new SqlCommand("updateApaarDetailsforCert", con))
                        {

                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.Add("@RegnNo", SqlDbType.BigInt);
                            cmd.Parameters.Add("@pDecApaar", SqlDbType.VarChar, 12);
                            con.Open();

                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            else
            {
                ShowAlert("No data found for the selected registrations.");
                divGrid.DataSource = null;
                divGrid.DataBind();
            }

            DataTable dt1 = GetData("S");
            if (dt1 != null && dt1.Rows.Count > 0)
            {
                               

                        divGrid.Visible = true;
                        divGrid.AutoGenerateColumns = true;
                        divGrid.DataSource = dt1;
                        divGrid.DataBind();
                   
            }
            else
            {
                ShowAlert("No data found for the selected registrations.");
                divGrid.DataSource = null;
                divGrid.DataBind();
            }
           
        }
        catch (Exception ex)
        { 
             ShowAlert(ex.Message);
        }
    }
    protected void ibExport_Click(object sender, ImageClickEventArgs e)
    {


        try
        {
           // ShowData();
            System.IO.StringWriter StringWrite = new System.IO.StringWriter();
            Html32TextWriter htmlWrite;

                      
            Response.Clear();

            Response.AddHeader("content-disposition", "attachment;filename=ApaarDataForCert.xls");
            Response.Charset = "";
            Response.ContentType = "application/vnd.xls";
            htmlWrite = new Html32TextWriter(StringWrite);
            htmlWrite.AddAttribute("border", "2");
            divGrid.RenderControl(htmlWrite);
            Response.Write(StringWrite.ToString());
            Response.End();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }

    public override void VerifyRenderingInServerForm(Control control)
    {
        /* Verifies that the control is rendered */
    }
}