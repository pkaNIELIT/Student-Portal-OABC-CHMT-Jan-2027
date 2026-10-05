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
                    <ItemTemplate>
                        <%# Eval("city_code") %>&nbsp;(<%# Eval("city_name") %>)
                    </ItemTemplate>

             <%--        <ItemTemplate>
    <%# Eval("city_name") %>
 </ItemTemplate>--%>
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
                            Text="Previous Venues" CausesValidation ="false" />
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

    <asp:Panel ID="phVenuePanel" runat="server" Visible="false">
        <br />
        <table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
            <tr>
                <td>
                    <asp:Label ID="Label4" runat="server" SkinID="CaptionLabel" Text="Venues for City Code:" />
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
    CssClass="sample2" Width="100%" DataKeyNames="venue_id"
    OnRowCommand="gvVenues_RowCommand"  OnRowDataBound="gvVenues_RowDataBound">
    <Columns>
        <asp:BoundField HeaderText="ES Name" DataField="es_name"
            ItemStyle-Width="12%" HeaderStyle-Width="12%"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />
        <asp:BoundField HeaderText="Phone" DataField="es_phone"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
        <asp:BoundField HeaderText="Email" DataField="es_mail"
            ItemStyle-Width="14%" HeaderStyle-Width="14%"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />
        <asp:BoundField HeaderText="Venue Name" DataField="centre_name"
            ItemStyle-Width="12%" HeaderStyle-Width="12%"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />
        <asp:BoundField HeaderText="District" DataField="district_name"
            ItemStyle-Width="10%" HeaderStyle-Width="10%"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />
        <asp:BoundField HeaderText="State" DataField="state_name"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-HorizontalAlign="Left" HeaderStyle-HorizontalAlign="Left" />
        <asp:BoundField HeaderText="Capacity" DataField="capacity"
            ItemStyle-Width="7%" HeaderStyle-Width="7%"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
        <asp:ButtonField ButtonType="Link" Text="Edit" CommandName="EditVenue"
            HeaderText="Edit"
            ItemStyle-Width="6%" HeaderStyle-Width="6%"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
        <asp:ButtonField ButtonType="Link" Text="Active/Inactive" CommandName="DeleteVenue"
            HeaderText="Status" CausesValidation="false"
            ItemStyle-Width="9%" HeaderStyle-Width="9%"
            ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
        <asp:TemplateField HeaderText="Send Link"
            ItemStyle-Width="12%" HeaderStyle-Width="12%"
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