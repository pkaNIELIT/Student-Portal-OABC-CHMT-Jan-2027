using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

/// <summary>
/// Upload / Replace / Download of the signed consent form PDF of ONE venue.
/// Stored at:  [ConsentRootPath] \ Year \ Month \ RC name \ City code \ Venue code \ [Venue code].pdf
/// Every upload is also kept as [Venue code]_v1.pdf, _v2.pdf ...; [Venue code].pdf is a copy of the newest one.
/// The box is shown only after "Submit and Generate PDF" was clicked at least once for the venue
/// (table Exam_Venue_Consent_Submit, filled by RecordSubmit) - or when a PDF already exists.
/// Usage:  set VenueId on every request (the pages do this in Page_Load).
/// </summary>
public partial class ConsentUploadPanel : System.Web.UI.UserControl
{
    protected Panel pnlSystem;
    protected Label lblSysInfo;
    protected HyperLink hlSystemPdf;
    protected Label lblStatus;
    protected Label lblOutdated;
    protected Panel pnlExisting;
    protected Panel pnlUpload;
    protected FileUpload fuPdf;
    protected Button btnUpload;
    protected Button btnCancelReplace;
    protected Literal litMaxMb;
    protected Label lblMsg;

    private readonly string connStr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;

    private const int MaxFileMb = 1;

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
        public string Folder;
        public string FilePath;
        public string VenueCode;
    }

    // Only the person who passed the OTP check for THIS venue may upload / download.
    private bool Authorized()
    {
        object o = Session["VerifiedVenueId"];
        return VenueId > 0 && o != null && o.ToString() == VenueId.ToString();
    }

    private bool Frozen()
    {
        string m;
        return ConsentFreezeGuard.IsBlocked(VenueId, out m);
    }

    // ===================== Form version tracking (all in Exam_Venue_Consent_Submit, one row per venue) =====================
    //   Form_Version       : +1 on every Submit of a CHANGED form (RecordSubmit gets a new acceptance ID)
    //   Signed_Version     : Form_Version at the moment the signed PDF was uploaded (RecordSigned)
    //   Signed_Uploaded_On : upload time
    // Re-upload needed = a signed PDF exists AND Form_Version > Signed_Version  (see IsOutdated).

    // The ONE rule used everywhere (ES page, ConsentUpload page, RC dashboard).
    // signedVersion 0 = unknown (signed PDF from before this tracking) -> treated as version 1.
    public static bool IsOutdated(int formVersion, int signedVersion)
    {
        int signedAs = signedVersion > 0 ? signedVersion : 1;
        return formVersion > signedAs;
    }

    // Latest saved form of the venue (for the system PDF) + Form_Version + Signed_Version. ONE query.
    // Never throws: a missing table / column gives 0 (nothing is shown, nothing breaks).
    public static void GetConsentInfo(int venueId, out int acceptanceId, out int latestVersion, out int signedVersion)
    {
        acceptanceId = 0; latestVersion = 0; signedVersion = 0;
        try
        {
            using (SqlConnection conn = new SqlConnection(ConnString()))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP 1
                         ISNULL(cs.Last_Acceptance_ID, (SELECT MAX(a.ID) FROM dbo.Venue_ES_Acceptance a WHERE a.venue_id = @v)) AS acc_id,
                         ISNULL(cs.Form_Version, 0)   AS form_ver,
                         ISNULL(cs.Signed_Version, 0) AS signed_ver
                  FROM (SELECT 1 AS x) d
                  LEFT JOIN dbo.Exam_Venue_Consent_Submit cs ON cs.Venue_ID = @v
                  ORDER BY cs.Last_Submit_On DESC", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        if (r["acc_id"] != DBNull.Value) int.TryParse(r["acc_id"].ToString(), out acceptanceId);
                        latestVersion = Convert.ToInt32(r["form_ver"]);
                        signedVersion = Convert.ToInt32(r["signed_ver"]);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // e.g. the SQL script is not run yet: still find the latest form, so the System PDF keeps working
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel.GetConsentInfo: " + ex);
            latestVersion = 0; signedVersion = 0;
            try
            {
                using (SqlConnection conn = new SqlConnection(ConnString()))
                using (SqlCommand cmd = new SqlCommand("SELECT MAX(ID) FROM dbo.Venue_ES_Acceptance WHERE venue_id = @v", conn))
                {
                    cmd.Parameters.AddWithValue("@v", venueId);
                    conn.Open();
                    object o = cmd.ExecuteScalar();
                    if (o != null && o != DBNull.Value) int.TryParse(o.ToString(), out acceptanceId);
                }
            }
            catch { acceptanceId = 0; }
        }
    }

    // Saves which form version the uploaded signed PDF belongs to (+ upload time).
    private static bool RecordSigned(int venueId, int uploadNo, string filePath, int fileKb, string ip)
    {
        try
        {
            using (SqlConnection conn = new SqlConnection(ConnString()))
            using (SqlCommand cmd = new SqlCommand(
                @"IF EXISTS (SELECT 1 FROM dbo.Exam_Venue_Consent_Submit WHERE Venue_ID = @v)
                      UPDATE dbo.Exam_Venue_Consent_Submit
                      SET Signed_Version = CASE WHEN ISNULL(Form_Version, 0) > 0 THEN Form_Version ELSE 1 END,
                          Signed_Uploaded_On = GETDATE(),
                          Upload_On = GETDATE(), Upload_Count = @n, Upload_File_Path = @p, Upload_File_KB = @kb, Upload_IP = @ip
                      WHERE Venue_ID = @v;
                  ELSE
                      INSERT INTO dbo.Exam_Venue_Consent_Submit (Venue_ID, Last_Acceptance_ID, Form_Version, Signed_Version, Signed_Uploaded_On,
                                                                 Upload_On, Upload_Count, Upload_File_Path, Upload_File_KB, Upload_IP)
                                            VALUES (@v, NULL, 1, 1, GETDATE(), GETDATE(), @n, @p, @kb, @ip);

                  -- ES uploaded the signed PDF -> mark the venue as 1 (only if still 0 / NULL;
                  -- 2, 3, 4 and -3 are never changed by an upload)
                  UPDATE dbo.Exam_Venues SET Is_Finalized = 1
                  WHERE Venue_ID = @v AND ISNULL(Is_Finalized, 0) = 0;", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                cmd.Parameters.AddWithValue("@n", uploadNo);
                cmd.Parameters.AddWithValue("@p", (filePath ?? "").Length > 500 ? filePath.Substring(0, 500) : (filePath ?? ""));
                cmd.Parameters.AddWithValue("@kb", fileKb);
                cmd.Parameters.AddWithValue("@ip", string.IsNullOrEmpty(ip) ? (object)DBNull.Value : (ip.Length > 50 ? ip.Substring(0, 50) : ip));
                conn.Open();
                cmd.ExecuteNonQuery();
                return true;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel.RecordSigned: " + ex);
            return false;
        }
    }

    // Highest N of the saved <code>_v<N>.pdf files in the venue folder (0 = none yet).
    public static int MaxUploadVersion(string folder, string code)
    {
        int max = 0;
        if (!Directory.Exists(folder)) return 0;
        foreach (string p in Directory.GetFiles(folder, code + "_v*.pdf"))
        {
            string n = Path.GetFileNameWithoutExtension(p).Substring(code.Length + 2);
            int v;
            if (int.TryParse(n, out v) && v > max) max = v;
        }
        return max;
    }

    // true when a signed PDF exists but the ES submitted a changed form after uploading it.
    public bool IsSignedOutdated()
    {
        if (!Authorized()) return false;
        try
        {
            Target t; string err;
            if (!TryGetTarget(out t, out err) || !File.Exists(t.FilePath)) return false;
        }
        catch { return false; }

        int accId, latestVer, signedVer;
        GetConsentInfo(VenueId, out accId, out latestVer, out signedVer);
        return IsOutdated(latestVer, signedVer);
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
                // Form_Version goes up only when the form really changed = a NEW acceptance ID was saved.
                // "Submit without any change" re-uses the last acceptance ID -> version stays the same.
                @"IF EXISTS (SELECT 1 FROM Exam_Venue_Consent_Submit WHERE Venue_ID = @v)
                      UPDATE Exam_Venue_Consent_Submit
                      SET Form_Version = ISNULL(Form_Version, 0) +
                              CASE WHEN ISNULL(Form_Version, 0) = 0 THEN 1
                                   WHEN @a IS NOT NULL AND ISNULL(Last_Acceptance_ID, 0) <> @a THEN 1
                                   ELSE 0 END,
                          Last_Submit_On = GETDATE(),
                          Last_Acceptance_ID = ISNULL(@a, Last_Acceptance_ID),
                          Submit_Count = Submit_Count + 1
                      WHERE Venue_ID = @v;
                  ELSE
                      INSERT INTO Exam_Venue_Consent_Submit (Venue_ID, Last_Acceptance_ID, Form_Version) VALUES (@v, @a, 1);", conn))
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
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel.HasSubmitted: " + ex.Message);
            return false;
        }
    }

    #endregion

    #region Path building

    private static string RootPath()
    {
        string root = ConfigurationManager.AppSettings["ConsentRootPath"];
        return string.IsNullOrWhiteSpace(root) ? "" : root.Trim();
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
        int year = 0, month = 0;
        string venueCode = "", cityCode = "", rcName = "";

        using (SqlConnection conn = new SqlConnection(connStr))
        using (SqlCommand cmd = new SqlCommand(
            @"SELECT TOP 1 v.Exam_Year, v.Exam_Month, v.venue_code, ec.Code AS city_code, rc.Name AS rc_name
              FROM Exam_Venues v
              LEFT JOIN Exam_Center ec ON ec.id = v.Exam_Centre_ID
              LEFT JOIN Regional_Center rc ON rc.ID = v.Rc_ID
              WHERE v.venue_id = @venue_id AND v.RC_IsActive = 1", conn))
        {
            cmd.Parameters.AddWithValue("@venue_id", VenueId);
            conn.Open();
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) { error = "Venue not found."; return false; }
                if (r["Exam_Year"] != DBNull.Value) int.TryParse(r["Exam_Year"].ToString(), out year);
                if (r["Exam_Month"] != DBNull.Value) int.TryParse(r["Exam_Month"].ToString(), out month);
                venueCode = r["venue_code"] == DBNull.Value ? "" : r["venue_code"].ToString();
                cityCode = r["city_code"] == DBNull.Value ? "" : r["city_code"].ToString();
                rcName = r["rc_name"] == DBNull.Value ? "" : r["rc_name"].ToString();
            }
        }

        if (year <= 0 || month < 1 || month > 12)
        {
            error = "Exam year / month is not set for this venue. Please contact your Regional Centre.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(venueCode))
        {
            error = "Venue code is not set for this venue. Please contact your Regional Centre.";
            return false;
        }

        string root = RootPath();
        if (root.Length == 0)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel: ConsentRootPath is not set in web.config appSettings.");
            error = "The consent form storage is not configured. Please contact the administrator.";
            return false;
        }
        string code = Clean(venueCode, "VENUE-" + VenueId);
        string folder = Path.Combine(root,
            year.ToString(),
            month.ToString("00"),
            Clean(rcName, "RC"),
            Clean(cityCode, "CITY"),
            code);

        // safety net: the final folder must really be inside the root folder
        string fullRoot = Path.GetFullPath(root).TrimEnd('\\') + "\\";
        string fullFolder = Path.GetFullPath(folder);
        if (!(fullFolder + "\\").StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            error = "Invalid storage path.";
            return false;
        }

        t = new Target { Folder = fullFolder, VenueCode = code, FilePath = Path.Combine(fullFolder, code + ".pdf") };
        return true;
    }

    #endregion

    #region Show status

    protected void Page_PreRender(object sender, EventArgs e)
    {
        litMaxMb.Text = MaxFileMb.ToString();
        pnlExisting.Visible = false;
        pnlUpload.Visible = false;
        pnlSystem.Visible = false;
        lblOutdated.Visible = false;

        if (!Authorized())
        {
            lblStatus.Text = "Your verification has expired. Please open the link again and verify the OTP.";
            lblStatus.CssClass = "cup-status-no";
            return;
        }

        string frozenMsg;
        if (ConsentFreezeGuard.IsBlocked(VenueId, out frozenMsg))
        {
            lblStatus.Text = frozenMsg;
            lblStatus.CssClass = "cup-status-no";
            return;
        }

        Target t; string err;
        try
        {
            bool gotTarget = TryGetTarget(out t, out err);
            bool exists = gotTarget && File.Exists(t.FilePath);

            // Not submitted even once (and no PDF from before): no upload option at all.
            if (!exists && !HasSubmitted())
            {
                this.Visible = false;
                return;
            }

            // system generated (unsigned) PDF of the last saved form
            int accId, latestVer, signedVer;
            GetConsentInfo(VenueId, out accId, out latestVer, out signedVer);
            if (accId > 0)
            {
                pnlSystem.Visible = true;
                hlSystemPdf.NavigateUrl = ResolveUrl("~/HO/ExamSuperintendentAcceptance_Pdf.aspx") + "?id=" +
                    HttpUtility.UrlEncode(EncryptDecrypt.EncryptString(accId.ToString())) + "&mode=download";
                lblSysInfo.Text = latestVer > 0 ? "Latest saved form: version " + latestVer + "." : "Latest saved form.";
            }

            if (!gotTarget)
            {
                lblStatus.Text = err;
                lblStatus.CssClass = "cup-status-no";
                return;
            }

            if (exists)
            {
                FileInfo fi = new FileInfo(t.FilePath);
                int upNo = MaxUploadVersion(t.Folder, t.VenueCode);
                lblStatus.Text = "Consent form uploaded on " + fi.LastWriteTime.ToString("dd-MMM-yyyy hh:mm tt") +
                                 " (" + Math.Max(1, fi.Length / 1024) + " KB)" + (upNo > 0 ? " - upload no. " + upNo : "") + ".";
                lblStatus.CssClass = "cup-status-yes";
                if (IsOutdated(latestVer, signedVer))
                {
                    lblStatus.CssClass = "cup-status-no";
                    lblOutdated.Visible = true;
                }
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
        lblMsg.Text = HttpUtility.HtmlEncode(text);
        lblMsg.CssClass = ok ? "cup-msg-ok" : "cup-msg-err";
    }

    // The real error goes to the trace only - never to the page.
    private void LogUploadError(string where, string path, Exception ex)
    {
        System.Diagnostics.Trace.TraceError("ConsentUploadPanel " + where + " (venue " + VenueId + ", " + path + "): " + ex);
    }

    #endregion

    #region Buttons

    protected void btnReplace_Click(object sender, EventArgs e)
    {
        if (!Authorized() || Frozen()) return;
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
        lblMsg.Text = "";

        if (!Authorized())
        {
            Msg("Your verification has expired. Please open the link again and verify the OTP.", false);
            return;
        }
        if (Frozen())
        {
            Msg(ConsentFreezeGuard.FrozenMessage, false);
            return;
        }

        // ---- checks on the chosen file ----
        HttpPostedFile f = fuPdf.PostedFile;
        if (!fuPdf.HasFile || f == null || f.ContentLength == 0)
        {
            Msg("Please choose a PDF file.", false);
            return;
        }
        if (f.ContentLength > MaxFileMb * 1024 * 1024)
        {
            Msg("The file is too large. Maximum size is " + MaxFileMb + " MB.", false);
            return;
        }
        if (!Path.GetExtension(f.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            Msg("Only a PDF file is allowed.", false);
            return;
        }

        // a real PDF starts with %PDF-
        byte[] head = new byte[5];
        int got = f.InputStream.Read(head, 0, 5);
        f.InputStream.Position = 0;
        if (got < 5 || System.Text.Encoding.ASCII.GetString(head) != "%PDF-")
        {
            Msg("This is not a valid PDF file.", false);
            return;
        }

        // ---- where to save ----
        Target t; string err;
        try
        {
            if (!TryGetTarget(out t, out err))
            {
                Msg(err, false);
                return;
            }
        }
        catch (Exception ex)
        {
            LogUploadError("TryGetTarget", "", ex);
            Msg("The file could not be saved on the server. Please try again or contact the administrator.", false);
            return;
        }

        // ---- save: EVERY upload is kept as <code>_v<N>.pdf (never overwritten / deleted);
        //      <code>.pdf is always a copy of the newest upload (dashboard + download read this one) ----
        string tmp = t.FilePath + ".tmp";
        int newVer = 0; long savedKb = 0;
        try
        {
            Directory.CreateDirectory(t.Folder);          // creates Year\Month\RC\City\Venue when missing (no error if it exists)

            // PDF uploaded before versioning existed: keep it as v1 first
            if (MaxUploadVersion(t.Folder, t.VenueCode) == 0 && File.Exists(t.FilePath))
                File.Copy(t.FilePath, Path.Combine(t.Folder, t.VenueCode + "_v1.pdf"), false);

            newVer = MaxUploadVersion(t.Folder, t.VenueCode) + 1;
            string verPath = Path.Combine(t.Folder, t.VenueCode + "_v" + newVer + ".pdf");

            f.SaveAs(tmp);
            File.Move(tmp, verPath);                      // versioned file: new name every time, old ones stay
            File.Copy(verPath, t.FilePath, true);         // latest copy
            savedKb = Math.Max(1, new FileInfo(verPath).Length / 1024);
        }
        catch (Exception ex)
        {
            LogUploadError("Save", t.FilePath, ex);
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            Msg("The file could not be saved on the server. Please try again or contact the administrator.", false);
            return;
        }

        bool recorded = RecordSigned(VenueId, newVer, Path.Combine(t.Folder, t.VenueCode + "_v" + newVer + ".pdf"), (int)savedKb,
            Request.UserHostAddress);
        if (!recorded)
        {
            Msg("The PDF was saved, but upload details could not be recorded in the database. Please retry the upload.", false);
            return;
        }

        ReplaceMode = false;
        Msg("Consent form uploaded successfully (upload no. " + newVer + ").", true);
    }

    protected void btnDownload_Click(object sender, EventArgs e)
    {
        if (!Authorized() || Frozen()) return;

        Target t; string err;
        try
        {
            if (!TryGetTarget(out t, out err) || !File.Exists(t.FilePath))
            { Msg(string.IsNullOrEmpty(err) ? "No PDF found." : err, false); return; }

            HttpResponse r = Response;
            r.Clear();
            r.ContentType = "application/pdf";
            r.AddHeader("Content-Disposition", "attachment; filename=\"" + t.VenueCode + "_ConsentForm.pdf\"");
            r.AddHeader("Content-Length", new FileInfo(t.FilePath).Length.ToString());
            r.TransmitFile(t.FilePath);
            r.Flush();
            r.SuppressContent = true;
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadPanel download: " + ex);
            Msg("The file could not be read from the server. Please try again or contact the administrator.", false);
        }
    }

    #endregion
}
