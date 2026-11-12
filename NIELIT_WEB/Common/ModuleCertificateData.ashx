<%@ WebHandler Language="C#" Class="ModuleCertificateDataHandler" %>

using System;
using System.Collections.Generic;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using EConnect;
using EConnect.DAL;
using EConnect.NIELIT;
using EConnect.URM;
using EConnect.Utils.Data;

/// <summary>
/// JSON/streaming endpoint used by ModuleCertificateData.aspx
///   POST action=start   courseId, batchId, dataFile, mode (normal|fast)   -> { jobId }
///   POST action=pack    id (build job), format (accdb|zip|7z), part
///   POST action=cancel  id
///   GET  action=status  id
///   GET  action=file    id (pack job)                  -> streams the file
/// Read-only session so polling / long downloads never block the user's other requests.
/// </summary>
public class ModuleCertificateDataHandler : IHttpHandler, IReadOnlySessionState
{
    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext ctx)
    {
        try
        {
            // The page sets Session["ModuleCertificateData_AllowedRole"] only after its own View-right check passed.
            if (ctx.Session == null || ctx.Session["UserID"] == null || ctx.Session["RoleID"] == null)
            { Json(ctx, 401, Err("Your session has expired. Please log in again.")); return; }

            if (Convert.ToString(ctx.Session["ModuleCertificateData_AllowedRole"]) != Convert.ToString(ctx.Session["RoleID"]))
            { Json(ctx, 403, Err("You do not have rights to use this page.")); return; }

            int userId = Convert.ToInt32(ctx.Session["UserID"]);
            string action = (ctx.Request["action"] ?? "").ToLowerInvariant();
            bool isPost = string.Equals(ctx.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase);

            // light CSRF guard for state-changing calls (plain forms/links cannot set this header)
            if (isPost && ctx.Request.Headers["X-Requested-With"] != "XMLHttpRequest")
            { Json(ctx, 400, Err("Bad request.")); return; }

            switch (action)
            {
                case "start":
                    {
                        if (!isPost) { Json(ctx, 405, Err("POST required.")); return; }
                        int courseId = ToInt(ctx.Request.Form["courseId"]);
                        int batchId = ToInt(ctx.Request.Form["batchId"]);
                        int dataFile = ToInt(ctx.Request.Form["dataFile"]);
                        bool fast = (ctx.Request.Form["mode"] ?? "") == "fast";
                        ModuleCertificateDataJob job = ModuleCertificateDataManager.StartBuild(userId, courseId, batchId, dataFile, fast);
                        Dictionary<string, object> r = new Dictionary<string, object>();
                        r["jobId"] = job.Id;
                        Json(ctx, 200, r);
                        return;
                    }
                case "pack":
                    {
                        if (!isPost) { Json(ctx, 405, Err("POST required.")); return; }
                        ModuleCertificateDataJob job = ModuleCertificateDataManager.StartPack(userId, ctx.Request.Form["id"], ctx.Request.Form["format"], ToInt(ctx.Request.Form["part"]));
                        Dictionary<string, object> r = new Dictionary<string, object>();
                        r["jobId"] = job.Id;
                        Json(ctx, 200, r);
                        return;
                    }
                case "cancel":
                    {
                        if (!isPost) { Json(ctx, 405, Err("POST required.")); return; }
                        ModuleCertificateDataManager.Cancel(ModuleCertificateDataManager.Get(ctx.Request.Form["id"], userId));
                        Json(ctx, 200, new Dictionary<string, object>());
                        return;
                    }
                case "status":
                    {
                        ModuleCertificateDataJob job = ModuleCertificateDataManager.Get(ctx.Request["id"], userId);
                        if (job == null) { Json(ctx, 404, Err("This download session has expired. Please start again.")); return; }
                        Json(ctx, 200, ModuleCertificateDataManager.Snapshot(job));
                        return;
                    }
                case "file":
                    StreamFile(ctx, userId);
                    return;
                default:
                    Json(ctx, 400, Err("Unknown action."));
                    return;
            }
        }
        catch (ApplicationException ex)
        {
            Json(ctx, 400, Err(ex.Message));
        }
        catch (Exception ex)
        {
            Json(ctx, 500, Err("Unexpected error: " + ex.Message));
        }
    }

    // ------------------------------------------------------------------------------------------
    // Streams a finished file.  Response is cleared, buffering is off, Content-Length is sent and the
    // request ends right after the last byte - nothing (e.g. page HTML) can be appended to the file.
    // ------------------------------------------------------------------------------------------
    private void StreamFile(HttpContext ctx, int userId)
    {
        ModuleCertificateDataJob job = ModuleCertificateDataManager.Get(ctx.Request["id"], userId);
        if (job == null || job.Kind != "pack" || job.State != ModuleCertificateDataState.Done || !File.Exists(job.OutputPath))
        {
            ctx.Response.StatusCode = 404;
            ctx.Response.ContentType = "text/plain";
            ctx.Response.Write("File not found or the download session has expired. Please start again.");
            return;
        }

        ctx.Server.ScriptTimeout = 7200;   // big files / slow links: do not hit executionTimeout (default 110 s)

        FileInfo fi = new FileInfo(job.OutputPath);
        string safeName = job.DownloadName.Replace("\"", "_");

        HttpResponse resp = ctx.Response;
        resp.Clear();
        resp.ClearHeaders();
        resp.ClearContent();
        resp.BufferOutput = false;
        resp.Cache.SetCacheability(HttpCacheability.NoCache);
        resp.ContentType = job.ContentType;
        resp.AppendHeader("Content-Disposition", "attachment; filename=\"" + safeName + "\"");
        resp.AppendHeader("Content-Length", fi.Length.ToString());

        byte[] buffer = new byte[65536];
        using (FileStream fs = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            int read;
            while ((read = fs.Read(buffer, 0, buffer.Length)) > 0 && resp.IsClientConnected)
            {
                resp.OutputStream.Write(buffer, 0, read);
                resp.Flush();
            }
        }
        ctx.ApplicationInstance.CompleteRequest();
    }

    // ------------------------------------------------------------------------------------------
    private static int ToInt(string s)
    {
        int v;
        return int.TryParse(s, out v) ? v : 0;
    }

    private static Dictionary<string, object> Err(string message)
    {
        Dictionary<string, object> d = new Dictionary<string, object>();
        d["error"] = message;
        return d;
    }

    private static void Json(HttpContext ctx, int status, object payload)
    {
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = int.MaxValue;
        ctx.Response.Clear();
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";
        ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        ctx.Response.Write(js.Serialize(payload));
    }
}
