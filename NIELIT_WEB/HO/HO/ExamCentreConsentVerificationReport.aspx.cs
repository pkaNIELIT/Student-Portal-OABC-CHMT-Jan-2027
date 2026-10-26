using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// iTextSharp (add reference to itextsharp.dll)
using iTextSharp.text;
using iTextSharp.text.pdf;

public partial class ExamCentreConsentVerificationReport : System.Web.UI.Page
{
    private const int PageSizeRows = 20;
    private const int PagerButtons = 10;
    private const string LogTable = "Exam_Venue_OTP_Log";
    private string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
            BindExamYear();
    }

    private void BindExamYear()
    {
        ddlExamYear.Items.Clear();
        ddlExamYear.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select --", "0"));
        int y = DateTime.Now.Year;
        for (int i = y + 1; i >= y - 15; i--)
            ddlExamYear.Items.Add(new System.Web.UI.WebControls.ListItem(i.ToString(), i.ToString()));
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        int month, year;
        if (!TryGetFilter(out month, out year))
        {
            lblMsg.Text = "Please select Exam Month and Exam Year.";
            lblMsg.ForeColor = System.Drawing.Color.Red;
            lblMsg.Visible = true;
            gvReport.DataSource = null;
            gvReport.DataBind();
            pnlPager.Visible = false;
            return;
        }

        ViewState["RptMonth"] = month;
        ViewState["RptYear"] = year;
        ViewState["PageIdx"] = 0;
        BindReport(month, year);
    }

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

    // First / Prev / Next / Last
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
        GoToPage(p);
    }

    // Numbered page links
    protected void rptPages_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "page")
            GoToPage(Convert.ToInt32(e.CommandArgument));
    }

    private void GoToPage(int page)
    {
        int month, year;
        if (!TryGetFilterFromViewState(out month, out year)) return;
        CurrentPage = page;
        BindReport(month, year);
    }

    // Make the header robust against master-page CSS (inline style + <th> in <thead>)
    protected void gvReport_RowCreated(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.Header)
        {
            e.Row.TableSection = TableRowSection.TableHeader;
            foreach (TableCell c in e.Row.Cells)
            {
                c.Attributes["style"] =
                    "background:#003366 none;color:#fff;padding:8px 6px;height:auto;" +
                    "line-height:1.3;font-weight:bold;text-align:center;" +
                    "vertical-align:middle;white-space:nowrap;border:1px solid #1f4f82;";
            }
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
        lblPageInfo.Text = "Page " + (cur + 1) + " of " + pages +
                           " (" + from + "-" + to + " of " + totalRows + ")";
        pnlPager.Visible = true;
    }

    protected void btnPdf_Click(object sender, EventArgs e)
    {
        int month, year;
        if (!TryGetFilterFromViewState(out month, out year))
        {
            if (!TryGetFilter(out month, out year))
            {
                lblMsg.Text = "Please select Exam Month / Year and click Show Report first.";
                lblMsg.ForeColor = System.Drawing.Color.Red;
                lblMsg.Visible = true;
                return;
            }
        }

        DataTable dt = GetReportData(month, year);
        if (dt.Rows.Count == 0)
        {
            lblMsg.Text = "No records to export.";
            lblMsg.ForeColor = System.Drawing.Color.DarkOrange;
            lblMsg.Visible = true;
            return;
        }

        ExportPdf(dt, month, year);
    }

    private bool TryGetFilter(out int month, out int year)
    {
        month = 0; year = 0;
        int.TryParse(ddlExamMonth.SelectedValue, out month);
        int.TryParse(ddlExamYear.SelectedValue, out year);
        return month >= 1 && month <= 12 && year >= 1900;
    }

    private bool TryGetFilterFromViewState(out int month, out int year)
    {
        month = 0; year = 0;
        if (ViewState["RptMonth"] != null) int.TryParse(ViewState["RptMonth"].ToString(), out month);
        if (ViewState["RptYear"] != null) int.TryParse(ViewState["RptYear"].ToString(), out year);
        return month >= 1 && month <= 12 && year >= 1900;
    }

    private void BindReport(int examMonth, int examYear)
    {
        DataTable dt = GetReportData(examMonth, examYear);
        int total = dt.Rows.Count;

        int pages = (int)Math.Ceiling(total / (double)PageSizeRows);
        if (CurrentPage > pages - 1) CurrentPage = Math.Max(0, pages - 1);
        if (CurrentPage < 0) CurrentPage = 0;

        // take only the rows of the current page (SNo stays continuous)
        DataTable pageDt = dt.Clone();
        int startRow = CurrentPage * PageSizeRows;
        int endRow = Math.Min(total, startRow + PageSizeRows);
        for (int i = startRow; i < endRow; i++)
            pageDt.ImportRow(dt.Rows[i]);

        // paging is done manually above; make sure the grid never pages again
        // (GridView default PageSize is 10, which would cut the 20 rows to 10)
        gvReport.AllowPaging = false;
        gvReport.DataSource = pageDt;
        gvReport.DataBind();
        BuildPager(total);

        if (total == 0)
        {
            lblMsg.Text = "No records for selected month / year.";
            lblMsg.ForeColor = System.Drawing.Color.DarkOrange;
            lblMsg.Visible = true;
        }
        else
        {
            lblMsg.Text = total + " record(s).";
            lblMsg.ForeColor = System.Drawing.Color.Green;
            lblMsg.Visible = true;
        }
    }

    /// <summary>
    /// SNo = 1,2,3... (not Log_ID)
    /// </summary>
    private DataTable GetReportData(int examMonth, int examYear)
    {
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            string sql =
                @"SELECT
                      ROW_NUMBER() OVER (ORDER BY L.OTP_Generated_On DESC, L.Log_ID DESC) AS SNo,
                      ISNULL(V.Venue_Code, '') AS Venue_Code,
                      L.OTP_ES,
                      L.OTP_RC,
                      L.OTP_Generated_On,
                      L.Email_Verified_By,
                      CASE WHEN L.Channel = 'SMS' THEN L.Last_Verified_By ELSE NULL END AS SMS_Verified_By,
                      L.ES_Name,
                      L.ES_Email,
                      L.ES_Mobile,
                      L.RC_Name,
                      L.RC_Email,
                      L.RC_Mobile
                  FROM " + LogTable + @" L
                  LEFT JOIN Exam_Venues V ON V.venue_id = L.Venue_ID
                  WHERE L.Exam_Month = @m
                    AND L.Exam_Year  = @y
                  ORDER BY L.OTP_Generated_On DESC, L.Log_ID DESC";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@m", examMonth);
                cmd.Parameters.AddWithValue("@y", examYear);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }
        return dt;
    }

    private void ExportPdf(DataTable dt, int examMonth, int examYear)
    {
        string monthName = System.Globalization.CultureInfo.CurrentCulture
            .DateTimeFormat.GetMonthName(examMonth);

        Document doc = new Document(PageSize.A4.Rotate(), 20f, 20f, 20f, 20f);
        using (MemoryStream ms = new MemoryStream())
        {
            PdfWriter.GetInstance(doc, ms);
            doc.Open();

            // Title
            Font titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
            Font headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8);
            Font cellFont = FontFactory.GetFont(FontFactory.HELVETICA, 7);
            Font subFont = FontFactory.GetFont(FontFactory.HELVETICA, 10);

            Paragraph title = new Paragraph("Consent OTP & Verification Report", titleFont);
            title.Alignment = Element.ALIGN_CENTER;
            doc.Add(title);

            Paragraph sub = new Paragraph(
                "Exam Sitting: " + monthName + " " + examYear
                + "    |    Generated: " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm")
                + "    |    Total: " + dt.Rows.Count,
                subFont);
            sub.Alignment = Element.ALIGN_CENTER;
            sub.SpacingAfter = 12f;
            doc.Add(sub);

            // Table
            string[] headers = {
                "S.No", "Venue Code", "OTP (ES)", "OTP (RC)", "OTP Generated On",
                "Email Verified By", "SMS Verified By",
                "ES Name", "ES Email", "ES Mobile",
                "RC Name", "RC Email", "RC Mobile"
            };

            PdfPTable table = new PdfPTable(headers.Length);
            table.WidthPercentage = 100;
            table.SetWidths(new float[] {
                4f, 8f, 7f, 7f, 11f,
                8f, 8f,
                10f, 12f, 8f,
                8f, 12f, 8f
            });

            foreach (string h in headers)
            {
                PdfPCell cell = new PdfPCell(new Phrase(h, headFont));
                cell.BackgroundColor = new BaseColor(0, 51, 102);
                cell.HorizontalAlignment = Element.ALIGN_CENTER;
                cell.Padding = 4f;
                cell.Phrase = new Phrase(h, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.WHITE));
                table.AddCell(cell);
            }

            foreach (DataRow row in dt.Rows)
            {
                table.AddCell(Cell(Convert.ToString(row["SNo"]), cellFont, true));
                table.AddCell(Cell(Convert.ToString(row["Venue_Code"]), cellFont, true));
                table.AddCell(Cell(Convert.ToString(row["OTP_ES"]), cellFont, true));
                table.AddCell(Cell(Convert.ToString(row["OTP_RC"]), cellFont, true));

                string genOn = "";
                if (row["OTP_Generated_On"] != DBNull.Value)
                    genOn = Convert.ToDateTime(row["OTP_Generated_On"]).ToString("dd-MMM-yyyy HH:mm");
                table.AddCell(Cell(genOn, cellFont, true));

                table.AddCell(Cell(Convert.ToString(row["Email_Verified_By"]), cellFont, true));
                table.AddCell(Cell(Convert.ToString(row["SMS_Verified_By"]), cellFont, true));
                table.AddCell(Cell(Convert.ToString(row["ES_Name"]), cellFont, false));
                table.AddCell(Cell(Convert.ToString(row["ES_Email"]), cellFont, false));
                table.AddCell(Cell(Convert.ToString(row["ES_Mobile"]), cellFont, true));
                table.AddCell(Cell(Convert.ToString(row["RC_Name"]), cellFont, false));
                table.AddCell(Cell(Convert.ToString(row["RC_Email"]), cellFont, false));
                table.AddCell(Cell(Convert.ToString(row["RC_Mobile"]), cellFont, true));
            }

            doc.Add(table);
            doc.Close();

            string fileName = "Consent_OTP_Report_" + examMonth + "_" + examYear + ".pdf";
            Response.Clear();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.BinaryWrite(ms.ToArray());
            Response.End();
        }
    }

    private static PdfPCell Cell(string text, Font font, bool center)
    {
        PdfPCell c = new PdfPCell(new Phrase(text ?? "", font));
        c.Padding = 3f;
        c.HorizontalAlignment = center ? Element.ALIGN_CENTER : Element.ALIGN_LEFT;
        return c;
    }
}