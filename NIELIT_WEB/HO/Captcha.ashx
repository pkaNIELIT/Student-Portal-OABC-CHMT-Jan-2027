<%@ WebHandler Language="C#" Class="Captcha" %>

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Web;
using System.Web.SessionState;

public class Captcha : IHttpHandler, IRequiresSessionState
{
    private static readonly Random random = new Random();
    private static readonly object randomLock = new object();
    // System.Random is not thread safe: two simultaneous requests could get 0 everywhere. Always go through this.
    private static int R(int min, int max) { lock (randomLock) { return random.Next(min, max); } }
    public void ProcessRequest(HttpContext context)
    {
        
        context.Response.ContentType = "image/png";
        context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        context.Response.Cache.SetNoStore();
        context.Response.Cache.SetExpires(DateTime.Now.AddMinutes(-1));
        
        // Generate CAPTCHA
        string type = context.Request.QueryString["type"]; // "1" or "2"
        string captchaText = GenerateRandomText(6);
        

        // decide keys based on type
        string keyText = (type == "2") ? "CAPTCHA2" : "CAPTCHA1";
        string keySalt = (type == "2") ? "CAPTCHA2_SALT" : "CAPTCHA1_SALT";
        string keyHash = (type == "2") ? "CAPTCHA2_HASH" : "CAPTCHA1_HASH";
        
       
        if (type == "2")
        {
            context.Session["CAPTCHA2_TIME"] = DateTime.Now;
        }
        else
        {
            context.Session["CAPTCHA1_TIME"] = DateTime.Now;
        }
        // generate salt
        string salt = Guid.NewGuid().ToString();
        context.Session[keySalt] = salt;
        // hash
        using (var sha = System.Security.Cryptography.SHA512.Create())
        {
            var hash = Convert.ToBase64String(
                sha.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(salt + captchaText)
                )
            );

            context.Session[keyHash] = hash;
            context.Session[keyText] = captchaText;
        }
        
        // Create image
        using (Bitmap bitmap = new Bitmap(150, 40))
        {
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                // Fill background
                graphics.Clear(Color.White);
                
                // Add some noise lines
                
                Pen noisePen = new Pen(Color.LightGray, 1);
                for (int i = 0; i < 10; i++)
                {
                    graphics.DrawLine(noisePen, 
                        R(0, 150), R(0, 40),
                        R(0, 150), R(0, 40));
                }
                
                // Draw CAPTCHA text
                Font font = new Font("Arial", 16, FontStyle.Bold);
                Brush brush = new SolidBrush(Color.Black);
                
                for (int i = 0; i < captchaText.Length; i++)
                {
                    float x = 10 + (i * 20) + R(-3, 3);
                    float y = 8 + R(-3, 3);
                    
                    // Rotate each character slightly
                    graphics.TranslateTransform(x, y);
                    graphics.RotateTransform(R(-15, 15));
                    graphics.DrawString(captchaText[i].ToString(), font, brush, 0, 0);
                    graphics.ResetTransform();
                }
                
                // Add some noise dots
                for (int i = 0; i < 50; i++)
                {
                    bitmap.SetPixel(R(0, 150), R(0, 40), 
                        Color.FromArgb(R(0, 255), R(0, 255), R(0, 255)));
                }
                
                // Save to response stream
                using (MemoryStream ms = new MemoryStream())
                {
                    bitmap.Save(ms, ImageFormat.Png);
                    context.Response.BinaryWrite(ms.ToArray());
                       context.Response.Flush(); 

                }
                
                font.Dispose();
                brush.Dispose();
                noisePen.Dispose();
            }
        }
    }
    
    private string GenerateRandomText(int length)
    {
        string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789"; // upper + lower case (case sensitive); I l 1 O o 0 removed
       
        char[] result = new char[length];
        byte[] b = new byte[length * 4];
        using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
            rng.GetBytes(b);
        for (int i = 0; i < length; i++)
            result[i] = chars[(int)(BitConverter.ToUInt32(b, i * 4) % (uint)chars.Length)];
        return new string(result);
    }
    
    public bool IsReusable 
    { 
        get { return false; } 
    }
}