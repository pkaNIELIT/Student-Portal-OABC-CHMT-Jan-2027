using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.UI;
using System.Xml.Linq;

public partial class HO_ExamVenueViaExcelUpload : BasePage
{
    private readonly string connectionString = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    private const string UploadProcedureName = "dbo.usp_ExamVenueViaExcelUpload_InsertFromXml";

    private static readonly Dictionary<string, ColumnDefinition> AllowedColumns =
        new Dictionary<string, ColumnDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            { "ES_Name", new ColumnDefinition("ES_Name", SqlDbType.NVarChar, false) },
            { "ES_Phone", new ColumnDefinition("ES_Phone", SqlDbType.NVarChar, false) },
            { "ES_Mail", new ColumnDefinition("ES_Mail", SqlDbType.NVarChar, false) },
            { "Venue_Name", new ColumnDefinition("Venue_Name", SqlDbType.NVarChar, true) },
            { "District_Name", new ColumnDefinition("District_Name", SqlDbType.NVarChar, false) },
            { "Exam_Month", new ColumnDefinition("Exam_Month", SqlDbType.Int, true) },
            { "Exam_Year", new ColumnDefinition("Exam_Year", SqlDbType.Int, true) },
            { "Final_Capacity", new ColumnDefinition("Final_Capacity", SqlDbType.Int, false) },
            { "Tent_Capacity", new ColumnDefinition("Tent_Capacity", SqlDbType.Int, false) },
            { "State_Id", new ColumnDefinition("State_Id", SqlDbType.Int, false) },
            { "Is_Finalized", new ColumnDefinition("Is_Finalized", SqlDbType.Int, true) },
            { "City", new ColumnDefinition("City", SqlDbType.NVarChar, true) },
            { "District_Id", new ColumnDefinition("District_Id", SqlDbType.Int, false) },
            { "Exam_Centre_Type_Id", new ColumnDefinition("Exam_Centre_Type_Id", SqlDbType.Int, false) },
            { "Exam_Centre_ID", new ColumnDefinition("Exam_Centre_ID", SqlDbType.Int, true) },
            { "Venue_Add1", new ColumnDefinition("Venue_Add1", SqlDbType.NVarChar, false) },
            { "Venue_Add2", new ColumnDefinition("Venue_Add2", SqlDbType.NVarChar, false) },
            { "Venue_Add3", new ColumnDefinition("Venue_Add3", SqlDbType.NVarChar, false) },
            { "RC_Allowed_Level", new ColumnDefinition("RC_Allowed_Level", SqlDbType.NVarChar, false) }
        };

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsSessionAlive())
        {
            Response.Redirect("../Index.aspx");
            return;
        }
    }

    protected void btnDownloadFormat_Click(object sender, EventArgs e)
    {
        string templatePath = Server.MapPath("~/HO/ExamVenueViaExcelUpload-Format.xlsx");
        if (!File.Exists(templatePath))
        {
            ShowResult("Excel format file was not found.", false);
            return;
        }

        Response.Clear();
        Response.Buffer = true;
        Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        Response.AppendHeader("Content-Disposition", "attachment; filename=\"ExamVenueViaExcelUpload-Format.xlsx\"");
        Response.TransmitFile(templatePath);
        Response.End();
    }

    protected void btnUpload_Click(object sender, EventArgs e)
    {
        ClearResult();

        if (!fuExamVenues.HasFile)
        {
            ShowResult("Please select the Excel file.", false);
            return;
        }

        if (!Path.GetExtension(fuExamVenues.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ShowResult("Only .xlsx workbooks are supported.", false);
            return;
        }

        try
        {
            using (MemoryStream stream = new MemoryStream())
            {
                fuExamVenues.PostedFile.InputStream.CopyTo(stream);
                stream.Position = 0;

                using (XLWorkbook workbook = new XLWorkbook(stream))
                {
                    IXLWorksheet formatSheet = FindWorksheet(workbook, "Format");
                    IXLWorksheet mapSheet = FindWorksheet(workbook, "Map");
                    if (formatSheet == null || mapSheet == null)
                    {
                        ShowResult("The workbook must contain sheets named 'Format' and 'Map'.", false);
                        return;
                    }

                    List<ColumnMapping> mappings = ReadMappings(mapSheet);
                    List<UploadRow> rows;
                    List<ValidationError> errors = ReadAndValidateRows(formatSheet, mappings, out rows);
                    if (errors.Count > 0)
                    {
                        BindErrors(errors);
                        ShowResult("No records were uploaded. Correct the errors shown below and upload the file again.", false);
                        return;
                    }

                    if (rows.Count == 0)
                    {
                        ShowResult("The Format sheet does not contain any data rows.", false);
                        return;
                    }

                    int inserted = InsertRowsThroughProcedure(rows, mappings, GetLoginUserNo());
                    ShowResult(inserted + " exam venue record(s) uploaded successfully.", true);
                }
            }
        }
        catch (InvalidDataException ex)
        {
            ShowResult(ex.Message, false);
        }
        catch (FormatException ex)
        {
            ShowResult(ex.Message, false);
        }
        catch (Exception ex)
        {
            ShowResult("Upload failed and no records were saved. " + ex.Message, false);
        }
    }

    private static IXLWorksheet FindWorksheet(XLWorkbook workbook, string name)
    {
        return workbook.Worksheets.FirstOrDefault(ws =>
            ws.Name.Trim().Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static List<ColumnMapping> ReadMappings(IXLWorksheet sheet)
    {
        IXLRow lastRow = sheet.LastRowUsed();
        if (lastRow == null || lastRow.RowNumber() < 2)
            throw new InvalidDataException("The Map sheet is empty.");

        List<ColumnMapping> mappings = new List<ColumnMapping>();
        HashSet<string> dbNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> formatNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int rowNumber = 2; rowNumber <= lastRow.RowNumber(); rowNumber++)
        {
            string sourceName = CellText(sheet.Cell(rowNumber, 1));
            string formatName = CellText(sheet.Cell(rowNumber, 2));
            if (sourceName.Length == 0 && formatName.Length == 0)
                continue;

            if (sourceName.Length == 0 || formatName.Length == 0)
                throw new InvalidDataException("Map row " + rowNumber + " must contain both the actual column name and format name.");

            string dbName = sourceName.Equals("Exam_Centre_For_Id", StringComparison.OrdinalIgnoreCase)
                ? "Exam_Centre_ID"
                : sourceName;

            ColumnDefinition definition;
            if (!AllowedColumns.TryGetValue(dbName, out definition))
                throw new InvalidDataException("Map row " + rowNumber + " contains unsupported Exam_Venues column '" + sourceName + "'.");

            if (!dbNames.Add(dbName) || !formatNames.Add(formatName))
                throw new InvalidDataException("Map row " + rowNumber + " contains a duplicate mapping.");

            mappings.Add(new ColumnMapping(definition, formatName));
        }

        HashSet<string> requiredMappings = new HashSet<string>(AllowedColumns.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (ColumnMapping mapping in mappings)
            requiredMappings.Remove(mapping.Definition.Name);

        if (requiredMappings.Count > 0)
            throw new InvalidDataException("The Map sheet is missing mapping(s) for: " + string.Join(", ", requiredMappings));

        return mappings;
    }

    private static List<ValidationError> ReadAndValidateRows(
        IXLWorksheet sheet, List<ColumnMapping> mappings, out List<UploadRow> rows)
    {
        rows = new List<UploadRow>();
        List<ValidationError> errors = new List<ValidationError>();
        IXLRow lastRow = sheet.LastRowUsed();
        if (lastRow == null || lastRow.RowNumber() < 1)
            return errors;

        IXLRow headerRow = sheet.Row(1);
        int lastColumn = sheet.LastColumnUsed().ColumnNumber();
        Dictionary<string, int> headerColumns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int column = 1; column <= lastColumn; column++)
        {
            string header = CellText(headerRow.Cell(column));
            if (header.Length == 0)
                continue;
            if (!headerColumns.ContainsKey(header))
                headerColumns.Add(header, column);
        }

        foreach (ColumnMapping mapping in mappings)
        {
            if (!headerColumns.ContainsKey(mapping.FormatName))
                errors.Add(new ValidationError(1, "Missing Format column '" + mapping.FormatName + "'."));
        }

        if (errors.Count > 0)
            return errors;

        for (int rowNumber = 2; rowNumber <= lastRow.RowNumber(); rowNumber++)
        {
            if (IsRowEmpty(sheet.Row(rowNumber), lastColumn))
                continue;

            UploadRow row = new UploadRow(rowNumber);
            foreach (ColumnMapping mapping in mappings)
            {
                int formatColumn;
                if (!headerColumns.TryGetValue(mapping.FormatName, out formatColumn))
                {
                    formatColumn = 0;
                }

                string text = formatColumn > 0
                    ? CellText(sheet.Cell(rowNumber, formatColumn))
                    : string.Empty;
                object value;
                string error;
                if (!TryConvertValue(mapping.Definition, text, out value, out error))
                {
                    errors.Add(new ValidationError(rowNumber, mapping.FormatName + ": " + error));
                }
                else
                {
                    row.Values.Add(mapping.Definition.Name, value);
                }
            }

            rows.Add(row);
        }

        return errors;
    }

    private static bool TryConvertValue(ColumnDefinition column, string text, out object value, out string error)
    {
        value = null;
        error = null;

        if (text.Length == 0)
        {
            if (column.Required)
            {
                error = "value is required.";
                return false;
            }

            value = DBNull.Value;
            return true;
        }

        if (column.Type == SqlDbType.Int)
        {
            int number;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            {
                error = "a whole number is required.";
                return false;
            }

            if ((column.Name.Equals("Exam_Month", StringComparison.OrdinalIgnoreCase) && number != 1 && number != 7) ||
                (column.Name.Equals("Exam_Year", StringComparison.OrdinalIgnoreCase) && (number < 2000 || number > 2100)) ||
                ((column.Name.Equals("Final_Capacity", StringComparison.OrdinalIgnoreCase) ||
                  column.Name.Equals("Tent_Capacity", StringComparison.OrdinalIgnoreCase)) && number < 0) ||
                (column.Name.Equals("Is_Finalized", StringComparison.OrdinalIgnoreCase) && (number < 0 || number > 2)))
            {
                error = "value is outside the allowed range.";
                return false;
            }

            value = number;
            return true;
        }

        value = text;
        return true;
    }

    private int InsertRowsThroughProcedure(List<UploadRow> rows, List<ColumnMapping> mappings, int createdBy)
    {
        XDocument payload = BuildRowsXml(rows, mappings);

        using (SqlConnection connection = new SqlConnection(connectionString))
        using (SqlCommand command = new SqlCommand(UploadProcedureName, connection))
        {
            command.CommandType = CommandType.StoredProcedure;
            command.CommandTimeout = 180;
            command.Parameters.Add("@RowsXml", SqlDbType.Xml).Value = payload.ToString(SaveOptions.DisableFormatting);
            command.Parameters.Add("@CreatedBy", SqlDbType.Int).Value = createdBy > 0 ? (object)createdBy : DBNull.Value;

            SqlParameter insertedCount = new SqlParameter("@InsertedCount", SqlDbType.Int);
            insertedCount.Direction = ParameterDirection.Output;
            command.Parameters.Add(insertedCount);

            connection.Open();
            command.ExecuteNonQuery();

            return insertedCount.Value == DBNull.Value ? 0 : Convert.ToInt32(insertedCount.Value, CultureInfo.InvariantCulture);
        }
    }

    private static XDocument BuildRowsXml(List<UploadRow> rows, List<ColumnMapping> mappings)
    {
        return new XDocument(
            new XElement("Rows",
                rows.Select(row => new XElement("Row",
                    mappings.Select(mapping =>
                    {
                        object value = row.Values[mapping.Definition.Name];
                        string text = value == DBNull.Value ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture);
                        return new XElement(mapping.Definition.Name, text);
                    })
                ))));
    }

    private int GetLoginUserNo()
    {
        object raw = Session["UserID"];
        if (raw == null)
            return 0;

        int userId;
        return int.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), out userId) ? userId : 0;
    }

    private void BindErrors(List<ValidationError> errors)
    {
        gvErrors.DataSource = errors;
        gvErrors.DataBind();
        gvErrors.Visible = true;
    }

    private void ClearResult()
    {
        lblMessage.Visible = false;
        lblMessage.Text = string.Empty;
        gvErrors.Visible = false;
        gvErrors.DataSource = null;
        gvErrors.DataBind();
    }

    private void ShowResult(string message, bool success)
    {
        lblMessage.Text = message;
        lblMessage.ForeColor = success ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        lblMessage.Visible = true;
    }

    private static string CellText(IXLCell cell)
    {
        if (cell == null || cell.IsEmpty())
            return string.Empty;
        return Convert.ToString(cell.Value, CultureInfo.InvariantCulture).Trim();
    }

    private static bool IsRowEmpty(IXLRow row, int lastColumn)
    {
        for (int column = 1; column <= lastColumn; column++)
        {
            if (CellText(row.Cell(column)).Length > 0)
                return false;
        }
        return true;
    }

    private sealed class ColumnDefinition
    {
        public ColumnDefinition(string name, SqlDbType type, bool required)
        {
            Name = name;
            Type = type;
            Required = required;
        }

        public string Name { get; private set; }
        public SqlDbType Type { get; private set; }
        public bool Required { get; private set; }
    }

    private sealed class ColumnMapping
    {
        public ColumnMapping(ColumnDefinition definition, string formatName)
        {
            Definition = definition;
            FormatName = formatName;
        }

        public ColumnDefinition Definition { get; private set; }
        public string FormatName { get; private set; }
    }

    private sealed class UploadRow
    {
        public UploadRow(int rowNumber)
        {
            RowNumber = rowNumber;
            Values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        }

        public int RowNumber { get; private set; }
        public Dictionary<string, object> Values { get; private set; }
    }

    public sealed class ValidationError
    {
        public ValidationError(int rowNumber, string message)
        {
            RowNumber = rowNumber;
            Message = message;
        }

        public int RowNumber { get; private set; }
        public string Message { get; private set; }
    }
}
