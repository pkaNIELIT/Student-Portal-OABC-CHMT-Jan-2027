using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;

/// <summary>
/// HQ: Exam month / year are pre-filled from the latest row in table Exam.
/// On "Enable" a row is saved in HQ_Approval (Last_Cycle = 4, Enable_Disable = 1, all levels = 1).
/// </summary>
public partial class HQ_DatesheetUpload : BasePage
{
    Int32 loginUserNo = 0;
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsSessionAlive() == false)
            Response.Redirect("../Index.aspx");

        loginUserNo = Convert.ToInt32(Session["UserID"]);

        if (IsPostBack) return;

        BindMonthYear();
    }

    // ---------- Month / Year drop-downs, pre-selected with the latest Exam month / year ----------
    private void BindMonthYear()
    {
        int latestMonth = DateTime.Now.Month;
        int latestYear = DateTime.Now.Year;

        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("usp_HQ_Get_Latest_Exam", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            new SqlDataAdapter(cmd).Fill(dt);
        }
        if (dt.Rows.Count > 0 && dt.Rows[0]["Exam_Month"] != DBNull.Value && dt.Rows[0]["Exam_Year"] != DBNull.Value)
        {
            latestMonth = Convert.ToInt32(dt.Rows[0]["Exam_Month"]);
            latestYear = Convert.ToInt32(dt.Rows[0]["Exam_Year"]);
        }

        ddlExamMonth.Items.Clear();
        for (int m = 1; m <= 12; m++)
            ddlExamMonth.Items.Add(new ListItem(CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m), m.ToString()));

        ddlExamYear.Items.Clear();
        for (int y = latestYear - 1; y <= latestYear + 1; y++)
            ddlExamYear.Items.Add(new ListItem(y.ToString(), y.ToString()));

        ddlExamMonth.SelectedValue = latestMonth.ToString();
        ddlExamYear.SelectedValue = latestYear.ToString();
    }

    // ---------- Enable button : save into HQ_Approval ----------
    protected void btnEnable_Click(object sender, EventArgs e)
    {
        int month = Convert.ToInt32(ddlExamMonth.SelectedValue);
        int year = Convert.ToInt32(ddlExamYear.SelectedValue);

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_Datesheet_Enabled", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", month);
                cmd.Parameters.AddWithValue("@Exam_Year", year);
                cmd.Parameters.AddWithValue("@User_No", loginUserNo);
                conn.Open();
                cmd.ExecuteNonQuery();
            }

            Say("Data entered: Exam Month = " + ddlExamMonth.SelectedItem.Text +
                ", Exam Year = " + year +
                ", Exam Cycle = 4, Levels enabled = O, A, B, C, T.",
                System.Drawing.Color.Green);
        }
        catch (SqlException ex)
        {
            Say(ex.Message, System.Drawing.Color.Red);
        }
    }

    private void Say(string text, System.Drawing.Color color)
    {
        lblMsg.Text = Server.HtmlEncode(text);
        lblMsg.ForeColor = color;
        lblMsg.Visible = true;
    }
}
