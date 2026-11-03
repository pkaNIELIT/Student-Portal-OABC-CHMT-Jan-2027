using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Collections.Generic;
using System.Web.UI.WebControls;
using iTextSharp.text;
using iTextSharp.text.pdf;

public partial class ExamSuperintendentAcceptance_Pdf : System.Web.UI.Page
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    // Section 15: true = both undertaking boxes are printed TICKED when the saved form has undertaking_accepted = 1
    // (the form cannot be submitted without accepting both points). false = boxes are printed empty and the line
    // "PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY." is added, to be ticked by hand after printing.
    private static readonly bool PrintUndertakingTicked = true;

    // ---- PDF spacing (the whole form has to fit in 2 A4 pages) ----
    // CellPad      : space inside every table cell (was 4)
    // CellLeading  : line height as a multiple of the font size (iText default for a cell is 1.5; 1.15 = tight but readable)
    // HeaderPad    : space inside the blue section headers (was 5)
    // HeaderGap    : space above each blue section header (was 5)
    private const float CellPad = 2f;
    private const float CellLeading = 1.15f;
    private const float HeaderPad = 2.5f;
    private const float HeaderGap = 3f;
    // Point 11 (NOTE): line height of the note text (was 1.4 = "a little more space between lines")
    private const float NoteLeading = 1.6f;
    // Point 15: space between the two undertaking points (was 4)
    private const float UndertakingGap = 1.5f;

    protected void Page_Load(object sender, EventArgs e)
    {
        string idParam = Request.QueryString["id"];
        int acceptanceId;

        if (string.IsNullOrEmpty(idParam) || !int.TryParse(idParam, out acceptanceId) || acceptanceId <= 0)
        {
            if (!IsPostBack)
                BindGrid();
            return;
        }

        DataTable dt = GetRecord(acceptanceId);
        if (dt == null || dt.Rows.Count == 0)
        {
            Response.Write("Record not found.");
            Response.End();
            return;
        }

        GeneratePdf(dt.Rows[0]);
    }

    private void BindGrid()
    {
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_GetAllExamSuperintendentAcceptances", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                da.Fill(dt);
        }
        gvList.DataSource = dt;
        gvList.DataBind();
    }

    protected void gvList_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string acceptanceId = e.CommandArgument.ToString();
        if (e.CommandName == "ViewPdf")
            Response.Redirect("~/HO/ExamSuperintendentAcceptance_Pdf.aspx?id=" + acceptanceId + "&mode=view", false);
        else if (e.CommandName == "DownloadPdf")
            Response.Redirect("~/HO/ExamSuperintendentAcceptance_Pdf.aspx?id=" + acceptanceId + "&mode=download", false);
    }

    private DataTable GetRecord(int acceptanceId)
    {
        DataTable dt = new DataTable();
        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand("USP_GetExamSuperintendentAcceptanceById", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@acceptance_id", acceptanceId);
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                da.Fill(dt);
        }
        return dt;
    }

    // =====================================================================================================
    // The PDF follows the form (ExamSuperintendentAcceptance.aspx) section by section, label by label,
    // so the printed page looks like the screen the user filled in, with the saved data in the boxes.
    // =====================================================================================================
    private void GeneratePdf(DataRow row)
    {
        string mode = Request.QueryString["mode"];
        string dispositionType = (mode == "download") ? "attachment" : "inline";

        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition",
            dispositionType + "; filename=Annexure13_ExamSuperintendentAcceptance_" + row["acceptance_id"] + ".pdf");
        Response.Buffer = true;
        Response.ClearContent();

        Document doc = new Document(PageSize.A4, 30, 30, 28, 25);
        PdfWriter.GetInstance(doc, Response.OutputStream);
        doc.Open();

        Font fontTitle = new Font(Font.FontFamily.HELVETICA, 11, Font.BOLD);
        Font fontSubtitle = new Font(Font.FontFamily.HELVETICA, 9, Font.BOLD);
        Font fontSectionHeader = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD, BaseColor.WHITE);
        Font fontLabel = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD);
        Font fontValue = new Font(Font.FontFamily.HELVETICA, 8, Font.NORMAL);
        Font fontAnnexure = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD);
        Font fontSmall = new Font(Font.FontFamily.HELVETICA, 7, Font.NORMAL);

        BaseColor navy = new BaseColor(0, 51, 102);
        BaseColor lightGray = new BaseColor(242, 242, 242);
        BaseColor noteBg = new BaseColor(255, 253, 231);

        // ===== TITLE =====
        Paragraph pAnnexure = new Paragraph("ANNEXURE 13", fontAnnexure);
        pAnnexure.Alignment = Element.ALIGN_RIGHT;
        doc.Add(pAnnexure);

        Paragraph pTitle = new Paragraph("PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)", fontTitle);
        pTitle.Alignment = Element.ALIGN_CENTER;
        pTitle.SpacingBefore = 2;
        doc.Add(pTitle);

        Paragraph pSubtitle = new Paragraph("NIELIT O/A (IT) LEVEL & CHMT - O LEVEL EXAMINATION", fontSubtitle);
        pSubtitle.Alignment = Element.ALIGN_CENTER;
        pSubtitle.SpacingAfter = 5;
        doc.Add(pSubtitle);

        // ===== CITY NAME & CENTRE CODE (2 separate fields on the form; stored together as "CITY - CODE") =====
        string cityName, centreCode;
        SplitLast(V(row, "city_name_centre_code"), out cityName, out centreCode);
        AddBlueHeader(doc, "CITY NAME & CENTRE CODE", navy, fontSectionHeader);
        AddRow(doc, "CITY NAME", cityName, fontLabel, fontValue, lightGray);
        AddRow(doc, "CENTRE CODE", centreCode, fontLabel, fontValue, lightGray);

        // ===== 1. NIELIT REGIONAL CENTRE =====
        AddBlueHeader(doc, "1. NAME OF NIELIT REGIONAL CENTRE", navy, fontSectionHeader);
        AddRow(doc, "1. NAME OF NIELIT REGIONAL CENTRE", V(row, "nielit_rc_name_comm"), fontLabel, fontValue, lightGray);

        // ===== 2-4. ES DETAILS =====
        AddBlueHeader(doc, "2 TO 4. EXAMINATION SUPERINTENDENT (ES) DETAILS", navy, fontSectionHeader);
        // CHANGED: typed by the user (new column exam_superintendent_name); older saved forms fall back to the stored ES name
        string esNameShown = V(row, "exam_superintendent_name");
        if (esNameShown == "") esNameShown = V(row, "es_name");
        AddRow(doc, "2. NAME OF EXAMINATION SUPERINTENDENT", esNameShown, fontLabel, fontValue, lightGray);
        AddRow(doc, "3. DESIGNATION", V(row, "es_designation"), fontLabel, fontValue, lightGray);
        string esIdName, esIdNo;
        SplitLast(V(row, "es_id_card_name"), out esIdName, out esIdNo);
        AddRow(doc, "4. NAME OF IDENTITY CARD AND MOBILE NUMBER OF ES",
            Lines(Tag("ID CARD NAME", esIdName), Tag("ID CARD NUMBER", esIdNo), Tag("MOBILE", V(row, "es_mobile"))),
            fontLabel, fontValue, lightGray);

        // ===== 5. TELEPHONE =====
        AddBlueHeader(doc, "5. TELEPHONE NUMBERS (WITH STD CODE)", navy, fontSectionHeader);
        AddRow(doc, "OFFICE (TELEPHONE NUMBER)", V(row, "tel_office"), fontLabel, fontValue, lightGray);
        AddRow(doc, "MOBILE", V(row, "tel_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ALTERNATE MOBILE", V(row, "tel_alt_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "WHATSAPP NUMBER", V(row, "tel_whatsapp"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL", V(row, "tel_email"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ALTERNATE EMAIL", V(row, "tel_alt_email"), fontLabel, fontValue, lightGray);

        // ===== 6. COMMUNICATION ADDRESS =====
        AddBlueHeader(doc, "6. FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (PERMANENT DETAILS)", navy, fontSectionHeader);
        AddRow(doc, "EXAM CENTER NAME", V(row, "comm_org_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 1", V(row, "comm_address1"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 2", V(row, "comm_address2"), fontLabel, fontValue, lightGray);
        AddRow(doc, "PERMANENT LAND MARK", V(row, "comm_landmark"), fontLabel, fontValue, lightGray);

        string statusText = V(row, "venue_status");
        if (statusText == "Others" && !string.IsNullOrEmpty(V(row, "venue_status_others_spec")))
            statusText += " (" + V(row, "venue_status_others_spec") + ")";
        AddRow(doc, "STATUS OF VENUE", statusText, fontLabel, fontValue, lightGray);
        AddGeo(doc, V(row, "comm_city"), V(row, "comm_state"), V(row, "comm_district"), V(row, "comm_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "NAME OF EXAMINATION SUPERINTENDENT (ES)", V(row, "comm_es_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "DESIGNATION", V(row, "comm_designation"), fontLabel, fontValue, lightGray);
        AddRow(doc, "PHONE", V(row, "comm_phone"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "comm_email"), fontLabel, fontValue, lightGray);

        // ===== 7. VENUE WHERE THE EXAMINATION WOULD BE HELD =====
        AddBlueHeader(doc, "7. DETAILS OF VENUE WHERE THE EXAMINATION WOULD BE HELD (PERMANENT DETAILS)", navy, fontSectionHeader);
        AddRow(doc, "EXAM CENTER NAME", V(row, "venue_org_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 1", V(row, "venue_address1"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 2", V(row, "venue_address2"), fontLabel, fontValue, lightGray);
        AddRow(doc, "PERMANENT LAND MARK", V(row, "venue_landmark"), fontLabel, fontValue, lightGray);
        AddGeo(doc, V(row, "venue_city"), V(row, "venue_state"), V(row, "venue_district"), V(row, "venue_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "NAME OF EXAMINATION SUPERINTENDENT (ES)", V(row, "venue_es_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "DESIGNATION", V(row, "venue_designation"), fontLabel, fontValue, lightGray);
        AddRow(doc, "PHONE", V(row, "venue_phone"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "venue_email"), fontLabel, fontValue, lightGray);

        // ===== 8. DISTRICT MAGISTRATE =====
        AddBlueHeader(doc, "8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "ADDRESS LINE 1", V(row, "dm_office_address"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 2", V(row, "dm_address2"), fontLabel, fontValue, lightGray);
        AddGeo(doc, V(row, "dm_city"), V(row, "dm_state"), V(row, "dm_district"), V(row, "dm_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "CONTACT NUMBER", V(row, "dm_contact"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "dm_email"), fontLabel, fontValue, lightGray);

        // ===== 9. POLICE STATION =====
        AddBlueHeader(doc, "9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "ADDRESS LINE 1", V(row, "police_address"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 2", V(row, "police_address2"), fontLabel, fontValue, lightGray);
        AddGeo(doc, V(row, "police_city"), V(row, "police_state"), V(row, "police_district"), V(row, "police_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "CONTACT NUMBER", V(row, "police_contact"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "police_email"), fontLabel, fontValue, lightGray);

        // ===== 10. POST OFFICE =====
        AddBlueHeader(doc, "10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "BOOKING OFFICE", V(row, "post_office_booking"), fontLabel, fontValue, lightGray);
        AddRow(doc, "TELEPHONE NO. (LANDLINE)", V(row, "landline_no"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 1", V(row, "top_address"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS LINE 2", V(row, "top_address2"), fontLabel, fontValue, lightGray);
        AddGeo(doc, V(row, "top_city"), V(row, "top_state"), V(row, "top_district"), V(row, "top_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "MOBILE / CONTACT NUMBER", V(row, "top_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "top_email"), fontLabel, fontValue, lightGray);

        // ===== 11. NOTE =====
        AddBlueHeader(doc, "11. NOTE", navy, fontSectionHeader);
        PdfPTable tblNote = new PdfPTable(1);
        tblNote.WidthPercentage = 100;
        Font fontSmallBold = new Font(fontSmall);
        fontSmallBold.SetStyle(Font.BOLD);

        PdfPCell cellNote = new PdfPCell();
        Paragraph nFull = new Paragraph();
        nFull.Add(new Chunk("IN CASE WHERE THE EXAMINATION SUPERINTENDENT ", fontSmall));
        nFull.Add(new Chunk("DOES NOT BELONG TO THE SAME ORGANIZATION / INSTITUTE, ", fontSmallBold));
        nFull.Add(new Chunk(
            "WHERE EXAMINATION ARE TO BE CONDUCTED, THEN A PERMISSION LETTER OR A NO OBJECTION CERTIFICATE (NOC) " +
            "MUST BE OBTAINED FROM THE COMPETENT AUTHORITY OF THE ORGANIZATION / INSTITUTE WHERE EXAMINATION " +
            "WILL BE SCHEDULED. " +
            "IN THAT CASE, ADVANCE AMOUNT AND FINAL SETTLEMENT SHALL BE DONE WITH BANK DETAILS OF EXAM. " +
            "SUPERINTENDENT WHOSE BANK DETAILS ARE TO BE MENTIONED AT POINT 12. " +
            "HOWEVER PAYMENT IN RESPECT OF CENTRE CHARGES WILL BE SETTLED IN FAVOR OF EXAM. CENTRE ACCOUNT ONLY " +
            "AND THEREFORE BANK DETAILS OF EXAM. CENTRE IS TO BE FURNISHED IN CLAIM FORM WHILE SUBMITTING THE " +
            "FINAL CLAIM AFTER CONDUCT OF THE EXAMINATION.", fontSmall));
        nFull.SetLeading(0f, NoteLeading);
        cellNote.AddElement(nFull);
        cellNote.Padding = 6;
        cellNote.BackgroundColor = noteBg;
        tblNote.AddCell(cellNote);
        doc.Add(tblNote);

        // ===== 12. BANK =====
        AddBlueHeader(doc, "12. PROVIDE COMPLETE DETAILS FOR ELECTRONIC TRANSFER OF FUND (CORE BANKING SYSTEM) ALONG WITH A COPY OF CANCELLED CHEQUE OR COPY OF PASSBOOK OF EXAMINATION SUPERINTENDENT (ES).", navy, fontSectionHeader);
        AddRow(doc, "(I) NAME OF A/C HOLDER", V(row, "bank_ac_holder_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(II) PAN CARD NUMBER", V(row, "bank_pan_number"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(II) ACCOUNT TYPE (SB/CURRENT)", V(row, "bank_account_type"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(III) ACCOUNT NUMBER", V(row, "bank_account_number"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(IV) NAME OF THE BANK", V(row, "bank_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(V) BRANCH NAME", V(row, "bank_branch_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(VI) IFSC CODE", V(row, "bank_ifsc_code"), fontLabel, fontValue, lightGray);

        // ===== 13. AES =====
        AddBlueHeader(doc, "13. NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT.", navy, fontSectionHeader);
        AddRow(doc, "NAME", V(row, "aes_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "DESIGNATION", V(row, "aes_designation"), fontLabel, fontValue, lightGray);
        AddRow(doc, "MOBILE", V(row, "aes_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL", V(row, "aes_email"), fontLabel, fontValue, lightGray);
        string aesIdName, aesIdNo;
        SplitLast(V(row, "aes_id_card_name_number"), out aesIdName, out aesIdNo);
        AddRow(doc, "ID CARD NAME & ID CARD NUMBER",
            Lines(Tag("ID CARD NAME", aesIdName), Tag("ID CARD NUMBER", aesIdNo)), fontLabel, fontValue, lightGray);

        // ===== 14. CAPACITY =====
        AddBlueHeader(doc, "14. MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY)", navy, fontSectionHeader);
        AddCapacityTable(doc, row, fontLabel, fontValue, lightGray);

        // ===== 15. UNDERTAKING =====
        AddBlueHeader(doc, "15. UNDERTAKING", navy, fontSectionHeader);
        AddUndertaking(doc, row, fontLabel, fontValue, fontSmall, lightGray);

        doc.Close();
        Response.Flush();
        Response.End();
    }

    // ==================== HELPERS ====================

    private string V(DataRow row, string col)
    {
        if (row.Table.Columns.Contains(col) && row[col] != DBNull.Value)
            return row[col].ToString().Trim();
        return "";
    }

    // "TEXT - NUMBER" -> TEXT, NUMBER (split at the LAST " - ", same rule as the form page). No separator -> all text, no number.
    private void SplitLast(string combined, out string first, out string second)
    {
        combined = (combined ?? "").Trim();
        int ix = combined.LastIndexOf(" - ", StringComparison.Ordinal);
        if (ix < 0) { first = combined; second = ""; return; }
        first = combined.Substring(0, ix).Trim();
        second = combined.Substring(ix + 3).Trim();
    }

    private string Tag(string label, string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "" : label + ": " + value;
    }

    // joins the non-empty parts, one per line
    private string Lines(params string[] parts)
    {
        List<string> list = new List<string>();
        foreach (string p in parts)
            if (!string.IsNullOrWhiteSpace(p)) list.Add(p);
        return string.Join("\n", list.ToArray());
    }

    private void AddBlueHeader(Document doc, string text, BaseColor bg, Font font)
    {
        PdfPTable tbl = new PdfPTable(1);
        tbl.WidthPercentage = 100;
        tbl.SpacingBefore = HeaderGap;
        PdfPCell cell = new PdfPCell(new Phrase(text, font));
        cell.SetLeading(0f, CellLeading);
        cell.BackgroundColor = bg;
        cell.Padding = HeaderPad;
        cell.Border = Rectangle.BOX;
        tbl.AddCell(cell);
        doc.Add(tbl);
    }

    // Label column (gray) + value column - same look as a row of the form
    private void AddRow(Document doc, string label, string value, Font fontLabel, Font fontValue, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(2);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 38, 62 });     // 38% label column: long labels (e.g. NAME OF EXAMINATION SUPERINTENDENT (ES)) wrap less

        PdfPCell cL = new PdfPCell(new Phrase(label, fontLabel));
        cL.SetLeading(0f, CellLeading);
        cL.BackgroundColor = gray;
        cL.Padding = CellPad;
        tbl.AddCell(cL);

        PdfPCell cV = new PdfPCell(new Phrase(value ?? "", fontValue));
        cV.SetLeading(0f, CellLeading);
        cV.Padding = CellPad;
        tbl.AddCell(cV);

        doc.Add(tbl);
    }

    // CITY | STATE | DISTRICT | PINCODE on ONE line (the 4 boxes of the form)
    private void AddGeo(Document doc, string city, string state, string district, string pin,
        Font fontLabel, Font fontValue, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(8);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 7, 21, 8, 19, 10, 17, 9, 9 });

        tbl.AddCell(Cell("CITY", fontLabel, true, gray));
        tbl.AddCell(Cell(city, fontValue, false, gray));
        tbl.AddCell(Cell("STATE", fontLabel, true, gray));
        tbl.AddCell(Cell(state, fontValue, false, gray));
        tbl.AddCell(Cell("DISTRICT", fontLabel, true, gray));
        tbl.AddCell(Cell(district, fontValue, false, gray));
        tbl.AddCell(Cell("PINCODE", fontLabel, true, gray));
        tbl.AddCell(Cell(pin, fontValue, false, gray));

        doc.Add(tbl);
    }

    private PdfPCell Cell(string text, Font font, bool isLabel, BaseColor gray)
    {
        PdfPCell c = new PdfPCell(new Phrase(text ?? "", font));
        c.SetLeading(0f, CellLeading);
        c.Padding = CellPad;
        if (isLabel) c.BackgroundColor = gray;
        return c;
    }

    // Section 14: Venue Capacity -> MAXIMUM CAPACITY | FN (CANDIDATES) | AN (CANDIDATES)
    // FN and AN always carry the same value as Maximum Capacity.
    private void AddCapacityTable(Document doc, DataRow row, Font fontLabel, Font fontValue, BaseColor bg)
    {
        string max = V(row, "max_capacity");
        string fn = V(row, "fn_candidates");
        string an = V(row, "an_candidates");
        if (fn == "") fn = max;
        if (an == "") an = max;

        PdfPTable tbl = new PdfPTable(3);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 34, 33, 33 });

        string[] heads = { "MAXIMUM CAPACITY", "FN (CANDIDATES)", "AN (CANDIDATES)" };
        foreach (string h in heads)
        {
            PdfPCell ch = new PdfPCell(new Phrase(h, fontLabel));
            ch.SetLeading(0f, CellLeading);
            ch.BackgroundColor = bg; ch.Padding = CellPad;
            ch.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(ch);
        }

        string[] vals = { max, fn, an };
        foreach (string v in vals)
        {
            PdfPCell c = new PdfPCell(new Phrase(v, fontValue));
            c.SetLeading(0f, CellLeading);
            c.Padding = CellPad; c.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(c);
        }

        doc.Add(tbl);
    }

    // Draws a small square check box in a table cell and, when ticked, a check mark inside it.
    private class CheckBoxEvent : IPdfPCellEvent
    {
        private readonly bool ticked;
        public CheckBoxEvent(bool ticked) { this.ticked = ticked; }

        public void CellLayout(PdfPCell cell, Rectangle position, PdfContentByte[] canvases)
        {
            PdfContentByte cb = canvases[PdfPTable.LINECANVAS];
            float size = 8f;
            float x = position.Left + 2f;
            float y = position.Top - 2f - size;

            cb.SaveState();
            cb.SetColorStroke(BaseColor.BLACK);
            cb.SetLineWidth(0.7f);
            cb.Rectangle(x, y, size, size);
            cb.Stroke();
            if (ticked)
            {
                cb.SetLineWidth(1.4f);
                cb.MoveTo(x + 1.6f, y + size * 0.48f);
                cb.LineTo(x + size * 0.40f, y + 1.7f);
                cb.LineTo(x + size - 1.2f, y + size - 1.6f);
                cb.Stroke();
            }
            cb.RestoreState();
        }
    }

    private PdfPTable UndertakingPoint(string text, Font font, bool ticked)
    {
        PdfPTable t = new PdfPTable(2);
        t.WidthPercentage = 100;
        t.SetWidths(new float[] { 4f, 96f });

        PdfPCell cBox = new PdfPCell(new Phrase(" ", font));
        cBox.Border = Rectangle.NO_BORDER;
        cBox.SetLeading(0f, CellLeading);
        cBox.Padding = 2f;
        cBox.CellEvent = new CheckBoxEvent(ticked);
        t.AddCell(cBox);

        PdfPCell cText = new PdfPCell(new Phrase(text, font));
        cText.SetLeading(0f, CellLeading);
        cText.Border = Rectangle.NO_BORDER;
        cText.Padding = 2f;
        cText.HorizontalAlignment = Element.ALIGN_JUSTIFIED;
        t.AddCell(cText);
        return t;
    }

    private void AddUndertaking(Document doc, DataRow row, Font fontLabel, Font fontValue, Font fontBody, BaseColor gray)
    {
        string acc = V(row, "undertaking_accepted");
        bool accepted = acc == "1" || acc.Equals("True", StringComparison.OrdinalIgnoreCase);
        bool ticked = PrintUndertakingTicked && accepted;

        PdfPTable tbl = new PdfPTable(1);
        tbl.WidthPercentage = 100;
        PdfPCell cell = new PdfPCell();
        cell.Padding = 4;
        cell.BorderColor = BaseColor.BLACK;

        PdfPTable pt1 = UndertakingPoint("I DO NOT HAVE ANY PERSONAL INTEREST IN ANY INSTITUTE(S) OR STUDENT(S) CONNECTED WITH NIELIT EXAMINATIONS TO BE HELD IN THE CURRENT EXAMINATION CYCLE. IN THE EVENT OF HAVING ANY PERSONAL INTEREST, IN ANY INSTITUTE(S) OR STUDENT(S), CONNECTED WITH THE EXAMINATION, I SHALL INFORM NIELIT AND FORTHWITH NOT SERVE WITH THE SAID EXAMINATION.", fontBody, ticked);
        pt1.SpacingAfter = UndertakingGap;
        cell.AddElement(pt1);

        PdfPTable pt2 = UndertakingPoint("IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND.", fontBody, ticked);
        cell.AddElement(pt2);

        if (!ticked)
        {
            Font fontTickBold = new Font(fontBody);
            fontTickBold.SetStyle(Font.BOLD);
            Paragraph pTick = new Paragraph("PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY.", fontTickBold);
            pTick.SpacingBefore = 4f;
            cell.AddElement(pTick);
        }

        tbl.AddCell(cell);
        doc.Add(tbl);

        // Signature box + Name / Place / Date (original table look: grey label cell + bordered box).
        // The 4 rows together are 89 pt high = the height the old SIGNATURE (45) + NAME (22) + PLACE (22) rows used,
        // so all four fit in the space of the first three. Change the numbers below to make a box bigger / smaller.
        PdfPTable tblSign = new PdfPTable(2);
        tblSign.WidthPercentage = 100;
        tblSign.SetWidths(new float[] { 25, 75 });
        tblSign.SpacingBefore = 3;
        tblSign.KeepTogether = true;      // the 4 boxes are never split over two pages

        string[] labels = { "SIGNATURE", "NAME", "PLACE", "DATE" };
        string[] values = { "", V(row, "undertaking_name"), V(row, "undertaking_place"), V(row, "undertaking_date") };
        float[] heights = { 29f, 20f, 20f, 20f };   // total 89 pt

        for (int i = 0; i < labels.Length; i++)
        {
            PdfPCell cL = new PdfPCell(new Phrase(labels[i], fontLabel));
            cL.BackgroundColor = gray;
            cL.Padding = CellPad;
            cL.MinimumHeight = heights[i];
            cL.VerticalAlignment = Element.ALIGN_MIDDLE;
            tblSign.AddCell(cL);

            PdfPCell cV = new PdfPCell(new Phrase(values[i], fontValue));
            cV.Padding = CellPad;
            cV.MinimumHeight = heights[i];
            cV.VerticalAlignment = Element.ALIGN_MIDDLE;
            tblSign.AddCell(cV);
        }

        doc.Add(tblSign);

        Paragraph pNote = new Paragraph("NOTE: It is Mandatory to fill each column of Acceptance Proforma.",
            new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD));
        pNote.SpacingBefore = 3;
        doc.Add(pNote);

    }
}
