using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.IO;
using System.Web.UI.WebControls;

/// <summary>
/// HQ: upload the tentative date sheet (Excel) for one exam month + year into RC_Tentative_Exam_Time_Table,
/// then press Enable so RCs can add venues for that exam month + year.
/// Excel reading uses the ACE OLEDB driver (Microsoft Access Database Engine) on the web server.
/// </summary>
public partial class HQ_DatesheetUpload : BasePage
{
    private const int PageSizeRows = 25;
    private const int PagerButtons = 10;
    Int32 loginUserNo = 0;
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    //private int HqUserNo
    //{
    //    get
    //    {
    //        // UAT: use Session; the fallback is TEST ONLY - remove for UAT
    //        if (IsSessionAlive() == false)
    //            Response.Redirect("../Index.aspx");
    //        // loginUserNo = Convert.ToInt32(Session["UserID"]);
    //        loginUserNo = 43746;
    //        //return 43746;
    //    }
    //}

    protected void Page_Load(object sender, EventArgs e)
    {

        //if (IsSessionAlive() == false)
        //    Response.Redirect("../Index.aspx");

        // loginUserNo = Convert.ToInt32(Session["UserID"]);
        loginUserNo = 43746;
        if (IsPostBack) return;
        ddlExamYear.Items.Add(new ListItem("-- Select --", "0"));
        int y = DateTime.Now.Year;
        for (int i = y + 1; i >= y - 5; i--)
            ddlExamYear.Items.Add(new ListItem(i.ToString(), i.ToString()));
    }

    private bool TryGetFilter(out int month, out int year)
    {
        month = 0; year = 0;
        int.TryParse(ddlExamMonth.SelectedValue, out month);
        int.TryParse(ddlExamYear.SelectedValue, out year);
        if (month >= 1 && month <= 12 && year >= 1900) return true;
        Say("Please select Exam Month and Exam Year.", System.Drawing.Color.Red);
        return false;
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        CurrentPage = 0;
        BindCycle();
    }

    // ---------- paging ----------
    private int CurrentPage
    {
        get { return ViewState["PageIdx"] == null ? 0 : (int)ViewState["PageIdx"]; }
        set { ViewState["PageIdx"] = value; }
    }

    private int TotalPages
    {
        get { return ViewState["TotalPages"] == null ? 0 : (int)ViewState["TotalPages"]; }
        set { ViewState["TotalPages"] = value; }
    }

    protected void Pager_Click(object sender, EventArgs e)
    {
        string arg = ((LinkButton)sender).CommandArgument;
        int p = CurrentPage;
        switch (arg)
        {
            case "first": p = 0; break;
            case "prev": p = p - 1; break;
            case "next": p = p + 1; break;
            case "last": p = TotalPages - 1; break;
        }
        CurrentPage = p;
        BindCycle();
    }

    protected void rptPages_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "page")
        {
            CurrentPage = Convert.ToInt32(e.CommandArgument);
            BindCycle();
        }
    }

    private void BuildPager(int totalRows)
    {
        int pages = (int)Math.Ceiling(totalRows / (double)PageSizeRows);
        TotalPages = pages;
        if (pages <= 1) { pnlPager.Visible = false; return; }

        int cur = CurrentPage;
        int start = Math.Max(0, cur - PagerButtons / 2);
        int end = Math.Min(pages - 1, start + PagerButtons - 1);
        start = Math.Max(0, end - PagerButtons + 1);

        DataTable pg = new DataTable();
        pg.Columns.Add("Index", typeof(int));
        pg.Columns.Add("Text", typeof(string));
        pg.Columns.Add("IsCurrent", typeof(bool));
        for (int i = start; i <= end; i++)
            pg.Rows.Add(i, (i + 1).ToString(), i == cur);
        rptPages.DataSource = pg;
        rptPages.DataBind();

        lnkFirst.Enabled = lnkPrev.Enabled = cur > 0;
        lnkNext.Enabled = lnkLast.Enabled = cur < pages - 1;

        int from = cur * PageSizeRows + 1;
        int to = Math.Min(totalRows, (cur + 1) * PageSizeRows);
        lblPageInfo.Text = "Page " + (cur + 1) + " of " + pages + " (" + from + "-" + to + " of " + totalRows + ")";
        pnlPager.Visible = true;
    }

    // ---------- show rows + status + Enable/Disable button ----------
    private void BindCycle()
    {
        int month, year;
        if (!TryGetFilter(out month, out year)) { pnlStatus.Visible = false; pnlPager.Visible = false; gvRows.DataSource = null; gvRows.DataBind(); return; }

        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT ROW_NUMBER() OVER (ORDER BY t.Course_ID, t.Exam_From_Date, t.Module_ID) AS SNo,
                     t.Course_ID, t.Module_ID, t.Exam_Sessiion_ID, t.Exam_From_Date, t.Exam_To_Date,
                     CASE WHEN t.Is_Enabled = 1 THEN 'Yes' ELSE 'No' END AS Is_Enabled
              FROM RC_Tentative_Exam_Time_Table t
              INNER JOIN exam e ON e.id = t.Exam_ID
              WHERE e.exam_month = @m AND e.exam_year = @y
              ORDER BY t.Course_ID, t.Exam_From_Date, t.Module_ID", conn))
        {
            cmd.Parameters.AddWithValue("@m", month);
            cmd.Parameters.AddWithValue("@y", year);
            new SqlDataAdapter(cmd).Fill(dt);
        }

        // show only the current page (SNo stays continuous across pages)
        int total = dt.Rows.Count;
        int pages = (int)Math.Ceiling(total / (double)PageSizeRows);
        if (CurrentPage > pages - 1) CurrentPage = Math.Max(0, pages - 1);
        if (CurrentPage < 0) CurrentPage = 0;

        DataTable pageDt = dt.Clone();
        int startRow = CurrentPage * PageSizeRows;
        int endRow = Math.Min(total, startRow + PageSizeRows);
        for (int i = startRow; i < endRow; i++)
            pageDt.ImportRow(dt.Rows[i]);

        gvRows.DataSource = pageDt;
        gvRows.DataBind();
        BuildPager(total);

        pnlStatus.Visible = true;
        if (dt.Rows.Count == 0)
        {
            lblStatus.Text = "No date sheet uploaded for this exam month / year.";
            btnToggle.Text = "Enable for RCs";
            btnToggle.Enabled = false;                  // Enable only when a date sheet exists
            return;
        }

        bool enabled = IsCycleEnabled(month, year);
        lblStatus.Text = dt.Rows.Count + " date sheet row(s) uploaded. RC venue entry: " +
                         (enabled ? "<span class='on'>ENABLED</span>" : "<span class='off'>NOT enabled</span>");
        btnToggle.Enabled = true;
        btnToggle.Text = enabled ? "Disable for RCs" : "Enable for RCs";
        btnToggle.OnClientClick = enabled
            ? "return confirm('Stop RCs from adding venues for this exam month / year?');"
            : "return confirm('Allow all RCs to add venues for this exam month / year?');";
        btnUpload.Enabled = !enabled;                   // re-upload only after Disable
    }

    private bool IsCycleEnabled(int month, int year)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("SELECT dbo.fn_RC_Venue_Entry_Open(@m, @y)", conn))
        {
            cmd.Parameters.AddWithValue("@m", month);
            cmd.Parameters.AddWithValue("@y", year);
            conn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }
    }

    // ---------- Enable / Disable ----------
    protected void btnToggle_Click(object sender, EventArgs e)
    {
        int month, year;
        if (!TryGetFilter(out month, out year)) return;

        bool enable = !IsCycleEnabled(month, year);
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("usp_HQ_Set_Datesheet_Enabled", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Exam_Month", month);
                cmd.Parameters.AddWithValue("@Exam_Year", year);
                cmd.Parameters.AddWithValue("@Is_Enabled", enable);
                cmd.Parameters.AddWithValue("@User_No", loginUserNo);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
            Say(enable ? "RCs can now add venues for this exam month / year."
                       : "RC venue entry disabled for this exam month / year.", System.Drawing.Color.Green);
        }
        catch (SqlException ex) { Say(ex.Message, System.Drawing.Color.Red); }
        BindCycle();
    }

    // ---------- Upload ----------
    protected void btnUpload_Click(object sender, EventArgs e)
    {
        int month, year;
        if (!TryGetFilter(out month, out year)) return;

        if (!fuExcel.HasFile || !fuExcel.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            Say("Please choose an Excel (.xlsx) file.", System.Drawing.Color.Red);
            return;
        }
        if (IsCycleEnabled(month, year))
        {
            Say("This exam month / year is already enabled for RCs. Disable it before uploading a new date sheet.",
                System.Drawing.Color.Red);
            BindCycle();
            return;
        }

        string tmp = Path.Combine(Server.MapPath("~/App_Data"), Guid.NewGuid().ToString("N") + ".xlsx");
        try
        {
            fuExcel.SaveAs(tmp);
            DataTable xl = ReadExcel(tmp);

            List<string> errors;
            List<object[]> rows = ValidateRows(xl, month, year, out errors);
            if (errors.Count > 0)
            {
                Say("Nothing was uploaded. " + string.Join(" | ", errors.GetRange(0, Math.Min(errors.Count, 8))) +
                    (errors.Count > 8 ? " | ... (" + errors.Count + " problems)" : ""), System.Drawing.Color.Red);
                return;
            }

            SaveRows(rows, month, year);
            CurrentPage = 0;
            Say(rows.Count + " date sheet row(s) uploaded. Review them below, then press Enable for RCs.",
                System.Drawing.Color.Green);
        }
        catch (Exception ex)
        {
            Say("Upload failed: " + ex.Message, System.Drawing.Color.Red);
        }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        }
        BindCycle();
    }

    private static DataTable ReadExcel(string path)
    {
        string cs = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + path +
                    ";Extended Properties=\"Excel 12.0 Xml;HDR=YES;IMEX=1\"";
        DataTable dt = new DataTable();
        using (OleDbConnection conn = new OleDbConnection(cs))
        {
            conn.Open();
            DataTable sheets = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
            string sheet = null;
            foreach (DataRow r in sheets.Rows)
            {
                string n = r["TABLE_NAME"].ToString();
                if (n.EndsWith("$") || n.EndsWith("$'")) { sheet = n; break; }   // first real sheet
            }
            if (sheet == null) throw new Exception("No worksheet found in the Excel file.");
            using (OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM [" + sheet + "]", conn))
                da.Fill(dt);
        }
        return dt;
    }

    private static bool TryInt(object o, out int v)
    {
        v = 0;
        string s = Convert.ToString(o);
        if (string.IsNullOrWhiteSpace(s)) return false;
        double d;
        if (!double.TryParse(s.Trim(), out d) || d != Math.Floor(d)) return false;
        v = (int)d;
        return true;
    }

    private static bool TryDate(object o, out DateTime dt)
    {
        dt = DateTime.MinValue;
        if (o is DateTime) { dt = (DateTime)o; return true; }
        string s = Convert.ToString(o);
        if (string.IsNullOrWhiteSpace(s)) return false;
        if (DateTime.TryParse(s.Trim(), new System.Globalization.CultureInfo("en-GB"),
                              System.Globalization.DateTimeStyles.None, out dt)) return true;
        double serial;                                   // Excel date stored as a number
        if (double.TryParse(s.Trim(), out serial) && serial > 20000 && serial < 80000)
        { dt = DateTime.FromOADate(serial); return true; }
        return false;
    }

    // object[]: category, course, examId, module, session, from, to(or DBNull)
    private List<object[]> ValidateRows(DataTable xl, int month, int year, out List<string> errors)
    {
        errors = new List<string>();
        List<object[]> rows = new List<object[]>();

        string[] need = { "Course_Category_ID", "Course_ID", "Module_ID", "Exam_Sessiion_ID", "Exam_From_Date", "Exam_To_Date" };
        foreach (string c in need)
            if (!xl.Columns.Contains(c)) errors.Add("Column missing: " + c);
        if (errors.Count > 0) return rows;

        // Exam_ID for each Course_ID of this month / year
        Dictionary<int, int> examByCourse = new Dictionary<int, int>();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT id, course_id FROM exam WHERE exam_month = @m AND exam_year = @y", conn))
        {
            cmd.Parameters.AddWithValue("@m", month);
            cmd.Parameters.AddWithValue("@y", year);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) examByCourse[Convert.ToInt32(r["course_id"])] = Convert.ToInt32(r["id"]);
        }

        int line = 1;
        foreach (DataRow r in xl.Rows)
        {
            line++;
            if (r.ItemArray.Length == 0 || string.IsNullOrWhiteSpace(Convert.ToString(r["Course_ID"])) &&
                string.IsNullOrWhiteSpace(Convert.ToString(r["Module_ID"]))) continue;   // blank row

            int cat, course, module, session, examId;
            DateTime from, to;
            if (!TryInt(r["Course_Category_ID"], out cat)) { errors.Add("Row " + line + ": bad Course_Category_ID"); continue; }
            if (!TryInt(r["Course_ID"], out course)) { errors.Add("Row " + line + ": bad Course_ID"); continue; }
            if (!TryInt(r["Module_ID"], out module)) { errors.Add("Row " + line + ": bad Module_ID"); continue; }
            if (!TryInt(r["Exam_Sessiion_ID"], out session)) { errors.Add("Row " + line + ": bad Exam_Sessiion_ID"); continue; }
            if (!TryDate(r["Exam_From_Date"], out from)) { errors.Add("Row " + line + ": bad Exam_From_Date"); continue; }
            if (!examByCourse.TryGetValue(course, out examId))
            { errors.Add("Row " + line + ": no exam for Course_ID " + course + " in this month / year"); continue; }

            object toVal = DBNull.Value;
            if (TryDate(r["Exam_To_Date"], out to)) toVal = to;
            if (from.Month != month || from.Year != year)
            { errors.Add("Row " + line + ": Exam_From_Date is not in the selected month / year"); continue; }

            rows.Add(new object[] { cat, course, examId, module, session, from, toVal });
        }
        if (rows.Count == 0 && errors.Count == 0) errors.Add("The Excel file has no data rows.");
        return rows;
    }

    // Replace the (not enabled) date sheet of this month / year with the uploaded rows, all in one transaction
    private void SaveRows(List<object[]> rows, int month, int year)
    {
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                using (SqlCommand del = new SqlCommand(
                    @"DELETE t FROM RC_Tentative_Exam_Time_Table t
                      INNER JOIN exam e ON e.id = t.Exam_ID
                      WHERE e.exam_month = @m AND e.exam_year = @y", conn, tx))
                {
                    del.Parameters.AddWithValue("@m", month);
                    del.Parameters.AddWithValue("@y", year);
                    del.ExecuteNonQuery();
                }

                foreach (object[] r in rows)
                {
                    using (SqlCommand ins = new SqlCommand(
                        @"INSERT INTO RC_Tentative_Exam_Time_Table
                            (Course_Category_ID, Course_ID, Exam_ID, Module_ID, Exam_Sessiion_ID,
                             Exam_From_Date, Exam_To_Date, Is_Enabled, Uploaded_By, Uploaded_On)
                          VALUES (@cat, @course, @exam, @module, @session, @from, @to, 0, @user, GETDATE())", conn, tx))
                    {
                        ins.Parameters.AddWithValue("@cat", r[0]);
                        ins.Parameters.AddWithValue("@course", r[1]);
                        ins.Parameters.AddWithValue("@exam", r[2]);
                        ins.Parameters.AddWithValue("@module", r[3]);
                        ins.Parameters.AddWithValue("@session", r[4]);
                        ins.Parameters.AddWithValue("@from", r[5]);
                        ins.Parameters.AddWithValue("@to", r[6]);
                        ins.Parameters.AddWithValue("@user", loginUserNo);
                        ins.ExecuteNonQuery();
                    }
                }
                tx.Commit();
            }
        }
    }

    private void Say(string text, System.Drawing.Color color)
    {
        lblMsg.Text = Server.HtmlEncode(text);
        lblMsg.ForeColor = color;
        lblMsg.Visible = true;
    }
}
