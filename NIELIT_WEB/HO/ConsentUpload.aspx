<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ConsentUpload.aspx.cs" Inherits="ConsentUpload" %>
<%@ Register Src="~/HO/ConsentUploadPanel.ascx" TagPrefix="uc" TagName="ConsentUploadPanel" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <style type="text/css">
        .cua-back { position: fixed; left: 0; top: 0; right: 0; bottom: 0; background: rgba(0,0,0,0.45); z-index: 9999; display: flex; align-items: center; justify-content: center; padding: 16px; }
        .cua-box { background: #fff; border-radius: 8px; max-width: 480px; width: 100%; padding: 20px 22px; border-top: 5px solid #003366; }
        .cua-title { font-size: 17px; font-weight: bold; color: #1e7e34; margin-bottom: 4px; }
        .cua-sub { font-size: 13px; color: #55606b; margin-bottom: 8px; }
        .cua-steps { margin: 8px 0 10px 18px; padding: 0; font-size: 14px; line-height: 1.7; }
        .cua-warn { display: block; color: #8a4b00; background: #fff4e0; border: 1px solid #f0c987; border-radius: 4px; padding: 6px 10px; margin: 6px 0 10px; font-size: 13px; font-weight: 600; }
        .cua-btns { text-align: right; }
        .cua-btn { background: #003366; color: #fff; border: 0; padding: 8px 18px; margin-left: 8px; border-radius: 4px; cursor: pointer; }
        .cua-grey { background: #777; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Upload Signed Consent Form
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <h3 style="color:#1e7e34;">Form submitted successfully</h3>
    <p>
        Reference ID: <strong><asp:Label ID="lblRef" runat="server" /></strong>
    </p>
    <asp:Literal ID="litAutoDownload" runat="server" EnableViewState="false" />

    <asp:Panel ID="pnlAlert" runat="server" Visible="false" EnableViewState="false">
        <div id="cupAlert" class="cua-back">
            <div class="cua-box" role="alertdialog" aria-labelledby="cuaTitle">
                <div class="cua-title" id="cuaTitle">Form saved. PDF downloaded</div>
                <div class="cua-sub">Your consent is complete only after you upload the signed copy.</div>
                <ol class="cua-steps">
                    <li>Print the downloaded PDF.</li>
                    <li>Sign and stamp it. Write the name, place and date.</li>
                    <li>Scan it and upload the signed PDF on this page.</li>
                </ol>
                <asp:Label ID="lblAlertOld" runat="server" CssClass="cua-warn" Visible="false"
                    Text="The form was changed, so your earlier signed PDF is no longer valid. Upload a new signed PDF." />
                <div class="cua-btns">
                    <button type="button" class="cua-btn cua-grey" onclick="cupCloseAlert(false)">Later</button>
                    <button type="button" class="cua-btn" onclick="cupCloseAlert(true)">Upload signed PDF</button>
                </div>
            </div>
        </div>
        <script type="text/javascript">
            function cupCloseAlert(go) {
                var a = document.getElementById('cupAlert');
                if (a) a.style.display = 'none';
                if (go) {
                    var b = document.querySelector('.cup-box-sign');
                    if (b && b.scrollIntoView) b.scrollIntoView();
                }
            }
        </script>
    </asp:Panel>

    <p>
        1. Print the downloaded PDF, sign / stamp it, write the name, place and date, and scan it.<br />
        2. Upload the signed PDF below. If you cannot do it now, open your link again later, verify the OTP and upload it from the top of the form. The system PDF can be downloaded again from there too.
    </p>
    <asp:Label ID="lblInfo" runat="server" Font-Bold="true" ForeColor="#1e7e34" EnableViewState="false" />
    <p>
        <asp:HyperLink ID="hlPdf" runat="server" Font-Bold="true">Download the generated PDF again</asp:HyperLink>
        &nbsp;|&nbsp;
        <asp:HyperLink ID="hlEdit" runat="server" Font-Bold="true">Edit the form again</asp:HyperLink>
    </p>

    <uc:ConsentUploadPanel ID="ucConsentUpload" runat="server" />
</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
