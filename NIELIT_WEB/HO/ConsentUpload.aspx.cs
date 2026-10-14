using System;
using System.Runtime.Remoting;
using System.Web;

public partial class ConsentUpload : System.Web.UI.Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            int venueId = 0;
            string token = Request.QueryString["v"];
            if (!string.IsNullOrEmpty(token) && !int.TryParse(token, out venueId))
            {
                string plain = EncryptDecrypt.DecryptString(token);
                int.TryParse(plain, out venueId);
            }

            // Only the person who verified the OTP for this venue may open this page.
            object verified = Session["VerifiedVenueId"];
            if (venueId <= 0 || verified == null || verified.ToString() != venueId.ToString())
            {
                string back = "~/HO/ExamCentreConsent.aspx" +
                    (string.IsNullOrEmpty(token) ? "" : "?v=" + HttpUtility.UrlEncode(token));
                Response.Redirect(back, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            hdnVenueId.Value = venueId.ToString();

            int acceptanceId;
            if (int.TryParse(Request.QueryString["id"], out acceptanceId) && acceptanceId > 0)
            {
                lblRef.Text = acceptanceId.ToString();
                string pdfUrl = ResolveUrl("~/HO/ExamSuperintendentAcceptance_Pdf.aspx?id=" + acceptanceId + "&mode=download");
                hlPdf.NavigateUrl = pdfUrl;

                // arriving straight after "Submit and Generate PDF": start the download in a hidden frame
                if (Request.QueryString["dl"] == "1")
                {
                    litAutoDownload.Text = "<iframe src=\"" +
                        HttpUtility.HtmlAttributeEncode(pdfUrl) +
                        "\" style=\"display:none;width:0;height:0;border:0;\"></iframe>";

                    ClientScript.RegisterStartupScript(
                        GetType(),
                        "removeDownloadFlag",
                        "history.replaceState(null, '', window.location.pathname + window.location.search.replace(/[&?]dl=1/, ''));",
                        true);
                }
            }
            else
            {
                hlPdf.Visible = false;
            }
        }

        int vid;
        if (int.TryParse(hdnVenueId.Value, out vid))
            ucConsentUpload.VenueId = vid;
    }
}
