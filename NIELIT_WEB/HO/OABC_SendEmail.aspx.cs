using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Net.Mail;
using System.Text;
using System.Web;
using EConnect.URM;

public partial class OABC_SendEmail : BasePage
{
    protected override void OnInit(EventArgs e)
    {
        base.OnInit(e);
        ViewStateUserKey = Session.SessionID;   // blocks forged posts from other sites
    }

    private static string ConnStr()
    {
        return ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!Allowed())
        {
            Response.Write("Open this page from the Move Log button. Only HQ users can send emails.");
            Response.End();
        }
        if (!IsPostBack)
        {
            txtSubject.Text = "Exam city update";
            txtBody.Text = "Dear #StudentName,\r\n\r\nYour registration number is #StudentRegistrationNumber.\r\n\r\nRegards,\r\nNIELIT";
            lblCount.Text = CountWithEmail(Latest(LogRows())) + " student(s) with an email address will get this mail.";
        }
    }

    // same checks as the Move Log itself
    private bool Allowed()
    {
        if (Session["UserID"] == null || !(Session["HqCcRightOk"] is bool) || !(bool)Session["HqCcRightOk"]) return false;
        using (SqlConnection conn = new SqlConnection(ConnStr()))
        using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 USER_TYPE FROM urm_user_master WHERE user_no = @u", conn))
        {
            cmd.Parameters.AddWithValue("@u", Session["UserID"]);
            conn.Open();
            return Convert.ToString(cmd.ExecuteScalar()) != "5";   // 5 = Regional Center user
        }
    }

    // every log row that belongs to a student, newest first
    private DataTable LogRows()
    {
        const string sql =
            "SELECT Reg_No, Cand_Name, LTRIM(RTRIM(Email)) AS Email, Level_Names, From_City_Name, To_City_Name " +
            "FROM dbo.RC_HQ_Move_Log ORDER BY Log_ID DESC";
        DataTable t = new DataTable();
        using (SqlDataAdapter da = new SqlDataAdapter(sql, ConnStr()))
            da.Fill(t);
        return t;
    }

    // latest row of each student
    private static Dictionary<string, DataRow> Latest(DataTable rows)
    {
        Dictionary<string, DataRow> d = new Dictionary<string, DataRow>();
        foreach (DataRow r in rows.Rows)
        {
            string reg = Convert.ToString(r["Reg_No"]);
            if (!d.ContainsKey(reg)) d[reg] = r;
        }
        return d;
    }

    private static int CountWithEmail(Dictionary<string, DataRow> students)
    {
        int n = 0;
        foreach (DataRow r in students.Values)
            if (Convert.ToString(r["Email"]).Contains("@")) n++;
        return n;
    }

    private static string Fill(string text, DataRow r, string email)
    {
        if (r == null) return text;   // not in the table: send exactly as typed
        string toCity = Convert.ToString(r["To_City_Name"]);
        return text.Replace("#StudentName", Convert.ToString(r["Cand_Name"]))
                   .Replace("#StudentRegistrationNumber", Convert.ToString(r["Reg_No"]))
                   .Replace("#StudentEmail", email)
                   .Replace("#Level", Convert.ToString(r["Level_Names"]))
                   .Replace("#FromCity", Convert.ToString(r["From_City_Name"]))
                   .Replace("#ToCity", toCity.Length > 0 ? toCity : "not yet assigned");
    }

    // SMTP server and From address come from <system.net><mailSettings> in web.config
    private void Send(SmtpClient smtp, string to, DataRow r)
    {
        using (MailMessage m = new MailMessage())
        {
            m.To.Add(new MailAddress(to));
            m.Subject = Fill(txtSubject.Text, r, to).Replace("\r", " ").Replace("\n", " ");
            m.Body = Fill(txtBody.Text, r, to);
            m.BodyEncoding = m.SubjectEncoding = Encoding.UTF8;
            smtp.Send(m);
        }
    }

    private bool HasText()
    {
        if (txtSubject.Text.Trim().Length > 0 && txtBody.Text.Trim().Length > 0) return true;
        lblMsg.Text = "Please write the subject and the content.";
        return false;
    }

    protected void btnTest_Click(object sender, EventArgs e)
    {
        if (!HasText()) return;
        try
        {
            string to = txtTest.Text.Trim();
            DataTable rows = LogRows();
            DataRow r = null;   // stays null if the address is not in the table
            foreach (DataRow x in rows.Rows)
                if (string.Equals(Convert.ToString(x["Email"]), to, StringComparison.OrdinalIgnoreCase))
                {
                    r = Latest(rows)[Convert.ToString(x["Reg_No"])];
                    break;
                }
            using (SmtpClient smtp = new SmtpClient())
                Send(smtp, to, r);
            lblMsg.Text = "Test mail sent.";
        }
        catch (Exception ex)
        {
            lblMsg.Text = HttpUtility.HtmlEncode("Test mail failed: " + ex.Message);
        }
    }

    protected void btnSend_Click(object sender, EventArgs e)
    {
        if (!HasText()) return;
        List<KeyValuePair<string, DataRow>> list = new List<KeyValuePair<string, DataRow>>();
        foreach (DataRow r in Latest(LogRows()).Values)
        {
            string email = Convert.ToString(r["Email"]);
            if (email.Contains("@")) list.Add(new KeyValuePair<string, DataRow>(email, r));
        }
        SendList(list, new List<string>());
    }

    protected void btnSome_Click(object sender, EventArgs e)
    {
        if (!HasText()) return;
        DataTable rows = LogRows();
        Dictionary<string, DataRow> latest = Latest(rows);
        List<KeyValuePair<string, DataRow>> list = new List<KeyValuePair<string, DataRow>>();
        List<string> notFound = new List<string>();
        HashSet<string> done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string part in txtEmails.Text.Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string email = part.Trim();
            if (email.Length == 0 || !done.Add(email)) continue;

            // find whose email it is (any row), then use that student's latest details
            DataRow match = null;
            foreach (DataRow r in rows.Rows)
                if (string.Equals(Convert.ToString(r["Email"]), email, StringComparison.OrdinalIgnoreCase)) { match = r; break; }

            if (match == null) notFound.Add(email);
            else list.Add(new KeyValuePair<string, DataRow>(email, latest[Convert.ToString(match["Reg_No"])]));
        }

        if (list.Count == 0 && notFound.Count == 0) { lblMsg.Text = "Please type at least one email ID."; return; }
        SendList(list, notFound);
    }

    private void SendList(List<KeyValuePair<string, DataRow>> list, List<string> notFound)
    {
        Server.ScriptTimeout = 1800;
        int sent = 0;
        List<string> failed = new List<string>();
        using (SmtpClient smtp = new SmtpClient())
        {
            foreach (KeyValuePair<string, DataRow> item in list)
            {
                try
                {
                    Send(smtp, item.Key, item.Value);
                    sent++;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Move log mail " + item.Key + ": " + ex);
                    failed.Add(item.Key);
                }
            }
        }
        string msg = "Sent: " + sent + ". Failed: " + failed.Count + (failed.Count > 0 ? " (" + string.Join(", ", failed) + ")" : "");
        if (notFound.Count > 0) msg += ". Not found in Move Log, not sent: " + string.Join(", ", notFound);
        lblMsg.Text = HttpUtility.HtmlEncode(msg);
    }
}
