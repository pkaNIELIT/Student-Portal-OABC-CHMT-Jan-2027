using System;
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

            // NEW: link back to the form (it opens prefilled with the last submitted data)
            hlEdit.NavigateUrl = ResolveUrl("~/HO/ExamSuperintendentAcceptance.aspx") + "?v=" + HttpUtility.UrlEncode(token);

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

                    // NEW: nothing was edited -> no new row was saved, the PDF was made from the last saved data
                    if (Request.QueryString["same"] == "1")
                        lblInfo.Text = "No changes were made, so your last saved details were used to generate the PDF again.";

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

        int vid;
        if (int.TryParse(hdnVenueId.Value, out vid))
            ucConsentUpload.VenueId = vid;
    }
}
