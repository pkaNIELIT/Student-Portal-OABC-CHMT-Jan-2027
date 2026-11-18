// =====================================================================================
//  ModuleCertificateData.aspx.cs  -  SINGLE code-behind file
//  Contains: the page + the AJAX endpoint (was .ashx) + the background build/pack engine
//  (was App_Code\ModuleCertificateData.cs).  The JavaScript and CSS live inside the .aspx.
//  Download = ZIP only (no .accdb / 7-Zip).  Photos: 500 MB parts + "Download All".
//  Batch list is loaded by a light AJAX call (action=batches) - no UpdatePanel postback.
//  Written for Visual Studio 2022 + .NET Framework 4.0 (CLR 4.0) = C# 4 syntax only
//  (no ?. / $"" / nameof / async / HttpUtility.JavaScriptStringEncode). Also compiles on 4.5 - 4.8.
// =====================================================================================
// ==================================================================================
//  CHANGE LOG  -  "NOT FOUND REGISTRATION NUMBERS" + EXCEL LIST   (new requirement)
//  ------------------------------------------------------------------------------
//  WHAT THE USER ASKED:
//    While downloading Candidate Module Data / Candidate Personal Data / Candidate Photo, if the
//    database has NO data for some registration numbers of the selected batch, the page must
//    (1) show a RED line saying how many registration numbers were not found, and
//    (2) next to that red line give a link that downloads an EXCEL file with 3 columns:
//          S.No. | Registration Number | Data Type (Photo / Personal / Module)
//        so the user knows exactly which candidates must be re-checked.
//  HOW IT WORKS NOW:
//    * "Reference list" = every Registration_No of the selected batch in table ModuleCertificateRequest.
//    * "Found list"     = registration numbers that really came out of the database
//                         (Module/Personal: rows returned by the SQL;  Photo: photos that were saved as .jpg).
//    * NOT FOUND        = reference list minus found list  ->  stored in job.MissingRegNos (see FindMissingRegNos).
//    * Snapshot() sends missingCount to the browser; the .aspx script shows the red line + "Download list (Excel)" link.
//    * The link calls the NEW action "missing" (?action=missing&id=<build job id>) -> McdStreamMissingExcel()
//      -> ModuleCertificateDataManager.BuildMissingExcel() creates a real .xlsx in memory (no extra library:
//      it is written with DotNetZip + OpenXML text) and streams it. Nothing is saved on the server disk.
//  THINGS TO KNOW:
//    * Module / Personal data ignore blocked requests (Is_Blocked = 1), exactly like the existing SQL.
//    * Photo check uses all requests of the batch (same as the existing photo SQL).
//    * "Fast Download" re-uses an OLD file and does not touch the database, so it cannot know the missing list
//      (no red line). Use "Normal Download Data" to get the not-found list.
//    * The old red warning "N photo record(s) had no image data and were skipped" was replaced by this new,
//      more complete message (a photo without image data is also counted as "not found").
//    * The list stays available as long as the job is kept in memory (24 hours, see MemoryRetention).
//  PLACES CHANGED (search for "NOT-FOUND CHANGE"): McdActions, McdHandleAjax (case "missing"),
//    McdStreamMissingExcel, ModuleCertificateDataJob (2 new fields), FindMissingRegNos / NormReg / BuildMissingExcel,
//    BuildAccdb, BuildPhotos, Snapshot.
// ==================================================================================
// ==================================================================================
//  HOW TO READ THESE COMMENTS
//  Every comment starting with "//" that sits ABOVE a line explains that line (or the
//  small group of lines right below it). The original code was not changed at all.
//  PICTURE FOR BEGINNERS: this file is a "pizza shop".
//    * The Page class       = the front desk (shows the form, checks who you are).
//    * McdHandleAjax        = the waiter taking short orders from the browser (JSON).
//    * ModuleCertificateDataManager = the kitchen manager who hands jobs to cooks.
//    * RunBuild / RunPack   = the cooks working in the background.
// ==================================================================================
// "using" lines = "import" lines. They let us write short class names.
// System : basic types (Int32, String, DateTime, Exception, Array, Guid, Math, TimeSpan).
using System;
// ConcurrentDictionary = a dictionary (key->value table) that is SAFE when many threads use it at once.
using System.Collections.Concurrent;
// List<T>, Dictionary<K,V>, HashSet<T> (normal collections).
using System.Collections.Generic;
// ConfigurationManager : reads Web.config (we read the database connection string from it).
using System.Configuration;
// OleDb classes : used to talk to the Microsoft Access (.accdb) file.
using System.Data.OleDb;
// SqlConnection / SqlCommand : used to talk to the SQL Server database.
using System.Data.SqlClient;
// DataTable, DataRow, CommandType : in-memory tables of data.
using System.Data;
// Debug/Process tools. (Imported but not actually used in this file.)
using System.Diagnostics;
// File, Directory, Path, FileStream, FileInfo : everything about files and folders on disk.
using System.IO;
// LINQ : lets us write queries such as .Where(...).Select(...).ToList() on lists/database sets.
using System.Linq;
// StringBuilder : efficient way to build long text piece by piece.
using System.Text;
// Thread, SemaphoreSlim : background workers and "only N at a time" gates.
using System.Threading;
// TransactionScope (only used in old commented-out code below).
using System.Transactions;
// HostingEnvironment.MapPath : turns "~/Download" into the real disk path on the server.
using System.Web.Hosting;
// JavaScriptSerializer : turns .NET objects into JSON text for the browser.
using System.Web.Script.Serialization;
// Web controls such as ListItem, CheckBox, GridViewRowEventArgs.
using System.Web.UI.WebControls;
// HttpResponse, HttpContext, HttpCacheability : the web request/response basics.
using System.Web;
// Project namespace: data-access layer (EConnectContext = Entity Framework database context).
using EConnect.DAL;
// Project namespace: NIELIT business classes.
using EConnect.NIELIT;
// Project namespace: User Rights Management (UserManager, enmRight ...).
using EConnect.URM;
// Project helper classes for data (e.g. EncryptDecrypt may come from here or EConnect).
using EConnect.Utils.Data;
// Root project namespace (enums such as enmPaymentStatus, UserType, EncryptDecrypt, ...).
using EConnect;
// DotNetZip library : creates .zip files (ZipFile class).
using Ionic.Zip;


// The web page class. "partial" = the other half lives in the .aspx file (controls like ddlCourseName).
// ": BasePage" = inherits the project's own base page (gives IsSessionAlive(), ShowAlert() ...).
public partial class ModuleCertificateData : BasePage
{
    // Remember what kind of user is logged in (filled in Page_Load).
    UserType loginUserType;
    // The logged-in user's entity (organisation) id. Default 0.
    Int64 entityID = 0;
    // Role id of the logged in user (used to check rights). Default 0.
    Int32 currentRoleId = 0;
    // User id of the logged in user. Default 0.
    Int32 loginUserNo = 0;

    // =====================================================================================
    //  AJAX endpoint  (this used to be ModuleCertificateData.ashx)
    //    POST action=start   courseId, batchId, dataFile, mode (normal|fast)   -> { jobId }
    //    POST action=pack    id (build job), format (accdb|zip|7z), part
    //    POST action=cancel  id
    //    GET  action=status  id
    //    GET  action=file    id (pack job)                  -> streams the file
    //  Runs in OnPreInit, so the master page / grid / Page_Load never execute for these calls.
    // =====================================================================================
    // List of "action" words the browser JavaScript may send: start/pack/cancel/status/file/batches.
    // "static readonly" = one shared list that never changes.
    // If a request has one of these words it is an AJAX call, otherwise it is a normal page load.
    // NOT-FOUND CHANGE: the new word "missing" was added = download the Excel list of registration numbers not found in the database.
    static readonly string[] McdActions = new string[] { "start", "pack", "cancel", "status", "file", "batches", "missing" };

    // OnPreInit = the VERY FIRST step of an ASP.NET page life-cycle (before the master page, controls, Page_Load).
    // We "override" it so we can catch AJAX calls early and avoid building the whole heavy page.
    protected override void OnPreInit(EventArgs e)
    {
        // First let the normal parent class do its own pre-init work.
        base.OnPreInit(e);
        // Read the "action" word from the URL (?action=status) OR from POSTed form data.
        // "??" means "if left is null use the right side"; ToLowerInvariant makes it lowercase so "Start" == "start".
        string a = (Request.QueryString["action"] ?? Request.Form["action"] ?? "").ToLowerInvariant();
        // Look for the word in our list. -1 (<0) means NOT found => it is a normal page request,
        // so just return and let ASP.NET show the page as usual.
        if (Array.IndexOf(McdActions, a) < 0) return;      // normal page request
        // It IS an AJAX call: do the work (this writes JSON into Response).
        McdHandleAjax(a);
        // Stop here. The rest of the page life cycle (master page, grid, Page_Load) never runs for AJAX calls.
        Response.End();                                     // stop the page life-cycle
    }

    // The "waiter": receives the action word and does the right thing.
    void McdHandleAjax(string action)
    {
        try
        {
            // try { ... } is wrapped around everything (see catch blocks at the bottom).
            // SECURITY CHECK 1: if the login session is gone, answer HTTP 401 (= "not logged in") with a JSON error message.
            if (Session == null || Session["UserID"] == null || Session["RoleID"] == null)
            { McdJson(401, McdErr("Your session has expired. Please log in again.")); return; }

            // SECURITY CHECK 2: does this user's ROLE have the "View" right? If not, answer HTTP 403 (= "forbidden").
            if (!UserManager.HasRight(Convert.ToInt32(Session["RoleID"]), enmRight.View))
            { McdJson(403, McdErr("You do not have rights to use this page.")); return; }

            // Store the logged in user's id. It is used so one user can never see another user's jobs.
            int userId = Convert.ToInt32(Session["UserID"]);
            // true if the browser used POST (sending data), false if GET (just asking). Case-insensitive compare.
            bool isPost = string.Equals(Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase);

            // light CSRF guard for state-changing calls (plain forms/links cannot set this header)
            // CSRF guard: our JavaScript always adds the header "X-Requested-With: XMLHttpRequest" to POSTs.
            // A fake form on an evil web site cannot add that header, so such a POST is refused with 400 (bad request).
            if (isPost && Request.Headers["X-Requested-With"] != "XMLHttpRequest")
            { McdJson(400, McdErr("Bad request.")); return; }

            // Choose what to do depending on the action word.
            switch (action)
            {
                // ACTION start = "begin building the data file/photos".
                case "start":
                    {
                        // "start" changes things so it must be a POST. 405 = "method not allowed".
                        if (!isPost) { McdJson(405, McdErr("POST required.")); return; }
                        // Read the selected course id from the posted form. McdToInt returns 0 if it isn't a valid number.
                        int courseId = McdToInt(Request.Form["courseId"]);
                        // Read the selected batch id.
                        int batchId = McdToInt(Request.Form["batchId"]);
                        // Which file: 1 = Candidate Module Data, 2 = Candidate Personal Data, 3 = Candidate Photo.
                        int dataFile = McdToInt(Request.Form["dataFile"]);
                        // true = "Fast Download" (re-use an old file), false = "Normal Download" (build a new one).
                        bool fast = (Request.Form["mode"] ?? "") == "fast";
                        // Ask the kitchen manager to create a background job (a "ticket"). It returns immediately; the cook works in a thread.
                        // If something is wrong (no course picked ...) it throws ApplicationException which is caught at the bottom.
                        ModuleCertificateDataJob job = ModuleCertificateDataManager.StartBuild(userId, courseId, batchId, dataFile, fast);
                        // A small key->value bag which will become the JSON reply.
                        Dictionary<string, object> r = new Dictionary<string, object>();
                        // Put the ticket number in the reply: {"jobId":"abc123..."}. JavaScript will use it to ask for progress.
                        r["jobId"] = job.Id;
                        // Send the reply with HTTP status 200 (OK), then "return" leaves the method.
                        McdJson(200, r);
                        return;
                    }
                // ACTION pack = "compress the finished file into a ZIP".
                case "pack":
                    {
                        if (!isPost) { McdJson(405, McdErr("POST required.")); return; }
                        // Create a "pack" job. Inputs: user id, id of the finished build job, format (always "zip"), part number (for photos).
                        ModuleCertificateDataJob job = ModuleCertificateDataManager.StartPack(userId, Request.Form["id"], Request.Form["format"], McdToInt(Request.Form["part"]));
                        Dictionary<string, object> r = new Dictionary<string, object>();
                        // Return the pack job id.
                        r["jobId"] = job.Id;
                        McdJson(200, r);
                        return;
                    }
                // ACTION cancel = "stop the job I started".
                case "cancel":
                    {
                        if (!isPost) { McdJson(405, McdErr("POST required.")); return; }
                        // Get(id, userId) finds the job only if it belongs to this user, then Cancel() raises the "please stop" flag.
                        ModuleCertificateDataManager.Cancel(ModuleCertificateDataManager.Get(Request.Form["id"], userId));
                        // Reply with an empty JSON object {} and status 200.
                        McdJson(200, new Dictionary<string, object>());
                        return;
                    }
                // ACTION status = "how far is my job?". The browser asks this every second (polling). It is a GET.
                case "status":
                    {
                        // Find the job by id (and make sure it is this user's job).
                        ModuleCertificateDataJob job = ModuleCertificateDataManager.Get(Request.QueryString["id"], userId);
                        // Not found / expired => 404 and a friendly message.
                        if (job == null) { McdJson(404, McdErr("This download session has expired. Please start again.")); return; }
                        // Snapshot() = a photo of the job's current progress (percent, message, result, download url) -> JSON.
                        McdJson(200, ModuleCertificateDataManager.Snapshot(job, Request.Url.AbsolutePath));
                        return;
                    }
                // ACTION batches = fill the "Batch Number" drop-down when a course is picked (small, fast query).
                case "batches":
                    {
                        // light query used by the Course drop-down (replaces the old UpdatePanel postback)
                        // Course id comes in the URL for this GET call.
                        int courseId = McdToInt(Request.QueryString["courseId"]);
                        // Will hold one entry per batch: {id, text}.
                        List<object> items = new List<object>();
                        // Only query the database if a real course was chosen.
                        if (courseId > 0)
                        {
                            // Open the Entity Framework database context. "using" closes/disposes it automatically at the end.
                            using (EConnectContext context = new EConnectContext())
                            {
                                // Start a database query on the table of batches.
                                var rows = context.ModuleCertificateBatchs
                                    // Keep only batches of the chosen course.
                                    .Where(p => p.CourseID == courseId)
                                    // Newest batch (biggest ID) first.
                                    .OrderByDescending(p => p.ID)
                                    // Only fetch the two columns we need: batch id and how many candidates (Size).
                                    .Select(p => new { p.ID, p.Size })
                                    // Run the query NOW and keep the result in memory.
                                    .ToList();
                                // Loop over every batch found.
                                foreach (var b in rows)
                                {
                                    // One drop-down item.
                                    Dictionary<string, object> it = new Dictionary<string, object>();
                                    // The value of the option (batch id).
                                    it["id"] = b.ID;
                                    // The visible text, e.g. "15 (count: 230)".
                                    it["text"] = b.ID + " (count: " + b.Size + ")";
                                    // Add the item to the list.
                                    items.Add(it);
                                }
                            }
                        }
                        // Reply bag.
                        Dictionary<string, object> res = new Dictionary<string, object>();
                        // {"items":[{id:..,text:..},...]}
                        res["items"] = items;
                        // Send the list to the browser (status 200).
                        McdJson(200, res);
                        return;
                    }
                // ACTION missing = "give me the Excel list of registration numbers NOT FOUND in the database" (NOT-FOUND CHANGE).
                // It is a GET with id = the id of the finished BUILD job. The Excel is created on the fly and streamed.
                case "missing":
                    McdStreamMissingExcel(userId);
                    return;
                // ACTION file = "give me the finished ZIP to download".
                case "file":
                    // Sends the file bytes (see McdStreamFile below).
                    McdStreamFile(userId);
                    return;
            }
        }
        // ApplicationException = a "friendly" error we throw ourselves (e.g. "Please select a Course Name"). Show text, status 400.
        catch (ApplicationException ex)
        {
            // Send {"error":"..."} with status 400.
            McdJson(400, McdErr(ex.Message));
        }
        // Any other unexpected crash => status 500 plus the technical message.
        catch (Exception ex)
        {
            // Send {"error":"Unexpected error: ..."}.
            McdJson(500, McdErr("Unexpected error: " + ex.Message));
        }
    }

    // Streams a finished file.  Response is cleared, buffering is off, Content-Length is sent and the
    // request ends right after the last byte - nothing (e.g. page HTML) can be appended to the file.
    // Sends the finished ZIP to the browser as a download.
    void McdStreamFile(int userId)
    {
        // Find the pack job (must belong to this user).
        ModuleCertificateDataJob job = ModuleCertificateDataManager.Get(Request.QueryString["id"], userId);
        // If job is missing, is not a pack job, is not finished, or the ZIP file is gone from disk -> 404 text message.
        if (job == null || job.Kind != "pack" || job.State != ModuleCertificateDataState.Done || !File.Exists(job.OutputPath))
        {
            // HTTP status 404 = not found.
            Response.StatusCode = 404;
            // Reply is plain text.
            Response.ContentType = "text/plain";
            // Write the message to the browser.
            Response.Write("File not found or the download session has expired. Please start again.");
            return;
        }

        // Allow this request up to 7200 seconds (2 hours); the normal limit (110 s) would cut big downloads.
        Server.ScriptTimeout = 7200;   // big files / slow links: do not hit executionTimeout (default 110 s)

        // Information object (size, name) for the ZIP on disk.
        FileInfo fi = new FileInfo(job.OutputPath);
        // File name for the browser, with double quotes replaced (quotes would break the header).
        string safeName = job.DownloadName.Replace("\"", "_");

        // Short nickname for the response object.
        HttpResponse resp = Response;
        // Throw away anything already queued to send (so no page HTML gets mixed into the file).
        resp.Clear();
        // Remove previously set HTTP headers.
        resp.ClearHeaders();
        // Remove previously written body content.
        resp.ClearContent();
        // Do not hold the whole file in server memory; send pieces immediately (important for 500 MB files).
        resp.BufferOutput = false;
        // Tell browsers/proxies not to cache the download.
        resp.Cache.SetCacheability(HttpCacheability.NoCache);
        // "application/zip".
        resp.ContentType = job.ContentType;
        // "attachment" = save as a file instead of showing it; filename = the name the user will see.
        resp.AppendHeader("Content-Disposition", "attachment; filename=\"" + safeName + "\"");
        // Tell the browser the total size so it can show a correct download progress bar.
        resp.AppendHeader("Content-Length", fi.Length.ToString());

        // A 64 KB bucket used to move the file in small pieces.
        byte[] buffer = new byte[65536];
        // Open the ZIP for reading; FileShare.Read lets others read it too. "using" closes it at the end.
        using (FileStream fs = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // How many bytes were read in the last piece.
            int read;
            // Read up to 64 KB; repeat while bytes remain AND the user's browser is still connected (IsClientConnected).
            while ((read = fs.Read(buffer, 0, buffer.Length)) > 0 && resp.IsClientConnected)
            {
                // Send this piece to the browser.
                resp.OutputStream.Write(buffer, 0, read);
                // Push it out right now (do not wait).
                resp.Flush();
            }
        }
    }

    // NOT-FOUND CHANGE: sends the Excel (.xlsx) with the registration numbers that were NOT FOUND in the database.
    // Columns: S.No. | Registration Number | Data Type (Photo / Personal / Module).
    void McdStreamMissingExcel(int userId)
    {
        // Find the finished build job (must belong to this user).
        ModuleCertificateDataJob job = ModuleCertificateDataManager.Get(Request.QueryString["id"], userId);
        // No job / not a build job / not finished / nothing missing -> 404 text message.
        if (job == null || job.Kind != "build" || job.State != ModuleCertificateDataState.Done || job.MissingRegNos.Count == 0)
        {
            Response.StatusCode = 404;
            Response.ContentType = "text/plain";
            Response.Write("The list was not found or the download session has expired. Please start again.");
            return;
        }
        // Create the .xlsx bytes in memory.
        byte[] bytes = ModuleCertificateDataManager.BuildMissingExcel(job);
        // File name e.g. NotFound_Photo_Batch15_O.xlsx
        string fileName = "NotFound_" + job.MissingDataType + "_Batch" + job.BatchId + "_" + job.CourseCode + ".xlsx";
        // Clean the response so nothing else (page HTML) is mixed into the file.
        Response.Clear();
        Response.ClearHeaders();
        Response.ClearContent();
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        // MIME type of .xlsx files.
        Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        // "attachment" = save as a file.
        Response.AppendHeader("Content-Disposition", "attachment; filename=\"" + fileName + "\"");
        Response.AppendHeader("Content-Length", bytes.Length.ToString());
        // Send the bytes.
        Response.BinaryWrite(bytes);
    }

    // .NET 4.0 has no HttpUtility.JavaScriptStringEncode (added in 4.5), so this small encoder is used
    // by the .aspx to write the page URL safely into a JavaScript string.
    // Makes text SAFE to put inside a JavaScript string (used by the .aspx to write the page URL). Needed because .NET 4.0 has no built-in version.
    protected static string McdJsString(string s)
    {
        // Nothing to encode.
        if (string.IsNullOrEmpty(s)) return "";
        // Text builder with a little extra room.
        StringBuilder sb = new StringBuilder(s.Length + 8);
        // Look at the text one character at a time.
        foreach (char c in s)
        {
            // Special characters are replaced with an "escaped" version so they cannot break or inject script:
            //   backslash -> \\ , ' -> \' , " -> \" , < -> \u003C , > -> \u003E , & -> \u0026 , CR -> \r , LF -> \n
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '\'': sb.Append("\\'"); break;
                case '"': sb.Append("\\\""); break;
                case '<': sb.Append("\\u003C"); break;
                case '>': sb.Append("\\u003E"); break;
                case '&': sb.Append("\\u0026"); break;
                case '\r': sb.Append("\\r"); break;
                case '\n': sb.Append("\\n"); break;
                // Every other character:
                default:
                    // Invisible control characters (below the space character) become \uXXXX codes,
                    if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                    else sb.Append(c);
                    break;
            }
        }
        // Give back the finished safe text.
        return sb.ToString();
    }

    // Safe "text to number" helper.
    static int McdToInt(string s)
    {
        // Will receive the number.
        int v;
        // TryParse never crashes: valid -> the number, invalid/empty/null -> 0.
        return int.TryParse(s, out v) ? v : 0;
    }

    // Builds the error reply {"error": message}.
    static Dictionary<string, object> McdErr(string message)
    {
        Dictionary<string, object> d = new Dictionary<string, object>();
        // Put the message under the key "error".
        d["error"] = message;
        return d;
    }

    // Writes ANY object to the browser as JSON with a chosen HTTP status.
    void McdJson(int status, object payload)
    {
        // The tool that converts .NET objects -> JSON text.
        JavaScriptSerializer js = new JavaScriptSerializer();
        // Remove the default size limit of JSON text.
        js.MaxJsonLength = int.MaxValue;
        // Remove anything already waiting to be sent.
        Response.Clear();
        // Set HTTP status (200, 400, 404 ...).
        Response.StatusCode = status;
        // Stop IIS from replacing our JSON error body with its own HTML error page.
        Response.TrySkipIisCustomErrors = true;     // keep our JSON body for 4xx/5xx
        // Tell the browser "this is JSON".
        Response.ContentType = "application/json";
        // Never cache (progress must always be fresh).
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        // Convert the object to JSON text and send it.
        Response.Write(js.Serialize(payload));
    }

    // Runs for a NORMAL page visit (not for AJAX calls, they stopped in OnPreInit).
    protected void Page_Load(object sender, EventArgs e)
    {
        try
        {
            // BasePage helper: is the user still logged in? If not ...
            // Response.Redirect("../Index.aspx");  -> send them to the login page.
            if (IsSessionAlive() == false)
                Response.Redirect("../Index.aspx");
            // Read role id from the session.
            currentRoleId = Convert.ToInt32(Session["RoleID"]);
            // Read user id from the session.
            loginUserNo = Convert.ToInt32(Session["UserID"]);
            // Does the role have the "View" right?
            if (!UserManager.HasRight(currentRoleId, enmRight.View))
            {
                // No rights: print a message ...
                Response.Write("Sorry! You don't have rights  to view this page");
                // ... and stop everything.
                Response.End();
            }
            // Read user type (cast from object to the UserType enum).
            loginUserType = (UserType)Session["UserType"];
            // Read entity id.
            entityID = Convert.ToInt64(Session["EntityID"]);
            // IsPostBack is false only the FIRST time the page opens. Do set-up only then.
            if (!IsPostBack)
            {
                // Run a stored procedure in the database that automatically creates request entries (see method below).
                ModuleCertificateRequestEntryAuto();
                // Fill the Course Name drop-down.
                BindCourseLevel();
                // Fill the grid "course -> number of new requests".
                BindNewRequest();
            }
        }
        // WARNING: any error is silently swallowed (nothing shown, no log). Handy for users, hard for debugging.
        catch (Exception) { }
    }

    // Calls the SQL Server stored procedure "ModuleCertificateRequestEntryAuto".
    void ModuleCertificateRequestEntryAuto()
    {
        try
        {
            // Read the connection string named "EConnectContext" from Web.config.
            string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            // Create the database connection (closed automatically at the end of the using).
            using (SqlConnection Conn = new SqlConnection(constr))
            {
                // Create a command that will run the stored procedure of that name.
                using (SqlCommand cmd = new SqlCommand("ModuleCertificateRequestEntryAuto", Conn))
                {
                    // Open the connection to the database.
                    Conn.Open();
                    // Say "this text is a stored procedure name, not a SQL sentence".
                    cmd.CommandType = CommandType.StoredProcedure;
                    // Run it (it returns no rows, it just does work).
                    cmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            // If it fails show a pop-up alert (BasePage helper).
            ShowAlert(ex.Message, true);
        }

    }

    // Fills the Course Name drop-down (only courses with CourseCategoryID == 1, i.e. the O/A/B/C levels).
    protected void BindCourseLevel()
    {
        try
        {
            using (EConnectContext context = new EConnectContext())
            {

                // The first entry "--Select One--" with value 0.
                ListItem lst = new ListItem("--Select One--", "0");
                // LINQ query: from the Courses table ...
                var level = from p in context.Courses
                            // ... keep only category 1,
                            where p.CourseCategoryID == 1
                            // ... sorted by ID,
                            orderby (p.ID)
                            // ... and take ID as the option value and Code as the option text.
                            select new { ValueField = p.ID, TextField = p.Code };

                // Helper that puts the query result into the drop-down, placing "lst" ("--Select One--") first.
                EConnect.Utils.Common.ControlUtility.BindListObject(ddlCourseName, level.Distinct(), lst);
            };
        }
        catch (Exception ex)
        {
            // Show the error to the user.
            ShowAlert(ex.Message);
        }
    }

    // Fills the grid with "Course Name | New Request count" (paid requests that have no batch yet).
    protected void BindNewRequest()
    {
        try
        {
            using (var context = new EConnectContext())
            {
                // Hide the "Assign Batch" button by default.
                btnProcess.Visible = false; ;
                // Numeric code of the "Paid" payment status.
                Int32 PayStatus = Convert.ToInt32(enmPaymentStatus.Paid);
                // Query on the certificate requests table...
                var application = (from p in context.ModuleCertificateRequests
                                   // ...paid requests (status Paid OR status 5)
                                   where (p.PaymentStatusID == PayStatus || p.PaymentStatusID == 5)
                                   // ...that are not yet in any batch and not blocked,
                                   && p.BatchID == null && p.IsBlocked != true
                                   // ...grouped per course (id + name),
                                   group p by new { p.CourseID, p.Course.Name } into c
                                   // ...giving one row per course with the number of requests.
                                   select new { CourseId = c.Key.CourseID, CourseName = c.Key.Name, RequestCount = c.Count(p => p.BatchID == null) });
                // Sort by course id.
                application = application.OrderBy(p => p.CourseId);
                // The PagingBar user control splits the data into pages and binds the current page to the GridView.
                PagingBar1.Bind(application, ref gbapplicant);
                // Refresh the grid's UpdatePanel (partial page refresh, no full reload).
                uPnlGrid1.Update();
                // Refresh the paging bar's UpdatePanel too.
                uPnlNavigation.Update();

                // If at least one course has pending requests ...
                // { btnProcess.Visible = true; }  -> show the "Assign Batch" button.
                if (application.Count() > 0)
                { btnProcess.Visible = true; }
            }
        }
        // Show any error as an alert.
        catch (Exception ex) { ShowAlert(ex.Message); }
    }

    // Puts all waiting requests of one course into a new batch.
    // The old C# way is kept below, commented out. The current way calls a stored procedure.
    protected void ModuleBatchAssignment(Int32 CourseId)
    {
        // (Everything from here to "scope.Complete(); } }" is OLD, DISABLED code: find unassigned paid requests of the course,
        //  create a ModuleCertificateBatch row with their count, then set BatchID on each request inside one transaction.)
        //int BatchId = 0;
        //Int32 PayStatus = Convert.ToInt32(enmPaymentStatus.Paid);
        //using (TransactionScope scope = new TransactionScope())
        //{
        //    using (var context = new EConnectContext())
        //    {
        //        //var unaggignedrequest = (from p in context.ModuleCertificateRequests
        //        //                         where p.BatchID == null
        //        //                         && p.CourseID == CourseId
        //        //                         && p.PaymentStatusID == PayStatus
        //        //                         select p).ToList();

        //        var unaggignedrequest = (from p in context.ModuleCertificateRequests
        //                                 where p.BatchID == null
        //                                 && p.CourseID == CourseId
        //                                 && (p.PaymentStatusID == PayStatus || p.PaymentStatusID==5 )
        //                                 && p.IsBlocked ==  false
        //                                 select p).ToList();

        //        if (unaggignedrequest.Count() > 0)
        //        {
        //            ModuleCertificateBatch newbatch = new ModuleCertificateBatch();
        //            newbatch.CourseID = CourseId;
        //            newbatch.Size = unaggignedrequest.Count();
        //            newbatch.CreatedDate = DateTime.Now;
        //            context.ModuleCertificateBatchs.Add(newbatch);
        //            context.SaveChanges();

        //            BatchId = newbatch.ID;

        //            for (int i = 0; i < unaggignedrequest.Count(); i++)
        //            {
        //                ModuleCertificateRequest AssignBatch = context.ModuleCertificateRequests.Find(unaggignedrequest[i].ID);
        //                AssignBatch.BatchID = BatchId;
        //                context.Entry(AssignBatch).State = System.Data.Entity.EntityState.Modified;
        //            }
        //            context.SaveChanges();
        //        } scope.Complete();
        //    }
        //}

        try
        {
            // Connection string (same as before).
            string constr = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
            using (SqlConnection Conn = new SqlConnection(constr))
            {
                // Stored procedure that does the batch creation inside SQL Server (faster and safer).
                using (SqlCommand cmd = new SqlCommand("Module_certificate_batch_assign", Conn))
                {
                    Conn.Open();
                    cmd.CommandType = CommandType.StoredProcedure;
                    // Pass the course id to the procedure.
                    cmd.Parameters.Add("@course_id", CourseId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            // Show error alert if it fails.
            ShowAlert(ex.Message, true);
        }
    }
    // NOTE: btnDownload_Click was removed. "Download Data" is an AJAX call made by the script inside
    //       ModuleCertificateData.aspx and answered by McdHandleAjax() below (same page, no .ashx / .js / App_Code files).
    // Reset: clears the three selections (same idea as btnReset on downloadImages_course)
    // Reset button: put the selections back to the start.
    protected void btnReset_Click(object sender, EventArgs e)
    {
        // Course drop-down -> "--Select One--".
        ddlCourseName.SelectedIndex = 0;
        // Data file drop-down -> "--Select One--". (The batch drop-down is plain HTML and is cleared by the page reload.)
        ddlDataFile.SelectedIndex = 0;
        // Hide the error label.
        LblError.Visible = false;
        // Refresh the grid panel.
        uPnlGrid1.Update();
    }
    // "Assign Batch" button: for every ticked course row create a batch.
    protected void btnProcess_Click(object sender, EventArgs e)
    {
        // Open a database context (not really used inside, but harmless).
        using (var context = new EConnectContext())
        {
            // Holds the course id of the current ticked row.
            Int32 CourseId = 0;

            // Go through every row of the grid.
            for (int i = 0; i < gbapplicant.Rows.Count; i++)
            {
                // Find the check box named "chkchild" inside this row.
                CheckBox cbx = (CheckBox)gbapplicant.Rows[i].FindControl("chkchild");
                // Make sure the check box exists (header/empty rows may not have one).
                if (cbx != null)
                {
                    // Was it ticked by the user?
                    if (cbx.Checked)
                    {
                        // DataKeys holds the hidden key (CourseId) of each row (set by DataKeyNames="CourseId" in the .aspx).
                        CourseId = Convert.ToInt32(gbapplicant.DataKeys[i].Value);
                        // Skip invalid ids.
                        if (CourseId != 0)
                            // Create the batch for this course.
                            ModuleBatchAssignment(CourseId);
                    }
                }
            }
            // Reload the grid: the processed courses disappear because their requests now have batches.
            BindNewRequest();
        }
    }
    // Called by the PagingBar when the user clicks another page.
    protected void PageIndexChanged(Int32 NewPageIndex)
    {
        try
        {
            // Tell the GridView which page we are on.
            gbapplicant.PageIndex = PagingBar1.CurrentPageIndex;
            // Reload the grid data for that page.
            BindNewRequest();
        }
        catch (Exception ex)
        {
            // Show error.
            ShowAlert(ex.Message, true);
        }
    }
    // Runs once for each row as the grid is built.
    protected void gbapplicant_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        try
        {
            // Only for real data rows (not header/footer).
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                // Write the serial number "#" in column 0: row index + 1, plus (page size x page index) so page 2 continues counting.
                e.Row.Cells[0].Text = ((e.Row.RowIndex + 1) + (PagingBar1.CurrentPageSize * PagingBar1.CurrentPageIndex)).ToString();
            }
        }
        catch (Exception ex) { ShowAlert(ex.Message); }
    }

    // Empty event handler (required because the .aspx names it, but nothing to do).
    protected void gbapplicant_SelectedIndexChanged(object sender, EventArgs e)
    {

    }
}

// =====================================================================================
//  BACKGROUND BUILD + PACK ENGINE (formerly App_Code\ModuleCertificateData.cs)
// =====================================================================================
// The life of a job: Queued (waiting) -> Running -> Done / Error / Cancelled.
public enum ModuleCertificateDataState { Queued = 0, Running = 1, Done = 2, Error = 3, Cancelled = 4 }

// Our own "user pressed Cancel" signal. Throwing it jumps out of any loop quickly.
public class ModuleCertificateDataCancelledException : Exception
{
    public ModuleCertificateDataCancelledException() : base("Cancelled by user.") { }
}

// One ZIP "part" of photos (photos are split so each ZIP is at most 500 MB).
public class ModuleCertificateDataPart
{
    // Part number (1,2,3...).
    public int N;
    // Position of the first photo in this part.
    public int From;          // 1-based index of first photo
    // Position of the last photo in this part.
    public int To;            // 1-based index of last photo
    // How many photos in this part.
    public int Count;
    // Total size of this part in bytes.
    public long SizeBytes;
    // Names of the .jpg files belonging to this part.
    public List<string> Files = new List<string>();
}

// A "ticket" describing one piece of background work and its progress. Both build jobs and pack jobs use it.
public class ModuleCertificateDataJob
{
    // Unique id (a GUID text).
    public string Id;
    // "build" (make file/photos) or "pack" (make a ZIP).
    public string Kind;               // "build" | "pack"
    // User who started it (others cannot see it).
    public int OwnerId;
    // Current state; starts as Queued.
    public ModuleCertificateDataState State = ModuleCertificateDataState.Queued;
    // Progress 0..100.
    public double Percent;
    // Text shown under the progress bar.
    public string Message = "";
    // Items done so far.
    public long Processed;
    // Total items (so the page can show "125 of 500").
    public long Total;
    // Error message if it failed.
    public string ErrorText = "";
    // Cancel flag. "volatile" = safe to read from another thread (the cook checks it often).
    public volatile bool CancelRequested;
    // When the ticket was created.
    public DateTime Created = DateTime.Now;
    // When work started (MinValue = not yet).
    public DateTime Started = DateTime.MinValue;
    // When work finished (MinValue = not yet).
    public DateTime Finished = DateTime.MinValue;

    // ---- build job ----
    // Chosen course.
    public int CourseId;
    // Chosen batch.
    public int BatchId;
    // 1 = Module data, 2 = Personal data, 3 = Photos.
    public int DataFile;              // 1 = Module data, 2 = Personal data, 3 = Photos
    // Course code made safe for file names (e.g. "O").
    public string CourseCode = "";
    // Folder where files are created: ~/Download.
    public string WorkDir = "";       // ~/Download
    // Name of the .accdb file.
    public string FileName = "";      // .accdb file name
    // Full disk path of the .accdb file.
    public string AccdbPath = "";
    // Name of the photo folder.
    public string DirName = "";       // photo folder name
    // Full disk path of the photo folder.
    public string PhotoDir = "";
    // Number of records/photos.
    public long Records;
    // Size of the output in bytes.
    public long SizeBytes;
    // Warning text (e.g. photos skipped).
    public string Warning = "";
    // NOT-FOUND CHANGE: registration numbers of the batch for which NO data was found in the database (filled by FindMissingRegNos).
    public List<string> MissingRegNos = new List<string>();
    // NOT-FOUND CHANGE: text for the 3rd Excel column: "Photo", "Personal" or "Module".
    public string MissingDataType = "";
    // true = Fast Download (re-use old output).
    public bool Fast;                 // true = "Fast Download": re-use the newest existing file/folder, no database hit
    // true = an old file/folder was re-used.
    public bool Reused;               // true when an existing file/folder was re-used
    // When the re-used output was created.
    public DateTime CreatedOn = DateTime.MinValue;
    // Photo parts (empty for .accdb).
    public List<ModuleCertificateDataPart> Parts = new List<ModuleCertificateDataPart>();

    // ---- pack job ----
    // (pack job) id of the build job it belongs to.
    public string ParentId = "";
    // (pack job) "zip".
    public string Format = "";        // accdb | zip | 7z
    // (pack job) which photo part (0 for .accdb).
    public int PartNo;
    // (pack job) full path of the ZIP to be created.
    public string OutputPath = "";
    // (pack job) name the browser will save.
    public string DownloadName = "";
    // (pack job) MIME type of the download.
    public string ContentType = "application/octet-stream";
}

// The "kitchen manager". "static" = one shared instance for the whole web application.
// It keeps the list of all jobs in memory and starts background threads.
public static class ModuleCertificateDataManager
{
    // 524,288,000 bytes = 500 MB: maximum size of one photo ZIP part.
    public const long MaxPartBytes = 524288000;   // 500 MB per photo ZIP part

    // Memory list of all jobs: key = job id, value = job. Thread-safe.
    static readonly ConcurrentDictionary<string, ModuleCertificateDataJob> Jobs = new ConcurrentDictionary<string, ModuleCertificateDataJob>();
    // A "gate": at most 2 builds (heavy database/Access work) may run at the same time.
    static readonly SemaphoreSlim BuildGate = new SemaphoreSlim(2, 2);   // max 2 DB/Access builds at once
    // At most 3 zip compressions at the same time.
    static readonly SemaphoreSlim PackGate = new SemaphoreSlim(3, 3);    // max 3 compressions at once
    // Finished jobs are forgotten from MEMORY after 24 hours (files on disk are never auto-deleted).
    static readonly TimeSpan MemoryRetention = TimeSpan.FromHours(24);   // memory only, files are never auto-deleted

    // -------------------------------------------------------------------- paths / config
    // Property giving the Download folder path.
    public static string DownloadRoot
    {
        // MapPath works without an HTTP request, so it is safe on background threads.
        get { return HostingEnvironment.MapPath("~/Download"); }
    }

    // -------------------------------------------------------------------- job registry
    // Find a job by id, but only if it belongs to this user.
    public static ModuleCertificateDataJob Get(string id, int ownerId)
    {
        // Will receive the job.
        ModuleCertificateDataJob j;
        // No id or unknown id -> return null (not found).
        if (string.IsNullOrEmpty(id) || !Jobs.TryGetValue(id, out j)) return null;
        // Someone else's job -> pretend it doesn't exist.
        if (j.OwnerId != ownerId) return null;
        // Found it.
        return j;
    }

    // Ask a job to stop.
    public static void Cancel(ModuleCertificateDataJob job)
    {
        // Only if it exists and is still waiting or running ...
        if (job != null && (job.State == ModuleCertificateDataState.Queued || job.State == ModuleCertificateDataState.Running))
            // ... raise the flag. The cook thread sees it and stops.
            job.CancelRequested = true;
    }

    /// <summary>Forgets finished jobs in memory only. NEVER touches any file on disk.</summary>
    // Housekeeping: forget old finished jobs (memory only).
    static void PruneJobsFromMemory()
    {
        try
        {
            // ToArray() makes a copy so removing items while looping is safe.
            foreach (KeyValuePair<string, ModuleCertificateDataJob> kv in Jobs.ToArray())
            {
                // Receives the removed job (unused).
                ModuleCertificateDataJob x;
                // Finished more than 24 h ago?
                if (kv.Value.Finished != DateTime.MinValue && DateTime.Now - kv.Value.Finished > MemoryRetention)
                    // Yes -> remove it from memory.
                    Jobs.TryRemove(kv.Key, out x);
            }
        }
        // Housekeeping must never crash anything, so errors are ignored.
        catch { }
    }

    // -------------------------------------------------------------------- START BUILD
    // Creates and launches a build job. Called by action=start.
    public static ModuleCertificateDataJob StartBuild(int ownerId, int courseId, int batchId, int dataFile, bool fast)
    {
        // Validation 1: course must be chosen.
        if (courseId <= 0) throw new ApplicationException("Please select a Course Name.");
        // Validation 2: batch must be chosen.
        if (batchId <= 0) throw new ApplicationException("Please select a Batch Number.");
        // Validation 3: data file must be 1, 2 or 3.
        if (dataFile < 1 || dataFile > 3) throw new ApplicationException("Please select a Data File.");

        // Clean old jobs first.
        PruneJobsFromMemory();

        // re-use an identical job that is already running for this user
        // Is the same work already running for this user? (Prevents double clicks creating duplicates.)
        foreach (ModuleCertificateDataJob r in Jobs.Values)
        {
            // Same owner, course, batch ...
            if (r.Kind == "build" && r.OwnerId == ownerId && r.CourseId == courseId && r.BatchId == batchId
                // ... same file type and mode, and still queued/running ...
                && r.DataFile == dataFile && r.Fast == fast && (r.State == ModuleCertificateDataState.Queued || r.State == ModuleCertificateDataState.Running))
                // ... then just return the existing job.
                return r;
        }

        // Course code (like "O").
        string code;
        // Open database to validate the choice.
        using (EConnectContext ctx = new EConnectContext())
        {
            // Read the code of the course (null if the course doesn't exist).
            code = ctx.Courses.Where(c => c.ID == courseId).Select(c => c.Code).FirstOrDefault();
            // No such course -> error.
            if (string.IsNullOrEmpty(code)) throw new ApplicationException("Invalid course.");
            // Does this batch really belong to this course?
            bool ok = ctx.ModuleCertificateBatchs.Any(b => b.ID == batchId && b.CourseID == courseId);
            // Mismatch -> error (stops people tampering with ids).
            if (!ok) throw new ApplicationException("The selected batch does not belong to the selected course.");
        }

        // Create the ticket.
        ModuleCertificateDataJob job = new ModuleCertificateDataJob();
        // Random unique id (32 hex letters).
        job.Id = Guid.NewGuid().ToString("N");
        // This is a build job.
        job.Kind = "build";
        // Remember the owner.
        job.OwnerId = ownerId;
        // Store the course.
        job.CourseId = courseId;
        // Store the batch.
        job.BatchId = batchId;
        // Store the file type.
        job.DataFile = dataFile;
        // Store Fast/Normal.
        job.Fast = fast;
        // Replace any character that is not letter/digit/_/- with "_" so it is safe inside a file name.
        job.CourseCode = System.Text.RegularExpressions.Regex.Replace(code, @"[^A-Za-z0-9_\-]", "_");
        // Files will be created in ~/Download.
        job.WorkDir = DownloadRoot;      // files go directly in ~/Download (same as the original page)
        // First message shown to the user.
        job.Message = "Waiting to start...";
        // Put the ticket in the shared list so "status" calls can find it.
        Jobs[job.Id] = job;

        // Create a background thread that will run RunBuild(job). The web request returns immediately and does not wait.
        Thread t = new Thread(delegate() { RunBuild(job); });
        t.IsBackground = true;
        t.Start();
        return job;
    }

    // Wait for a free place at the gate (max-2-builds / max-3-packs rule).
    static bool AcquireGate(SemaphoreSlim gate, ModuleCertificateDataJob job)
    {
        // Try to enter, waiting up to 0.5 s each time; loop while the gate is full.
        while (!gate.Wait(500))
        {
            // If the user cancelled while waiting, give up (false).
            if (job.CancelRequested) return false;
        }
        // We got in.
        return true;
    }

    // THE COOK for build jobs. Runs in a background thread.
    static void RunBuild(ModuleCertificateDataJob job)
    {
        // Wait for the gate; if cancelled while waiting ...
        if (!AcquireGate(BuildGate, job))
        {
            // ... mark the job cancelled and stop.
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled."; job.Finished = DateTime.Now;
            return;
        }
        try
        {
            // Now working.
            job.State = ModuleCertificateDataState.Running;
            // Remember the start time (for the "elapsed" timer).
            job.Started = DateTime.Now;
            // Make sure the Download folder exists.
            Directory.CreateDirectory(job.WorkDir);

            // Fast mode -> look for an old file/folder (no database work).
            if (job.Fast) UseExistingOutput(job);
            // Normal mode + Photos -> write photo files into a new folder.
            else if (job.DataFile == 3) BuildPhotos(job);
            // Normal mode + Module/Personal data -> create a new Access database file.
            else BuildAccdb(job);

            // All good: 100%.
            job.Percent = 100;
            // Final text.
            job.Message = "Completed.";
            // Mark Done (the browser's next status call sees this).
            job.State = ModuleCertificateDataState.Done;
        }
        // The user pressed Cancel ...
        catch (ModuleCertificateDataCancelledException)
        {
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled.";
            // ... delete half-made files.
            DiscardIncompleteOutput(job);
        }
        // Any other error ...
        catch (Exception ex)
        {
            // ... mark as failed,
            job.State = ModuleCertificateDataState.Error;
            // ... keep the reason so the page can display it,
            job.ErrorText = ex.Message;
            job.Message = "Failed.";
            DiscardIncompleteOutput(job);
        }
        // "finally" runs ALWAYS (success, error or cancel):
        finally
        {
            // Record the finish time.
            job.Finished = DateTime.Now;
            // Give the gate place back so another job can start. (Very important - otherwise the gate would fill up forever.)
            BuildGate.Release();
        }
    }

    // -------------------------------------------------------------------- helpers
    // Runs a SELECT and returns a DataTable. Opens its own connection so it is safe on a background thread (no HttpContext needed).
    static DataTable Query(string sql, params SqlParameter[] ps)
    {
        // Same connection string the page already uses for its stored-procedure calls.
        // (If you prefer DbUtility.GetDataTable(sql, new EConnect.Connections.SqlCon(), ...) swap it in here -
        //  but check that SqlCon does not depend on HttpContext because this runs on a background thread.)
        // Connection string.
        string cs = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
        // Connection (auto-closed).
        using (SqlConnection con = new SqlConnection(cs))
        // Command holding the SQL text.
        using (SqlCommand cmd = new SqlCommand(sql, con))
        {
            // Allow up to 30 minutes for big queries.
            cmd.CommandTimeout = 1800;
            // If parameters (@CourseId, @Batch ...) were passed ...
            // cmd.Parameters.AddRange(ps);  -> attach them (parameters prevent SQL injection).
            if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
            // DataAdapter = bridge that fills a DataTable.
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                // Empty table in memory.
                DataTable dt = new DataTable();
                // Run the query and fill the table with all rows.
                da.Fill(dt);
                // Give the table back.
                return dt;
            }
        }
    }

    // Updates progress: maps "done of total" into a percent range from..to.
    static void Report(ModuleCertificateDataJob job, long done, long total, double from, double to, string msg)
    {
        // Avoid dividing by zero.
        if (total <= 0) total = 1;
        // Never go over 100% of the range.
        if (done > total) done = total;
        // Items done.
        job.Processed = done;
        // Items in total.
        job.Total = total;
        // Example: from=10,to=95,done=half -> 52.5%.
        job.Percent = from + (to - from) * done / (double)total;
        // Message for the user.
        job.Message = msg;
    }

    /// <summary>
    /// Only when a build is cancelled or fails: remove the half-written file/folder THIS job created
    /// (a half-written .accdb would otherwise look like a valid file). Completed files are never deleted.
    /// </summary>
    // Clean-up after Cancel/Error: delete the half-made file/folder this job created. (Finished files are NEVER deleted.)
    static void DiscardIncompleteOutput(ModuleCertificateDataJob job)
    {
        // Fast jobs only READ old files, so there is nothing to delete.
        if (job.Fast) return;      // Fast jobs only read existing files - never delete anything
        try
        {
            // OleDb keeps the Access file open in a pool; release it so the file can be deleted.
            OleDbConnection.ReleaseObjectPool();
            // Force .NET to clean up objects that may hold the file open.
            GC.Collect();
            // Wait until that clean-up finishes.
            GC.WaitForPendingFinalizers();
            // If an .accdb was being made ...
            if (!string.IsNullOrEmpty(job.AccdbPath))
            {
                // ... delete it,
                if (File.Exists(job.AccdbPath)) File.Delete(job.AccdbPath);
                // ... and its lock file (.laccdb) that Access leaves next to it.
                string lk = Path.ChangeExtension(job.AccdbPath, ".laccdb");
                if (File.Exists(lk)) File.Delete(lk);
            }
            // If a photo folder was being made, delete the folder.
            if (!string.IsNullOrEmpty(job.PhotoDir)) TryDeleteDir(job.PhotoDir);
        }
        // Clean-up must not throw.
        catch { }
    }

    // Delete a folder and everything in it, ignoring errors.
    static void TryDeleteDir(string path)
    {
        try { if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) Directory.Delete(path, true); }
        catch { }
    }

    /// <summary>
    /// OleDb keeps the .accdb open (pooled) after Close() - that is what leaves the .laccdb lock file behind.
    /// Release the pool and wait until the file can be opened exclusively before it is archived / streamed.
    /// </summary>
    // After writing the .accdb, Access may still hold it locked. Wait until it can be opened exclusively.
    static void WaitForAccessUnlock(string accdbPath)
    {
        // Close pooled connections.
        OleDbConnection.ReleaseObjectPool();
        GC.Collect();
        GC.WaitForPendingFinalizers();

        // Try up to 60 times x 0.5 s = ~30 seconds.
        for (int i = 0; i < 60; i++)       // up to ~30 s
        {
            try
            {
                // Try to open the file with FileShare.None (nobody else may use it). If that works, it is free.
                using (new FileStream(accdbPath, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                // Free: also delete the leftover .laccdb lock file, then return.
                try { string lk = Path.ChangeExtension(accdbPath, ".laccdb"); if (File.Exists(lk)) File.Delete(lk); }
                catch { }
                return;
            }
            // Still locked: wait half a second and try again.
            catch (IOException) { Thread.Sleep(500); }
        }
        // After 30 s give up with a friendly error.
        throw new ApplicationException("The Access file is still locked by the database engine. Please try again.");
    }

    // -------------------------------------------------------------------- NOT-FOUND CHANGE (helpers)
    // Turns a registration number (any type from the database) into plain text so two lists can be compared.
    // Numbers are normalised ("00123" and 123 both become "123"); anything else is just trimmed.
    static string NormReg(object o)
    {
        if (o == null || o == DBNull.Value) return "";
        string s = Convert.ToString(o).Trim();
        long n;
        return long.TryParse(s, out n) ? n.ToString() : s;
    }

    // Finds the registration numbers of the batch that are NOT in the "found" list and stores them in the job.
    //   job       : the build job (batch id, data file, results are stored here)
    //   found     : registration numbers for which data really came out of the database
    //   typeLabel : "Photo", "Personal" or "Module" (3rd column of the Excel)
    // Module / Personal ignore blocked requests (same as their SQL); Photo uses every request of the batch (same as the photo SQL).
    static void FindMissingRegNos(ModuleCertificateDataJob job, HashSet<string> found, string typeLabel)
    {
        try
        {
            string sql = "select distinct Registration_No from ModuleCertificateRequest where Batch_ID = @Batch"
                       + (job.DataFile == 3 ? "" : " and Is_Blocked = 0")
                       + " order by Registration_No";
            DataTable dt = Query(sql, new SqlParameter("@Batch", job.BatchId));
            List<string> missing = new List<string>();
            foreach (DataRow r in dt.Rows)
            {
                string reg = NormReg(r[0]);
                // Skip empty values; keep the numbers that were not found.
                if (reg.Length > 0 && !found.Contains(reg)) missing.Add(reg);
            }
            job.MissingRegNos = missing;
            job.MissingDataType = typeLabel;
        }
        catch (Exception)
        {
            // The check must never break the real download; just tell the user it could not be done.
            job.Warning = "Could not check for registration numbers that are not found.";
        }
    }

    // Creates the Excel (.xlsx) file in memory: S.No. | Registration Number | Data Type.
    // No Excel library is needed: an .xlsx is a ZIP of small XML files, written here with DotNetZip (already used by this page).
    public static byte[] BuildMissingExcel(ModuleCertificateDataJob job)
    {
        UTF8Encoding utf8 = new UTF8Encoding(false);
        StringBuilder sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        // Column widths.
        sb.Append("<cols><col min=\"1\" max=\"1\" width=\"8\" customWidth=\"1\"/><col min=\"2\" max=\"2\" width=\"24\" customWidth=\"1\"/><col min=\"3\" max=\"3\" width=\"16\" customWidth=\"1\"/></cols>");
        sb.Append("<sheetData>");
        // Header row.
        sb.Append("<row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>S.No.</t></is></c><c r=\"B1\" t=\"inlineStr\"><is><t>Registration Number</t></is></c><c r=\"C1\" t=\"inlineStr\"><is><t>Data Type</t></is></c></row>");
        // One row per registration number. The number is stored as TEXT so Excel never shows it as 1.2E+10.
        for (int i = 0; i < job.MissingRegNos.Count; i++)
        {
            int row = i + 2;
            sb.Append("<row r=\"" + row + "\">");
            sb.Append("<c r=\"A" + row + "\"><v>" + (i + 1) + "</v></c>");
            sb.Append("<c r=\"B" + row + "\" t=\"inlineStr\"><is><t>" + System.Security.SecurityElement.Escape(job.MissingRegNos[i]) + "</t></is></c>");
            sb.Append("<c r=\"C" + row + "\" t=\"inlineStr\"><is><t>" + System.Security.SecurityElement.Escape(job.MissingDataType) + "</t></is></c>");
            sb.Append("</row>");
        }
        sb.Append("</sheetData></worksheet>");

        using (ZipFile zip = new ZipFile())
        {
            zip.AddEntry("[Content_Types].xml", utf8.GetBytes(
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>"));
            zip.AddEntry("_rels/.rels", utf8.GetBytes(
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>"));
            zip.AddEntry("xl/workbook.xml", utf8.GetBytes(
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                "<sheets><sheet name=\"Not Found\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>"));
            zip.AddEntry("xl/_rels/workbook.xml.rels", utf8.GetBytes(
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>"));
            zip.AddEntry("xl/worksheets/sheet1.xml", utf8.GetBytes(sb.ToString()));
            using (MemoryStream ms = new MemoryStream())
            {
                zip.Save(ms);
                return ms.ToArray();
            }
        }
    }

    // -------------------------------------------------------------------- BUILD .accdb
    // BUILD THE ACCESS FILE (.accdb) for "Candidate Module Data" (1) or "Candidate Personal Data" (2).
    // Steps: copy a blank template -> read rows from SQL Server -> insert them one by one into the Access file -> wait until Access releases the file.
    static void BuildAccdb(ModuleCertificateDataJob job)
    {
        // Local copy of the course id (shorter to type).
        Int32 CourseId = job.CourseId;
        // Local copy of the batch id.
        Int32 BatchID = job.BatchId;
        // Course code for the file name.
        string courseCode = job.CourseCode;
        // C_M_D = Candidate Module Data, C_P_D = Candidate Personal Data (used as the file name prefix).
        string FileTypeShortName = job.DataFile == 1 ? "C_M_D" : "C_P_D";

        // Parameter @CourseId (type Int). Parameters keep the SQL safe.
        SqlParameter courseParam = new SqlParameter("@CourseId", SqlDbType.Int);
        // Give it its value.
        courseParam.Value = CourseId;
        // Parameter @Batch.
        SqlParameter batchParam = new SqlParameter("@Batch", SqlDbType.Int);
        // Its value.
        batchParam.Value = BatchID;
        // Put both in an array to pass to Query().
        SqlParameter[] parameters = { courseParam, batchParam };

        // File name without extension, e.g. C_M_D_15_O_181120261530 (prefix_batch_course_ddMMyyyyHHmm = date and time).
        string baseFileName = FileTypeShortName + "_" + BatchID + "_" + courseCode + "_" + DateTime.Now.ToString("ddMMyyyyHHmm");
        // Add the extension .accdb.
        string filename = baseFileName + ".accdb";
        // Counter used if the name already exists.
        int dupe = 1;
        // If a file with this name already exists (two runs in the same minute) ...
        while (File.Exists(Path.Combine(job.WorkDir, filename)))        // never overwrite an existing file
            // ... add _2, _3 ... so an old file is NEVER overwritten.
            filename = baseFileName + "_" + (++dupe) + ".accdb";
        // Full path = Download folder + file name.
        string mdbFilePath = Path.Combine(job.WorkDir, filename);
        // Save the path in the job (so Cancel can delete a half-made file).
        job.AccdbPath = mdbFilePath;

        // Tell the user: 1%.
        SetProgress(job, 1, "Creating blank Access file...");
        // Choose the empty template: module-detail template for file 1, personal-detail template for file 2.
        string template = HostingEnvironment.MapPath(job.DataFile == 1
            ? "~/StandardFileFormat/Standard_OABC_module_detail.accdb"
            : "~/StandardFileFormat/Standard_OABC_personal_detail.accdb");
        // Copy the template to the new file name (true = overwrite allowed).
        File.Copy(template, mdbFilePath, true);
        // The template may be marked read-only; copies would be read-only too, so clear that.
        File.SetAttributes(mdbFilePath, FileAttributes.Normal);   // template may be read-only
        // Make sure the table CERT has an "ApaarId" column (add it if the old template doesn't).
        EnsureApaarIdColumn(mdbFilePath);                          // template may not have the ApaarId column yet

        // 3%: now reading from SQL Server (can take a while).
        SetProgress(job, 3, "Reading records from the database (this can take a minute)...");
        // Will hold the SELECT text.
        String sql = "";
        // File 1 = MODULE DATA.
        if (job.DataFile == 1)
        {
            // SQL for MODULE DATA. In plain words: "for every PASSED module of candidates whose certificate request is in this batch, return:
            //  registration number, level (1=O,2=A,3=B,4=C), module code, module name, hours, credits, passing month name, passing year,
            //  grade, empty remarks, 'Y' (module certificate yes) and the candidate's (encrypted) Apaar id".
            // Rules in the WHERE part: request not blocked; matching course/registration/module; result is 'Pass'
            //  (or the exam was cancelled but the old result was Pass); course and batch equal the parameters;
            //  and skip candidates who have a guardian name but no affidavit number (NOT EXISTS ...).
            sql = "select  a.Registration_Number as 'registration_no'," +
                                "case a.Course_ID  when 1 then 'O' when 2 then 'A' when 3 then 'B' when 4 then 'C' end  as 'level_code'," +
                                "b.Short_Name  module_code ,b.Name  module_desc,isnull(b.NumberOfHours, '') hours,isnull(b.NumberOfCredits, '') credits," +
                                "DateName( month , DateAdd( month , a.exam_month , -1 ) ) as 'passing_month'," +
                                "a.Exam_Year as 'passing_year', r.Code as 'grade', '' as 'module_remarks', 'Y' as 'whether_module_certificate',(select  top 1 apaar_id from  nielit.dbo.course_registration_application cra  " +
                                 " where  cra.Course_ID = m.Course_ID  and a.Module_ID = m.Module_ID and a.Candidate_ID = cra.Candidate_ID) as apaarID" +
                                " from Course_Exam_Application_Detail a , Module b, ModuleCertificateRequest m , Result_Grading r " +
                                "where m.Is_Blocked = 0 and a.Registration_Number =m.Registration_No and a.Course_ID = m.Course_ID " +
                                "and a.Module_ID = b.ID and b.ID = m.Module_ID and ((a.Result_Grade_ID = r.ID and r.Description = 'Pass') OR (a.Is_Canceled = 1 and a.Old_Result_Grade_ID = r.ID and r.Description = 'Pass'))  and a.Course_ID = @CourseId" + " and m.Batch_ID =@Batch " +
                               "and not exists (select 1 from Candidate c, Course_Exam_Application_Detail rd, course_registration_application cra where rd.Candidate_ID =c.id and rd.Registration_Number =a.Registration_Number and cra.Candidate_ID =c.id and ((c.Guardian_Name is not null and cra.affidavitNo is null )  ))";
        }
        else
        {
            // SQL for PERSONAL DATA: one row per candidate in the batch with: registration no, name, father/mother/guardian name,
            //  affidavit number & date, date of birth, level code, plus many empty/default fields the Access template needs
            //  (certificate_no, phase info, address ... left blank) and the Apaar id (encrypted).
            // The LEFT JOIN picks the latest registration application (max id) of the candidate for that course.
            sql = "select  '' certificate_no, a.Registration_No as 'registration_no', b.Name as 'Name'," +
                            "b.Father_Name as 'f_name', b.Mother_Name as 'm_name', b.Guardian_Name as 'g_Name'," +
                            "cra.affidavitNo as 'affidavit_srno', cra.affidavitDate as 'affidavit_date', b.Dob as 'd_o_b'," +
                            "'0' as 'phase_no', cast(GETDATE() as date) as 'phase_generation_date','January' as 'phase_month','1900' as 'phase_year'," +
                            "case a.Course_ID  when 1 then 'O' when 2 then 'A' when 3 then 'B' when 4 then 'C' end  as 'level_code', " +
                            "'' as 'final_grade', '0' as 'overall_percentage', '' as 'address1' , '' as 'address2', '' as 'address3','' as 'city','' as 'State','' as 'pin', '' as 'remarks', cra.Apaar_ID apaarID" +
                            " from  ModuleCertificateRequest m ,Registration_Detail a join Candidate b on a.Candidate_ID =b.ID left join " +
                            "course_registration_application cra  on  cra.Candidate_ID =b.id and cra.id =(select max(cra1.id)  from course_registration_application cra1 where cra1.Candidate_ID  = b.id and cra1.Course_ID =a.Course_ID ) and ((b.Guardian_Name is not null and cra.affidavitNo is not null ) ) where " +
                           "  a.Registration_No = m.Registration_No and a.Course_ID =@CourseId and m.Batch_ID = @Batch and m.Is_Blocked = 0 ";
        }

        // Run the SQL, get all rows in memory.
        DataTable dtTbl = Query(sql, parameters);
        // Number of rows.
        int total = dtTbl.Rows.Count;
        // Nothing to write -> friendly error.
        if (total == 0) throw new ApplicationException("No records found for the selected course and batch.");
        // Tell the progress system the total.
        job.Total = total;
        // Check the Cancel flag (we do this often so Cancel feels instant).
        if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();

        // NOT-FOUND CHANGE: collect the registration numbers that the SQL really returned, then compare them with
        // all registration numbers of the batch. The difference = "not found in the database" (shown in red + Excel list).
        SetProgress(job, 8, "Checking for registration numbers that are not found...");
        HashSet<string> foundRegs = new HashSet<string>();
        for (int k = 0; k < dtTbl.Rows.Count; k++) foundRegs.Add(NormReg(dtTbl.Rows[k]["registration_no"]));
        FindMissingRegNos(job, foundRegs, job.DataFile == 1 ? "Module" : "Personal");

        // 10%: starting to write into Access.
        SetProgress(job, 10, "Writing records to the Access file...");

        // Connection object for the Access file.
        OleDbConnection connection = new OleDbConnection();
        // Command object (created later).
        OleDbCommand command = null;
        try
        {
            // Connection string: use the ACE (Access) driver and open our new file. (The ACE driver must be installed on the server.)
            string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
            // Assign it.
            connection.ConnectionString = connect;
            // Open the Access file.
            connection.Open();
            // Empty table CERT first (the template might contain sample rows).
            command = new OleDbCommand("delete from [CERT]", connection);
            // Run the delete.
            command.ExecuteNonQuery();
            // Will hold each INSERT text.
            String sqlStr = "";

            // MODULE DATA: insert rows into CERT.
            if (job.DataFile == 1)
            {
                // Loop over every SQL row.
                for (int i = 0; i < dtTbl.Rows.Count; i++)
                {
                    // Stop quickly if the user cancelled.
                    if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();
                    // The Apaar id is stored ENCRYPTED in SQL Server; read the encrypted text.
                    string encryptedApaarID = dtTbl.Rows[i]["apaarID"].ToString();
                            // Decrypt it to the real id before writing it to the Access file.
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);

                            // Start of the INSERT text: the column names of table CERT ...
                            sqlStr = " insert into [CERT] (registration_no, level_code, module_code, module_desc, hours, credits, passing_month, " +
                                     " passing_year, grade, module_remarks, whether_module_certificate,ApaarId";
                            sqlStr += "      ) " +
                                           // ... and the matching placeholders (@name). Placeholders are filled by parameters below, avoiding quote problems.
                                           " values(@registration_no, @level_code, @module_code,@module_desc ,@hours,@credits, @passing_month, " +
                                            "@passing_year, @grade,@module_remarks,@whether_module_certificate,@decryptedApaarID ";
                            sqlStr += ")";

                            // Make a command from the INSERT text.
                            command = new OleDbCommand(sqlStr, connection);
                            // Start with no parameters.
                            command.Parameters.Clear();
                            // The next 11 lines give each placeholder its value taken from the current row (registration_no, level_code, module_code,
                            //  module_desc, hours, credits, passing_month, passing_year, grade, module_remarks, whether_module_certificate).
                            // NOTE: OleDb matches parameters by POSITION, not by name, so the ORDER of these lines must equal the order in the INSERT.
                            command.Parameters.AddWithValue("@registration_no", dtTbl.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@level_code", dtTbl.Rows[i]["level_code"]);
                            command.Parameters.AddWithValue("@module_code", dtTbl.Rows[i]["module_code"]);
                            command.Parameters.AddWithValue("@module_desc", dtTbl.Rows[i]["module_desc"]);
                            command.Parameters.AddWithValue("@hours", dtTbl.Rows[i]["hours"]);
                            command.Parameters.AddWithValue("@credits", dtTbl.Rows[i]["credits"]);
                            command.Parameters.AddWithValue("@passing_month", dtTbl.Rows[i]["passing_month"]);
                            command.Parameters.AddWithValue("@passing_year", dtTbl.Rows[i]["passing_year"]);
                            command.Parameters.AddWithValue("@grade", dtTbl.Rows[i]["grade"]);
                            command.Parameters.AddWithValue("@module_remarks", dtTbl.Rows[i]["module_remarks"]);
                            command.Parameters.AddWithValue("@whether_module_certificate", dtTbl.Rows[i]["whether_module_certificate"]);
                            // Last value: the decrypted Apaar id.
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);
                            // Insert this one row into Access.
                            command.ExecuteNonQuery();
                    // Every 50 rows (and at the very end) update the progress bar between 10% and 95%.
                    if ((i % 50) == 0 || i == total - 1) Report(job, i + 1, total, 10, 95, "Writing records to the Access file...");
                }
            }
            else
            {
                // PERSONAL DATA: same idea, different columns.
                for (int i = 0; i < dtTbl.Rows.Count; i++)
                {
                    // Cancel check.
                    if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();
                    // Encrypted Apaar id.
                    string encryptedApaarID = dtTbl.Rows[i]["apaarID"].ToString();
                            // Decrypted Apaar id.
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);

                            // Leftover code: prepares text for an empty/non-empty affidavit date.
                            // NOTE: sqlStr is overwritten right below, so these two assignments have no effect.
                            if (dtTbl.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                            {
                                sqlStr = "NULL,'";
                            }
                            else
                            {
                                sqlStr = "'" + dtTbl.Rows[i]["affidavit_date"] + "','";
                            }
                            // INSERT text for personal data. "[MS Access;Database=path].[CERT]" explicitly names the Access file and table CERT.
                            sqlStr = " insert into [MS Access;Database=" + mdbFilePath + "].[CERT] (certificate_no, registration_no, Name, f_name, m_name, g_name, " +
                                     " affidavit_srno, affidavit_date, d_o_b, phase_no, phase_generation_date, phase_month, phase_year, level_code, final_grade, " +
                                     " overall_percentage, address1, address2, address3, city, State, pin, remarks,ApaarId";

                            sqlStr += "      ) " +
                                                                           // Placeholders for all 24 columns (same order as the column list above).
                                                                           " values(@certificate_no, @registration_no, @Name,@f_name, @m_name,@g_name,@affidavit_srno,@affidavit_date, @d_o_b,@phase_no,@phase_generation_date" +
                                                                           ", @phase_month,@phase_year,@level_code,@final_grade,@overall_percentage,@address1,@address2,@address3,@city,@State,@pin,@remarks,@decryptedApaarID)";


                            // Make the command.
                            command = new OleDbCommand(sqlStr, connection);
                            // No old parameters.
                            command.Parameters.Clear();
                            // Next lines give each placeholder its value from the current row (certificate_no, registration_no, Name, f_name, m_name, g_name, affidavit_srno ...).
                            command.Parameters.AddWithValue("@certificate_no", dtTbl.Rows[i]["certificate_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTbl.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@Name", dtTbl.Rows[i]["Name"]);
                            command.Parameters.AddWithValue("@f_name", dtTbl.Rows[i]["f_name"]);
                            command.Parameters.AddWithValue("@m_name", dtTbl.Rows[i]["m_name"]);
                            command.Parameters.AddWithValue("@g_name", dtTbl.Rows[i]["g_name"]);
                            command.Parameters.AddWithValue("@affidavit_srno", dtTbl.Rows[i]["affidavit_srno"]);
                            // Affidavit date. NOTE: sqlStr was replaced by the INSERT text, so "sqlStr == "NULL"" is never true and the row value is used as-is.
                            // (If the date is empty the database value is already NULL, so it still works.)
                            command.Parameters.AddWithValue("@affidavit_date", sqlStr == "NULL" ? (object)DBNull.Value : dtTbl.Rows[i]["affidavit_date"]);
                            // Date of birth converted to DateTime so Access stores a real date.
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTbl.Rows[i]["d_o_b"]));
                            command.Parameters.AddWithValue("@phase_no", dtTbl.Rows[i]["phase_no"]);
                            // Phase generation date (today's date) converted to DateTime.
                            command.Parameters.AddWithValue("@phase_generation_date", Convert.ToDateTime(dtTbl.Rows[i]["phase_generation_date"]));
                            command.Parameters.AddWithValue("@phase_month", dtTbl.Rows[i]["phase_month"]);
                            command.Parameters.AddWithValue("@phase_year", dtTbl.Rows[i]["phase_year"]);
                            command.Parameters.AddWithValue("@level_code", dtTbl.Rows[i]["level_code"]);
                            command.Parameters.AddWithValue("@final_grade", dtTbl.Rows[i]["final_grade"]);
                            command.Parameters.AddWithValue("@overall_percentage", dtTbl.Rows[i]["overall_percentage"]);
                            command.Parameters.AddWithValue("@address1", dtTbl.Rows[i]["address1"]);
                            command.Parameters.AddWithValue("@address2", dtTbl.Rows[i]["address2"]);
                            command.Parameters.AddWithValue("@address3", dtTbl.Rows[i]["address3"]);
                            command.Parameters.AddWithValue("@city", dtTbl.Rows[i]["city"]);
                            command.Parameters.AddWithValue("@State", dtTbl.Rows[i]["State"]);
                            command.Parameters.AddWithValue("@pin", dtTbl.Rows[i]["pin"]);
                            command.Parameters.AddWithValue("@remarks", dtTbl.Rows[i]["remarks"]);
                            // Decrypted Apaar id (last placeholder).
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);
                            // Insert the row.
                            command.ExecuteNonQuery();
                    // Progress update every 50 rows.
                    if ((i % 50) == 0 || i == total - 1) Report(job, i + 1, total, 10, 95, "Writing records to the Access file...");
                }
            }
        }
        // Always run, even after errors/cancel, so the Access file is released:
        finally
        {
            // Release the command.
            if (command != null) command.Dispose();
            // Close the connection if still open (ignore errors).
            try { if (connection.State == ConnectionState.Open) connection.Close(); } catch { }
            // Release the connection object.
            connection.Dispose();
        }

        // 96%: finishing.
        SetProgress(job, 96, "Finalising the Access file...");
        // Wait till Access really lets go of the file (see above).
        WaitForAccessUnlock(mdbFilePath);

        // Check the finished file.
        FileInfo fi = new FileInfo(mdbFilePath);
        // It must exist and not be empty, else error.
        if (!fi.Exists || fi.Length == 0) throw new ApplicationException("The Access file could not be created.");

        // Store the file name for the result.
        job.FileName = filename;
        // Store the file path.
        job.AccdbPath = mdbFilePath;
        // Number of records written.
        job.Records = total;
        // File size in bytes.
        job.SizeBytes = fi.Length;
    }

    /// <summary>
    /// Makes sure table [CERT] of the freshly copied .accdb has the ApaarId column
    /// (adds it when the template does not have it). Fixes: "unknown field name: 'ApaarId'".
    /// </summary>
    // Adds the column ApaarId to table CERT if the template doesn't have it (fixes "unknown field name 'ApaarId'" error).
    static void EnsureApaarIdColumn(string mdbFilePath)
    {
        // Open the new .accdb.
        using (OleDbConnection con = new OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;"))
        {
            // Open the connection.
            con.Open();
            // Becomes true if the column exists.
            bool found = false;
            // Ask Access for the list of columns of table CERT.
            DataTable cols = con.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, "CERT", null });
            // Check every column name ...
            foreach (DataRow r in cols.Rows)
            {
                // ... ignoring upper/lower case.
                if (string.Equals(Convert.ToString(r["COLUMN_NAME"]), "ApaarId", StringComparison.OrdinalIgnoreCase)) { found = true; break; }
            }
            // Column missing:
            if (!found)
            {
                // add it as a text column of 255 characters.
                using (OleDbCommand cmd = new OleDbCommand("ALTER TABLE [CERT] ADD COLUMN [ApaarId] TEXT(255)", con))
                    cmd.ExecuteNonQuery();
            }
        }
        // Release the file so the next step can open it.
        OleDbConnection.ReleaseObjectPool();
    }

    // Small helper: set percent and message in one line.
    static void SetProgress(ModuleCertificateDataJob job, double pct, string msg)
    {
        job.Percent = pct;
        job.Message = msg;
    }

    // -------------------------------------------------------------------- BUILD photos (folder of .jpg)
    // BUILD PHOTOS: writes every candidate's photo as <registrationNo>.jpg into a new folder.
    static void BuildPhotos(ModuleCertificateDataJob job)
    {
        // SQL: for requests of this batch, get the photo bytes (Uploaded_File) and the registration number. "distinct" removes duplicates.
        string sqlphotoId = "select distinct uf.Uploaded_File as 'Photo' ,mcr.Registration_No as 'RegistrationNo' from Uploaded_File uf, Regn_I_Card_Candidate_Photos ricp, ModuleCertificateRequest mcr where mcr.Registration_No =ricp.Registration_No and ricp.Photo_uploaded_file_Id =uf.ID and mcr.Batch_ID = @Batch  ";

        // Folder name like C_Photo_15_O_181120261530.
        string baseDirName = "C_Photo_" + job.BatchId + "_" + job.CourseCode + "_" + DateTime.Now.ToString("ddMMyyyyHHmm");
        // Start with that name.
        string dirName = baseDirName;
        int dupe = 1;
        // If the folder already exists add _2, _3 ... never reuse an old folder.
        while (Directory.Exists(Path.Combine(job.WorkDir, dirName)))    // never reuse an existing folder
            dirName = baseDirName + "_" + (++dupe);
        // Full folder path.
        string dir = Path.Combine(job.WorkDir, dirName);
        // Create the folder on disk.
        Directory.CreateDirectory(dir);
        // Remember the folder name.
        job.DirName = dirName;
        // Remember the folder path (so Cancel can delete it).
        job.PhotoDir = dir;

        // estimate only (used for the progress bar)
        // Guess of how many photos there will be (only for the progress bar).
        long estimate = 0;
        try
        {
            // Count the requests in this batch.
            DataTable dc = Query("select count(*) from ModuleCertificateRequest where Batch_ID = @Batch",
                new SqlParameter("@Batch", job.BatchId));
            // Use that count as the estimate.
            estimate = Convert.ToInt64(dc.Rows[0][0]);
        }
        catch { }
        // Avoid dividing by zero.
        if (estimate <= 0) estimate = 1;

        // 2%: reading photos.
        SetProgress(job, 2, "Reading photos from the database...");
        // written = photos saved, missing = rows without image data.
        long written = 0, missing = 0;
        // Registration numbers already saved.
        HashSet<string> seen = new HashSet<string>();

        // Connection string.
        string cs = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
        // Open a connection ...
        using (SqlConnection con = new SqlConnection(cs))
        // ... and the photo command.
        using (SqlCommand cmd = new SqlCommand(sqlphotoId, con))
        {
            // 0 = never time out (photo queries can be long).
            cmd.CommandTimeout = 0;
            // Parameter @Batch.
            cmd.Parameters.Add(new SqlParameter("@Batch", job.BatchId));
            // Connect to SQL Server.
            con.Open();
            // Reader = read the rows ONE BY ONE (does not load all big photos into memory).
            using (SqlDataReader rd = cmd.ExecuteReader())
            {
                // Go to the next row; false when finished.
                while (rd.Read())
                {
                    // Cancel check.
                    if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();

                    // File name = registration number as a plain number.
                    string photoName = Convert.ToInt64(rd["RegistrationNo"]).ToString();
                    // The photo bytes (null if the cast fails).
                    byte[] data = rd["Photo"] as byte[];
                    // No picture data: count it as missing and go to the next row.
                    if (data == null || data.Length == 0) { missing++; continue; }

                    // Write the .jpg file into the folder.
                    File.WriteAllBytes(Path.Combine(dir, photoName + ".jpg"), data);
                    // Remember it.
                    seen.Add(photoName);
                    // Count it.
                    written++;

                    // Every 25 photos update progress.
                    if ((written % 25) == 0)
                    {
                        // Fraction done (max 1.0 = 100%).
                        double frac = Math.Min(1.0, written / (double)estimate);
                        // Photos done.
                        job.Processed = written;
                        // Total (never smaller than done).
                        job.Total = Math.Max(estimate, written);
                        // Percent from 5% to 90%.
                        job.Percent = 5 + 85 * frac;
                        // Message.
                        job.Message = "Saving candidate photos...";
                    }
                }
            }
        }

        // NOT-FOUND CHANGE: "seen" holds the registration numbers whose photo was really saved. Every other registration
        // number of the batch (no photo row, or empty image) is "not found" -> red line + Excel list.
        SetProgress(job, 91, "Checking for registration numbers that are not found...");
        FindMissingRegNos(job, seen, "Photo");

        // 92%: now splitting photos into ZIP parts.
        SetProgress(job, 92, "Organising photos into download parts...");
        // Decide which photos go into which part (max 500 MB each).
        PlanParts(job, dir);
        // NOT-FOUND CHANGE: the old warning "N photo record(s) had no image data and were skipped" was removed here.
        // Those photos are now part of the "not found" list (FindMissingRegNos above), which the page shows in red with the Excel link.
    }

    /// <summary>
    /// Splits the .jpg files of a photo folder into parts of at most MaxPartBytes (500 MB) using the real file sizes.
    /// Used by Normal Download (after writing the photos) and by Fast Download (existing folder).
    /// </summary>
    // Splits the .jpg files in a folder into parts of at most 500 MB, using real file sizes. Used by Normal and Fast photo download.
    static void PlanParts(ModuleCertificateDataJob job, string dir)
    {
        // List all .jpg files in the folder.
        FileInfo[] files = new DirectoryInfo(dir).GetFiles("*.jpg");
        // Empty folder -> error.
        if (files.Length == 0) throw new ApplicationException("No photos found in the folder " + Path.GetFileName(dir) + ".");
        // Sort by file name so every run gives the same part order.
        Array.Sort(files, delegate(FileInfo a, FileInfo b) { return string.CompareOrdinal(a.Name, b.Name); });

        // The list of parts.
        List<ModuleCertificateDataPart> parts = new List<ModuleCertificateDataPart>();
        // The part we are currently filling.
        ModuleCertificateDataPart cur = null;
        // Total size of all photos.
        long totalBytes = 0;
        // Go through the photos one by one.
        for (int i = 0; i < files.Length; i++)
        {
            // Start a NEW part if there is none yet, or if adding this photo would exceed 500 MB.
            if (cur == null || (cur.Count > 0 && cur.SizeBytes + files[i].Length > MaxPartBytes))
            {
                // Create a new part.
                cur = new ModuleCertificateDataPart();
                // Part number 1,2,3...
                cur.N = parts.Count + 1;
                // First photo number of this part.
                cur.From = i + 1;
                // Add to the list.
                parts.Add(cur);
            }
            // Put the photo in the current part.
            cur.Files.Add(files[i].Name);
            // Count the photo.
            cur.Count++;
            // Last photo number so far.
            cur.To = i + 1;
            // Add the size to the part.
            cur.SizeBytes += files[i].Length;
            // Add the size to the total.
            totalBytes += files[i].Length;
        }

        // Save folder name.
        job.DirName = Path.GetFileName(dir);
        // Save folder path.
        job.PhotoDir = dir;
        // Save the parts.
        job.Parts = parts;
        // Number of photos.
        job.Records = files.Length;
        // Total bytes.
        job.SizeBytes = totalBytes;
        // Progress numbers show "all done".
        job.Processed = files.Length;
        // Same.
        job.Total = files.Length;
    }

    // -------------------------------------------------------------------- FAST DOWNLOAD (re-use newest existing output)
    // true if a Normal build job is still creating this file/folder right now (so Fast must not pick a half-made file).
    static bool IsBeingBuilt(string path)
    {
        // Check all jobs.
        foreach (ModuleCertificateDataJob r in Jobs.Values)
        {
            // Only Normal build jobs create files.
            if (r.Kind != "build" || r.Fast) continue;
            // Only jobs still working matter.
            if (r.State != ModuleCertificateDataState.Queued && r.State != ModuleCertificateDataState.Running) continue;
            // If that job writes exactly this file or folder -> yes it is being built.
            if (string.Equals(r.AccdbPath, path, StringComparison.OrdinalIgnoreCase)
                || string.Equals(r.PhotoDir, path, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    // true if nobody else has the file open.
    static bool IsFileFree(string path)
    {
        try
        {
            // Try an exclusive open: success means free.
            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)) { }
            // Remove a leftover .laccdb lock file.
            try { string lk = Path.ChangeExtension(path, ".laccdb"); if (File.Exists(lk)) File.Delete(lk); } catch { }
            // Free.
            return true;
        }
        // Could not open: busy.
        catch (IOException) { return false; }
    }

    // FAST DOWNLOAD: do NOT touch the database; find the newest earlier file/folder in ~/Download.
    static void UseExistingOutput(ModuleCertificateDataJob job)
    {
        // 20%.
        SetProgress(job, 20, "Looking for the most recently created file in the Download folder...");
        // Folder to search.
        string root = job.WorkDir;

        // Photos: search folders.
        if (job.DataFile == 3)
        {
            // Folder names look like C_Photo_<batch>_<course>_...
            string prefix = "C_Photo_" + job.BatchId + "_" + job.CourseCode + "_";
            // Best (newest) folder so far.
            DirectoryInfo best = null;
            // Check every folder that matches the prefix.
            foreach (DirectoryInfo d in new DirectoryInfo(root).GetDirectories(prefix + "*"))
            {
                // Skip a folder still being made.
                if (IsBeingBuilt(d.FullName)) continue;
                // Keep the newest by creation time.
                if (best == null || d.CreationTime > best.CreationTime) best = d;
            }
            // Nothing found: tell the user to run Normal Download first.
            if (best == null)
                throw new ApplicationException("No previously created photo folder was found for this course and batch. Please run Normal Download first.");

            // 60%: counting.
            SetProgress(job, 60, "Counting photos in " + best.Name + "...");
            // Plan parts for the old folder.
            PlanParts(job, best.FullName);
            // Remember when it was created (shown to the user).
            job.CreatedOn = best.CreationTime;
        }
        else
        {
            // Access files: names like C_M_D_<batch>_<course>_... or C_P_D_...
            string prefix = (job.DataFile == 1 ? "C_M_D" : "C_P_D") + "_" + job.BatchId + "_" + job.CourseCode + "_";
            // Newest file so far.
            FileInfo best = null;
            // Check every .accdb file with the prefix.
            foreach (FileInfo f in new DirectoryInfo(root).GetFiles(prefix + "*.accdb"))
            {
                // Extra safety: must end with .accdb.
                if (!f.Name.EndsWith(".accdb", StringComparison.OrdinalIgnoreCase)) continue;
                // Skip empty files, files being made, or files still locked.
                if (f.Length == 0 || IsBeingBuilt(f.FullName) || !IsFileFree(f.FullName)) continue;
                // Keep the newest by last-write time.
                if (best == null || f.LastWriteTime > best.LastWriteTime) best = f;
            }
            // None found: ask the user to run Normal Download first.
            if (best == null)
                throw new ApplicationException("No previously created Access file was found for this course, batch and data file. Please run Normal Download first.");

            // Use this file name.
            job.FileName = best.Name;
            // Use this file path.
            job.AccdbPath = best.FullName;
            // Its size.
            job.SizeBytes = best.Length;
            // Record count unknown (no database used).
            job.Records = 0;                       // unknown without a database query
            // When it was last written.
            job.CreatedOn = best.LastWriteTime;
        }
        // Tell the page this is an existing file.
        job.Reused = true;
    }

    // -------------------------------------------------------------------- START PACK (ZIP only)
    // Creates the job that compresses the finished file/photos into a ZIP. Called by action=pack.
    public static ModuleCertificateDataJob StartPack(int ownerId, string parentId, string format, int partNo)
    {
        // Find the build job this ZIP belongs to.
        ModuleCertificateDataJob parent = Get(parentId, ownerId);
        // Not found/expired -> error.
        if (parent == null || parent.Kind != "build") throw new ApplicationException("This download session has expired. Please click 'Download Data' again.");
        // Build not finished -> error.
        if (parent.State != ModuleCertificateDataState.Done) throw new ApplicationException("The file is not ready yet.");

        // Clean the format text.
        format = (format ?? "").ToLowerInvariant();
        // Only ZIP is allowed.
        if (format != "zip") throw new ApplicationException("Only ZIP download is available.");
        // true when the data file is photos.
        bool photos = parent.DataFile == 3;
        // For photos the part number must be valid.
        if (photos && (partNo < 1 || partNo > parent.Parts.Count)) throw new ApplicationException("Invalid part number.");
        // Access files have no parts.
        if (!photos) partNo = 0;

        // names
        // ZIP name without ".zip".
        string baseName;
        // Photos: folder name (+ "_Download_2_out_of_5" when more than one part).
        if (photos) baseName = parent.DirName + (parent.Parts.Count > 1 ? "_Download_" + partNo + "_out_of_" + parent.Parts.Count : "");
        // Access: same as the .accdb name.
        else baseName = Path.GetFileNameWithoutExtension(parent.FileName);

        // ZIP is saved in the same Download folder.
        string packDir = parent.WorkDir;
        // Full ZIP path.
        string outPath = Path.Combine(packDir, baseName + ".zip");

        // re-use an identical pack (running, or finished and still on disk)
        // Is the same ZIP already being made or already finished?
        foreach (ModuleCertificateDataJob r in Jobs.Values)
        {
            // Same parent, format, part, owner and (running or done with file on disk) ...
            if (r.Kind == "pack" && r.ParentId == parent.Id && r.Format == format && r.PartNo == partNo && r.OwnerId == ownerId
                && (r.State == ModuleCertificateDataState.Queued || r.State == ModuleCertificateDataState.Running
                    || (r.State == ModuleCertificateDataState.Done && File.Exists(r.OutputPath))))
                // ... re-use it.
                return r;
        }

        // New pack ticket.
        ModuleCertificateDataJob job = new ModuleCertificateDataJob();
        // Unique id.
        job.Id = Guid.NewGuid().ToString("N");
        // It is a pack job.
        job.Kind = "pack";
        // Owner.
        job.OwnerId = ownerId;
        // Link to the build job.
        job.ParentId = parent.Id;
        // zip.
        job.Format = format;
        // Part number.
        job.PartNo = partNo;
        // Where the ZIP goes.
        job.OutputPath = outPath;
        // Name the user will see.
        job.DownloadName = Path.GetFileName(outPath);
        // MIME type.
        job.ContentType = "application/zip";
        // Register the ticket.
        Jobs[job.Id] = job;

        // That ZIP exists already: no need to compress again.
        if (File.Exists(outPath))        // the same ZIP was already created earlier: just download it
        {
            // Mark the job Done immediately (and set start/finish times on the next line); return it.
            job.Percent = 100; job.Message = "Ready."; job.State = ModuleCertificateDataState.Done;
            job.Started = DateTime.Now; job.Finished = DateTime.Now;
            return job;
        }

        // Initial message.
        job.Message = "Waiting to start...";
        // Start a background thread that compresses (next to it: IsBackground = true so it never blocks shutdown; Start() launches it).
        Thread t = new Thread(delegate() { RunPack(job, parent, packDir, baseName); });
        t.IsBackground = true;
        t.Start();
        return job;
    }

    // THE COOK for ZIP jobs (runs in a thread).
    static void RunPack(ModuleCertificateDataJob job, ModuleCertificateDataJob parent, string packDir, string baseName)
    {
        // Wait for one of the 3 compress places; cancelled while waiting -> stop.
        if (!AcquireGate(PackGate, job))
        {
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled."; job.Finished = DateTime.Now;
            return;
        }
        // ZIP is first written as "name.partial.zip" so nobody downloads a half-made ZIP.
        string partial = Path.Combine(packDir, baseName + ".partial.zip");
        try
        {
            // Now working.
            job.State = ModuleCertificateDataState.Running;
            job.Started = DateTime.Now;
            Directory.CreateDirectory(packDir);
            // Remove an old leftover partial file.
            if (File.Exists(partial)) File.Delete(partial);

            // Do the real compressing.
            PackZip(job, parent, partial);

            // Cancel check.
            if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();
            // Check the result.
            FileInfo fi = new FileInfo(partial);
            // ZIP must exist and not be empty.
            if (!fi.Exists || fi.Length == 0) throw new ApplicationException("The archive could not be created.");
            // Never overwrite an existing ZIP.
            if (File.Exists(job.OutputPath)) throw new ApplicationException("A file named " + Path.GetFileName(job.OutputPath) + " already exists in the Download folder.");
            // Rename partial -> final name (instant). Now it can be downloaded.
            File.Move(partial, job.OutputPath);

            job.Percent = 100;
            job.Message = "Ready.";
            job.State = ModuleCertificateDataState.Done;
        }
        // Cancelled:
        catch (ModuleCertificateDataCancelledException)
        {
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled.";
            // Delete the partial ZIP (ignore errors).
            try { if (File.Exists(partial)) File.Delete(partial); } catch { }
        }
        catch (Exception ex)
        {
            job.State = ModuleCertificateDataState.Error; job.ErrorText = ex.Message; job.Message = "Failed.";
            // Error: delete the partial ZIP as well (the job state was set to Error above).
            try { if (File.Exists(partial)) File.Delete(partial); } catch { }
        }
        finally
        {
            job.Finished = DateTime.Now;
            // Free the compress place (always, in "finally").
            PackGate.Release();
        }
    }

    // Creates the ZIP file with the DotNetZip library.
    static void PackZip(ModuleCertificateDataJob job, ModuleCertificateDataJob parent, string outFile)
    {
        // Message.
        job.Message = "Compressing to ZIP...";
        // Photos or Access?
        bool photos = parent.DataFile == 3;
        // Number of items inside the ZIP (1 for an .accdb).
        int entriesTotal = 1;

        // Create an empty ZIP in memory (disposed at the end).
        using (ZipFile zip = new ZipFile())
        {
            // Use ZIP64 when needed so files/archives larger than 4 GB are supported.
            zip.UseZip64WhenSaving = Zip64Option.AsNecessary;       // parts can be up to 500 MB / large .accdb
            // Use the standard "Deflate" method.
            zip.CompressionMethod = CompressionMethod.Deflate;

            // Photos:
            if (photos)
            {
                // JPEG is already compressed; just store it (much faster).
                zip.CompressionLevel = Ionic.Zlib.CompressionLevel.None;      // JPEGs do not compress: store them = much faster
                // The part to build.
                ModuleCertificateDataPart part = parent.Parts[job.PartNo - 1];
                // For each photo of that part ...
                foreach (string f in part.Files)
                    // ... add it inside a folder with the photo-folder's name.
                    zip.AddFile(Path.Combine(parent.PhotoDir, f), parent.DirName);   // keeps a folder inside the zip
                // Item count for the progress bar.
                entriesTotal = part.Files.Count;
            }
            else
            {
                // Access database compresses well: use normal compression.
                zip.CompressionLevel = Ionic.Zlib.CompressionLevel.Default;
                // Add the .accdb at the top level of the ZIP.
                zip.AddFile(parent.AccdbPath, "");
            }

            // Progress total.
            job.Total = entriesTotal;
            // Progress event: the library calls this while saving.
            zip.SaveProgress += delegate(object sender, SaveProgressEventArgs e)
            {
                // User pressed Cancel: tell the library to stop.
                if (job.CancelRequested) { e.Cancel = true; return; }
                // After each file is written: percent = files saved / files total.
                if (e.EventType == ZipProgressEventType.Saving_AfterWriteEntry && e.EntriesTotal > 0)
                {
                    // Files done.
                    job.Processed = e.EntriesSaved;
                    // Percent by file count (for photos).
                    job.Percent = 100.0 * e.EntriesSaved / e.EntriesTotal;
                }
                // Only ONE file inside (the .accdb): percent by bytes read.
                else if (e.EventType == ZipProgressEventType.Saving_EntryBytesRead && e.TotalBytesToTransfer > 0 && e.EntriesTotal <= 1)
                {
                    // Percent by bytes.
                    job.Percent = 100.0 * e.BytesTransferred / e.TotalBytesToTransfer;
                }
            };
            // Write the ZIP to disk now (the event above runs during this).
            zip.Save(outFile);
        }
    }

    // -------------------------------------------------------------------- status snapshot (for the AJAX handler in the page)
    // Builds the JSON the browser receives on every status poll.
    public static Dictionary<string, object> Snapshot(ModuleCertificateDataJob job, string pageUrl)
    {
        // Reply bag.
        Dictionary<string, object> d = new Dictionary<string, object>();
        // "queued" / "running" / "done" / "error" / "cancelled".
        d["state"] = job.State.ToString().ToLowerInvariant();
        // Percent between 0 and 100, rounded to 1 decimal.
        d["percent"] = Math.Round(Math.Max(0, Math.Min(100, job.Percent)), 1);
        // Message text.
        d["message"] = job.Message;
        // Items done.
        d["processed"] = job.Processed;
        // Items total.
        d["total"] = job.Total;
        // Error text, if any.
        d["error"] = job.ErrorText;
        // Start time (now if not started).
        DateTime start = job.Started == DateTime.MinValue ? DateTime.Now : job.Started;
        // End time (now if still running).
        DateTime end = job.Finished == DateTime.MinValue ? DateTime.Now : job.Finished;
        // Seconds used.
        d["elapsed"] = (int)(end - start).TotalSeconds;

        // A BUILD job finished: describe the result so the page can draw the blue download panel.
        if (job.State == ModuleCertificateDataState.Done && job.Kind == "build")
        {
            // Result bag.
            Dictionary<string, object> r = new Dictionary<string, object>();
            // "photos" or "accdb".
            r["kind"] = job.DataFile == 3 ? "photos" : "accdb";
            // Friendly title for the heading.
            r["title"] = job.DataFile == 1 ? "Candidate Module Data" : (job.DataFile == 2 ? "Candidate Personal Data" : "Candidate Photo");
            // Folder name (photos) or file name (accdb).
            r["name"] = job.DataFile == 3 ? job.DirName : job.FileName;
            // Number of records/photos.
            r["records"] = job.Records;
            // Size in bytes.
            r["sizeBytes"] = job.SizeBytes;
            // Warning text.
            r["warning"] = job.Warning;
            // NOT-FOUND CHANGE: how many registration numbers were not found (0 = nothing to show). The page shows the red line
            // and the "Download list (Excel)" link when this is more than 0.
            r["missingCount"] = job.MissingRegNos.Count;
            // true when it was a Fast download of an old file.
            r["reused"] = job.Reused;
            // When the old file was created (empty if new).
            r["createdOn"] = job.CreatedOn == DateTime.MinValue ? "" : job.CreatedOn.ToString("dd-MMM-yyyy HH:mm");
            // 500 MB limit (page shows it as "500 MB per part").
            r["maxPartBytes"] = MaxPartBytes;
            // List of photo parts.
            List<object> parts = new List<object>();
            // For each part ...
            foreach (ModuleCertificateDataPart p in job.Parts)
            {
                Dictionary<string, object> pd = new Dictionary<string, object>();
                // ... number, from-photo, to-photo, count and size ...
                pd["n"] = p.N; pd["from"] = p.From; pd["to"] = p.To; pd["count"] = p.Count; pd["sizeBytes"] = p.SizeBytes;
                // ... add to the list.
                parts.Add(pd);
            }
            // Attach the parts.
            r["parts"] = parts;
            // Attach the result to the reply.
            d["result"] = r;
        }
        // A PACK job finished: give the download link.
        if (job.State == ModuleCertificateDataState.Done && job.Kind == "pack")
        {
            // ZIP name.
            d["fileName"] = job.DownloadName;
            // Link the browser uses to download: <this page>?action=file&id=<jobId>.
            d["url"] = pageUrl + "?action=file&id=" + job.Id;
        }
        // Send it back (McdJson turns it into JSON).
        return d;
    }
}
