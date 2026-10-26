using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class HO_RetotalingRefundProcessing : BasePage
{
    private string _connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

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
            BreadCrumb1.AddNewBreadCrumbItem(new BreadCrumbItem("Re-Totaling & Disclosure Refund Processing", "", ""));
            BindCourseCategories();
            BindCourses();
            BindExamCycles();
            tblKpiSummary.Visible = false;
        }
        else
        {
            BreadCrumb1.Render();
        }
    }

    private void BindCourseCategories()
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"SELECT ID, Name FROM Course_Category WHERE ID IN (1, 3) ORDER BY Name;";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlCourseCategory.DataSource = dt;
                    ddlCourseCategory.DataTextField = "Name";
                    ddlCourseCategory.DataValueField = "ID";
                    ddlCourseCategory.DataBind();
                    ddlCourseCategory.Items.Insert(0, new ListItem("-- Select Course Category --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error binding course categories: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
        }
    }

    protected void ddlCourseCategory_SelectedIndexChanged(object sender, EventArgs e)
    {
        BreadCrumb1.Render();
        BindCourses();
        BindExamCycles();
        tblKpiSummary.Visible = false;
    }

    private void BindCourses()
    {
        try
        {
            ddlCourseName.Items.Clear();
            ddlCourseName.Items.Add(new ListItem("-- Select Course --", "0"));

            int categoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            if (categoryId <= 0)
                return;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"
                    SELECT ID, Name 
                    FROM Course 
                    WHERE IsActive = 1 
                      AND Course_Category_ID = @CategoryId
                    ORDER BY Display_Order;";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CategoryId", categoryId);
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlCourseName.DataSource = dt;
                    ddlCourseName.DataTextField = "Name";
                    ddlCourseName.DataValueField = "ID";
                    ddlCourseName.DataBind();
                    ddlCourseName.Items.Insert(0, new ListItem("-- Select Course --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error binding courses: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
        }
    }

    protected void ddlCourseName_SelectedIndexChanged(object sender, EventArgs e)
    {
        BreadCrumb1.Render();
        BindExamCycles();
        tblKpiSummary.Visible = false;
    }

    private void BindExamCycles()
    {
        try
        {
            ddlExamCycle.Items.Clear();
            ddlExamCycle.Items.Add(new ListItem("-- Select Exam Cycle --", "0"));

            int categoryId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);

            if (categoryId <= 0 || courseId <= 0)
                return;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"
                    SELECT e.ID, e.Name AS Exam_Name
                    FROM Exam e 
                    WHERE e.Course_Category_ID = @CategoryId
                      AND e.Course_ID = @CourseId
                      AND e.Exam_Year >= (YEAR(GETDATE()) - 1)
                      AND e.Exam_Year <= (YEAR(GETDATE()) + 1)
                    ORDER BY e.Exam_Year DESC, e.ID DESC;";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CategoryId", categoryId);
                    cmd.Parameters.AddWithValue("@CourseId", courseId);

                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    ddlExamCycle.DataSource = dt;
                    ddlExamCycle.DataTextField = "Exam_Name";
                    ddlExamCycle.DataValueField = "ID";
                    ddlExamCycle.DataBind();
                    ddlExamCycle.Items.Insert(0, new ListItem("-- Select Exam Cycle --", "0"));
                }
            }
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error binding exam cycles: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
        }
    }

    protected void Filter_Changed(object sender, EventArgs e)
    {
        BreadCrumb1.Render();
        tblKpiSummary.Visible = false;
    }

    private DateTime? GetLatestRetotalingDisclosureCutoffDate(int examId, int courseId)
    {
        try
        {
            int retActivityId = Convert.ToInt32(enmActivity.LastDateOfSubmissionOfOnlineRetotalingApplicationForm);
            int discActivityId = Convert.ToInt32(enmActivity.LastDateOfSubmissionOfOnlineDisclosureApplicationForm);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string sql = @"
                    SELECT MAX(Efferctive_Date) 
                    FROM Cut_Off_Date 
                    WHERE Exam_ID = @ExamId 
                      AND (@CourseId = 0 OR Course_ID = @CourseId OR Course_ID IS NULL)
                      AND Activity_ID IN (@RetActivityId, @DiscActivityId);";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@ExamId", examId);
                    cmd.Parameters.AddWithValue("@CourseId", courseId);
                    cmd.Parameters.AddWithValue("@RetActivityId", retActivityId);
                    cmd.Parameters.AddWithValue("@DiscActivityId", discActivityId);

                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        return Convert.ToDateTime(result);
                    }
                }
            }
        }
        catch
        {
            // Fallback: If exception occurs querying Cut_Off_Date, return null
        }
        return null;
    }

    protected void btnRunReconciliationEngine_Click(object sender, EventArgs e)
    {
        try
        {
            int examId = Convert.ToInt32(ddlExamCycle.SelectedValue);
            int courseCatId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);

            if (examId <= 0 || courseCatId <= 0 || courseId <= 0)
            {
                lblMessage.Text = "Please select Course Category, Course Name, and Exam Cycle before running the Refund Processing Engine.";
                lblMessage.ForeColor = System.Drawing.Color.Red;
                return;
            }

            // Cutoff Date Validation: Commented out for testing purpose
            /*
            DateTime? maxCutoffDate = GetLatestRetotalingDisclosureCutoffDate(examId, courseId);
            if (maxCutoffDate.HasValue && DateTime.Now.Date <= maxCutoffDate.Value.Date)
            {
                lblMessage.Text = string.Format(
                    "Refund processing cannot be executed on or before the last date of Retotaling / Answer Script Disclosure ({0}). Please wait until after the application submission window has closed.",
                    maxCutoffDate.Value.ToString("dd-MMM-yyyy")
                );
                lblMessage.ForeColor = System.Drawing.Color.Red;
                return;
            }
            */

            // Stage 1: Process intra-Demand Note duplicate refunds (same Demand Note ID paid multiple times)
            int intraRefundCount = ProcessIntraDemandNoteRefunds(examId, courseId);

            // Stage 2: Execute multi-Demand Note selection engine (highest Demand Note selection & discard lower Demand Notes)
            int discardedCount = ExecuteMultiPaymentSelectionAndRefundEngine(_connectionString, examId, courseCatId, courseId);

            lblMessage.Text = string.Format("Refund Processing Engine executed successfully!<br />Multiple payment of single Demand Note Refund: {0},<br />Multiple Applications refund: {1}", intraRefundCount, discardedCount);
            lblMessage.ForeColor = System.Drawing.Color.Green;

            LoadRefundSummary();
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error running reconciliation engine: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
        }
    }

    private int ProcessIntraDemandNoteRefunds(int examId, int courseId)
    {
        int intraRefundCount = 0;
        try
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT 
                        ot.ID,
                        ISNULL(ot.Reference_Number, '') AS TxReferencenumber,
                        ISNULL(CAST(pm.Product_ID AS NVARCHAR), '') AS Productcode,
                        '' AS BankID,
                        '' AS BankReferenceNo,
                        ISNULL(ot.Response_Date, ot.Request_Date) AS Transaction_Date,
                        ISNULL(ot.Is_Settled, 0) AS IsSettled,
                        ot.Response_Status_Code AS ResponseStatusCode
                    FROM course_postexam_application cpa
                    INNER JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                    INNER JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                    LEFT JOIN PostExam_Transaction_Product_Mapping pm ON pm.Online_Transaction_ID = ot.ID
                    WHERE (ot.Response_Status_Code = '0300' OR ot.Response_Status_Code = 'E000' OR ot.Response_Status_Message = 'Success')
                      AND (@Exam_ID = 0 OR cpa.Exam_ID = @Exam_ID)
                      AND (@Course_ID = 0 OR cpa.Course_ID = @Course_ID);";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Exam_ID", examId);
                    cmd.Parameters.AddWithValue("@Course_ID", courseId);

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        foreach (DataRow r in dt.Rows)
                        {
                            Int64 onlineTxId = Convert.ToInt64(r["ID"]);
                            bool isSettled = r["IsSettled"] != DBNull.Value && Convert.ToBoolean(r["IsSettled"]);
                            string txRef = r["TxReferencenumber"] != DBNull.Value ? r["TxReferencenumber"].ToString() : "";
                            string prodCode = r["Productcode"] != DBNull.Value ? r["Productcode"].ToString() : "";
                            string bankId = r["BankID"] != DBNull.Value ? r["BankID"].ToString() : "";
                            string bankRef = r["BankReferenceNo"] != DBNull.Value ? r["BankReferenceNo"].ToString() : "";
                            string txDate = r["Transaction_Date"] != DBNull.Value ? Convert.ToDateTime(r["Transaction_Date"]).ToString("dd/MM/yyyy") : "";

                            if (IsSuccessRefundable(onlineTxId, isSettled))
                            {
                                if (AddInRefund(onlineTxId, txRef, prodCode, bankId, bankRef, txDate))
                                {
                                    intraRefundCount++;
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
        return intraRefundCount;
    }

    protected Boolean IsSuccessRefundable(Int64 onlineTransactionID, Boolean IsSettled)
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                var onlineTx = context.OnlineTransaction.Find(onlineTransactionID);
                if (onlineTx == null) return false;

                Int64 demandID = onlineTx.DemandNoteID;
                var postExam = context.CoursePostExamApplications.Where(s => s.DemandNoteID == demandID).ToList();

                if (postExam.Count() > 0)
                {
                    var demandNote = context.DemandNotes.Find(demandID);
                    Int64 primaryTxnId = (demandNote != null && demandNote.OnlineTransactionID.HasValue && demandNote.OnlineTransactionID.Value > 0)
                        ? demandNote.OnlineTransactionID.Value
                        : context.OnlineTransaction.Where(t => t.DemandNoteID == demandID && (t.ResponseStatusCode == "0300" || t.ResponseStatusCode == "E000" || t.ResponseStatusMessage == "Success")).OrderBy(t => t.ID).Select(t => t.ID).FirstOrDefault();

                    if (demandNote != null && (demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.Paid) || demandNote.PaymentStatusID == Convert.ToInt32(enmPaymentStatus.PaidButNotVerified)) && primaryTxnId == onlineTransactionID)
                        return false;
                    else
                        return true;
                }
                else
                {
                    return true;
                }
            }
        }
        catch
        {
            return false;
        }
    }

    protected Boolean AddInRefund(Int64 OnlineTransactionId, String TxReferencenumber, String Productcode, String BankID, String BankReferenceNo, String TransactionDate)
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {
                OnlineRefund refund;
                var online = context.OnlineTransaction.Find(OnlineTransactionId);
                if (online != null)
                {
                    var demandnote = context.DemandNotes.Find(online.DemandNoteID);

                    DateTime date1 = DateTime.Now;
                    if (!string.IsNullOrEmpty(TransactionDate))
                    {
                        DateTime parsedDate;
                        if (DateTime.TryParse(TransactionDate, out parsedDate))
                            date1 = parsedDate;
                    }

                    // Mark as refundable only if the transaction was genuinely successful.
                    // By the time this page runs, RetotalingPaymentReconciliation has already
                    // reconciled the Excel MIS file and set all matched transactions to 0300.
                    // IsSuccessRefundable() (called upstream) already excludes the primary
                    // paid transaction, so we only need to confirm success here.
                    // E000 is ICICI's success code; 0300 is used by HDFC/SBI.
                    Boolean makeRefund = (online.ResponseStatusCode == "0300" || online.ResponseStatusCode == "E000" || online.ResponseStatusMessage == "Success");

                    if (makeRefund)
                    {
                        if (context.Online_ChargeBackTransactions.Any(a => a.Ref1 == online.ID))
                        {
                            makeRefund = false;
                        }
                    }

                    if (makeRefund)
                    {
                        var refunRecord = context.OnlineRefunds.Where(s => s.TransactionID == online.ID);
                        if (refunRecord == null || refunRecord.Count() == 0)
                        {
                            refund = new OnlineRefund();
                            refund.BankID = BankID;
                            refund.Bank_Ref_No = BankReferenceNo;

                            string pid = Productcode;
                            if (string.IsNullOrEmpty(pid))
                            {
                                try
                                {
                                    pid = context.Database.SqlQuery<string>("SELECT Product_ID FROM PostExam_Transaction_Product_Mapping WHERE Online_Transaction_ID = @p0", online.ID).FirstOrDefault();
                                }
                                catch { }
                            }
                            if (string.IsNullOrEmpty(pid) && !string.IsNullOrEmpty(online.PGCode))
                            {
                                pid = online.PGCode;
                            }

                            refund.ProductID = pid ?? "";
                            refund.RefundDate = DateTime.Now;
                            refund.TransactionDate = online.ResponseDate ?? date1;
                            // ICICI (E000) already sends amount in paisa; Billdesk/others send in rupees so multiply by 100
                            bool isICICI = online.ResponseStatusCode == "E000";
                            refund.TransactionAmount = isICICI ? Convert.ToInt64(online.Amount) : Convert.ToInt64(online.Amount * 100);
                            refund.Refund_Amount = isICICI ? Convert.ToInt64(online.Amount) : Convert.ToInt64(online.Amount * 100);
                            refund.TransactionID = online.ID;
                            refund.Txt_Ref_No = TxReferencenumber;

                            context.OnlineRefunds.Add(refund);
                            context.SaveChanges();
                            return true;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
        return false;
    }

    private void LoadRefundSummary()
    {
        try
        {
            int examId = Convert.ToInt32(ddlExamCycle.SelectedValue);
            int courseCatId = Convert.ToInt32(ddlCourseCategory.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Fetch Total Queued / Discarded Applications and Total Refundable Amount
                string sqlSummary = @"
                    SELECT 
                        COUNT(DISTINCT ot.ID) AS DiscardedCount,
                    ISNULL(SUM(ISNULL(cpa.Fee_Amount, 0)), 0) AS TotalRefundAmount
                    FROM course_postexam_application cpa
                    INNER JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                    INNER JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                    INNER JOIN OnlineRefund r ON r.Transation_ID = ot.ID
                    WHERE cpa.Payment_Status_ID = 2 
                      AND (cpa.Application_Status_ID = 11 OR r.Transation_ID IS NOT NULL)
                      AND (ot.Response_Status_Code = '0300' OR ot.Response_Status_Code = 'E000' OR ot.Response_Status_Message = 'Success' OR r.Transation_ID IS NOT NULL)
                      AND NOT EXISTS (SELECT 1 FROM Online_Charge_Back_Transaction cb WHERE cb.Ref_1 = ot.ID)
                      AND (@Exam_ID = 0 OR cpa.Exam_ID = @Exam_ID)
                      AND (@Course_ID = 0 OR cpa.Course_ID = @Course_ID);";

                using (SqlCommand cmd = new SqlCommand(sqlSummary, conn))
                {
                    cmd.Parameters.AddWithValue("@Exam_ID", examId);
                    cmd.Parameters.AddWithValue("@Course_ID", courseId);

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            lblKpiTotalDiscarded.Text = dr["DiscardedCount"].ToString();
                            lblKpiRefundAmount.Text = Convert.ToDecimal(dr["TotalRefundAmount"]).ToString("N2");
                        }
                    }
                }
            }
            tblKpiSummary.Visible = true;
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error loading refund summary: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
        }
    }

    // Fetch Billdesk refund records: Response_Status_Code = '0300', amount multiplied by 100
    private DataTable FetchRefundDataBilldesk(int examId, int courseId)
    {
        DataTable dtRefunds = new DataTable();
        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            string sql = @"
                SELECT DISTINCT
                    ISNULL(ot.Reference_Number, '') AS TxReferencenumber,
                    ISNULL(ot.Response_Date, ISNULL(ot.Request_Date, GETDATE())) AS TransactionDate,
                    ot.ID AS OnlineTransactionID,
                    ISNULL(CAST(ot.Amount * 100 AS BIGINT), 0) AS TransactionAmount,
                    ISNULL(CAST(ot.Amount * 100 AS BIGINT), 0) AS RefundAmount
                FROM course_postexam_application cpa
                INNER JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                INNER JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                INNER JOIN OnlineRefund r ON r.Transation_ID = ot.ID
                WHERE cpa.Payment_Status_ID = 2
                  AND (cpa.Application_Status_ID = 11 OR r.Transation_ID IS NOT NULL)
                  AND ot.Response_Status_Code = '0300'
                  AND NOT EXISTS (SELECT 1 FROM Online_Charge_Back_Transaction cb WHERE cb.Ref_1 = ot.ID)
                  AND (@Exam_ID = 0 OR cpa.Exam_ID = @Exam_ID)
                  AND (@Course_ID = 0 OR cpa.Course_ID = @Course_ID)
                ORDER BY ot.ID DESC;";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@Exam_ID", examId);
                cmd.Parameters.AddWithValue("@Course_ID", courseId);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    da.Fill(dtRefunds);
            }
        }
        return dtRefunds;
    }

    // Fetch ICICI refund records: Response_Status_Code = 'E000', amount NOT multiplied
    private DataTable FetchRefundDataICICI(int examId, int courseId)
    {
        DataTable dtRefunds = new DataTable();
        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            string sql = @"
                SELECT DISTINCT
                    ISNULL(ot.Reference_Number, '') AS TxReferencenumber,
                    ISNULL(ot.Response_Date, ISNULL(ot.Request_Date, GETDATE())) AS TransactionDate,
                    ot.ID AS OnlineTransactionID,
                    ISNULL(CAST(ot.Amount AS BIGINT), 0) AS TransactionAmount,
                    ISNULL(CAST(ot.Amount AS BIGINT), 0) AS RefundAmount
                FROM course_postexam_application cpa
                INNER JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                INNER JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                INNER JOIN OnlineRefund r ON r.Transation_ID = ot.ID
                WHERE cpa.Payment_Status_ID = 2
                  AND (cpa.Application_Status_ID = 11 OR r.Transation_ID IS NOT NULL)
                  AND ot.Response_Status_Code = 'E000'
                  AND NOT EXISTS (SELECT 1 FROM Online_Charge_Back_Transaction cb WHERE cb.Ref_1 = ot.ID)
                  AND (@Exam_ID = 0 OR cpa.Exam_ID = @Exam_ID)
                  AND (@Course_ID = 0 OR cpa.Course_ID = @Course_ID)
                ORDER BY ot.ID DESC;";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@Exam_ID", examId);
                cmd.Parameters.AddWithValue("@Course_ID", courseId);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    da.Fill(dtRefunds);
            }
        }
        return dtRefunds;
    }

    private void StreamRefundTxt(DataTable dtRefunds, string fileName)
    {
        Response.Clear();
        Response.Buffer = true;
        Response.AddHeader("content-disposition", "attachment;filename=" + fileName);
        Response.Charset = "UTF-8";
        Response.ContentType = "text/plain";

        StringBuilder sb = new StringBuilder();
        foreach (DataRow r in dtRefunds.Rows)
        {
            DateTime dt = r["TransactionDate"] != DBNull.Value ? Convert.ToDateTime(r["TransactionDate"]) : DateTime.Now;
            string dateStr = dt.Year.ToString() + dt.Month.ToString() + dt.Day.ToString();
            sb.AppendLine(string.Format("{0},{1},{2},{3},{4}",
                r["TxReferencenumber"],
                dateStr,
                r["OnlineTransactionID"],
                r["TransactionAmount"],
                r["RefundAmount"]
            ));
        }

        Response.Write(sb.ToString());
        Response.Flush();
        Response.End();
    }

    protected void btnExportBilldesk_Click(object sender, EventArgs e)
    {
        try
        {
            int examId = Convert.ToInt32(ddlExamCycle.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);

            // Cutoff Date Validation: Commented out for testing purpose
            /*
            if (examId > 0)
            {
                DateTime? maxCutoffDate = GetLatestRetotalingDisclosureCutoffDate(examId, courseId);
                if (maxCutoffDate.HasValue && DateTime.Now.Date <= maxCutoffDate.Value.Date)
                {
                    lblMessage.Text = string.Format(
                        "Refund cannot be generated on or before the last date of Retotaling / Disclosure ({0}). Please wait until after the application submission window has closed.",
                        maxCutoffDate.Value.ToString("dd-MMM-yyyy")
                    );
                    lblMessage.ForeColor = System.Drawing.Color.Red;
                    return;
                }
            }
            */

            DataTable dtRefunds = FetchRefundDataBilldesk(examId, courseId);
            if (dtRefunds == null || dtRefunds.Rows.Count == 0)
            {
                lblMessage.Text = "No Billdesk refund records found to export.";
                lblMessage.ForeColor = System.Drawing.Color.Red;
                return;
            }

            StreamRefundTxt(dtRefunds, "NIELIT_Refund_Billdesk_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".txt");
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error exporting Billdesk file: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
        }
    }

    protected void btnExportICICI_Click(object sender, EventArgs e)
    {
        try
        {
            int examId = Convert.ToInt32(ddlExamCycle.SelectedValue);
            int courseId = Convert.ToInt32(ddlCourseName.SelectedValue);

            // Cutoff Date Validation: Commented out for testing purpose
            /*
            if (examId > 0)
            {
                DateTime? maxCutoffDate = GetLatestRetotalingDisclosureCutoffDate(examId, courseId);
                if (maxCutoffDate.HasValue && DateTime.Now.Date <= maxCutoffDate.Value.Date)
                {
                    lblMessage.Text = string.Format(
                        "Refund cannot be generated on or before the last date of Retotaling / Disclosure ({0}). Please wait until after the application submission window has closed.",
                        maxCutoffDate.Value.ToString("dd-MMM-yyyy")
                    );
                    lblMessage.ForeColor = System.Drawing.Color.Red;
                    return;
                }
            }
            */

            DataTable dtRefunds = FetchRefundDataICICI(examId, courseId);
            if (dtRefunds == null || dtRefunds.Rows.Count == 0)
            {
                lblMessage.Text = "No ICICI refund records found to export.";
                lblMessage.ForeColor = System.Drawing.Color.Red;
                return;
            }

            StreamRefundTxt(dtRefunds, "NIELIT_Refund_ICICI_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".txt");
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Error exporting ICICI file: " + ex.Message;
            lblMessage.ForeColor = System.Drawing.Color.Red;
        }
    }

    public static int ExecuteMultiPaymentSelectionAndRefundEngine(string connectionString, int examId = 0, int courseCatId = 0, int courseId = 0)
    {
        int discardedCount = 0;
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();
            using (SqlTransaction trans = conn.BeginTransaction())
            {
                try
                {
                    // 1. Set Application_Status_ID = 10 for the designated accepted Demand Note per candidate per exam cycle, course & request type.
                    // If an application already has Application_Status_ID = 10, retain it; otherwise select MAX(Demand_Note_ID).
                    string sqlSelectHighest = @"
                        WITH AcceptedApplications AS (
                            SELECT 
                                Candidate_ID, 
                                Exam_ID, 
                                Course_ID, 
                                Request_Type_ID, 
                                COALESCE(
                                    MAX(CASE WHEN Application_Status_ID = 10 THEN Demand_Note_ID ELSE NULL END),
                                    MAX(Demand_Note_ID)
                                ) AS Accepted_DNID
                            FROM course_postexam_application
                            WHERE Payment_Status_ID = 2 AND ISNULL(Candidate_ID, 0) > 0
                              AND (@Exam_ID = 0 OR Exam_ID = @Exam_ID)
                              AND (@Course_ID = 0 OR Course_ID = @Course_ID)
                            GROUP BY Candidate_ID, Exam_ID, Course_ID, Request_Type_ID
                        )
                        UPDATE cpa
                        SET cpa.Application_Status_ID = 10
                        FROM course_postexam_application cpa
                        INNER JOIN AcceptedApplications a ON cpa.Candidate_ID = a.Candidate_ID 
                                                       AND cpa.Exam_ID = a.Exam_ID 
                                                       AND cpa.Course_ID = a.Course_ID
                                                       AND cpa.Request_Type_ID = a.Request_Type_ID 
                                                       AND cpa.Demand_Note_ID = a.Accepted_DNID
                        WHERE cpa.Payment_Status_ID = 2 AND ISNULL(cpa.Application_Status_ID, 0) <> 10;";

                    using (SqlCommand cmd = new SqlCommand(sqlSelectHighest, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Exam_ID", examId);
                        cmd.Parameters.AddWithValue("@Course_ID", courseId);
                        cmd.ExecuteNonQuery();
                    }

                    // 2. Set Application_Status_ID = 11 (Discarded / Refund Queued) for all other paid Demand Notes of the candidate (including subsequent payments after status 10 was given)
                    string sqlDiscardLower = @"
                        WITH AcceptedApplications AS (
                            SELECT 
                                Candidate_ID, 
                                Exam_ID, 
                                Course_ID, 
                                Request_Type_ID, 
                                COALESCE(
                                    MAX(CASE WHEN Application_Status_ID = 10 THEN Demand_Note_ID ELSE NULL END),
                                    MAX(Demand_Note_ID)
                                ) AS Accepted_DNID
                            FROM course_postexam_application
                            WHERE Payment_Status_ID = 2 AND ISNULL(Candidate_ID, 0) > 0
                              AND (@Exam_ID = 0 OR Exam_ID = @Exam_ID)
                              AND (@Course_ID = 0 OR Course_ID = @Course_ID)
                            GROUP BY Candidate_ID, Exam_ID, Course_ID, Request_Type_ID
                        )
                        UPDATE cpa
                        SET cpa.Application_Status_ID = 11
                        FROM course_postexam_application cpa
                        INNER JOIN AcceptedApplications a ON cpa.Candidate_ID = a.Candidate_ID 
                                                       AND cpa.Exam_ID = a.Exam_ID 
                                                       AND cpa.Course_ID = a.Course_ID
                                                       AND cpa.Request_Type_ID = a.Request_Type_ID 
                                                       AND cpa.Demand_Note_ID <> a.Accepted_DNID
                        WHERE cpa.Payment_Status_ID = 2 AND ISNULL(cpa.Application_Status_ID, 0) <> 11;";

                    using (SqlCommand cmd = new SqlCommand(sqlDiscardLower, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Exam_ID", examId);
                        cmd.Parameters.AddWithValue("@Course_ID", courseId);
                        discardedCount = cmd.ExecuteNonQuery();
                    }

                    // 3. Queue discarded paid successful transactions into OnlineRefund table (Excluding transactions present in OnlineRefund OR Online_Charge_Back_Transaction)
                    string sqlQueueRefunds = @"
                        INSERT INTO OnlineRefund (
                            Transation_ID, 
                            Transaction_Date, 
                            Refund_Date, 
                            Refund_Amount, 
                            Transaction_Amount, 
                            Txt_Ref_No, 
                            Bank_Ref_No, 
                            Product_ID, 
                            Bank_ID
                        )
                        SELECT DISTINCT
                            ot.ID,
                            ISNULL(ot.Response_Date, ISNULL(ot.Request_Date, GETDATE())),
                            GETDATE(),
                            CASE WHEN ot.Response_Status_Code = 'E000' THEN ISNULL(CAST(ot.Amount AS BIGINT), 0) ELSE ISNULL(CAST(ot.Amount * 100 AS BIGINT), 0) END,
                            CASE WHEN ot.Response_Status_Code = 'E000' THEN ISNULL(CAST(ot.Amount AS BIGINT), 0) ELSE ISNULL(CAST(ot.Amount * 100 AS BIGINT), 0) END,
                            ISNULL(ot.Reference_Number, ''),
                            '',
                            ISNULL(pm.Product_ID, ISNULL(CAST(ot.PGCode AS NVARCHAR), '')),
                            ''
                        FROM course_postexam_application cpa
                        INNER JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                        INNER JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                        LEFT JOIN PostExam_Transaction_Product_Mapping pm ON pm.Online_Transaction_ID = ot.ID
                        WHERE cpa.Payment_Status_ID = 2 
                          AND cpa.Application_Status_ID = 11
                          AND (ot.Response_Status_Code = '0300' OR ot.Response_Status_Code = 'E000' OR ot.Response_Status_Message = 'Success')
                          AND (@Exam_ID = 0 OR cpa.Exam_ID = @Exam_ID)
                          AND (@Course_ID = 0 OR cpa.Course_ID = @Course_ID)
                          AND NOT EXISTS (
                              SELECT 1 FROM OnlineRefund r WHERE r.Transation_ID = ot.ID
                          )
                          AND NOT EXISTS (
                              SELECT 1 FROM Online_Charge_Back_Transaction cb WHERE cb.Ref_1 = ot.ID
                          );";

                    using (SqlCommand cmd = new SqlCommand(sqlQueueRefunds, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Exam_ID", examId);
                        cmd.Parameters.AddWithValue("@Course_ID", courseId);
                        cmd.ExecuteNonQuery();
                    }

                    // Count actual distinct online transactions queued for refund (after all steps)
                    string sqlCountRefunds = @"
                        SELECT COUNT(DISTINCT ot.ID)
                        FROM course_postexam_application cpa
                        INNER JOIN Demand_Note dn ON cpa.Demand_Note_ID = dn.ID
                        INNER JOIN online_transaction ot ON dn.ID = ot.Demand_Note_ID
                        INNER JOIN OnlineRefund r ON r.Transation_ID = ot.ID
                        WHERE cpa.Payment_Status_ID = 2
                          AND cpa.Application_Status_ID = 11
                          AND (ot.Response_Status_Code = '0300' OR ot.Response_Status_Code = 'E000' OR ot.Response_Status_Message = 'Success')
                          AND NOT EXISTS (SELECT 1 FROM Online_Charge_Back_Transaction cb WHERE cb.Ref_1 = ot.ID)
                          AND (@Exam_ID = 0 OR cpa.Exam_ID = @Exam_ID)
                          AND (@Course_ID = 0 OR cpa.Course_ID = @Course_ID);";

                    using (SqlCommand cmd = new SqlCommand(sqlCountRefunds, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Exam_ID", examId);
                        cmd.Parameters.AddWithValue("@Course_ID", courseId);
                        object result = cmd.ExecuteScalar();
                        discardedCount = (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : 0;
                    }

                    trans.Commit();
                }
                catch
                {
                    trans.Rollback();
                    throw;
                }
            }
        }
        return discardedCount;
    }
}
