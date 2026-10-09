<%@ Page Language="C#" AutoEventWireup="true" CodeFile="RC_ExamCentreDashboard.aspx.cs"
    Inherits="RC_ExamCentreDashboard" MasterPageFile="~/MasterPages/MyInfo.master" Debug="true" %>

<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    Exam Centre Identification &mdash;<asp:Literal ID="litRCName" runat="server" />
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <script type="text/javascript" language="javascript">
        function copyConsentLink(btn) {
            var boxes = document.querySelectorAll("input[id$='txtConsentLink']");
            if (boxes.length === 0) return;
            var input = boxes[0];
            input.select();
            input.setSelectionRange(0, 99999);
            navigator.clipboard.writeText(input.value).then(function () {
                var statusLabels = document.querySelectorAll("span[id$='lblCopyStatus']");
                if (statusLabels.length > 0) { statusLabels[0].style.display = 'block'; }
            });
        }
        function showConsentModal() {
            document.getElementById('consentOverlay').style.display = 'block';
        }
        function closeConsentModal() {
            document.getElementById('consentOverlay').style.display = 'none';
        }
        window.onload = function () {
            var flagBoxes = document.querySelectorAll("input[id$='hdnShowConsentPopup']");
            if (flagBoxes.length > 0 && flagBoxes[0].value === '1') {
                showConsentModal();
                flagBoxes[0].value = '0';
            }
        };
    </script>

     <style type="text/css">
        .lnkSendLink {
            color: #2e7d32;      /* green — not yet sent */
            font-weight: bold;
        }
        .lnkSendLink:hover {
            color: #1b5e20;
        }
        .lnkSendLink-sent {
            color: #c62828;      /* reddish — already sent */
            font-weight: bold;
        }
        .lnkSendLink-sent:hover {
            color: #8e0000;
        }

        /* ---- venue priority (drag & drop / swap) ---- */
        .pri-hint { margin: 8px 0; color: #555; }
        table.pri-table td.pri-cell { white-space: nowrap; }
        .drag-handle { cursor: grab; color: #5c7690; font-size: 15px; user-select: none; margin-right: 4px; }
        .drag-row { cursor: move; }
        .drag-row.dragging { opacity: 0.4; }
        .drag-row.drop-target td { box-shadow: inset 0 2px 0 #154a75; }
        /* venue you moved = RED ; venues that only shifted = AMBER ; untouched = normal */
        table.pri-table tr.pri-mover td { background: #fbd5d5 !important; color: #8a1c1c !important; }
        table.pri-table tr.pri-moved td { background: #fff0b3 !important; }
        .swap-box { margin-top: 12px; padding: 9px 12px; background: #eaf2fa; border: 1px solid #cfe1f2; }
        .swap-box input[type="number"] { width: 70px; padding: 4px 6px; }
        .pri-legend { margin-left: 16px; font-size: 11.5px; color: #5c7690; }
        .pri-legend .lg { display: inline-block; width: 12px; height: 12px; border: 1px solid #b8c4cf; vertical-align: middle; margin-right: 3px; }
        .pri-legend .lg-mover { background: #fbd5d5; border-color: #c62828; }
        .pri-legend .lg-moved { background: #fff0b3; border-color: #c88a00; }

        .gv-venues { table-layout: fixed; width: 100%; border-collapse: collapse; }
    .gv-venues th {
        white-space: normal;
        word-wrap: break-word;
        vertical-align: middle;
        text-align: center;
        padding: 6px 4px;
        font-size: 11px;
        line-height: 1.25;
    }
    .gv-venues td {
        vertical-align: middle;
        padding: 5px 4px;
        font-size: 12px;
        word-wrap: break-word;
    }
    .gv-venues .col-center { text-align: center; }
    .gv-venues .col-left { text-align: left; }
    </style>

    <div>
        <table cellpadding="4" cellspacing="0" class="sample2">
        <tr>
            <td>
                <asp:Label ID="LabelExamMonth" runat="server" SkinID="CaptionLabel" Text="Exam Month:" Font-Bold="true" />
            </td>
            <td>
                <asp:DropDownList ID="ddlExamMonth" runat="server" Width="120px">
                    <asp:ListItem Text="-- Select --" Value="0" />
                    <asp:ListItem Text="January" Value="1" />
                    <asp:ListItem Text="July" Value="7" />
                </asp:DropDownList>
            </td>
            <td style="padding-left: 20px;">
                <asp:Label ID="LabelExamYear" runat="server" SkinID="CaptionLabel" Text="Exam Year:" Font-Bold="true" />
            </td>
            <td>
                <asp:DropDownList ID="ddlExamYear" runat="server" Width="100px">
                    <asp:ListItem Text="-- Select --" Value="0" />
                </asp:DropDownList>
            </td>
            <td style="padding-left: 15px;">
                <asp:Button ID="btnLoad" runat="server" Text="Show" OnClick="btnLoad_Click" CausesValidation="false" />
            </td>
        </tr>
    </table>

    </div>

    <asp:Label ID="lblNoData" runat="server" SkinID="CaptionLabel" Text="No city preference data found for this RC." Visible="false" />

    <div id="divGrid" runat="server">
        <asp:GridView ID="gvCityPreference" runat="server" AutoGenerateColumns="false"
            CssClass="sample2" Width="100%" DataKeyNames="pref_id"
            OnRowCommand="gvCityPreference_RowCommand">
            <Columns>
                <asp:TemplateField HeaderText="City Code">
                   <%-- <ItemTemplate>
                        <%# Eval("city_code") %>&nbsp;(<%# Eval("city_name") %>)
                    </ItemTemplate>--%>

                     <ItemTemplate>
    <%# Eval("city_name") %>
 </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Per Session (Max) - Last 3 Exams">
                    <ItemTemplate>
                        <%# Eval("PerSessionMaxLast3") %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Per Session (Max) - Current, Filled">
                    <ItemTemplate>
                        <%# Eval("PerSessionMaxCurrent") %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Venues">
                    <ItemTemplate>
                        <asp:LinkButton ID="btnToggle" runat="server"
                            CommandName="ToggleVenues"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="View / Add Venues" CausesValidation="false" /><br />
                        <asp:LinkButton ID="btnPrevCentres" runat="server"
                            CommandName="TogglePrevCentres"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="Previous Venues" CausesValidation ="false" /><br />
                        <asp:LinkButton ID="btnSetPriority" runat="server"
                            CommandName="SetPriority"
                            CommandArgument='<%# Eval("pref_id").ToString() + "|" + Eval("city_code").ToString() %>'
                            Text="Set Priority" CausesValidation="false" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>

    <asp:Panel ID="phPrevCentresPanel" runat="server" Visible="false">
        <br />
        <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
            <tr>
                <td>
                    <asp:Label ID="Label3" runat="server" SkinID="CaptionLabel" Text="Previous Venues &mdash; City Code:" />
                    <asp:Label ID="lblPrevCityCode" runat="server" SkinID="CaptionLabel" />
                </td>
            </tr>
        </table>

        <asp:GridView ID="gvPrevCentres" runat="server" AutoGenerateColumns="false"
            CssClass="sample2" Width="100%" DataKeyNames="venue_id"
            OnRowCommand="gvPrevCentres_RowCommand">
            <Columns>
                <asp:BoundField HeaderText="ES Name" DataField="es_name" />
                <asp:BoundField HeaderText="ES Phone" DataField="es_phone" />
                <asp:BoundField HeaderText="ES Email" DataField="es_mail" />
                <asp:BoundField HeaderText="Centre Name" DataField="centre_name" />
                <asp:BoundField HeaderText="District" DataField="district_name" />
                <asp:BoundField HeaderText="Exam Cycle" DataField="exam_cycle" />
              <%--  <asp:BoundField HeaderText="Exam Month" DataField="exam_month" />
<asp:BoundField HeaderText="Exam Year" DataField="exam_year" />--%>
                <asp:TemplateField HeaderText="Action">
                    <ItemTemplate>
                        <asp:LinkButton ID="lnkUseCentre" runat="server"
                            CommandName="UsePrevCentre" CommandArgument='<%# Eval("venue_id") %>'
                            Text="Add Venue" CausesValidation ="false" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
        <asp:Label ID="lblNoPrevCentres" runat="server" SkinID="CaptionLabel" Text="No previous venues found for this city code." Visible="false" />

        <div style="text-align: right; margin-top: 10px">
            <asp:Button ID="btnClosePrevCentres" runat="server" Text="Close" OnClick="btnClosePrevCentres_Click" CausesValidation="false" />
        </div>
    </asp:Panel>

    <asp:Panel ID="phPriorityPanel" runat="server" Visible="false">
        <br />
        <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
            <tr>
                <td>
                    <asp:Label ID="Label15" runat="server" SkinID="CaptionLabel" Text="Set Venue Priority &mdash; Exam City:" />
                    <asp:Label ID="lblPriorityCity" runat="server" SkinID="CaptionLabel" />
                </td>
            </tr>
        </table>
        <asp:HiddenField ID="hdnPriCityCode" runat="server" />
        <asp:Label ID="lblPriorityMsg" runat="server" SkinID="CaptionLabel" Font-Bold="true" Visible="false" />
        <asp:Literal ID="litPriorityTable" runat="server" />
        <div style="text-align: right; margin-top: 10px">
            <asp:Button ID="btnClosePriority" runat="server" Text="Close" OnClick="btnClosePriority_Click" CausesValidation="false" />
            <asp:Button ID="btnSavePriority" runat="server" Text="Save Priority" OnClick="btnSavePriority_Click" CausesValidation="false" />
        </div>
    </asp:Panel>

    <asp:Panel ID="phVenuePanel" runat="server" Visible="false">
        <br />
        <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
            <tr>
                <td>
                    <asp:Label ID="Label4" runat="server" SkinID="CaptionLabel" Text="Venues for Exam City:" />
                    <asp:Label ID="lblActiveCityCode" runat="server" SkinID="CaptionLabel" />
                </td>
            </tr>
        </table>

        <asp:HiddenField ID="hdnPrefId" runat="server" />
        <asp:HiddenField ID="hdnVenueId" runat="server" Value="0" />
        <asp:HiddenField ID="hdnShowConsentPopup" runat="server" Value="0" />
        <asp:HiddenField ID="hdnCityCode" runat="server" />
        <asp:Label ID="lblSendLinkMsg" runat="server" SkinID="CaptionLabel"
    Font-Bold="true" Visible="false" />
  <asp:GridView ID="gvVenues" runat="server" AutoGenerateColumns="false"
    CssClass="sample2 gv-venues" Width="100%" DataKeyNames="venue_id"
    OnRowCommand="gvVenues_RowCommand"
    OnRowDataBound="gvVenues_RowDataBound">
    <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" />
    <RowStyle VerticalAlign="Middle" />
    <AlternatingRowStyle VerticalAlign="Middle" />
    <Columns>

        <asp:BoundField HeaderText="Priority" DataField="pri_text"
            ItemStyle-Width="5%" HeaderStyle-Width="5%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:BoundField HeaderText="Venue Code" DataField="venue_code"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:BoundField HeaderText="ES Name" DataField="es_name"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="Phone" DataField="es_phone"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:BoundField HeaderText="Email" DataField="es_mail"
            ItemStyle-Width="13%" HeaderStyle-Width="13%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="Venue Name" DataField="centre_name"
            ItemStyle-Width="11%" HeaderStyle-Width="11%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="District" DataField="district_name"
            ItemStyle-Width="8%" HeaderStyle-Width="8%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="State" DataField="state_name"
            ItemStyle-Width="7%" HeaderStyle-Width="7%"
            ItemStyle-CssClass="col-left" HeaderStyle-CssClass="col-left"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />

        <asp:BoundField HeaderText="Capacity" DataField="Tent_Capacity"
            ItemStyle-Width="6%" HeaderStyle-Width="6%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:ButtonField ButtonType="Link" Text="Edit" CommandName="EditVenue"
            HeaderText="Edit"
            ItemStyle-Width="5%" HeaderStyle-Width="5%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:ButtonField ButtonType="Link" Text="Active/Inactive" CommandName="DeleteVenue"
            HeaderText="Status" CausesValidation="false"
            ItemStyle-Width="7%" HeaderStyle-Width="7%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />

        <asp:TemplateField HeaderText="Send"
            ItemStyle-Width="6%" HeaderStyle-Width="6%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:LinkButton ID="lnkSendLink" runat="server"
                    Text="Send"
                    CssClass="lnkSendLink"
                    CommandName="SendLink"
                    CommandArgument='<%# Container.DataItemIndex %>'
                    CausesValidation="false"
                    OnClientClick="return confirm('Send consent link by Email and SMS?');" />
            </ItemTemplate>
        </asp:TemplateField>

        <%-- Signed consent PDF uploaded by the ES: "Download" when the venue has uploaded it, otherwise "Not available" --%>
        <asp:TemplateField HeaderText="PDF Download"
            ItemStyle-Width="7%" HeaderStyle-Width="7%"
            ItemStyle-CssClass="col-center" HeaderStyle-CssClass="col-center"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
            <ItemTemplate>
                <asp:LinkButton ID="lnkPdf" runat="server" Text="Download"
                    CommandName="DownloadPdf"
                    CommandArgument='<%# Container.DataItemIndex %>'
                    CausesValidation="false" Visible="false" />
                <asp:Label ID="lblPdfNA" runat="server" Text="Not available" ForeColor="Gray" />
            </ItemTemplate>
        </asp:TemplateField>

        </Columns>
</asp:GridView>
        <asp:Label ID="lblNoVenues" runat="server" SkinID="CaptionLabel" Text="No venues added yet for this city code." Visible="false" />

        <asp:Label ID="litFormTitle" runat="server" SkinID="CaptionLabel" Text="Add Venue" Font-Bold="true" />
        
        <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
            <tr>
                <td style="width: 33%;" valign="top">
                    <asp:Label ID="Label5" runat="server" SkinID="CaptionLabel" Text="ES Name &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                </td>
                <td style="width: 33%;" valign="top">
                    <asp:Label ID="Label6" runat="server" SkinID="CaptionLabel" Text="Phone &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                </td>
                <td style="width: 33%;" valign="top">
                    <asp:Label ID="Label7" runat="server" SkinID="CaptionLabel" Text="Email &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
                </td>
            </tr>
            <tr class="even">
                <td style="width: 33%;" valign="top">
                    <asp:TextBox ID="txtEsName" runat="server" MaxLength="200" SkinID="txt248" />
                    <asp:RequiredFieldValidator ID="rfvEsName" runat="server" ControlToValidate="txtEsName"
                        ErrorMessage="ES name is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                </td>
                <td style="width: 33%;" valign="top">
                    <asp:TextBox ID="txtEsPhone" runat="server" MaxLength="10" SkinID="txt248" />
                    <asp:RequiredFieldValidator ID="rfvEsPhone" runat="server" ControlToValidate="txtEsPhone"
                        ErrorMessage="Phone number is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                    <asp:RegularExpressionValidator ID="revEsPhone" runat="server" ControlToValidate="txtEsPhone"
                        ValidationExpression="^[6-9]\d{9}$" ErrorMessage="Enter a valid 10-digit mobile number."
                        CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                </td>
                <td style="width: 33%;" valign="top">
                    <asp:TextBox ID="txtEsMail" runat="server" MaxLength="150" SkinID="txt248" />
                    <asp:RequiredFieldValidator ID="rfvEsMail" runat="server" ControlToValidate="txtEsMail"
                        ErrorMessage="Email is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                    <asp:RegularExpressionValidator ID="revEsMail" runat="server" ControlToValidate="txtEsMail"
                        ValidationExpression="^[\w\.\-]+@[a-zA-Z\d\-]+(\.[a-zA-Z\d\-]+)*\.[a-zA-Z]{2,}$"
                        ErrorMessage="Enter a valid email like name@example.com." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
                </td>
            </tr>
        <tr>
    <td style="width: 33%;" valign="top">
        <asp:Label ID="Label8" runat="server" SkinID="CaptionLabel"
            Text="Venue Name &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
    </td>
    <td style="width: 33%;" valign="top">
        <asp:Label ID="Label9" runat="server" SkinID="CaptionLabel"
            Text="State &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
    </td>
    <td style="width: 33%;" valign="top">
        <asp:Label ID="Label1" runat="server" SkinID="CaptionLabel"
            Text="District &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
    </td>
</tr>
<tr class="even">
    <td style="width: 33%;" valign="top">
        <asp:TextBox ID="txtCentreName" runat="server" MaxLength="300" SkinID="txt248" />
        <asp:RequiredFieldValidator ID="rfvCentreName" runat="server" ControlToValidate="txtCentreName"
            ErrorMessage="Centre name is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
    </td>
    <td style="width: 33%;" valign="top">
        <asp:DropDownList ID="ddlState" runat="server" Width="180px"
            AutoPostBack="true" OnSelectedIndexChanged="ddlState_SelectedIndexChanged">
            <asp:ListItem Text="-- Select --" Value="0" />
        </asp:DropDownList>
        <asp:RequiredFieldValidator ID="rfvState" runat="server" ControlToValidate="ddlState"
            InitialValue="0" ErrorMessage="State is required." CssClass="error" Display="Dynamic"
            ValidationGroup="VenueForm" />
    </td>
    <td style="width: 33%;" valign="top">
        <asp:DropDownList ID="ddlDistrict" runat="server" Width="180px">
            <asp:ListItem Text="-- Select --" Value="0" />
        </asp:DropDownList>
        <asp:RequiredFieldValidator ID="rfvDistrict" runat="server" ControlToValidate="ddlDistrict"
            InitialValue="0" ErrorMessage="District is required." CssClass="error" Display="Dynamic"
            ValidationGroup="VenueForm" />
        <!-- optional if you still want free text somewhere; otherwise remove txtDistrict -->
    </td>
</tr>

            <tr>
     <td style="width: 33%;" valign="top">
         <asp:Label ID="Label2" runat="server" SkinID="CaptionLabel" Text="Tent.Capacity &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
     </td>
     <td style="width: 33%;" valign="top">
          <asp:Label ID="Label12" runat="server" SkinID="CaptionLabel" Text="Venue Code &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
     </td>
     <td style="width: 33%;" valign="top">
         <asp:Label ID="Label13" runat="server" SkinID="CaptionLabel" Text="Exam Centre Type &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
     </td>
 </tr>
                    <tr class="even">
            <td style="width: 33%;" valign="top">
                <asp:TextBox ID="txtCapacity" runat="server" MaxLength="200" SkinID="txt248" />

                <asp:RequiredFieldValidator ID="RequiredFieldValidator1" runat="server" ControlToValidate="txtCentreName"
                    ErrorMessage="Capacity is required." CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </td>
            <td style="width: 33%;" valign="top">
                 <asp:TextBox ID="txtVenueCode" runat="server" MaxLength="200" SkinID="txt248" Enabled="false" />
            </td>
            <td style="width: 33%;" valign="top">

                <asp:DropDownList ID="ddlExamCentreType" runat="server" Width="180px">
            <asp:ListItem Text="-- Select --" Value="0" />
            <asp:ListItem Text="Theory" Value="1" />
            <asp:ListItem Text="Practical" Value="2" />
            <asp:ListItem Text="Both" Value="3" />
        </asp:DropDownList>
        <asp:RequiredFieldValidator ID="rfvExamCentreType" runat="server"
            ControlToValidate="ddlExamCentreType"
            InitialValue="0"
            ErrorMessage="Exam Centre Type is required."
            CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />


    
</td>

            <td style="width: 33%;" valign="top"></td>
        </tr>

                       <tr>
    <td style="width: 33%;" valign="top">
        <asp:Label ID="Label14" runat="server" SkinID="CaptionLabel" Text="Exam Centre for &lt;b class='mandatory'&gt;*&lt;/b&gt;" />
    </td>
    <td style="width: 33%;" valign="top">
       
    </td>
    <td style="width: 33%;" valign="top">
        
    </td>
</tr>
            
                    <tr class="even">
            <td style="width: 33%;" valign="top">
               <asp:DropDownList ID="ddlExamCentreFor" runat="server" Width="180px">
            <asp:ListItem Text="-- Select --" Value="0" />
            <asp:ListItem Text="O Level" Value="1" />
            <asp:ListItem Text="A Level" Value="2" />
            <asp:ListItem Text="CHMT-O" Value="3" />
            <asp:ListItem Text="All" Value="4" />
        </asp:DropDownList>
        <asp:RequiredFieldValidator ID="rfvExamCentreFor" runat="server"
            ControlToValidate="ddlExamCentreFor"
            InitialValue="0"
            ErrorMessage="Exam Centre for is required."
            CssClass="error" Display="Dynamic" ValidationGroup="VenueForm" />
            </td>
            <td style="width: 33%;" valign="top">
                 
            </td>
            <td style="width: 33%;" valign="top">

                


    
</td>

            <td style="width: 33%;" valign="top"></td>
        </tr>



        </table>

        <div style="text-align: right; margin-top: 10px">
            <asp:Button ID="btnCancelVenue" runat="server" Text="Close" OnClick="btnCancelVenue_Click" CausesValidation="false" />
            <asp:Button ID="btnSaveVenue" runat="server" Text="Save Venue" OnClick="btnSaveVenue_Click" ValidationGroup="VenueForm" />
        </div>
    </asp:Panel>

    <script type="text/javascript">
        // VENUE PRIORITY: drag & drop + swap (browser side). The database is written by "Save Priority".
        (function () {
            var dragRow = null;

            function pad(n) { return n < 10 ? '0' + n : '' + n; }
            function rowsOf(table) { return Array.prototype.slice.call(table.querySelectorAll('tr.drag-row')); }

            // Renumber 1..n, write hidden values, colour rows.
            // Same position as on load -> no colour. Moved by you -> red. Shifted -> amber.
            function refresh(table) {
                var rows = rowsOf(table);
                for (var i = 0; i < rows.length; i++) {
                    var r = rows[i], pos = i + 1;
                    var orig = parseInt(r.getAttribute('data-orig'), 10);
                    r.querySelector('.pri-num').textContent = pad(pos);
                    r.querySelector('input.pri-new').value = pos;
                    r.querySelector('td.rownum').textContent = pos;
                    r.classList.remove('pri-mover', 'pri-moved');
                    if (pos === orig) {
                        r.removeAttribute('data-mover');
                    } else if (r.getAttribute('data-mover') === '1') {
                        r.classList.add('pri-mover');
                    } else {
                        r.classList.add('pri-moved');
                    }
                }
            }

            function clearTargets(table) {
                var t = table.querySelectorAll('.drop-target');
                for (var i = 0; i < t.length; i++) t[i].classList.remove('drop-target');
            }

            document.addEventListener('dragstart', function (e) {
                var tr = e.target.closest ? e.target.closest('tr.drag-row') : null;
                if (!tr) return;
                dragRow = tr;
                tr.classList.add('dragging');
                if (e.dataTransfer) { e.dataTransfer.effectAllowed = 'move'; try { e.dataTransfer.setData('text/plain', 'venue'); } catch (x) { } }
            });

            document.addEventListener('dragover', function (e) {
                if (!dragRow) return;
                var tr = e.target.closest ? e.target.closest('tr.drag-row') : null;
                if (!tr || tr.parentNode !== dragRow.parentNode) return;
                e.preventDefault();
                var table = tr.closest('table');
                clearTargets(table);
                if (tr !== dragRow) tr.classList.add('drop-target');
            });

            document.addEventListener('drop', function (e) {
                if (!dragRow) return;
                var tr = e.target.closest ? e.target.closest('tr.drag-row') : null;
                if (!tr || tr === dragRow || tr.parentNode !== dragRow.parentNode) return;
                e.preventDefault();
                var table = tr.closest('table');
                var rows = rowsOf(table);
                // dragged up -> take the target's place; dragged down -> go after the target
                if (rows.indexOf(dragRow) > rows.indexOf(tr)) tr.parentNode.insertBefore(dragRow, tr);
                else tr.parentNode.insertBefore(dragRow, tr.nextSibling);
                dragRow.setAttribute('data-mover', '1');
                clearTargets(table);
                refresh(table);
            });

            document.addEventListener('dragend', function () {
                if (!dragRow) return;
                var table = dragRow.closest('table');
                dragRow.classList.remove('dragging');
                if (table) clearTargets(table);
                dragRow = null;
            });

            // Swap box: priority number A <-> priority number B
            document.addEventListener('click', function (e) {
                var btn = e.target.closest ? e.target.closest('.swap-btn') : null;
                if (!btn) return;
                var box = btn.closest('.swap-box');
                var table = box.parentNode.querySelector('table.pri-table');
                var rows = rowsOf(table);
                var a = parseInt(box.querySelector('.swap-a').value, 10);
                var b = parseInt(box.querySelector('.swap-b').value, 10);
                if (!(a >= 1 && a <= rows.length && b >= 1 && b <= rows.length) || a === b) {
                    alert('Enter two different priority numbers between 1 and ' + rows.length + '.');
                    return;
                }
                var ra = rows[a - 1], rb = rows[b - 1];
                var marker = document.createElement('tr');
                ra.parentNode.insertBefore(marker, ra);
                rb.parentNode.insertBefore(ra, rb);
                marker.parentNode.insertBefore(rb, marker);
                marker.parentNode.removeChild(marker);
                ra.setAttribute('data-mover', '1');
                rb.setAttribute('data-mover', '1');
                refresh(table);
            });

            // Enter inside the swap boxes must not submit the form
            document.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' && e.target.closest && e.target.closest('.swap-box')) e.preventDefault();
            });
        })();
    </script>

    <div id="consentOverlay" style="display:none; position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.45); z-index:9999;">
        <div style="background:#fff; max-width:460px; width:90%; margin:100px auto; padding:20px; border-radius:4px;">
            <asp:Label ID="Label10" runat="server" SkinID="CaptionLabel" Text="Venue Saved" Font-Bold="true" /><br /><br />
            <asp:Label ID="Label11" runat="server" SkinID="CaptionLabel" Text="Copy this consent form link and send it to the concerned ES:" /><br /><br />
            <asp:TextBox ID="txtConsentLink" runat="server" ReadOnly="true" SkinID="txt756" Width="70%" />
            <input type="button" value="Copy Link" onclick="copyConsentLink(this);" />
            <br />
            <asp:Label ID="lblCopyStatus" runat="server" SkinID="CaptionLabel" Text="Link copied to clipboard." Visible="false" />
            <div style="text-align: right; margin-top: 10px">
                <input type="button" value="Close" onclick="closeConsentModal();" />
            </div>
        </div>
    </div>

</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>