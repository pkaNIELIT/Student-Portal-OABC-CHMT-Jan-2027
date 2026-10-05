<%@ Page Language="C#" AutoEventWireup="true" CodeFile="ExamCentreConsent.aspx.cs" Inherits="ExamCentreConsent" %>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>Examination Centre Consent Form</title>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link href="https://cdnjs.cloudflare.com/ajax/libs/bootstrap/5.3.0/css/bootstrap.min.css" rel="stylesheet" />
    <link href="https://fonts.googleapis.com/css2?family=Merriweather:wght@700&family=Inter:wght@400;500;600;700&display=swap" rel="stylesheet" />
    <style type="text/css">
        body {
            background: #eef1f5;
            font-family: 'Inter', -apple-system, Segoe UI, Roboto, sans-serif;
            color: #26313d;
        }
        .consent-wrap { max-width: 800px; margin: 36px auto 60px; }
        .consent-header {
            background: linear-gradient(135deg, #0b3d66 0%, #124a7a 100%);
            color: #fff; border-radius: 12px 12px 0 0; padding: 28px 36px;
        }
        .consent-header .badge-authority {
            display: inline-block; font-size: 0.72em; letter-spacing: 0.08em; text-transform: uppercase;
            background: rgba(255,255,255,0.15); padding: 4px 12px; border-radius: 20px; margin-bottom: 10px;
        }
        .consent-header h1 {
            font-family: 'Merriweather', serif; font-size: 1.45em; margin: 0; font-weight: 700;
        }
        .consent-intro {
            background: #fff; padding: 20px 36px;
            border-left: 1px solid #e2e6ea; border-right: 1px solid #e2e6ea;
            font-size: 0.94em; line-height: 1.65;
        }
        .consent-intro .salutation { font-weight: 600; margin-bottom: 8px; }
        .consent-intro .mandatory-note { margin: 10px 0 0; font-size: 0.86em; color: #5a6672; }
        .consent-body {
            background: #fff; padding: 12px 36px 36px;
            border: 1px solid #e2e6ea; border-top: none;
            border-radius: 0 0 12px 12px;
            box-shadow: 0 8px 24px rgba(20, 40, 70, 0.07);
        }

        fieldset.form-section {
            border: 1px solid #e2e6ea;
            border-radius: 10px;
            padding: 20px 22px 16px;
            margin: 22px 0;
            background: #fbfcfd;
            min-width: 0;
        }
        fieldset.form-section legend {
            float: none !important;
            width: auto !important;
            max-width: 100%;
            padding: 4px 14px;
            margin-bottom: 16px;
            font-weight: 700;
            font-size: 1.02em;
            color: #0b3d66;
            background: #eaf1f8;
            border-radius: 6px;
            line-height: 1.4;
        }

        .form-label {
            display: block !important;
            width: 100%;
            font-weight: 500;
            font-size: 0.9em;
            color: #3a4552;
            margin-bottom: 6px;
        }
        .form-control, .form-select,
        select.form-select, input.form-control, textarea.form-control {
            display: block;
            width: 100% !important;
            max-width: 100%;
            box-sizing: border-box;
            border-color: #d7dce1;
            border-radius: 6px;
            font-size: 0.95em;
        }
        .form-control:focus, .form-select:focus {
            border-color: #0b3d66;
            box-shadow: 0 0 0 0.2rem rgba(11, 61, 102, 0.12);
        }
        .form-control[readonly], .form-select:disabled {
            background-color: #eef1f5 !important;
            color: #4a5560;
            cursor: not-allowed;
            opacity: 1;
        }

        .form-section .row.g-3 > [class*="col-"] { margin-bottom: 0.75rem; }
        .required-mark, .required { color: #c0392b; }
        .field-error { color: #c0392b; font-size: 0.85em; display: block; margin-top: 4px; }

        .note-box {
            background: #fff8ec;
            border: 1px solid #f0dfb8;
            border-left: 4px solid #e0a800;
            border-radius: 8px;
            padding: 12px 16px;
            margin-bottom: 18px;
            font-size: 0.92em;
            color: #5a4a20;
            line-height: 1.55;
        }

        .terms-box {
            border: 1px solid #d7dce1;
            border-radius: 8px;
            padding: 14px 18px;
            height: 200px;
            overflow-y: auto;
            background: #fff;
            font-size: 0.88em;
            line-height: 1.7;
        }
        .declaration-box {
            background: #fff8ec;
            border: 1px solid #f0dfb8;
            border-radius: 8px;
            padding: 12px 16px;
            margin-bottom: 12px;
        }
        .declaration-text { font-size: 0.93em; margin-left: 6px; vertical-align: middle; }

        .btn-nielit {
            background: #0b3d66;
            border: none;
            color: #fff;
            padding: 11px 36px;
            font-weight: 600;
            border-radius: 6px;
            font-size: 0.95em;
        }
        .btn-nielit:hover { background: #0a3355; color: #fff; }

        .otp-input {
            max-width: 200px;
            letter-spacing: 0.25em;
            font-weight: 600;
            font-size: 1.15em;
            text-align: center;
        }
        .verify-actions { margin-top: 20px; text-align: center; }

        .rbl label { margin-right: 16px !important; margin-left: 4px !important; font-weight: 400; }
        .rbl input[type="radio"] { margin-right: 4px; }

        .annexure9-container {
            border: 2px solid #000; padding: 35px;
            font-family: 'Times New Roman', Times, serif;
            color: #000; line-height: 1.6; background: #fff;
        }
        .annexure9-header { text-align: right; font-weight: bold; font-size: 1.05em; margin-bottom: 15px; }
        .annexure9-title { text-align: center; font-weight: bold; font-size: 1.1em; margin-bottom: 4px; }
        .annexure9-subtitle { text-align: center; font-weight: bold; font-size: 0.9em; margin-bottom: 20px; }
        .annexure9-decl-title { text-align: center; font-weight: bold; text-decoration: underline; margin-bottom: 15px; }
        .annexure9-body { text-align: justify; font-size: 1em; text-indent: 30px; margin-bottom: 15px; }
        .annexure9-undertaking-list { list-style-type: lower-alpha; padding-left: 25px; }
        .annexure9-undertaking-list li { text-align: justify; margin-bottom: 10px; font-size: 0.98em; }
        .annexure9-details-box { border: 1px solid #000; padding: 12px; margin: 20px 0; font-size: 0.95em; }
        .annexure-fill { font-weight: bold; text-decoration: underline; padding: 0 4px; }

        @media print {
            body { background: #fff !important; }
            .consent-header, .consent-intro, .no-print { display: none !important; }
            .consent-wrap { max-width: 100% !important; margin: 0 !important; }
            .consent-body { border: none !important; box-shadow: none !important; padding: 0 !important; }
            .annexure9-container { border: 2px solid #000 !important; padding: 20px !important; }
        }
        @media (max-width: 576px) {
            .consent-header, .consent-intro, .consent-body { padding-left: 18px; padding-right: 18px; }
            .otp-input { max-width: 100%; }
        }

        /* ===== OTP loader ===== */
        .otp-loader { position: fixed; top: 0; left: 0; right: 0; bottom: 0; background: rgba(15,30,46,0.55);
                      z-index: 9999; align-items: center; justify-content: center; }
        .otp-loader-box { background: #ffffff; padding: 26px 36px; border-radius: 8px; text-align: center;
                          font-weight: 600; color: #0d3b66; box-shadow: 0 12px 40px rgba(0,0,0,0.35); }
        .otp-spinner { width: 44px; height: 44px; margin: 0 auto 12px; border: 5px solid #d5e3ef;
                       border-top-color: #0d3b66; border-radius: 50%; animation: otpspin 0.9s linear infinite; }
        @keyframes otpspin { to { transform: rotate(360deg); } }
    </style>
</head>
<body>
<form id="frmConsent" runat="server">
<!-- Loader: shown while OTP email/SMS are being sent (or OTP is being verified) -->
<div id="otpLoader" class="otp-loader" style="display:none;">
    <div class="otp-loader-box">
        <div class="otp-spinner"></div>
        <div id="otpLoaderText">Sending OTP, please wait...</div>
    </div>
</div>
<script type="text/javascript">
    function showOtpLoader(msg) {
        var t = document.getElementById('otpLoaderText');
        if (t && msg) t.innerHTML = msg;
        var l = document.getElementById('otpLoader');
        if (l) l.style.display = 'flex';
        return true;
    }
    function hideOtpLoader() {
        var l = document.getElementById('otpLoader');
        if (l) l.style.display = 'none';
    }
    // Verify button: run the OTP validator first; show loader only if the OTP box is filled
    function verifyWithLoader() {
        if (typeof (Page_ClientValidate) === 'function' && !Page_ClientValidate('Verify'))
            return false;
        return showOtpLoader('Verifying OTP, please wait...');
    }
    // hide the loader when a page is (re)loaded or restored from cache (Back button)
    window.addEventListener('pageshow', hideOtpLoader);
</script>

<div class="consent-wrap">

    <div class="consent-header">
        <span class="badge-authority">Examination Centre Allocation</span>
        <h1>Examination Centre Consent Form</h1>
    </div>

    <div class="consent-intro">
        <p class="salutation">Dear Centre Superintendent / Authorized Representative,</p>
        <p>
            This form is to obtain your consent for conducting the examination at your institution as an
            authorized Examination Centre. Kindly fill in all required details accurately.
        </p>
        <p class="mandatory-note">
            Fields marked with (<span class="required-mark">*</span>) are mandatory.
        </p>
    </div>

    <div class="consent-body">
        <asp:HiddenField ID="hdnVenueId" runat="server" Value="0" />
        <asp:HiddenField ID="hdnOtpSent" runat="server" Value="0" />

        <!-- ========== VERIFY ========== -->
        <asp:Panel ID="pnlVerify" runat="server">
            <fieldset class="form-section">
                <legend>Access Verification</legend>

                <asp:Label ID="lblCorrectionNote" runat="server" CssClass="note-box d-block" />

                <div class="row g-3">
                    <div class="col-12">
                        <label class="form-label">Authorized Person Name <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtVerifyName" runat="server" CssClass="form-control" MaxLength="200" ReadOnly="true" />
                    </div>
                    <div class="col-12">
                        <label class="form-label">Registered Email <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtVerifyEmail" runat="server" CssClass="form-control" MaxLength="200" ReadOnly="true" />
                    </div>
                    <div class="col-12">
                        <label class="form-label">Mobile <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtVerifyMobile" runat="server" CssClass="form-control" MaxLength="15" ReadOnly="true" />
                    </div>
                </div>

                <asp:Label ID="lblVerifyMessage" runat="server" CssClass="field-error d-block mt-2" />

                <div class="col-12">

                    <%-- STEP 1: only the Send OTP button is visible until it is clicked --%>
                    <asp:Panel ID="pnlSendOtp" runat="server">
                        <div class="form-text mb-2">Click below to receive an OTP on your registered email and mobile.</div>
                        <asp:Button ID="btnSendOtp" runat="server" Text="Send OTP"
                            CssClass="btn btn-nielit" CausesValidation="false" OnClick="btnSendOtp_Click"
                            OnClientClick="return showOtpLoader('Sending OTP, please wait...');" />
                    </asp:Panel>

                    <%-- STEP 2: the Enter OTP box appears only after Send OTP was clicked (hidden until then) --%>
                    <asp:Panel ID="pnlOtpEntry" runat="server" Visible="false">
                        <label class="form-label mt-2">Enter OTP <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtOtp" runat="server" CssClass="form-control otp-input" MaxLength="6"
                            placeholder="6-digit OTP" autocomplete="one-time-code" />
                        <asp:RequiredFieldValidator ID="rfvOtp" runat="server" ControlToValidate="txtOtp"
                            CssClass="field-error" ErrorMessage="OTP is required." Display="Dynamic" ValidationGroup="Verify" />
                        <div class="form-text">
                            OTP sent to your registered email/mobile.
                            <asp:LinkButton ID="btnResendOtp" runat="server" Text="Resend OTP"
                                CausesValidation="false" OnClick="btnResendOtp_Click"
                                OnClientClick="return showOtpLoader('Resending OTP, please wait...');" />
                        </div>

                        <div class="verify-actions">
                            <asp:Button ID="btnVerify" runat="server" Text="Verify &amp; Continue"
                                CssClass="btn btn-nielit" ValidationGroup="Verify" OnClick="btnVerify_Click"
                                OnClientClick="return verifyWithLoader();" />
                        </div>
                    </asp:Panel>

                </div>
            </fieldset>
        </asp:Panel>

    </div>
</div>
</form>
</body>
</html>
