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
/// Courses (O, A, B, C, T):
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

    Int32 loginUserNo = 0;
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsSessionAlive() == false)
            Response.Redirect("../Index.aspx");

        loginUserNo = Convert.ToInt32(Session["UserID"]);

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
            // First time for this cycle: all courses selected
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
        chkLevelT.Checked = t;
    }

    // "O,A,B,C,T" / "A,T" ... (text shown on the page)
    private static string CoursesText(bool o, bool a, bool b, bool c, bool t)
    {
        System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>();
        if (o) l.Add("O");
        if (a) l.Add("A");
        if (b) l.Add("B");
        if (c) l.Add("C");
        if (t) l.Add("T");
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

        // Courses: all selected on the first time (ApplyState forced them), HQ's choice afterwards
        bool o = chkLevelO.Checked, a = chkLevelA.Checked, b = chkLevelB.Checked,
             c = chkLevelC.Checked, t = chkLevelT.Checked;

        if (!(o || a || b || c || t))
        {
            Say("Please select at least one course.", System.Drawing.Color.Red);
            ApplyState(false);
            return;
        }

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_Approval", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                cmd.Parameters.AddWithValue("@Last_Cycle", FixedLastCycle);   // always 4
                cmd.Parameters.AddWithValue("@Enable_Disable", true);
                cmd.Parameters.AddWithValue("@Level_O", o);
                cmd.Parameters.AddWithValue("@Level_A", a);
                cmd.Parameters.AddWithValue("@Level_B", b);
                cmd.Parameters.AddWithValue("@Level_C", c);
                cmd.Parameters.AddWithValue("@Level_T", t);
                cmd.Parameters.AddWithValue("@User_No", loginUserNo);         // Created_By
                cmd.Parameters.AddWithValue("@Log_Change", true);             // sets Is_Change / Change_Date and adds a history row
                conn.Open();
                cmd.ExecuteNonQuery();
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
