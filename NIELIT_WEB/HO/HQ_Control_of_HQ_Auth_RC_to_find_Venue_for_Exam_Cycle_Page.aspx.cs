using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

/// <summary>
/// HQ: controls the HQ_Auth_RC_to_find_Venue_for_Exam_Cycle page for the fixed cycle (January 2027).
/// Options: Last Exam Cycle Count and Course Selection.
///          First time the page is opened (no row saved yet) BOTH options are set to Enable by default.
/// Enable  : works if EITHER option is Enabled (OR rule) -> NEW row in HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle
///           (usp_HQ_Set_PageControl, saves each option as selected; Enable_Button_Enabled = 1) which opens the Enable button
///           on HQ_Auth_RC_to_find_Venue_for_Exam_Cycle.
/// Disable : NEW row with both flags = 0 and HQ_Auth_RC_to_find_Venue_in_Exam_Cycle.HQAuthRC = 0
///           (usp_HQ_Set_Approval then usp_HQ_Set_PageControl, in one transaction).
///           The course selection already saved is kept as it is (including the CHM-T flag, see below).
/// Every Enable / Disable click is also logged as a new row in History_HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
/// (done inside usp_HQ_Set_PageControl).
///
/// CHM-T (Computer Hardware Maintenance-Technician) course:
///   The 1 / 0 switch that adds (1) or does not add (0) CHM-T is NOT in this file. It is the ShowCHMT line in
///   HQ_Auth_RC_to_find_Venue_for_Exam_Cycle.aspx.cs (read the comment block at the top of that file).
///   This page has no course boxes, so it needs no flag and no change when CHM-T is added or removed.
///   The only place it touches the course columns is Disable: it reads the saved Level_O/A/B/C/T (usp_HQ_Get_Approval)
///   and writes them back unchanged (usp_HQ_Set_Approval) with HQAuthRC = 0. T is already in the database
///   (column T + procedures), so nothing has to be changed here or in the database later.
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
        bool hasRow = Convert.ToBoolean(r["Has_Row"]);

        // First time (nothing saved yet): both options are Enable by default
        bool cycle = hasRow ? Convert.ToBoolean(r["Last_Cycle_Enabled"]) : true;
        bool subj  = hasRow ? Convert.ToBoolean(r["Exam_Subjects_Enabled"]) : true;
        bool authorised = da.Rows.Count > 0 && Convert.ToBoolean(da.Rows[0]["Enable_Disable"]);

        rbCycleEnable.Checked = cycle;  rbCycleDisable.Checked = !cycle;
        rbSubjEnable.Checked  = subj;   rbSubjDisable.Checked  = !subj;
        btnEnable.Enabled = cycle || subj;     // OR rule

        lblStatus.Text = "Last Exam Cycle Count: " + State(cycle) +
                         " &nbsp;|&nbsp; Course Selection: " + State(subj) +
                         (hasRow ? "" : "<br />Nothing saved yet: both options are set to Enable by default. Click Enable to save.") +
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

    // Enable: works if EITHER option is Enabled (checked again on the server). Saves a NEW row.
    protected void btnEnable_Click(object sender, EventArgs e)
    {
        bool cycle = rbCycleEnable.Checked;
        bool subj  = rbSubjEnable.Checked;

        if (!(cycle || subj))
        {
            Say("Enable at least one option: Last Exam Cycle Count or Course Selection.", System.Drawing.Color.Red);
            btnEnable.Enabled = false;
            return;
        }

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                SetPageControl(conn, null, cycle, subj);   // new row (+ history row), Enable_Button_Enabled = 1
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

    // Disable: sets HQAuthRC = 0 (if the RC page was ever enabled) and saves a NEW row with both flags = 0, in one transaction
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
                    // 1) Auth table first (only if the Auth page was used before), so the history row written in step 2 shows HQAuthRC = 0
                    if (appr.Rows.Count > 0)
                    {
                        DataRow a = appr.Rows[0];
                        bool lo = Convert.ToBoolean(a["Level_O"]);
                        bool la = Convert.ToBoolean(a["Level_A"]);
                        bool lb = Convert.ToBoolean(a["Level_B"]);
                        bool lc = Convert.ToBoolean(a["Level_C"]);
                        bool lt = Convert.ToBoolean(a["Level_T"]);   // CHM-T: written back exactly as saved (1 = ticked, 0 = not)
                        if (!(lo || la || lb || lc || lt)) lo = la = lb = lc = true;   // safety (CHM-T is not forced on)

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
                            cmd.Parameters.AddWithValue("@Level_T", lt);               // CHM-T (column T, default 0 in the database)
                            cmd.Parameters.AddWithValue("@User_No", loginUserNo);
                            cmd.Parameters.AddWithValue("@Log_Change", false);         // Is_Change / Change_Date untouched, no history row here
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // 2) Control table: new row with both flags = 0 + history row (CONTROL_DISABLE)
                    SetPageControl(conn, tx, false, false);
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

    // Writes a NEW row to HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle (and its history row).
    // Enable_Button_Enabled is set inside the procedure: 1 if either flag is 1, otherwise 0.
    private void SetPageControl(SqlConnection conn, SqlTransaction tx, bool cycle, bool subj)
    {
        using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_PageControl", conn, tx))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
            cmd.Parameters.AddWithValue("@Last_Cycle_Enabled", cycle);
            cmd.Parameters.AddWithValue("@Exam_Subjects_Enabled", subj);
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
