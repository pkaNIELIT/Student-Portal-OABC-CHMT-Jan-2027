using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

/// <summary>
/// HQ: enable the RC venue entry for the fixed cycle (January 2027).
/// Saves with usp_HQ_Set_Approval (HQ_Auth_RC_to_find_Venue_in_Exam_Cycle); reads it back with usp_HQ_Get_Approval.
/// Exam Month, Exam Year and Last Cycle (4) are fixed and cannot be changed from the UI.
///
/// ============================================================================================================
/// CHM-T (Computer Hardware Maintenance-Technician) COURSE SWITCH  --  READ THIS BEFORE TOUCHING THE COURSES
/// ============================================================================================================
/// History: CHM-T was added to this page, then removed (new requirement), then added again (newer requirement).
///          Because the requirement keeps changing, CHM-T is now controlled by ONE flag in this file:
///
///              private const int ShowCHMT = 1;      // see "CHM-T SWITCH" below, inside the class
///
///     ShowCHMT = 1  -> CHM-T is ADDED   : the CHM-T column + tick box are shown on the page, the CHM-T tick box
///                      takes part in the "select at least one course" check, the caution pop-up, the status text
///                      and it is saved (Level_T = 1 / 0) in HQ_Auth_RC_to_find_Venue_in_Exam_Cycle.T
///     ShowCHMT = 0  -> CHM-T is NOT ADDED: the CHM-T column + tick box are hidden, they are ignored by every
///                      check / message, and Level_T = 0 is always saved. The page looks and works as the 4-course
///                      page (O, A, B, C) again.
///
///     TO SWITCH:  change ONLY the number 1 / 0 on the ShowCHMT line. Nothing else in code, nothing in the .aspx
///                 and NOTHING in the database has to be changed.
///
/// What is already done in the database (so no database change is needed when the flag is switched):
///     - Column  T  (BIT, NOT NULL, default 0) exists in  HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
///                                                    and  History_HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
///     - usp_HQ_Get_Approval   returns Level_T
///     - usp_HQ_Set_Approval   accepts @Level_T (default 0) and saves / compares / logs it
///     - usp_HQ_Set_PageControl writes T into the history row
///     (script: CHM-T_Database_Script.sql)
///
/// IMPORTANT: the matching page HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle_Page needs no flag. It only copies
///            the saved Level_T back when HQ clicks Disable. So change the flag in THIS file only.
///
/// Meaning of the flag in short:  1 = add CHM-T, 0 = do not add CHM-T.
/// Data note: while ShowCHMT = 0, rows saved from this page get T = 0. When it is switched back to 1, the first time the
///            page is opened for a cycle with no row, all courses (including CHM-T) are ticked as before; if a row
///            exists, the saved T value is shown (it will be 0 if the last save was made while the flag was 0, so
///            HQ has to tick CHM-T again and click Enable).
/// ============================================================================================================
///
/// Courses (O, A, B, C and T when ShowCHMT = 1):
///   - No row yet for this cycle in HQ_Auth_RC_to_find_Venue_in_Exam_Cycle : ALL courses are selected (locked).
///   - Row exists (Enable was clicked before)                              : HQ can select / deselect courses.
/// Every click on Enable (OK in the pop-up) saves the courses in HQ_Auth_RC_to_find_Venue_in_Exam_Cycle
/// (Change_Date = date/time of the click, Is_Change = 1 if the course selection changed, else 0) and, in the same
/// transaction, adds a NEW row in History_HQ_Auth_RC_to_find_Venue_in_Exam_Cycle (usp_HQ_Set_Approval, @Log_Change = 1).
///
/// The Enable button works only when HQ has enabled at least ONE of the two options (Last Exam Cycle Count OR Course Selection)
/// on HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle_Page (latest row of the control table, usp_HQ_Get_PageControl).
/// </summary>
public partial class HQ_Auth_RC_to_find_Venue_for_Exam_Cycle : BasePage
{
    // Fixed exam cycle
    private const int ExamMonth = 1;
    private const int ExamYear = 2027;
    private const int FixedLastCycle = 4;     // Last Cycle is always 4

    // ------------------------------------------------------------------------------------------
    // CHM-T SWITCH  (the ONLY line to change to add / remove the CHM-T course)
    //     1 = ADD CHM-T     (column shown, validated, saved as T = 1/0)
    //     0 = DO NOT ADD    (column hidden, ignored, saved as T = 0)
    // No database change is needed. Full explanation in the comment block at the top of this file.
    // ------------------------------------------------------------------------------------------
    private const int ShowCHMT = 1;

    // true when CHM-T is added (ShowCHMT = 1). Used everywhere below, so do not edit this line.
    private static readonly bool UseCHMT = (ShowCHMT == 1);

    Int32 loginUserNo = 0;
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsSessionAlive() == false)
            Response.Redirect("../Index.aspx");

        loginUserNo = Convert.ToInt32(Session["UserID"]);

        // CHM-T column: show (ShowCHMT = 1) or hide (ShowCHMT = 0) the header cell and the tick-box cell.
        // A hidden control is not rendered, so the browser never posts it back.
        thLevelT.Visible = UseCHMT;
        tdLevelT.Visible = UseCHMT;

        // Locked controls: set on every request (disabled controls are not posted back by the browser)
        txtExamMonth.Text = new DateTime(ExamYear, ExamMonth, 1).ToString("MMMM");
        txtExamYear.Text = ExamYear.ToString();

        if (ddlLastCycle.Items.Count == 0)
            ddlLastCycle.Items.Add(new ListItem("Last " + FixedLastCycle + " Cycles", FixedLastCycle.ToString()));
        ddlLastCycle.SelectedValue = FixedLastCycle.ToString();

        // Button + course boxes + status (checked on every request)
        ApplyState(!IsPostBack);
    }

    // True when (Last Exam Cycle Count OR Course Selection) is enabled and the Enable Button flag is on (latest control row)
    private bool IsControlOpen()
    {
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_PageControl", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
            new SqlDataAdapter(cmd).Fill(dt);
        }

        if (dt.Rows.Count == 0) return false;
        DataRow r = dt.Rows[0];
        return (Convert.ToBoolean(r["Last_Cycle_Enabled"]) || Convert.ToBoolean(r["Exam_Subjects_Enabled"]))
            && Convert.ToBoolean(r["Enable_Button_Enabled"]);
    }

    // Saved approval rows for the cycle (newest first)
    private DataTable GetApproval()
    {
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_Approval", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
            new SqlDataAdapter(cmd).Fill(dt);
        }
        return dt;
    }

    // Sets Enable button, course boxes (locked or editable) and the status line from the database
    // loadLevelsFromDb = true on the first load of the page: ticks the saved courses
    private void ApplyState(bool loadLevelsFromDb)
    {
        bool controlOpen = IsControlOpen();
        DataTable saved = GetApproval();
        bool hasEntry = saved.Rows.Count > 0;

        btnEnable.Enabled = controlOpen;

        // Courses can be changed only when an entry exists for the cycle and HQ has opened the page
        bool editable = hasEntry && controlOpen;
        chkLevelO.Enabled = chkLevelA.Enabled = chkLevelB.Enabled = chkLevelC.Enabled = chkLevelT.Enabled = editable;

        if (!hasEntry)
        {
            // First time for this cycle: all courses selected (CHM-T only counts when ShowCHMT = 1, see SetLevels)
            SetLevels(true, true, true, true, true);
        }
        else if (loadLevelsFromDb)
        {
            DataRow r = saved.Rows[0];
            SetLevels(Convert.ToBoolean(r["Level_O"]), Convert.ToBoolean(r["Level_A"]),
                      Convert.ToBoolean(r["Level_B"]), Convert.ToBoolean(r["Level_C"]),
                      Convert.ToBoolean(r["Level_T"]));
        }

        ShowStatus(saved, controlOpen);
    }

    private void SetLevels(bool o, bool a, bool b, bool c, bool t)
    {
        chkLevelO.Checked = o;
        chkLevelA.Checked = a;
        chkLevelB.Checked = b;
        chkLevelC.Checked = c;
        chkLevelT.Checked = UseCHMT && t;     // CHM-T: ticked only when ShowCHMT = 1 (0 = never ticked)
    }

    // "O,A,B,C" / "A,C" ... (text shown on the page). "T" is listed only when ShowCHMT = 1.
    private static string CoursesText(bool o, bool a, bool b, bool c, bool t)
    {
        System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>();
        if (o) l.Add("O");
        if (a) l.Add("A");
        if (b) l.Add("B");
        if (c) l.Add("C");
        if (UseCHMT && t) l.Add("T");         // CHM-T: ShowCHMT = 1 -> listed, 0 -> never listed
        return string.Join(",", l.ToArray());
    }

    private void ShowStatus(DataTable dt, bool controlOpen)
    {
        string period = new DateTime(ExamYear, ExamMonth, 1).ToString("MMMM yyyy");
        string gate = controlOpen ? "" : "<br />The Enable button is inactive until HQ enables it from the HQ Date Sheet Control page.";

        if (dt.Rows.Count == 0)
        {
            lblStatus.Text = "RC Venue Entry Page: <span class='off'>NOT ENABLED</span> for " + period + "." +
                             "<br />First time for this cycle: all courses are selected." + gate;
            return;
        }

        DataRow r = dt.Rows[0];
        bool enabled = Convert.ToBoolean(r["Enable_Disable"]);
        string courses = CoursesText(Convert.ToBoolean(r["Level_O"]), Convert.ToBoolean(r["Level_A"]),
                                     Convert.ToBoolean(r["Level_B"]), Convert.ToBoolean(r["Level_C"]),
                                     Convert.ToBoolean(r["Level_T"]));
        string change = "";
        if (r["Change_Date"] != DBNull.Value)
            change = "<br />Last Enable click: " + Convert.ToDateTime(r["Change_Date"]).ToString("dd-MMM-yyyy hh:mm tt") +
                     (Convert.ToBoolean(r["Is_Change"]) ? " (course selection was changed)." : " (no change in courses).");
        string hint = controlOpen ? "<br />You can select or deselect courses and click Enable to save the change." : "";

        lblStatus.Text = "RC Venue Entry: " +
            (enabled ? "<span class='on'>ENABLED</span>" : "<span class='off'>NOT enabled</span>") +
            " for " + period + "." +
            "<br />Courses saved: <b>" + courses + "</b> (last saved " + Convert.ToDateTime(r["Created_On"]).ToString("dd-MMM-yyyy hh:mm tt") + ")." +
            change + hint + gate;
    }

    // OK button of the Caution pop-up: this is the Enable action
    protected void btnOk_Click(object sender, EventArgs e)
    {
        // Server-side guard: HQ may have disabled the options after the page was loaded
        if (!IsControlOpen())
        {
            Say("Enable is not allowed. HQ has not enabled this option on the HQ Date Sheet Control page.", System.Drawing.Color.Red);
            ApplyState(false);
            return;
        }

        // Courses: all selected on the first time (ApplyState forced them), HQ's choice afterwards.
        // CHM-T (t): ShowCHMT = 1 -> the tick box value, ShowCHMT = 0 -> always false (not added).
        bool o = chkLevelO.Checked, a = chkLevelA.Checked, b = chkLevelB.Checked,
             c = chkLevelC.Checked;
        bool t = UseCHMT && chkLevelT.Checked;

        if (!(o || a || b || c || t))
        {
            Say("Please select at least one course.", System.Drawing.Color.Red);
            ApplyState(false);
            return;
        }

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        // STEP 1: make HQAuthRC = 0 for ALL rows (must be first, the procedure checks this)
                        using (SqlCommand cmd0 = new SqlCommand(
                            "UPDATE dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle SET HQAuthRC = 0", conn, tran))
                        {
                            cmd0.ExecuteNonQuery();
                        }

                        // STEP 2: existing save (the procedure now sees no other row with 1)
                        using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_Approval", conn, tran))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                            cmd.Parameters.AddWithValue("@Last_Cycle", FixedLastCycle);
                            cmd.Parameters.AddWithValue("@Enable_Disable", true);
                            cmd.Parameters.AddWithValue("@Level_O", o);
                            cmd.Parameters.AddWithValue("@Level_A", a);
                            cmd.Parameters.AddWithValue("@Level_B", b);
                            cmd.Parameters.AddWithValue("@Level_C", c);
                            cmd.Parameters.AddWithValue("@Level_T", t);
                            cmd.Parameters.AddWithValue("@User_No", loginUserNo);
                            cmd.Parameters.AddWithValue("@Log_Change", true);
                            cmd.ExecuteNonQuery();
                        }

                        // STEP 3: make sure the cycle shown on the page (Jan 2027) is 1
                        using (SqlCommand cmd2 = new SqlCommand(
                            "UPDATE dbo.HQ_Auth_RC_to_find_Venue_in_Exam_Cycle SET HQAuthRC = 1 " +
                            "WHERE Exam_Month = @Exam_Month AND Exam_Year = @Exam_Year", conn, tran))
                        {
                            cmd2.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                            cmd2.Parameters.AddWithValue("@Exam_Year", ExamYear);
                            cmd2.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }
            Say("Enabled successfully. Courses: " + CoursesText(o, a, b, c, t) + ".", System.Drawing.Color.Green);
        }
        catch (SqlException ex)
        {
            Say(ex.Message, System.Drawing.Color.Red);
        }

        // An entry now exists, so the courses become editable from the next visit onwards
        ApplyState(false);
    }

    private void Say(string text, System.Drawing.Color color)
    {
        lblMsg.Text = Server.HtmlEncode(text);
        lblMsg.ForeColor = color;
        lblMsg.Visible = true;
    }
}
