// =====================================================================================
//  ModuleCertificateData.cs      -> put in  App_Code\
//  Background build + pack engine for ModuleCertificateData.aspx
//  (C# 5 compatible: no ?. / $"" / nameof)
// =====================================================================================
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Hosting;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;
using Ionic.Zip;

public enum ModuleCertificateDataState { Queued = 0, Running = 1, Done = 2, Error = 3, Cancelled = 4 }

public class ModuleCertificateDataCancelledException : Exception
{
    public ModuleCertificateDataCancelledException() : base("Cancelled by user.") { }
}

public class ModuleCertificateDataPart
{
    public int N;
    public int From;          // 1-based index of first photo
    public int To;            // 1-based index of last photo
    public int Count;
    public long SizeBytes;
    public List<string> Files = new List<string>();
}

public class ModuleCertificateDataJob
{
    public string Id;
    public string Kind;               // "build" | "pack"
    public int OwnerId;
    public ModuleCertificateDataState State = ModuleCertificateDataState.Queued;
    public double Percent;
    public string Message = "";
    public long Processed;
    public long Total;
    public string ErrorText = "";
    public volatile bool CancelRequested;
    public DateTime Created = DateTime.Now;
    public DateTime Started = DateTime.MinValue;
    public DateTime Finished = DateTime.MinValue;

    // ---- build job ----
    public int CourseId;
    public int BatchId;
    public int DataFile;              // 1 = Module data, 2 = Personal data, 3 = Photos
    public string CourseCode = "";
    public string WorkDir = "";       // ~/Download
    public string FileName = "";      // .accdb file name
    public string AccdbPath = "";
    public string DirName = "";       // photo folder name
    public string PhotoDir = "";
    public long Records;
    public long SizeBytes;
    public string Warning = "";
    public bool Fast;                 // true = "Fast Download": re-use the newest existing file/folder, no database hit
    public bool Reused;               // true when an existing file/folder was re-used
    public DateTime CreatedOn = DateTime.MinValue;
    public List<ModuleCertificateDataPart> Parts = new List<ModuleCertificateDataPart>();

    // ---- pack job ----
    public string ParentId = "";
    public string Format = "";        // accdb | zip | 7z
    public int PartNo;
    public string OutputPath = "";
    public string DownloadName = "";
    public string ContentType = "application/octet-stream";
}

public static class ModuleCertificateDataManager
{
    public const long MaxPartBytes = 10485760;    // 10 MB per ZIP / 7-Zip part (same splitting logic as downloadImages_course, which uses 300 MB)

    static readonly ConcurrentDictionary<string, ModuleCertificateDataJob> Jobs = new ConcurrentDictionary<string, ModuleCertificateDataJob>();
    static readonly SemaphoreSlim BuildGate = new SemaphoreSlim(2, 2);   // max 2 DB/Access builds at once
    static readonly SemaphoreSlim PackGate = new SemaphoreSlim(3, 3);    // max 3 compressions at once
    static readonly TimeSpan MemoryRetention = TimeSpan.FromHours(24);   // memory only, files are never auto-deleted

    // -------------------------------------------------------------------- paths / config
    public static string DownloadRoot
    {
        get { return HostingEnvironment.MapPath("~/Download"); }
    }

    /// <summary>
    /// 7-Zip console exe. Order: appSettings "SevenZipPath" -> ~/Tools/7za.exe -> installed 7-Zip.
    /// </summary>
    public static string SevenZipPath
    {
        get
        {
            string[] candidates = new string[] {
                ConfigurationManager.AppSettings["SevenZipPath"],
                "~/Tools/7za.exe",
                @"C:\Program Files\7-Zip\7z.exe",
                @"C:\Program Files (x86)\7-Zip\7z.exe" };
            foreach (string c in candidates)
            {
                if (string.IsNullOrEmpty(c)) continue;
                string p = c.StartsWith("~") ? HostingEnvironment.MapPath(c) : c;
                if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
            }
            return null;
        }
    }

    public static bool SevenZipAvailable { get { return SevenZipPath != null; } }

    // -------------------------------------------------------------------- job registry
    public static ModuleCertificateDataJob Get(string id, int ownerId)
    {
        ModuleCertificateDataJob j;
        if (string.IsNullOrEmpty(id) || !Jobs.TryGetValue(id, out j)) return null;
        if (j.OwnerId != ownerId) return null;
        return j;
    }

    public static void Cancel(ModuleCertificateDataJob job)
    {
        if (job != null && (job.State == ModuleCertificateDataState.Queued || job.State == ModuleCertificateDataState.Running))
            job.CancelRequested = true;
    }

    /// <summary>Forgets finished jobs in memory only. NEVER touches any file on disk.</summary>
    static void PruneJobsFromMemory()
    {
        try
        {
            foreach (KeyValuePair<string, ModuleCertificateDataJob> kv in Jobs.ToArray())
            {
                ModuleCertificateDataJob x;
                if (kv.Value.Finished != DateTime.MinValue && DateTime.Now - kv.Value.Finished > MemoryRetention)
                    Jobs.TryRemove(kv.Key, out x);
            }
        }
        catch { }
    }

    // -------------------------------------------------------------------- START BUILD
    public static ModuleCertificateDataJob StartBuild(int ownerId, int courseId, int batchId, int dataFile, bool fast)
    {
        if (courseId <= 0) throw new ApplicationException("Please select a Course Name.");
        if (batchId <= 0) throw new ApplicationException("Please select a Batch Number.");
        if (dataFile < 1 || dataFile > 3) throw new ApplicationException("Please select a Data File.");

        PruneJobsFromMemory();

        // re-use an identical job that is already running for this user
        foreach (ModuleCertificateDataJob r in Jobs.Values)
        {
            if (r.Kind == "build" && r.OwnerId == ownerId && r.CourseId == courseId && r.BatchId == batchId
                && r.DataFile == dataFile && r.Fast == fast && (r.State == ModuleCertificateDataState.Queued || r.State == ModuleCertificateDataState.Running))
                return r;
        }

        string code;
        using (EConnectContext ctx = new EConnectContext())
        {
            code = ctx.Courses.Where(c => c.ID == courseId).Select(c => c.Code).FirstOrDefault();
            if (string.IsNullOrEmpty(code)) throw new ApplicationException("Invalid course.");
            bool ok = ctx.ModuleCertificateBatchs.Any(b => b.ID == batchId && b.CourseID == courseId);
            if (!ok) throw new ApplicationException("The selected batch does not belong to the selected course.");
        }

        ModuleCertificateDataJob job = new ModuleCertificateDataJob();
        job.Id = Guid.NewGuid().ToString("N");
        job.Kind = "build";
        job.OwnerId = ownerId;
        job.CourseId = courseId;
        job.BatchId = batchId;
        job.DataFile = dataFile;
        job.Fast = fast;
        job.CourseCode = System.Text.RegularExpressions.Regex.Replace(code, @"[^A-Za-z0-9_\-]", "_");
        job.WorkDir = DownloadRoot;      // files go directly in ~/Download (same as the original page)
        job.Message = "Waiting to start...";
        Jobs[job.Id] = job;

        Thread t = new Thread(delegate() { RunBuild(job); });
        t.IsBackground = true;
        t.Start();
        return job;
    }

    static bool AcquireGate(SemaphoreSlim gate, ModuleCertificateDataJob job)
    {
        while (!gate.Wait(500))
        {
            if (job.CancelRequested) return false;
        }
        return true;
    }

    static void RunBuild(ModuleCertificateDataJob job)
    {
        if (!AcquireGate(BuildGate, job))
        {
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled."; job.Finished = DateTime.Now;
            return;
        }
        try
        {
            job.State = ModuleCertificateDataState.Running;
            job.Started = DateTime.Now;
            Directory.CreateDirectory(job.WorkDir);

            if (job.Fast) UseExistingOutput(job);
            else if (job.DataFile == 3) BuildPhotos(job);
            else BuildAccdb(job);

            job.Percent = 100;
            job.Message = "Completed.";
            job.State = ModuleCertificateDataState.Done;
        }
        catch (ModuleCertificateDataCancelledException)
        {
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled.";
            DiscardIncompleteOutput(job);
        }
        catch (Exception ex)
        {
            job.State = ModuleCertificateDataState.Error;
            job.ErrorText = ex.Message;
            job.Message = "Failed.";
            DiscardIncompleteOutput(job);
        }
        finally
        {
            job.Finished = DateTime.Now;
            BuildGate.Release();
        }
    }

    // -------------------------------------------------------------------- helpers
    static DataTable Query(string sql, params SqlParameter[] ps)
    {
        // Same connection string the page already uses for its stored-procedure calls.
        // (If you prefer DbUtility.GetDataTable(sql, new EConnect.Connections.SqlCon(), ...) swap it in here -
        //  but check that SqlCon does not depend on HttpContext because this runs on a background thread.)
        string cs = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
        using (SqlConnection con = new SqlConnection(cs))
        using (SqlCommand cmd = new SqlCommand(sql, con))
        {
            cmd.CommandTimeout = 1800;
            if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }
    }

    static void Report(ModuleCertificateDataJob job, long done, long total, double from, double to, string msg)
    {
        if (total <= 0) total = 1;
        if (done > total) done = total;
        job.Processed = done;
        job.Total = total;
        job.Percent = from + (to - from) * done / (double)total;
        job.Message = msg;
    }

    /// <summary>
    /// Only when a build is cancelled or fails: remove the half-written file/folder THIS job created
    /// (a half-written .accdb would otherwise look like a valid file). Completed files are never deleted.
    /// </summary>
    static void DiscardIncompleteOutput(ModuleCertificateDataJob job)
    {
        if (job.Fast) return;      // Fast jobs only read existing files - never delete anything
        try
        {
            OleDbConnection.ReleaseObjectPool();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            if (!string.IsNullOrEmpty(job.AccdbPath))
            {
                if (File.Exists(job.AccdbPath)) File.Delete(job.AccdbPath);
                string lk = Path.ChangeExtension(job.AccdbPath, ".laccdb");
                if (File.Exists(lk)) File.Delete(lk);
            }
            if (!string.IsNullOrEmpty(job.PhotoDir)) TryDeleteDir(job.PhotoDir);
        }
        catch { }
    }

    static void TryDeleteDir(string path)
    {
        try { if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) Directory.Delete(path, true); }
        catch { }
    }

    /// <summary>
    /// OleDb keeps the .accdb open (pooled) after Close() - that is what leaves the .laccdb lock file behind.
    /// Release the pool and wait until the file can be opened exclusively before it is archived / streamed.
    /// </summary>
    static void WaitForAccessUnlock(string accdbPath)
    {
        OleDbConnection.ReleaseObjectPool();
        GC.Collect();
        GC.WaitForPendingFinalizers();

        for (int i = 0; i < 60; i++)       // up to ~30 s
        {
            try
            {
                using (new FileStream(accdbPath, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                try { string lk = Path.ChangeExtension(accdbPath, ".laccdb"); if (File.Exists(lk)) File.Delete(lk); }
                catch { }
                return;
            }
            catch (IOException) { Thread.Sleep(500); }
        }
        throw new ApplicationException("The Access file is still locked by the database engine. Please try again.");
    }

    // -------------------------------------------------------------------- BUILD .accdb
    static void BuildAccdb(ModuleCertificateDataJob job)
    {
        Int32 CourseId = job.CourseId;
        Int32 BatchID = job.BatchId;
        string courseCode = job.CourseCode;
        string FileTypeShortName = job.DataFile == 1 ? "C_M_D" : "C_P_D";

        SqlParameter courseParam = new SqlParameter("@CourseId", SqlDbType.Int);
        courseParam.Value = CourseId;
        SqlParameter batchParam = new SqlParameter("@Batch", SqlDbType.Int);
        batchParam.Value = BatchID;
        SqlParameter[] parameters = { courseParam, batchParam };

        string baseFileName = FileTypeShortName + "_" + BatchID + "_" + courseCode + "_" + DateTime.Now.ToString("ddMMyyyyHHmm");
        string filename = baseFileName + ".accdb";
        int dupe = 1;
        while (File.Exists(Path.Combine(job.WorkDir, filename)))        // never overwrite an existing file
            filename = baseFileName + "_" + (++dupe) + ".accdb";
        string mdbFilePath = Path.Combine(job.WorkDir, filename);
        job.AccdbPath = mdbFilePath;

        SetProgress(job, 1, "Creating blank Access file...");
        string template = HostingEnvironment.MapPath(job.DataFile == 1
            ? "~/StandardFileFormat/Standard_OABC_module_detail.accdb"
            : "~/StandardFileFormat/Standard_OABC_personal_detail.accdb");
        File.Copy(template, mdbFilePath, true);

        SetProgress(job, 3, "Reading records from the database (this can take a minute)...");
        String sql = "";
        if (job.DataFile == 1)
        {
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

        DataTable dtTbl = Query(sql, parameters);
        int total = dtTbl.Rows.Count;
        if (total == 0) throw new ApplicationException("No records found for the selected course and batch.");
        job.Total = total;
        if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();

        SetProgress(job, 10, "Writing records to the Access file...");

        OleDbConnection connection = new OleDbConnection();
        OleDbCommand command = null;
        try
        {
            string connect = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdbFilePath + ";Persist Security Info=False;";
            connection.ConnectionString = connect;
            connection.Open();
            command = new OleDbCommand("delete from [CERT]", connection);
            command.ExecuteNonQuery();
            String sqlStr = "";

            if (job.DataFile == 1)
            {
                for (int i = 0; i < dtTbl.Rows.Count; i++)
                {
                    if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();
                    string encryptedApaarID = dtTbl.Rows[i]["apaarID"].ToString();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);
                            if (string.IsNullOrEmpty(decryptedApaarID))
                    {
                        decryptedApaarID = "0";
                    }


                    sqlStr = " insert into [CERT] (registration_no, level_code, module_code, module_desc, hours, credits, passing_month, " +
                                     " passing_year, grade, module_remarks, whether_module_certificate,ApaarId";
                            sqlStr += "      ) " +
                                           " values(@registration_no, @level_code, @module_code,@module_desc ,@hours,@credits, @passing_month, " +
                                            "@passing_year, @grade,@module_remarks,@whether_module_certificate,@decryptedApaarID ";
                            sqlStr += ")";

                            command = new OleDbCommand(sqlStr, connection);
                            command.Parameters.Clear();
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
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);
                            command.ExecuteNonQuery();
                    if ((i % 50) == 0 || i == total - 1) Report(job, i + 1, total, 10, 95, "Writing records to the Access file...");
                }
            }
            else
            {
                for (int i = 0; i < dtTbl.Rows.Count; i++)
                {
                    if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();
                    string encryptedApaarID = dtTbl.Rows[i]["apaarID"].ToString();
                            string decryptedApaarID = EncryptDecrypt.DecryptString(encryptedApaarID);

                            if (dtTbl.Rows[i]["affidavit_date"].ToString().Trim().Length == 0)
                            {
                                sqlStr = "NULL,'";
                            }
                            else
                            {
                                sqlStr = "'" + dtTbl.Rows[i]["affidavit_date"] + "','";
                            }
                            sqlStr = " insert into [MS Access;Database=" + mdbFilePath + "].[CERT] (certificate_no, registration_no, Name, f_name, m_name, g_name, " +
                                     " affidavit_srno, affidavit_date, d_o_b, phase_no, phase_generation_date, phase_month, phase_year, level_code, final_grade, " +
                                     " overall_percentage, address1, address2, address3, city, State, pin, remarks,ApaarId";

                            sqlStr += "      ) " +
                                                                           " values(@certificate_no, @registration_no, @Name,@f_name, @m_name,@g_name,@affidavit_srno,@affidavit_date, @d_o_b,@phase_no,@phase_generation_date" +
                                                                           ", @phase_month,@phase_year,@level_code,@final_grade,@overall_percentage,@address1,@address2,@address3,@city,@State,@pin,@remarks,@decryptedApaarID)";


                            command = new OleDbCommand(sqlStr, connection);
                            command.Parameters.Clear();
                            command.Parameters.AddWithValue("@certificate_no", dtTbl.Rows[i]["certificate_no"]);
                            command.Parameters.AddWithValue("@registration_no", dtTbl.Rows[i]["registration_no"]);
                            command.Parameters.AddWithValue("@Name", dtTbl.Rows[i]["Name"]);
                            command.Parameters.AddWithValue("@f_name", dtTbl.Rows[i]["f_name"]);
                            command.Parameters.AddWithValue("@m_name", dtTbl.Rows[i]["m_name"]);
                            command.Parameters.AddWithValue("@g_name", dtTbl.Rows[i]["g_name"]);
                            command.Parameters.AddWithValue("@affidavit_srno", dtTbl.Rows[i]["affidavit_srno"]);
                            command.Parameters.AddWithValue("@affidavit_date", sqlStr == "NULL" ? (object)DBNull.Value : dtTbl.Rows[i]["affidavit_date"]);
                            command.Parameters.AddWithValue("@d_o_b", Convert.ToDateTime(dtTbl.Rows[i]["d_o_b"]));
                            command.Parameters.AddWithValue("@phase_no", dtTbl.Rows[i]["phase_no"]);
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
                            command.Parameters.AddWithValue("@decryptedApaarID", decryptedApaarID);
                            command.ExecuteNonQuery();
                    if ((i % 50) == 0 || i == total - 1) Report(job, i + 1, total, 10, 95, "Writing records to the Access file...");
                }
            }
        }
        finally
        {
            if (command != null) command.Dispose();
            try { if (connection.State == ConnectionState.Open) connection.Close(); } catch { }
            connection.Dispose();
        }

        SetProgress(job, 96, "Finalising the Access file...");
        WaitForAccessUnlock(mdbFilePath);

        FileInfo fi = new FileInfo(mdbFilePath);
        if (!fi.Exists || fi.Length == 0) throw new ApplicationException("The Access file could not be created.");

        job.FileName = filename;
        job.AccdbPath = mdbFilePath;
        job.Records = total;
        job.SizeBytes = fi.Length;
    }

    static void SetProgress(ModuleCertificateDataJob job, double pct, string msg)
    {
        job.Percent = pct;
        job.Message = msg;
    }

    // -------------------------------------------------------------------- BUILD photos (folder of .jpg)
    static void BuildPhotos(ModuleCertificateDataJob job)
    {
        string sqlphotoId = "select distinct uf.Uploaded_File as 'Photo' ,mcr.Registration_No as 'RegistrationNo' from Uploaded_File uf, Regn_I_Card_Candidate_Photos ricp, ModuleCertificateRequest mcr where mcr.Registration_No =ricp.Registration_No and ricp.Photo_uploaded_file_Id =uf.ID and mcr.Batch_ID = @Batch  ";

        string baseDirName = "C_Photo_" + job.BatchId + "_" + job.CourseCode + "_" + DateTime.Now.ToString("ddMMyyyyHHmm");
        string dirName = baseDirName;
        int dupe = 1;
        while (Directory.Exists(Path.Combine(job.WorkDir, dirName)))    // never reuse an existing folder
            dirName = baseDirName + "_" + (++dupe);
        string dir = Path.Combine(job.WorkDir, dirName);
        Directory.CreateDirectory(dir);
        job.DirName = dirName;
        job.PhotoDir = dir;

        // estimate only (used for the progress bar)
        long estimate = 0;
        try
        {
            DataTable dc = Query("select count(*) from ModuleCertificateRequest where Batch_ID = @Batch",
                new SqlParameter("@Batch", job.BatchId));
            estimate = Convert.ToInt64(dc.Rows[0][0]);
        }
        catch { }
        if (estimate <= 0) estimate = 1;

        SetProgress(job, 2, "Reading photos from the database...");
        long written = 0, missing = 0;
        HashSet<string> seen = new HashSet<string>();

        string cs = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
        using (SqlConnection con = new SqlConnection(cs))
        using (SqlCommand cmd = new SqlCommand(sqlphotoId, con))
        {
            cmd.CommandTimeout = 0;
            cmd.Parameters.Add(new SqlParameter("@Batch", job.BatchId));
            con.Open();
            using (SqlDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();

                    string photoName = Convert.ToInt64(rd["RegistrationNo"]).ToString();
                    byte[] data = rd["Photo"] as byte[];
                    if (data == null || data.Length == 0) { missing++; continue; }

                    File.WriteAllBytes(Path.Combine(dir, photoName + ".jpg"), data);
                    seen.Add(photoName);
                    written++;

                    if ((written % 25) == 0)
                    {
                        double frac = Math.Min(1.0, written / (double)estimate);
                        job.Processed = written;
                        job.Total = Math.Max(estimate, written);
                        job.Percent = 5 + 85 * frac;
                        job.Message = "Saving candidate photos...";
                    }
                }
            }
        }

        SetProgress(job, 92, "Organising photos into download parts...");
        PlanParts(job, dir);
        if (missing > 0)
            job.Warning = missing + " photo record(s) had no image data and were skipped.";
    }

    /// <summary>
    /// Splits the .jpg files of a photo folder into parts of at most MaxPartBytes (10 MB) using the real file sizes.
    /// Used by Normal Download (after writing the photos) and by Fast Download (existing folder).
    /// </summary>
    static void PlanParts(ModuleCertificateDataJob job, string dir)
    {
        FileInfo[] files = new DirectoryInfo(dir).GetFiles("*.jpg");
        if (files.Length == 0) throw new ApplicationException("No photos found in the folder " + Path.GetFileName(dir) + ".");
        Array.Sort(files, delegate(FileInfo a, FileInfo b) { return string.CompareOrdinal(a.Name, b.Name); });

        List<ModuleCertificateDataPart> parts = new List<ModuleCertificateDataPart>();
        ModuleCertificateDataPart cur = null;
        long totalBytes = 0;
        for (int i = 0; i < files.Length; i++)
        {
            if (cur == null || (cur.Count > 0 && cur.SizeBytes + files[i].Length > MaxPartBytes))
            {
                cur = new ModuleCertificateDataPart();
                cur.N = parts.Count + 1;
                cur.From = i + 1;
                parts.Add(cur);
            }
            cur.Files.Add(files[i].Name);
            cur.Count++;
            cur.To = i + 1;
            cur.SizeBytes += files[i].Length;
            totalBytes += files[i].Length;
        }

        job.DirName = Path.GetFileName(dir);
        job.PhotoDir = dir;
        job.Parts = parts;
        job.Records = files.Length;
        job.SizeBytes = totalBytes;
        job.Processed = files.Length;
        job.Total = files.Length;
    }

    // -------------------------------------------------------------------- FAST DOWNLOAD (re-use newest existing output)
    static bool IsBeingBuilt(string path)
    {
        foreach (ModuleCertificateDataJob r in Jobs.Values)
        {
            if (r.Kind != "build" || r.Fast) continue;
            if (r.State != ModuleCertificateDataState.Queued && r.State != ModuleCertificateDataState.Running) continue;
            if (string.Equals(r.AccdbPath, path, StringComparison.OrdinalIgnoreCase)
                || string.Equals(r.PhotoDir, path, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    static bool IsFileFree(string path)
    {
        try
        {
            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)) { }
            try { string lk = Path.ChangeExtension(path, ".laccdb"); if (File.Exists(lk)) File.Delete(lk); } catch { }
            return true;
        }
        catch (IOException) { return false; }
    }

    static void UseExistingOutput(ModuleCertificateDataJob job)
    {
        SetProgress(job, 20, "Looking for the most recently created file in the Download folder...");
        string root = job.WorkDir;

        if (job.DataFile == 3)
        {
            string prefix = "C_Photo_" + job.BatchId + "_" + job.CourseCode + "_";
            DirectoryInfo best = null;
            foreach (DirectoryInfo d in new DirectoryInfo(root).GetDirectories(prefix + "*"))
            {
                if (IsBeingBuilt(d.FullName)) continue;
                if (best == null || d.CreationTime > best.CreationTime) best = d;
            }
            if (best == null)
                throw new ApplicationException("No previously created photo folder was found for this course and batch. Please run Normal Download first.");

            SetProgress(job, 60, "Counting photos in " + best.Name + "...");
            PlanParts(job, best.FullName);
            job.CreatedOn = best.CreationTime;
        }
        else
        {
            string prefix = (job.DataFile == 1 ? "C_M_D" : "C_P_D") + "_" + job.BatchId + "_" + job.CourseCode + "_";
            FileInfo best = null;
            foreach (FileInfo f in new DirectoryInfo(root).GetFiles(prefix + "*.accdb"))
            {
                if (!f.Name.EndsWith(".accdb", StringComparison.OrdinalIgnoreCase)) continue;
                if (f.Length == 0 || IsBeingBuilt(f.FullName) || !IsFileFree(f.FullName)) continue;
                if (best == null || f.LastWriteTime > best.LastWriteTime) best = f;
            }
            if (best == null)
                throw new ApplicationException("No previously created Access file was found for this course, batch and data file. Please run Normal Download first.");

            job.FileName = best.Name;
            job.AccdbPath = best.FullName;
            job.SizeBytes = best.Length;
            job.Records = 0;                       // unknown without a database query
            job.CreatedOn = best.LastWriteTime;
        }
        job.Reused = true;
    }

    // -------------------------------------------------------------------- START PACK (accdb / zip / 7z)
    public static ModuleCertificateDataJob StartPack(int ownerId, string parentId, string format, int partNo)
    {
        ModuleCertificateDataJob parent = Get(parentId, ownerId);
        if (parent == null || parent.Kind != "build") throw new ApplicationException("This download session has expired. Please click 'Download Data' again.");
        if (parent.State != ModuleCertificateDataState.Done) throw new ApplicationException("The file is not ready yet.");

        format = (format ?? "").ToLowerInvariant();
        if (format != "accdb" && format != "zip" && format != "7z") throw new ApplicationException("Unknown format.");
        bool photos = parent.DataFile == 3;
        if (photos && format == "accdb") throw new ApplicationException("Photos can only be downloaded as ZIP or 7-Zip.");
        if (photos && (partNo < 1 || partNo > parent.Parts.Count)) throw new ApplicationException("Invalid part number.");
        if (!photos) partNo = 0;
        if (format == "7z" && !SevenZipAvailable) throw new ApplicationException("7-Zip is not available on the server.");

        // names
        string baseName;
        if (photos) baseName = parent.DirName + (parent.Parts.Count > 1 ? "_Download_" + partNo + "_out_of_" + parent.Parts.Count : "");
        else baseName = Path.GetFileNameWithoutExtension(parent.FileName);

        string packDir = parent.WorkDir;
        string ext = format == "zip" ? ".zip" : (format == "7z" ? ".7z" : ".accdb");
        string outPath = format == "accdb" ? parent.AccdbPath : Path.Combine(packDir, baseName + ext);

        // re-use an identical pack (running, or finished and still on disk)
        foreach (ModuleCertificateDataJob r in Jobs.Values)
        {
            if (r.Kind == "pack" && r.ParentId == parent.Id && r.Format == format && r.PartNo == partNo && r.OwnerId == ownerId
                && (r.State == ModuleCertificateDataState.Queued || r.State == ModuleCertificateDataState.Running
                    || (r.State == ModuleCertificateDataState.Done && File.Exists(r.OutputPath))))
                return r;
        }

        ModuleCertificateDataJob job = new ModuleCertificateDataJob();
        job.Id = Guid.NewGuid().ToString("N");
        job.Kind = "pack";
        job.OwnerId = ownerId;
        job.ParentId = parent.Id;
        job.Format = format;
        job.PartNo = partNo;
        job.OutputPath = outPath;
        job.DownloadName = Path.GetFileName(outPath);
        job.ContentType = format == "zip" ? "application/zip" : (format == "7z" ? "application/x-7z-compressed" : "application/octet-stream");
        Jobs[job.Id] = job;

        if (format == "accdb" || File.Exists(outPath))
        {
            job.Percent = 100; job.Message = "Ready."; job.State = ModuleCertificateDataState.Done;
            job.Started = DateTime.Now; job.Finished = DateTime.Now;
            return job;
        }

        job.Message = "Waiting to start...";
        Thread t = new Thread(delegate() { RunPack(job, parent, packDir, baseName); });
        t.IsBackground = true;
        t.Start();
        return job;
    }

    static void RunPack(ModuleCertificateDataJob job, ModuleCertificateDataJob parent, string packDir, string baseName)
    {
        if (!AcquireGate(PackGate, job))
        {
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled."; job.Finished = DateTime.Now;
            return;
        }
        string partial = Path.Combine(packDir, baseName + ".partial" + (job.Format == "7z" ? ".7z" : ".zip"));
        try
        {
            job.State = ModuleCertificateDataState.Running;
            job.Started = DateTime.Now;
            Directory.CreateDirectory(packDir);
            if (File.Exists(partial)) File.Delete(partial);

            if (job.Format == "zip") PackZip(job, parent, partial);
            else PackSevenZip(job, parent, packDir, baseName, partial);

            if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();
            FileInfo fi = new FileInfo(partial);
            if (!fi.Exists || fi.Length == 0) throw new ApplicationException("The archive could not be created.");
            if (File.Exists(job.OutputPath)) throw new ApplicationException("A file named " + Path.GetFileName(job.OutputPath) + " already exists in the Download folder.");
            File.Move(partial, job.OutputPath);

            job.Percent = 100;
            job.Message = "Ready.";
            job.State = ModuleCertificateDataState.Done;
        }
        catch (ModuleCertificateDataCancelledException)
        {
            job.State = ModuleCertificateDataState.Cancelled; job.Message = "Cancelled.";
            try { if (File.Exists(partial)) File.Delete(partial); } catch { }
        }
        catch (Exception ex)
        {
            job.State = ModuleCertificateDataState.Error; job.ErrorText = ex.Message; job.Message = "Failed.";
            try { if (File.Exists(partial)) File.Delete(partial); } catch { }
        }
        finally
        {
            job.Finished = DateTime.Now;
            PackGate.Release();
        }
    }

    static void PackZip(ModuleCertificateDataJob job, ModuleCertificateDataJob parent, string outFile)
    {
        job.Message = "Compressing to ZIP...";
        bool photos = parent.DataFile == 3;
        int entriesTotal = 1;

        using (ZipFile zip = new ZipFile())
        {
            zip.UseZip64WhenSaving = Zip64Option.AsNecessary;
            zip.CompressionMethod = CompressionMethod.Deflate;

            if (photos)
            {
                zip.CompressionLevel = Ionic.Zlib.CompressionLevel.BestSpeed;   // JPEGs barely compress
                ModuleCertificateDataPart part = parent.Parts[job.PartNo - 1];
                foreach (string f in part.Files)
                    zip.AddFile(Path.Combine(parent.PhotoDir, f), parent.DirName);   // keeps a folder inside the zip
                entriesTotal = part.Files.Count;
            }
            else
            {
                zip.CompressionLevel = Ionic.Zlib.CompressionLevel.Default;
                zip.AddFile(parent.AccdbPath, "");
            }

            job.Total = entriesTotal;
            zip.SaveProgress += delegate(object sender, SaveProgressEventArgs e)
            {
                if (job.CancelRequested) { e.Cancel = true; return; }
                if (e.EventType == ZipProgressEventType.Saving_AfterWriteEntry && e.EntriesTotal > 0)
                {
                    job.Processed = e.EntriesSaved;
                    job.Percent = 100.0 * e.EntriesSaved / e.EntriesTotal;
                }
                else if (e.EventType == ZipProgressEventType.Saving_EntryBytesRead && e.TotalBytesToTransfer > 0 && e.EntriesTotal <= 1)
                {
                    job.Percent = 100.0 * e.BytesTransferred / e.TotalBytesToTransfer;
                }
            };
            zip.Save(outFile);
        }
    }

    static void PackSevenZip(ModuleCertificateDataJob job, ModuleCertificateDataJob parent, string packDir, string baseName, string outFile)
    {
        string exe = SevenZipPath;
        if (exe == null) throw new ApplicationException("7-Zip is not available on the server.");
        job.Message = "Compressing to 7-Zip...";

        bool photos = parent.DataFile == 3;
        string listFile = null;
        string args;

        if (photos)
        {
            ModuleCertificateDataPart part = parent.Parts[job.PartNo - 1];
            listFile = Path.Combine(packDir, baseName + ".lst");
            StringBuilder sb = new StringBuilder();
            foreach (string f in part.Files) sb.AppendLine(parent.DirName + "\\" + f);
            File.WriteAllText(listFile, sb.ToString(), new UTF8Encoding(true));
            args = "a -t7z -mx=1 -y {BSP}\"" + outFile + "\" \"@" + listFile + "\"";
            job.Total = part.Files.Count;
        }
        else
        {
            args = "a -t7z -mx=5 -y {BSP}\"" + outFile + "\" \"" + Path.GetFileName(parent.AccdbPath) + "\"";
        }

        try
        {
            string output;
            int code = RunSevenZip(job, exe, args.Replace("{BSP}", "-bsp1 "), parent.WorkDir, out output);
            if (code == 7)    // old 7za without -bsp1: retry without progress output
            {
                if (File.Exists(outFile)) File.Delete(outFile);
                job.Percent = 0;
                code = RunSevenZip(job, exe, args.Replace("{BSP}", ""), parent.WorkDir, out output);
            }
            if (job.CancelRequested) throw new ModuleCertificateDataCancelledException();
            if (code != 0)
            {
                string tail = output.Length > 600 ? output.Substring(output.Length - 600) : output;
                throw new ApplicationException("7-Zip failed (exit code " + code + "). " + tail.Trim());
            }
        }
        finally
        {
            try { if (listFile != null && File.Exists(listFile)) File.Delete(listFile); } catch { }
        }
    }

    static int RunSevenZip(ModuleCertificateDataJob job, string exe, string args, string workDir, out string outputText)
    {
        ProcessStartInfo psi = new ProcessStartInfo(exe, args);
        psi.WorkingDirectory = workDir;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;

        StringBuilder log = new StringBuilder();
        using (Process p = new Process())
        {
            p.StartInfo = psi;
            p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
            {
                if (e.Data != null) lock (log) { log.AppendLine(e.Data); }
            };
            p.Start();
            p.BeginErrorReadLine();

            string digits = "";
            int ch;
            while ((ch = p.StandardOutput.Read()) != -1)
            {
                if (job.CancelRequested) { try { p.Kill(); } catch { } break; }
                char c = (char)ch;
                if (c >= '0' && c <= '9')
                {
                    if (digits.Length < 4) digits += c;
                }
                else
                {
                    if (c == '%' && digits.Length > 0 && digits.Length <= 3)
                    {
                        int pct;
                        if (int.TryParse(digits, out pct)) job.Percent = Math.Min(99, pct);
                    }
                    digits = "";
                }
                if (log.Length < 8000) lock (log) { log.Append(c); }
            }
            p.WaitForExit();
            lock (log) { outputText = log.ToString(); }
            return p.ExitCode;
        }
    }

    // -------------------------------------------------------------------- status snapshot (for the handler)
    public static Dictionary<string, object> Snapshot(ModuleCertificateDataJob job)
    {
        Dictionary<string, object> d = new Dictionary<string, object>();
        d["state"] = job.State.ToString().ToLowerInvariant();
        d["percent"] = Math.Round(Math.Max(0, Math.Min(100, job.Percent)), 1);
        d["message"] = job.Message;
        d["processed"] = job.Processed;
        d["total"] = job.Total;
        d["error"] = job.ErrorText;
        DateTime start = job.Started == DateTime.MinValue ? DateTime.Now : job.Started;
        DateTime end = job.Finished == DateTime.MinValue ? DateTime.Now : job.Finished;
        d["elapsed"] = (int)(end - start).TotalSeconds;

        if (job.State == ModuleCertificateDataState.Done && job.Kind == "build")
        {
            Dictionary<string, object> r = new Dictionary<string, object>();
            r["kind"] = job.DataFile == 3 ? "photos" : "accdb";
            r["title"] = job.DataFile == 1 ? "Candidate Module Data" : (job.DataFile == 2 ? "Candidate Personal Data" : "Candidate Photo");
            r["name"] = job.DataFile == 3 ? job.DirName : job.FileName;
            r["records"] = job.Records;
            r["sizeBytes"] = job.SizeBytes;
            r["warning"] = job.Warning;
            r["reused"] = job.Reused;
            r["createdOn"] = job.CreatedOn == DateTime.MinValue ? "" : job.CreatedOn.ToString("dd-MMM-yyyy HH:mm");
            r["maxPartBytes"] = MaxPartBytes;
            List<object> parts = new List<object>();
            foreach (ModuleCertificateDataPart p in job.Parts)
            {
                Dictionary<string, object> pd = new Dictionary<string, object>();
                pd["n"] = p.N; pd["from"] = p.From; pd["to"] = p.To; pd["count"] = p.Count; pd["sizeBytes"] = p.SizeBytes;
                parts.Add(pd);
            }
            r["parts"] = parts;
            d["result"] = r;
        }
        if (job.State == ModuleCertificateDataState.Done && job.Kind == "pack")
        {
            d["fileName"] = job.DownloadName;
            d["url"] = "ModuleCertificateData.ashx?action=file&id=" + job.Id;
        }
        return d;
    }
}
