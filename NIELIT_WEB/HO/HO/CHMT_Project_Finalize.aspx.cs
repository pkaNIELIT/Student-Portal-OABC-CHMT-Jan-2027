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
using EConnect.NIELIT;
using EConnect.URM;

public partial class HO_CHMT_Project_Finalize : BasePage
{
    string conString = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 loginUserNo = 0;
    Int32 currentRoleId = 0;
    protected void Page_Load(object sender, EventArgs e)
    {
        //lblError.Visible = false;
       // lblError.Text = "";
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
                BindInstitute();
            }
        }

        //  Int64 instituteId = Convert.ToInt64(ddlInstitute.SelectedValue);

    }

    protected void BindInstitute()
    {
        try
        {
            using (var context = new EConnectContext())
            {
                System.Web.UI.WebControls.ListItem lst = new System.Web.UI.WebControls.ListItem("--Select One--", "0");
                var instituteList = from p in context.CourseProjectApplications
                                    join i in context.Institutes on p.InstituteID equals i.ID
                                    where p.ApplicationStatusID == 10
                                    orderby (i.Name)
                                    select new { ValueField = i.ID, TextField = i.Name };
                instituteList = instituteList.Distinct();
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlInstitute, instituteList, lst);
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }     
    protected void BindGridView()
    {

        int instituteId = Convert.ToInt32(ddlInstitute.SelectedValue);
        using (EConnectContext context = new EConnectContext())
        {
            
            btnFinalize.Visible = true;

            Int32 statusID = 0;
            ;
            var fillCourseProjectData = (from p in context.CourseProjectApplications
                                         join d in context.CourseProjectApplicationDetails on p.ID equals d.CourseExamApplicationID
                                         where p.InstituteID == instituteId && p.ApplicationStatusID == 10  && p.ProjectReceiptEnteredDate != null 
                                         &&
                                         context.CourseProjectApplicationDetails.Any(cpad =>
                                             cpad.CourseExamApplicationID == p.ID && cpad.ModuleID == 1159 && cpad.ResultGradeID == null)
                                         select new
                                         {
                                             ID = p.ID,
                                             Registration_Number = p.RegistrationNumber,
                                             Project_Title = d.ProjectTitle,
                                             Project_Receipt_Date = d.ProjectReceiptDate,
                                             Candidate_Name = (from candidateDetail in context.RegistrationDetails
                                                               join candidate in context.Candidates on candidateDetail.CandidateID equals candidate.ID
                                                               where candidateDetail.RegistrationNo == p.RegistrationNumber
                                                               select candidate.Name).FirstOrDefault(),
                                             ApplicationStatusID = p.ApplicationStatusID
                                         }).ToList() // Execute the query to retrieve the results
                            .Select((p, index) => new
                            {
                                SrNo = index + 1, // Add sequential number
                                p.ID,
                                p.Registration_Number,
                                p.Candidate_Name,
                                p.ApplicationStatusID,
                                p.Project_Title,
                                p.Project_Receipt_Date 
                                // Project_Receipt_Date = p.Project_Receipt_Date.ToString("yyyy-MM-dd")
                                //ProjectTitle = p.ProjectTitle 
                            });
            if (fillCourseProjectData.Count() == 0)
            {
                lblErrorMsg.Text = "All Project Applications  for  this  Institute  are  finalized.";
                lblErrorMsg.Visible = true;
                btnFinalize.Visible = false;
            }
            else
            {
                lblErrorMsg.Visible = false;
            }

            PagingBar1.Bind(fillCourseProjectData, ref gvGrid);          
        }
    }
    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            gvGrid.PageIndex = PagingBar1.CurrentPageIndex;
            BindGridView();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void btnShow_Click(object sender, EventArgs e)
    {
        BindGridView();
    }
    protected void btnFinalize_Click(object sender, EventArgs e)
    {
        try
        {
            Int64 applID = 0;
            Int16 finalizedCount = 0;
            SqlConnection sqlCon = new SqlConnection(conString);
            //Int32 ApplicationStatusId = Convert.ToInt32(enmCourseProjectApplicationStatus.CHMTProjectfinalizedbyNIELIT);
            using (EConnectContext context = new EConnectContext())
            {
                sqlCon.Open();
                Int32 instituteID = Convert.ToInt32(ddlInstitute.SelectedValue);
                for (int i = 0; i < gvGrid.Rows.Count; i++)
                {
                    CheckBox cbx = (CheckBox)gvGrid.Rows[i].FindControl("chk");
                    TextBox txtF = (TextBox)gvGrid.Rows[i].FindControl("txtDate");

                    if (cbx != null)
                    {
                        if (cbx.Checked)
                        {
                            
                            applID = Convert.ToInt64(gvGrid.DataKeys[i].Values[0]);
                            Int64 registrationNumber = Convert.ToInt64(gvGrid.Rows[i].Cells[1].Text);

                            using (SqlCommand cmd = new SqlCommand("CHMT_Project_Finalization", sqlCon))
                            {
                                cmd.CommandType = CommandType.StoredProcedure;
                                cmd.Parameters.AddWithValue("@InstituteId", instituteID);
                                cmd.Parameters.AddWithValue("@regNo", registrationNumber);
                                cmd.Parameters.AddWithValue("@ApplId", applID);

                                SqlParameter msgOut = new SqlParameter("@msgOut", SqlDbType.VarChar, 1000);
                                msgOut.Direction = ParameterDirection.Output;
                                cmd.Parameters.Add(msgOut);
                               
                                cmd.ExecuteNonQuery();

                                string msg = cmd.Parameters["@msgOut"].Value as string;

                                if (!string.IsNullOrEmpty(msg))
                                {
                                    lblErrorMsg.Visible = true;
                                    lblErrorMsg.Text = msg;
                                }
                                else
                                {
                                    finalizedCount += 1;
                                    // ShowAlert(finalizedCount + " application(s)  finalized successfully.", true);
                                    // sqlCon.Close();
                                }
                            }                   
                        }
                                                               
                    }
                }

                sqlCon.Close();
                context.SaveChanges();

                if (finalizedCount > 0)
                {
                    ShowAlert(finalizedCount + " application(s) finalized successfully.", true);
                }
            };

            BindGridView();          
        }

        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
       
    }

   
}