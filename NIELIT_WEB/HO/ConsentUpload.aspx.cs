using System;
using System.Web;

public partial class ConsentUpload : System.Web.UI.Page
{
    protected void Page_Init(object sender, EventArgs e)
    {
        Response.AddHeader("X-Frame-Options", "SAMEORIGIN");
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Response.Cache.SetNoStore();
        if (Session["VerifiedVenueId"] != null) ViewStateUserKey = Session.SessionID;   // a posted-back page is accepted only from the session that received it
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            int venueId = 0;
            string token = Request.QueryString["v"];
            if (!string.IsNullOrEmpty(token) && token.Length <= 300)
            {
                try { int.TryParse(EncryptDecrypt.DecryptString(token), out venueId); }   // only the encrypted token is accepted
                catch { venueId = 0; }
            }

            // Only the person who verified the OTP for this venue may open this page.
            object verified = Session["VerifiedVenueId"];
            string frozenMsg;
            if (venueId <= 0 || verified == null || verified.ToString() != venueId.ToString() ||
                ConsentFreezeGuard.IsBlocked(venueId, out frozenMsg))     // frozen: back to the consent page, which shows the message
            {
                string back = "~/HO/ExamCentreConsent.aspx" +
                    (string.IsNullOrEmpty(token) ? "" : "?v=" + HttpUtility.UrlEncode(token));
                Response.Redirect(back, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ViewState["VenueId"] = venueId;     // signed view state: the browser cannot swap the venue between postbacks

            hlEdit.NavigateUrl = ResolveUrl("~/HO/ExamSuperintendentAcceptance.aspx") + "?v=" +
                HttpUtility.UrlEncode(EncryptDecrypt.EncryptString(venueId.ToString()));

            int acceptanceId;
            if (int.TryParse(Request.QueryString["id"], out acceptanceId) && acceptanceId > 0)
            {
                lblRef.Text = acceptanceId.ToString();
                string pdfUrl = ResolveUrl("~/HO/ExamSuperintendentAcceptance_Pdf.aspx?id=" +
                    HttpUtility.UrlEncode(EncryptDecrypt.EncryptString(acceptanceId.ToString())) + "&mode=download");
                hlPdf.NavigateUrl = pdfUrl;

                // arriving straight after "Submit and Generate PDF": start the download in a hidden frame
                if (Request.QueryString["dl"] == "1")
                {
                    litAutoDownload.Text = "<iframe src=\"" +
                        HttpUtility.HtmlAttributeEncode(pdfUrl) +
                        "\" style=\"display:none;width:0;height:0;border:0;\"></iframe>";

                    pnlAlert.Visible = true;

                    if (Request.QueryString["same"] == "1")
                        lblInfo.Text = "No changes were made, so your last saved details were used to generate the PDF again.";
                    else
                    {
                        ucConsentUpload.VenueId = venueId;
                        lblAlertOld.Visible = ucConsentUpload.IsSignedOutdated();
                    }

                    ClientScript.RegisterStartupScript(
                        GetType(),
                        "removeDownloadFlag",
                        "history.replaceState(null, '', window.location.pathname + window.location.search.replace(/[&?](dl|same)=1/g, ''));",
                        true);
                }
            }
            else
            {
                hlPdf.Visible = false;
            }
        }

        object vo = ViewState["VenueId"];
        if (vo is int)
            ucConsentUpload.VenueId = (int)vo;
    }
}
