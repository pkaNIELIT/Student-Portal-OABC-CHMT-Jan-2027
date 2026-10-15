using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

/// <summary>
/// HQ: enable the date sheet / RC venue entry for the fixed cycle (January 2027) for the selected levels.
/// Saves to HQ_Approval with usp_HQ_Set_Approval; reads it back with usp_HQ_Get_Approval.
/// </summary>
public partial class HQ_DatesheetUpload : BasePage
{
    // Fixed exam cycle
    private const int ExamMonth = 1;
    private const int ExamYear = 2027;
    private const int MaxLastCycles = 4;      // Last Cycle = number of previous cycles, 1 to 4

    Int32 loginUserNo = 0;
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsSessionAlive() == false)
            Response.Redirect("../Index.aspx");

        loginUserNo = Convert.ToInt32(Session["UserID"]);

        if (IsPostBack) return;

        txtExamMonth.Text = new DateTime(ExamYear, ExamMonth, 1).ToString("MMMM");
        txtExamYear.Text = ExamYear.ToString();

        ddlLastCycle.Items.Add(new ListItem("-- Select --", "0"));
        for (int i = 1; i <= MaxLastCycles; i++)
            ddlLastCycle.Items.Add(new ListItem(i == 1 ? "Last 1 Cycle" : "Last " + i + " Cycles", i.ToString()));
        ddlLastCycle.SelectedValue = MaxLastCycles.ToString();      // default = 4

        LoadSaved();
    }

    // Read HQ_Approval, pre-fill the form and show the status line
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

        if (dt.Rows.Count == 0)
        {
            lblStatus.Text = "RC venue entry: <span class='off'>NOT enabled</span> for " + period + ".";
            return;
        }

        DataRow r = dt.Rows[0];
        bool enabled = Convert.ToBoolean(r["Enable_Disable"]);
        lblStatus.Text = "RC venue entry: " +
            (enabled ? "<span class='on'>ENABLED</span>" : "<span class='off'>NOT enabled</span>") +
            " for " + period + ".";

        ListItem li = ddlLastCycle.Items.FindByValue(Convert.ToString(r["Last_Cycle"]));
        if (li != null) ddlLastCycle.SelectedValue = li.Value;

        chkLevelO.Checked = Convert.ToBoolean(r["Level_O"]);
        chkLevelA.Checked = Convert.ToBoolean(r["Level_A"]);
        chkLevelB.Checked = Convert.ToBoolean(r["Level_B"]);
        chkLevelC.Checked = Convert.ToBoolean(r["Level_C"]);
        chkLevelT.Checked = Convert.ToBoolean(r["Level_T"]);
    }

    // Enable: send the data to HQ_Approval
    protected void btnEnable_Click(object sender, EventArgs e)
    {
        int lastCycle;
        if (!int.TryParse(ddlLastCycle.SelectedValue, out lastCycle) || lastCycle < 1 || lastCycle > MaxLastCycles)
        {
            Say("Please select the Last Cycle.", System.Drawing.Color.Red);
            LoadSaved();
            return;
        }
        if (!(chkLevelO.Checked || chkLevelA.Checked || chkLevelB.Checked || chkLevelC.Checked || chkLevelT.Checked))
        {
            Say("Please select at least one level.", System.Drawing.Color.Red);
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
                cmd.Parameters.AddWithValue("@Last_Cycle", lastCycle);
                cmd.Parameters.AddWithValue("@Enable_Disable", true);
                cmd.Parameters.AddWithValue("@Level_O", chkLevelO.Checked);
                cmd.Parameters.AddWithValue("@Level_A", chkLevelA.Checked);
                cmd.Parameters.AddWithValue("@Level_B", chkLevelB.Checked);
                cmd.Parameters.AddWithValue("@Level_C", chkLevelC.Checked);
                cmd.Parameters.AddWithValue("@Level_T", chkLevelT.Checked);
                cmd.Parameters.AddWithValue("@User_No", loginUserNo);      // Created_By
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
