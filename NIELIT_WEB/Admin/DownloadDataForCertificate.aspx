<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="DownloadDataForCertificate.aspx.cs" Inherits="DownloadDataForCertificate" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>CCC - Duplicate Document Check &amp; Download</title>
    <style type="text/css">
        body { font-family: Segoe UI, Arial, sans-serif; font-size: 14px; margin: 20px; }
        .box { border: 1px solid #ccc; padding: 15px; max-width: 900px; }
        .row { margin-bottom: 10px; }
        .lbl { display: inline-block; width: 190px; font-weight: bold; }
        .btn { padding: 6px 16px; margin-right: 8px; }
        .msg-ok  { color: #1a7f37; font-weight: bold; }
        .msg-err { color: #c00; font-weight: bold; }
        .grid { border-collapse: collapse; margin-top: 10px; }
        .grid th, .grid td { border: 1px solid #bbb; padding: 5px 10px; }
        .grid th { background: #eee; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <h3>NIELIT CCC &ndash; Duplicate Photo / Signature / Thumb Check</h3>
        <div class="box">
            <div class="row">
                <span class="lbl">Exam ID (Exam Cycle)</span>
                <asp:DropDownList ID="ddlExam" runat="server" Width="220px" />
            </div>
            <div class="row">
                <span class="lbl">Only final submitted</span>
                <asp:CheckBox ID="chkFinalOnly" runat="server" Checked="true" Text="Include only Final_Submitted applications" />
            </div>
            <div class="row">
                <span class="lbl">Duplicate handling</span>
                <asp:RadioButtonList ID="rblMode" runat="server" RepeatDirection="Vertical" RepeatLayout="Flow">
                    <asp:ListItem Value="0" Selected="True">Move ALL files of a duplicate group to Duplicate_Files</asp:ListItem>
                    <asp:ListItem Value="1">Keep first (lowest Application ID) in Unique_Files, move the rest</asp:ListItem>
                </asp:RadioButtonList>
            </div>
            <div class="row">
                <asp:Button ID="btnCheck" runat="server" Text="Check Duplicates" CssClass="btn" OnClick="btnCheck_Click" />
                <asp:Button ID="btnDownload" runat="server" Text="Check &amp; Download ZIP" CssClass="btn" OnClick="btnDownload_Click" />
            </div>
            <div class="row">
                <asp:Label ID="lblMsg" runat="server" EnableViewState="false" />
            </div>

            <asp:GridView ID="gvSummary" runat="server" CssClass="grid" GridLines="None"
                          AutoGenerateColumns="true" EmptyDataText="No data. Click 'Check Duplicates'." />
        </div>
    </form>
</body>
</html>
