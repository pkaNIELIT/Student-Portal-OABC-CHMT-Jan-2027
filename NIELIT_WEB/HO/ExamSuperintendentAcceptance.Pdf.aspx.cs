using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Collections.Generic;
using System.IO;
using System.Web.UI.WebControls;
using iTextSharp.text;
using iTextSharp.text.pdf;

public partial class ExamSuperintendentAcceptance_Pdf : System.Web.UI.Page
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    // Section 14: true = both undertaking boxes are printed TICKED when the saved form has undertaking_accepted = 1
    // (the form cannot be submitted without accepting both points). false = boxes are printed empty and the line
    // "PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY." is added, to be ticked by hand after printing.
    private static readonly bool PrintUndertakingTicked = true;

    // The whole form has to fit in 2 A4 pages.
    private const int MaxPages = 2;

    // HINDI: true when the user chose HIN on ExamSuperintendentAcceptance.aspx (cookie "esLang" / ?lang=hi).
    // The page layout, the sections and the numbers stay exactly the same; only the fixed texts are printed in Hindi.
    private bool hindi = false;

    // ---- PDF spacing / font levels ----------------------------------------------------------------------
    // The PDF is built with level 0 (the normal look). If that needs MORE than 2 pages (for example a very long address),
    // it is built again with the next, slightly tighter level, until it fits in 2 pages.
    //   Pad      : space inside every table cell
    //   Leading  : line height as a multiple of the font size
    //   HdrPad   : space inside the blue section headers
    //   HdrGap   : space above each blue section header
    //   Font     : font size of labels / values
    //   NoteFont : font size of the NOTE (section 11) and of the undertaking text
    //   NoteLead : line height of the NOTE text
    //   UGap     : space between the two undertaking points
    //   MarginT / MarginB : top / bottom page margin
    //   SigScale : height of the SIGNATURE / NAME / PLACE / DATE boxes (1 = 89 pt in total)
    private class Level
    {
        public float Pad, Leading, HdrPad, HdrGap, Font, NoteFont, NoteLead, UGap, MarginT, MarginB, SigScale;
        public Level(float pad, float leading, float hdrPad, float hdrGap, float font, float noteFont,
                     float noteLead, float ugap, float mt, float mb, float sig)
        {
            Pad = pad; Leading = leading; HdrPad = hdrPad; HdrGap = hdrGap; Font = font; NoteFont = noteFont;
            NoteLead = noteLead; UGap = ugap; MarginT = mt; MarginB = mb; SigScale = sig;
        }
    }

    private static readonly Level[] Levels = new Level[]
    {
        new Level(2.0f, 1.15f, 2.5f, 3.0f, 8.0f, 7.0f, 1.60f, 1.5f, 28f, 25f, 1.00f),
        new Level(1.6f, 1.12f, 2.0f, 2.5f, 7.6f, 6.8f, 1.45f, 1.2f, 24f, 20f, 0.90f),
        new Level(1.2f, 1.10f, 1.6f, 2.0f, 7.2f, 6.5f, 1.35f, 1.0f, 20f, 16f, 0.80f),
        new Level(0.8f, 1.08f, 1.2f, 1.5f, 6.8f, 6.2f, 1.30f, 0.8f, 16f, 12f, 0.70f)
    };

    // values of the level that is being built right now
    private Level L = Levels[0];

    // ---- BLANK FORM (?mode=blank) ------------------------------------------------------
    // Same layout as the filled PDF, but every box is empty (taller, to write in by hand).
    // Undertaking boxes are printed empty (tick by hand).
    private bool blankMode = false;
    // minimum height of a box per level (pt). Last level = 0 = natural height, so the form always fits in 2 pages.
    private static readonly float[] BlankRowHeights = new float[] { 15f, 14f, 13f, 0f };

    private float MinH
    {
        get { return blankMode ? BlankRowHeights[Array.IndexOf(Levels, L)] : 0f; }
    }

    private void ApplyBlankHeight(PdfPCell c, float extra)
    {
        if (!blankMode) return;
        c.MinimumHeight = MinH + extra;
        c.VerticalAlignment = Element.ALIGN_MIDDLE;
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        Response.AddHeader("X-Content-Type-Options", "nosniff");
        Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
        Response.Cache.SetNoStore();

        // ENG / HIN (needs a Devanagari font on the server - see HindiFamily(); without one the PDF stays English)
        hindi = ExamAcceptanceHindi.IsHindi(Request) && HindiFamily() != null;

        // BLANK FORM: ?mode=blank - completely empty form, no data and no acceptance id needed.
        if (string.Equals(Request.QueryString["mode"], "blank", StringComparison.OrdinalIgnoreCase))
        {
            GenerateBlankPdf();
            return;
        }

        // The id in the address is an encrypted token (a plain number is not accepted).
        int acceptanceId = 0;
        string token = Request.QueryString["id"];
        if (!string.IsNullOrEmpty(token) && token.Length <= 300)
        {
            try { int.TryParse(EncryptDecrypt.DecryptString(token), out acceptanceId); }
            catch { acceptanceId = 0; }
        }

        if (acceptanceId <= 0 || !MayOpen(acceptanceId))
        {
            Response.StatusCode = 403;
            Response.Write("You are not allowed to open this PDF. Please open your consent link again and verify the OTP.");
            Response.End();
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

    // Allowed: (1) the ES / RC who passed the OTP check for the venue of this form, or
    //          (2) a logged-in Regional Centre user who got the grant from RC_ExamCentreDashboard
    //              (that page checks that the venue belongs to the RC before it sets the grant).
    private bool MayOpen(int acceptanceId)
    {
        if (Session["PdfGrant_" + acceptanceId] != null) return true;

        object verified = Session["VerifiedVenueId"];
        if (verified == null) return false;

        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand("SELECT venue_id FROM dbo.Venue_ES_Acceptance WHERE ID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", acceptanceId);
                conn.Open();
                object o = cmd.ExecuteScalar();
                return o != null && o != DBNull.Value && o.ToString() == verified.ToString();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance_Pdf MayOpen: " + ex);
            return false;
        }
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
        string acceptanceId = System.Web.HttpUtility.UrlEncode(EncryptDecrypt.EncryptString(e.CommandArgument.ToString()));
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
    // in the SAME order and with the SAME numbers, so the printed page looks like the screen the user filled in.
    //   1-2 City / Centre code | 3 NIELIT RC | 4 ES | 5 AES | 6 Dispatch address | 7 Venue | 8 District Magistrate |
    //   9 Police Station | 10 Post Office | 11 Note | 12 Bank | 13 Capacity | 14 Undertaking
    // =====================================================================================================
    private void GeneratePdf(DataRow row)
    {
        string mode = Request.QueryString["mode"];
        string dispositionType = (mode == "download") ? "attachment" : "inline";

        // Build in memory first, so the number of pages can be checked (2 pages maximum) before anything is sent.
        byte[] pdf = null;
        for (int i = 0; i < Levels.Length; i++)
        {
            L = Levels[i];
            pdf = BuildPdf(row);
            if (CountPages(pdf) <= MaxPages) break;
        }

        Response.Clear();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition",
            dispositionType + "; filename=Annexure13_ExamSuperintendentAcceptance_" + row["acceptance_id"] + ".pdf");
        Response.AddHeader("Content-Length", pdf.Length.ToString());
        Response.Buffer = true;
        Response.BinaryWrite(pdf);
        Response.Flush();
        Response.End();
    }

    // =====================================================================================================
    // BLANK FORM
    // Link on ExamSuperintendentAcceptance.aspx: ExamSuperintendentAcceptance_Pdf.aspx?mode=blank
    // A completely EMPTY Annexure 13 (nothing is prefilled, no database lookup): same layout as the filled PDF,
    // boxes are taller to write in by hand, undertaking boxes are empty (tick by hand).
    // =====================================================================================================
    private void GenerateBlankPdf()
    {
        // one row with no columns of the form -> V() returns "" for every field, so every box prints empty
        DataTable dt = new DataTable();
        dt.Columns.Add("blank", typeof(string));
        DataRow row = dt.NewRow();
        dt.Rows.Add(row);

        blankMode = true;
        byte[] pdf = null;
        for (int i = 0; i < Levels.Length; i++)
        {
            L = Levels[i];
            pdf = BuildPdf(row);
            if (CountPages(pdf) <= MaxPages) break;
        }

        Response.Clear();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", "attachment; filename=Annexure13_ExamSuperintendentAcceptance_BlankForm.pdf");
        Response.AddHeader("Content-Length", pdf.Length.ToString());
        Response.Buffer = true;
        Response.BinaryWrite(pdf);
        Response.Flush();
        Response.End();
    }

    private int CountPages(byte[] pdf)
    {
        PdfReader r = null;
        try { r = new PdfReader(pdf); return r.NumberOfPages; }
        finally { if (r != null) r.Close(); }
    }

    private byte[] BuildPdf(DataRow row)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            Document doc = new Document(PageSize.A4, 30, 30, L.MarginT, L.MarginB);
            PdfWriter.GetInstance(doc, ms);
            doc.Open();

            Font fontTitle = new Font(Font.FontFamily.HELVETICA, L.Font + 3, Font.BOLD);
            Font fontSubtitle = new Font(Font.FontFamily.HELVETICA, L.Font + 1, Font.BOLD);
            Font fontSectionHeader = new Font(Font.FontFamily.HELVETICA, L.Font, Font.BOLD, BaseColor.WHITE);
            Font fontLabel = new Font(Font.FontFamily.HELVETICA, L.Font, Font.BOLD);
            Font fontValue = new Font(Font.FontFamily.HELVETICA, L.Font, Font.NORMAL);
            Font fontAnnexure = new Font(Font.FontFamily.HELVETICA, L.Font, Font.BOLD);
            Font fontSmall = new Font(Font.FontFamily.HELVETICA, L.NoteFont, Font.NORMAL);

            BaseColor navy = new BaseColor(0, 51, 102);
            BaseColor lightGray = new BaseColor(242, 242, 242);
            BaseColor noteBg = new BaseColor(255, 253, 231);

            // ===== TITLE =====
            AddLine(doc, "ANNEXURE 13", fontAnnexure, Element.ALIGN_RIGHT, 0f, 0f);
            AddLine(doc, "PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)", fontTitle, Element.ALIGN_CENTER, 2f, 0f);
            AddLine(doc, "NIELIT O | A | B | C & CHMT - O LEVEL EXAMINATION", fontSubtitle, Element.ALIGN_CENTER, 0f, 5f);

            // ===== 1-2. CITY NAME & CENTRE CODE (2 separate fields on the form; stored together as "CITY - CODE") =====
            string cityName, centreCode;
            SplitLast(V(row, "city_name_centre_code"), out cityName, out centreCode);
            AddBlueHeader(doc, "1-2. CITY NAME & CENTRE CODE", navy, fontSectionHeader);
            AddRow(doc, "1. CITY NAME", cityName, fontLabel, fontValue, lightGray);
            AddRow(doc, "2. CENTRE CODE", centreCode, fontLabel, fontValue, lightGray);

            // ===== 3. NIELIT REGIONAL CENTRE =====
            AddBlueHeader(doc, "3. NAME OF NIELIT REGIONAL CENTRE", navy, fontSectionHeader);
            AddRow(doc, "3.1. NAME OF NIELIT REGIONAL CENTRE", V(row, "nielit_rc_name"), fontLabel, fontValue, lightGray);

            // ===== 4. ES DETAILS =====
            AddBlueHeader(doc, "4. EXAMINATION SUPERINTENDENT (ES) DETAILS", navy, fontSectionHeader);
            string esNameShown = V(row, "es_name");                       // typed by the user
            if (esNameShown == "") esNameShown = V(row, "es_master_name"); // older forms: name from the venue record
            AddRow(doc, "4.1. NAME OF EXAMINATION SUPERINTENDENT (ES)", esNameShown, fontLabel, fontValue, lightGray);
            AddRow(doc, "4.2. DESIGNATION OF ES", V(row, "es_designation"), fontLabel, fontValue, lightGray);
            string esIdName, esIdNo;
            SplitLast(V(row, "es_id_card_name_number"), out esIdName, out esIdNo);
            AddRow(doc, "4.3. NAME AND NUMBER OF ES IDENTITY CARD",
                Lines(Tag("ID CARD NAME", esIdName), Tag("ID CARD NUMBER", esIdNo)), fontLabel, fontValue, lightGray);
            AddRow(doc, "4.4. MOBILE OF ES", V(row, "es_mobile"), fontLabel, fontValue, lightGray);
            AddRow(doc, "4.5. ALTERNATE MOBILE OF ES", V(row, "es_alt_mobile"), fontLabel, fontValue, lightGray);
            AddRow(doc, "4.6. WHATSAPP NUMBER OF ES", V(row, "es_whatsapp"), fontLabel, fontValue, lightGray);
            AddRow(doc, "4.7. EMAIL OF ES", V(row, "es_email"), fontLabel, fontValue, lightGray);
            AddRow(doc, "4.8. ALTERNATE EMAIL OF ES", V(row, "es_alt_email"), fontLabel, fontValue, lightGray);

            // ===== 5. AES =====
            AddBlueHeader(doc, "5. NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT.", navy, fontSectionHeader);
            AddRow(doc, "5.1. NAME OF AES", V(row, "aes_name"), fontLabel, fontValue, lightGray);
            AddRow(doc, "5.2. DESIGNATION OF AES", V(row, "aes_designation"), fontLabel, fontValue, lightGray);
            string aesIdName, aesIdNo;
            SplitLast(V(row, "aes_id_card_name_number"), out aesIdName, out aesIdNo);
            AddRow(doc, "5.3. ID CARD NAME AND ID CARD NUMBER OF AES",
                Lines(Tag("ID CARD NAME", aesIdName), Tag("ID CARD NUMBER", aesIdNo)), fontLabel, fontValue, lightGray);
            AddRow(doc, "5.4. MOBILE OF AES", V(row, "aes_mobile"), fontLabel, fontValue, lightGray);
            AddRow(doc, "5.5. ALTERNATE MOBILE OF AES", V(row, "aes_alt_mobile"), fontLabel, fontValue, lightGray);
            AddRow(doc, "5.6. WHATSAPP NUMBER OF AES", V(row, "aes_whatsapp"), fontLabel, fontValue, lightGray);
            AddRow(doc, "5.7. EMAIL OF AES", V(row, "aes_email"), fontLabel, fontValue, lightGray);
            AddRow(doc, "5.8. ALTERNATE EMAIL OF AES", V(row, "aes_alt_email"), fontLabel, fontValue, lightGray);

            // ===== 6. COMMUNICATION / DISPATCH ADDRESS =====
            AddBlueHeader(doc, "6. FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (PERMANENT DETAILS)", navy, fontSectionHeader);
            AddRow(doc, "6.1. NAME TO ES", V(row, "dispatch_contact_person"), fontLabel, fontValue, lightGray);
            AddRow(doc, "6.2. DESIGNATION", V(row, "dispatch_designation"), fontLabel, fontValue, lightGray);
            AddRow(doc, "6.3. EXAM CENTER NAME", V(row, "dispatch_exam_center_name"), fontLabel, fontValue, lightGray);
            AddRow(doc, "6.4. CONTACT NUMBER", V(row, "dispatch_contact_number"), fontLabel, fontValue, lightGray);
            AddRow(doc, "6.5. EMAIL ID", V(row, "dispatch_email"), fontLabel, fontValue, lightGray);
            AddRow(doc, "6.6. ADDRESS LINE 1", V(row, "dispatch_address1"), fontLabel, fontValue, lightGray);
            AddRow(doc, "6.7. ADDRESS LINE 2", V(row, "dispatch_address2"), fontLabel, fontValue, lightGray);
            AddRow(doc, "6.8. PERMANENT LAND MARK", V(row, "dispatch_landmark"), fontLabel, fontValue, lightGray);
            string statusText = V(row, "dispatch_venue_status");
            string statusShown = Tx(statusText);
            if (statusText == "Others" && !string.IsNullOrEmpty(V(row, "dispatch_venue_status_others")))
                statusShown += " (" + V(row, "dispatch_venue_status_others") + ")";
            AddRow(doc, "6.9. STATUS OF VENUE", statusShown, fontLabel, fontValue, lightGray);
            AddGeo(doc, "6.10.", V(row, "dispatch_city"), V(row, "dispatch_state"), V(row, "dispatch_district"), V(row, "dispatch_pincode"), fontLabel, fontValue, lightGray);

            // ===== 7. VENUE WHERE THE EXAMINATION WOULD BE HELD =====
            AddBlueHeader(doc, "7. DETAILS OF VENUE WHERE THE EXAMINATION WOULD BE HELD (PERMANENT DETAILS)", navy, fontSectionHeader);
            AddRow(doc, "7.1. NAME OF CONTACT PERSON", V(row, "venue_contact_person"), fontLabel, fontValue, lightGray);
            AddRow(doc, "7.2. DESIGNATION", V(row, "venue_designation"), fontLabel, fontValue, lightGray);
            AddRow(doc, "7.3. EXAM CENTER NAME", V(row, "venue_exam_center_name"), fontLabel, fontValue, lightGray);
            AddRow(doc, "7.4. CONTACT NUMBER", V(row, "venue_contact_number"), fontLabel, fontValue, lightGray);
            AddRow(doc, "7.5. EMAIL ID", V(row, "venue_email"), fontLabel, fontValue, lightGray);
            AddRow(doc, "7.6. ADDRESS LINE 1", V(row, "venue_address1"), fontLabel, fontValue, lightGray);
            AddRow(doc, "7.7. ADDRESS LINE 2", V(row, "venue_address2"), fontLabel, fontValue, lightGray);
            AddRow(doc, "7.8. PERMANENT LAND MARK", V(row, "venue_landmark"), fontLabel, fontValue, lightGray);
            AddGeo(doc, "7.9.", V(row, "venue_city"), V(row, "venue_state"), V(row, "venue_district"), V(row, "venue_pincode"), fontLabel, fontValue, lightGray);

            // ===== 8. DISTRICT MAGISTRATE =====
            AddBlueHeader(doc, "8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
            AddRow(doc, "8.1. NAME OF DISTRICT MAGISTRATE", V(row, "dm_contact_person"), fontLabel, fontValue, lightGray);
            AddRow(doc, "8.2. CONTACT NUMBER", V(row, "dm_contact_number"), fontLabel, fontValue, lightGray);
            AddRow(doc, "8.3. EMAIL ID", V(row, "dm_email"), fontLabel, fontValue, lightGray);
            AddRow(doc, "8.4. ADDRESS LINE 1", V(row, "dm_address1"), fontLabel, fontValue, lightGray);
            AddRow(doc, "8.5. ADDRESS LINE 2", V(row, "dm_address2"), fontLabel, fontValue, lightGray);
            AddGeo(doc, "8.6.", V(row, "dm_city"), V(row, "dm_state"), V(row, "dm_district"), V(row, "dm_pincode"), fontLabel, fontValue, lightGray);

            // ===== 9. POLICE STATION =====
            AddBlueHeader(doc, "9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
            AddRow(doc, "9.1. NAME OF CONTACT PERSON", V(row, "police_contact_person"), fontLabel, fontValue, lightGray);
            AddRow(doc, "9.2. CONTACT NUMBER", V(row, "police_contact_number"), fontLabel, fontValue, lightGray);
            AddRow(doc, "9.3. EMAIL ID", V(row, "police_email"), fontLabel, fontValue, lightGray);
            AddRow(doc, "9.4. ADDRESS LINE 1", V(row, "police_address1"), fontLabel, fontValue, lightGray);
            AddRow(doc, "9.5. ADDRESS LINE 2", V(row, "police_address2"), fontLabel, fontValue, lightGray);
            AddGeo(doc, "9.6.", V(row, "police_city"), V(row, "police_state"), V(row, "police_district"), V(row, "police_pincode"), fontLabel, fontValue, lightGray);

            // ===== 10. POST OFFICE =====
            AddBlueHeader(doc, "10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS", navy, fontSectionHeader);
            AddRow(doc, "10.1. NAME OF CONTACT PERSON", V(row, "po_contact_person"), fontLabel, fontValue, lightGray);
            AddRow(doc, "10.2. BOOKING OFFICE", V(row, "po_booking_office"), fontLabel, fontValue, lightGray);
            AddRow(doc, "10.3. CONTACT NUMBER", V(row, "po_contact_number"), fontLabel, fontValue, lightGray);
            AddRow(doc, "10.4. TELEPHONE NO. (LANDLINE)", V(row, "po_landline_no"), fontLabel, fontValue, lightGray);
            AddRow(doc, "10.5. EMAIL ID", V(row, "po_email"), fontLabel, fontValue, lightGray);
            AddRow(doc, "10.6. ADDRESS LINE 1", V(row, "po_address1"), fontLabel, fontValue, lightGray);
            AddRow(doc, "10.7. ADDRESS LINE 2", V(row, "po_address2"), fontLabel, fontValue, lightGray);
            AddGeo(doc, "10.8.", V(row, "po_city"), V(row, "po_state"), V(row, "po_district"), V(row, "po_pincode"), fontLabel, fontValue, lightGray);

            // ===== 11. NOTE =====
            AddBlueHeader(doc, "11. NOTE", navy, fontSectionHeader);
            PdfPTable tblNote = new PdfPTable(1);
            tblNote.WidthPercentage = 100;
            Font fontSmallBold = new Font(fontSmall);
            fontSmallBold.SetStyle(Font.BOLD);

            PdfPCell cellNote = new PdfPCell();
            const string note1 = "IN CASE WHERE THE EXAMINATION SUPERINTENDENT ";
            const string note2 = "DOES NOT BELONG TO THE SAME ORGANIZATION / INSTITUTE, ";
            const string note3 =
                "WHERE EXAMINATION ARE TO BE CONDUCTED, THEN A PERMISSION LETTER OR A NO OBJECTION CERTIFICATE (NOC) " +
                "MUST BE OBTAINED FROM THE COMPETENT AUTHORITY OF THE ORGANIZATION / INSTITUTE WHERE EXAMINATION " +
                "WILL BE SCHEDULED. " +
                "IN THAT CASE, ADVANCE AMOUNT AND FINAL SETTLEMENT SHALL BE DONE WITH BANK DETAILS OF EXAM. " +
                "SUPERINTENDENT WHOSE BANK DETAILS ARE TO BE MENTIONED AT POINT 12. " +
                "HOWEVER PAYMENT IN RESPECT OF CENTRE CHARGES WILL BE SETTLED IN FAVOR OF EXAM. CENTRE ACCOUNT ONLY " +
                "AND THEREFORE BANK DETAILS OF EXAM. CENTRE IS TO BE FURNISHED IN CLAIM FORM WHILE SUBMITTING THE " +
                "FINAL CLAIM AFTER CONDUCT OF THE EXAMINATION.";
            iTextSharp.text.Image noteImg = hindi
                ? HindiImg(Tx(note1) + " " + Tx(note2) + " " + Tx(note3), fontSmall, PageW - 12f)   // Hindi: one block (the bold part is not kept)
                : null;
            if (noteImg != null)
            {
                noteImg.Alignment = Element.ALIGN_LEFT;
                cellNote.AddElement(noteImg);
            }
            else
            {
                Paragraph nFull = new Paragraph();
                nFull.Add(new Chunk(note1, fontSmall));
                nFull.Add(new Chunk(note2, fontSmallBold));
                nFull.Add(new Chunk(note3, fontSmall));
                nFull.SetLeading(0f, L.NoteLead);
                cellNote.AddElement(nFull);
            }
            cellNote.Padding = 6;
            cellNote.BackgroundColor = noteBg;
            tblNote.AddCell(cellNote);
            doc.Add(tblNote);

            // ===== 12. BANK =====
            AddBlueHeader(doc, "12. PROVIDE COMPLETE DETAILS FOR ELECTRONIC TRANSFER OF FUND (CORE BANKING SYSTEM) ALONG WITH A COPY OF CANCELLED CHEQUE OR COPY OF PASSBOOK OF EXAMINATION SUPERINTENDENT (ES).", navy, fontSectionHeader);
            AddRow(doc, "12.1. NAME OF A/C HOLDER", V(row, "bank_ac_holder_name"), fontLabel, fontValue, lightGray);
            AddRow(doc, "12.2. PAN CARD NUMBER", V(row, "bank_pan_number"), fontLabel, fontValue, lightGray);
            AddRow(doc, "12.3. ACCOUNT TYPE (SB/CURRENT)", Tx(V(row, "bank_account_type")), fontLabel, fontValue, lightGray);
            AddRow(doc, "12.4. ACCOUNT NUMBER", V(row, "bank_account_number"), fontLabel, fontValue, lightGray);
            AddRow(doc, "12.5. NAME OF THE BANK", V(row, "bank_name"), fontLabel, fontValue, lightGray);
            AddRow(doc, "12.6. BRANCH NAME", V(row, "bank_branch_name"), fontLabel, fontValue, lightGray);
            AddRow(doc, "12.7. IFSC CODE", V(row, "bank_ifsc_code"), fontLabel, fontValue, lightGray);

            // ===== 13. CAPACITY =====
            AddBlueHeader(doc, "13. MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY)", navy, fontSectionHeader);
            AddCapacityTable(doc, row, fontLabel, fontValue, lightGray);

            // ===== 14. UNDERTAKING =====
            AddBlueHeader(doc, "14. UNDERTAKING", navy, fontSectionHeader);
            AddUndertaking(doc, row, fontLabel, fontValue, fontSmall, lightGray);

            doc.Close();
            return ms.ToArray();
        }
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
        return string.IsNullOrWhiteSpace(value) ? "" : Tx(label) + ": " + value;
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
        tbl.SpacingBefore = L.HdrGap;
        tbl.KeepTogether = true;
        PdfPCell cell = TextCell(Tx(text), font, PageW, L.HdrPad, 0f, Element.ALIGN_LEFT);
        cell.BackgroundColor = bg;
        cell.Border = Rectangle.BOX;
        tbl.AddCell(cell);
        doc.Add(tbl);
    }

    // Label column (gray) + value column - same look as a row of the form
    private void AddRow(Document doc, string label, string value, Font fontLabel, Font fontValue, BaseColor gray)
    {
        PdfPTable tbl = new PdfPTable(2);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(new float[] { 38, 62 });     // 38% label column: long labels wrap less

        PdfPCell cL = TextCell(Tx(label), fontLabel, ColW(38), L.Pad, 0f, Element.ALIGN_LEFT);
        cL.BackgroundColor = gray;
        ApplyBlankHeight(cL, 0f);
        tbl.AddCell(cL);

        PdfPCell cV = TextCell(value ?? "", fontValue, ColW(62), L.Pad, 0f, Element.ALIGN_LEFT);
        ApplyBlankHeight(cV, 0f);
        tbl.AddCell(cV);

        doc.Add(tbl);
    }

    // N. | CITY | STATE | DISTRICT | PINCODE on ONE line (the 4 boxes of the form, with the number of the form row in front)
    private void AddGeo(Document doc, string number, string city, string state, string district, string pin,
        Font fontLabel, Font fontValue, BaseColor gray)
    {
        float[] w = new float[] { 6, 6, 19, 7, 18, 9, 16, 8, 11 };
        PdfPTable tbl = new PdfPTable(9);
        tbl.WidthPercentage = 100;
        tbl.SetWidths(w);

        tbl.AddCell(Cell(number, fontLabel, true, gray, w[0]));
        tbl.AddCell(Cell("CITY", fontLabel, true, gray, w[1]));
        tbl.AddCell(Cell(city, fontValue, false, gray, w[2]));
        tbl.AddCell(Cell("STATE", fontLabel, true, gray, w[3]));
        tbl.AddCell(Cell(state, fontValue, false, gray, w[4]));
        tbl.AddCell(Cell("DISTRICT", fontLabel, true, gray, w[5]));
        tbl.AddCell(Cell(district, fontValue, false, gray, w[6]));
        tbl.AddCell(Cell("PINCODE", fontLabel, true, gray, w[7]));
        tbl.AddCell(Cell(pin, fontValue, false, gray, w[8]));

        doc.Add(tbl);
    }

    private PdfPCell Cell(string text, Font font, bool isLabel, BaseColor gray, float widthPercent)
    {
        PdfPCell c = TextCell(isLabel ? Tx(text) : text, font, ColW(widthPercent), L.Pad, 0f, Element.ALIGN_LEFT);
        if (isLabel) c.BackgroundColor = gray;
        ApplyBlankHeight(c, 0f);
        return c;
    }

    // Section 13: Venue Capacity -> MAXIMUM CAPACITY | FN (CANDIDATES) | AN (CANDIDATES)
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
        float[] headPct = { 34, 33, 33 };
        for (int hx = 0; hx < heads.Length; hx++)
        {
            PdfPCell ch = TextCell(Tx(heads[hx]), fontLabel, ColW(headPct[hx]), L.Pad, 0f, Element.ALIGN_CENTER);
            ch.BackgroundColor = bg;
            ApplyBlankHeight(ch, 0f);
            tbl.AddCell(ch);
        }

        string[] vals = { max, fn, an };
        foreach (string v in vals)
        {
            PdfPCell c = new PdfPCell(new Phrase(v, fontValue));
            c.SetLeading(0f, L.Leading);
            c.Padding = L.Pad; c.HorizontalAlignment = Element.ALIGN_CENTER;
            ApplyBlankHeight(c, 2f);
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
        cBox.SetLeading(0f, L.Leading);
        cBox.Padding = 2f;
        cBox.CellEvent = new CheckBoxEvent(ticked);
        t.AddCell(cBox);

        // text column = 96% of the box (page width - 8 pt box padding)
        PdfPCell cText = TextCell(Tx(text), font, (PageW - 8f) * 0.96f, 2f, 0f, Element.ALIGN_JUSTIFIED);
        cText.Border = Rectangle.NO_BORDER;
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
        pt1.SpacingAfter = L.UGap;
        cell.AddElement(pt1);

        PdfPTable pt2 = UndertakingPoint("IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND.", fontBody, ticked);
        cell.AddElement(pt2);

        if (!ticked)
        {
            Font fontTickBold = new Font(fontBody);
            fontTickBold.SetStyle(Font.BOLD);
            iTextSharp.text.Image tickImg = hindi ? HindiImg(Tx("PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY."), fontTickBold, PageW - 16f) : null;
            if (tickImg != null)
            {
                tickImg.Alignment = Element.ALIGN_LEFT;
                tickImg.SpacingBefore = 4f;
                cell.AddElement(tickImg);
            }
            else
            {
                Paragraph pTick = new Paragraph("PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY.", fontTickBold);
                pTick.SpacingBefore = 4f;
                cell.AddElement(pTick);
            }
        }

        tbl.AddCell(cell);
        doc.Add(tbl);

        // Signature box + Name / Place / Date (grey label cell + bordered box).
        // The 4 rows together are 89 pt high (x SigScale on the tighter levels); the 4 boxes are never split over two pages.
        PdfPTable tblSign = new PdfPTable(2);
        tblSign.WidthPercentage = 100;
        tblSign.SetWidths(new float[] { 25, 75 });
        tblSign.SpacingBefore = 3;
        tblSign.KeepTogether = true;

        string[] labels = { "SIGNATURE", "NAME", "PLACE", "DATE" };
        string[] values = { "", V(row, "undertaking_name"), V(row, "undertaking_place"), V(row, "undertaking_date") };
        float[] heights = { 29f * L.SigScale, 20f * L.SigScale, 20f * L.SigScale, 20f * L.SigScale };

        for (int i = 0; i < labels.Length; i++)
        {
            PdfPCell cL = TextCell(Tx(labels[i]), fontLabel, ColW(25), L.Pad, heights[i], Element.ALIGN_LEFT);
            cL.BackgroundColor = gray;
            cL.MinimumHeight = heights[i];
            cL.VerticalAlignment = Element.ALIGN_MIDDLE;
            tblSign.AddCell(cL);

            PdfPCell cV = new PdfPCell(new Phrase(values[i], fontValue));
            cV.Padding = L.Pad;
            cV.MinimumHeight = heights[i];
            cV.VerticalAlignment = Element.ALIGN_MIDDLE;
            tblSign.AddCell(cV);
        }

        doc.Add(tblSign);

        AddLine(doc, "NOTE: It is Mandatory to fill each column of Acceptance Proforma.",
            new Font(Font.FontFamily.HELVETICA, L.Font, Font.BOLD), Element.ALIGN_LEFT, 3f, 0f);
    }

    // =====================================================================================================
    // HINDI (DEVANAGARI) TEXT
    // iTextSharp 5 cannot join Devanagari letters (matras, conjuncts), so Hindi text is NOT written as normal PDF text.
    // Each Hindi text is drawn by Windows (GDI+ + a Devanagari font, which does the joining correctly) into a transparent
    // high-resolution picture (288 dpi) and that picture is placed in the cell. English text and numbers stay normal PDF text.
    // The same also prints any Hindi that the user typed into a field (it would otherwise come out blank).
    // Font: first the font named in web.config <appSettings><add key="PdfHindiFont" value="..."/>, else Nirmala UI, Mangal ...
    // =====================================================================================================
    private const float PageW = 535f;      // width of the A4 page inside the 30 pt left / right margins
    private const float HiScale = 4f;      // picture pixels per PDF point

    private static readonly object hiLock = new object();
    private static System.Drawing.FontFamily hiFamily;
    private static bool hiFamilyLooked;

    private string Tx(string english) { return hindi ? ExamAcceptanceHindi.Tr(english) : english; }

    private static float ColW(float percentOfPage) { return PageW * percentOfPage / 100f; }

    private static bool HasDevanagari(string s)
    {
        foreach (char ch in s) if (ch >= '\u0900' && ch <= '\u097F') return true;
        return false;
    }

    private static System.Drawing.FontFamily HindiFamily()
    {
        lock (hiLock)
        {
            if (hiFamilyLooked) return hiFamily;
            hiFamilyLooked = true;
            List<string> names = new List<string>();
            string cfg = ConfigurationManager.AppSettings["PdfHindiFont"];
            if (!string.IsNullOrEmpty(cfg)) names.Add(cfg);
            names.AddRange(new string[] { "Nirmala UI", "Mangal", "Arial Unicode MS", "Kokila", "Utsaah", "Aparajita", "Noto Sans Devanagari" });
            foreach (string n in names)
                foreach (System.Drawing.FontFamily ff in System.Drawing.FontFamily.Families)
                    if (string.Equals(ff.Name, n, StringComparison.OrdinalIgnoreCase)) { hiFamily = ff; return hiFamily; }
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance_Pdf: no Devanagari font (Nirmala UI / Mangal) installed - Hindi PDF is not available.");
            return null;
        }
    }

    // Picture of the text (wrapped to widthPt), or null when the text has no Devanagari / no font / something failed.
    private iTextSharp.text.Image HindiImg(string text, Font font, float widthPt)
    {
        if (string.IsNullOrEmpty(text) || !HasDevanagari(text)) return null;
        System.Drawing.FontFamily fam = HindiFamily();
        if (fam == null) return null;
        try
        {
            float sizePt = (font.Size > 0 ? font.Size : 8f) + 0.6f;      // Devanagari looks smaller than Latin at the same size
            System.Drawing.FontStyle style = font.IsBold() ? System.Drawing.FontStyle.Bold : System.Drawing.FontStyle.Regular;
            if (!fam.IsStyleAvailable(style)) style = System.Drawing.FontStyle.Regular;
            BaseColor bc = font.Color ?? BaseColor.BLACK;
            int maxW = Math.Max(24, (int)Math.Floor(widthPt * HiScale));

            using (System.Drawing.Font gf = new System.Drawing.Font(fam, sizePt * HiScale, style, System.Drawing.GraphicsUnit.Pixel))
            using (System.Drawing.StringFormat sf = new System.Drawing.StringFormat())
            using (System.Drawing.SolidBrush br = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(bc.R, bc.G, bc.B)))
            {
                System.Drawing.SizeF size;
                using (System.Drawing.Bitmap probe = new System.Drawing.Bitmap(1, 1))
                using (System.Drawing.Graphics g0 = System.Drawing.Graphics.FromImage(probe))
                {
                    g0.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    size = g0.MeasureString(text, gf, maxW, sf);
                }
                int w = Math.Min(maxW, (int)Math.Ceiling(size.Width) + 6);
                int h = (int)Math.Ceiling(size.Height) + 2;

                using (System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
                {
                    g.Clear(System.Drawing.Color.Transparent);
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    g.DrawString(text, gf, br, new System.Drawing.RectangleF(0f, 0f, maxW, h), sf);
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                        iTextSharp.text.Image img = iTextSharp.text.Image.GetInstance(ms.ToArray());
                        img.ScaleAbsolute(w / HiScale, h / HiScale);
                        return img;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ExamSuperintendentAcceptance_Pdf Hindi text: " + ex.Message);
            return null;
        }
    }

    // One table cell: normal PDF text, or (Hindi) the picture of the text. colWidth = width of the whole column in pt.
    private PdfPCell TextCell(string text, Font font, float colWidth, float pad, float minH, int align)
    {
        text = text ?? "";
        iTextSharp.text.Image img = HindiImg(text, font, colWidth - 2f * pad);
        PdfPCell c;
        if (img != null)
        {
            img.Alignment = (align == Element.ALIGN_JUSTIFIED) ? Element.ALIGN_LEFT : align;
            c = new PdfPCell();
            c.AddElement(img);
            c.Padding = pad;
            float want = Math.Max(minH, blankMode ? MinH : 0f);
            if (want > 0f) c.PaddingTop = Math.Max(pad, (want - img.ScaledHeight) / 2f);   // centre it in the box (pictures ignore VerticalAlignment)
        }
        else
        {
            c = new PdfPCell(new Phrase(text, font));
            c.SetLeading(0f, L.Leading);
            c.Padding = pad;
            c.HorizontalAlignment = align;
        }
        return c;
    }

    // One line of text outside a table (titles, the NOTE line).
    private void AddLine(Document doc, string text, Font font, int align, float before, float after)
    {
        text = Tx(text);
        iTextSharp.text.Image img = HindiImg(text, font, PageW);
        if (img != null)
        {
            img.Alignment = align;
            img.SpacingBefore = before;
            img.SpacingAfter = after;
            doc.Add(img);
            return;
        }
        Paragraph p = new Paragraph(text, font);
        p.Alignment = align;
        p.SpacingBefore = before;
        p.SpacingAfter = after;
        doc.Add(p);
    }
}
