using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

/// <summary>
/// HQ: controls the HQ_Auth_RC_to_find_Venue_for_Exam_Cycle page for the fixed cycle (January 2027).
/// Enable  : only if Exam Last Cycle, Exam Subjects and Enable Button are all Enabled
///           -> HQ_PageControl flags = 1,1,1 (opens the Enable button on HQ_Auth_RC_to_find_Venue_for_Exam_Cycle).
/// Disable : HQ_PageControl flags = 0,0,0 and HQ_Auth_RC_to_find_Venue_in_Exam_Cycle.HQAuthRC = 0
///           (usp_HQ_Set_PageControl / usp_HQ_Set_Approval, in one transaction).
/// </summary>
public partial class HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle_Page : BasePage
{
    // Fixed exam cycle (same as HQ_Auth_RC_to_find_Venue_for_Exam_Cycle)
    private const int ExamMonth = 1;
    private const int ExamYear = 2027;
    private const int FixedLastCycle = 4;

    Int32 loginUserNo = 0;
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsSessionAlive() == false)
            Response.Redirect("../Index.aspx");

        loginUserNo = Convert.ToInt32(Session["UserID"]);

        if (IsPostBack) return;

        lblCycle.Text = new DateTime(ExamYear, ExamMonth, 1).ToString("MMMM yyyy");
        LoadSaved();
    }

    // Read the 3 flags (HQ_PageControl) and the authorization flag (HQAuthRC) and show them
    private void LoadSaved()
    {
        DataTable dt = new DataTable();
        DataTable da = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_PageControl", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                new SqlDataAdapter(cmd).Fill(dt);
            }
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_Approval", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                new SqlDataAdapter(cmd).Fill(da);
            }
        }

        DataRow r = dt.Rows[0];
        bool cycle  = Convert.ToBoolean(r["Last_Cycle_Enabled"]);
        bool subj   = Convert.ToBoolean(r["Exam_Subjects_Enabled"]);
        bool button = Convert.ToBoolean(r["Enable_Button_Enabled"]);
        bool authorised = da.Rows.Count > 0 && Convert.ToBoolean(da.Rows[0]["Enable_Disable"]);

        rbCycleEnable.Checked  = cycle;   rbCycleDisable.Checked  = !cycle;
        rbSubjEnable.Checked   = subj;    rbSubjDisable.Checked   = !subj;
        rbButtonEnable.Checked = button;  rbButtonDisable.Checked = !button;
        btnEnable.Enabled = cycle && subj && button;

        lblStatus.Text = "Last Cycle: " + State(cycle) +
                         " &nbsp;|&nbsp; Exam Subjects: " + State(subj) +
                         " &nbsp;|&nbsp; Enable Button: " + State(button) +
                         "<br />RC Venue Page: " +
                         (authorised ? "<span class='on'>ENABLED</span>" : "<span class='off'>NOT enabled</span>") +
                         " for " + new DateTime(ExamYear, ExamMonth, 1).ToString("MMMM yyyy") + ".";
    }

    private static string State(bool on)
    {
        return on ? "<span class='on'>ENABLED</span>" : "<span class='off'>DISABLED</span>";
    }

    // Enable: works only if all 3 options are Enabled (checked again on the server)
    protected void btnEnable_Click(object sender, EventArgs e)
    {
        if (!(rbCycleEnable.Checked && rbSubjEnable.Checked && rbButtonEnable.Checked))
        {
            Say("Last Cycle, Exam Subjects and Enable Button must all be Enabled.", System.Drawing.Color.Red);
            btnEnable.Enabled = false;
            return;
        }

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                SetPageControl(conn, null, true);
            }
            // Two messages, each in its own colour, with a blank line between them
            SayHtml(Span("Enabled successfully.", "green") + "<br /><br />" +
                    Span("The Enable button on the HQ Authorization For Regional Centers to Find Venues for Exam Cycle page is now active.", "blue"));
        }
        catch (SqlException ex)
        {
            Say(ex.Message, System.Drawing.Color.Red);
        }

        LoadSaved();
    }

    // Disable: sets everything back to 0 (page flags + HQAuthRC) in one transaction
    protected void btnDisable_Click(object sender, EventArgs e)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    SetPageControl(conn, tx, false);

                    using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_Approval", conn, tx))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                        cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                        cmd.Parameters.AddWithValue("@Last_Cycle", FixedLastCycle);
                        cmd.Parameters.AddWithValue("@Enable_Disable", false);     // HQAuthRC = 0
                        cmd.Parameters.AddWithValue("@Level_O", true);
                        cmd.Parameters.AddWithValue("@Level_A", true);
                        cmd.Parameters.AddWithValue("@Level_B", true);
                        cmd.Parameters.AddWithValue("@Level_C", true);
                        cmd.Parameters.AddWithValue("@Level_T", true);
                        cmd.Parameters.AddWithValue("@User_No", loginUserNo);
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
            Say("Disabled successfully.", System.Drawing.Color.Green);
        }
        catch (SqlException ex)
        {
            Say(ex.Message, System.Drawing.Color.Red);
        }

        LoadSaved();
    }

    // Writes the 3 flags to HQ_PageControl (all = value)
    private void SetPageControl(SqlConnection conn, SqlTransaction tx, bool value)
    {
        using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_PageControl", conn, tx))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
            cmd.Parameters.AddWithValue("@Last_Cycle_Enabled", value);
            cmd.Parameters.AddWithValue("@Exam_Subjects_Enabled", value);
            cmd.Parameters.AddWithValue("@Enable_Button_Enabled", value);
            cmd.Parameters.AddWithValue("@User_No", loginUserNo);
            cmd.ExecuteNonQuery();
        }
    }

    // One coloured, HTML-encoded piece of text (use several with <br /> between them for multi-line messages)
    private string Span(string text, string color)
    {
        return "<span style='color:" + color + "'>" + Server.HtmlEncode(text) + "</span>";
    }

    // Shows ready-made HTML (built with Span + <br />) in the message label
    private void SayHtml(string html)
    {
        lblMsg.Text = html;
        lblMsg.Visible = true;
    }

    private void Say(string text, System.Drawing.Color color)
    {
        lblMsg.Text = Server.HtmlEncode(text);
        lblMsg.ForeColor = color;
        lblMsg.Visible = true;
    }
}
