using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Transactions;
using System.Web.UI.WebControls;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;
using Ionic.Zip;
using System.Configuration;
using System.Data.SqlClient;


public partial class ModuleCertificateData : BasePage
{
    UserType loginUserType;
    Int64 entityID = 0;
    Int32 currentRoleId = 0;
    Int32 loginUserNo = 0;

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
            // Lets ModuleCertificateData.ashx know this user passed this page's View-right check
            Session["ModuleCertificateData_AllowedRole"] = currentRoleId;
            loginUserType = (UserType)Session["UserType"];
            entityID = Convert.ToInt64(Session["EntityID"]);
            if (!IsPostBack)
            {
                ModuleCertificateRequestEntryAuto();
                BindCourseLevel();
                BindNewRequest();
            }
        }
        catch (Exception) { }
    }

    void ModuleCertificateRequestEntryAuto()
    {
        try
        {
            string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection Conn = new SqlConnection(constr))
            {
                using (SqlCommand cmd = new SqlCommand("ModuleCertificateRequestEntryAuto", Conn))
                {
                    Conn.Open();
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }

    }

    protected void BindCourseLevel()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {

                ListItem lst = new ListItem("--Select One--", "0");
                var level = from p in context.Courses
                            where p.CourseCategoryID == 1
                            orderby (p.ID)
                            select new { ValueField = p.ID, TextField = p.Code };

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseName, level.Distinct(), lst);
            };
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected void BindNewRequest()
    {
        try
        {
            using (var context = new EConnectContext())
            {
                btnProcess.Visible = false; ;
                Int32 PayStatus = Convert.ToInt32(enmPaymentStatus.Paid);
                var application = (from p in context.ModuleCertificateRequests
                                   where (p.PaymentStatusID == PayStatus || p.PaymentStatusID == 5)
                                   && p.BatchID == null && p.IsBlocked != true
                                   group p by new { p.CourseID, p.Course.Name } into c
                                   select new { CourseId = c.Key.CourseID, CourseName = c.Key.Name, RequestCount = c.Count(p => p.BatchID == null) });
                application = application.OrderBy(p => p.CourseId);
                PagingBar1.Bind(application, ref gbapplicant);
                uPnlGrid1.Update();
                uPnlNavigation.Update();

                if (application.Count() > 0)
                { btnProcess.Visible = true; }
            }
        }
        catch (Exception ex) { ShowAlert(ex.Message); }
    }

    protected void ModuleBatchAssignment(Int32 CourseId)
    {
        //int BatchId = 0;
        //Int32 PayStatus = Convert.ToInt32(enmPaymentStatus.Paid);
        //using (TransactionScope scope = new TransactionScope())
        //{
        //    using (var context = new EConnectContext())
        //    {
        //        //var unaggignedrequest = (from p in context.ModuleCertificateRequests
        //        //                         where p.BatchID == null
        //        //                         && p.CourseID == CourseId
        //        //                         && p.PaymentStatusID == PayStatus
        //        //                         select p).ToList();

        //        var unaggignedrequest = (from p in context.ModuleCertificateRequests
        //                                 where p.BatchID == null
        //                                 && p.CourseID == CourseId
        //                                 && (p.PaymentStatusID == PayStatus || p.PaymentStatusID==5 )
        //                                 && p.IsBlocked ==  false
        //                                 select p).ToList();

        //        if (unaggignedrequest.Count() > 0)
        //        {
        //            ModuleCertificateBatch newbatch = new ModuleCertificateBatch();
        //            newbatch.CourseID = CourseId;
        //            newbatch.Size = unaggignedrequest.Count();
        //            newbatch.CreatedDate = DateTime.Now;
        //            context.ModuleCertificateBatchs.Add(newbatch);
        //            context.SaveChanges();

        //            BatchId = newbatch.ID;

        //            for (int i = 0; i < unaggignedrequest.Count(); i++)
        //            {
        //                ModuleCertificateRequest AssignBatch = context.ModuleCertificateRequests.Find(unaggignedrequest[i].ID);
        //                AssignBatch.BatchID = BatchId;
        //                context.Entry(AssignBatch).State = System.Data.Entity.EntityState.Modified;
        //            }
        //            context.SaveChanges();
        //        } scope.Complete();
        //    }
        //}

        try
        {
            string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection Conn = new SqlConnection(constr))
            {
                using (SqlCommand cmd = new SqlCommand("Module_certificate_batch_assign", Conn))
                {
                    Conn.Open();
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@course_id", CourseId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void ddlCourseName_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                Int32 level = Convert.ToInt32(ddlCourseName.SelectedValue);
                ListItem lst = new ListItem("--Select One--", "0");
                var batch = (context.ModuleCertificateBatchs
                            .Where(p => p.CourseID == level)
                            .OrderByDescending(p => p.ID)).ToList();

                var cbatch = batch.Select(s => new { ValueField = s.ID, TextField = string.Format("{0,-15} (count:{1,7})", s.ID, s.Size) });

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlBatchNumber, cbatch, lst);
            };
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }
    // NOTE: btnDownload_Click was removed. "Download Data" is now an AJAX call handled by
    //       ModuleCertificateData.js -> ModuleCertificateData.ashx -> App_Code/ModuleCertificateData.cs
    // Reset: clears the three selections (same idea as btnReset on downloadImages_course)
    protected void btnReset_Click(object sender, EventArgs e)
    {
        ddlCourseName.SelectedIndex = 0;
        ddlBatchNumber.Items.Clear();
        ddlBatchNumber.Items.Add(new ListItem("--Select One--", "0"));
        ddlDataFile.SelectedIndex = 0;
        LblError.Visible = false;
        uPnlGrid1.Update();
    }
    protected void btnProcess_Click(object sender, EventArgs e)
    {
        using (var context = new EConnectContext())
        {
            Int32 CourseId = 0;

            for (int i = 0; i < gbapplicant.Rows.Count; i++)
            {
                CheckBox cbx = (CheckBox)gbapplicant.Rows[i].FindControl("chkchild");
                if (cbx != null)
                {
                    if (cbx.Checked)
                    {
                        CourseId = Convert.ToInt32(gbapplicant.DataKeys[i].Value);
                        if (CourseId != 0)
                            ModuleBatchAssignment(CourseId);
                    }
                }
            }
            BindNewRequest();
        }
    }
    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            gbapplicant.PageIndex = PagingBar1.CurrentPageIndex;
            BindNewRequest();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message, true);
        }
    }
    protected void gbapplicant_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        try
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                e.Row.Cells[0].Text = ((e.Row.RowIndex + 1) + (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex)).ToString();
            }
        }
        catch (Exception ex) { ShowAlert(ex.Message); }
    }
}