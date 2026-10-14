using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

/// <summary>
/// Upload / Replace / Download of the signed consent form PDF of ONE venue.
/// Stored directly in the share folder:  [ConsentRootPath] \ [Venue code].pdf
/// (no Year / Month / RC / City sub-folders).
/// Uploading again for the same venue replaces the old PDF.
/// The box is shown only after "Submit and Generate PDF" was clicked at least once for the venue
/// (table Exam_Venue_Consent_Submit, filled by RecordSubmit) - or when a PDF already exists.
/// Usage:  set VenueId on every request (the pages do this in Page_Load).
///
/// web.config  (inside appSettings):
///   <add key="ConsentRootPath" value="\\172.16.60.76\ESConsentForm" />
/// The account running the site needs Modify permission on that share.
/// </summary>
public partial class ConsentUploadPanel : System.Web.UI.UserControl
{
    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    private const int MaxFileMb = 10;
    private const string DefaultRoot = @"\\172.16.60.76\ESConsentForm";   // used only if web.config has no ConsentRootPath

    public int VenueId
    {
        get { object o = ViewState["CUP_VenueId"]; return o == null ? 0 : (int)o; }
        set { ViewState["CUP_VenueId"] = value; }
    }

    private bool ReplaceMode
    {
        get { object o = ViewState["CUP_Replace"]; return o != null && (bool)o; }
        set { ViewState["CUP_Replace"] = value; }
    }

    private class Target
    {
        public string Folder;        // the share folder (ESConsentForm)
        public string FilePath;      // ESConsentForm\VenueCode.pdf
        public string VenueCode;
        public string ExistingPath;  // FilePath if the PDF already exists, otherwise null
    }

    // Only the person who passed the OTP check for THIS venue may upload / download.
    private bool Authorized()
    {
        object o = Session["VerifiedVenueId"];
        return VenueId > 0 && o != null && o.ToString() == VenueId.ToString();
    }

    #region "Submit and Generate PDF was clicked" marker

    private static string ConnString()
    {
        return ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    }

    /// <summary>Call after the acceptance form was saved. Never throws (a failure must not stop the PDF).</summary>
    public static void RecordSubmit(int venueId, int acceptanceId)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(ConnString()))
            using (SqlCommand cmd = new SqlCommand(
                @"IF EXISTS (SELECT 1 FROM Exam_Venue_Consent_Submit WHERE Venue_ID = @v)
                      UPDATE Exam_Venue_Consent_Submit
                      SET Last_Submit_On = GETDATE(), Last_Acceptance_ID = @a, Submit_Count = Submit_Count + 1
                      WHERE Venue_ID = @v;
                  ELSE
                      INSERT INTO Exam_Venue_Consent_Submit (Venue_ID, Last_Acceptance_ID) VALUES (@v, @a);", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                cmd.Parameters.AddWithValue("@a", acceptanceId > 0 ? (object)acceptanceId : DBNull.Value);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel.RecordSubmit: " + ex);
        }
    }

    /// <summary>Saves who/when/where of the signed PDF upload. Never throws.</summary>
    private void RecordUpload(string filePath, int sizeKb)
    {
        try
        {
            string by = Session["OtpVerifiedBy"] != null ? Session["OtpVerifiedBy"].ToString() : "ES";
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                @"IF EXISTS (SELECT 1 FROM Exam_Venue_Consent_Submit WHERE Venue_ID = @v)
                  UPDATE Exam_Venue_Consent_Submit
                  SET Upload_On = GETDATE(), Upload_Count = Upload_Count + 1,
                      Upload_File_Path = @p, Upload_File_KB = @kb, Upload_By = @by, Upload_IP = @ip
                  WHERE Venue_ID = @v;
              ELSE
                  INSERT INTO Exam_Venue_Consent_Submit (Venue_ID, Upload_On, Upload_Count, Upload_File_Path, Upload_File_KB, Upload_By, Upload_IP)
                  VALUES (@v, GETDATE(), 1, @p, @kb, @by, @ip);", conn))
            {
                cmd.Parameters.AddWithValue("@v", VenueId);
                cmd.Parameters.AddWithValue("@p", filePath);
                cmd.Parameters.AddWithValue("@kb", sizeKb);
                cmd.Parameters.AddWithValue("@by", by);
                cmd.Parameters.AddWithValue("@ip", Request.UserHostAddress ?? "");
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel.RecordUpload: " + ex);
        }
    }

    private bool HasSubmitted()
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TOP 1 1 FROM Exam_Venue_Consent_Submit WHERE Venue_ID = @v", conn))
            {
                cmd.Parameters.AddWithValue("@v", VenueId);
                conn.Open();
                return cmd.ExecuteScalar() != null;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel.HasSubmitted (was 02_Exam_Venue_Consent_Submit.sql run?): " + ex.Message);
            return false;
        }
    }

    #endregion

    #region Path building

    private static string RootPath()
    {
        string root = ConfigurationManager.AppSettings["ConsentRootPath"];
        return string.IsNullOrWhiteSpace(root) ? DefaultRoot : root.Trim();
    }

    // Removes everything that is not allowed in a folder / file name.
    private static string Clean(string s, string fallback)
    {
        s = (s ?? "").Trim();
        foreach (char c in Path.GetInvalidFileNameChars())
            s = s.Replace(c.ToString(), "");
        s = s.Replace("..", "").Trim().TrimEnd('.', ' ');
        return s.Length == 0 ? fallback : s;
    }

    private bool TryGetTarget(out Target t, out string error)
    {
        t = null; error = "";
        string venueCode = "";

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT TOP 1 v.venue_code
              FROM Exam_Venues v
              WHERE v.venue_id = @venue_id AND v.RC_IsActive = 1", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", VenueId);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) { error = "Venue not found."; return false; }
                venueCode = r["venue_code"] == DBNull.Value ? "" : r["venue_code"].ToString();
            }
        }

        if (string.IsNullOrWhiteSpace(venueCode))
        {
            error = "Venue code is not set for this venue. Please contact your Regional Centre.";
            return false;
        }

        string root = RootPath();
        string code = Clean(venueCode, "VENUE-" + VenueId);
        string filePath = Path.Combine(root, code + ".pdf");      // ESConsentForm\VenueCode.pdf

        t = new Target
        {
            Folder = root,
            VenueCode = code,
            FilePath = filePath,
            ExistingPath = File.Exists(filePath) ? filePath : null
        };
        return true;
    }

    #endregion

    #region Show status

    protected void Page_PreRender(object sender, EventArgs e)
    {
        litMaxMb.Text = MaxFileMb.ToString();
        pnlExisting.Visible = false;
        pnlUpload.Visible = false;

        if (!Authorized())
        {
            lblStatus.Text = "Your verification has expired. Please open the link again and verify the OTP.";
            lblStatus.CssClass = "cup-status-no";
            return;
        }

        Target t; string err;
        try
        {
            bool gotTarget = TryGetTarget(out t, out err);
            bool exists = gotTarget && t.ExistingPath != null;

            // Not submitted even once (and no PDF from before): no upload option at all.
            if (!exists && !HasSubmitted())
            {
                this.Visible = false;
                return;
            }

            if (!gotTarget)
            {
                lblStatus.Text = err;
                lblStatus.CssClass = "cup-status-no";
                return;
            }

            if (exists)
            {
                FileInfo fi = new FileInfo(t.ExistingPath);
                lblStatus.Text = "Consent form uploaded on " + fi.LastWriteTime.ToString("dd-MMM-yyyy hh:mm tt") +
                                 " (" + Math.Max(1, fi.Length / 1024) + " KB).";
                lblStatus.CssClass = "cup-status-yes";
                pnlExisting.Visible = !ReplaceMode;
                pnlUpload.Visible = ReplaceMode;
                btnUpload.Text = "Upload new PDF";
                btnCancelReplace.Visible = true;
            }
            else
            {
                lblStatus.Text = "Consent form is not uploaded yet.";
                lblStatus.CssClass = "cup-status-no";
                pnlUpload.Visible = true;
                btnUpload.Text = "Upload PDF";
                btnCancelReplace.Visible = false;       // nothing to go back to
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel status: " + ex);
            lblStatus.Text = "The consent form storage is not reachable right now. Please try again later or contact the administrator.";
            lblStatus.CssClass = "cup-status-no";
        }
    }

    private void Msg(string text, bool ok)
    {
        lblMsg.Text = text;
        lblMsg.CssClass = ok ? "cup-msg-ok" : "cup-msg-err";
    }

    // Real error goes to App_Data\upload_error.log and the trace - never to the page.
    private void LogUploadError(string where, string path, Exception ex)
    {
        System.Diagnostics.Trace.TraceError("ConsentUploadPanel " + where + " (" + path + "): " + ex);
        try
        {
            File.AppendAllText(Server.MapPath("~/App_Data/upload_error.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | venue " + VenueId + " | " + where + " | " + path + " | " + ex + Environment.NewLine);
        }
        catch { }
    }

    #endregion

    #region Buttons

    protected void btnReplace_Click(object sender, EventArgs e)
    {
        if (!Authorized()) return;
        lblMsg.Text = "";
        ReplaceMode = true;
    }

    protected void btnCancelReplace_Click(object sender, EventArgs e)
    {
        lblMsg.Text = "";
        ReplaceMode = false;
    }

    protected void btnUpload_Click(object sender, EventArgs e)
    {
        if (!Authorized()) return;

        if (!fuPdf.HasFile) { Msg("Please choose a PDF file first.", false); return; }

        string fileName = fuPdf.FileName ?? "";
        if (!string.Equals(Path.GetExtension(fileName), ".pdf", StringComparison.OrdinalIgnoreCase))
        { Msg("Only a PDF file is allowed.", false); return; }

        int len = fuPdf.PostedFile.ContentLength;
        if (len <= 0) { Msg("The selected file is empty.", false); return; }
        if (len > MaxFileMb * 1024 * 1024) { Msg("File is too large. Maximum size is " + MaxFileMb + " MB.", false); return; }

        byte[] data = fuPdf.FileBytes;
        // a real PDF always starts with "%PDF-"  (the file extension alone can be faked)
        if (data.Length < 5 || data[0] != 0x25 || data[1] != 0x50 || data[2] != 0x44 || data[3] != 0x46 || data[4] != 0x2D)
        { Msg("The selected file is not a valid PDF.", false); return; }

        Target t; string err;
        try
        {
            if (!TryGetTarget(out t, out err)) { Msg(err, false); return; }
        }
        catch (Exception ex)
        {
            LogUploadError("TryGetTarget", "", ex);
            Msg("The file could not be saved on the server. Please try again or contact the administrator.", false);
            return;
        }

        bool replacing = t.ExistingPath != null;
        if (!replacing && !HasSubmitted())
        { Msg("Please click Submit and Generate PDF first.", false); return; }

        string tmp = Path.Combine(t.Folder, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            // the ESConsentForm folder itself is not created here: it is the shared folder on the other PC
            // write to a temp file first, so a failed upload never destroys the existing PDF
            File.WriteAllBytes(tmp, data);

            // ESConsentForm\VenueCode.pdf  (overwrites the old one)
            File.Copy(tmp, t.FilePath, true);
            File.Delete(tmp);

            RecordUpload(t.FilePath, Math.Max(1, data.Length / 1024));

            ReplaceMode = false;
            Msg(replacing ? "PDF replaced successfully." : "PDF uploaded successfully.", true);
        }
        catch (Exception ex)
        {
            LogUploadError("Save", t.FilePath, ex);
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            Msg("The file could not be saved on the server. Please try again or contact the administrator.", false);
        }
    }

    protected void btnDownload_Click(object sender, EventArgs e)
    {
        if (!Authorized()) return;

        Target t; string err;
        try
        {
            if (!TryGetTarget(out t, out err) || t.ExistingPath == null)
            { Msg(string.IsNullOrEmpty(err) ? "No PDF found." : err, false); return; }

            HttpResponse r = Response;
            r.Clear();
            r.ContentType = "application/pdf";
            r.AddHeader("Content-Disposition", "attachment; filename=\"" + t.VenueCode + "_ConsentForm.pdf\"");
            r.AddHeader("Content-Length", new FileInfo(t.ExistingPath).Length.ToString());
            r.TransmitFile(t.ExistingPath);
            r.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            LogUploadError("Download", "", ex);
            Msg("The file could not be read from the server. Please try again or contact the administrator.", false);
        }
    }

    #endregion
}