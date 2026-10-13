using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Objects;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Transactions;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class HO_UpdateReqPaymentReconcillation : BasePage
{
   
    Int32 currentRoleId = 0;
    Int32 matchedDuration = 10;
    Int32 totalRecordsCount = 0;
    Int32 reconcilledRecordsCount = 0;
    Int32 refundValidateRecordCount = 0;
    Int32 isManualSettledRecordcount = 0;
    String TxReferencenumber = "";
    String Productcode = "";
    String BankID = "";
    String BankReferenceNo = "";
    String RefundfileName;
    String txtFilePath;
    String TransactionDate = "";
    FileStream stream = null;
    StreamWriter writer = null;
    StringBuilder appIdList = new StringBuilder();
    StringBuilder appIdList1 = new StringBuilder();
    StringBuilder appIdList2 = new StringBuilder();
    StringBuilder appIdList3 = new StringBuilder();
    StringBuilder appIdList4 = new StringBuilder();
    StringBuilder appIdList5 = new StringBuilder();
    int NotValidateRecords = 0;


    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            //if (IsSessionAlive() == false)
            //    Response.Redirect("../Index.aspx");
            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            //if (!UserManager.HasRight(currentRoleId, enmRight.View))
            //{
            //    Response.Write("Sorry! You don't have rights  to view this page");
            //    Response.End();
            //}
            if (!Page.IsPostBack)
            {
                bindpaymentmode();
                //ddlpaymentmode.Items.RemoveAt(1); // temporary
                BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Updation Request Payment Reconcillation", "", ""));
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }

    }

    protected void bindpaymentmode()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                Int32 multicheque = Convert.ToInt32(enmPaymentMode.MultiCityCheque);
                Int32 cash = Convert.ToInt32(enmPaymentMode.Cash);
                Int32 DemandDraft = Convert.ToInt32(enmPaymentMode.DemandDraft);
                Int32 NEFTRTGS = Convert.ToInt32(enmPaymentMode.NEFTRTGS);
                Int32 CSCSPV =  Convert.ToInt32(enmPaymentMode.CSCSPV);

                ListItem lst = new ListItem("--Select One--", "0");
                //var Category = from p in context.PaymentModes
                //               where p.ID != multicheque && p.ID != cash && p.ID != DemandDraft && p.ID != NEFTRTGS && p.ID != CSCSPV && p.Visible==true
                //               orderby (p.Name)
                //               select new { ValueField = p.ID, TextField = p.Name };

                var Category = from p in context.PaymentModes
                               where p.ID == 2 || p.ID == 6
                               orderby p.Name
                               select new { ValueField = p.ID, TextField = p.Name };

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlpaymentmode, Category, lst);
            };
        }
        catch (Exception ex) 
        {
            ShowAlert(ex.Message);  
        }
    }

    //payment reconciliation
    protected void btnSave_Click(object sender, EventArgs e)
    {

        try
        {
            ProcessTransactionData();
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message.ToString());
        }

    }

    protected void ProcessTransactionData()
    {
        try
        {
            BreadCrumb1.Render();
            int PaymentPaid = Convert.ToInt32(enmPaymentStatus.Paid);
            List<string> refernce3 = new List<string>();
            //Previous code
            //refernce3.Add("REGN01");
            //refernce3.Add("EXAM01");
            string[] arr = new string[10];
            arr[4] = "<font color='#A81FE9'>Incorrect Data for following Transaction-ID's </font>";
            arr[0] = "<font color='Red'> ChargeBack for following Transaction-ID's </font> ";
            arr[1] = "<font color='#E214B9'> Already Refunded for following Transaction-ID's </font>";
            arr[2] = "<font color='Green'> Status other than \"Paid not verified\" / Already Reconcilled for following Transaction-ID's </font>";
            arr[3] = "<font color='Chocolate'>No record found for following Transaction-ID's </font>";
            arr[5] = "<font color='SlateBlue'> Already Settled for following Transaction-ID's </font>";
            string filepath = Server.MapPath("../UploadedFiles");
            flUpload.SaveAs(filepath + "/" + flUpload.FileName);
            string path = (filepath + "/" + flUpload.FileName);
            string ext = System.IO.Path.GetExtension(this.flUpload.PostedFile.FileName);
            string sExcelConnectionString = "";
            if (ext.ToUpper() == ".XLS")
                sExcelConnectionString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0; data source={0}; Extended Properties=\"Excel 8.0;HDR=No;IMEX=1\";", path);
            else if (ext.ToUpper() == ".XLSX")
                sExcelConnectionString = string.Format("Provider=Microsoft.ACE.OLEDB.12.0;Data Source={0};Extended Properties=\"Excel 12.0;HDR=No;IMEX=1\";", path);
            else
            {
                ShowAlert("Please Choose ..XLS/.XLSX Excel File.", true);
                return;
            }
            divValidateData.Visible = true;

            btnSave.Visible = false;
            RefundfileName = "NIELIT_Refund_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".txt";
            hffilename.Value = RefundfileName;
            txtFilePath = Server.MapPath("~/Download/" + RefundfileName);
            hffilepath.Value = txtFilePath;
            if (System.IO.File.Exists(txtFilePath))
                System.IO.File.Delete(txtFilePath);
            System.IO.File.Copy(Server.MapPath("~/Download/Settlement.txt"), txtFilePath);
            stream = new FileStream(txtFilePath, FileMode.Open, FileAccess.ReadWrite);
            writer = new StreamWriter(stream);

            OleDbConnection connection = new OleDbConnection();
            OleDbCommand command = new OleDbCommand();
            connection.ConnectionString = sExcelConnectionString;
            connection.Open();
            Int32 paymodeid = Convert.ToInt32(ddlpaymentmode.SelectedValue);
            enmPaymentMode paymentMode = (enmPaymentMode)paymodeid;

            if (paymentMode == enmPaymentMode.Online)
            {
                command = new OleDbCommand("select * from [Payment Records$]", connection);
            }
            OleDbDataReader dr = command.ExecuteReader();
            Int32 transid = 0;

            try   
            {
                using (EConnectContext context = new EConnectContext())
                {
                    var ServiceID = (from r in context.Courses
                                     where r.UpdationServiceID  !=null
                                     select new
                                     {
                                         UpdationServiceID = r.UpdationServiceID
                                        
                                     }).ToList();
                    foreach (var service in ServiceID)
                    {
                        refernce3.Add(service.UpdationServiceID);
                        
                    }
                    while (dr.Read())
                    {
                        if (paymentMode == enmPaymentMode.Online)
                        {
                            if (CommonFunctions.IsNumeric(dr[7].ToString()))
                            {
                                totalRecordsCount = totalRecordsCount + 1;
                                if (!refernce3.Contains(dr[9].ToString()))
                                //if (!refernce3.Contains(dr[15].ToString()))
                                {
                                    NotValidateRecords = NotValidateRecords + 1;
                                    appIdList4.Append(dr[7].ToString() + ",");
                                    if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                        appIdList4.Append(WebUtility.HtmlDecode("<br/>"));
                                    continue;
                                }
                                else
                                {
                                    transid = Convert.ToInt32(dr[7]);
                                }
                            }
                            else
                            {
                                continue;
                            }
                            using (TransactionScope scope = new TransactionScope(TransactionScopeOption.Required, TimeSpan.FromSeconds(900)))
                            {
                                var online = (from r in context.OnlineTransaction
                                              join d in context.DemandNotes
                                              on r.DemandNoteID equals d.ID
                                              where r.ID == transid
                                              select new
                                              {
                                                  responseCode = r.ResponseStatusCode == null ? "" : r.ResponseStatusCode,
                                                  demannotePaymentstatus = d.PaymentStatusID,
                                                  ID = r.ID,
                                                  Amount = r.Amount,
                                                  DemandNoteID = r.DemandNoteID,
                                                  ReferenceNumber = r.ReferenceNumber,
                                                  RequestDate = r.RequestDate,
                                                  ResponseStatusMessage = r.ResponseStatusMessage,
                                                  IsSettled = r.IsSettled,                                                
                                              }).FirstOrDefault();

                                if (online != null)
                                {
                                    TxReferencenumber = dr[5].ToString();
                                    Productcode = dr[4].ToString();
                                    BankID = "";
                                    BankReferenceNo = "";
                                    TransactionDate = dr[11].ToString();                                                          

                                    if ((online.responseCode.Trim() != "0300" && online.ResponseStatusMessage != "Success") || (online.demannotePaymentstatus == Convert.ToInt32(enmPaymentStatus.Pending)))
                                    {
                                        if (IsRefundable(online.DemandNoteID, online.IsSettled, TransactionDate))
                                        {
                                            try
                                            {
                                                AddInRefund(online.ID, TxReferencenumber, Productcode, BankID, BankReferenceNo, TransactionDate);
                                            }
                                            catch
                                            {
                                                NotValidateRecords = NotValidateRecords + 1;
                                                appIdList4.Append(transid.ToString() + ",");
                                                if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                                    appIdList4.Append(WebUtility.HtmlDecode("<br/>"));
                                            }
                                        }
                                        else
                                        {
                                            try
                                            {
                                                SettleManually(online.ID, TxReferencenumber, Productcode, BankID, BankReferenceNo, TransactionDate);
                                            }
                                            catch
                                            {
                                                NotValidateRecords = NotValidateRecords + 1;
                                                appIdList4.Append(transid.ToString() + ",");
                                                if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                                    appIdList4.Append(WebUtility.HtmlDecode("<br/>"));
                                            }
                                        }
                                    }//if end
                                    else
                                    {
                                        try
                                        {
                                            if (online.responseCode.Trim() == "0300")
                                            {
                                                if (IsSuccessRefundable(online.ID, online.IsSettled))
                                                {
                                                    try
                                                    {
                                                        AddInRefund(online.ID, TxReferencenumber, Productcode, BankID, BankReferenceNo, TransactionDate);
                                                    }
                                                    catch
                                                    {
                                                        NotValidateRecords = NotValidateRecords + 1;
                                                        appIdList4.Append(transid.ToString() + ",");
                                                        if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                                            appIdList4.Append(WebUtility.HtmlDecode("<br/>"));
                                                    }
                                                }
                                                else
                                                {
                                                    if (context.OnlineTransaction.Any(s => s.ID == online.ID && s.ReferenceNumber == online.ReferenceNumber && s.Amount == online.Amount && System.Data.Entity.DbFunctions.TruncateTime(s.RequestDate) == System.Data.Entity.DbFunctions.TruncateTime(online.RequestDate)))
                                                    {
                                                        DemandNote demandNote = context.DemandNotes.Find(online.DemandNoteID);
                                                       if (demandNote != null)
                                                       {
                                                           if (demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.PaidButNotVerified))
                                                           {
                                                               reconcilledRecordsCount = reconcilledRecordsCount + 1;
                                                               demandNote.PaymentStatusID = Convert.ToInt32(enmPaymentStatus.Paid);

                                                                OnlineTransaction onlinetransaction = context.OnlineTransaction.Find(online.ID);
                                                                //onlinetransaction.SettledOn = DateTime.Now;
                                                                //vcode 22-12-2022
                                                                onlinetransaction.IsSettled = true;
                                                                onlinetransaction.SettledBy = Convert.ToInt32(Session["UserID"]);
                                                                onlinetransaction.SettledOn = DateTime.Now;
                                                                onlinetransaction.SettledFileName = DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + flUpload.FileName;
                                                                //22-12-2022
                                                                if (demandNote.ApplicationTypeID == Convert.ToInt32(enmApplicationType.UpdateRegistrationApplication))
                                                                {
                                                                    var application = context.candidateUpdateRequest.Where(s => s.demandNoteID == demandNote.ID);
                                                                    if (application != null)
                                                                    {
                                                                        Int32 statusID = 0; 
                                                                        statusID = Convert.ToInt32(enmCandidateUpdateRequestStatus.Feesverifiedbyaccounts);                                                                               
                                                                        Boolean Verified = true;
                                                                        DateTime feesVerifiedOn = DateTime.Now;
                                                                        Int32 feesVerifiedBy = Convert.ToInt32(Session["RoleID"]);

                                                                        //context.Database.ExecuteSqlCommand("Update candUpdateRequest set  paymentStatusID = " + PaymentPaid +  ",requestStatusID = " + statusID  + ",feesVerified = " + Verified + ",feesVerifiedOn = " + feesVerifiedOn + ",feesVerifiedBy = " + feesVerifiedBy + " Where demandNoteID = " + demandNote.ID);
                                                                        context.Database.ExecuteSqlCommand(
                                                                                                            @"UPDATE candUpdateRequest
                                                                                                            SET paymentStatusID = @p0,
                                                                                                                requestStatusID = @p1,
                                                                                                                feesVerified = @p2,
                                                                                                                feesVerifiedOn = @p3,
                                                                                                                feesVerifiedBy = @p4
                                                                                                            WHERE demandNoteID = @p5",
                                                                                                            PaymentPaid,
                                                                                                            statusID,
                                                                                                            Verified,
                                                                                                            feesVerifiedOn,
                                                                                                            feesVerifiedBy,
                                                                                                            demandNote.ID);
                                                                        context.SaveChanges();
                                                                    }
                                                                }
                                                               //saving demand note 
                                                               context.Entry(demandNote).State = System.Data.Entity.EntityState.Modified;
                                                               context.SaveChanges();

                                                               //saving online transaction
                                                               context.Entry(onlinetransaction).State = System.Data.Entity.EntityState.Modified;
                                                               context.SaveChanges();

                                                           }
                                                           else
                                                           {
                                                               NotValidateRecords = NotValidateRecords + 1;
                                                               appIdList2.Append(transid.ToString() + ",");
                                                               if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                                                   appIdList2.Append(WebUtility.HtmlDecode("<br/>"));
                                                           }

                                                       }
                                                       else
                                                       {
                                                           NotValidateRecords = NotValidateRecords + 1;
                                                           appIdList3.Append(transid.ToString() + ",");
                                                           if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                                               appIdList3.Append(WebUtility.HtmlDecode("<br/>"));
                                                       }
                                                    }
                                                    else
                                                    {
                                                        NotValidateRecords = NotValidateRecords + 1;
                                                        appIdList4.Append(transid.ToString() + ",");
                                                        if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                                        appIdList4.Append(WebUtility.HtmlDecode("<br/>"));
                                                    }
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            NotValidateRecords = NotValidateRecords + 1;
                                            appIdList4.Append(transid.ToString() + ",");
                                            if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                                appIdList4.Append(WebUtility.HtmlDecode("<br/>"));
                                        }
                                    }
                                } 
                                else
                                {
                                    NotValidateRecords = NotValidateRecords + 1;
                                    appIdList3.Append(transid.ToString() + ",");
                                    if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                    appIdList3.Append(WebUtility.HtmlDecode("<br/>"));
                                }
                                scope.Complete();
                            };
                          
                        }
                    }

                };

                lblTotalRecords.Text = totalRecordsCount.ToString();
                lblSettledRecords.Text = reconcilledRecordsCount.ToString();
                lblRefundRecords.Text = refundValidateRecordCount.ToString() + " <b> ( Excluding ChargeBack Transactions ) <b/> ";

                if (refundValidateRecordCount > 0)
                    btndownload.Visible = true;
                else
                    btndownload.Visible = false;
                lblManSet.Text = isManualSettledRecordcount.ToString();
                lblFailRecordsCount.Text = ((totalRecordsCount) - (reconcilledRecordsCount + refundValidateRecordCount + isManualSettledRecordcount)).ToString();

                //showing Summary
                if (appIdList4.Length > 0)
                    lblFailedRecords.Text = "<b>" + arr[4].ToString() + ":-<br/>" + appIdList4.ToString().TrimEnd(',').ToString() + "<b/>";

                if (appIdList3.Length > 0)
                {
                    if (lblFailedRecords.Text.Length > 0)
                        lblFailedRecords.Text += "<br/>";
                    lblFailedRecords.Text += "<b>" + arr[3].ToString() + ":-<br/>" + appIdList3.ToString().TrimEnd(',').ToString() + "<b/>";
                }

                if (appIdList2.Length > 0)
                {
                    if (lblFailedRecords.Text.Length > 0)
                        lblFailedRecords.Text += "<br/>";
                    lblFailedRecords.Text += "<b>" + arr[2].ToString() + ":-<br/>" + appIdList2.ToString().TrimEnd(',').ToString() + "<b/>";
                }

                if (appIdList1.Length > 0)
                {
                    if (lblFailedRecords.Text.Length > 0)
                        lblFailedRecords.Text += "<br/>";
                    lblFailedRecords.Text += "<b>" + arr[1].ToString() + ":-<br/>" + appIdList1.ToString().TrimEnd(',').ToString() + "<b/>";
                }

                if (appIdList.Length > 0)
                {
                    if (lblFailedRecords.Text.Length > 0)
                        lblFailedRecords.Text += "<br/>";
                    lblFailedRecords.Text += "<b>" + arr[0].ToString() + "</b>" + ":-<br/>" + appIdList.ToString().TrimEnd(',').ToString() + "<b/>";
                }

                if (appIdList5.Length > 0)
                {
                    if (lblFailedRecords.Text.Length > 0)
                        lblFailedRecords.Text += "<br/>";
                    lblFailedRecords.Text += "<b>" + arr[5].ToString() + "</b>" + ":-<br/>" + appIdList5.ToString().TrimEnd(',').ToString() + "<b/>";
                }

                writer.Close();
                stream.Close();

            }//try end
            catch (Exception ex)
            {
                ShowAlert(ex.Message, true);
            }
            finally
            {
                dr.Close();
                dr.Dispose();
                command.Dispose();
                connection.Close();
                connection.Dispose();
                System.IO.File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    protected Boolean IsSuccessRefundable(Int64 onlineTransactionID, Boolean IsSettled)
    {
        if (!IsSettled)
        { 
            try
            {
                  using (EConnectContext context = new EConnectContext())
                  {
                      Int64 demandID = context.OnlineTransaction.Find(onlineTransactionID).DemandNoteID;            
                      var UpdatationRequestReg = context.candidateUpdateRequest.Where(s => s.demandNoteID == demandID).ToList();         

                      if (UpdatationRequestReg.Count() > 0)
                      {
                          var demandNote = context.DemandNotes.Find(demandID);
                          if (demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.PaidButNotVerified) && demandNote.OnlineTransactionID == onlineTransactionID)
                              return false;
                          else
                              return true;
                      }
                      else
                      {
                          return true;
                      }
                  };
            }
            catch
            {
               return false;
            }
        }     
        return false;
    }

    protected void SettleManually(Int64 OnlineTransactionId, String TxReferencenumber, String Productcode, String BankID, String BankReferenceNo, String TransactionDate)
    {

        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                var online = context.OnlineTransaction.Find(OnlineTransactionId);
                if (online != null && online.ResponseStatusCode != "0300" && online.ResponseStatusMessage != "Success" && !online.IsSettled)
                {
                    try
                    {
                        DemandNote demandNote = context.DemandNotes.Find(online.DemandNoteID);
                        if (demandNote != null)
                        {
                            Int32 UpdatationRequestReg = context.candidateUpdateRequest.Where(s => s.demandNoteID == demandNote.ID).Count();
                          
                            if ((demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.Pending) || demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.PaidButNotVerified)) && (UpdatationRequestReg > 0))
                            {
                                DateTime createdDate = DateTime.Now;
                                Int32 createdByID = Convert.ToInt32(Session["UserID"]);//Account user id
                                var trans = (from r in context.OnlineTransaction
                                             where r.DemandNoteID == demandNote.ID && r.ResponseStatusCode == "0300" && r.ResponseStatusMessage == "Success"
                                             select r);
                                if (trans.Count() <= 0)
                                {//creating history of the online_transaction
                                    SqlParameter[] para1 ={
                                    new SqlParameter("@createdByID",createdByID),
                                     new SqlParameter("@createdDate",createdDate),
                                      new SqlParameter("@ID",online.ID)
                                       };
                                    context.Database.ExecuteSqlCommand("insert into Online_Transaction_History (Request_Date,Demand_Note_ID,Amount,Request_Parameters,Response_Parameters,Response_Date,Reference_Number,Response_Status_Code,Response_Status_Message,Created_By,Is_Settled,Settled_By,Settled_On,Settled_FileName,Transaction_ID,History_Created_By,History_Created_on) (select s.Request_Date,s.Demand_Note_ID,s.Amount,s.Request_Parameters,s.Response_Parameters,s.Response_Date,s.Reference_Number,s.Response_Status_Code,s.Response_Status_Message,s.Created_By, s.Is_Settled, s.Settled_By, s.Settled_On,s.Settled_FileName,s.ID, @createdByID  , @createdDate  from online_transaction s where s.id = @ID)", para1);
                                    //    context.Database.ExecuteSqlCommand("insert into Online_Transaction_History (Request_Date,Demand_Note_ID,Amount,Request_Parameters,Response_Parameters,Response_Date,Reference_Number,Response_Status_Code,Response_Status_Message,Created_By,Is_Settled,Settled_By,Settled_On,Settled_FileName,Transaction_ID,History_Created_By,History_Created_on) (select s.Request_Date,s.Demand_Note_ID,s.Amount,s.Request_Parameters,s.Response_Parameters,s.Response_Date,s.Reference_Number,s.Response_Status_Code,s.Response_Status_Message,s.Created_By, s.Is_Settled, s.Settled_By, s.Settled_On,s.Settled_FileName,s.ID, " + createdByID + " , '" + createdDate + "' from online_transaction s where s.id = " + online.ID + ")");
                                    context.SaveChanges();

                                    string[] date = TransactionDate.ToString().Substring(0, 10).Split('/');
                                    DateTime date1 = new DateTime(Convert.ToInt32(date[2]), Convert.ToInt32(date[1]), Convert.ToInt32(date[0]));
                                    online.ResponseDate = date1;
                                    online.ReferenceNumber = Convert.ToString(TxReferencenumber).Trim();
                                    online.ResponseStatusCode = "0300";
                                    online.ResponseStatusMessage = "Success";
                                    online.IsSettled = true;
                                    online.SettledBy = Convert.ToInt32(Session["UserID"]);
                                    online.SettledOn = DateTime.Now;
                                    online.SettledFileName = DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + flUpload.FileName;

                                    // Updating UpdateRequestDemandNote and candUpdateRequest Status
                                    DemandNote objdemandnote = context.DemandNotes.Find(online.DemandNoteID);
                                    
                                    objdemandnote.OnlineTransactionID = online.ID;
                                    objdemandnote.PaymentStatusID = Convert.ToInt32(enmPaymentStatus.Paid);
                                    objdemandnote.PaymentModeID = Convert.ToInt32(enmPaymentMode.Online);
                                    Int32 statusID = 0;
                                  
                                        if (objdemandnote.enmApplicationType == enmApplicationType.UpdateRegistrationApplication)
                                        {
                                          if (objdemandnote.enmDemandNoteType == enmDemandNoteType.Single)
                                          {
                                              statusID = Convert.ToInt32(enmCandidateUpdateRequestStatus.Feesverifiedbyaccounts);
                                            Int32 feesVerifiedBy = Convert.ToInt32(Session["RoleID"]);

                                            context.Database.ExecuteSqlCommand(" Update candUpdateRequest set  paymentStatusID = " + Convert.ToInt32(enmPaymentStatus.Paid) + "," +
                                                                            "requestStatusID=" + statusID + "," + "feesVerified=" + true + "," + "feesVerifiedOn=" + DateTime.Now +
                                                                            "," + "feesVerifiedBy=" + feesVerifiedBy + " Where demandNoteID = " + demandNote.ID);
                                              context.SaveChanges();
                                          }
                                        }
                    

                                    //saving demand note 
                                    context.Entry(demandNote).State = System.Data.Entity.EntityState.Modified;
                                    context.SaveChanges();

                                    //saving online transaction
                                    context.Entry(online).State = System.Data.Entity.EntityState.Modified;
                                    context.SaveChanges();

                                    isManualSettledRecordcount = isManualSettledRecordcount + 1;
                                }
                                else
                                {
                                    NotValidateRecords = NotValidateRecords + 1;
                                    appIdList5.Append(OnlineTransactionId.ToString() + ",");
                                    if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                        appIdList5.Append(WebUtility.HtmlDecode("<br/>"));
                                }
                            }
                            else
                            {
                                NotValidateRecords = NotValidateRecords + 1;
                                appIdList2.Append(OnlineTransactionId.ToString() + ",");
                                if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                    appIdList2.Append(WebUtility.HtmlDecode("<br/>"));
                            }
                        }
                        else
                        {
                            NotValidateRecords = NotValidateRecords + 1;
                            appIdList3.Append(OnlineTransactionId.ToString() + ",");
                            if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                appIdList3.Append(WebUtility.HtmlDecode("<br/>"));
                        }
                    }
                    catch (Exception ex)
                    {
                        throw ex;
                    }
                }
                else
                {
                    NotValidateRecords = NotValidateRecords + 1;
                    appIdList3.Append(OnlineTransactionId.ToString() + ",");
                    if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                        appIdList3.Append(WebUtility.HtmlDecode("<br/>"));
                }
            };
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    protected Boolean IsRefundable(Int64 DemandNoteID, Boolean IsSettled, string transactionDate)
    {
        if (!IsSettled)
        {
            try
            {
                using (EConnectContext context = new EConnectContext())
                {
                    DemandNote demandNote = context.DemandNotes.Find(DemandNoteID);
                    if (demandNote != null)
                    {
                        if (demandNote.OnlineTransactionID.HasValue == true || demandNote.DDTransactionID.HasValue == true || demandNote.NEFTTransactionID.HasValue == true)
                        {
                            return true;
                        }
                        Int32 courseID = 0;                                              
                        //Int32 latedateOfExaminationform = Convert.ToInt32(enmActivity.LastDateOfOnlineSubmissionOfExaminationApplicationForm);
                        //Int32 latedateOfRegistrationformfee = Convert.ToInt32(enmActivity.LastDateOfSubmissionOfOnlineRegistrationApplication);
                        if (demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.Pending))
                        {
                            if (demandNote.FeeTypeID == Convert.ToInt32(enmFeeType.UpdationinCandidateData))
                            {
                                var UpdatationRequestReg = context.candidateUpdateRequest.Where(s => s.demandNoteID == demandNote.ID).ToList();
                                courseID = UpdatationRequestReg.FirstOrDefault().courseID;
                                                            
                            }
                        }
                        else
                        {
                            if (context.OnlineTransaction.Where(a => a.DemandNoteID == demandNote.ID && a.ResponseStatusCode == "0300").Count() > 0)
                                return true;
                        }
                    }

                    
                };

            }
            catch (Exception ex)
            {
                return false;
            }
           
        }
        return false;
    }

    protected void AddInRefund(Int64 OnlineTransactionId, String TxReferencenumber, String Productcode, String BankID, String BankReferenceNo, String TransactionDate)
    {

        // *** Code For Creating Refund File ****//
        BreadCrumb1.Render();
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                OnlineRefund refund;
                var online = context.OnlineTransaction.Find(OnlineTransactionId);
                var demandnote = context.DemandNotes.Find(online.DemandNoteID);
                var UpdatationRequestReg = context.candidateUpdateRequest.Where(s => s.demandNoteID == demandnote.ID).ToList();
                
                if (online != null)
                {
                    string[] date = TransactionDate.ToString().Substring(0,10).Split('/');
                    DateTime date1 = new DateTime(Convert.ToInt32(date[2]), Convert.ToInt32(date[1]), Convert.ToInt32(date[0]));
                    Boolean makeRefund = false;
                    Boolean ChargeBack = false;
                    if (online.ResponseStatusCode != "0300" || online.ResponseStatusCode == null)
                    {
                        makeRefund = true;
                    }
                    else if ((online.ResponseStatusCode == "0300") && (demandnote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.Pending)))
                    {
                        makeRefund = true;
                    }
                    else if ((online.ResponseStatusCode == "0300") && (demandnote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.PaidButNotVerified)))
                    {
                        makeRefund = true;
                    }
                    else if ((online.ResponseStatusCode == "0300") && (demandnote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.Paid)) && (UpdatationRequestReg.Count() == 0 ))
                    {
                        makeRefund = true;
                    }
                    else if (demandnote.OnlineTransactionID.HasValue == true || demandnote.DDTransactionID.HasValue == true || demandnote.NEFTTransactionID.HasValue == true)
                    {
                        makeRefund = true;
                    }

                    if (makeRefund)
                    {
                        if (context.Online_ChargeBackTransactions.Where(a => a.Ref1 == online.ID).Count() > 0)
                        {
                            ChargeBack = true;
                            makeRefund = false;
                            NotValidateRecords = NotValidateRecords + 1;
                            appIdList.Append(OnlineTransactionId.ToString() + ",");
                            if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                appIdList.Append(WebUtility.HtmlDecode("<br/>"));
                        }
                    }

                    if (makeRefund)
                    {
                        refund = new OnlineRefund();
                        Boolean getRefund = false;
                        var refunRecord = context.OnlineRefunds.Where(s => s.TransactionID == online.ID);
                        if (refunRecord == null || refunRecord.Count() == 0)
                        {
                            refund.BankID = BankID;
                            refund.Bank_Ref_No = BankReferenceNo;
                            refund.ProductID = Productcode;
                            refund.RefundDate = DateTime.Now;
                            refund.TransactionDate = date1;
                            refund.TransactionAmount = Convert.ToInt64(online.Amount * 100);
                            refund.TransactionID = online.ID;
                            refund.Txt_Ref_No = TxReferencenumber;
                            //Double refundamount = Convert.ToDouble(dr[7].ToString());
                            // on 08-07-2022 vishal
                            if (online.ResponseParameters != null)
                            {
                                string RespPara = "", refundAmt = "";
                                decimal refundAmount = 0;
                                RespPara = Convert.ToString(online.ResponseParameters);
                                //Added additional check 4 Aug 2023 
                                //In case response is received check if req amt and resp amt match , refund else reqAmt may be refunded
                                string Reqpara = "";

                                if (online.RequestParameters != null)
                                {
                                    Reqpara = online.RequestParameters.ToString();
                                    String[] arrayRequest = Reqpara.Split('|');
                                    string amt1 = arrayRequest[3].ToString();
                                    String[] arrayResponse = RespPara.Split('|');
                                    refundAmt = arrayResponse[4].ToString();
                                    if (amt1 != refundAmt)
                                        refundAmt = amt1;
                                }
                                refundAmount = Convert.ToDecimal(refundAmt);
                                refund.Refund_Amount = Convert.ToInt64(refundAmount * 100);
                            }
                            else
                            {

                                refund.Refund_Amount = Convert.ToInt64(online.Amount * 100);
                            }
                            // on 08-07-2022 vishal
                            context.OnlineRefunds.Add(refund);
                            context.SaveChanges();
                            //}
                            //else
                            //{
                            //    refund = context.OnlineRefunds.Where(s => s.TransactionID == online.ID).FirstOrDefault();
                            //}
                            getRefund = true;
                        }
                        else
                        {
                            if (refunRecord.FirstOrDefault().BillDeskRefundDate.HasValue)
                            {
                                NotValidateRecords = NotValidateRecords + 1;
                                appIdList1.Append(OnlineTransactionId.ToString() + ",");
                                if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                    appIdList1.Append(WebUtility.HtmlDecode("<br/>"));
                            }
                            else
                            {
                                getRefund = true;
                                refund = refunRecord.FirstOrDefault();
                            }
                        }
                        if (getRefund)
                        {
                            refundValidateRecordCount = refundValidateRecordCount + 1;
                            //download of refund file
                            writer.Write(TxReferencenumber.ToString());
                            writer.Write(",");
                            string year = date1.Year.ToString();
                            string month = date1.Month.ToString();
                            string day = date1.Day.ToString();
                            string finaldate = year + month + day;
                            writer.Write(finaldate);
                            writer.Write(",");
                            writer.Write(OnlineTransactionId.ToString());
                            writer.Write(",");
                            writer.Write(refund.TransactionAmount.ToString());
                            writer.Write(",");
                            writer.Write(refund.Refund_Amount.ToString());
                            writer.WriteLine();
                        }
                    }
                    else
                    {
                        if (!ChargeBack)
                        {
                            NotValidateRecords = NotValidateRecords + 1;
                            appIdList2.Append(OnlineTransactionId.ToString() + ",");
                            if (NotValidateRecords % 10 == 0 && NotValidateRecords > 0)
                                appIdList2.Append(WebUtility.HtmlDecode("<br/>"));
                        }
                    }
                }
            };
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        try
        {
            BreadCrumb1.Render();
            ddlpaymentmode.SelectedValue = "0";
            divValidateData.Visible = false;
            btndownload.Visible = false;
            btnSave.Visible = true;
            lblFailedRecords.Text = string.Empty;
            lblRefundRecords.Text = string.Empty;
            lblSettledRecords.Text = lblManSet.Text = lblTotalRecords.Text = lblFailRecordsCount.Text = string.Empty;
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

    #region comment22-12-2022
    //protected void btnValidate_Click(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        divValidateData.Visible = true;
    //        btnSave.Visible = true;
    //        BreadCrumb1.Render();
    //        btnValidate.Visible = false;
    //        string filepath = Server.MapPath("../UploadedFiles");
    //        flUpload.SaveAs(filepath + "/" + flUpload.FileName);
    //        string path = (filepath + "/" + flUpload.FileName);
    //        string ext = System.IO.Path.GetExtension(this.flUpload.PostedFile.FileName);
    //        string sExcelConnectionString = "";
    //        if (ext.ToUpper() == ".XLS")
    //            sExcelConnectionString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0; data source={0}; Extended Properties=\"Excel 8.0;HDR=No;IMEX=1\";", path);
    //        else if (ext.ToUpper() == ".XLSX")
    //            sExcelConnectionString = string.Format("Provider=Microsoft.ACE.OLEDB.12.0;Data Source={0};Extended Properties=\"Excel 12.0 Xml;HDR=No;IMEX=1\";", path);
    //        else
    //        {
    //            ShowAlert("Please Choose .XLS/.XLSX Excel File.", true);
    //            return;
    //        }
    //        OleDbConnection connection = new OleDbConnection();
    //        OleDbCommand command = new OleDbCommand();
    //        connection.ConnectionString = sExcelConnectionString;
    //        connection.Open();
    //        Int32 paymodeid = Convert.ToInt32(ddlpaymentmode.SelectedValue);
    //        enmPaymentMode paymentMode = (enmPaymentMode)paymodeid;
    //        if (paymentMode == enmPaymentMode.Online)
    //        {
    //            command = new OleDbCommand("select * from [Payment Records$]", connection);
    //        }
    //        //else if (paymentMode == enmPaymentMode.CSCSPV)
    //        //{
    //        //    command = new OleDbCommand("select * from [NIELIT Transaction Report$]", connection);
    //        //}
    //        OleDbDataReader dr = command.ExecuteReader();
    //        int TotalRecords = 0;
    //        int ValidateRecords = 0;
    //        int NotValidateRecords = 0;
    //        Int32 transid = 0;
    //        int failedRecordCount = 0;
    //        string FaildRecords = "No record found for transactionIDs:-";
    //        try
    //        {
    //            using (TransactionScope scope = new TransactionScope())
    //            {
    //                using (EConnectContext context = new EConnectContext())
    //                {
    //                    while (dr.Read())
    //                    {
    //                        if (paymentMode == enmPaymentMode.Online)
    //                        {
    //                            if (CommonFunctions.IsNumeric(dr[7].ToString()))
    //                            {
    //                                TotalRecords = TotalRecords + 1;
    //                                transid = Convert.ToInt32(dr[7]);
    //                            }
    //                            else
    //                            {
    //                                continue;
    //                            }
    //                            //var online = (from r in context.OnlineTransaction
    //                            //              where r.ID == transid && r.ResponseStatusCode.ToUpper().Trim() == "0300".ToUpper().Trim()
    //                            //              select r).FirstOrDefault();
    //                            var online = context.OnlineTransaction.Find(transid);
    //                            if (online.ResponseStatusCode == "0300")
    //                            {
    //                                UpdateRequestDemandNote demandNote = context.UpdateRequestDemandNotes.Find(online.DemandNoteID);
    //                                if (demandNote != null)
    //                                {
    //                                    if (demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.PaidButNotVerified))
    //                                    {
    //                                        if (context.OnlineTransaction.Any(s => s.ID == online.ID && s.ReferenceNumber == online.ReferenceNumber && s.Amount == online.Amount && System.Data.Entity.DbFunctions.TruncateTime(s.RequestDate) == System.Data.Entity.DbFunctions.TruncateTime(online.RequestDate)))
    //                                        {
    //                                            ValidateRecords = ValidateRecords + 1;
    //                                        }
    //                                        else
    //                                        {
    //                                            NotValidateRecords = NotValidateRecords + 1;
    //                                        }
    //                                    }
    //                                    else
    //                                    {
    //                                        NotValidateRecords = NotValidateRecords + 1;
    //                                    }
    //                                }
    //                            }
    //                            else
    //                            {
    //                                FaildRecords += transid.ToString();
    //                                FaildRecords += ",";
    //                                failedRecordCount++;
    //                                if (failedRecordCount % 25 == 0)
    //                                    FaildRecords += WebUtility.HtmlDecode("<br/>");
    //                            }
    //                        }
    //                        ///////////////////////////////////////////////////////////////////////////////////////
    //                        //else if (paymentMode == enmPaymentMode.CSCSPV)
    //                        //{
    //                        //    if (CommonFunctions.IsNumeric(dr[8].ToString()))
    //                        //    {
    //                        //        TotalRecords = TotalRecords + 1;
    //                        //        transid = Convert.ToInt32(dr[8]);
    //                        //    }
    //                        //    else
    //                        //    {
    //                        //        continue;
    //                        //    }
    //                        //    //var csc = (from r in context.CSCTransactions
    //                        //    //           where r.ID == transid && (r.ResponseStatus.Value == 100 || r.ResponseStatus.Value == 0)
    //                        //    //           select r).FirstOrDefault();
    //                        //    var csc = context.CSCTransactions.Find(transid);

    //                        //    if (csc.ResponseStatus.Value == 100 || csc.ResponseStatus.Value == 0)
    //                        //    {
    //                        //        DemandNote demandNote = context.DemandNotes.Find(csc.DemandNoteID);
    //                        //        if (demandNote != null)
    //                        //        {
    //                        //            if (demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.PaidButNotVerified))
    //                        //            {
    //                        //                if (context.CSCTransactions.Any(s => s.ID == csc.ID && s.ResponseTransactionNumber == csc.ResponseTransactionNumber && s.Amount == csc.Amount && System.Data.Entity.DbFunctions.TruncateTime(s.Date) == System.Data.Entity.DbFunctions.TruncateTime(csc.Date)))
    //                        //                {
    //                        //                    ValidateRecords = ValidateRecords + 1;
    //                        //                }
    //                        //                else
    //                        //                {
    //                        //                    NotValidateRecords = NotValidateRecords + 1;
    //                        //                }
    //                        //            }
    //                        //            else
    //                        //            {
    //                        //                NotValidateRecords = NotValidateRecords + 1;
    //                        //            }
    //                        //        }
    //                        //    }
    //                        //    else
    //                        //    {
    //                        //        FaildRecords += transid.ToString();
    //                        //        FaildRecords += ",";
    //                        //        failedRecordCount++;
    //                        //        if (failedRecordCount % 25 == 0)
    //                        //            FaildRecords += WebUtility.HtmlDecode("<br/>");
    //                        //    }
    //                        //}
    //                    }
    //                    scope.Complete();
    //                };
    //            };
    //            lblTotalRecords.Text = TotalRecords.ToString();
    //            //lblValidateRecords.Text = ValidateRecords.ToString();
    //            //lblNotValidate.Text = NotValidateRecords.ToString();
    //            lblFailedRecords.Text = failedRecordCount != 0 ? FaildRecords.TrimEnd(',').ToString() : "";
    //        }
    //        catch (Exception ex)
    //        {
    //            ShowAlert(ex.Message, true);
    //        }
    //        finally
    //        {
    //            dr.Close();
    //            dr.Dispose();
    //            command.Dispose();
    //            connection.Close();
    //            connection.Dispose();
    //            System.IO.File.Delete(path);
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        ShowAlert(ex.Message);
    //    }
    //}
    #endregion
    protected void btndownload_Click(object sender, EventArgs e)
    {
        try
        {
            BreadCrumb1.Render();
            if (lblRefundRecords.Text != "0")
            {
                Response.AddHeader("content-disposition", "attachment;filename=" + hffilename.Value);
                Response.ContentType = "text/plain";
                Response.Charset = "UTF-8";
                Response.WriteFile(hffilepath.Value);
                Response.End();
            }
        }
        catch (Exception ex)
        {
            ShowAlert(ex.Message);
        }
    }

}