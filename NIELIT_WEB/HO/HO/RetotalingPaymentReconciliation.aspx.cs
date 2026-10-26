using AjaxControlToolkit;
using EConnect;
using EConnect.DAL;
using EConnect.URM;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.DataVisualization.Charting;
using System.Web.UI.WebControls;

public partial class HO_RetotalingPaymentReconciliation : BasePage
{
    private string _connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    protected string requestURL = "https://eazypay.icicibank.com/EazyPGVerify?";
    string merchant_ID = "394294";

    private class ApiResponse
    {
        public string status { get; set; }
        public string ezpaytranid { get; set; }
        public string amount { get; set; }
        public string trandate { get; set; }
        public string pgrefno { get; set; }
        public string PaymentMode { get; set; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsSessionAlive() == false)
            Response.Redirect("../Index.aspx");

        int currentRoleId = Convert.ToInt32(Session["RoleID"]);
        if (!EConnect.URM.UserManager.HasRight(currentRoleId, enmRight.View))
        {
            //Response.Write("Sorry! You don't have rights to view this page");
            //Response.End();
        }

        if (!Page.IsPostBack)
        {
            bindpaymentmode();
            BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Re-Totaling & Disclosure Reconciliation", "", ""));
        }
    }

    protected void bindpaymentmode()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                ListItem lst = new ListItem("--Select One--", "0");
                var Category = from p in context.Paymentgateways
                               orderby (p.ID)
                               select new { ValueField = p.ID, TextField = p.Description };

                EConnect.Utils.Common.ControlUtility.BindListObject(ddlpaymentmode, Category, lst);
            }
        }
        catch { }
    }

    protected async void btnSave_Click(object sender, EventArgs e)
    {
        if (ddlpaymentmode.SelectedValue == "0")
        {
            lblMsg.Text = "Please select Payment Mode.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }

        bool isIcici = (ddlpaymentmode.SelectedItem != null && ddlpaymentmode.SelectedItem.Text.IndexOf("ICICI", StringComparison.OrdinalIgnoreCase) >= 0);

        if (isIcici)
        {
            await ProcessICICIReconciliation();
            return;
        }

        if (!fuMISFile.HasFile)
        {
            lblMsg.Text = "Please select an Excel / CSV file to upload.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }

        string fileExt = Path.GetExtension(fuMISFile.FileName).ToLower();
        if (fileExt != ".xls" && fileExt != ".xlsx" && fileExt != ".csv")
        {
            lblMsg.Text = "Invalid file format. Please upload an Excel (.xls / .xlsx) or CSV file.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }

        try
        {
            string uploadDir = Server.MapPath("~/Uploads/Reconciliation/");
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            string filePath = Path.Combine(uploadDir, "MIS_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + fileExt);
            fuMISFile.SaveAs(filePath);

            DataTable dtExcel = ReadExcelFile(filePath, fileExt);
            if (dtExcel == null || dtExcel.Rows.Count == 0)
            {
                lblMsg.Text = "No data rows found in the uploaded file.";
                lblMsg.ForeColor = System.Drawing.Color.Red;
                return;
            }

            ProcessReconciliationBatch(dtExcel, fuMISFile.FileName);
        }
        catch (Exception ex)
        {
            lblMsg.Text = "Error processing file: " + ex.Message;
            lblMsg.ForeColor = System.Drawing.Color.Red;
        }
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        Response.Redirect("RetotalingPaymentReconciliation.aspx");
    }

    private DataTable ReadExcelFile(string filePath, string fileExt)
    {
        DataTable dt = new DataTable();
        if (fileExt == ".csv")
        {
            string[] lines = File.ReadAllLines(filePath);
            if (lines.Length > 0)
            {
                string[] firstLineParts = lines[0].Split(',');
                for (int c = 0; c < firstLineParts.Length; c++)
                {
                    string colName = firstLineParts[c].Trim().Replace("\"", "");
                    if (string.IsNullOrEmpty(colName) || dt.Columns.Contains(colName))
                    {
                        colName = "Col_" + c;
                    }
                    dt.Columns.Add(colName, typeof(string));
                }

                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    string[] parts = lines[i].Split(',');
                    DataRow dr = dt.NewRow();
                    for (int c = 0; c < parts.Length && c < dt.Columns.Count; c++)
                    {
                        dr[c] = parts[c].Trim().Replace("\"", "");
                    }
                    dt.Rows.Add(dr);
                }
            }
        }
        else
        {
            string connStr = "";
            if (fileExt == ".xls")
            {
                connStr = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + filePath + ";Extended Properties=\"Excel 8.0;HDR=NO;IMEX=1;\"";
            }
            else
            {
                connStr = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + filePath + ";Extended Properties=\"Excel 12.0 Xml;HDR=NO;IMEX=1;\"";
            }

            try
            {
                using (OleDbConnection oleConn = new OleDbConnection(connStr))
                {
                    oleConn.Open();
                    DataTable schemaTable = oleConn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                    string sheetName = schemaTable.Rows[0]["TABLE_NAME"].ToString();

                    using (OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM [" + sheetName + "]", oleConn))
                    {
                        da.Fill(dt);
                    }
                }
            }
            catch
            {
                if (fileExt == ".xls")
                {
                    connStr = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + filePath + ";Extended Properties=\"Excel 8.0;HDR=NO;IMEX=1;\"";
                    using (OleDbConnection oleConn = new OleDbConnection(connStr))
                    {
                        oleConn.Open();
                        DataTable schemaTable = oleConn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                        string sheetName = schemaTable.Rows[0]["TABLE_NAME"].ToString();

                        using (OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM [" + sheetName + "]", oleConn))
                        {
                            da.Fill(dt);
                        }
                    }
                }
                else
                {
                    throw;
                }
            }
        }
        return dt;
    }

    private void ProcessReconciliationBatch(DataTable dtExcel, string uploadedFileName = "")
    {
        int successCount = 0;
        int totalMatchedCount = 0;

        DataTable dtResults = new DataTable();
        dtResults.Columns.Add("DemandNoteID", typeof(string));
        dtResults.Columns.Add("TransactionID", typeof(string));
        dtResults.Columns.Add("Amount", typeof(decimal));
        dtResults.Columns.Add("Status", typeof(string));
        dtResults.Columns.Add("ReconResult", typeof(string));

        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            conn.Open();

            // Fetch valid Retotaling & Disclosure Service IDs from Course table
            List<string> validServiceIds = new List<string>();
            string serviceSql = @"
                SELECT DISTINCT Retotaling_ServiceID FROM Course WHERE Retotaling_ServiceID IS NOT NULL AND Retotaling_ServiceID <> ''
                UNION
                SELECT DISTINCT Disclosure_ServiceID FROM Course WHERE Disclosure_ServiceID IS NOT NULL AND Disclosure_ServiceID <> ''";

            using (SqlCommand cmdSvc = new SqlCommand(serviceSql, conn))
            {
                using (SqlDataReader drSvc = cmdSvc.ExecuteReader())
                {
                    while (drSvc.Read())
                    {
                        string sId = drSvc[0].ToString().Trim();
                        if (!string.IsNullOrEmpty(sId) && !validServiceIds.Contains(sId, StringComparer.OrdinalIgnoreCase))
                        {
                            validServiceIds.Add(sId);
                        }
                    }
                }
            }

            foreach (DataRow row in dtExcel.Rows)
            {
                string transStr = (dtExcel.Columns.Count > 7 && row[7] != DBNull.Value) ? row[7].ToString().Trim() : "";
                string txnRefStr = (dtExcel.Columns.Count > 5 && row[5] != DBNull.Value) ? row[5].ToString().Trim() : "";
                string excelProductId = (dtExcel.Columns.Count > 4 && row[4] != DBNull.Value) ? row[4].ToString().Trim() : "";
                string excelServiceId = (dtExcel.Columns.Count > 9 && row[9] != DBNull.Value) ? row[9].ToString().Trim() : "";

                // Validate Service ID from Excel (Ref 3 column / row[9]) if available
                if (validServiceIds.Count > 0 && !string.IsNullOrEmpty(excelServiceId))
                {
                    if (!validServiceIds.Contains(excelServiceId, StringComparer.OrdinalIgnoreCase))
                    {
                        continue; // Skip non-Retotaling/Disclosure service records
                    }
                }

                Int64 transId = 0;
                Int64.TryParse(transStr, out transId);

                if (transId <= 0)
                {
                    continue; // Skip title, header, or total rows
                }

                // Verify if this transaction ID matches a CoursePostExamApplication and fetch actual status from DB
                Int64 targetDnId = 0;
                int cpaPaymentStatusId = 0;
                string statusStr = "";
                string statusCodeStr = "";
                bool isSettled = false;
                int dnStatusId = 0;

                string checkAppSql = @"
                    SELECT TOP 1 
                        cpa.Demand_Note_ID,
                        ISNULL(cpa.Payment_Status_ID, 0) AS CpaPaymentStatusID,
                        ot.Response_Status_Message AS ResponseStatusMessage,
                        ot.Response_Status_Code AS ResponseStatusCode,
                        ISNULL(ot.Is_Settled, 0) AS IsSettled,
                        ISNULL(dn.Status_ID, 1) AS DemandNoteStatusID
                    FROM course_postexam_application cpa
                    JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                    JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                    WHERE ot.ID = @transId";

                using (SqlCommand cmdCheck = new SqlCommand(checkAppSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@transId", transId);
                    using (SqlDataReader drApp = cmdCheck.ExecuteReader())
                    {
                        if (drApp.Read())
                        {
                            targetDnId = Convert.ToInt64(drApp["Demand_Note_ID"]);
                            cpaPaymentStatusId = Convert.ToInt32(drApp["CpaPaymentStatusID"]);
                            statusStr = drApp["ResponseStatusMessage"] != DBNull.Value ? drApp["ResponseStatusMessage"].ToString().Trim() : "";
                            statusCodeStr = drApp["ResponseStatusCode"] != DBNull.Value ? drApp["ResponseStatusCode"].ToString().Trim() : "";
                            isSettled = Convert.ToBoolean(drApp["IsSettled"]);
                            dnStatusId = Convert.ToInt32(drApp["DemandNoteStatusID"]);
                        }
                    }
                }

                if (targetDnId <= 0)
                {
                    continue; // Silently ignore non-CoursePostExamApplication records
                }

                totalMatchedCount++;

                decimal amt = 0m;
                if (dtExcel.Columns.Count > 17 && row[17] != DBNull.Value)
                {
                    decimal.TryParse(row[17].ToString().Trim(), out amt);
                }

                DataRow resRow = dtResults.NewRow();
                resRow["DemandNoteID"] = targetDnId > 0 ? targetDnId.ToString() : transStr;
                resRow["TransactionID"] = transStr;
                resRow["Amount"] = amt;

                bool isAlreadyReconciled = (isSettled && dnStatusId == 2);

                if (isAlreadyReconciled)
                {
                    resRow["Status"] = string.IsNullOrEmpty(statusStr) ? "Already Reconciled" : statusStr;
                    resRow["ReconResult"] = "Already Reconciled / Payment Marked";
                }
                else if (dnStatusId == 1 || dnStatusId == 2 || dnStatusId == 4)
                {
                    int currentUserId = Session["UserID"] != null ? Convert.ToInt32(Session["UserID"]) : 0;

                    using (SqlTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            bool isSettleManually = (statusCodeStr != "0300" && !statusStr.Equals("Success", StringComparison.OrdinalIgnoreCase));

                            string settledFileName = !string.IsNullOrEmpty(uploadedFileName)
                                ? DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + uploadedFileName
                                : DateTime.Now.ToString("yyyyMMddHHmmss") + "_ExcelRecon";

                            if (isSettleManually)
                            {
                                // 1. History Insert — archive the old state before overwriting to 0300
                                string histSql = @"
                                    INSERT INTO Online_Transaction_History (
                                        Request_Date, Demand_Note_ID, Amount, Request_Parameters, Response_Parameters, 
                                        Response_Date, Reference_Number, Response_Status_Code, Response_Status_Message, 
                                        Created_By, Is_Settled, Settled_By, Settled_On, Settled_FileName, Transaction_ID, 
                                        History_Created_By, History_Created_on
                                    )
                                    SELECT 
                                        s.Request_Date, s.Demand_Note_ID, s.Amount, s.Request_Parameters, s.Response_Parameters, 
                                        s.Response_Date, s.Reference_Number, s.Response_Status_Code, s.Response_Status_Message, 
                                        s.Created_By, s.Is_Settled, s.Settled_By, s.Settled_On, s.Settled_FileName, s.ID, 
                                        @UserId, GETDATE() 
                                    FROM online_transaction s 
                                    WHERE s.ID = @TxnID;";

                                using (SqlCommand cmdHist = new SqlCommand(histSql, conn, tran))
                                {
                                    cmdHist.Parameters.AddWithValue("@TxnID", transStr);
                                    cmdHist.Parameters.AddWithValue("@UserId", currentUserId);
                                    cmdHist.ExecuteNonQuery();
                                }

                                // 2. Force-mark online_transaction as 0300/Success
                                string otSql = @"
                                    UPDATE online_transaction 
                                    SET Response_Status_Code = '0300',
                                        Response_Status_Message = 'Success',
                                        Is_Settled = 1,
                                        Settled_By = @UserId,
                                        Settled_On = GETDATE(),
                                        Response_Date = ISNULL(Response_Date, GETDATE()),
                                        Reference_Number = ISNULL(Reference_Number, @BankRef),
                                        Settled_FileName = ISNULL(Settled_FileName, @SettledFileName)
                                    WHERE ID = @TxnID;";

                                using (SqlCommand cmdOt = new SqlCommand(otSql, conn, tran))
                                {
                                    cmdOt.Parameters.AddWithValue("@TxnID", transStr);
                                    cmdOt.Parameters.AddWithValue("@UserId", currentUserId);
                                    cmdOt.Parameters.AddWithValue("@SettledFileName", settledFileName);
                                    cmdOt.Parameters.AddWithValue("@BankRef", !string.IsNullOrEmpty(txnRefStr) ? txnRefStr : transStr);
                                    cmdOt.ExecuteNonQuery();
                                }

                                // 3. Update Demand_Note
                                string dnSql = @"UPDATE Demand_Note 
                                                   SET Status_ID = 2, 
                                                       Payment_Mode_ID = 1, 
                                                       Online_Transaction_ID = CASE WHEN Online_Transaction_ID IS NULL OR Online_Transaction_ID = 0 THEN @TxnID ELSE Online_Transaction_ID END
                                                   WHERE ID = @DNID AND Status_ID IN (1, 4);";

                                using (SqlCommand cmdDn = new SqlCommand(dnSql, conn, tran))
                                {
                                    cmdDn.Parameters.AddWithValue("@DNID", targetDnId);
                                    cmdDn.Parameters.AddWithValue("@TxnID", transStr);
                                    cmdDn.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                // Transaction is already 0300 — only stamp settlement metadata
                                string otSql = @"
                                    UPDATE online_transaction 
                                    SET Is_Settled = 1,
                                        Settled_By = @UserId,
                                        Settled_On = GETDATE(),
                                        Settled_FileName = ISNULL(Settled_FileName, @SettledFileName)
                                    WHERE ID = @TxnID;";

                                using (SqlCommand cmdOt = new SqlCommand(otSql, conn, tran))
                                {
                                    cmdOt.Parameters.AddWithValue("@TxnID", transStr);
                                    cmdOt.Parameters.AddWithValue("@UserId", currentUserId);
                                    cmdOt.Parameters.AddWithValue("@SettledFileName", settledFileName);
                                    cmdOt.ExecuteNonQuery();
                                }

                                // 3. Update Demand_Note
                                string dnSql = @"UPDATE Demand_Note 
                                                   SET Status_ID = 2
                                                   WHERE ID = @DNID AND Status_ID IN (1, 4);";

                                using (SqlCommand cmdDn = new SqlCommand(dnSql, conn, tran))
                                {
                                    cmdDn.Parameters.AddWithValue("@DNID", targetDnId);
                                    cmdDn.ExecuteNonQuery();
                                }
                            }

                            // 4. Lock the application form
                            string cpaSql = @"
                                UPDATE course_postexam_application 
                                SET Payment_Status_ID = 2, Application_Status_ID = 2 
                                WHERE Demand_Note_ID = @DNID AND Payment_Status_ID <> 2 AND Application_Status_ID <> 2;";

                            using (SqlCommand cmdCpa = new SqlCommand(cpaSql, conn, tran))
                            {
                                cmdCpa.Parameters.AddWithValue("@DNID", targetDnId);
                                cmdCpa.ExecuteNonQuery();
                            }

                            // 5. Save Product ID mapping into PostExam_Transaction_Product_Mapping
                            if (!string.IsNullOrEmpty(excelProductId))
                            {
                                string mapSql = @"
                                    IF NOT EXISTS (SELECT 1 FROM PostExam_Transaction_Product_Mapping WHERE Online_Transaction_ID = @TxnID)
                                        INSERT INTO PostExam_Transaction_Product_Mapping (Online_Transaction_ID, Product_ID, Created_On) 
                                        VALUES (@TxnID, @ProductID, GETDATE());";
                                using (SqlCommand cmdMap = new SqlCommand(mapSql, conn, tran))
                                {
                                    cmdMap.Parameters.AddWithValue("@TxnID", transId);
                                    cmdMap.Parameters.AddWithValue("@ProductID", excelProductId);
                                    cmdMap.ExecuteNonQuery();
                                }
                            }

                            tran.Commit();

                            resRow["Status"] = "Success";
                            resRow["ReconResult"] = "Success - Payment Reconciled & Form Locked";
                            successCount++;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                            resRow["Status"] = string.IsNullOrEmpty(statusStr) ? "Error" : statusStr;
                            resRow["ReconResult"] = "Reconciliation Transaction Failed: " + ex.Message;
                        }
                    }
                }
                else
                {
                    resRow["Status"] = string.IsNullOrEmpty(statusStr) ? "Skipped" : statusStr;
                    resRow["ReconResult"] = "Skipped - Invalid Demand Note Status (Status ID: " + dnStatusId + ")";
                }

                dtResults.Rows.Add(resRow);
            }
        }

        lblTotalProcessed.Text = totalMatchedCount.ToString();
        lblSuccessCount.Text = successCount.ToString();

        gvReconResults.DataSource = dtResults;
        gvReconResults.DataBind();
        divValidateData.Visible = true;

        lblMsg.Text = "Reconciliation completed successfully!";
        lblMsg.ForeColor = System.Drawing.Color.Green;
    }

    private async Task ProcessICICIReconciliation()
    {
        if (string.IsNullOrWhiteSpace(txtDateFrom.Text) || string.IsNullOrWhiteSpace(txtDateto.Text))
        {
            lblMsg.Text = "Please select Date From and Date To.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }

        DateTime dateFrom, dateTo;
        if (!DateTime.TryParse(txtDateFrom.Text, out dateFrom))
        {
            lblMsg.Text = "Invalid 'Date From' value. Please enter a valid date.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }
        if (!DateTime.TryParse(txtDateto.Text, out dateTo))
        {
            lblMsg.Text = "Invalid 'Date To' value. Please enter a valid date.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }
        if (dateFrom > dateTo)
        {
            lblMsg.Text = "'Date From' cannot be greater than 'Date To'. Please enter a valid date range.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }

        DataSet ds = utility.getICICIPendingPayments(dateFrom, dateTo);
        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            lblMsg.Text = "No pending ICICI payment records found for the selected date range.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            return;
        }

        int successCount = 0;
        int totalMatchedCount = 0;

        DataTable dtResults = new DataTable();
        dtResults.Columns.Add("DemandNoteID", typeof(string));
        dtResults.Columns.Add("TransactionID", typeof(string));
        dtResults.Columns.Add("Amount", typeof(decimal));
        dtResults.Columns.Add("Status", typeof(string));
        dtResults.Columns.Add("ReconResult", typeof(string));

        int cnt = ds.Tables[0].Rows.Count;
        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            conn.Open();

            for (int i = 0; i < cnt; i++)
            {
                Int64 transid = Convert.ToInt64(ds.Tables[0].Rows[i][0]);
                string apiUrl = requestURL + "ezpaytranid=&amount=&paymentmode=&merchantid=" + merchant_ID + "&trandate=&pgreferenceno=I" + transid.ToString();

                string responseStr = await GetJsonAsync(apiUrl);
                if (string.IsNullOrEmpty(responseStr)) continue;

                ApiResponse result = ParseQueryToClass(responseStr);
                if (result == null || result.status != "Success") continue;

                // Verify if this transaction corresponds to a CoursePostExamApplication and check Demand Note status
                Int64 targetDnId = 0;
                int cpaPaymentStatusId = 0;
                string statusCodeStr = "";
                string statusStr = "";
                bool isSettled = false;
                int dnStatusId = 0;

                string checkAppSql = @"
                    SELECT TOP 1 
                        cpa.Demand_Note_ID, 
                        ISNULL(cpa.Payment_Status_ID, 0) AS CpaPaymentStatusID,
                        ISNULL(dn.Status_ID, 1) AS DemandNoteStatusID,
                        ot.Response_Status_Code AS ResponseStatusCode,
                        ot.Response_Status_Message AS ResponseStatusMessage,
                        ISNULL(ot.Is_Settled, 0) AS IsSettled
                    FROM course_postexam_application cpa
                    JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                    INNER JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                    WHERE ot.ID = @transid";

                using (SqlCommand cmdCheck = new SqlCommand(checkAppSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@transid", transid);
                    using (SqlDataReader drCheck = cmdCheck.ExecuteReader())
                    {
                        if (drCheck.Read())
                        {
                            targetDnId = Convert.ToInt64(drCheck["Demand_Note_ID"]);
                            cpaPaymentStatusId = Convert.ToInt32(drCheck["CpaPaymentStatusID"]);
                            dnStatusId = Convert.ToInt32(drCheck["DemandNoteStatusID"]);
                            statusCodeStr = drCheck["ResponseStatusCode"] != DBNull.Value ? drCheck["ResponseStatusCode"].ToString().Trim() : "";
                            statusStr = drCheck["ResponseStatusMessage"] != DBNull.Value ? drCheck["ResponseStatusMessage"].ToString().Trim() : "";
                            isSettled = Convert.ToBoolean(drCheck["IsSettled"]);
                        }
                    }
                }

                if (targetDnId <= 0) continue;

                totalMatchedCount++;

                decimal amt = 0m;
                if (!string.IsNullOrEmpty(result.amount) && result.amount != "NA")
                {
                    decimal.TryParse(result.amount, out amt);
                }

                DataRow resRow = dtResults.NewRow();
                resRow["DemandNoteID"] = targetDnId.ToString();
                resRow["TransactionID"] = !string.IsNullOrEmpty(result.ezpaytranid) ? result.ezpaytranid : transid.ToString();
                resRow["Amount"] = amt;
                resRow["Status"] = result.status;

                bool isAlreadyReconciled = (isSettled && dnStatusId == 2);

                if (isAlreadyReconciled)
                {
                    resRow["Status"] = string.IsNullOrEmpty(statusStr) ? "Already Reconciled" : statusStr;
                    resRow["ReconResult"] = "Already Reconciled / Payment Marked";
                }
                else if (dnStatusId == 1 || dnStatusId == 2 || dnStatusId == 4)
                {
                    int currentUserId = Session["UserID"] != null ? Convert.ToInt32(Session["UserID"]) : 0;

                    using (SqlTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            bool isSettleManually = (statusCodeStr != "E000" && statusStr.IndexOf("Received successful confirmation in real time", StringComparison.OrdinalIgnoreCase) < 0);
                            string settledFileName = DateTime.Now.ToString("yyyyMMddHHmmss") + "_ICICI_API";

                            if (isSettleManually)
                            {
                                // 1. History Insert (SettleManually case)
                                string histSql = @"
                                    INSERT INTO Online_Transaction_History (
                                        Request_Date, Demand_Note_ID, Amount, Request_Parameters, Response_Parameters, 
                                        Response_Date, Reference_Number, Response_Status_Code, Response_Status_Message, 
                                        Created_By, Is_Settled, Settled_By, Settled_On, Settled_FileName, Transaction_ID, 
                                        History_Created_By, History_Created_on
                                    )
                                    SELECT 
                                        s.Request_Date, s.Demand_Note_ID, s.Amount, s.Request_Parameters, s.Response_Parameters, 
                                        s.Response_Date, s.Reference_Number, s.Response_Status_Code, s.Response_Status_Message, 
                                        s.Created_By, s.Is_Settled, s.Settled_By, s.Settled_On, s.Settled_FileName, s.ID, 
                                        @UserId, GETDATE() 
                                    FROM online_transaction s 
                                    WHERE s.ID = @transid;";

                                using (SqlCommand cmdHist = new SqlCommand(histSql, conn, tran))
                                {
                                    cmdHist.Parameters.AddWithValue("@transid", transid);
                                    cmdHist.Parameters.AddWithValue("@UserId", currentUserId);
                                    cmdHist.ExecuteNonQuery();
                                }

                                // 2. Update online_transaction fields (including E000 and Success)
                                // ICICI's actual success code is 'E000' — store it as-is
                                // (not '0300' which is the HDFC/SBI convention).
                                // Reference_Number should be ICICI's PG reference (result.pgrefno),
                                // NOT the internal transid.
                                string otSql = @"
                                    UPDATE online_transaction 
                                    SET Response_Status_Code = 'E000',
                                        Response_Status_Message = 'Success',
                                        Is_Settled = 1,
                                        Settled_By = @UserId,
                                        Settled_On = GETDATE(),
                                        Response_Date = ISNULL(Response_Date, GETDATE()),
                                        Reference_Number = ISNULL(Reference_Number, @BankRef),
                                        Settled_FileName = ISNULL(Settled_FileName, @SettledFileName)
                                    WHERE ID = @transid;";

                                using (SqlCommand cmdOt = new SqlCommand(otSql, conn, tran))
                                {
                                    cmdOt.Parameters.AddWithValue("@transid", transid);
                                    cmdOt.Parameters.AddWithValue("@UserId", currentUserId);
                                    cmdOt.Parameters.AddWithValue("@SettledFileName", settledFileName);
                                    // Use ICICI's PG reference from API response; fall back to transid if blank/NA
                                    string pgRef = (!string.IsNullOrEmpty(result.pgrefno) && result.pgrefno != "NA") ? result.pgrefno : transid.ToString();
                                    cmdOt.Parameters.AddWithValue("@BankRef", pgRef);
                                    cmdOt.ExecuteNonQuery();
                                }

                                // 3. Update Demand_Note (SettleManually extra updates: Status_ID = 2 [Paid], Payment_Mode_ID = 1 [Online], Online_Transaction_ID if empty)
                                string dnSql = @"
                                    UPDATE Demand_Note 
                                    SET Status_ID = 2,
                                        Payment_Mode_ID = 1,
                                        Online_Transaction_ID = CASE WHEN Online_Transaction_ID IS NULL OR Online_Transaction_ID = 0 THEN @transid ELSE Online_Transaction_ID END
                                    WHERE ID = @DNID AND Status_ID IN (1, 4);";

                                using (SqlCommand cmdDn = new SqlCommand(dnSql, conn, tran))
                                {
                                    cmdDn.Parameters.AddWithValue("@DNID", targetDnId);
                                    cmdDn.Parameters.AddWithValue("@transid", transid);
                                    cmdDn.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                // Normal settlement case (No history insert needed)
                                string otSql = @"
                                    UPDATE online_transaction 
                                    SET Is_Settled = 1,
                                        Settled_By = @UserId,
                                        Settled_On = GETDATE(),
                                        Settled_FileName = ISNULL(Settled_FileName, @SettledFileName)
                                    WHERE ID = @transid;";

                                using (SqlCommand cmdOt = new SqlCommand(otSql, conn, tran))
                                {
                                    cmdOt.Parameters.AddWithValue("@transid", transid);
                                    cmdOt.Parameters.AddWithValue("@UserId", currentUserId);
                                    cmdOt.Parameters.AddWithValue("@SettledFileName", settledFileName);
                                    cmdOt.ExecuteNonQuery();
                                }

                                // 3. Update Demand_Note (Normal settlement: only Status_ID = 2)
                                string dnSql = @"
                                    UPDATE Demand_Note 
                                    SET Status_ID = 2
                                    WHERE ID = @DNID AND Status_ID IN (1, 4);";

                                using (SqlCommand cmdDn = new SqlCommand(dnSql, conn, tran))
                                {
                                    cmdDn.Parameters.AddWithValue("@DNID", targetDnId);
                                    cmdDn.ExecuteNonQuery();
                                }
                            }

                            // 4. Update course_postexam_application to Payment_Status_ID = 2, Application_Status_ID = 2
                            string cpaSql = @"
                                UPDATE course_postexam_application 
                                SET Payment_Status_ID = 2, Application_Status_ID = 2 
                                WHERE Demand_Note_ID = @DNID AND Payment_Status_ID <> 2 AND Application_Status_ID <> 2;";

                            using (SqlCommand cmdCpa = new SqlCommand(cpaSql, conn, tran))
                            {
                                cmdCpa.Parameters.AddWithValue("@DNID", targetDnId);
                                cmdCpa.ExecuteNonQuery();
                            }

                            tran.Commit();

                            resRow["ReconResult"] = "Success - ICICI Payment Reconciled & Form Locked";
                            successCount++;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                            resRow["ReconResult"] = "ICICI Reconciliation Failed: " + ex.Message;
                        }
                    }
                }
                else
                {
                    resRow["ReconResult"] = "Skipped - Invalid Demand Note Status (Status ID: " + dnStatusId + ")";
                }

                dtResults.Rows.Add(resRow);
            }
        }

        lblTotalProcessed.Text = totalMatchedCount.ToString();
        lblSuccessCount.Text = successCount.ToString();

        gvReconResults.DataSource = dtResults;
        gvReconResults.DataBind();
        divValidateData.Visible = true;

        lblMsg.Text = "ICICI Payment Reconciliation completed successfully!";
        lblMsg.ForeColor = System.Drawing.Color.Green;
    }

    private async Task<string> GetJsonAsync(string url)
    {
        try
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.ConnectionClose = true;
                string json = await client.GetStringAsync(url);
                return json;
            }
        }
        catch (HttpRequestException ex)
        {
            if (ex.InnerException != null)
                return "Inner Exception:" + ex.InnerException.Message;
            return "Error occurred:" + ex.Message;
        }
    }

    private static ApiResponse ParseQueryToClass(string query)
    {
        ApiResponse result2 = new ApiResponse();
        var pairs = query.Split('&');

        foreach (var pair in pairs)
        {
            string[] parts = pair.Split(new[] { '=' }, 2);
            string key = parts[0].ToString().Trim();
            string value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Trim()) : "";

            switch (key)
            {
                case "status":
                    result2.status = value;
                    break;
                case "ezpaytranid":
                    result2.ezpaytranid = value;
                    break;
                case "amount":
                    if (value != null && value != "NA")
                        result2.amount = value;
                    break;
                case "trandate":
                    if (value != null && value != "NA")
                        result2.trandate = value;
                    break;
                case "pgreferenceno":
                    result2.pgrefno = value;
                    break;
                case "PaymentMode":
                    result2.PaymentMode = value;
                    break;
            }
        }
        return result2;
    }
}
