using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.UI.WebControls;
using iTextSharp.text;
using iTextSharp.text.pdf;

public partial class ExamSuperintendentAcceptance_Pdf : System.Web.UI.Page
{
    // Look & feel taken from the web form (ExamSuperintendentAcceptance.aspx): navy section bars, grey label cells (#f2f2f2),
    // thin grey (#999) cell borders and the light-yellow (#fffde7) highlight rows.
    private static readonly BaseColor BorderGray = new BaseColor(153, 153, 153);
    private static readonly BaseColor YellowBg = new BaseColor(255, 253, 231);

    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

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

        Font fontTitle = new Font(Font.FontFamily.HELVETICA, 12, Font.BOLD);
        Font fontSubtitle = new Font(Font.FontFamily.HELVETICA, 10, Font.BOLD);
        Font fontSectionHeader = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD, BaseColor.WHITE);
        Font fontLabel = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD);
        Font fontValue = new Font(Font.FontFamily.HELVETICA, 8, Font.NORMAL);
        Font fontAnnexure = new Font(Font.FontFamily.HELVETICA, 8, Font.BOLD);
        Font fontNote = new Font(Font.FontFamily.HELVETICA, 7, Font.ITALIC);
        Font fontSmall = new Font(Font.FontFamily.HELVETICA, 7, Font.NORMAL);

        BaseColor navy = new BaseColor(0, 51, 102);
        BaseColor lightGray = new BaseColor(242, 242, 242);
        BaseColor noteBg = new BaseColor(255, 253, 231);

        // ===== TITLE (same two heading lines as the form) =====
        Paragraph pTitle = new Paragraph("ANNEXURE 13 \u2013 PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)", fontTitle);
        pTitle.Alignment = Element.ALIGN_CENTER;
        doc.Add(pTitle);

        Paragraph pSubtitle = new Paragraph("NIELIT O/A (IT) LEVEL & CHMT - O LEVEL EXAMINATION", fontSubtitle);
        pSubtitle.Alignment = Element.ALIGN_CENTER;
        pSubtitle.SpacingBefore = 3;
        pSubtitle.SpacingAfter = 6;
        doc.Add(pSubtitle);

        // ===== CITY NAME & CENTRE CODE =====
        AddBlueHeader(doc, "CITY NAME & CENTRE CODE", navy, fontSectionHeader);
        // The record stores "CITY - CODE" in one column; the form shows them as 2 separate fields, so split them again here.
        string cityCentre = V(row, "city_name_centre_code");
        string cityNameOnly = cityCentre, centreCodeOnly = "";
        int cityCentreSep = cityCentre.LastIndexOf(" - ", StringComparison.Ordinal);
        if (cityCentreSep >= 0)
        {
            cityNameOnly = cityCentre.Substring(0, cityCentreSep).Trim();
            centreCodeOnly = cityCentre.Substring(cityCentreSep + 3).Trim();
        }
        AddRow(doc, "CITY NAME", cityNameOnly, fontLabel, fontValue, lightGray);
        AddRow(doc, "CENTRE CODE", centreCodeOnly, fontLabel, fontValue, lightGray);

        // ===== 1–3. ES DETAILS =====
        AddBlueHeader(doc, "1 TO 3. EXAMINATION SUPERINTENDENT (ES) DETAILS", navy, fontSectionHeader);
        AddRow(doc, "1. NAME OF REGIONAL CENTER",
            V(row, "rc_name"), fontLabel, fontValue, lightGray);

        AddRow(doc, "2. DESIGNATION", V(row, "es_designation"), fontLabel, fontValue, lightGray);
        AddRow(doc, "3. NAME OF IDENTITY CARD AND MOBILE NUMBER OF ES",
            Combine(V(row, "es_id_card_name"), V(row, "es_mobile")), fontLabel, fontValue, lightGray);

        // ===== 4. NAME OF NIELIT REGIONAL CENTRE =====
        AddBlueHeader(doc, "4. NAME OF NIELIT REGIONAL CENTRE", navy, fontSectionHeader);
        AddRow(doc, "4. NAME OF NIELIT REGIONAL CENTRE",
            V(row, "nielit_rc_name_comm"), fontLabel, fontValue, lightGray);

        // ===== 5. COMMUNICATION ADDRESS (WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED) =====
        AddBlueHeader(doc, "5. FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (PERMANENT DETAILS)", navy, fontSectionHeader);
        AddRow(doc, "EXAM CENTER NAME", V(row, "comm_org_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "COMPLETE ADDRESS",
            Combine(V(row, "comm_address1"), V(row, "comm_address2")), fontLabel, fontValue, lightGray);
        AddRow(doc, "PERMANENT LAND MARK", V(row, "comm_landmark"), fontLabel, fontValue, lightGray);

        string statusText = V(row, "venue_status");
        if (statusText == "Others" && !string.IsNullOrEmpty(V(row, "venue_status_others_spec")))
            statusText += " (" + V(row, "venue_status_others_spec") + ")";
        AddRow(doc, "STATUS OF VENUE", statusText, fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "comm_city"), V(row, "comm_state"), V(row, "comm_district"), V(row, "comm_pincode"), fontLabel, fontValue, lightGray);

        // ===== 6. VENUE ADDRESS =====
        AddBlueHeader(doc, "6. DETAILS OF VENUE WHERE THE EXAMINATION WOULD BE HELD (PERMANENT DETAILS)", navy, fontSectionHeader);
        AddSameAsSection5(doc, row, fontLabel, fontSmall, YellowBg);
        AddRow(doc, "EXAM CENTER NAME", V(row, "venue_org_name"), fontLabel, fontValue, lightGray);
        AddRow(doc, "COMPLETE ADDRESS",
            Combine(V(row, "venue_address1"), V(row, "venue_address2")), fontLabel, fontValue, lightGray);
        AddRow(doc, "PERMANENT LAND MARK", V(row, "venue_landmark"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "venue_city"), V(row, "venue_state"), V(row, "venue_district"), V(row, "venue_pincode"), fontLabel, fontValue, lightGray);

        // ===== 7. TELEPHONE =====
        AddBlueHeader(doc, "7. TELEPHONE NUMBERS (WITH STD CODE)", navy, fontSectionHeader);
        AddRow(doc, "OFFICE (TELEPHONE NUMBER)", V(row, "tel_office"), fontLabel, fontValue, lightGray);
        AddRow(doc, "MOBILE", V(row, "tel_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ALTERNATE MOBILE", V(row, "tel_alt_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL", V(row, "tel_email"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ALTERNATE EMAIL", V(row, "tel_alt_email"), fontLabel, fontValue, lightGray);

        // ===== 8. DISTRICT MAGISTRATE =====
        AddBlueHeader(doc, "8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "ADDRESS", V(row, "dm_office_address"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "dm_city"), V(row, "dm_state"), V(row, "dm_district"), V(row, "dm_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "CONTACT NUMBER", V(row, "dm_contact"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "dm_email"), fontLabel, fontValue, lightGray);

        // ===== 9. POLICE STATION =====
        AddBlueHeader(doc, "9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "ADDRESS", V(row, "police_address"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "police_city"), V(row, "police_state"), V(row, "police_district"), V(row, "police_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "CONTACT NUMBER", V(row, "police_contact"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "police_email"), fontLabel, fontValue, lightGray);

        // ===== 10. POST OFFICE + LANDLINE =====
        AddBlueHeader(doc, "10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddRow(doc, "BOOKING OFFICE", V(row, "post_office_booking"), fontLabel, fontValue, lightGray);
        AddRow(doc, "TELEPHONE NO. (LANDLINE)", V(row, "landline_no"), fontLabel, fontValue, lightGray);
        AddRow(doc, "ADDRESS", V(row, "top_address"), fontLabel, fontValue, lightGray);
        AddCityState(doc, V(row, "top_city"), V(row, "top_state"), V(row, "top_district"), V(row, "top_pincode"), fontLabel, fontValue, lightGray);
        AddRow(doc, "MOBILE / CONTACT NUMBER", V(row, "top_mobile"), fontLabel, fontValue, lightGray);
        AddRow(doc, "EMAIL ID", V(row, "top_email"), fontLabel, fontValue, lightGray);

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
        cellNote.BorderColor = BorderGray;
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
        AddRow(doc, "ID CARD NAME & ID CARD NUMBER", V(row, "aes_id_card_name_number"), fontLabel, fontValue, lightGray);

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
        PdfPCell cell = new PdfPCell(new Phrase(text, font));
        cell.BackgroundColor = bg;
        cell.Padding = 5;
        cell.Border = Rectangle.BOX;
        cell.BorderColor = bg;
        tbl.SpacingBefore = 8;
        tbl.SpacingAfter = 3;
        tbl.AddCell(cell);
        doc.Add(tbl);
    }

    private void AddRow(Document doc, string label, string value, Font fontLabel, Font fontValue, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(2);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 30, 70 });

        PdfPCell cL = new PdfPCell(new Phrase(label, fontLabel));
        cL.BackgroundColor = gray;
        cL.Padding = 4;
        cL.BorderColor = BorderGray;
        tbl.AddCell(cL);

        PdfPCell cV = new PdfPCell(new Phrase(value ?? "", fontValue));
        cV.Padding = 4;
        cV.BorderColor = BorderGray;
        tbl.AddCell(cV);

        doc.Add(tbl);
    }

    // Same layout as the form: ONE label "CITY | STATE | DISTRICT | PINCODE" followed by the 4 values side by side.
    private void AddCityState(Document doc, string city, string state, string district, string pin,
        Font fontLabel, Font fontValue, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(5);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 30, 17.5f, 17.5f, 17.5f, 17.5f });

        tbl.AddCell(Cell("CITY | STATE | DISTRICT | PINCODE", fontLabel, true, gray));
        tbl.AddCell(Cell(city, fontValue, false, gray));
        tbl.AddCell(Cell(state, fontValue, false, gray));
        tbl.AddCell(Cell(district, fontValue, false, gray));
        tbl.AddCell(Cell(pin, fontValue, false, gray));

        doc.Add(tbl);
    }

    // Section 6 "SAME AS SECTION 5" row (light-yellow, ticked when the venue details are a copy of section 5).
    private void AddSameAsSection5(Document doc, DataRow row, Font fontLabel, Font fontSmall, BaseColor yellow)
    {
        bool same =
            V(row, "venue_org_name") != "" && V(row, "venue_address1") != "" &&
            Eq(V(row, "venue_org_name"), V(row, "comm_org_name")) &&
            Eq(Combine(V(row, "venue_address1"), V(row, "venue_address2")), Combine(V(row, "comm_address1"), V(row, "comm_address2"))) &&
            Eq(V(row, "venue_landmark"), V(row, "comm_landmark")) &&
            Eq(V(row, "venue_city"), V(row, "comm_city")) &&
            Eq(V(row, "venue_state"), V(row, "comm_state")) &&
            Eq(V(row, "venue_district"), V(row, "comm_district")) &&
            Eq(V(row, "venue_pincode"), V(row, "comm_pincode"));

        PdfPTable tbl = new PdfPTable(2);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 30, 70 });

        PdfPCell cL = new PdfPCell(new Phrase("SAME AS SECTION 5", fontLabel));
        cL.BackgroundColor = yellow;
        cL.Padding = 4;
        cL.BorderColor = BorderGray;
        tbl.AddCell(cL);

        PdfPCell cV = new PdfPCell();
        cV.BackgroundColor = yellow;
        cV.Padding = 4;
        cV.BorderColor = BorderGray;
        Font fontBold = new Font(fontSmall);
        fontBold.SetStyle(Font.BOLD);
        cV.AddElement(UndertakingPoint("VENUE NAME AND ADDRESS IS THE SAME AS THE COMMUNICATION ADDRESS GIVEN IN SECTION 5 (COPY ALL DETAILS)", fontBold, same));
        tbl.AddCell(cV);

        doc.Add(tbl);
    }

    private static bool Eq(string a, string b)
    {
        return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private PdfPCell Cell(string text, Font font, bool isLabel, BaseColor gray)
    {
        PdfPCell c = new PdfPCell(new Phrase(text ?? "", font));
        c.Padding = 4;
        c.BorderColor = BorderGray;
        if (isLabel) c.BackgroundColor = gray;
        return c;
    }

    // Returns ONLY the days that were filled: [FN, AN] per day.
    // New rows: from day_wise_capacity ("DAY 1:FN=100,AN=80;DAY 2:...") limited to day_count (any number of days).
    // Old rows (no day_wise_capacity): day1..day5, skipping empty days.
    private List<string[]> GetDays(DataRow row)
    {
        List<string[]> days = new List<string[]>();
        string cap = V(row, "day_wise_capacity");
        if (cap != "")
        {
            foreach (string part in cap.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Match m = Regex.Match(part, @"FN=(\d*),AN=(\d*)");
                if (m.Success && (m.Groups[1].Value != "" || m.Groups[2].Value != ""))
                    days.Add(new string[] { m.Groups[1].Value, m.Groups[2].Value });
            }
            int count;
            if (int.TryParse(V(row, "day_count"), out count) && count > 0 && days.Count > count)
                days.RemoveRange(count, days.Count - count);
        }
        if (days.Count == 0)
        {
            for (int d = 1; d <= 5; d++)
            {
                string fn = V(row, "day" + d + "_fn"), an = V(row, "day" + d + "_an");
                if (fn != "" || an != "") days.Add(new string[] { fn, an });
            }
        }
        return days;
    }

    private void AddDayTable(Document doc, DataRow row, Font fontLabel, Font fontValue, BaseColor bg)
    {
        List<string[]> days = GetDays(row);

        PdfPTable tbl = new PdfPTable(3);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 20, 40, 40 });

        string[] heads = { "DAY", "FN (CANDIDATES)", "AN (CANDIDATES)" };
        foreach (string h in heads)
        {
            PdfPCell c = new PdfPCell(new Phrase(h, fontLabel));
            c.BackgroundColor = bg; c.Padding = 3; c.HorizontalAlignment = Element.ALIGN_CENTER; c.BorderColor = BorderGray;
            tbl.AddCell(c);
        }

        for (int i = 0; i < days.Count; i++)
        {
            PdfPCell cd = new PdfPCell(new Phrase("DAY " + (i + 1), fontLabel));
            cd.BackgroundColor = bg; cd.Padding = 3; cd.HorizontalAlignment = Element.ALIGN_CENTER; cd.BorderColor = BorderGray;
            tbl.AddCell(cd);
            for (int k = 0; k < 2; k++)
            {
                PdfPCell c = new PdfPCell(new Phrase(days[i][k], fontValue));
                c.Padding = 3; c.HorizontalAlignment = Element.ALIGN_CENTER; c.BorderColor = BorderGray;
                tbl.AddCell(c);
            }
        }

        doc.Add(tbl);
    }

    // Checkbox drawn as a small bordered square; ticked (ZapfDingbats check mark) when the undertaking was accepted.
    private PdfPTable UndertakingPoint(string text, Font font, bool ticked)
    {
        PdfPTable t = new PdfPTable(2);
        t.WidthPercentage = 100;
        t.SetWidths(new float[] { 4f, 96f });

        PdfPTable box = new PdfPTable(1);
        box.TotalWidth = 11f;
        box.LockedWidth = true;
        box.HorizontalAlignment = Element.ALIGN_LEFT;
        Font fontTick = new Font(Font.FontFamily.ZAPFDINGBATS, 8);
        PdfPCell inner = new PdfPCell(new Phrase(ticked ? "4" : " ", fontTick));   // "4" = check mark
        inner.FixedHeight = 11f;
        inner.HorizontalAlignment = Element.ALIGN_CENTER;
        inner.VerticalAlignment = Element.ALIGN_MIDDLE;
        inner.Padding = 0f;
        inner.Border = Rectangle.BOX;
        box.AddCell(inner);

        PdfPCell cBox = new PdfPCell();
        cBox.Border = Rectangle.NO_BORDER;
        cBox.PaddingTop = 1f;
        cBox.AddElement(box);
        t.AddCell(cBox);

        PdfPCell cText = new PdfPCell(new Phrase(text, font));
        cText.Border = Rectangle.NO_BORDER;
        cText.HorizontalAlignment = Element.ALIGN_JUSTIFIED;
        t.AddCell(cText);
        return t;
    }

    private void AddUndertaking(Document doc, DataRow row, Font fontLabel, Font fontValue, Font fontBody, BaseColor gray)
    {
        // Both boxes are mandatory on the form, so they are ticked unless the record explicitly says "not accepted".
        string acc = V(row, "undertaking_accepted");
        bool ticked = !(acc == "0" || acc.Equals("False", StringComparison.OrdinalIgnoreCase));

        PdfPTable tbl = new PdfPTable(1);
        tbl.WidthPercentage = 100;
        PdfPCell cell = new PdfPCell();
        cell.Padding = 8;
        cell.BorderColor = BorderGray;

        PdfPTable pt1 = UndertakingPoint("I DO NOT HAVE ANY PERSONAL INTEREST IN ANY INSTITUTE(S) OR STUDENT(S) CONNECTED WITH NIELIT EXAMINATIONS TO BE HELD IN THE CURRENT EXAMINATION CYCLE. IN THE EVENT OF HAVING ANY PERSONAL INTEREST, IN ANY INSTITUTE(S) OR STUDENT(S), CONNECTED WITH THE EXAMINATION, I SHALL INFORM NIELIT AND FORTHWITH NOT SERVE WITH THE SAID EXAMINATION.", fontBody, ticked);
        pt1.SpacingAfter = 8f;
        cell.AddElement(pt1);

        PdfPTable pt2 = UndertakingPoint("IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND.", fontBody, ticked);
        cell.AddElement(pt2);

        // Bold instruction just above the signature block
        Font fontTickBold = new Font(fontBody);
        fontTickBold.SetStyle(Font.BOLD);
        if (!ticked)
        {
            Paragraph pTick = new Paragraph("PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY.", fontTickBold);
            pTick.SpacingBefore = 8f;
            cell.AddElement(pTick);
        }

        tbl.AddCell(cell);
        doc.Add(tbl);

        // Signature box + Name / Place / Date
        PdfPTable tblSign = new PdfPTable(2);
        tblSign.WidthPercentage = 100;
        tblSign.SetWidths(new float[] { 17, 83 });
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
            cL.BorderColor = BorderGray;
            cL.VerticalAlignment = Element.ALIGN_MIDDLE;
            tblSign.AddCell(cL);

            PdfPCell cV = new PdfPCell(new Phrase(values[i], fontValue));
            cV.Padding = 5;
            cV.BorderColor = BorderGray;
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