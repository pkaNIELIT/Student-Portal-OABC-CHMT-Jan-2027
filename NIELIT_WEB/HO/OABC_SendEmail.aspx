<%@ Page Language="C#" AutoEventWireup="true" CodeFile="OABC_SendEmail.aspx.cs" Inherits="OABC_SendEmail" EnableTheming="false" StylesheetTheme="" %>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>Send Emails - Student Move Log</title>
    <meta name="color-scheme" content="light only" />
    <meta name="darkreader-lock" />
    <style>
        html, body { background: #eef5fb !important; color: #222 !important; }
        body { font-family: Verdana, sans-serif; font-size: 13px; margin: 0; padding: 20px; }
        #box { max-width: 1000px; margin: 0 auto; background: #fff; padding: 24px; border-radius: 8px; }
        #box input[type=text], #box textarea {
            display: block !important; width: 100% !important; box-sizing: border-box !important;
            padding: 8px !important; margin: 4px 0 14px !important;
            font: 13px Verdana, sans-serif !important; border: 1px solid #7a9cb8 !important;
            background: #fff !important; color: #222 !important;
        }
        #box textarea { height: 220px !important; resize: vertical; }
        #box textarea#txtEmails { height: 70px !important; }
        #box input[type=submit], #box input[type=button] { padding: 8px 18px; margin-right: 8px; cursor: pointer; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div id="box">
            <h2>Send Emails to Students</h2>
            <p><asp:Label ID="lblCount" runat="server" Font-Bold="true" /></p>
            <p>Type these where needed: <b>#StudentName</b>, <b>#StudentRegistrationNumber</b>, <b>#StudentEmail</b>, <b>#Level</b>, <b>#FromCity</b>, <b>#ToCity</b></p>

            Subject
            <asp:TextBox ID="txtSubject" runat="server" MaxLength="200" />
            Content
            <asp:TextBox ID="txtBody" runat="server" TextMode="MultiLine" Rows="12" />

            Test email address
            <asp:TextBox ID="txtTest" runat="server" />

            Specific students (their email IDs, separated by commas)
            <asp:TextBox ID="txtEmails" runat="server" TextMode="MultiLine" />

            <asp:Button ID="btnTest" runat="server" Text="Send test mail" OnClick="btnTest_Click" />
            <asp:Button ID="btnSome" runat="server" Text="Send to these students" OnClick="btnSome_Click"
                UseSubmitBehavior="false"
                OnClientClick="if (!confirm('Send this email to the typed addresses now?')) return false; this.disabled = true;" />
            <asp:Button ID="btnSend" runat="server" Text="Send to all students" OnClick="btnSend_Click"
                UseSubmitBehavior="false"
                OnClientClick="if (!confirm('Send this email to all students now?')) return false; this.disabled = true;" />

            <p><asp:Label ID="lblMsg" runat="server" /></p>
        </div>
    </form>
</body>
</html>
