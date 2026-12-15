using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;      // add references: System.IO.Compression (.NET 4.5+)
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

/// <summary>
/// CCC duplicate Photo (LR-P) / Signature (LR-S) / Thumb (LR-T) check by Exam_ID using MD5.
/// Unique files  -> Unique_Files/...
/// Duplicates    -> Duplicate_Files/...   + Duplicate_Report.csv
/// Nothing is deleted or modified in Certificate_Exam_Application.
///
/// SETUP NOTES
///  1. Change ConnName to your connection-string name in Web.config.
///  2. Inherits BasePage like your existing page. If BasePage is not available, change it to ": Page".
///  3. Controls are declared below, so no .designer.cs is needed. If Visual Studio
///     generates a designer file, delete the "Controls" block below.
///  4. If Sir's existing MD5 helper differs from Md5Hex(), replace Md5Hex() with it
///     so hashes stay consistent.
/// </summary>
public partial class DownloadDataForCertificate : BasePage
{
    private const string ConnName = "NIELITConnection";   // <-- change to your name

    // ---- Controls (matching the .aspx) ----
    protected DropDownList ddlExam;
    protected CheckBox chkFinalOnly;
    protected RadioButtonList rblMode;
    protected Button btnCheck;
    protected Button btnDownload;
    protected Label lblMsg;
    protected GridView gvSummary;

    // Document definitions: DB column, document code, zip folder, file-name column
    private static readonly string[] DocColumns = { "Photo", "Signature", "Left_Thumb" };
    private static readonly string[] DocTypes   = { "LR-P", "LR-S", "LR-T" };
    private static readonly string[] DocFolders = { "Photos", "Signatures", "Thumbs" };

    private static string ConnStr
    {
        get { return ConfigurationManager.ConnectionStrings[ConnName].ConnectionString; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            LoadExamIds();
        }
    }

    // ------------------------------------------------------------------
    // UI events
    // ------------------------------------------------------------------
    protected void btnCheck_Click(object sender, EventArgs e)
    {
        long examId;
        if (!TryGetExamId(out examId)) return;

        try
        {
            int hashed = RunDuplicateCheck(examId, chkFinalOnly.Checked, KeepFirst());
            BindSummary(examId);
            ShowMessage(string.Format("Check complete. {0} files hashed for Exam ID {1}.", hashed, examId), true);
        }
        catch (Exception ex)
        {
            ShowMessage("Error: " + ex.Message, false);
        }
    }

    protected void btnDownload_Click(object sender, EventArgs e)
    {
        long examId;
        if (!TryGetExamId(out examId)) return;

        string tempZip = null;
        try
        {
            Server.ScriptTimeout = 3600;

            // 1. Always re-check first so the download reflects current data.
            RunDuplicateCheck(examId, chkFinalOnly.Checked, KeepFirst());
            BindSummary(examId);

            // 2. Build ZIP on disk (avoids holding thousands of photos in memory).
            string tempDir = Server.MapPath("~/App_Data");
            if (!Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);
            tempZip = Path.Combine(tempDir, "CCC_" + examId + "_" + Guid.NewGuid().ToString("N") + ".zip");

            BuildZip(examId, chkFinalOnly.Checked, tempZip);

            // 3. Stream to browser.
            string downloadName = "CCC_Exam_" + examId + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".zip";
            Response.Clear();
            Response.ContentType = "application/zip";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + downloadName);
            Response.AddHeader("Content-Length", new FileInfo(tempZip).Length.ToString());
            Response.TransmitFile(tempZip);
            Response.Flush();
            Response.SuppressContent = true;
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            ShowMessage("Error: " + ex.Message, false);
        }
        finally
        {
            // Best effort cleanup (file may still be streaming; failure is harmless).
            try { if (tempZip != null && File.Exists(tempZip)) File.Delete(tempZip); } catch { }
        }
    }

    // ------------------------------------------------------------------
    // Step 1: compute MD5 for LR-P / LR-S / LR-T, store, mark duplicates
    // ------------------------------------------------------------------
    private int RunDuplicateCheck(long examId, bool finalOnly, bool keepFirst)
    {
        DataTable dt = new DataTable();
        dt.Columns.Add("Exam_ID", typeof(long));
        dt.Columns.Add("Application_ID", typeof(long));
        dt.Columns.Add("Document_Type", typeof(string));
        dt.Columns.Add("File_Hash", typeof(string));
        dt.Columns.Add("File_Size", typeof(int));

        string sql =
            "SELECT ID, Photo, Signature, Left_Thumb " +
            "FROM dbo.Certificate_Exam_Application " +
            "WHERE Exam_ID = @Exam_ID " +
            (finalOnly ? "AND Final_Submitted = 1 " : "");

        using (SqlConnection con = new SqlConnection(ConnStr))
        {
            con.Open();

            // --- read + hash (one row in memory at a time) ---
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = 0;
                cmd.Parameters.AddWithValue("@Exam_ID", examId);

                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        long appId = Convert.ToInt64(rd["ID"]);
                        for (int i = 0; i < DocColumns.Length; i++)
                        {
                            if (rd.IsDBNull(i + 1)) continue;          // missing -> never treated as unique/duplicate
                            byte[] data = (byte[])rd.GetValue(i + 1);
                            if (data == null || data.Length == 0) continue;

                            dt.Rows.Add(examId, appId, DocTypes[i], Md5Hex(data), data.Length);
                        }
                    }
                }
            }

            // --- replace stored rows for this Exam_ID (re-runnable) ---
            using (SqlTransaction tx = con.BeginTransaction())
            {
                using (SqlCommand del = new SqlCommand(
                    "DELETE FROM dbo.CCC_Exam_Document_Hash WHERE Exam_ID = @Exam_ID", con, tx))
                {
                    del.Parameters.AddWithValue("@Exam_ID", examId);
                    del.ExecuteNonQuery();
                }

                using (SqlBulkCopy bc = new SqlBulkCopy(con, SqlBulkCopyOptions.Default, tx))
                {
                    bc.DestinationTableName = "dbo.CCC_Exam_Document_Hash";
                    bc.BulkCopyTimeout = 0;
                    bc.ColumnMappings.Add("Exam_ID", "Exam_ID");
                    bc.ColumnMappings.Add("Application_ID", "Application_ID");
                    bc.ColumnMappings.Add("Document_Type", "Document_Type");
                    bc.ColumnMappings.Add("File_Hash", "File_Hash");
                    bc.ColumnMappings.Add("File_Size", "File_Size");
                    bc.WriteToServer(dt);
                }

                using (SqlCommand mark = new SqlCommand("dbo.usp_CCC_Mark_Duplicates", con, tx))
                {
                    mark.CommandType = CommandType.StoredProcedure;
                    mark.CommandTimeout = 0;
                    mark.Parameters.AddWithValue("@Exam_ID", examId);
                    mark.Parameters.AddWithValue("@KeepFirst", keepFirst);
                    mark.ExecuteNonQuery();
                }

                tx.Commit();
            }
        }
        return dt.Rows.Count;
    }

    // ------------------------------------------------------------------
    // Step 2: build ZIP  (Unique_Files / Duplicate_Files / Duplicate_Report.csv)
    // ------------------------------------------------------------------
    private void BuildZip(long examId, bool finalOnly, string zipPath)
    {
        // status key "appId|LR-P" -> 0 = unique, >0 = duplicate group id
        Dictionary<string, long> status = new Dictionary<string, long>();
        using (SqlConnection con = new SqlConnection(ConnStr))
        {
            con.Open();
            using (SqlCommand cmd = new SqlCommand(
                "SELECT Application_ID, Document_Type, IsDuplicate, ISNULL(DuplicateGroupID,0) " +
                "FROM dbo.CCC_Exam_Document_Hash WHERE Exam_ID = @Exam_ID", con))
            {
                cmd.CommandTimeout = 0;
                cmd.Parameters.AddWithValue("@Exam_ID", examId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        bool isDup = Convert.ToBoolean(rd[2]);
                        status[rd[0].ToString() + "|" + rd[1].ToString()] = isDup ? Convert.ToInt64(rd[3]) : 0L;
                    }
                }
            }
        }

        string sql =
            "SELECT ID, Photo, Signature, Left_Thumb, " +
            "       Photo_File_Name, Signature_File_Name, Left_Thumb_File_Name " +
            "FROM dbo.Certificate_Exam_Application " +
            "WHERE Exam_ID = @Exam_ID " +
            (finalOnly ? "AND Final_Submitted = 1 " : "");

        using (FileStream fs = new FileStream(zipPath, FileMode.Create))
        using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
        using (SqlConnection con = new SqlConnection(ConnStr))
        {
            con.Open();
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = 0;
                cmd.Parameters.AddWithValue("@Exam_ID", examId);

                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string appId = rd["ID"].ToString();

                        for (int i = 0; i < DocColumns.Length; i++)
                        {
                            if (rd.IsDBNull(i + 1)) continue;
                            byte[] data = (byte[])rd.GetValue(i + 1);
                            if (data == null || data.Length == 0) continue;

                            long group;
                            if (!status.TryGetValue(appId + "|" + DocTypes[i], out group)) continue;

                            string fileName = rd.IsDBNull(i + 4) ? "" : rd.GetString(i + 4);
                            string ext = SafeExtension(fileName);

                            string entryPath;
                            if (group > 0)
                                entryPath = "Duplicate_Files/" + DocFolders[i] + "/G" + group + "_" + appId + ext;
                            else
                                entryPath = "Unique_Files/" + DocFolders[i] + "/" + appId + ext;

                            ZipArchiveEntry entry = zip.CreateEntry(entryPath, CompressionLevel.Fastest);
                            using (Stream es = entry.Open())
                            {
                                es.Write(data, 0, data.Length);
                            }
                        }
                    }
                }
            }

            // --- Duplicate_Report.csv ---
            DataTable report = new DataTable();
            using (SqlCommand cmd = new SqlCommand("dbo.usp_CCC_Get_Duplicate_Report", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 0;
                cmd.Parameters.AddWithValue("@Exam_ID", examId);
                new SqlDataAdapter(cmd).Fill(report);
            }

            ZipArchiveEntry rep = zip.CreateEntry("Duplicate_Report.csv", CompressionLevel.Optimal);
            using (StreamWriter sw = new StreamWriter(rep.Open(), new UTF8Encoding(true)))
            {
                sw.Write(ToCsv(report));
            }
        }
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------
    /// <summary>MD5 of the file bytes as 32-char lowercase hex.
    /// Replace with Sir's existing PhotoHash helper if its output format differs.</summary>
    private static string Md5Hex(byte[] data)
    {
        using (MD5 md5 = MD5.Create())
        {
            byte[] h = md5.ComputeHash(data);
            StringBuilder sb = new StringBuilder(32);
            foreach (byte b in h) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }

    private static string SafeExtension(string fileName)
    {
        string ext = "";
        try { ext = Path.GetExtension(fileName ?? ""); } catch { }
        if (string.IsNullOrEmpty(ext) || ext.Length > 6) return ".jpg";
        foreach (char c in ext.Substring(1))
            if (!char.IsLetterOrDigit(c)) return ".jpg";
        return ext.ToLowerInvariant();
    }

    private static string ToCsv(DataTable dt)
    {
        StringBuilder sb = new StringBuilder();
        for (int c = 0; c < dt.Columns.Count; c++)
        {
            if (c > 0) sb.Append(',');
            sb.Append(CsvCell(dt.Columns[c].ColumnName));
        }
        sb.AppendLine();
        foreach (DataRow r in dt.Rows)
        {
            for (int c = 0; c < dt.Columns.Count; c++)
            {
                if (c > 0) sb.Append(',');
                sb.Append(CsvCell(r[c] == DBNull.Value ? "" : r[c].ToString()));
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string CsvCell(string v)
    {
        // Guard against spreadsheet formula injection from user-entered names.
        if (v.Length > 0 && (v[0] == '=' || v[0] == '+' || v[0] == '-' || v[0] == '@')) v = "'" + v;
        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }

    private void LoadExamIds()
    {
        using (SqlConnection con = new SqlConnection(ConnStr))
        using (SqlCommand cmd = new SqlCommand(
            "SELECT DISTINCT Exam_ID FROM dbo.Certificate_Exam_Application " +
            "WHERE Exam_ID IS NOT NULL ORDER BY Exam_ID DESC", con))
        {
            con.Open();
            DataTable dt = new DataTable();
            new SqlDataAdapter(cmd).Fill(dt);
            ddlExam.DataSource = dt;
            ddlExam.DataTextField = "Exam_ID";
            ddlExam.DataValueField = "Exam_ID";
            ddlExam.DataBind();
            ddlExam.Items.Insert(0, new ListItem("-- Select Exam ID --", ""));
        }
    }

    private void BindSummary(long examId)
    {
        using (SqlConnection con = new SqlConnection(ConnStr))
        using (SqlCommand cmd = new SqlCommand("dbo.usp_CCC_Get_Duplicate_Summary", con))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Exam_ID", examId);
            cmd.Parameters.AddWithValue("@FinalOnly", chkFinalOnly.Checked);
            DataTable dt = new DataTable();
            new SqlDataAdapter(cmd).Fill(dt);
            gvSummary.DataSource = dt;
            gvSummary.DataBind();
        }
    }

    private bool KeepFirst()
    {
        return rblMode.SelectedValue == "1";
    }

    private bool TryGetExamId(out long examId)
    {
        examId = 0;
        if (!long.TryParse(ddlExam.SelectedValue, out examId))
        {
            ShowMessage("Please select an Exam ID.", false);
            return false;
        }
        return true;
    }

    private void ShowMessage(string text, bool ok)
    {
        lblMsg.CssClass = ok ? "msg-ok" : "msg-err";
        lblMsg.Text = Server.HtmlEncode(text);
    }
}
