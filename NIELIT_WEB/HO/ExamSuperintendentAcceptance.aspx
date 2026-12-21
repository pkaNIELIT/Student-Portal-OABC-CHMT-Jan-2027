<%@ Page Language="C#" MasterPageFile="~/MasterPages/MyInfo.master" AutoEventWireup="true"
    CodeFile="ExamSuperintendentAcceptance.aspx.cs" Inherits="ExamSuperintendentAcceptance" MaintainScrollPositionOnPostback="true" %>

<%@ Register Src="~/HO/ConsentUploadPanel.ascx" TagPrefix="uc" TagName="ConsentUploadPanel" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <style type="text/css">
        .form-section-header {
            background-color: #003366;
            color: #ffffff;
            font-weight: bold;
            padding: 8px 12px;
            margin-top: 18px;
            margin-bottom: 10px;
            font-size: 14px;
            line-height: 1.4;
        }

        .form-table {
            width: 100%;
            border-collapse: collapse;
            margin-bottom: 10px;
            table-layout: fixed;
        }

            .form-table td {
                border: 1px solid #999;
                padding: 6px 8px;
                vertical-align: top;
                word-wrap: break-word;
                overflow-wrap: break-word;
            margin-left: 40px;
        }

        .field-label {
            font-weight: bold;
            width: 30%;
            background-color: #f2f2f2;
        }

        .form-table input[type="text"],
        .form-table input[type="email"],
        .form-table select,
        .form-table textarea {
            display: block;
            width: 100%;
            max-width: 640px;
            min-height: 34px;
            padding: 6px 8px;
            margin: 0 0 6px 0;
            border: 1px solid #ccc;
            box-sizing: border-box;
            font-size: 14px;
        }

        .form-table input[readonly], .form-table textarea[readonly] { background-color: #eeeeee; }
        .form-table select[disabled] { background-color: #eeeeee; color: #333; }
        .form-table input.tall-input { min-height: 90px; }

        .form-table .geo-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 8px;
        }
        .form-table .geo-grid input[type="text"],
        .form-table .geo-grid select {
            max-width: none;
            margin: 0;
        }
        .form-table select.state-hidden { display: none !important; }

        .cap-table { border-collapse: collapse; width: 100%; }
        .cap-table th, .cap-table td { border: 1px solid #999; padding: 8px; text-align: center; }
        .cap-table th { background-color: #f2f2f2; }
        .cap-table input[type="text"] { width: 100%; max-width: 120px; box-sizing: border-box; height: 32px; text-align: center; font-size: 15px; }
        .cap-table input[type="text"].cap-readonly { background-color: #eef1f5; color: #003366; font-weight: bold; cursor: default; }
        .cap-note { margin: 6px 0; padding: 8px 10px; background-color: #fffde7; border: 1px solid #e0d98a; font-weight: bold; color: #333; }

        .btn-submit {
            background-color: #003366;
            color: #fff;
            padding: 10px 30px;
            border: none;
            font-weight: bold;
            cursor: pointer;
            margin: 15px 4px 0 4px;
        }
            .btn-submit:hover { background-color: #00509e; }

        .required { color: red; }
        .address-line { margin-top: 0px; }
        .autosave-status { font-size: 12px; color: #555; float: right; }
        .same-as-row { background-color: #fffde7; font-weight: bold; }

        .field-icon {
            background-repeat: no-repeat;
            background-position: 8px center;
            background-size: 18px 18px !important;
            padding-left: 32px !important;
        }
            .field-icon.has-value { background-image: none !important; }

        .icon-id-card { background-image: url("../images/id-card.png"); }
        .icon-id-number { background-image: url("../images/id-number.png"); }
        .icon-phone { background-image: url("../images/phone.png"); }
        .icon-landline { background-image: url("../images/landline.png"); }
        .icon-city { background-image: url("../images/city.png"); }
        .icon-state { background-image: url("../images/state.png"); }
        .icon-pincode { background-image: url("../images/pincode.png"); }
        .icon-email { background-image: url("../images/email.png"); }
        .form-table input.field-icon {
            background-repeat: no-repeat !important;
            background-position: 8px center !important;
            background-size: 18px 18px !important;
            padding-left: 32px !important;
        }
        .form-table input.field-icon.has-value { background-image: none !important; padding-left: 8px !important; }
        .form-table input.icon-id-card:not(.has-value)  { background-image: url("../images/id-card.png") !important; }
        .form-table input.icon-id-number:not(.has-value){ background-image: url("../images/id-number.png") !important; }
        .form-table input.icon-phone:not(.has-value)    { background-image: url("../images/phone.png") !important; }
        .form-table input.icon-landline:not(.has-value) { background-image: url("../images/landline.png") !important; }
        .form-table input.icon-city:not(.has-value)     { background-image: url("../images/city.png") !important; }
        .form-table input.icon-state:not(.has-value)    { background-image: url("../images/state.png") !important; }
        .form-table input.icon-pincode:not(.has-value)  { background-image: url("../images/pincode.png") !important; }
        .form-table input.icon-email:not(.has-value)    { background-image: url("../images/email.png") !important; }

        @media screen and (max-width: 1100px) {
            .form-table .geo-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
        }

        @media screen and (max-width: 768px) {
            h2 { font-size: 18px; line-height: 1.3; }
            h4 { font-size: 14px; }

            .autosave-status { float: none; display: block; margin: 6px 0; }
            .form-section-header { font-size: 13px; padding: 8px 10px; }

            .form-table { table-layout: auto; }
            .form-table, .form-table tbody, .form-table tr, .form-table td {
                display: block;
                width: 100% !important;
                box-sizing: border-box;
            }
            .form-table tr { margin-bottom: 10px; }
            .form-table td.field-label { border-bottom: none; }

            .form-table input[type="text"],
            .form-table input[type="email"],
            .form-table select,
            .form-table textarea {
                max-width: 100%;
                min-height: 42px;
                font-size: 16px;
            }
            .form-table .geo-grid { gap: 6px; }

            .form-table input[type="checkbox"] { margin-right: 6px; }

            .cap-table th, .cap-table td { padding: 6px 4px; font-size: 12px; }
            .cap-table input[type="text"] { max-width: 100%; font-size: 16px; }

            .btn-submit { display: block; width: 100%; margin: 10px 0 0 0; padding: 12px; font-size: 16px; }
        }

        @media screen and (max-width: 420px) {
            .form-table .geo-grid { grid-template-columns: minmax(0, 1fr); }
        }
    </style>
    <script type="text/javascript">
        function mirrorCapacity(input) {
            keepDigitsOnly(input, 4);
            var fn = document.getElementById(input.id.replace('txtMaxCapacity', 'txtFnCandidates'));
            var an = document.getElementById(input.id.replace('txtMaxCapacity', 'txtAnCandidates'));
            if (fn) fn.value = input.value;
            if (an) an.value = input.value;
        }

        function keepDigitsOnly(input, maxLength) {
            input.value = input.value.replace(/\D/g, '').substring(0, maxLength);
            updateFieldSymbol(input);
        }
        function keepPhone(input) {
            var v = input.value.replace(/[^0-9-]/g, '');
            if (v.charAt(0) === '-') v = v.substring(1);
            var h = v.indexOf('-');
            if (h > -1) v = v.substring(0, h + 1) + v.substring(h + 1).replace(/-/g, '');
            var out = '', digits = 0;
            for (var k = 0; k < v.length; k++) {
                var c = v.charAt(k);
                if (c === '-') out += c; else if (digits < 14) { out += c; digits++; }
            }
            input.value = out;
            updateFieldSymbol(input);
        }
        function keepAlphaNumeric(input, maxLength) {
            input.value = input.value.replace(/[^a-zA-Z0-9]/g, '').substring(0, maxLength).toUpperCase();
            updateFieldSymbol(input);
        }
        function updateFieldSymbol(input) {
            if (!input) return;
            if (input.value && input.value.length > 0) input.className += input.className.indexOf('has-value') === -1 ? ' has-value' : '';
            else input.className = input.className.replace(/\s*has-value/g, '');
        }
        window.onload = function () {
            var fields = document.querySelectorAll('.field-icon');
            for (var i = 0; i < fields.length; i++) {
                updateFieldSymbol(fields[i]);
                fields[i].oninput = function () { updateFieldSymbol(this); };
                fields[i].onblur = function () { updateFieldSymbol(this); };
            }
        };
    </script>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Annexure 13 &mdash; Acceptance by Examination Superintendent (ES) / अनुलग्नक 13 &mdash; परीक्षा अधीक्षक (ES) द्वारा स्वीकृति
    <br />
    <asp:Label ID="lblVersion" runat="server" Visible="false" Font-Size="11px" Font-Bold="false"></asp:Label>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <%-- "Download Blank Form": opens the blank form (same layout as the filled PDF) in a new tab. It is made by
         ExamSuperintendentAcceptance_Pdf.aspx?mode=blank; City Name, Centre Code and NIELIT Regional Centre come prefilled. --%>
    <div style="text-align: right; margin: 6px 0 10px 0;">
        <a id="lnkBlankForm" href="ExamSuperintendentAcceptance_Pdf.aspx?mode=blank" target="_blank" onclick="return confirmBlankForm(this);"
            style="display: inline-block; padding: 7px 16px; background-color: #003366; color: #fff; font-weight: bold; text-decoration: none; border-radius: 3px;">&#11015; Download Blank Form / खाली प्रपत्र डाउनलोड करें</a>
    </div>
    <%-- ===== Warning pop-ups (Download Blank Form / Upload PDF) ===== --%>
    <style type="text/css">
        .wm-overlay { display: none; position: fixed; left: 0; top: 0; width: 100%; height: 100%; background: rgba(0,0,0,.55); z-index: 99999; align-items: center; justify-content: center; }
        .wm-box { background: #fff; width: 92%; max-width: 520px; border-radius: 6px; border-top: 8px solid #b30000; box-shadow: 0 8px 28px rgba(0,0,0,.4); padding: 20px 22px 18px 22px; font-family: Arial, Helvetica, sans-serif; }
        .wm-box.wm-amber { border-top-color: #c75a00; }
        .wm-title { margin: 0 0 10px 0; font-size: 18px; font-weight: bold; color: #b30000; }
        .wm-box.wm-amber .wm-title { color: #c75a00; }
        .wm-msg { margin: 0 0 8px 0; font-size: 14px; line-height: 1.5; color: #b30000; font-weight: bold; }
        .wm-box.wm-amber .wm-msg { color: #333; }
        .wm-msg-hi { margin: 0 0 14px 0; font-size: 13px; line-height: 1.5; color: #444; }
        .wm-actions { text-align: right; margin-top: 14px; }
        .wm-btn { display: inline-block; padding: 8px 18px; margin-left: 8px; border: 0; border-radius: 3px; font-size: 14px; font-weight: bold; cursor: pointer; }
        .wm-btn-ok { background: #b30000; color: #fff; }
        .wm-box.wm-amber .wm-btn-ok { background: #c75a00; }
        .wm-btn-cancel { background: #003366; color: #fff; }
    </style>
    <div id="wmOverlay" class="wm-overlay" role="dialog" aria-modal="true" aria-labelledby="wmTitle">
        <div id="wmBox" class="wm-box">
            <h3 id="wmTitle" class="wm-title"></h3>
            <p id="wmMsg" class="wm-msg"></p>
            <p id="wmMsgHi" class="wm-msg-hi"></p>
            <div class="wm-actions">
                <button type="button" id="wmCancel" class="wm-btn wm-btn-cancel"></button>
                <button type="button" id="wmOk" class="wm-btn wm-btn-ok"></button>
            </div>
        </div>
    </div>
    <script type="text/javascript">
        var WarnModal = (function () {
            var onOk = null;
            function $(id) { return document.getElementById(id); }
            function close() { $('wmOverlay').style.display = 'none'; onOk = null; }
            function show(o) {
                $('wmTitle').textContent = o.title;
                $('wmMsg').textContent = o.msg;
                $('wmMsgHi').textContent = o.msgHi || '';
                $('wmOk').textContent = o.okText;
                $('wmCancel').textContent = o.cancelText;
                $('wmBox').className = 'wm-box' + (o.amber ? ' wm-amber' : '');
                onOk = o.onOk;
                $('wmOverlay').style.display = 'flex';
                $('wmCancel').focus();
            }
            document.addEventListener('DOMContentLoaded', function () {
                $('wmCancel').onclick = close;
                $('wmOk').onclick = function () { var f = onOk; close(); if (f) f(); };
                $('wmOverlay').onclick = function (e) { if (e.target === this) close(); };
            });
            document.addEventListener('keydown', function (e) {
                var ov = $('wmOverlay');
                if (e.key === 'Escape' && ov && ov.style.display === 'flex') close();
            });
            return { show: show };
        })();

        // Download Blank Form: show the emergency-use warning first.
        function confirmBlankForm(link) {
            var url = link.getAttribute('href');
            WarnModal.show({
                title: 'WARNING / चेतावनी',
                msg: 'This blank form is provided strictly for EMERGENCY use, to accommodate last-minute changes only. ' +
                     'It must NOT be used as an alternative to the online form submission process. ' +
                     'All details must be submitted through the online form.',
                msgHi: 'यह रिक्त प्रपत्र केवल आपातकालीन स्थिति में, अंतिम क्षण के परिवर्तनों हेतु उपलब्ध कराया गया है। ' +
                       'यह ऑनलाइन प्रपत्र जमा करने की प्रक्रिया का विकल्प नहीं है।',
                okText: 'Download Anyway',
                cancelText: 'Cancel',
                onOk: function () { window.open(url, '_blank'); }
            });
            return false;
        }

    </script>
    <h2 style="text-align: center;">ANNEXURE 13 &ndash; PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES) / अनुलग्नक 13 &ndash; परीक्षा अधीक्षक (ES) द्वारा स्वीकृति का प्रपत्र</h2>
    <h4 style="text-align: center;">NIELIT O | A | B | C &amp; CHMT - O LEVEL EXAMINATION / नाइलिट ओ | ए | बी | सी और सीएचएमटी - ओ लेवल परीक्षा</h4>
    <%-- Signed consent form: hidden until "Submit and Generate PDF" was clicked once; then Upload, or Replace + Download --%>
    <uc:ConsentUploadPanel ID="ucConsentUpload" runat="server" />

    <span id="autosaveStatus" class="autosave-status"></span>
    <asp:HiddenField ID="hdnVenueId" runat="server" />
    <asp:Label ID="lblMessage" runat="server" Font-Bold="true"></asp:Label>

    <%-- NOTE POINT 1: Every field of this form is MANDATORY, except SIGNATURE, NAME, PLACE and DATE of section 14. --%>
    <div class="form-section-header">1-2. CITY NAME &amp; CENTRE CODE / शहर का नाम और केंद्र कोड</div>
    <table class="form-table">
        <tr>
            <td class="field-label">1. CITY NAME / शहर का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCityName" runat="server" MaxLength="100" ReadOnly="true" CssClass="field-icon icon-city"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCityName" runat="server" ControlToValidate="txtCityName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">2. CENTRE CODE / केंद्र कोड <span class="required">*</span></td>
            <td>
                <%-- Centre code is 5 characters (Exam_Center.Code). --%>
                <asp:TextBox ID="txtCentreCode" runat="server" MaxLength="5" ReadOnly="true" CssClass="field-icon icon-id-number"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCentreCode" runat="server" ControlToValidate="txtCentreCode" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">3. NAME OF NIELIT REGIONAL CENTRE / नाइलिट क्षेत्रीय केंद्र का नाम</div>
    <table class="form-table">
        <tr>
            <td class="field-label">3.1. NAME OF NIELIT REGIONAL CENTRE / नाइलिट क्षेत्रीय केंद्र का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtNielitRcNameComm" runat="server" MaxLength="250"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvNielitRcNameComm" runat="server" ControlToValidate="txtNielitRcNameComm" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">4. EXAMINATION SUPERINTENDENT (ES) DETAILS / परीक्षा अधीक्षक (ES) का विवरण</div>
    <table class="form-table">
        <tr>
            <td class="field-label">4.1. NAME OF EXAMINATION SUPERINTENDENT (ES) / परीक्षा अधीक्षक (ES) का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtEsName" runat="server" MaxLength="100" placeholder="Name of Examination Superintendent (ES) / परीक्षा अधीक्षक (ES) का नाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsName" runat="server" ControlToValidate="txtEsName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">4.2. DESIGNATION OF ES / ES का पदनाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtEsDesignation" runat="server" MaxLength="50"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsDesignation" runat="server" ControlToValidate="txtEsDesignation" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">4.3. NAME AND NUMBER OF ES IDENTITY CARD / ES के पहचान पत्र का नाम और संख्या <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtEsIdCardName" runat="server" MaxLength="50" placeholder="Type of ID Card like Aadhaar, PAN, etc. / पहचान पत्र का प्रकार जैसे आधार, पैन आदि" CssClass="field-icon icon-id-card"></asp:TextBox>
                <asp:TextBox ID="txtEsIdCardNumber" runat="server" MaxLength="30" placeholder="ID Card Number / पहचान पत्र संख्या" CssClass="address-line field-icon icon-id-number" onkeyup="keepAlphaNumeric(this, 30);" onchange="keepAlphaNumeric(this, 30);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvEsIdCardName" runat="server" ControlToValidate="txtEsIdCardName" ErrorMessage="ID CARD NAME IS REQUIRED / पहचान पत्र का नाम आवश्यक है" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RequiredFieldValidator ID="rfvEsIdCardNumber" runat="server" ControlToValidate="txtEsIdCardNumber" ErrorMessage="ID CARD NUMBER IS REQUIRED / पहचान पत्र संख्या आवश्यक है" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">4.4. MOBILE OF ES / ES का मोबाइल नंबर <span class="required">*</span></td>
            <td>
                <%-- Prefilled (read-only) from the saved venue record. --%>
                <asp:TextBox ID="txtTelMobile" runat="server" MaxLength="10" ReadOnly="true" placeholder="10-digit Mobile Number / 10 अंकों का मोबाइल नंबर" CssClass="field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelMobile" runat="server" ControlToValidate="txtTelMobile" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelMobile" runat="server" ControlToValidate="txtTelMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile / मान्य 10 अंकों का मोबाइल नंबर दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">4.5. ALTERNATE MOBILE OF ES / ES का वैकल्पिक मोबाइल नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTelAltMobile" runat="server" MaxLength="10" placeholder="10-digit Alternate Mobile / 10 अंकों का वैकल्पिक मोबाइल" CssClass="field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelAltMobile" runat="server" ControlToValidate="txtTelAltMobile" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelAltMobile" runat="server" ControlToValidate="txtTelAltMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile / मान्य 10 अंकों का मोबाइल नंबर दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtTelAltMobileConfirm" runat="server" MaxLength="10" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelAltMobileConfirm" runat="server" ControlToValidate="txtTelAltMobileConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpTelAltMobileConfirm" runat="server" ControlToValidate="txtTelAltMobileConfirm" ControlToCompare="txtTelAltMobile" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">4.6. WHATSAPP NUMBER OF ES / ES का व्हाट्सऐप नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTelWhatsapp" runat="server" MaxLength="10" placeholder="10-digit WhatsApp Number / 10 अंकों का व्हाट्सऐप नंबर" CssClass="field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelWhatsapp" runat="server" ControlToValidate="txtTelWhatsapp" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelWhatsapp" runat="server" ControlToValidate="txtTelWhatsapp" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile / मान्य 10 अंकों का मोबाइल नंबर दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtTelWhatsappConfirm" runat="server" MaxLength="10" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelWhatsappConfirm" runat="server" ControlToValidate="txtTelWhatsappConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpTelWhatsappConfirm" runat="server" ControlToValidate="txtTelWhatsappConfirm" ControlToCompare="txtTelWhatsapp" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">4.7. EMAIL OF ES / ES का ईमेल <span class="required">*</span></td>
            <td>
                <%-- Prefilled (read-only) from the saved venue record. --%>
                <asp:TextBox ID="txtTelEmail" runat="server" MaxLength="150" ReadOnly="true" placeholder="Email Address / ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelEmail" runat="server" ControlToValidate="txtTelEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelEmail" runat="server" ControlToValidate="txtTelEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">4.8. ALTERNATE EMAIL OF ES / ES का वैकल्पिक ईमेल <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTelAltEmail" runat="server" MaxLength="150" autocomplete="email" placeholder="Alternate Email Address / वैकल्पिक ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelAltEmail" runat="server" ControlToValidate="txtTelAltEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTelAltEmail" runat="server" ControlToValidate="txtTelAltEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:CustomValidator ID="cvTelAltEmailDiff" runat="server" ControlToValidate="txtTelAltEmail" ErrorMessage="Alternate Email must be different from Email / वैकल्पिक ईमेल, ईमेल से भिन्न होना चाहिए" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit" ClientValidationFunction="validateAltEmailDiff" OnServerValidate="cvTelAltEmailDiff_ServerValidate"></asp:CustomValidator>
                <asp:TextBox ID="txtTelAltEmailConfirm" runat="server" MaxLength="150" placeholder="Re-enter email address to confirm / पुष्टि हेतु ईमेल पुनः दर्ज करें" CssClass="address-line field-icon icon-email" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTelAltEmailConfirm" runat="server" ControlToValidate="txtTelAltEmailConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpTelAltEmailConfirm" runat="server" ControlToValidate="txtTelAltEmailConfirm" ControlToCompare="txtTelAltEmail" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">5. NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT. / सहायक परीक्षा अधीक्षक (AES) का नाम, जो परीक्षा अधीक्षक की अनुपस्थिति में परीक्षा का कार्य देखेंगे।</div>
    <table class="form-table">
        <tr>
            <td class="field-label">5.1. NAME OF AES / AES का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesName" runat="server" MaxLength="150"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesName" runat="server" ControlToValidate="txtAesName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">5.2. DESIGNATION OF AES / AES का पदनाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesDesignation" runat="server" MaxLength="150"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesDesignation" runat="server" ControlToValidate="txtAesDesignation" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">5.3. ID CARD NAME AND ID CARD NUMBER OF AES / AES के पहचान पत्र का नाम और संख्या <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesIdCardName" runat="server" MaxLength="50" placeholder="Type of ID Card like Aadhaar, PAN, etc. / पहचान पत्र का प्रकार जैसे आधार, पैन आदि" CssClass="field-icon icon-id-card"></asp:TextBox>
                <asp:TextBox ID="txtAesIdCardNumber" runat="server" MaxLength="30" placeholder="ID Card Number / पहचान पत्र संख्या" CssClass="address-line field-icon icon-id-number" onkeyup="keepAlphaNumeric(this, 30);" onchange="keepAlphaNumeric(this, 30);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesIdCardName" runat="server" ControlToValidate="txtAesIdCardName" ErrorMessage="ID CARD NAME IS REQUIRED / पहचान पत्र का नाम आवश्यक है" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RequiredFieldValidator ID="rfvAesIdCardNumber" runat="server" ControlToValidate="txtAesIdCardNumber" ErrorMessage="ID CARD NUMBER IS REQUIRED / पहचान पत्र संख्या आवश्यक है" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">5.4. MOBILE OF AES / AES का मोबाइल नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesMobile" runat="server" MaxLength="10" placeholder="10-digit Mobile Number / 10 अंकों का मोबाइल नंबर" CssClass="field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesMobile" runat="server" ControlToValidate="txtAesMobile" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revAesMobile" runat="server" ControlToValidate="txtAesMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile / मान्य 10 अंकों का मोबाइल नंबर दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtAesMobileConfirm" runat="server" MaxLength="10" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesMobileConfirm" runat="server" ControlToValidate="txtAesMobileConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpAesMobileConfirm" runat="server" ControlToValidate="txtAesMobileConfirm" ControlToCompare="txtAesMobile" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">5.5. ALTERNATE MOBILE OF AES / AES का वैकल्पिक मोबाइल नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesAltMobile" runat="server" MaxLength="10" placeholder="10-digit Alternate Mobile / 10 अंकों का वैकल्पिक मोबाइल" CssClass="field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesAltMobile" runat="server" ControlToValidate="txtAesAltMobile" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revAesAltMobile" runat="server" ControlToValidate="txtAesAltMobile" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile / मान्य 10 अंकों का मोबाइल नंबर दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtAesAltMobileConfirm" runat="server" MaxLength="10" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesAltMobileConfirm" runat="server" ControlToValidate="txtAesAltMobileConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpAesAltMobileConfirm" runat="server" ControlToValidate="txtAesAltMobileConfirm" ControlToCompare="txtAesAltMobile" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">5.6. WHATSAPP NUMBER OF AES / AES का व्हाट्सऐप नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesWhatsapp" runat="server" MaxLength="10" placeholder="10-digit WhatsApp Number / 10 अंकों का व्हाट्सऐप नंबर" CssClass="field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesWhatsapp" runat="server" ControlToValidate="txtAesWhatsapp" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revAesWhatsapp" runat="server" ControlToValidate="txtAesWhatsapp" ValidationExpression="^\d{10}$" ErrorMessage="Enter valid 10-digit mobile / मान्य 10 अंकों का मोबाइल नंबर दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtAesWhatsappConfirm" runat="server" MaxLength="10" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepDigitsOnly(this, 10);" onchange="keepDigitsOnly(this, 10);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesWhatsappConfirm" runat="server" ControlToValidate="txtAesWhatsappConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpAesWhatsappConfirm" runat="server" ControlToValidate="txtAesWhatsappConfirm" ControlToCompare="txtAesWhatsapp" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">5.7. EMAIL OF AES / AES का ईमेल <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesEmail" runat="server" MaxLength="150" autocomplete="email" placeholder="Email Address / ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesEmail" runat="server" ControlToValidate="txtAesEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revAesEmail" runat="server" ControlToValidate="txtAesEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtAesEmailConfirm" runat="server" MaxLength="150" placeholder="Re-enter email address to confirm / पुष्टि हेतु ईमेल पुनः दर्ज करें" CssClass="address-line field-icon icon-email" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesEmailConfirm" runat="server" ControlToValidate="txtAesEmailConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpAesEmailConfirm" runat="server" ControlToValidate="txtAesEmailConfirm" ControlToCompare="txtAesEmail" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">5.8. ALTERNATE EMAIL OF AES / AES का वैकल्पिक ईमेल <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtAesAltEmail" runat="server" MaxLength="150" autocomplete="email" placeholder="Alternate Email Address / वैकल्पिक ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesAltEmail" runat="server" ControlToValidate="txtAesAltEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revAesAltEmail" runat="server" ControlToValidate="txtAesAltEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:CustomValidator ID="cvAesAltEmailDiff" runat="server" ControlToValidate="txtAesAltEmail" ErrorMessage="Alternate Email must be different from Email / वैकल्पिक ईमेल, ईमेल से भिन्न होना चाहिए" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit" ClientValidationFunction="validateAltEmailDiff" OnServerValidate="cvAesAltEmailDiff_ServerValidate"></asp:CustomValidator>
                <asp:TextBox ID="txtAesAltEmailConfirm" runat="server" MaxLength="150" placeholder="Re-enter email address to confirm / पुष्टि हेतु ईमेल पुनः दर्ज करें" CssClass="address-line field-icon icon-email" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvAesAltEmailConfirm" runat="server" ControlToValidate="txtAesAltEmailConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpAesAltEmailConfirm" runat="server" ControlToValidate="txtAesAltEmailConfirm" ControlToCompare="txtAesAltEmail" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">6. FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (PERMANENT DETAILS) / पत्राचार हेतु, जहाँ परीक्षा सामग्री भेजी जानी है (स्थायी विवरण)</div>
    <table class="form-table">
        <tr>
            <td class="field-label">6.1. NAME TO ES / ES का नाम <span class="required">*</span></td>
            <td>
                <%-- mirrors 4.1 (Name of ES) live in the browser; NON-EDITABLE (set again from 4.1 in the code-behind on every request) --%>
                <asp:TextBox ID="txtCommEsName" runat="server" MaxLength="100" ReadOnly="true" placeholder="Name to ES / ES का नाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommEsName" runat="server" ControlToValidate="txtCommEsName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.2. DESIGNATION / पदनाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCommDesignation" runat="server" MaxLength="100" placeholder="Designation / पदनाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommDesignation" runat="server" ControlToValidate="txtCommDesignation" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.3. EXAM CENTER NAME / परीक्षा केंद्र का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCommOrgName" runat="server" MaxLength="100"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommOrgName" runat="server" ControlToValidate="txtCommOrgName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.4. CONTACT NUMBER / संपर्क नंबर <span class="required">*</span></td>
            <td>
                <%-- prefilled from the venue record (es_phone); NON-EDITABLE; no re-enter box needed --%>
                <asp:TextBox ID="txtCommPhone" runat="server" MaxLength="15" ReadOnly="true" placeholder="Contact Number / संपर्क नंबर" CssClass="field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommPhone" runat="server" ControlToValidate="txtCommPhone" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revCommPhone" runat="server" ControlToValidate="txtCommPhone" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between / अधिकतम 14 अंक, बीच में एक हाइफ़न (-) मान्य" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.5. EMAIL ID / ईमेल आईडी <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCommEmail" runat="server" MaxLength="150" ReadOnly="true" autocomplete="email" placeholder="Email Address / ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommEmail" runat="server" ControlToValidate="txtCommEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revCommEmail" runat="server" ControlToValidate="txtCommEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.6. ADDRESS LINE 1 / पता पंक्ति 1 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCommAddress" runat="server" MaxLength="250" placeholder="Address Line 1 / पता पंक्ति 1" OnTextChanged="txtCommAddress_TextChanged"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommAddress" runat="server" ControlToValidate="txtCommAddress" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.7. ADDRESS LINE 2 / पता पंक्ति 2 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCommAddress2" runat="server" MaxLength="250" placeholder="Address Line 2 / पता पंक्ति 2"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommAddress2" runat="server" ControlToValidate="txtCommAddress2" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.8. PERMANENT LAND MARK / स्थायी लैंडमार्क (प्रमुख स्थल) <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtCommLandmark" runat="server" MaxLength="250" placeholder="Landmark / लैंडमार्क"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvCommLandmark" runat="server" ControlToValidate="txtCommLandmark" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.9. STATUS OF VENUE / स्थल की स्थिति <span class="required">*</span></td>
            <td>
                <asp:DropDownList ID="ddlVenueStatus" runat="server" OnSelectedIndexChanged="ddlVenueStatus_SelectedIndexChanged" onchange="toggleVenueStatusOther();">
                    <asp:ListItem Text="-- Select / चुनें --" Value=""></asp:ListItem>
                    <asp:ListItem Text="NIELIT Regional Center / नाइलिट क्षेत्रीय केंद्र" Value="NIELIT Regional Center"></asp:ListItem>
                    <asp:ListItem Text="Govt. / सरकारी" Value="Govt."></asp:ListItem>
                    <asp:ListItem Text="Semi-Govt. / अर्ध-सरकारी" Value="Semi-Govt."></asp:ListItem>
                    <asp:ListItem Text="Aided / सहायता प्राप्त" Value="Aided"></asp:ListItem>
                    <asp:ListItem Text="Autonomous Body / स्वायत्त निकाय" Value="Autonomous Body"></asp:ListItem>
                    <asp:ListItem Text="Private / निजी" Value="Private"></asp:ListItem>
                    <asp:ListItem Text="Others / अन्य" Value="Others"></asp:ListItem>
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvVenueStatus" runat="server" ControlToValidate="ddlVenueStatus" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <%-- shown only when "Others" is selected (toggled in the browser; the server also sets it on every request) --%>
                <div id="divVenueStatusOther" runat="server" style="display: none;">
                    <asp:TextBox ID="txtVenueStatusOther" runat="server" MaxLength="100" placeholder="Please specify other status of venue / कृपया स्थल की अन्य स्थिति बताएँ"></asp:TextBox>
                    <asp:CustomValidator ID="cvVenueStatusOther" runat="server" ControlToValidate="txtVenueStatusOther" ValidateEmptyText="true" ErrorMessage="Please specify the status of venue / कृपया स्थल की स्थिति बताएँ" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit" ClientValidationFunction="validateVenueStatusOther" OnServerValidate="cvVenueStatusOther_ServerValidate"></asp:CustomValidator>
                </div>
            </td>
        </tr>
        <tr>
            <td class="field-label">6.10. CITY | STATE | DISTRICT | PINCODE / शहर | राज्य | जिला | पिनकोड <span class="required">*</span></td>
            <td>
                <div class="geo-grid">
                <%-- CITY: free text, max length 100. --%>
                <asp:TextBox ID="txtCommCity" runat="server" MaxLength="100" placeholder="City / शहर" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: drop down from USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlCommState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- shown (read-only) INSTEAD of the dropdown when the RC has only ONE state. --%>
                <asp:TextBox ID="txtCommStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: drop down from USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlCommDistrict" runat="server" CssClass="geo4" AutoPostBack="true" OnSelectedIndexChanged="ddlCommDistrict_SelectedIndexChanged"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtCommPincode" runat="server" MaxLength="6" placeholder="Pincode / पिनकोड" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                </div>
                <div>
                    <asp:RequiredFieldValidator ID="rfvCommCity" runat="server" ControlToValidate="txtCommCity" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvCommState" runat="server" ControlToValidate="ddlCommState" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvCommDistrict" runat="server" ControlToValidate="ddlCommDistrict" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvCommPincode" runat="server" ControlToValidate="txtCommPincode" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revCommPincode" runat="server" ControlToValidate="txtCommPincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits / पिनकोड ठीक 6 अंकों का होना चाहिए" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
    </table>

    <div class="form-section-header">7. DETAILS OF VENUE WHERE THE EXAMINATION WOULD BE HELD (PERMANENT DETAILS) / उस स्थल का विवरण जहाँ परीक्षा आयोजित की जाएगी (स्थायी विवरण)</div>
    <table class="form-table">
        <tr>
            <td class="field-label same-as-row">SAME AS SECTION 6 / खंड 6 के समान</td>
            <td class="same-as-row">
                <%-- Ticked by default (section 7 = locked copy of section 6). Untick it to edit section 7. Ticking it copies all fields of section 6 into section 7 and makes them non-editable. --%>
                <asp:CheckBox ID="chkSameAsComm" runat="server" Checked="true" AutoPostBack="true" CausesValidation="false"
                    OnCheckedChanged="chkSameAsComm_CheckedChanged"
                    Text=" VENUE NAME AND ADDRESS IS THE SAME AS THE COMMUNICATION ADDRESS GIVEN IN SECTION 6 (COPY ALL DETAILS) / स्थल का नाम और पता खंड 6 में दिए गए संचार पते के समान है (सभी विवरण कॉपी करें)" />
            </td>
        </tr>
        <tr>
            <td class="field-label">7.1. NAME OF CONTACT PERSON / संपर्क व्यक्ति का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenueEsName" runat="server" MaxLength="100" placeholder="Name of Contact Person / संपर्क व्यक्ति का नाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueEsName" runat="server" ControlToValidate="txtVenueEsName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.2. DESIGNATION / पदनाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenueDesignation" runat="server" MaxLength="100" placeholder="Designation / पदनाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueDesignation" runat="server" ControlToValidate="txtVenueDesignation" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.3. EXAM CENTER NAME / परीक्षा केंद्र का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenueOrgName" runat="server" MaxLength="100"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueOrgName" runat="server" ControlToValidate="txtVenueOrgName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.4. CONTACT NUMBER / संपर्क नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenuePhone" runat="server" MaxLength="15" placeholder="Contact Number / संपर्क नंबर" CssClass="field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenuePhone" runat="server" ControlToValidate="txtVenuePhone" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revVenuePhone" runat="server" ControlToValidate="txtVenuePhone" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between / अधिकतम 14 अंक, बीच में एक हाइफ़न (-) मान्य" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtVenuePhoneConfirm" runat="server" MaxLength="15" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenuePhoneConfirm" runat="server" ControlToValidate="txtVenuePhoneConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpVenuePhoneConfirm" runat="server" ControlToValidate="txtVenuePhoneConfirm" ControlToCompare="txtVenuePhone" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.5. EMAIL ID / ईमेल आईडी <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenueEmail" runat="server" MaxLength="150" autocomplete="email" placeholder="Email Address / ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueEmail" runat="server" ControlToValidate="txtVenueEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revVenueEmail" runat="server" ControlToValidate="txtVenueEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtVenueEmailConfirm" runat="server" MaxLength="150" placeholder="Re-enter email address to confirm / पुष्टि हेतु ईमेल पुनः दर्ज करें" CssClass="address-line field-icon icon-email" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueEmailConfirm" runat="server" ControlToValidate="txtVenueEmailConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpVenueEmailConfirm" runat="server" ControlToValidate="txtVenueEmailConfirm" ControlToCompare="txtVenueEmail" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.6. ADDRESS LINE 1 / पता पंक्ति 1 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenueAddress" runat="server" MaxLength="250" placeholder="Address Line 1 / पता पंक्ति 1"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueAddress" runat="server" ControlToValidate="txtVenueAddress" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.7. ADDRESS LINE 2 / पता पंक्ति 2 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenueAddress2" runat="server" MaxLength="250" placeholder="Address Line 2 / पता पंक्ति 2"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueAddress2" runat="server" ControlToValidate="txtVenueAddress2" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.8. PERMANENT LAND MARK / स्थायी लैंडमार्क (प्रमुख स्थल) <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtVenueLandmark" runat="server" MaxLength="250" placeholder="Landmark / लैंडमार्क"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvVenueLandmark" runat="server" ControlToValidate="txtVenueLandmark" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">7.9. CITY | STATE | DISTRICT | PINCODE / शहर | राज्य | जिला | पिनकोड <span class="required">*</span></td>
            <td>
                <div class="geo-grid">
                <%-- CITY: free text, max length 100. --%>
                <asp:TextBox ID="txtVenueCity" runat="server" MaxLength="100" placeholder="City / शहर" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: drop down from USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlVenueState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- shown (read-only) INSTEAD of the dropdown when the RC has only ONE state. --%>
                <asp:TextBox ID="txtVenueStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: drop down from USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlVenueDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtVenuePincode" runat="server" MaxLength="6" placeholder="Pincode / पिनकोड" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                </div>
                <div>
                    <asp:RequiredFieldValidator ID="rfvVenueCity" runat="server" ControlToValidate="txtVenueCity" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvVenueState" runat="server" ControlToValidate="ddlVenueState" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvVenueDistrict" runat="server" ControlToValidate="ddlVenueDistrict" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvVenuePincode" runat="server" ControlToValidate="txtVenuePincode" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revVenuePincode" runat="server" ControlToValidate="txtVenuePincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits / पिनकोड ठीक 6 अंकों का होना चाहिए" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
    </table>

    <div class="form-section-header">8. DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS / जिला मजिस्ट्रेट का विवरण, जिनके अधिकार क्षेत्र में परीक्षा स्थल आता है</div>
    <table class="form-table">
        <tr>
            <td class="field-label">8.1. NAME OF DISTRICT MAGISTRATE / जिला मजिस्ट्रेट का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmName" runat="server" MaxLength="100" placeholder="Name of District Magistrate / जिला मजिस्ट्रेट का नाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmName" runat="server" ControlToValidate="txtDmName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">8.2. CONTACT NUMBER / संपर्क नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmContact" runat="server" MaxLength="15" placeholder="Contact Number / संपर्क नंबर" CssClass="field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmContact" runat="server" ControlToValidate="txtDmContact" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revDmContact" runat="server" ControlToValidate="txtDmContact" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between / अधिकतम 14 अंक, बीच में एक हाइफ़न (-) मान्य" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtDmContactConfirm" runat="server" MaxLength="15" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmContactConfirm" runat="server" ControlToValidate="txtDmContactConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpDmContactConfirm" runat="server" ControlToValidate="txtDmContactConfirm" ControlToCompare="txtDmContact" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">8.3. EMAIL ID / ईमेल आईडी <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmEmail" runat="server" MaxLength="150" autocomplete="email" placeholder="Email Address / ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmEmail" runat="server" ControlToValidate="txtDmEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revDmEmail" runat="server" ControlToValidate="txtDmEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtDmEmailConfirm" runat="server" MaxLength="150" placeholder="Re-enter email address to confirm / पुष्टि हेतु ईमेल पुनः दर्ज करें" CssClass="address-line field-icon icon-email" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmEmailConfirm" runat="server" ControlToValidate="txtDmEmailConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpDmEmailConfirm" runat="server" ControlToValidate="txtDmEmailConfirm" ControlToCompare="txtDmEmail" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">8.4. ADDRESS LINE 1 / पता पंक्ति 1 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmOfficeAddress" runat="server" MaxLength="250" placeholder="Address Line 1 / पता पंक्ति 1"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmOfficeAddress" runat="server" ControlToValidate="txtDmOfficeAddress" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">8.5. ADDRESS LINE 2 / पता पंक्ति 2 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtDmAddress2" runat="server" MaxLength="250" placeholder="Address Line 2 / पता पंक्ति 2"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvDmAddress2" runat="server" ControlToValidate="txtDmAddress2" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">8.6. CITY | STATE | DISTRICT | PINCODE / शहर | राज्य | जिला | पिनकोड <span class="required">*</span></td>
            <td>
                <div class="geo-grid">
                <%-- CITY: free text, max length 100. --%>
                <asp:TextBox ID="txtDmCity" runat="server" MaxLength="100" placeholder="City / शहर" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: drop down from USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlDmState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- shown (read-only) INSTEAD of the dropdown when the RC has only ONE state. --%>
                <asp:TextBox ID="txtDmStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: drop down from USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlDmDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtDmPincode" runat="server" MaxLength="6" placeholder="Pincode / पिनकोड" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                </div>
                <div>
                    <asp:RequiredFieldValidator ID="rfvDmCity" runat="server" ControlToValidate="txtDmCity" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvDmState" runat="server" ControlToValidate="ddlDmState" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvDmDistrict" runat="server" ControlToValidate="ddlDmDistrict" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvDmPincode" runat="server" ControlToValidate="txtDmPincode" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revDmPincode" runat="server" ControlToValidate="txtDmPincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits / पिनकोड ठीक 6 अंकों का होना चाहिए" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
    </table>

    <div class="form-section-header">9. DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS / निकटतम पुलिस थाने का विवरण, जिसके अधिकार क्षेत्र में परीक्षा स्थल आता है</div>
    <table class="form-table">
        <tr>
            <td class="field-label">9.1. NAME OF CONTACT PERSON / संपर्क व्यक्ति का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceName" runat="server" MaxLength="100" placeholder="Name of Contact Person / संपर्क व्यक्ति का नाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceName" runat="server" ControlToValidate="txtPoliceName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">9.2. CONTACT NUMBER / संपर्क नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceContact" runat="server" MaxLength="15" placeholder="Contact Number / संपर्क नंबर" CssClass="field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceContact" runat="server" ControlToValidate="txtPoliceContact" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revPoliceContact" runat="server" ControlToValidate="txtPoliceContact" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between / अधिकतम 14 अंक, बीच में एक हाइफ़न (-) मान्य" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtPoliceContactConfirm" runat="server" MaxLength="15" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceContactConfirm" runat="server" ControlToValidate="txtPoliceContactConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpPoliceContactConfirm" runat="server" ControlToValidate="txtPoliceContactConfirm" ControlToCompare="txtPoliceContact" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">9.3. EMAIL ID / ईमेल आईडी <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceEmail" runat="server" MaxLength="150" autocomplete="email" placeholder="Email Address / ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceEmail" runat="server" ControlToValidate="txtPoliceEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revPoliceEmail" runat="server" ControlToValidate="txtPoliceEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtPoliceEmailConfirm" runat="server" MaxLength="150" placeholder="Re-enter email address to confirm / पुष्टि हेतु ईमेल पुनः दर्ज करें" CssClass="address-line field-icon icon-email" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceEmailConfirm" runat="server" ControlToValidate="txtPoliceEmailConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpPoliceEmailConfirm" runat="server" ControlToValidate="txtPoliceEmailConfirm" ControlToCompare="txtPoliceEmail" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">9.4. ADDRESS LINE 1 / पता पंक्ति 1 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceAddress" runat="server" MaxLength="250" placeholder="Address Line 1 / पता पंक्ति 1"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceAddress" runat="server" ControlToValidate="txtPoliceAddress" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">9.5. ADDRESS LINE 2 / पता पंक्ति 2 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPoliceAddress2" runat="server" MaxLength="250" placeholder="Address Line 2 / पता पंक्ति 2"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPoliceAddress2" runat="server" ControlToValidate="txtPoliceAddress2" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">9.6. CITY | STATE | DISTRICT | PINCODE / शहर | राज्य | जिला | पिनकोड <span class="required">*</span></td>
            <td>
                <div class="geo-grid">
                <%-- CITY: free text, max length 100. --%>
                <asp:TextBox ID="txtPoliceCity" runat="server" MaxLength="100" placeholder="City / शहर" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: drop down from USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlPoliceState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- shown (read-only) INSTEAD of the dropdown when the RC has only ONE state. --%>
                <asp:TextBox ID="txtPoliceStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: drop down from USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlPoliceDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtPolicePincode" runat="server" MaxLength="6" placeholder="Pincode / पिनकोड" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                </div>
                <div>
                    <asp:RequiredFieldValidator ID="rfvPoliceCity" runat="server" ControlToValidate="txtPoliceCity" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvPoliceState" runat="server" ControlToValidate="ddlPoliceState" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvPoliceDistrict" runat="server" ControlToValidate="ddlPoliceDistrict" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvPolicePincode" runat="server" ControlToValidate="txtPolicePincode" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revPolicePincode" runat="server" ControlToValidate="txtPolicePincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits / पिनकोड ठीक 6 अंकों का होना चाहिए" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
    </table>

    <div class="form-section-header">10. DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS / निकटतम डाकघर का विवरण, जिसके अधिकार क्षेत्र में परीक्षा स्थल आता है</div>
    <table class="form-table">
        <tr>
            <td class="field-label">10.1. NAME OF CONTACT PERSON / संपर्क व्यक्ति का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopName" runat="server" MaxLength="100" placeholder="Name of Contact Person / संपर्क व्यक्ति का नाम"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopName" runat="server" ControlToValidate="txtTopName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">10.2. BOOKING OFFICE / बुकिंग कार्यालय <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtPostOfficeBooking" runat="server" MaxLength="300"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPostOfficeBooking" runat="server" ControlToValidate="txtPostOfficeBooking" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">10.3. CONTACT NUMBER / संपर्क नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopMobile" runat="server" MaxLength="15" placeholder="Contact Number / संपर्क नंबर" CssClass="field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopMobile" runat="server" ControlToValidate="txtTopMobile" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTopMobile" runat="server" ControlToValidate="txtTopMobile" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between / अधिकतम 14 अंक, बीच में एक हाइफ़न (-) मान्य" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtTopMobileConfirm" runat="server" MaxLength="15" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-phone" onkeyup="keepPhone(this);" onchange="keepPhone(this);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopMobileConfirm" runat="server" ControlToValidate="txtTopMobileConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpTopMobileConfirm" runat="server" ControlToValidate="txtTopMobileConfirm" ControlToCompare="txtTopMobile" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">10.4. TELEPHONE NO. (LANDLINE) / टेलीफोन नंबर (लैंडलाइन) <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtLandlineNo" runat="server" MaxLength="15" placeholder="Telephone Number / टेलीफोन नंबर" CssClass="field-icon icon-landline" onkeyup="keepPhone(this);" onchange="keepPhone(this);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvLandlineNo" runat="server" ControlToValidate="txtLandlineNo" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revLandlineNo" runat="server" ControlToValidate="txtLandlineNo" ValidationExpression="^(?=[0-9-]{1,15}$)(?=(?:[^0-9]*[0-9]){1,14}[^0-9]*$)[0-9]+(?:-[0-9]+)?$" ErrorMessage="Max 14 digits, one hyphen (-) allowed in between / अधिकतम 14 अंक, बीच में एक हाइफ़न (-) मान्य" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtLandlineNoConfirm" runat="server" MaxLength="15" placeholder="Re-enter number to confirm / पुष्टि हेतु नंबर पुनः दर्ज करें" CssClass="address-line field-icon icon-landline" onkeyup="keepPhone(this);" onchange="keepPhone(this);" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvLandlineNoConfirm" runat="server" ControlToValidate="txtLandlineNoConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpLandlineNoConfirm" runat="server" ControlToValidate="txtLandlineNoConfirm" ControlToCompare="txtLandlineNo" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">10.5. EMAIL ID / ईमेल आईडी <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopEmail" runat="server" MaxLength="150" autocomplete="email" placeholder="Email Address / ईमेल पता" CssClass="field-icon icon-email"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopEmail" runat="server" ControlToValidate="txtTopEmail" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revTopEmail" runat="server" ControlToValidate="txtTopEmail" ValidationExpression="^(?=\S+$)(?=.*@)(?=.*\.)[^\s.@]\S*[^\s.@]$" ErrorMessage="Enter valid email / मान्य ईमेल दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                <asp:TextBox ID="txtTopEmailConfirm" runat="server" MaxLength="150" placeholder="Re-enter email address to confirm / पुष्टि हेतु ईमेल पुनः दर्ज करें" CssClass="address-line field-icon icon-email" onpaste="return false;" ondrop="return false;" autocomplete="off"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopEmailConfirm" runat="server" ControlToValidate="txtTopEmailConfirm" ErrorMessage="Please re-enter to confirm / कृपया पुष्टि हेतु पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:CompareValidator ID="cmpTopEmailConfirm" runat="server" ControlToValidate="txtTopEmailConfirm" ControlToCompare="txtTopEmail" Operator="Equal" Type="String" ErrorMessage="Does not match - please re-enter / मेल नहीं खाता - कृपया पुनः दर्ज करें" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:CompareValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">10.6. ADDRESS LINE 1 / पता पंक्ति 1 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopAddress" runat="server" MaxLength="250" placeholder="Address Line 1 / पता पंक्ति 1"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopAddress" runat="server" ControlToValidate="txtTopAddress" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">10.7. ADDRESS LINE 2 / पता पंक्ति 2 <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtTopAddress2" runat="server" MaxLength="250" placeholder="Address Line 2 / पता पंक्ति 2"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvTopAddress2" runat="server" ControlToValidate="txtTopAddress2" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">10.8. CITY | STATE | DISTRICT | PINCODE / शहर | राज्य | जिला | पिनकोड <span class="required">*</span></td>
            <td>
                <div class="geo-grid">
                <%-- CITY: free text, max length 100. --%>
                <asp:TextBox ID="txtTopCity" runat="server" MaxLength="100" placeholder="City / शहर" CssClass="geo4 field-icon icon-city"></asp:TextBox>
                <%-- STATE: drop down from USP_GetStatesByCourseRc. Changing it reloads the DISTRICT list. --%>
                <asp:DropDownList ID="ddlTopState" runat="server" CssClass="geo4" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
                </asp:DropDownList>
                <%-- shown (read-only) INSTEAD of the dropdown when the RC has only ONE state. --%>
                <asp:TextBox ID="txtTopStateFixed" runat="server" ReadOnly="true" Visible="false" CssClass="geo4 field-icon icon-state"></asp:TextBox>
                <%-- DISTRICT: drop down from USP_GetDistrictsByState (depends on the selected STATE). --%>
                <asp:DropDownList ID="ddlTopDistrict" runat="server" CssClass="geo4"></asp:DropDownList>
                <%-- PINCODE: numeric only, exactly 6 digits. --%>
                <asp:TextBox ID="txtTopPincode" runat="server" MaxLength="6" placeholder="Pincode / पिनकोड" CssClass="geo4 field-icon icon-pincode"
                    onkeyup="keepDigitsOnly(this, 6);" onchange="keepDigitsOnly(this, 6);"></asp:TextBox>
                </div>
                <div>
                    <asp:RequiredFieldValidator ID="rfvTopCity" runat="server" ControlToValidate="txtTopCity" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvTopState" runat="server" ControlToValidate="ddlTopState" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvTopDistrict" runat="server" ControlToValidate="ddlTopDistrict" InitialValue="" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RequiredFieldValidator ID="rfvTopPincode" runat="server" ControlToValidate="txtTopPincode" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revTopPincode" runat="server" ControlToValidate="txtTopPincode" ValidationExpression="^\d{6}$" ErrorMessage="Pincode must be exactly 6 digits / पिनकोड ठीक 6 अंकों का होना चाहिए" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
                </div>
            </td>
        </tr>
    </table>

<div class="form-section-header">11. NOTE / नोट</div>
<table class="form-table">
        <tr>
        <td style="padding: 12px; line-height: 1.4; background-color: #fffde7; text-transform: uppercase;">
            IN CASE WHERE THE EXAMINATION SUPERINTENDENT <b>DOES NOT BELONG TO THE SAME ORGANIZATION / INSTITUTE,</b> 
                WHERE EXAMINATION ARE TO BE CONDUCTED, THEN A PERMISSION LETTER OR A NO OBJECTION CERTIFICATE (NOC) 
            MUST BE OBTAINED FROM THE COMPETENT AUTHORITY OF THE ORGANIZATION / INSTITUTE WHERE EXAMINATION 
            WILL BE SCHEDULED.
            IN THAT CASE, ADVANCE AMOUNT AND FINAL SETTLEMENT SHALL BE DONE WITH BANK DETAILS OF EXAM. 
            SUPERINTENDENT WHOSE BANK DETAILS ARE TO BE MENTIONED AT POINT 12. HOWEVER PAYMENT IN 
            RESPECT OF CENTRE CHARGES WILL BE SETTLED IN FAVOR OF EXAM. CENTRE ACCOUNT ONLY AND THEREFORE 
            BANK DETAILS OF EXAM. CENTRE IS TO BE FURNISHED IN CLAIM FORM WHILE SUBMITTING THE FINAL CLAIM 
            AFTER CONDUCT OF THE EXAMINATION.
            <br /><br />
            <span style="text-transform: none;">जिन मामलों में परीक्षा अधीक्षक उसी संगठन / संस्थान से संबंधित नहीं है जहाँ परीक्षा आयोजित की जानी है, वहाँ परीक्षा जिस संगठन / संस्थान में निर्धारित है, उसके सक्षम प्राधिकारी से अनुमति पत्र या अनापत्ति प्रमाणपत्र (NOC) प्राप्त करना अनिवार्य है। ऐसी स्थिति में अग्रिम राशि और अंतिम भुगतान परीक्षा अधीक्षक के बैंक विवरण पर किया जाएगा, जिनका विवरण बिंदु 12 में दिया जाना है। हालांकि, केंद्र शुल्क का भुगतान केवल परीक्षा केंद्र के खाते में ही किया जाएगा, इसलिए परीक्षा के आयोजन के बाद अंतिम दावा प्रस्तुत करते समय दावा प्रपत्र में परीक्षा केंद्र का बैंक विवरण देना होगा।</span>
            </td>
        </tr>
    </table>

    <div class="form-section-header">12. PROVIDE COMPLETE DETAILS FOR ELECTRONIC TRANSFER OF FUND (CORE BANKING SYSTEM) ALONG WITH A COPY OF CANCELLED CHEQUE OR COPY OF PASSBOOK OF EXAMINATION SUPERINTENDENT (ES). / इलेक्ट्रॉनिक फंड ट्रांसफर (कोर बैंकिंग सिस्टम) का पूरा विवरण दें, साथ में परीक्षा अधीक्षक (ES) के रद्द किए गए चेक या पासबुक की प्रति संलग्न करें।</div>
    <table class="form-table">
        <tr>
            <td class="field-label">12.1. NAME OF A/C HOLDER / खाताधारक का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAcHolderName" runat="server" MaxLength="200"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankAcHolderName" runat="server" ControlToValidate="txtBankAcHolderName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">12.2. PAN CARD NUMBER / पैन कार्ड नंबर <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankPanNumber" runat="server" MaxLength="10" Style="text-transform: uppercase;" onkeyup="keepAlphaNumeric(this, 10);" onchange="keepAlphaNumeric(this, 10);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvPanRequired" runat="server" ControlToValidate="txtBankPanNumber" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revPan" runat="server" ControlToValidate="txtBankPanNumber" ValidationExpression="^[A-Z]{5}[0-9]{4}[A-Z]{1}$" ErrorMessage="Enter Valid PAN Card Number(e.g. AAAAA0000A) / मान्य पैन कार्ड नंबर दर्ज करें (जैसे AAAAA0000A)" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">12.3. ACCOUNT TYPE (SB/CURRENT) / खाते का प्रकार (बचत/चालू) <span class="required">*</span></td>
            <td>
                <asp:DropDownList ID="ddlAccountType" runat="server">
                    <asp:ListItem Text="-- Select / चुनें --" Value=""></asp:ListItem>
                    <asp:ListItem Text="SB / बचत" Value="SB"></asp:ListItem>
                    <asp:ListItem Text="CURRENT / चालू" Value="CURRENT"></asp:ListItem>
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="rfvAccountType" runat="server" ControlToValidate="ddlAccountType" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">12.4. ACCOUNT NUMBER / खाता संख्या <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankAccountNumber" runat="server" MaxLength="30"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankAccountNumber" runat="server" ControlToValidate="txtBankAccountNumber" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">12.5. NAME OF THE BANK / बैंक का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankName" runat="server" MaxLength="150"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankName" runat="server" ControlToValidate="txtBankName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">12.6. BRANCH NAME / शाखा का नाम <span class="required">*</span></td>
            <td>
                <asp:TextBox ID="txtBankBranchName" runat="server" MaxLength="200"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvBankBranchName" runat="server" ControlToValidate="txtBankBranchName" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
        </tr>
        <tr>
            <td class="field-label">12.7. IFSC CODE / आईएफएससी कोड <span class="required">*</span></td>
            <td>
                <%-- IFSC (Indian Financial System Code) in India is exactly 11 characters long. --%>
                <asp:TextBox ID="txtBankIfscCode" runat="server" MaxLength="11" Style="text-transform: uppercase;" onkeyup="keepAlphaNumeric(this, 11);" onchange="keepAlphaNumeric(this, 11);"></asp:TextBox>
                <asp:RequiredFieldValidator ID="rfvIfscRequired" runat="server" ControlToValidate="txtBankIfscCode" ErrorMessage="Required / आवश्यक" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revIfsc" runat="server" ControlToValidate="txtBankIfscCode" ValidationExpression="^[A-Z]{4}0[A-Z0-9]{6}$" ErrorMessage="Enter Valid IFSC Code (exactly 11 characters) / मान्य IFSC कोड दर्ज करें (ठीक 11 अक्षर)" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RegularExpressionValidator>
            </td>
        </tr>
    </table>

    <div class="form-section-header">13. MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY) / प्रतिदिन समायोजित किए जा सकने वाले अभ्यर्थियों की अधिकतम संख्या (सत्रवार अनिवार्य)</div>
    
    <table class="cap-table">
        <tr>
            <th>MAXIMUM CAPACITY / अधिकतम क्षमता</th>
            <th>FN (CANDIDATES) / पूर्वाह्न (FN) (अभ्यर्थी)</th>
            <th>AN (CANDIDATES) / अपराह्न (AN) (अभ्यर्थी)</th>
        </tr>
        <tr>
            <td>
                <%-- ONLY this box is typed by the user --%>
                <asp:TextBox ID="txtMaxCapacity" runat="server" MaxLength="4" placeholder="Max. Capacity / अधिकतम क्षमता"
                    onkeyup="mirrorCapacity(this);" onchange="mirrorCapacity(this);"></asp:TextBox>
                <br />
                <asp:RequiredFieldValidator ID="rfvMaxCapacity" runat="server" ControlToValidate="txtMaxCapacity"
                    ErrorMessage="MAXIMUM CAPACITY IS REQUIRED / अधिकतम क्षमता आवश्यक है" ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"></asp:RequiredFieldValidator>
            </td>
            <td>
                <%-- shown only: same value as Maximum Capacity (server also re-sets it, the browser value is never trusted) --%>
                <asp:TextBox ID="txtFnCandidates" runat="server" MaxLength="4" ReadOnly="true" CssClass="cap-readonly" TabIndex="-1"></asp:TextBox>
            </td>
            <td>
                <asp:TextBox ID="txtAnCandidates" runat="server" MaxLength="4" ReadOnly="true" CssClass="cap-readonly" TabIndex="-1"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div class="form-section-header">14. UNDERTAKING / वचनपत्र</div>
    <table class="form-table">
        <tr>
            <td colspan="2" style="padding: 12px; line-height: 1.7;">
                <%-- BOTH checkboxes MUST be ticked (checked on the browser and again on the server). --%>
                <asp:CheckBox ID="chkUndertaking1" runat="server"
                    Text=" I DO NOT HAVE ANY PERSONAL INTEREST IN ANY INSTITUTE(S) OR STUDENT(S) CONNECTED WITH NIELIT EXAMINATIONS TO BE HELD IN THE CURRENT EXAMINATION CYCLE. IN THE EVENT OF HAVING ANY PERSONAL INTEREST, IN ANY INSTITUTE(S) OR STUDENT(S), CONNECTED WITH THE EXAMINATION, I SHALL INFORM NIELIT AND FORTHWITH NOT SERVE WITH THE SAID EXAMINATION. / वर्तमान परीक्षा चक्र में आयोजित होने वाली नाइलिट परीक्षाओं से जुड़े किसी भी संस्थान या छात्र में मेरी कोई व्यक्तिगत रुचि नहीं है। परीक्षा से जुड़े किसी भी संस्थान या छात्र में व्यक्तिगत रुचि होने की स्थिति में, मैं नाइलिट को सूचित करूँगा/करूँगी और तुरंत उक्त परीक्षा में सेवा नहीं दूँगा/दूँगी।" />
                <br />
                <br />
                <asp:CheckBox ID="chkUndertaking2" runat="server"
                    Text=" IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND. / यदि मेरे संस्थान में थ्योरी परीक्षा के संचालन हेतु SOP में बताए गए किसी भी प्रकार के अनुचित साधनों की घटना होती है, तो SOP में वर्णित दंड संस्थान पर लगाया जा सकता है। साथ ही, यदि परीक्षा केंद्र का कोई भी स्टाफ परीक्षा के दौरान प्रत्यक्ष/अप्रत्यक्ष रूप से परीक्षा केंद्र पर किसी कदाचार/अनियमितता में संलिप्त पाया जाता है, तो मैं वचन देता/देती हूँ कि मैं पूरी अग्रिम राशि वापस कर दूँगा/दूँगी और नाइलिट द्वारा तय किया गया दंड बिना किसी चूक के स्वीकार करूँगा/करूँगी। नाइलिट को देश के कानून के तहत उचित कार्रवाई शुरू करने का पूर्ण अधिकार होगा।" />
                <br />
                <br />
                <asp:CustomValidator ID="cvUndertaking" runat="server"
                    ErrorMessage="Please accept both Undertaking points / कृपया वचनपत्र के दोनों बिंदु स्वीकार करें"
                    ForeColor="Red" Display="Dynamic" ValidationGroup="vgSubmit"
                    ClientValidationFunction="validateUndertaking"
                    OnServerValidate="cvUndertaking_ServerValidate"></asp:CustomValidator>
            </td>
        </tr>

        <%-- SIGNATURE, NAME, PLACE, DATE below are NON-MANDATORY (Note point 1). --%>

        <tr>
            <td class="field-label">SIGNATURE / हस्ताक्षर</td>
            <td>
                <span style="font-size: 12px; color: #555;"></span>
                <%-- NON-EDITABLE: the signature is put by hand on the printed PDF --%>
                <asp:TextBox ID="TextBox1" runat="server" MaxLength="200" CssClass="tall-input" ReadOnly="true" TabIndex="-1"></asp:TextBox>
            </td>
        </tr>

        <tr>
            <td class="field-label">NAME / नाम</td>
            <td>
                <asp:TextBox ID="txtUndertakingName" runat="server" MaxLength="200"></asp:TextBox>
            </td>
        </tr>

        <tr>
            <td class="field-label">PLACE / स्थान</td>
            <td>
                <asp:TextBox ID="txtUndertakingPlace" runat="server" MaxLength="100"></asp:TextBox>
            </td>
        </tr>

        <tr>
            <td class="field-label">DATE / दिनांक</td>
            <td>
                <asp:TextBox ID="txtUndertakingDate" runat="server" MaxLength="100" placeholder="dd/mm/yyyy / दिन/माह/वर्ष" OnTextChanged="txtUndertakingDate_TextChanged"></asp:TextBox>
            </td>
        </tr>
    </table>

    <div style="text-align: center;">
        <%-- Button text: "Submit & Generate PDF" the first time; "Re-Submit & Generate PDF" once the form was submitted before (set in code-behind). --%>
        <asp:Button ID="btnSubmit" runat="server" Text="Submit &amp; Generate PDF / जमा करें और PDF बनाएँ" CssClass="btn-submit"
            ValidationGroup="vgSubmit" OnClick="btnSubmit_Click" />
        <asp:Button ID="btnClear" runat="server" Text="Clear Form / प्रपत्र साफ़ करें" CssClass="btn-submit"
            Style="background-color: #888;" CausesValidation="false" OnClick="btnClear_Click" />
    </div>

    <script type="text/javascript">
        function validateUndertaking(sender, args) {
            args.IsValid = document.getElementById('<%= chkUndertaking1.ClientID %>').checked
                && document.getElementById('<%= chkUndertaking2.ClientID %>').checked;
        }

        function validateAltEmailDiff(sender, args) {
            var emailId = (sender.controltovalidate || '').indexOf('txtAesAltEmail') > -1 ? '<%= txtAesEmail.ClientID %>' : '<%= txtTelEmail.ClientID %>';
            var email = document.getElementById(emailId).value.replace(/^\s+|\s+$/g, '').toLowerCase();
            var alt = (args.Value || '').replace(/^\s+|\s+$/g, '').toLowerCase();
            args.IsValid = (alt === '' || alt !== email);
        }

        (function () {
            var chk = document.getElementById('<%= chkSameAsComm.ClientID %>');
            var pairs = [
                ['<%= txtCommOrgName.ClientID %>', '<%= txtVenueOrgName.ClientID %>'],
                ['<%= txtCommAddress.ClientID %>', '<%= txtVenueAddress.ClientID %>'],
                ['<%= txtCommAddress2.ClientID %>', '<%= txtVenueAddress2.ClientID %>'],
                ['<%= txtCommLandmark.ClientID %>', '<%= txtVenueLandmark.ClientID %>'],
                ['<%= txtCommCity.ClientID %>', '<%= txtVenueCity.ClientID %>'],
                ['<%= txtCommPincode.ClientID %>', '<%= txtVenuePincode.ClientID %>'],
                ['<%= txtCommEsName.ClientID %>', '<%= txtVenueEsName.ClientID %>'],
                ['<%= txtCommDesignation.ClientID %>', '<%= txtVenueDesignation.ClientID %>'],
                ['<%= txtCommPhone.ClientID %>', '<%= txtVenuePhone.ClientID %>'],
                ['<%= txtCommPhone.ClientID %>', '<%= txtVenuePhoneConfirm.ClientID %>'],
                ['<%= txtCommEmail.ClientID %>', '<%= txtVenueEmail.ClientID %>'],
                ['<%= txtCommEmail.ClientID %>', '<%= txtVenueEmailConfirm.ClientID %>']
            ];
            function hook(srcId, dstId) {
                var src = document.getElementById(srcId), dst = document.getElementById(dstId);
                if (!src || !dst) return;
                var copy = function () {
                    if (chk && chk.checked) { dst.value = src.value; updateFieldSymbol(dst); }
                };
                src.addEventListener('input', copy);
                src.addEventListener('keyup', copy);
                src.addEventListener('change', copy);
            }
            for (var i = 0; i < pairs.length; i++) hook(pairs[i][0], pairs[i][1]);
        })();
    </script>

    <script type="text/javascript">
        (function () {
            var src = document.getElementById('<%= txtEsName.ClientID %>');
            var dst = document.getElementById('<%= txtCommEsName.ClientID %>');
            if (!src || !dst) return;
            var copy = function () {
                dst.value = src.value;
                if (typeof updateFieldSymbol === 'function') updateFieldSymbol(dst);
                var chk = document.getElementById('<%= chkSameAsComm.ClientID %>');
                var v = document.getElementById('<%= txtVenueEsName.ClientID %>');
                if (chk && chk.checked && v) v.value = dst.value;
            };
            src.addEventListener('input', copy);
            src.addEventListener('keyup', copy);
            src.addEventListener('change', copy);
            copy();
        })();

        function toggleVenueStatusOther() {
            var ddl = document.getElementById('<%= ddlVenueStatus.ClientID %>');
            var box = document.getElementById('<%= divVenueStatusOther.ClientID %>');
            if (!ddl || !box) return;
            var others = ddl.value === 'Others';
            box.style.display = others ? 'block' : 'none';
            if (!others) { var t = document.getElementById('<%= txtVenueStatusOther.ClientID %>'); if (t) t.value = ''; }
        }
        function validateVenueStatusOther(sender, args) {
            var ddl = document.getElementById('<%= ddlVenueStatus.ClientID %>');
            args.IsValid = !(ddl && ddl.value === 'Others') || (args.Value || '').replace(/^\s+|\s+$/g, '') !== '';
        }
        toggleVenueStatusOther();
    </script>

    <script type="text/javascript">
        (function () {
            var confirmIds = [
                '<%= txtTelAltEmailConfirm.ClientID %>',
                '<%= txtVenueEmailConfirm.ClientID %>',
                '<%= txtDmEmailConfirm.ClientID %>',
                '<%= txtPoliceEmailConfirm.ClientID %>',
                '<%= txtTopEmailConfirm.ClientID %>',
                '<%= txtAesEmailConfirm.ClientID %>',
                '<%= txtAesAltEmailConfirm.ClientID %>'
            ];
            function isFill(e) {
                if (e.inputType === 'insertReplacementText') return true;
                return (typeof InputEvent !== 'undefined') && !(e instanceof InputEvent);        // browser autofill = plain 'input' event
            }
            function guard(el) {
                el.setAttribute('autocomplete', 'off');
                el.addEventListener('input', function (e) {
                    if (isFill(e)) { el.value = ''; if (typeof updateFieldSymbol === 'function') updateFieldSymbol(el); }
                });
            }
            for (var i = 0; i < confirmIds.length; i++) {
                var el = document.getElementById(confirmIds[i]);
                if (el) guard(el);
            }
        })();
    </script>

    <%-- NEW (30-Nov-2026): "Submit & Generate PDF" / "Re-Submit & Generate PDF" - when a mandatory field is missing, the page now
         scrolls (smoothly) to the FIRST missing / invalid field and puts the cursor in it, so the user does not have to scroll up
         and search for it. Only client-side script added; no existing code, validator or server logic was changed. --%>
    <script type="text/javascript">
        (function () {
            function isShown(el) {
                return !!(el && (el.offsetWidth || el.offsetHeight || (el.getClientRects && el.getClientRects().length)));
            }
            function targetOf(v) {
                var el = v.controltovalidate ? document.getElementById(v.controltovalidate) : null;
                if (!el && v.id === '<%= cvUndertaking.ClientID %>') el = document.getElementById('<%= chkUndertaking1.ClientID %>');
                return el;
            }
            function goToFirstInvalid(group) {
                if (typeof Page_Validators === 'undefined') return;
                var first = null;
                for (var i = 0; i < Page_Validators.length; i++) {
                    var v = Page_Validators[i];
                    if (v.isvalid) continue;
                    if (group && v.validationGroup !== group) continue;
                    var el = targetOf(v);
                    if (!isShown(el)) el = v;
                    if (!isShown(el)) continue;
                    if (!first || (first.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_PRECEDING)) first = el;
                }
                if (!first) return;
                if (first.scrollIntoView) first.scrollIntoView({ behavior: 'smooth', block: 'center' });
                try { if (first.focus) first.focus({ preventScroll: true }); } catch (e) { }
            }
            window.addEventListener('load', function () {
                if (typeof Page_ClientValidate !== 'function') return;
                var original = Page_ClientValidate;
                Page_ClientValidate = function (validationGroup) {
                    var ok = original(validationGroup);
                    if (!ok && validationGroup === 'vgSubmit') goToFirstInvalid(validationGroup);
                    return ok;
                };
            });
        })();
    </script>

    <script type="text/javascript">
        (function () {
            var last = null, busy = false;

            function collect() {
                var o = { f: {}, d: [] }, k, el;
                for (k in ASF.v) { el = document.getElementById(ASF.v[k]); if (el) o.f[k] = el.value; }
                for (k in ASF.c) { el = document.getElementById(ASF.c[k]); if (el) o.f[k] = el.checked ? '1' : '0'; }
                return JSON.stringify(o);
            }

            function say(t, red) {
                var s = document.getElementById('autosaveStatus');
                if (!s) return;
                s.textContent = t;
                s.style.color = red ? 'red' : '';
            }

            function tick() {
                if (busy || typeof ASF === 'undefined') return;
                var body = collect();
                if (body === last) return;
                busy = true;
                var x = new XMLHttpRequest();
                x.open('POST', window.location.href.split('#')[0], true);
                x.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
                x.setRequestHeader('X-Autosave', '1');
                x.onreadystatechange = function () {
                    if (x.readyState !== 4) return;
                    busy = false;
                    try {
                        var r = JSON.parse(x.responseText);
                        if (x.status === 200 && r.ok) { last = body; say('Draft auto-saved at ' + r.t); }
                        else if (x.status === 401) say('Session expired - please open your link again and verify the OTP.', true);
                    } catch (e) { }
                };
                x.send(body);
            }

            window.addEventListener('load', function () {
                if (typeof ASF === 'undefined') return;
                last = collect();
                setInterval(tick, ASF.sec * 1000);
            });
        })();
    </script>

</asp:Content>

<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>

<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>
