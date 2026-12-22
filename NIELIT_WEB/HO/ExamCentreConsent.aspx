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

        .otp-block { border: 1px solid #d7dce1; border-radius: 8px; padding: 14px 18px; margin: 14px 0; background: #fff; }
        .otp-block h6 { color: #0b3d66; font-weight: 700; margin-bottom: 10px; }
        .verified-box { background: #e9f7ee; border: 1px solid #b7e1c6; border-left: 4px solid #1e7e34; color: #14532d;
                        border-radius: 8px; padding: 10px 16px; font-weight: 600; }
        .captcha-row { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; margin-bottom: 8px; }
        .captcha-row img { border: 1px solid #d7dce1; border-radius: 4px; background: #fff; height: 40px; }
        .captcha-input { max-width: 170px; letter-spacing: 0.1em; }
        .msg-ok { color: #1e7e34; font-weight: 600; display: block; margin-top: 8px; }
        .msg-err { color: #c0392b; font-weight: 600; display: block; margin-top: 8px; }
        .otp-boxes { display: flex; gap: 8px; flex-wrap: nowrap; }
        .otp-digit { width: 44px; height: 52px; text-align: center; font-size: 1.4rem; font-weight: 700;
                     border: 1px solid #b8c4cf; border-radius: 6px; padding: 0; background: #fff; color: #0b3d66; }
        .otp-digit:focus { outline: none; border-color: #0b3d66; box-shadow: 0 0 0 3px rgba(11,61,102,0.18); }
        .otp-err { color: #c0392b; font-weight: 600; display: none; margin-top: 6px; font-size: 0.9rem; }
        .link-resend { display: inline-block; margin-top: 10px; font-size: 0.9rem; }

        @media (max-width: 576px) {
            .consent-header, .consent-intro, .consent-body { padding-left: 18px; padding-right: 18px; }
            .captcha-input { max-width: 100%; }
            .otp-digit { width: 38px; height: 46px; }
        }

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
<asp:ScriptManager ID="ScriptManager1" runat="server" />

<div id="otpLoader" class="otp-loader" style="display:none;">
    <div class="otp-loader-box">
        <div class="otp-spinner"></div>
        <div id="otpLoaderText">Please wait...</div>
    </div>
</div>
<script type="text/javascript">
    function showOtpLoader(msg = '') {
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
    function guardedLoader(group = '', msg = '') {
        var clientValidate = Reflect.get(window, 'Page_ClientValidate');
        if (typeof clientValidate === 'function' && !clientValidate(group))
            return false;
        return showOtpLoader(msg);
    }
    function refreshCaptcha(imgId = '', type = '') {
        var i = document.getElementById(imgId);
        if (i instanceof HTMLImageElement) i.src = 'Captcha.ashx?type=' + type + '&r=' + new Date().getTime();
        return false;
    }
    function initOtpBoxes() {
        var groups = document.querySelectorAll('.otp-boxes');
        for (var g = 0; g < groups.length; g++) {
            var group = groups[g];
            if (group instanceof HTMLElement) buildOtpBoxes(group);
        }
    }
    function buildOtpBoxes(box = document.body) {
        var len = parseInt(box.getAttribute('data-len') || '6', 10) || 6;
        box.innerHTML = '';
        var inputs = [document.createElement('input')];
        inputs.pop();
        for (var i = 0; i < len; i++) {
            var inp = document.createElement('input');
            inp.type = 'text';
            inp.className = 'otp-digit';
            inp.maxLength = 1;
            inp.setAttribute('inputmode', 'numeric');
            inp.setAttribute('autocomplete', i === 0 ? 'one-time-code' : 'off');
            inp.setAttribute('aria-label', 'OTP digit ' + (i + 1));
            box.appendChild(inp);
            inputs.push(inp);
        }
        function fillFrom(start = 0, text = '') {
            var d = (text || '').replace(/\D/g, '');
            for (var k = 0; k < d.length && start + k < len; k++) inputs[start + k].value = d.charAt(k);
            var next = Math.min(start + d.length, len - 1);
            inputs[next].focus();
        }
        inputs.forEach(function (inp, idx) {
            inp.addEventListener('input', function () {
                var v = inp.value.replace(/\D/g, '');
                if (v.length > 1) { inp.value = ''; fillFrom(idx, v); return; }   // several digits typed / auto-filled
                inp.value = v;
                if (v && idx < len - 1) inputs[idx + 1].focus();
            });
            inp.addEventListener('keydown', function (e) {
                if (e.key === 'Backspace' && !inp.value && idx > 0) { inputs[idx - 1].focus(); inputs[idx - 1].value = ''; e.preventDefault(); }
                else if (e.key === 'ArrowLeft' && idx > 0) { inputs[idx - 1].focus(); e.preventDefault(); }
                else if (e.key === 'ArrowRight' && idx < len - 1) { inputs[idx + 1].focus(); e.preventDefault(); }
                else if (e.key === 'Enter') {
                    e.preventDefault();
                    var buttonId = box.getAttribute('data-button');
                    var b = buttonId ? document.getElementById(buttonId) : null;
                    if (b) b.click();
                }
            });
            inp.addEventListener('paste', function (e) {
                e.preventDefault();
                fillFrom(idx, e.clipboardData ? e.clipboardData.getData('text') : '');
            });
            inp.addEventListener('focus', function () { inp.select(); });
        });
        inputs[0].focus();
    }
    function collectOtp(boxId = '', msg = '') {
        var box = document.getElementById(boxId);
        if (!box) return false;
        var len = parseInt(box.getAttribute('data-len') || '6', 10) || 6;
        var ins = box.getElementsByTagName('input');
        var v = '';
        for (var i = 0; i < ins.length; i++) v += ins[i].value;
        var err = document.getElementById(boxId + 'Err');
        if (v.length !== len || !/^\d+$/.test(v)) {
            if (err) { err.textContent = 'Please enter all ' + len + ' digits of the OTP.'; err.style.display = 'block'; }
            for (var j = 0; j < ins.length; j++) if (!ins[j].value) { ins[j].focus(); break; }
            return false;
        }
        if (err) err.style.display = 'none';
        var hiddenId = box.getAttribute('data-hidden');
        var hidden = hiddenId ? document.getElementById(hiddenId) : null;
        if (!(hidden instanceof HTMLInputElement)) return false;
        hidden.value = v;
        return showOtpLoader(msg);
    }
    document.addEventListener('DOMContentLoaded', initOtpBoxes);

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
            authorized Examination Centre. Please verify your email and mobile number to continue.
        </p>
        <p class="mandatory-note">
            Fields marked with (<span class="required-mark">*</span>) are mandatory.
        </p>
    </div>

    <div class="consent-body">
        <asp:Label ID="lblBlockMessage" runat="server" CssClass="msg-err" />
        <asp:HiddenField ID="hdnEmailSent" runat="server" Value="0" />
        <asp:HiddenField ID="hdnSmsSent" runat="server" Value="0" />

        <asp:Panel ID="pnlVerify" runat="server">
            <fieldset class="form-section">
                <legend>Access Verification</legend>

                <asp:Label ID="lblCorrectionNote" runat="server" CssClass="note-box d-block" />

                <div class="row g-3">
                    <div class="col-12">
                        <label class="form-label">Authorized Person Name</label>
                        <asp:TextBox ID="txtVerifyName" runat="server" CssClass="form-control" MaxLength="200" ReadOnly="true" />
                    </div>
                    <div class="col-12">
                        <label class="form-label">Registered Email</label>
                        <asp:TextBox ID="txtVerifyEmail" runat="server" CssClass="form-control" MaxLength="200" ReadOnly="true" />
                    </div>
                    <div class="col-12">
                        <label class="form-label">Mobile</label>
                        <asp:TextBox ID="txtVerifyMobile" runat="server" CssClass="form-control" MaxLength="15" ReadOnly="true" />
                    </div>
                </div>

                <asp:Label ID="lblVerifyMessage" runat="server" CssClass="msg-err" />

                <div class="otp-block">
                    <h6>1. Email verification</h6>

                    <asp:Panel ID="pnlEmailDone" runat="server" Visible="false">
                        <div class="verified-box">&#10004; Email verified successfully.</div>
                    </asp:Panel>

                    <asp:Panel ID="pnlEmailAction" runat="server">

                        <asp:Panel ID="pnlEmailCaptcha" runat="server">
                            <div class="form-text mb-2">Enter the captcha and click the button. A separate OTP is emailed to the Exam Superintendent (ES) and to the Regional Centre (RC).</div>
                            <div class="captcha-row">
                                <asp:Image ID="imgCaptchaEmail" runat="server" AlternateText="Captcha" />
                                <a href="#" onclick="return refreshCaptcha('<%= imgCaptchaEmail.ClientID %>', 1);">Refresh</a>
                            </div>
                            <asp:TextBox ID="txtCaptchaEmail" runat="server" CssClass="form-control captcha-input mb-2"
                                MaxLength="6" placeholder="Captcha" autocomplete="off" autocapitalize="off" autocorrect="off" spellcheck="false" />
                            <asp:RequiredFieldValidator ID="rfvCapEmail" runat="server" ControlToValidate="txtCaptchaEmail"
                                CssClass="field-error" ErrorMessage="Captcha is required." Display="Dynamic" ValidationGroup="EmailSend" />
                            <asp:Button ID="btnSendEmailOtp" runat="server" Text="Send OTP on Email"
                                CssClass="btn btn-nielit" ValidationGroup="EmailSend" OnClick="btnSendEmailOtp_Click"
                                OnClientClick="return guardedLoader('EmailSend', 'Sending OTP on email, please wait...');" />
                        </asp:Panel>

                        <asp:Panel ID="pnlEmailEntry" runat="server" Visible="false">
                            <label class="form-label">Enter Email OTP <span class="required-mark">*</span></label>
                            <div id="otpEmailBoxes" class="otp-boxes" data-len="<%= OtpLength %>"
                                 data-hidden="<%= hdnEmailOtp.ClientID %>" data-button="<%= btnVerifyEmail.ClientID %>"></div>
                            <span id="otpEmailBoxesErr" class="otp-err"></span>
                            <asp:HiddenField ID="hdnEmailOtp" runat="server" />
                            <div class="mt-2">
                                <asp:Button ID="btnVerifyEmail" runat="server" Text="Verify Email OTP"
                                    CssClass="btn btn-nielit" CausesValidation="false" OnClick="btnVerifyEmail_Click"
                                    OnClientClick="return collectOtp('otpEmailBoxes', 'Verifying OTP, please wait...');" />
                            </div>
                            <asp:LinkButton ID="lnkResendEmail" runat="server" CssClass="link-resend" CausesValidation="false"
                                OnClick="lnkResendEmail_Click">Did not get the OTP? Get a new one</asp:LinkButton>
                        </asp:Panel>

                    </asp:Panel>
                    <asp:Label ID="lblEmailMsg" runat="server" />
                </div>

                <div class="otp-block">
                    <h6><asp:Literal ID="litMobileTitle" runat="server" Text="2. Mobile (SMS) verification" /></h6>

                    <asp:Panel ID="pnlMobileDone" runat="server" Visible="false">
                        <div class="verified-box">&#10004; Mobile verified successfully.</div>
                    </asp:Panel>

                    <asp:Panel ID="pnlMobileAction" runat="server">

                        <asp:Panel ID="pnlMobileCaptcha" runat="server">
                            <div class="form-text mb-2"><asp:Literal ID="litMobileHelp" runat="server" /></div>
                            <div class="captcha-row">
                                <asp:Image ID="imgCaptchaSms" runat="server" AlternateText="Captcha" />
                                <a href="#" onclick="return refreshCaptcha('<%= imgCaptchaSms.ClientID %>', 2);">Refresh</a>
                            </div>
                            <asp:TextBox ID="txtCaptchaSms" runat="server" CssClass="form-control captcha-input mb-2"
                                MaxLength="6" placeholder="Captcha" autocomplete="off" autocapitalize="off" autocorrect="off" spellcheck="false" />
                            <asp:RequiredFieldValidator ID="rfvCapSms" runat="server" ControlToValidate="txtCaptchaSms"
                                CssClass="field-error" ErrorMessage="Captcha is required." Display="Dynamic" ValidationGroup="SmsSend" />
                            <asp:Button ID="btnSendSmsOtp" runat="server" Text="Send OTP on SMS"
                                CssClass="btn btn-nielit" ValidationGroup="SmsSend" OnClick="btnSendSmsOtp_Click"
                                OnClientClick="return guardedLoader('SmsSend', 'Sending OTP by SMS, please wait...');" />
                        </asp:Panel>

                        <asp:Panel ID="pnlMobileEntry" runat="server" Visible="false">
                            <label class="form-label"><asp:Literal ID="litMobileEntryLabel" runat="server" Text="Enter SMS OTP" /> <span class="required-mark">*</span></label>
                            <div id="otpMobileBoxes" class="otp-boxes" data-len="<%= OtpLength %>"
                                 data-hidden="<%= hdnMobileOtp.ClientID %>" data-button="<%= btnVerifyMobile.ClientID %>"></div>
                            <span id="otpMobileBoxesErr" class="otp-err"></span>
                            <asp:HiddenField ID="hdnMobileOtp" runat="server" />
                            <div class="mt-2">
                                <asp:Button ID="btnVerifyMobile" runat="server" Text="Verify SMS OTP"
                                    CssClass="btn btn-nielit" CausesValidation="false" OnClick="btnVerifyMobile_Click"
                                    OnClientClick="return collectOtp('otpMobileBoxes', 'Verifying OTP, please wait...');" />
                            </div>
                            <asp:LinkButton ID="lnkResendSms" runat="server" CssClass="link-resend" CausesValidation="false"
                                OnClick="lnkResendSms_Click">Did not get the OTP? Get a new one</asp:LinkButton>
                        </asp:Panel>

                    </asp:Panel>
                    <asp:Label ID="lblMobileMsg" runat="server" />
                </div>

            </fieldset>
        </asp:Panel>

    </div>
</div>
</form>
</body>
</html>
