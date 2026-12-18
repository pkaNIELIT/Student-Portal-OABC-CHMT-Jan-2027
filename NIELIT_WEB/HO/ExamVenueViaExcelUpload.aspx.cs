using EConnect.DAL;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml;
using System.Xml.Linq;

/// <summary>
/// Exam venue upload via Excel.
///  - Upload workbook must contain exactly one sheet named "Sheet1"; data starts at row 2.
///  - Data is read by COLUMN POSITION (same order as the Format sheet). Row 1 headings are not checked,
///    so users never need to know the database column names.
///  - "Download Excel Sheet" gives a template with two sheets: Format (readable headings) and
///    Map ("Name in Format" -> "Actual Column Name" of Exam_Venues).
///  - Rows are validated and saved by dbo.usp_ExamVenueViaExcelUpload_InsertFromXml.
///    Invalid rows are not saved and are listed with Excel row number and column name.
///  - No third-party library and no extra assembly reference: .xlsx (a zip file) is read and written by the
///    built-in SimpleZipReader / SimpleZipWriter classes at the bottom of this file.
/// </summary>
public partial class HO_ExamVenueViaExcelUpload : System.Web.UI.Page
{
    // ---------- Settings (adjust to your project) ----------
    private const string ConnectionStringName = "ConnectionString";   // name in web.config <connectionStrings>
    private const string SessionUserKey = "UserID";                  // Session key holding the logged-in user id
    private const string StoredProcName = "dbo.usp_ExamVenueViaExcelUpload_InsertFromXml";
    private const string UploadSheetName = "Sheet1";
    private const int MaxFileSizeBytes = 5 * 1024 * 1024;            // 5 MB
    private const int MaxDataRows = 5000;
    // true  = valid rows are saved, invalid rows are listed
    // false = if any row is invalid nothing is saved
    private const bool SaveValidRowsWhenOthersFail = true;

    // ---------- Column definitions (order = Format sheet order) ----------
    private class ColumnDef
    {
        public string Name;          // actual column name in Exam_Venues (also the XML element name sent to SQL)
        public string FormatName;    // heading shown to the user in the Format sheet
        public bool Required;
        public string Rule;
        public string Example;
        public ColumnDef(string name, string formatName, bool required, string rule, string example)
        {
            Name = name; FormatName = formatName; Required = required; Rule = rule; Example = example;
        }
    }

    // Order here = column order of the Format sheet (A, B, C ...), same as the supplied Excel format
    private static readonly ColumnDef[] Columns = new ColumnDef[]
    {
        new ColumnDef("ES_Name",             "Examination Superintendent Name",   false, "Text, maximum 500 characters",               "Rajesh Kumar"),
        new ColumnDef("ES_Mail",             "Examination Superintendent Email",  false, "Text, maximum 200 characters",               "name@example.com"),
        new ColumnDef("ES_Phone",            "Examination Superintendent Phone",  false, "Digits only, maximum 18 digits",             "9876543210"),
        new ColumnDef("Venue_Name",          "Venue Name",                        true,  "Text, maximum 200 characters. Must be unique per Exam Centre Id, Exam Month and Exam Year within the file", "ABC Public School"),
        new ColumnDef("District_Name",       "District Name",                     false, "Text, maximum 200 characters",               "New Delhi"),
        new ColumnDef("Exam_Month",          "Exam Month(1/7)",                   true,  "Whole number: 1 (January) or 7 (July)",      "7"),
        new ColumnDef("Exam_Year",           "Exam Year(YYYY)",                   true,  "Whole number between 2000 and 2100",         "2026"),
        new ColumnDef("Final_Capacity",      "Final Capacity(Number)",            false, "Whole number",                               "500"),
        new ColumnDef("Tent_Capacity",       "Tentative Capacity(Number)",        false, "Whole number",                               "100"),
        new ColumnDef("State_Id",            "State Id(Number)",                  false, "Whole number",                               "7"),
        new ColumnDef("Is_Finalized",        "Venue Finalized Status(0/1/2)",     true,  "Whole number: 0, 1 or 2",                    "0"),
        new ColumnDef("City",                "City",                              true,  "Text, maximum 200 characters",               "New Delhi"),
        new ColumnDef("District_Id",         "District Id",                       false, "Whole number",                               "110"),
        new ColumnDef("Exam_Centre_Type_Id", "Exam Centre Type Id",               false, "Whole number",                               "1"),
        new ColumnDef("Exam_Centre_ID",      "Exam Centre Id",                    true,  "Whole number",                               "101"),
        new ColumnDef("Venue_Add1",          "Venue Address Line 1",              false, "Text, maximum 500 characters",               "Plot 5, Sector 3"),
        new ColumnDef("Venue_Add2",          "Venue Address Line 2",              false, "Text, maximum 500 characters",               ""),
        new ColumnDef("Venue_Add3",          "Venue Address Line 3",              false, "Text, maximum 500 characters",               ""),
        new ColumnDef("RC_Allowed_Level",    "Regional Center Allowed Level",     false, "Text, maximum 20 characters",                "")
    };

    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace OfficeRelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    private class ExcelRowData
    {
        public int Number;
        public Dictionary<int, string> Cells = new Dictionary<int, string>();
    }

    /// <summary>Problem with the workbook itself (wrong sheet, too many rows...). Shown as a message.</summary>
    private class UploadFormatException : Exception
    {
        public UploadFormatException(string message) : base(message) { }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
    }

    // =====================================================================
    //  Download template
    // =====================================================================
    protected void btnDownloadFormat_Click(object sender, EventArgs e)
    {
        byte[] file = BuildTemplateWorkbook();

        Response.Clear();
        Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        Response.AddHeader("Content-Disposition", "attachment; filename=ExamVenueUploadFormat.xlsx");
        Response.AddHeader("Content-Length", file.Length.ToString(CultureInfo.InvariantCulture));
        Response.BinaryWrite(file);
        Response.Flush();
        Response.End();
    }

    // =====================================================================
    //  Upload
    // =====================================================================
    protected void btnUpload_Click(object sender, EventArgs e)
    {
        HideResults();

        if (!fuExamVenues.HasFile)
        {
            ShowMessage("Please select the Excel file (.xlsx) to upload.", true);
            return;
        }

        string ext = Path.GetExtension(fuExamVenues.FileName);
        if (!string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ShowMessage("Only .xlsx files are supported.", true);
            return;
        }

        if (fuExamVenues.PostedFile.ContentLength > MaxFileSizeBytes)
        {
            ShowMessage("File is too large. Maximum allowed size is " + (MaxFileSizeBytes / (1024 * 1024)) + " MB.", true);
            return;
        }

        string rowsXml;
        int rowCount;

        try
        {
            List<ExcelRowData> rows = ReadUploadSheet(fuExamVenues.FileBytes);
            rowsXml = BuildRowsXml(rows, out rowCount);
        }
        catch (UploadFormatException ex)
        {
            ShowMessage(ex.Message, true);
            return;
        }
        catch (InvalidDataException)
        {
            ShowMessage("The selected file is not a valid .xlsx workbook.", true);
            return;
        }
        catch (XmlException)
        {
            ShowMessage("The selected file is not a valid .xlsx workbook.", true);
            return;
        }

        if (rowCount == 0)
        {
            ShowMessage("No data found. Enter data from row 2 of " + UploadSheetName + ".", true);
            return;
        }

        SaveToDatabase(rowsXml);
    }

    private void SaveToDatabase(string rowsXml)
    {
        DataTable errors = new DataTable();
        int inserted = 0;

        try
        {
            string cs = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection con = new SqlConnection(cs))
            using (SqlCommand cmd = new SqlCommand(StoredProcName, con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 120;
                cmd.Parameters.Add("@RowsXml", SqlDbType.Xml).Value = rowsXml;

                int? userId = GetCurrentUserId();
                cmd.Parameters.Add("@CreatedBy", SqlDbType.Int).Value = userId.HasValue ? (object)userId.Value : DBNull.Value;
                cmd.Parameters.Add("@SkipInvalidRows", SqlDbType.Bit).Value = SaveValidRowsWhenOthersFail;

                SqlParameter pCount = cmd.Parameters.Add("@InsertedCount", SqlDbType.Int);
                pCount.Direction = ParameterDirection.Output;

                con.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    errors.Load(rdr);   // reader must be fully read before the output parameter is available
                }

                if (pCount.Value != null && pCount.Value != DBNull.Value)
                {
                    inserted = Convert.ToInt32(pCount.Value, CultureInfo.InvariantCulture);
                }
            }
        }
        catch (SqlException ex)
        {
            ShowMessage("Upload failed: " + ex.Message, true);
            return;
        }

        if (errors.Rows.Count == 0)
        {
            ShowMessage(inserted + " record(s) uploaded successfully.", false);
        }
        else
        {
            int badRows = errors.AsEnumerable().Select(r => Convert.ToInt32(r["RowNumber"], CultureInfo.InvariantCulture)).Distinct().Count();
            string text = inserted + " record(s) saved. " + badRows + " row(s) failed validation and were not saved.";
            if (!SaveValidRowsWhenOthersFail)
            {
                text = "No records were saved because " + badRows + " row(s) failed validation. Correct them and upload again.";
            }
            ShowMessage(text, true);
            UseFormatNames(errors);
            ShowErrors(errors);
        }
    }

    /// <summary>
    /// The stored procedure reports database column names. Users only know the headings of the Format sheet,
    /// so replace them (in the Column Name and in the message) by "Name in Format" + Excel column letter.
    /// </summary>
    private static void UseFormatNames(DataTable errors)
    {
        foreach (DataRow r in errors.Rows)
        {
            string dbName = Convert.ToString(r["ColumnName"], CultureInfo.InvariantCulture);
            int idx = Array.FindIndex(Columns, c => string.Equals(c.Name, dbName, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                r["ColumnName"] = Columns[idx].FormatName + " (Excel column " + ColumnLetter(idx) + ")";
            }

            string msg = Convert.ToString(r["Message"], CultureInfo.InvariantCulture);
            foreach (ColumnDef c in Columns.OrderByDescending(x => x.Name.Length))
            {
                msg = msg.Replace(c.Name, c.FormatName);
            }
            r["Message"] = msg;
        }
    }

    private int? GetCurrentUserId()
    {
        object v = Session[SessionUserKey];
        int id;
        if (v != null && int.TryParse(v.ToString(), out id))
        {
            return id;
        }
        return null;
    }

    // =====================================================================
    //  UI helpers
    // =====================================================================
    private void HideResults()
    {
        lblMessage.Visible = false;
        gvErrors.Visible = false;
        gvErrors.DataSource = null;
        gvErrors.DataBind();
    }

    private void ShowMessage(string text, bool isError)
    {
        lblMessage.Text = Server.HtmlEncode(text);
        lblMessage.CssClass = isError ? "error" : "success";
        lblMessage.ForeColor = isError ? System.Drawing.Color.Red : System.Drawing.Color.Green;
        lblMessage.Visible = true;
    }

    private void ShowErrors(DataTable errors)
    {
        gvErrors.DataSource = errors;     // columns: RowNumber, ColumnName, Message
        gvErrors.DataBind();
        gvErrors.Visible = true;
    }

    private static DataTable CreateErrorTable()
    {
        DataTable t = new DataTable();
        t.Columns.Add("RowNumber", typeof(int));
        t.Columns.Add("ColumnName", typeof(string));
        t.Columns.Add("Message", typeof(string));
        return t;
    }

    // =====================================================================
    //  Read .xlsx (Sheet1) without third-party libraries
    // =====================================================================
    private static List<ExcelRowData> ReadUploadSheet(byte[] fileBytes)
    {
        SimpleZipReader zip = new SimpleZipReader(fileBytes);
        {
            XDocument workbook = LoadEntry(zip, "xl/workbook.xml");
            if (workbook == null)
            {
                throw new InvalidDataException();
            }

            List<XElement> sheets = workbook.Root.Elements(MainNs + "sheets").Elements(MainNs + "sheet").ToList();
            if (sheets.Count != 1 || !string.Equals((string)sheets[0].Attribute("name"), UploadSheetName, StringComparison.OrdinalIgnoreCase))
            {
                string found = sheets.Count == 0 ? "none" : string.Join(", ", sheets.Select(s => (string)s.Attribute("name")).ToArray());
                throw new UploadFormatException("The workbook must contain only one sheet named '" + UploadSheetName + "'. Sheets found: " + found + ".");
            }

            string relId = (string)sheets[0].Attribute(OfficeRelNs + "id");
            XDocument rels = LoadEntry(zip, "xl/_rels/workbook.xml.rels");
            if (rels == null)
            {
                throw new InvalidDataException();
            }

            XElement rel = rels.Root.Elements(PkgRelNs + "Relationship").FirstOrDefault(r => (string)r.Attribute("Id") == relId);
            if (rel == null)
            {
                throw new InvalidDataException();
            }

            string target = (string)rel.Attribute("Target");
            string sheetPath = target.StartsWith("/") ? target.TrimStart('/') : "xl/" + target;

            XDocument sheetDoc = LoadEntry(zip, sheetPath);
            if (sheetDoc == null)
            {
                throw new InvalidDataException();
            }

            List<string> sharedStrings = ReadSharedStrings(zip);
            return ReadRows(sheetDoc, sharedStrings);
        }
    }

    private static XDocument LoadEntry(SimpleZipReader zip, string path)
    {
        byte[] bytes = zip.GetBytes(path);
        if (bytes == null)
        {
            return null;
        }
        using (MemoryStream ms = new MemoryStream(bytes))
        {
            return XDocument.Load(ms);
        }
    }

    private static List<string> ReadSharedStrings(SimpleZipReader zip)
    {
        List<string> list = new List<string>();
        XDocument doc = LoadEntry(zip, "xl/sharedStrings.xml");
        if (doc == null)
        {
            return list;
        }
        foreach (XElement si in doc.Root.Elements(MainNs + "si"))
        {
            // plain <t> or rich text <r><t>; phonetic runs (rPh) are ignored
            StringBuilder sb = new StringBuilder();
            foreach (XElement t in si.Elements(MainNs + "t"))
            {
                sb.Append(t.Value);
            }
            foreach (XElement r in si.Elements(MainNs + "r"))
            {
                foreach (XElement t in r.Elements(MainNs + "t"))
                {
                    sb.Append(t.Value);
                }
            }
            list.Add(sb.ToString());
        }
        return list;
    }

    private static List<ExcelRowData> ReadRows(XDocument sheetDoc, List<string> sharedStrings)
    {
        List<ExcelRowData> result = new List<ExcelRowData>();
        XElement sheetData = sheetDoc.Root.Element(MainNs + "sheetData");
        if (sheetData == null)
        {
            return result;
        }

        int fallbackRowNo = 0;
        foreach (XElement rowEl in sheetData.Elements(MainNs + "row"))
        {
            fallbackRowNo++;
            ExcelRowData row = new ExcelRowData();
            int rn;
            row.Number = int.TryParse((string)rowEl.Attribute("r"), out rn) ? rn : fallbackRowNo;
            fallbackRowNo = row.Number;

            int fallbackCol = -1;
            foreach (XElement c in rowEl.Elements(MainNs + "c"))
            {
                fallbackCol++;
                string cellRef = (string)c.Attribute("r");
                int colIndex = string.IsNullOrEmpty(cellRef) ? fallbackCol : ColumnIndexFromRef(cellRef);
                fallbackCol = colIndex;

                string value = ReadCellValue(c, sharedStrings);
                if (value != null)
                {
                    row.Cells[colIndex] = value;
                }
            }
            result.Add(row);
        }
        return result;
    }

    private static string ReadCellValue(XElement c, List<string> sharedStrings)
    {
        string type = (string)c.Attribute("t");

        if (type == "inlineStr")
        {
            XElement isEl = c.Element(MainNs + "is");
            return isEl == null ? null : string.Concat(isEl.Descendants(MainNs + "t").Select(t => t.Value).ToArray());
        }

        XElement v = c.Element(MainNs + "v");
        if (v == null)
        {
            return null;
        }
        string raw = v.Value;

        if (type == "s")
        {
            int idx;
            if (int.TryParse(raw, out idx) && idx >= 0 && idx < sharedStrings.Count)
            {
                return sharedStrings[idx];
            }
            return null;
        }
        if (type == "b")
        {
            return raw == "1" ? "1" : "0";
        }
        if (type == null || type == "n")
        {
            return NormalizeNumber(raw);
        }
        return raw;   // "str" (formula text), "e" (error) etc.
    }

    /// <summary>Turns 9.87654321E9 / 2026.0 style values back into plain whole numbers.</summary>
    private static string NormalizeNumber(string raw)
    {
        if (raw.IndexOf('E') >= 0 || raw.IndexOf('e') >= 0 || raw.IndexOf('.') >= 0)
        {
            double d;
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out d)
                && d == Math.Floor(d) && Math.Abs(d) < 1e15)
            {
                return d.ToString("F0", CultureInfo.InvariantCulture);
            }
        }
        return raw;
    }

    private static int ColumnIndexFromRef(string cellRef)
    {
        int idx = 0;
        foreach (char ch in cellRef)
        {
            if (ch >= 'A' && ch <= 'Z') { idx = idx * 26 + (ch - 'A' + 1); }
            else if (ch >= 'a' && ch <= 'z') { idx = idx * 26 + (ch - 'a' + 1); }
            else { break; }
        }
        return idx - 1;
    }

    private static string ColumnLetter(int index)
    {
        string s = "";
        index++;
        while (index > 0)
        {
            int rem = (index - 1) % 26;
            s = (char)('A' + rem) + s;
            index = (index - 1) / 26;
        }
        return s;
    }

    // =====================================================================
    //  Build the XML payload for the stored procedure
    // =====================================================================
    private static string BuildRowsXml(List<ExcelRowData> rows, out int rowCount)
    {
        rowCount = 0;

        StringBuilder sb = new StringBuilder();
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.OmitXmlDeclaration = true;
        settings.CheckCharacters = false;

        using (XmlWriter w = XmlWriter.Create(sb, settings))
        {
            w.WriteStartElement("Rows");

            // Data starts at row 2 (row 1 = headings, not checked). Column i of the sheet = Columns[i].
            foreach (ExcelRowData row in rows.Where(r => r.Number >= 2).OrderBy(r => r.Number))
            {
                bool blank = true;
                for (int i = 0; i < Columns.Length; i++)
                {
                    string val;
                    if (row.Cells.TryGetValue(i, out val) && !IsBlank(val))
                    {
                        blank = false;
                        break;
                    }
                }
                if (blank)
                {
                    continue;   // completely empty row
                }

                rowCount++;
                if (rowCount > MaxDataRows)
                {
                    throw new UploadFormatException("The file has more than " + MaxDataRows + " data rows. Please split it into smaller files.");
                }

                w.WriteStartElement("Row");
                w.WriteAttributeString("ExcelRow", row.Number.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; i < Columns.Length; i++)
                {
                    string val;
                    if (row.Cells.TryGetValue(i, out val) && !IsBlank(val))
                    {
                        w.WriteElementString(Columns[i].Name, CleanXmlText(val.Trim()));
                    }
                }
                w.WriteEndElement();
            }

            w.WriteEndElement();
        }

        return sb.ToString();
    }

    private static readonly Regex InvalidXmlChars = new Regex("[^\\u0009\\u000A\\u000D\\u0020-\\uD7FF\\uE000-\\uFFFD]", RegexOptions.Compiled);

    private static string CleanXmlText(string s)
    {
        return InvalidXmlChars.Replace(s, "");
    }

    // =====================================================================
    //  Build the downloadable template (sheets: Format, Map) without libraries
    // =====================================================================
    private static byte[] BuildTemplateWorkbook()
    {
        // Format sheet: readable headings only (users enter their data under these headings)
        List<string[]> formatRows = new List<string[]>();
        formatRows.Add(Columns.Select(c => c.FormatName).ToArray());

        // Map sheet: heading used in the Format sheet -> actual column of Exam_Venues
        List<string[]> mapRows = new List<string[]>();
        mapRows.Add(new string[] { "Excel Column", "Name in Format", "Actual Column Name", "Required", "Rule", "Example" });
        for (int i = 0; i < Columns.Length; i++)
        {
            mapRows.Add(new string[]
            {
                ColumnLetter(i), Columns[i].FormatName, Columns[i].Name, Columns[i].Required ? "Yes" : "No", Columns[i].Rule, Columns[i].Example
            });
        }

        SimpleZipWriter zip = new SimpleZipWriter();
        {
            {
                AddEntry(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                    "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet2.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                    "</Types>");

                AddEntry(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                    "</Relationships>");

                AddEntry(zip, "xl/workbook.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                    "<sheets>" +
                    "<sheet name=\"Format\" sheetId=\"1\" r:id=\"rId1\"/>" +
                    "<sheet name=\"Map\" sheetId=\"2\" r:id=\"rId2\"/>" +
                    "</sheets></workbook>");

                AddEntry(zip, "xl/_rels/workbook.xml.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet2.xml\"/>" +
                    "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                    "</Relationships>");

                // style 0 = normal, style 1 = bold (headings)
                AddEntry(zip, "xl/styles.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                    "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
                    "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
                    "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                    "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                    "<cellXfs count=\"2\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                    "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/></cellXfs>" +
                    "</styleSheet>");

                AddEntry(zip, "xl/worksheets/sheet1.xml", BuildSheetXml(formatRows, 22));
                AddEntry(zip, "xl/worksheets/sheet2.xml", BuildSheetXml(mapRows, 30));
            }
            return zip.ToBytes();
        }
    }

    private static string BuildSheetXml(List<string[]> rows, int columnWidth)
    {
        int colCount = rows.Max(r => r.Length);
        StringBuilder sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        sb.Append("<cols><col min=\"1\" max=\"" + colCount + "\" width=\"" + columnWidth + "\" customWidth=\"1\"/></cols>");
        sb.Append("<sheetData>");

        for (int r = 0; r < rows.Count; r++)
        {
            sb.Append("<row r=\"" + (r + 1) + "\">");
            for (int c = 0; c < rows[r].Length; c++)
            {
                string text = SecurityElement.Escape(CleanXmlText(rows[r][c] ?? "")) ?? "";
                string style = r == 0 ? " s=\"1\"" : "";
                sb.Append("<c r=\"" + ColumnLetter(c) + (r + 1) + "\" t=\"inlineStr\"" + style + "><is><t>" + text + "</t></is></c>");
            }
            sb.Append("</row>");
        }

        sb.Append("</sheetData></worksheet>");
        return sb.ToString();
    }

    private static void AddEntry(SimpleZipWriter zip, string name, string content)
    {
        zip.Add(name, content);
    }

    private static bool IsBlank(string s)
    {
        return s == null || s.Trim().Length == 0;
    }

    // =====================================================================
    //  Minimal zip reader / writer (enough for .xlsx files)
    // =====================================================================
    private class SimpleZipReader
    {
        private class Item
        {
            public int Method;
            public int CompressedSize;
            public int UncompressedSize;
            public int LocalOffset;
        }

        private const int MaxUncompressedBytes = 100 * 1024 * 1024;
        private readonly byte[] _data;
        private readonly Dictionary<string, Item> _items = new Dictionary<string, Item>(StringComparer.Ordinal);

        public SimpleZipReader(byte[] data)
        {
            _data = data;

            // locate "end of central directory" record
            int eocd = -1;
            int lowest = Math.Max(0, data.Length - 22 - 65535);
            for (int i = data.Length - 22; i >= lowest; i--)
            {
                if (U32(i) == 0x06054B50u)
                {
                    eocd = i;
                    break;
                }
            }
            if (eocd < 0)
            {
                throw new InvalidDataException();
            }

            int count = U16(eocd + 10);
            long cdOffset = U32(eocd + 16);
            if (cdOffset >= data.Length)
            {
                throw new InvalidDataException();
            }

            int p = (int)cdOffset;
            for (int n = 0; n < count; n++)
            {
                if (p + 46 > data.Length || U32(p) != 0x02014B50u)
                {
                    throw new InvalidDataException();
                }

                Item it = new Item();
                it.Method = U16(p + 10);
                long comp = U32(p + 20);
                long uncomp = U32(p + 24);
                int nameLen = U16(p + 28);
                int extraLen = U16(p + 30);
                int commentLen = U16(p + 32);
                long local = U32(p + 42);

                if (comp > int.MaxValue || uncomp > MaxUncompressedBytes || local >= data.Length || p + 46 + nameLen > data.Length)
                {
                    throw new InvalidDataException();
                }
                it.CompressedSize = (int)comp;
                it.UncompressedSize = (int)uncomp;
                it.LocalOffset = (int)local;

                string name = Encoding.UTF8.GetString(data, p + 46, nameLen).Replace('\\', '/');
                _items[name] = it;

                p += 46 + nameLen + extraLen + commentLen;
            }
        }

        /// <summary>Returns the uncompressed bytes of an entry, or null if the entry does not exist.</summary>
        public byte[] GetBytes(string name)
        {
            Item it;
            if (!_items.TryGetValue(name, out it))
            {
                return null;
            }

            int lp = it.LocalOffset;
            if (lp + 30 > _data.Length || U32(lp) != 0x04034B50u)
            {
                throw new InvalidDataException();
            }
            int start = lp + 30 + U16(lp + 26) + U16(lp + 28);
            if (start < 0 || start + it.CompressedSize > _data.Length)
            {
                throw new InvalidDataException();
            }

            if (it.Method == 0)
            {
                byte[] copy = new byte[it.CompressedSize];
                System.Buffer.BlockCopy(_data, start, copy, 0, it.CompressedSize);
                return copy;
            }

            if (it.Method == 8)
            {
                using (MemoryStream input = new MemoryStream(_data, start, it.CompressedSize))
                using (DeflateStream ds = new DeflateStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[16384];
                    int read;
                    while ((read = ds.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                        if (output.Length > MaxUncompressedBytes)
                        {
                            throw new InvalidDataException();
                        }
                    }
                    return output.ToArray();
                }
            }

            throw new InvalidDataException();
        }

        private int U16(int pos)
        {
            if (pos < 0 || pos + 2 > _data.Length) { throw new InvalidDataException(); }
            return _data[pos] | (_data[pos + 1] << 8);
        }

        private uint U32(int pos)
        {
            if (pos < 0 || pos + 4 > _data.Length) { throw new InvalidDataException(); }
            return (uint)(_data[pos] | (_data[pos + 1] << 8) | (_data[pos + 2] << 16) | (_data[pos + 3] << 24));
        }
    }

    private class SimpleZipWriter
    {
        private class Item
        {
            public byte[] Name;
            public uint Crc;
            public int Size;
            public int Offset;
        }

        private static uint[] _crcTable;
        private readonly MemoryStream _ms = new MemoryStream();
        private readonly List<Item> _items = new List<Item>();

        public void Add(string name, string content)
        {
            byte[] nameBytes = Encoding.ASCII.GetBytes(name);
            byte[] data = new UTF8Encoding(false).GetBytes(content);

            Item it = new Item();
            it.Name = nameBytes;
            it.Crc = Crc32(data);
            it.Size = data.Length;
            it.Offset = (int)_ms.Length;
            _items.Add(it);

            // local file header, "stored" (no compression)
            WriteU32(_ms, 0x04034B50u);
            WriteU16(_ms, 20);          // version needed
            WriteU16(_ms, 0);           // flags
            WriteU16(_ms, 0);           // method: stored
            WriteU16(_ms, 0);           // time
            WriteU16(_ms, 0x21);        // date 1980-01-01
            WriteU32(_ms, it.Crc);
            WriteU32(_ms, (uint)it.Size);
            WriteU32(_ms, (uint)it.Size);
            WriteU16(_ms, (ushort)nameBytes.Length);
            WriteU16(_ms, 0);           // extra length
            _ms.Write(nameBytes, 0, nameBytes.Length);
            _ms.Write(data, 0, data.Length);
        }

        public byte[] ToBytes()
        {
            int cdStart = (int)_ms.Length;
            foreach (Item it in _items)
            {
                WriteU32(_ms, 0x02014B50u);
                WriteU16(_ms, 20);      // version made by
                WriteU16(_ms, 20);      // version needed
                WriteU16(_ms, 0);       // flags
                WriteU16(_ms, 0);       // method: stored
                WriteU16(_ms, 0);       // time
                WriteU16(_ms, 0x21);    // date
                WriteU32(_ms, it.Crc);
                WriteU32(_ms, (uint)it.Size);
                WriteU32(_ms, (uint)it.Size);
                WriteU16(_ms, (ushort)it.Name.Length);
                WriteU16(_ms, 0);       // extra
                WriteU16(_ms, 0);       // comment
                WriteU16(_ms, 0);       // disk number
                WriteU16(_ms, 0);       // internal attributes
                WriteU32(_ms, 0);       // external attributes
                WriteU32(_ms, (uint)it.Offset);
                _ms.Write(it.Name, 0, it.Name.Length);
            }
            int cdSize = (int)_ms.Length - cdStart;

            WriteU32(_ms, 0x06054B50u);
            WriteU16(_ms, 0);
            WriteU16(_ms, 0);
            WriteU16(_ms, (ushort)_items.Count);
            WriteU16(_ms, (ushort)_items.Count);
            WriteU32(_ms, (uint)cdSize);
            WriteU32(_ms, (uint)cdStart);
            WriteU16(_ms, 0);           // comment length

            return _ms.ToArray();
        }

        private static void WriteU16(Stream s, ushort v)
        {
            s.WriteByte((byte)(v & 0xFF));
            s.WriteByte((byte)((v >> 8) & 0xFF));
        }

        private static void WriteU32(Stream s, uint v)
        {
            s.WriteByte((byte)(v & 0xFF));
            s.WriteByte((byte)((v >> 8) & 0xFF));
            s.WriteByte((byte)((v >> 16) & 0xFF));
            s.WriteByte((byte)((v >> 24) & 0xFF));
        }

        private static uint Crc32(byte[] data)
        {
            if (_crcTable == null)
            {
                uint[] table = new uint[256];
                for (uint i = 0; i < 256; i++)
                {
                    uint c = i;
                    for (int k = 0; k < 8; k++)
                    {
                        c = (c & 1) != 0 ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
                    }
                    table[i] = c;
                }
                _crcTable = table;
            }

            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < data.Length; i++)
            {
                crc = _crcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            }
            return crc ^ 0xFFFFFFFFu;
        }
    }
}
