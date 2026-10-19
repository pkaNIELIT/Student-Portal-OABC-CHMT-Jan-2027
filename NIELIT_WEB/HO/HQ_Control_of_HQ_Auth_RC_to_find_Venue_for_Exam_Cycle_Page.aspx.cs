using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

/// <summary>
/// HQ: controls the HQ_Auth_RC_to_find_Venue_for_Exam_Cycle page for the fixed cycle (January 2027).
/// Options: Last Exam Cycle Count and Course Selection (the old "Enable Button" option was removed;
///          Enable_Button_Enabled is set to 1 automatically by the table default when Enable is clicked).
/// Enable  : only if both options are Enabled -> NEW row in HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle
///           (usp_HQ_Set_PageControl) which opens the Enable button on HQ_Auth_RC_to_find_Venue_for_Exam_Cycle.
/// Disable : NEW row with all flags = 0 and HQ_Auth_RC_to_find_Venue_in_Exam_Cycle.HQAuthRC = 0
///           (usp_HQ_Set_PageControl / usp_HQ_Set_Approval, in one transaction).
///           The course selection already saved is kept as it is.
/// Every Enable / Disable click is a new row (history with date and time).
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

    // Read the latest 2 flags (control table) and the authorization flag (HQAuthRC) and show them
    private void LoadSaved()
    {
        DataTable dt = new DataTable();
        DataTable da;
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_PageControl", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                new SqlDataAdapter(cmd).Fill(dt);
            }
            da = GetApproval(conn, null);
        }

        DataRow r = dt.Rows[0];
        bool cycle = Convert.ToBoolean(r["Last_Cycle_Enabled"]);
        bool subj  = Convert.ToBoolean(r["Exam_Subjects_Enabled"]);
        bool authorised = da.Rows.Count > 0 && Convert.ToBoolean(da.Rows[0]["Enable_Disable"]);

        rbCycleEnable.Checked = cycle;  rbCycleDisable.Checked = !cycle;
        rbSubjEnable.Checked  = subj;   rbSubjDisable.Checked  = !subj;
        btnEnable.Enabled = cycle && subj;

        lblStatus.Text = "Last Exam Cycle Count: " + State(cycle) +
                         " &nbsp;|&nbsp; Course Selection: " + State(subj) +
                         "<br />RC Venue Page: " +
                         (authorised ? "<span class='on'>ENABLED</span>" : "<span class='off'>NOT enabled</span>") +
                         " for " + new DateTime(ExamYear, ExamMonth, 1).ToString("MMMM yyyy") + ".";
    }

    private static string State(bool on)
    {
        return on ? "<span class='on'>ENABLED</span>" : "<span class='off'>DISABLED</span>";
    }

    // Reads usp_HQ_Get_Approval on an open connection (optionally inside a transaction)
    private DataTable GetApproval(SqlConnection conn, SqlTransaction tx)
    {
        DataTable da = new DataTable();
        bool opened = false;
        if (conn.State != ConnectionState.Open) { conn.Open(); opened = true; }
        try
        {
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_Approval", conn, tx))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                new SqlDataAdapter(cmd).Fill(da);
            }
        }
        finally
        {
            if (opened) conn.Close();
        }
        return da;
    }

    // Enable: works only if both options are Enabled (checked again on the server). Saves a NEW row.
    protected void btnEnable_Click(object sender, EventArgs e)
    {
        if (!(rbCycleEnable.Checked && rbSubjEnable.Checked))
        {
            Say("Last Exam Cycle Count and Course Selection must both be Enabled.", System.Drawing.Color.Red);
            btnEnable.Enabled = false;
            return;
        }

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                SetPageControl(conn, null, true);   // new row, Enable_Button_Enabled = default 1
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

    // Disable: saves a NEW row with flags = 0 and sets HQAuthRC = 0 (if the RC page was ever enabled) in one transaction
    protected void btnDisable_Click(object sender, EventArgs e)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                // Keep the course selection already saved (do not reset it to all courses)
                DataTable appr = GetApproval(conn, null);

                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    SetPageControl(conn, tx, false);

                    // Only if the Auth page was used before; otherwise no row is created in HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
                    if (appr.Rows.Count > 0)
                    {
                        DataRow a = appr.Rows[0];
                        bool lo = Convert.ToBoolean(a["Level_O"]);
                        bool la = Convert.ToBoolean(a["Level_A"]);
                        bool lb = Convert.ToBoolean(a["Level_B"]);
                        bool lc = Convert.ToBoolean(a["Level_C"]);
                        bool lt = Convert.ToBoolean(a["Level_T"]);
                        if (!(lo || la || lb || lc || lt)) lo = la = lb = lc = lt = true;   // safety

                        using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_Approval", conn, tx))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                            cmd.Parameters.AddWithValue("@Last_Cycle", FixedLastCycle);
                            cmd.Parameters.AddWithValue("@Enable_Disable", false);     // HQAuthRC = 0
                            cmd.Parameters.AddWithValue("@Level_O", lo);
                            cmd.Parameters.AddWithValue("@Level_A", la);
                            cmd.Parameters.AddWithValue("@Level_B", lb);
                            cmd.Parameters.AddWithValue("@Level_C", lc);
                            cmd.Parameters.AddWithValue("@Level_T", lt);
                            cmd.Parameters.AddWithValue("@User_No", loginUserNo);
                            cmd.Parameters.AddWithValue("@Log_Change", false);         // this page already wrote its own history row
                            cmd.ExecuteNonQuery();
                        }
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

    // Writes a NEW row to HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle (both flags = value).
    // Enable_Button_Enabled is set inside the procedure (table default 1 on Enable, 0 on Disable).
    private void SetPageControl(SqlConnection conn, SqlTransaction tx, bool value)
    {
        using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_PageControl", conn, tx))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
            cmd.Parameters.AddWithValue("@Last_Cycle_Enabled", value);
            cmd.Parameters.AddWithValue("@Exam_Subjects_Enabled", value);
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
