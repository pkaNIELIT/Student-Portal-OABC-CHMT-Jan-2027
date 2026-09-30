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
        //if (Session["kxyz"] == null || Request.Cookies["kxyz"] == null ||
        //    Session["kxyz"].ToString() != Request.Cookies["kxyz"].Value)
        //{
        //    Response.Redirect("~/e_loginform.aspx", false);
        //    return;
        //}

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

        Document doc = new Document(PageSize.A4, 36, 36, 45, 36);
        PdfWriter.GetInstance(doc, Response.OutputStream);
        doc.Open();

        Font fontTitle = new Font(Font.FontFamily.HELVETICA, 13, Font.BOLD);
        Font fontSubtitle = new Font(Font.FontFamily.HELVETICA, 10, Font.BOLD);
        Font fontSectionHeader = new Font(Font.FontFamily.HELVETICA, 10, Font.BOLD, BaseColor.WHITE);
        Font fontLabel = new Font(Font.FontFamily.HELVETICA, 9, Font.BOLD);
        Font fontValue = new Font(Font.FontFamily.HELVETICA, 9, Font.NORMAL);
        Font fontAnnexure = new Font(Font.FontFamily.HELVETICA, 9, Font.BOLD);

        BaseColor navy = new BaseColor(0, 51, 102);
        BaseColor lightGray = new BaseColor(242, 242, 242);

        Paragraph pAnnexure = new Paragraph("ANNEXURE 13", fontAnnexure);
        pAnnexure.Alignment = Element.ALIGN_RIGHT;
        doc.Add(pAnnexure);

        Paragraph pTitle = new Paragraph("PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)", fontTitle);
        pTitle.Alignment = Element.ALIGN_CENTER;
        pTitle.SpacingBefore = 6;
        doc.Add(pTitle);

        Paragraph pSubtitle = new Paragraph("NIELIT O/A (IT) LEVEL & CHMT - O LEVEL EXAMINATION", fontSubtitle);
        pSubtitle.Alignment = Element.ALIGN_CENTER;
        pSubtitle.SpacingAfter = 12;
        doc.Add(pSubtitle);

        AddSectionRow(doc, "CITY NAME & CENTRE CODE:", V(row, "city_name_centre_code"), fontLabel, fontValue);

        AddFullWidthTable(doc, new string[,] {
            { "1. NAME OF THE EXAMINATION SUPERINTENDENT (IN CAPITAL LETTERS):", V(row, "es_name").ToUpper() }
        }, fontLabel, fontValue);
        AddNote(doc, "(Examination Superintendent should be head or nominated / designated by the head of the organization / institute)");

        AddSectionRow(doc, "2. DESIGNATION:", V(row, "es_designation"), fontLabel, fontValue);
        AddSectionRow(doc, "3. NAME OF IDENTITY CARD AND MOBILE NUMBER OF ES:",
            Combine(V(row, "es_id_card_name"), V(row, "es_mobile")), fontLabel, fontValue);
        AddSectionRow(doc, "4. NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE:", V(row, "nielit_rc_name_comm"), fontLabel, fontValue);

        AddFullWidthTable(doc, new string[,] {
            { "5. ADDRESS FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (COMPLETE ADDRESS):",
              Combine(V(row, "comm_address1"), V(row, "comm_address2")) }
        }, fontLabel, fontValue);


        AddSectionRow(doc, "NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE:", V(row, "nielit_rc_name_comm_repeat"), fontLabel, fontValue);

        string statusText = V(row, "venue_status");
        if (statusText == "Others" && V(row, "venue_status_others_spec") != "")
            statusText += " (" + V(row, "venue_status_others_spec") + ")";
        AddSectionRow(doc, "STATUS OF VENUE: Govt. / Semi-Govt. / Aided / Autonomous Body / Private / Others:", statusText, fontLabel, fontValue);


        AddSectionRow(doc, "ADDRESS1:", V(row, "comm_addr1_extra"), fontLabel, fontValue);
        AddSectionRow(doc, "ADDRESS2:", V(row, "comm_addr2_extra"), fontLabel, fontValue);

        AddCityStateRow(doc, V(row, "comm_city"), V(row, "comm_state"), V(row, "comm_pincode"), fontLabel, fontValue);

        AddFullWidthTable(doc, new string[,] {
            { "6. COMPLETE ADDRESS OF VENUE (WITH ORGANIZATION NAME), WHERE THE EXAMINATION WOULD BE HELD ALONG WITH A PERMANENT LAND MARK (IF ANY)",
              Combine(V(row, "venue_org_name"), V(row, "venue_address1"), V(row, "venue_address2"), V(row, "venue_landmark")) }
        }, fontLabel, fontValue);

        AddSectionRow(doc, "NAME OF NIELIT REGIONAL CENTRE/SCHOOL/COLLEGE/INSTITUTE", V(row, "nielit_rc_name_venue"), fontLabel, fontValue);
        AddSectionRow(doc, "ADDRESS1:", V(row, "venue_addr1_repeat"), fontLabel, fontValue);
        AddSectionRow(doc, "ADDRESS2:", V(row, "venue_addr2_repeat"), fontLabel, fontValue);
        AddCityStateRow(doc, V(row, "venue_city"), V(row, "venue_state"), V(row, "venue_pincode"), fontLabel, fontValue);

        AddSubSectionHeader(doc, "7. TELEPHONE NUMBERS (WITH STD CODE):", navy, fontSectionHeader);
        AddSectionRow(doc, "OFFICE:", V(row, "tel_office"), fontLabel, fontValue);
        AddSectionRow(doc, "MOBILE:", V(row, "tel_mobile"), fontLabel, fontValue);
        AddSectionRow(doc, "ALTERNATE MOBILE:", V(row, "tel_alt_mobile"), fontLabel, fontValue);
        AddSectionRow(doc, "EMAIL:", V(row, "tel_email"), fontLabel, fontValue);
        AddSectionRow(doc, "ALTERNATE EMAIL:", V(row, "tel_alt_email"), fontLabel, fontValue);

        AddFullWidthTable(doc, new string[,] {
            { "8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", V(row, "dm_office_address") }
        }, fontLabel, fontValue);


        AddCityStateRow(doc, V(row, "dm_city"), V(row, "dm_state"), V(row, "dm_pincode"), fontLabel, fontValue);


        // Point 9 - Police Station
        AddSubSectionHeader(doc, "9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddFullWidthTable(doc, new string[,] {
    { "ADDRESS:", V(row, "police_address") }
}, fontLabel, fontValue);
        AddCityStateRow(doc, V(row, "police_city"), V(row, "police_state"), V(row, "police_pincode"), fontLabel, fontValue);
        AddSectionRow(doc, "CONTACT NUMBER:", V(row, "police_contact"), fontLabel, fontValue);
        AddSectionRow(doc, "EMAIL ID:", V(row, "police_email"), fontLabel, fontValue);

        // Point 10 - Post Office
        AddSubSectionHeader(doc, "10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
        AddSectionRow(doc, "BOOKING OFFICE:", V(row, "post_office_booking"), fontLabel, fontValue);


     



        AddSectionRow(doc, "TELEPHONE NO. (LANDLINE):", V(row, "landline_no"), fontLabel, fontValue);
        AddFullWidthTable(doc, new string[,] {
            { "ADDRESS:", V(row, "top_address") }
        }, fontLabel, fontValue);
        AddCityStateRow(doc, V(row, "top_city"), V(row, "top_state"), V(row, "top_pincode"), fontLabel, fontValue);

        AddFullWidthTable(doc, new string[,] {
            { "11.: IN CASE WHERE THE EXAMINATION SUPERINTENDENT DOES NOT BELONG TO THE SAME ORGANIZATION / INSTITUTE, WHERE EXAMINATION ARE TO BE CONDUCTED, THEN A PERMISSION LETTER OR A NO OBJECTION CERTIFICATE (NOC) MUST BE OBTAINED FROM THE COMPETENT AUTHORITY OF THE ORGANIZATION/ INSTITUTE WHERE EXAMINATION WILL BE SCHEDULED. IN THAT CASE, ADVANCE AMOUNT AND FINAL SETTLEMENT SHALL BE DONE WITH BANK DETAILS OF EXAM. SUPERINTENDENT WHOSE BANK DETAILS ARE TO BE MENTIONED BELOW AT POINT 11, HOWEVER PAYMENT IN RESPECT OF CENTRE CHARGES WILL BE SETTLED IN FAVOR OF EXAM. CENTRE ACCOUNT ONLY AND THEREFORE BANK DETAILS OF EXAM. CENTRE IS TO BE FURNISHED IN CLAIM FORM WHILE SUBMITTING THE FINAL CLAIM AFTER CONDUCT OF THE EXAMINATION.", "" }
        }, fontLabel, fontValue, true);

        AddSubSectionHeader(doc, "12. PROVIDE COMPLETE DETAILS FOR ELECTRONIC TRANSFER OF FUND (CORE BANKING SYSTEM) ALONG WITH A COPY OF CANCELLED CHEQUE OR COPY OF PASSBOOK OF EXAMINATION SUPERINTENDENT (ES).", navy, fontSectionHeader);
        AddSectionRow(doc, "(I) NAME OF THE A/C HOLDER", V(row, "bank_ac_holder_name"), fontLabel, fontValue);
        AddSectionRow(doc, "(II) PAN CARD NUMBER", V(row, "bank_pan_number"), fontLabel, fontValue);
        AddSectionRow(doc, "(II) ACCOUNT TYPE (SB / CURRENT)", V(row, "bank_account_type"), fontLabel, fontValue);
        AddSectionRow(doc, "(III) ACCOUNT NUMBER", V(row, "bank_account_number"), fontLabel, fontValue);
        AddSectionRow(doc, "(IV) NAME OF THE BANK", V(row, "bank_name"), fontLabel, fontValue);
        AddSectionRow(doc, "(V) BRANCH NAME", V(row, "bank_branch_name"), fontLabel, fontValue);
        AddSectionRow(doc, "(VI) IFSC CODE", V(row, "bank_ifsc_code"), fontLabel, fontValue);

        AddSubSectionHeader(doc, "13. NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT.", navy, fontSectionHeader);
        AddTwoColRow(doc, "NAME", V(row, "aes_name"), "MOBILE", V(row, "aes_mobile"), fontLabel, fontValue);
        AddTwoColRow(doc, "DESIGNATION", V(row, "aes_designation"), "EMAIL", V(row, "aes_email"), fontLabel, fontValue);
        AddSectionRow(doc, "ID CARD NAME & NUMBER", V(row, "aes_id_card_name_number"), fontLabel, fontValue);

        AddSubSectionHeader(doc, "14. MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY).", navy, fontSectionHeader);
        AddDayTable(doc, row, fontLabel, fontValue, lightGray);
        AddUndertakingSection(doc, row, navy, fontSectionHeader, fontLabel, fontValue);

        doc.Close();
        Response.Flush();
        Response.End();
    }

    private string V(DataRow row, string colName)
    {
        if (row.Table.Columns.Contains(colName) && row[colName] != DBNull.Value)
            return row[colName].ToString().Trim();
        return "";
    }

    private string Combine(params string[] parts)
    {
        List<string> nonEmpty = new List<string>();
        foreach (string p in parts)
        {
            if (!string.IsNullOrWhiteSpace(p))
                nonEmpty.Add(p);
        }
        return string.Join(", ", nonEmpty.ToArray());
    }

    private void AddSubSectionHeader(Document doc, string text, BaseColor bg, Font font)
    {
        PdfPTable tbl = new PdfPTable(1);
        tbl.WidthPercentage = 100;
        tbl.SpacingBefore = 6;
        PdfPCell cell = new PdfPCell(new Phrase(text, font));
        cell.BackgroundColor = bg;
        cell.Padding = 5;
        cell.Border = Rectangle.NO_BORDER;
        tbl.AddCell(cell);
        doc.Add(tbl);
    }

    private void AddSectionRow(Document doc, string label, string value, Font fontLabel, Font fontValue)
    {
        PdfPTable tbl = new PdfPTable(2);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 30, 70 });

        PdfPCell cellLabel = new PdfPCell(new Phrase(label, fontLabel));
        cellLabel.BackgroundColor = new BaseColor(242, 242, 242);
        cellLabel.Padding = 5;
        tbl.AddCell(cellLabel);

        PdfPCell cellValue = new PdfPCell(new Phrase(value, fontValue));
        cellValue.Padding = 5;
        tbl.AddCell(cellValue);

        doc.Add(tbl);
    }

    private void AddTwoColRow(Document doc, string label1, string value1, string label2, string value2, Font fontLabel, Font fontValue)
    {
        PdfPTable tbl = new PdfPTable(4);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 20, 30, 20, 30 });

        PdfPCell c1 = new PdfPCell(new Phrase(label1, fontLabel)); c1.BackgroundColor = new BaseColor(242, 242, 242); c1.Padding = 5;
        PdfPCell c2 = new PdfPCell(new Phrase(value1, fontValue)); c2.Padding = 5;
        PdfPCell c3 = new PdfPCell(new Phrase(label2, fontLabel)); c3.BackgroundColor = new BaseColor(242, 242, 242); c3.Padding = 5;
        PdfPCell c4 = new PdfPCell(new Phrase(value2, fontValue)); c4.Padding = 5;

        tbl.AddCell(c1); tbl.AddCell(c2); tbl.AddCell(c3); tbl.AddCell(c4);
        doc.Add(tbl);
    }

    private void AddCityStateRow(Document doc, string city, string state, string pincode, Font fontLabel, Font fontValue)
    {
        PdfPTable tbl = new PdfPTable(6);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 12, 28, 12, 28, 12, 8 });

        tbl.AddCell(MakeCell("CITY:", fontLabel, true));
        tbl.AddCell(MakeCell(city, fontValue, false));
        tbl.AddCell(MakeCell("STATE:", fontLabel, true));
        tbl.AddCell(MakeCell(state, fontValue, false));
        tbl.AddCell(MakeCell("PINCODE:", fontLabel, true));
        tbl.AddCell(MakeCell(pincode, fontValue, false));

        doc.Add(tbl);
    }

    private PdfPCell MakeCell(string text, Font font, bool isLabel)
    {
        PdfPCell cell = new PdfPCell(new Phrase(text, font));
        cell.Padding = 5;
        if (isLabel) cell.BackgroundColor = new BaseColor(242, 242, 242);
        return cell;
    }

    private void AddFullWidthTable(Document doc, string[,] rows, Font fontLabel, Font fontValue, bool labelOnly = false)
    {
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            PdfPTable tbl = new PdfPTable(1);
            tbl.WidthPercentage = 100;

            PdfPCell cellLabel = new PdfPCell(new Phrase(rows[i, 0], fontLabel));
            cellLabel.Padding = 5;
            tbl.AddCell(cellLabel);

            if (!labelOnly && rows[i, 1] != "")
            {
                PdfPCell cellValue = new PdfPCell(new Phrase(rows[i, 1], fontValue));
                cellValue.Padding = 5;
                cellValue.Border = Rectangle.NO_BORDER;
                tbl.AddCell(cellValue);
            }

            doc.Add(tbl);
        }
    }

    private void AddNote(Document doc, string text)
    {
        Font fontNote = new Font(Font.FontFamily.HELVETICA, 7, Font.ITALIC);
        Paragraph p = new Paragraph(text, fontNote);
        p.SpacingAfter = 4;
        doc.Add(p);
    }

    private void AddUndertakingSection(Document doc, DataRow row, BaseColor bg, Font fontSectionHeader, Font fontLabel, Font fontValue)
    {
        AddSubSectionHeader(doc, "15. UNDERTAKING", bg, fontSectionHeader);

        BaseFont baseFont = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
        Font fontBullet = new Font(baseFont, 9, Font.NORMAL);
        string bulletChar = ((char)149).ToString();

        PdfPTable tblOuter = new PdfPTable(1);
        tblOuter.WidthPercentage = 100;
        tblOuter.KeepTogether = false;

        PdfPCell cellOuter = new PdfPCell();
        cellOuter.Padding = 8;
        cellOuter.BorderColor = BaseColor.BLACK;

        Paragraph p1 = new Paragraph(bulletChar + " I do not have any personal interest in any institute(s) or student(s) connected with NIELIT examinations to be held in January/July 2026 Examination cycle. In the event of having any personal interest, in any institute(s) or student(s), connected with the examination, I shall inform NIELIT and forthwith not serve with the said Examination.", fontBullet);
        p1.SpacingAfter = 6;
        p1.Alignment = Element.ALIGN_JUSTIFIED;
        cellOuter.AddElement(p1);

        Paragraph p2 = new Paragraph(bulletChar + " In case, any event of unfair means as indicated in the SOP for the conduct of Theory examinations took place at my institute, the penalties as mentioned in the SOP may be imposed on the institute. Also, if any staff of Examination Centre is found indulged in malpractices/irregularities at Examination Centre directly/indirectly during examination, I undertake that I shall refund the entire Advance Amount and accept the penalty as decided by NIELIT without fail. NIELIT shall have full right to initiate action as deemed fit under law of land.", fontBullet);
        p2.Alignment = Element.ALIGN_JUSTIFIED;
        cellOuter.AddElement(p2);

        tblOuter.AddCell(cellOuter);
        doc.Add(tblOuter);

        PdfPTable tblSign = new PdfPTable(2);
        tblSign.WidthPercentage = 100;
        tblSign.SetWidths(new float[] { 20, 80 });
        tblSign.KeepTogether = true;
        tblSign.SpacingBefore = 0;

        // You need to pass the DataRow into AddUndertakingSection – see note below
        string[] labels = { "SIGNATURE", "NAME", "PLACE", "DATE" };
        string[] values = { "", V(row, "undertaking_name"), V(row, "undertaking_place"), V(row, "undertaking_date") };

        for (int i = 0; i < labels.Length; i++)
        {
            PdfPCell cLabel = new PdfPCell(new Phrase(labels[i], fontLabel));
            cLabel.BackgroundColor = new BaseColor(242, 242, 242);
            cLabel.Padding = 6;
            cLabel.MinimumHeight = 24;
            cLabel.VerticalAlignment = Element.ALIGN_MIDDLE;
            tblSign.AddCell(cLabel);

            PdfPCell cVal = new PdfPCell(new Phrase(values[i], fontValue));
            cVal.Padding = 6;
            cVal.MinimumHeight = 24;
            tblSign.AddCell(cVal);
        }

        doc.Add(tblSign);

        Font fontNoteBold = new Font(Font.FontFamily.HELVETICA, 9, Font.BOLD);
        Paragraph pNote = new Paragraph("NOTE: It is Mandatory to fill each column of Acceptance Proforma.", fontNoteBold);
        pNote.SpacingBefore = 6;
        doc.Add(pNote);
    }

    private void AddDayTable(Document doc, DataRow row, Font fontLabel, Font fontValue, BaseColor bg)
    {
        PdfPTable tbl = new PdfPTable(11);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 14, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f, 8.6f });

        PdfPCell cSession = new PdfPCell(new Phrase("SESSION", fontLabel));
        cSession.Rowspan = 2;
        cSession.BackgroundColor = bg;
        cSession.Padding = 5;
        tbl.AddCell(cSession);

        for (int d = 1; d <= 5; d++)
        {
            PdfPCell cDay = new PdfPCell(new Phrase("DAY " + d, fontLabel));
            cDay.Colspan = 2;
            cDay.BackgroundColor = bg;
            cDay.Padding = 5;
            cDay.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(cDay);
        }

        for (int d = 1; d <= 5; d++)
        {
            PdfPCell cFn = new PdfPCell(new Phrase("FN", fontLabel));
            cFn.BackgroundColor = bg;
            cFn.Padding = 4;
            cFn.HorizontalAlignment = Element.ALIGN_CENTER;
            PdfPCell cAn = new PdfPCell(new Phrase("AN", fontLabel));
            cAn.BackgroundColor = bg;
            cAn.Padding = 4;
            cAn.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(cFn);
            tbl.AddCell(cAn);
        }

        PdfPCell cLabelBlank = new PdfPCell(new Phrase("", fontValue));
        cLabelBlank.Padding = 5;
        tbl.AddCell(cLabelBlank);

        string[] dayFields = { "day1_fn", "day1_an", "day2_fn", "day2_an", "day3_fn", "day3_an", "day4_fn", "day4_an", "day5_fn", "day5_an" };
        foreach (string fld in dayFields)
        {
            PdfPCell cVal = new PdfPCell(new Phrase(V(row, fld), fontValue));
            cVal.Padding = 5;
            cVal.HorizontalAlignment = Element.ALIGN_CENTER;
            tbl.AddCell(cVal);
        }

        doc.Add(tbl);
    }
}
