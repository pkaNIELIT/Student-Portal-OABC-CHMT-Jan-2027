using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.UI;
using EConnect.DAL;

public partial class BLOB_Security_FileBlob : Page
{
    private const int MaxPdfBytes = 10 * 1024 * 1024;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!Page.IsPostBack)
        {
            lblMessage.Text = string.Empty;
        }
    }

    protected void btnUpload_Click(object sender, EventArgs e)
    {
        try
        {
            lblMessage.Text = string.Empty;

            if (!fuPdf.HasFile)
            {
                ShowMessage("Please select a PDF file.", true);
                return;
            }

            if (!IsPdfFile(fuPdf.FileName, fuPdf.PostedFile.ContentType))
            {
                ShowMessage("Only PDF files are allowed.", true);
                return;
            }

            if (fuPdf.PostedFile.ContentLength <= 0 || fuPdf.PostedFile.ContentLength > MaxPdfBytes)
            {
                ShowMessage("PDF file size must be between 1 byte and 10 MB.", true);
                return;
            }

            byte[] fileBytes = ReadPostedFileBytes(fuPdf.PostedFile);
            string nonce = CreateNonce();
            string encryptedText = EncryptFileBytes(fileBytes, nonce);
            byte[] encryptedBlob = Encoding.UTF8.GetBytes(encryptedText);
            string fileName = Path.GetFileName(fuPdf.FileName);
            int fileId = SaveEncryptedFile(fileName, fuPdf.PostedFile.ContentType, encryptedBlob, nonce);

            txtFileId.Text = fileId.ToString();
            ShowMessage("File uploaded successfully. File ID: " + fileId, false);
        }
        catch (Exception ex)
        {
            ShowMessage("Upload failed: " + ex.Message, true);
        }
    }

    protected void btnDownload_Click(object sender, EventArgs e)
    {
        try
        {
            lblMessage.Text = string.Empty;

            int fileId;
            if (!int.TryParse(txtFileId.Text, out fileId) || fileId <= 0)
            {
                ShowMessage("Please enter a valid File ID.", true);
                return;
            }

            StoredFile storedFile = GetEncryptedFile(fileId);
            if (storedFile == null)
            {
                ShowMessage("No file found for the entered File ID.", true);
                return;
            }

            string encryptedText = Encoding.UTF8.GetString(storedFile.EncryptedFile);
            byte[] fileBytes = DecryptFileBytes(encryptedText, storedFile.EncryptionNonce);
            DownloadPdf(storedFile.FileName, fileBytes);
        }
        catch (Exception ex)
        {
            ShowMessage("Download failed: " + ex.Message, true);
        }
    }

    private static bool IsPdfFile(string fileName, string contentType)
    {
        string extension = Path.GetExtension(fileName);
        return string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase)
            && (string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase)
                || string.Equals(contentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase));
    }

    private static byte[] ReadPostedFileBytes(HttpPostedFile postedFile)
    {
        using (BinaryReader reader = new BinaryReader(postedFile.InputStream))
        {
            return reader.ReadBytes(postedFile.ContentLength);
        }
    }

    private static string EncryptFileBytes(byte[] fileBytes, string nonce)
    {
        CryptoHelper cryptoHelper = new CryptoHelper();
        string fileBase64 = Convert.ToBase64String(fileBytes);
        return cryptoHelper.EncryptWithChaCha(fileBase64, GetEncryptionKey(), nonce);
    }

    private static byte[] DecryptFileBytes(string encryptedText, string nonce)
    {
        CryptoHelper cryptoHelper = new CryptoHelper();
        string fileBase64 = cryptoHelper.DecryptWithChaCha(encryptedText, GetEncryptionKey(), nonce);
        return Convert.FromBase64String(fileBase64);
    }

    private static int SaveEncryptedFile(string fileName, string contentType, byte[] encryptedFile, string nonce)
    {
        using (EConnectContext context = new EConnectContext())
        using (SqlCommand command = (SqlCommand)context.Database.Connection.CreateCommand())
        {
            command.CommandText = "dbo.usp_UploadedBlobFiles_Insert";
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value = fileName;
            command.Parameters.Add("@ContentType", SqlDbType.NVarChar, 100).Value = contentType;
            command.Parameters.Add("@EncryptedFile", SqlDbType.VarBinary, -1).Value = encryptedFile;
            command.Parameters.Add("@EncryptionNonce", SqlDbType.NVarChar, 50).Value = nonce;

            if (command.Connection.State != ConnectionState.Open)
            {
                command.Connection.Open();
            }

            return Convert.ToInt32(command.ExecuteScalar());
        }
    }

    private static StoredFile GetEncryptedFile(int fileId)
    {
        using (EConnectContext context = new EConnectContext())
        using (SqlCommand command = (SqlCommand)context.Database.Connection.CreateCommand())
        {
            command.CommandText = "dbo.usp_UploadedBlobFiles_GetById";
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@Id", SqlDbType.Int).Value = fileId;

            if (command.Connection.State != ConnectionState.Open)
            {
                command.Connection.Open();
            }

            using (SqlDataReader reader = command.ExecuteReader(CommandBehavior.SingleRow))
            {
                if (!reader.Read())
                {
                    return null;
                }

                return new StoredFile
                {
                    FileName = Convert.ToString(reader["FileName"]),
                    ContentType = Convert.ToString(reader["ContentType"]),
                    EncryptedFile = (byte[])reader["EncryptedFile"],
                    EncryptionNonce = Convert.ToString(reader["EncryptionNonce"])
                };
            }
        }
    }

    private static string GetEncryptionKey()
    {
        string encryptionKey = System.Configuration.ConfigurationManager.AppSettings["KeyValue"];
        if (string.IsNullOrWhiteSpace(encryptionKey))
        {
            throw new InvalidOperationException("KeyValue is missing in Web.config appSettings.");
        }

        return encryptionKey;
    }

    private static string CreateNonce()
    {
        byte[] nonceBytes = new byte[12];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(nonceBytes);
        }

        return Convert.ToBase64String(nonceBytes);
    }

    private static void DownloadPdf(string fileName, byte[] fileBytes)
    {
        HttpResponse response = HttpContext.Current.Response;
        response.Clear();
        response.ContentType = "application/pdf";
        response.AddHeader("Content-Disposition", "attachment; filename=\"" + Path.GetFileName(fileName) + "\"");
        response.AddHeader("Content-Length", fileBytes.Length.ToString());
        response.BinaryWrite(fileBytes);
        response.Flush();
        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    private void ShowMessage(string message, bool isError)
    {
        lblMessage.ForeColor = isError ? System.Drawing.Color.Red : System.Drawing.Color.Green;
        lblMessage.Text = Server.HtmlEncode(message);
    }

    private sealed class StoredFile
    {
        public string FileName { get; set; }
        public string ContentType { get; set; }
        public byte[] EncryptedFile { get; set; }
        public string EncryptionNonce { get; set; }
    }
}
