using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

/// <summary>
/// HQ: enable the date sheet / RC venue entry for the fixed cycle (January 2027) for all levels.
/// Saves to HQ_Approval with usp_HQ_Set_Approval; reads it back with usp_HQ_Get_Approval.
/// Exam Month, Exam Year, Last Cycle (4) and all level ticks are fixed and cannot be changed from the UI.
/// The Enable button is controlled from HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle_Page: it works only when HQ_PageControl has
/// Exam Last Cycle, Exam Subjects and Enable Button all enabled (usp_HQ_Get_PageControl).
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

        chkLevelO.Checked = chkLevelA.Checked = chkLevelB.Checked = chkLevelC.Checked = chkLevelT.Checked = true;

        // Enable button works only if HQ enabled all 3 options on HQ_Control_of_HQ_Auth_RC_to_find_Venue_for_Exam_Cycle_Page (checked on every request)
        btnEnable.Enabled = IsControlOpen();

        if (IsPostBack) return;

        LoadSaved();
    }

    // True only when Exam Last Cycle, Exam Subjects and Enable Button are all enabled in HQ_PageControl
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
        return Convert.ToBoolean(r["Last_Cycle_Enabled"])
            && Convert.ToBoolean(r["Exam_Subjects_Enabled"])
            && Convert.ToBoolean(r["Enable_Button_Enabled"]);
    }

    // Read HQ_Approval and show the status line
    private void LoadSaved()
    {
        string period = new DateTime(ExamYear, ExamMonth, 1).ToString("MMMM yyyy");

        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_Approval", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
            cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
            new SqlDataAdapter(cmd).Fill(dt);
        }

        string gate = btnEnable.Enabled ? "" : "<br />The Enable button is inactive until HQ enables it from the HQ Date Sheet Control page.";

        if (dt.Rows.Count == 0)
        {
            lblStatus.Text = "RC Venue Entry Page: <span class='off'>NOT ENABLED</span> for " + period + "." + gate;
            return;
        }

        bool enabled = Convert.ToBoolean(dt.Rows[0]["Enable_Disable"]);
        lblStatus.Text = "RC Venue Entry: " +
            (enabled ? "<span class='on'>ENABLED</span>" : "<span class='off'>NOT enabled</span>") +
            " for " + period + "." + gate;
    }

    // OK button of the Caution pop-up: this is the original Enable action
    protected void btnOk_Click(object sender, EventArgs e)
    {
        // Server-side guard: HQ may have disabled the options after the page was loaded
        if (!IsControlOpen())
        {
            btnEnable.Enabled = false;
            Say("Enable is not allowed. HQ has not enabled this option on the HQ Date Sheet Control page.", System.Drawing.Color.Red);
            LoadSaved();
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
                cmd.Parameters.AddWithValue("@Level_O", true);                // always 1
                cmd.Parameters.AddWithValue("@Level_A", true);
                cmd.Parameters.AddWithValue("@Level_B", true);
                cmd.Parameters.AddWithValue("@Level_C", true);
                cmd.Parameters.AddWithValue("@Level_T", true);
                cmd.Parameters.AddWithValue("@User_No", loginUserNo);         // Created_By
                conn.Open();
                cmd.ExecuteNonQuery();
            }
            Say("Enabled successfully.", System.Drawing.Color.Green);
        }
        catch (SqlException ex)
        {
            Say(ex.Message, System.Drawing.Color.Red);
        }

        LoadSaved();
    }

    private void Say(string text, System.Drawing.Color color)
    {
        lblMsg.Text = Server.HtmlEncode(text);
        lblMsg.ForeColor = color;
        lblMsg.Visible = true;
    }
}
