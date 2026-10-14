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

    protected void Page_Load(object sender, EventArgs e)
    {
        string idParam = Request.QueryString["id"];
        int acceptanceId;

        if (string.IsNullOrEmpty(idParam) || !int.TryParse(idParam, out acceptanceId) || acceptanceId <= 0)
        {
            // the list of ALL submissions is for logged-in staff only
            if (!IsStaff()) { Deny(); return; }

            if (!IsPostBack)
                BindGrid();
            return;
        }

        // ONE acceptance: logged-in staff, or the verified ES/RC who just submitted THIS acceptance.
        // (Changing the id in the link no longer downloads another venue's PDF.)
        if (!IsStaff() && !IsOwnAcceptance(acceptanceId)) { Deny(); return; }

        DataTable dt = GetRecord(acceptanceId);
        if (dt == null || dt.Rows.Count == 0)
        {
            Response.Write("Record not found.");
            Response.End();
            return;
        }

        GeneratePdf(dt.Rows[0]);
    }

    // Logged-in staff (same session + cookie check the other pages use).
    private bool IsStaff()
    {
        return Session["kxyz"] != null && Request.Cookies["kxyz"] != null
            && Session["kxyz"].ToString() == Request.Cookies["kxyz"].Value;
    }

    // The ES/RC who passed the OTP check for a venue may open only the acceptance submitted in this session
    // (ExamSuperintendentAcceptance.aspx sets Session["AcceptanceId_<venueId>"] at submit).
    private bool IsOwnAcceptance(int acceptanceId)
    {
        object verified = Session["VerifiedVenueId"];
        if (verified == null) return false;
        object last = Session["AcceptanceId_" + verified.ToString()];
        return last != null && last.ToString() == acceptanceId.ToString();
    }

    private void Deny()
    {
        Response.StatusCode = 403;
        Response.TrySkipIisCustomErrors = true;
        Response.Write("Access denied. Please open your consent link again and verify the OTP.");
        Response.End();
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

    private void GeneratePdf(DataRow row)
    {
        string mode = Request.QueryString["mode"];
        string dispositionType = (mode == "download") ? "attachment" : "inline";

        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition",
            dispositionType + "; filename=Annexure13_ExamSuperintendentAcceptance_" + row["acceptance_id"] + ".pdf");
        Response.Buffer = true;
        Response.ClearContent();

        Document doc = new Document(PageSize.A4, 30, 30, 35, 30);
        PdfWriter.GetInstance(doc, Response.OutputStream);
        doc.Open();

        Font fontTitle = new Font(Font.FontFamily.HELVETICA, 11, Font.BOLD);
        Font fontSubtitle = new Font(Font.FontFamily.HELVETICA, 9, Font.BOLD);
        Font fontSectionHeader = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD, BaseColor.WHITE);
        Font fontLabel = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD);
        Font fontValue = new Font(Font.FontFamily.HELVETICA, 8, Font.NORMAL);
        Font fontAnnexure = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD);
        Font fontNote = new Font(Font.FontFamily.HELVETICA, 7, Font.ITALIC);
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
        pSubtitle.SpacingAfter = 8;
        doc.Add(pSubtitle);

        // ===== CITY NAME & CENTRE CODE =====
        AddBlueHeader(doc, "CITY NAME & CENTRE CODE", navy, fontSectionHeader);
        AddRow(doc, "CITY NAME & CENTRE CODE", V(row, "city_name_centre_code"), fontLabel, fontValue, lightGray);

        // ===== 1–3. ES DETAILS =====
        AddBlueHeader(doc, "1 TO 3. EXAMINATION SUPERINTENDENT (ES) DETAILS", navy, fontSectionHeader);
        AddRow(doc, "1. NAME OF THE EXAMINATION SUPERINTENDENT (IN CAPITAL LETTERS)",
            V(row, "es_name").ToUpper(), fontLabel, fontValue, lightGray);
       
        AddRow(doc, "2. DESIGNATION", V(row, "es_designation"), fontLabel, fontValue, lightGray);
        AddRow(doc, "3. NAME OF IDENTITY CARD AND MOBILE NUMBER OF ES",
            Combine(V(row, "es_id_card_name"), V(row, "es_mobile")), fontLabel, fontValue, lightGray);

        // ===== 4–5. COMMUNICATION ADDRESS =====
        AddBlueHeader(doc, "4 AND 5. NIELIT REGIONAL CENTRE / COMMUNICATION ADDRESS", navy, fontSectionHeader);
        AddRow(doc, "4. NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE",
            V(row, "nielit_rc_name_comm"), fontLabel, fontValue, lightGray);
        AddRow(doc, "5. ADDRESS FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (COMPLETE ADDRESS)",
            Combine(V(row, "comm_address1"), V(row, "comm_address2")), fontLabel, fontValue, lightGray);

        string repeatName = V(row, "nielit_rc_name_comm_repeat");
        if (string.IsNullOrEmpty(repeatName)) repeatName = V(row, "nielit_rc_name_comm");
        AddRow(doc, "NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE",
            repeatName, fontLabel, fontValue, lightGray);

        string statusText = V(row, "venue_status");
        if (statusText == "Others" && !string.IsNullOrEmpty(V(row, "venue_status_others_spec")))
            statusText += " (" + V(row, "venue_status_others_spec") + ")";
        AddRow(doc, "STATUS OF VENUE", statusText, fontLabel, fontValue, lightGray);

        string addr1 = V(row, "comm_addr1_extra");
        if (string.IsNullOrEmpty(addr1)) addr1 = V(row, "comm_address1");
        string addr2 = V(row, "comm_addr2_extra");
        if (string.IsNullOrEmpty(addr2)) addr2 = V(row, "comm_address2");
        AddRow(doc, "ADDRESS1", addr1, fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS2", addr2, fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "comm_city"), V(row, "comm_state"), V(row, "comm_pincode"), fontLabel, fontValue, lightGray);

        // ===== 6. VENUE ADDRESS =====
        AddBlueHeader(doc, "6. COMPLETE ADDRESS OF VENUE WHERE THE EXAMINATION WOULD BE HELD", navy, fontSectionHeader);
        AddRow(doc, "COMPLETE ADDRESS OF VENUE (WITH ORGANIZATION NAME), WHERE THE EXAMINATION WOULD BE HELD ALONG WITH A PERMANENT LAND MARK (IF ANY)",
            Combine(V(row, "venue_org_name"), V(row, "venue_address1"), V(row, "venue_address2"), V(row, "venue_landmark")),
            fontLabel, fontValue, lightGray);
        AddRow(doc, "NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE",
            V(row, "nielit_rc_name_venue"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS1", V(row, "venue_addr1_repeat"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS2", V(row, "venue_addr2_repeat"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "venue_city"), V(row, "venue_state"), V(row, "venue_pincode"), fontLabel, fontValue, lightGray);

        // ===== 7. TELEPHONE =====
        AddBlueHeader(doc, "7. TELEPHONE NUMBERS (WITH STD CODE)", navy, fontSectionHeader);
        AddRow(doc, "OFFICE", V(row, "tel_office"), fontLabel, fontValue, lightGray);
        AddRow(doc, "MOBILE", V(row, "tel_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ALTERNATE MOBILE", V(row, "tel_alt_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL", V(row, "tel_email"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ALTERNATE EMAIL", V(row, "tel_alt_email"), fontLabel, fontValue, lightGray);

        // ===== 8. DISTRICT MAGISTRATE =====
        AddBlueHeader(doc, "8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "ADDRESS", V(row, "dm_office_address"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "dm_city"), V(row, "dm_state"), V(row, "dm_pincode"), fontLabel, fontValue, lightGray);

        // ===== 9. POLICE STATION =====
        AddBlueHeader(doc, "9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "ADDRESS", V(row, "police_address"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "police_city"), V(row, "police_state"), V(row, "police_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "CONTACT NUMBER", V(row, "police_contact"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "police_email"), fontLabel, fontValue, lightGray);

        // ===== 10. POST OFFICE + LANDLINE =====
        AddBlueHeader(doc, "10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "BOOKING OFFICE", V(row, "post_office_booking"), fontLabel, fontValue, lightGray);
        AddRow(doc, "TELEPHONE NO. (LANDLINE)", V(row, "landline_no"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS", V(row, "top_address"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "top_city"), V(row, "top_state"), V(row, "top_pincode"), fontLabel, fontValue, lightGray);

        // ===== 11. NOTE =====
        AddBlueHeader(doc, "11. NOTE", navy, fontSectionHeader);
        PdfPTable tblNote = new PdfPTable(1);
        tblNote.WidthPercentage = 100;
        Font fontSmallBold = new Font(fontSmall);
        fontSmallBold.SetStyle(Font.BOLD);

        PdfPCell cellNote = new PdfPCell();

        // Para 1 (with bold phrase)
        Paragraph n1 = new Paragraph();
        n1.Add(new Chunk("IN CASE WHERE THE EXAMINATION SUPERINTENDENT ", fontSmall));
        n1.Add(new Chunk("DOES NOT BELONG TO THE SAME ORGANIZATION / INSTITUTE, ", fontSmallBold));
        n1.Add(new Chunk("WHERE EXAMINATION ARE TO BE CONDUCTED, THEN A PERMISSION LETTER OR A NO OBJECTION " +
                         "CERTIFICATE (NOC) MUST BE OBTAINED FROM THE COMPETENT AUTHORITY OF THE ORGANIZATION / " +
                         "INSTITUTE WHERE EXAMINATION WILL BE SCHEDULED.", fontSmall));
        n1.SpacingAfter = 10;
        cellNote.AddElement(n1);

        // Para 2
        Paragraph n2 = new Paragraph("IN THAT CASE, ADVANCE AMOUNT AND FINAL SETTLEMENT SHALL BE DONE WITH BANK DETAILS OF EXAM.", fontSmall);
        n2.SpacingAfter = 10;
        cellNote.AddElement(n2);

        // Para 3
        Paragraph n3 = new Paragraph("SUPERINTENDENT WHOSE BANK DETAILS ARE TO BE MENTIONED BELOW AT POINT 12.", fontSmall);
        n3.SpacingAfter = 10;
        cellNote.AddElement(n3);

        // Para 4
        Paragraph n4 = new Paragraph("HOWEVER PAYMENT IN RESPECT OF CENTRE CHARGES WILL BE SETTLED IN FAVOR OF EXAM.", fontSmall);
        n4.SpacingAfter = 10;
        cellNote.AddElement(n4);

        // Para 5
        Paragraph n5 = new Paragraph("CENTRE ACCOUNT ONLY AND THEREFORE BANK DETAILS OF EXAM.", fontSmall);
        n5.SpacingAfter = 10;
        cellNote.AddElement(n5);

        // Para 6
        Paragraph n6 = new Paragraph("CENTRE IS TO BE FURNISHED IN CLAIM FORM WHILE SUBMITTING THE FINAL CLAIM AFTER CONDUCT OF THE EXAMINATION.", fontSmall);
        cellNote.AddElement(n6);

        cellNote.Padding = 8;
        cellNote.BackgroundColor = noteBg;
        tblNote.AddCell(cellNote);
        doc.Add(tblNote);

        // ===== 12. BANK =====
        AddBlueHeader(doc, "12. PROVIDE COMPLETE DETAILS FOR ELECTRONIC TRANSFER OF FUND (CORE BANKING SYSTEM) ALONG WITH A COPY OF CANCELLED CHEQUE OR COPY OF PASSBOOK OF EXAMINATION SUPERINTENDENT (ES).", navy, fontSectionHeader);
        AddRow(doc, "(I) NAME OF A/C HOLDER:", V(row, "bank_ac_holder_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(II) PAN CARD NUMBER:", V(row, "bank_pan_number"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(II) ACCOUNT TYPE (SB/CURRENT):", V(row, "bank_account_type"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(III) ACCOUNT NUMBER:", V(row, "bank_account_number"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(IV) NAME OF THE BANK:", V(row, "bank_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(V) BRANCH NAME:", V(row, "bank_branch_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "(VI) IFSC CODE:", V(row, "bank_ifsc_code"), fontLabel, fontValue, lightGray);

        // ===== 13. AES =====
        AddBlueHeader(doc, "13. NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT.", navy, fontSectionHeader);
        AddRow(doc, "NAME", V(row, "aes_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "DESIGNATION", V(row, "aes_designation"), fontLabel, fontValue, lightGray);
        AddRow(doc, "MOBILE", V(row, "aes_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL", V(row, "aes_email"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ID CARD NAME & NUMBER", V(row, "aes_id_card_name_number"), fontLabel, fontValue, lightGray);

        // ===== 14. CAPACITY =====
        AddBlueHeader(doc, "14. MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY)", navy, fontSectionHeader);
        AddDayTable(doc, row, fontLabel, fontValue, lightGray);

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

    private string Combine(params string[] parts)
    {
        List<string> list = new List<string>();
        foreach (string p in parts)
            if (!string.IsNullOrWhiteSpace(p)) list.Add(p);
        return string.Join(", ", list.ToArray());
    }

    private void AddBlueHeader(Document doc, string text, BaseColor bg, Font font)
    {
        PdfPTable tbl = new PdfPTable(1);
        tbl.WidthPercentage = 100;
        tbl.SpacingBefore = 5;
        PdfPCell cell = new PdfPCell(new Phrase(text, font));
        cell.BackgroundColor = bg;
        cell.Padding = 5;
        cell.Border = Rectangle.BOX;
        tbl.AddCell(cell);
        doc.Add(tbl);
    }

    private void AddRow(Document doc, string label, string value, Font fontLabel, Font fontValue, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(2);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 35, 65 });

        PdfPCell cL = new PdfPCell(new Phrase(label, fontLabel));
        cL.BackgroundColor = gray;
        cL.Padding = 4;
        tbl.AddCell(cL);

        PdfPCell cV = new PdfPCell(new Phrase(value ?? "", fontValue));
        cV.Padding = 4;
        tbl.AddCell(cV);

        doc.Add(tbl);
    }

    private void AddCityState(Document doc, string city, string state, string pin,
        Font fontLabel, Font fontValue, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(6);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 10, 24, 10, 24, 12, 20 });

        tbl.AddCell(Cell("CITY", fontLabel, true, gray));
        tbl.AddCell(Cell(city, fontValue, false, gray));
        tbl.AddCell(Cell("STATE", fontLabel, true, gray));
        tbl.AddCell(Cell(state, fontValue, false, gray));
        tbl.AddCell(Cell("PINCODE", fontLabel, true, gray));
        tbl.AddCell(Cell(pin, fontValue, false, gray));

        doc.Add(tbl);
    }

    private PdfPCell Cell(string text, Font font, bool isLabel, BaseColor gray)
    {
        PdfPCell c = new PdfPCell(new Phrase(text ?? "", font));
        c.Padding = 4;
        if (isLabel) c.BackgroundColor = gray;
        return c;
    }

    private void AddDayTable(Document doc, DataRow row, Font fontLabel, Font fontValue, BaseColor bg)
    {
        PdfPTable tbl = new PdfPTable(11);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 14, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f });

        PdfPCell cSession = new PdfPCell(new Phrase("SESSION", fontLabel));
        cSession.Rowspan = 2; cSession.BackgroundColor = bg; cSession.Padding = 3;
        cSession.HorizontalAlignment = Element.ALIGN_CENTER;
        tbl.AddCell(cSession);

        for (int d = 1; d <= 5; d++)
        {
            PdfPCell cDay = new PdfPCell(new Phrase("DAY " + d, fontLabel));
            cDay.Colspan = 2; cDay.BackgroundColor = bg; cDay.Padding = 3;
            cDay.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(cDay);
        }

        for (int d = 1; d <= 5; d++)
        {
            PdfPCell cFn = new PdfPCell(new Phrase("FN", fontLabel));
            cFn.BackgroundColor = bg; cFn.Padding = 2; cFn.HorizontalAlignment = Element.ALIGN_CENTER;
            PdfPCell cAn = new PdfPCell(new Phrase("AN", fontLabel));
            cAn.BackgroundColor = bg; cAn.Padding = 2; cAn.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(cFn); tbl.AddCell(cAn);
        }

        tbl.AddCell(Cell("Candidates", fontValue, false, bg));

        string[] fields = { "day1_fn", "day1_an", "day2_fn", "day2_an", "day3_fn", "day3_an",
                            "day4_fn", "day4_an", "day5_fn", "day5_an" };
        foreach (string f in fields)
        {
            PdfPCell c = new PdfPCell(new Phrase(V(row, f), fontValue));
            c.Padding = 3; c.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(c);
        }

        doc.Add(tbl);
    }

    // Empty checkbox drawn as a bordered cell (no tick mark, to be ticked manually after printing)
    private PdfPTable UndertakingPoint(string text, Font font)
    {
        PdfPTable t = new PdfPTable(2);
        t.WidthPercentage = 100;
        t.SetWidths(new float[] { 4f, 96f });

        // small hollow square (ZapfDingbats 'o'); change the size 9 to make it bigger or smaller
        Font fontBox = new Font(Font.FontFamily.ZAPFDINGBATS, 9);
        PdfPCell cBox = new PdfPCell(new Phrase("o", fontBox));
        cBox.Border = Rectangle.NO_BORDER;
        cBox.PaddingTop = 1f;
        t.AddCell(cBox);

        PdfPCell cText = new PdfPCell(new Phrase(text, font));
        cText.Border = Rectangle.NO_BORDER;
        cText.HorizontalAlignment = Element.ALIGN_JUSTIFIED;
        t.AddCell(cText);
        return t;
    }

    private void AddUndertaking(Document doc, DataRow row, Font fontLabel, Font fontValue, Font fontBody, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(1);
        tbl.WidthPercentage = 100;
        PdfPCell cell = new PdfPCell();
        cell.Padding = 8;
        cell.BorderColor = BaseColor.BLACK;

        PdfPTable pt1 = UndertakingPoint("I DO NOT HAVE ANY PERSONAL INTEREST IN ANY INSTITUTE(S) OR STUDENT(S) CONNECTED WITH NIELIT EXAMINATIONS TO BE HELD IN THE CURRENT EXAMINATION CYCLE. IN THE EVENT OF HAVING ANY PERSONAL INTEREST, IN ANY INSTITUTE(S) OR STUDENT(S), CONNECTED WITH THE EXAMINATION, I SHALL INFORM NIELIT AND FORTHWITH NOT SERVE WITH THE SAID EXAMINATION.", fontBody);
        pt1.SpacingAfter = 8f;
        cell.AddElement(pt1);

        PdfPTable pt2 = UndertakingPoint("IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND.", fontBody);
        cell.AddElement(pt2);

        // Bold instruction just above the signature block
        Font fontTickBold = new Font(fontBody);
        fontTickBold.SetStyle(Font.BOLD);
        Paragraph pTick = new Paragraph("PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY.", fontTickBold);
        pTick.SpacingBefore = 8f;
        cell.AddElement(pTick);

        tbl.AddCell(cell);
        doc.Add(tbl);

        // Signature box + Name / Place / Date
        PdfPTable tblSign = new PdfPTable(2);
        tblSign.WidthPercentage = 100;
        tblSign.SetWidths(new float[] { 25, 75 });
        tblSign.SpacingBefore = 4;

        string[] labels = { "SIGNATURE", "NAME", "PLACE", "DATE" };
        string[] values = { "", V(row, "undertaking_name"), V(row, "undertaking_place"), V(row, "undertaking_date") };
        float[] heights = { 45f, 22f, 22f, 22f };

        for (int i = 0; i < labels.Length; i++)
        {
            PdfPCell cL = new PdfPCell(new Phrase(labels[i], fontLabel));
            cL.BackgroundColor = gray;
            cL.Padding = 5;
            cL.MinimumHeight = heights[i];
            cL.VerticalAlignment = Element.ALIGN_MIDDLE;
            tblSign.AddCell(cL);

            PdfPCell cV = new PdfPCell(new Phrase(values[i], fontValue));
            cV.Padding = 5;
            cV.MinimumHeight = heights[i];
            tblSign.AddCell(cV);
        }

        doc.Add(tblSign);

        Paragraph pNote = new Paragraph("NOTE: It is Mandatory to fill each column of Acceptance Proforma.",
            new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD));
        pNote.SpacingBefore = 5;
        doc.Add(pNote);
    }
}