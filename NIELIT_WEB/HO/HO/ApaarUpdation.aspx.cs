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
using Newtonsoft.Json;

public partial class HO_ApaarUpdation : BasePage
{
   // UserType loginUserType;
    string conString = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    Int64 loginUserNo = 0;
    Int32 currentRoleId = 0;
    protected void Page_Load(object sender, EventArgs e)
    {

        if (IsSessionAlive() == false)
            Response.Redirect("../Index.aspx");
        currentRoleId = Convert.ToInt32(Session["RoleID"]);
        loginUserNo = Convert.ToInt32(Session["UserID"]);
       /* if (!UserManager.HasRight(currentRoleId, enmRight.View))
        {
            Response.Write("Sorry! You don't have rights  to view this page");
            Response.End();
        }*/
       // loginUserType = (UserType)Session["UserType"];
        if (!IsPostBack)
        {
            BindCourseCategory();           
        }
    }
    protected void BindCourseCategory()
    {
        try
        {
            using (var context = new EConnectContext())
            {
                System.Web.UI.WebControls.ListItem lst = new System.Web.UI.WebControls.ListItem("--Select One--", "0");
                var CourseList = from p in context.CourseCategories
                                  where p.IsActive == true
                                 orderby (p.Name)
                                 select new { ValueField = p.ID, TextField = p.Name };
                CourseList = CourseList.Distinct();
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseCategry, CourseList, lst);         
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }
    protected void ddlCourseCategry_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
           // BreadCrumb1.Render();
           // lblNoRecord.Text = "";
            int courseCatId = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            //int DataDownloadSequenceId = Convert.ToInt32(ddlDataDownloadedSequence.SelectedValue);
            using (var context = new EConnectContext())
            {
                System.Web.UI.WebControls.ListItem lst = new System.Web.UI.WebControls.ListItem("-- All --", "0");
                if (courseCatId > 0 )
                {
                    var courses = from  c in  context.Courses 
                                  where  c.CourseCategoryID == courseCatId
                                  select new { ValueField = c.ID, TextField =c.Code+"-"+c.Name };
                    courses = courses.Distinct();
                    EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourse ,courses, lst);
                }
                else
                {
                    ddlCourse.Items.Clear();
                    ddlCourse.Items.Insert(0, lst);
                }
                //ddlCourse.SelectedValue = "0";
                //ddlCourseName_SelectedIndexChanged(ddlCourseName, EventArgs.Empty);
            };
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void btnShow_Click(object sender, EventArgs e)
    {
        try
        {
            DataTable dt = new DataTable();
            Int32 courseCategoryID = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            Int32 courseID = Convert.ToInt32(ddlCourse.SelectedValue);
            string regNo = txtId.Text;

          
            SqlConnection sqlCon = new SqlConnection(conString);
            SqlCommand cmd = new SqlCommand("get_apaar_update_details", sqlCon);

            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@courseCategoryID", courseCategoryID);
            cmd.Parameters.AddWithValue("@courseId", courseID);
            cmd.Parameters.AddWithValue("@ID", regNo);

            SqlParameter outP = new SqlParameter("@msg", SqlDbType.NVarChar, 500);
            outP.Direction = ParameterDirection.Output;
            cmd.Parameters.Add(outP);

            sqlCon.Open();

            SqlDataAdapter adapter = new SqlDataAdapter(cmd);
            adapter.Fill(dt);

            //cmd.ExecuteNonQuery();
            if (dt.Rows.Count > 0)
            {
                DataColumn srNoColumn = new DataColumn("#", typeof(int));
                dt.Columns.Add(srNoColumn);
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    dt.Rows[i]["#"] = i + 1;
                    string decApaar = EncryptDecrypt.DecryptString(dt.Rows[i]["Apaar_ID"].ToString());
                    dt.Rows[i]["Apaar_ID"] = decApaar;
                    lblName.Text = dt.Rows[i]["Name"].ToString();
                    lblDOB.Text = dt.Rows[i]["DOB"].ToString();
                  lblGender.Text =  dt.Rows[i]["Gender"].ToString();
                }

                string outMsg = cmd.Parameters["@msg"].Value as string;

                if (string.IsNullOrEmpty(outMsg))
                {

                    gvMain.Visible = true;
                    gvMain.DataSource = dt;
                    gvMain.DataBind();
                    tblUpdate.Visible = true;
                }
                else
                {
                    lblError.Visible = true;
                    lblError.Text = outMsg;
                    gvMain.Visible = false;
                    tblUpdate.Visible = false;
                }
            }
            else
                ShowAlert("No data Found");

            sqlCon.Close();


        }
        catch (Exception ex)
        {

        }            
    }
    protected void btnUpdate_Click(object sender, EventArgs e)
    {
        try
        {

            DataTable dt = new DataTable();
            Int32 courseCategoryID = Convert.ToInt32(ddlCourseCategry.SelectedValue);
            Int32 courseID = Convert.ToInt32(ddlCourse.SelectedValue);
            string regNo = txtId.Text;
            string apaarId = EncryptDecrypt.EncryptString(txtApaar.Text);
            //Int64 apaarId = Convert.ToInt64(txtApaar.Text);
            //Validation of apaar
            string token = validateApaar.getToken();
            if (token == "")
            {
               txtApaar.Text = "";
               throw new Exception("Apaar ID not validated, Try again");
            }
            string validateData = validateApaar.getApaarData(txtApaar.Text, token);
            if (validateData != null && validateData != "error")
            {
                apaarResponse apaarReturn = JsonConvert.DeserializeObject<apaarResponse>(validateData);
                if (apaarReturn == null || apaarReturn.status == "Token is Invalid")
                {
                    txtApaar.Text = "";
                   
                    throw new Exception("Apaar ID not validated, Try again");
                }
                //return ("status" + biometricReturn.status);
                bool statusId = false;

                string errorCode = "";
                if (apaarReturn.status == "1")
                {
                    statusId = true;
                    errorCode = apaarReturn.statuscode;
                }
                if (apaarReturn.status == "0")
                {
                    statusId = false;
                    errorCode = apaarReturn.status_code;
                }

                int result = apaarResponse.saveResponse(txtApaar.Text, apaarReturn.status, errorCode, apaarReturn.message, apaarReturn.cname, validateData);
                if (apaarReturn.status == "0")
                {
                    txtApaar.Text = "";
                    throw new Exception("Invalid Apaar, if not generated, please generate or correct and enter");
                }
                DateTime dob = Convert.ToDateTime(lblDOB.Text);
                string dateofbirth = dob.ToString("dd/MM/yyyy");

                string dateofbirth1 = apaarReturn.dob;
		if (dateofbirth1.Length < 10)
                    {
                        string[] s = dateofbirth1.Split('/');
                        if (s[0].Length < 2)
                            s[0] = "0" + s[0];

                        if (s[1].Length < 2)
                            s[1] = "0" + s[1];



                        dateofbirth1 = s[0]+"/"+s[1]+"/"+s[2];
                    }
                if (dateofbirth1 != dateofbirth)
                {
                    txtApaar.Text = "";
                    throw new Exception("Invalid Apaar or date of Birth, if apaar not generated, please generate or correct and enter");
                }
                if (apaarReturn.cname.ToLower() != lblName.Text.ToLower())
                {
                    txtApaar.Text = "";
                    throw new Exception("Invalid Apaar or name, if apaar not generated, please generate or correct and enter");
                }
                if (apaarReturn.gender.ToLower() != lblGender.Text.Trim().ToLower())
                {
                    txtApaar.Text = "";
                   throw new Exception("Invalid Apaar or gender, if apaar not generated, please generate or correct and enter");
                }
            }
            else
            {
                txtApaar.Text = "";
                throw new Exception("Apaar could not be validated, Try again");
            }

            if (txtReason.Text == "")
            {
                throw new Exception("Please enter Reason");
            }
            SqlConnection sqlCon = new SqlConnection(conString);
            SqlCommand cmd = new SqlCommand("updateApaarDetails", sqlCon);

            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@courseCategoryID", courseCategoryID);
            cmd.Parameters.AddWithValue("@courseId", courseID);
            cmd.Parameters.AddWithValue("@ID", regNo);
            cmd.Parameters.AddWithValue("@apaarID", apaarId);
            cmd.Parameters.AddWithValue("@updateBy", loginUserNo);

            SqlParameter outP = new SqlParameter("@msg", SqlDbType.NVarChar, 500);
            outP.Direction = ParameterDirection.Output;
            cmd.Parameters.Add(outP);

            sqlCon.Open();
            cmd.ExecuteNonQuery();
            string outputMsg = cmd.Parameters["@msg"].Value.ToString();

            if (outputMsg == "Success")
            {
                lblError.Visible    =  true ;
                lblError.Text =  "Apaar Id updated  successfully .";
                ShowAlert("Apaar ID updated");
            }
            else 
            {
                lblError.Visible    =  true ;
                lblError.Text = outputMsg;
            }

            sqlCon.Close();
            ddlCourse.SelectedIndex = 0;
            ddlCourseCategry.SelectedIndex = 0;
            txtId.Text = "";
            txtReason.Text = "";
            txtApaar.Text = "";
            gvMain.DataBind();
           
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }
}