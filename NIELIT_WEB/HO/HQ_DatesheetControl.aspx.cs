using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

/// <summary>
/// HQ: enable / disable the Exam Last Cycle, Exam Subjects and Enable button
/// of the HQ_DatesheetUpload page for the fixed cycle (January 2027).
/// Saves to HQ_PageControl with usp_HQ_Set_PageControl; reads with usp_HQ_Get_PageControl.
/// </summary>
public partial class HQ_DatesheetControl : BasePage
{
    // Fixed exam cycle (same as HQ_DatesheetUpload)
    private const int ExamMonth = 1;
    private const int ExamYear = 2027;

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

    // Read HQ_PageControl, set the radio buttons and show the status line
    private void LoadSaved()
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

        DataRow r = dt.Rows[0];
        bool cycle  = Convert.ToBoolean(r["Last_Cycle_Enabled"]);
        bool subj   = Convert.ToBoolean(r["Exam_Subjects_Enabled"]);
        bool button = Convert.ToBoolean(r["Enable_Button_Enabled"]);

        rbCycleEnable.Checked  = cycle;   rbCycleDisable.Checked  = !cycle;
        rbSubjEnable.Checked   = subj;    rbSubjDisable.Checked   = !subj;
        rbButtonEnable.Checked = button;  rbButtonDisable.Checked = !button;

        lblStatus.Text = "Exam Last Cycle: " + State(cycle) +
                         " &nbsp;|&nbsp; Exam Subjects: " + State(subj) +
                         " &nbsp;|&nbsp; Enable Button: " + State(button);
    }

    private static string State(bool on)
    {
        return on ? "<span class='on'>ENABLED</span>" : "<span class='off'>DISABLED</span>";
    }

    protected void btnEnable_Click(object sender, EventArgs e)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_PageControl", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", ExamMonth);
                cmd.Parameters.AddWithValue("@Exam_Year", ExamYear);
                cmd.Parameters.AddWithValue("@Last_Cycle_Enabled", rbCycleEnable.Checked);
                cmd.Parameters.AddWithValue("@Exam_Subjects_Enabled", rbSubjEnable.Checked);
                cmd.Parameters.AddWithValue("@Enable_Button_Enabled", rbButtonEnable.Checked);
                cmd.Parameters.AddWithValue("@User_No", loginUserNo);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
            Say("Saved successfully.", System.Drawing.Color.Green);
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
