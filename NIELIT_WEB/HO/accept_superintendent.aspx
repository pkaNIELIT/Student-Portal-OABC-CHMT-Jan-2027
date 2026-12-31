<%@ Page Language="VB" MasterPageFile="~/Master-doeacc.master" AutoEventWireup="false"
    CodeFile="accept_superintendent.aspx.vb" Inherits="exam_5_accept_superintendent"
    Title="Untitled Page" Debug="true" %>

<asp:Content ID="Content1" ContentPlaceHolderID="Contentplaceholder1" runat="Server">
    <%--<script type = "text/javascript">
     function Confirm() {
         var confirm_value = document.createElement("INPUT");
         confirm_value.type = "hidden";
         confirm_value.name = "confirm_value";

         if (confirm("Do you want to change exam session?")) {
             confirm_value.value = "Yes";
         } else {
             confirm_value.value = "No";
         }
         document.forms[0].appendChild(confirm_value);
     }
   
    </script>--%>
    
   <script type="text/javascript">
    Sys.Browser.WebKit = {}; //Safari 3 is considered WebKit
    if( navigator.userAgent.indexOf( 'WebKit/' ) > -1 )
    {
        Sys.Browser.agent = Sys.Browser.WebKit;
        Sys.Browser.version = parseFloat( navigator.userAgent.match(/WebKit\/(\d+(\.\d+)?)/)[1]);
        Sys.Browser.name = 'WebKit';
    }
</script>
        
    <asp:ScriptManager ID="ScriptManager1" runat="server" AsyncPostBackTimeout="0">
    </asp:ScriptManager>
    <asp:UpdatePanel ID="UpdatePanel1" runat="server">
        <ContentTemplate>
            <table>
                <tbody>
                    <tr>
                        <td style="width: 930px" align="center" colspan="2">
                            <asp:Label Style="z-index: 100; left: 175px; width: 540px; top: 138px" ID="Label"
                                runat="server" Height="23px" Font-Size="Large" Width="352px" Font-Bold="True"
                                BorderStyle="Ridge" BackColor="LightCyan" Text="EXAMINATION SUPERINTENDENT ACCEPTANCE PERFORMA"
                                BorderColor="Transparent" Font-Italic="False" Font-Underline="False" ForeColor="Black"></asp:Label>&nbsp;&nbsp;
                        </td>
                        <td style="width: 984px" align="left" colspan="1">
                            <strong>Exam Month:</strong><asp:Label ID="lbl_month" runat="server" Font-Bold="True"
                                __designer:wfdid="w23"></asp:Label>&nbsp;
                        </td>
                        <td style="width: 930px" align="left" colspan="1">
                            <strong>Exam Year:</strong><asp:Label ID="lbl_year" runat="server" Font-Bold="True"
                                __designer:wfdid="w25"></asp:Label>
                               <%-- <asp:Button ID ="btn_Switch" runat="server" Text="Switch Next Exam"  Font-Bold ="true"
                    BackColor="#FFCCFF" OnClientClick =  "Confirm()" />--%>
                        </td>
                    </tr>
                    <tr>
                        <td valign="middle" colspan="4">
                            <asp:UpdateProgress ID="UpdateProgress1" runat="server" Visible="False" __designer:wfdid="w32"
                                DynamicLayout="False" DisplayAfter="50" AssociatedUpdatePanelID="UpdatePanel1">
                                <ProgressTemplate>
                                    <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/image/ajax-loader-big.gif"
                                        Height="35px" __designer:wfdid="w33"></asp:ImageButton>
                                </ProgressTemplate>
                            </asp:UpdateProgress>
                            <strong>
                                <asp:Label ID="LBLERROR" runat="server" Height="19px" Width="341px" Font-Bold="False"
                                    Visible="False" __designer:wfdid="w28"></asp:Label>&nbsp;
                                <asp:Label ID="lbl_sessn" runat="server" Font-Bold="False" Visible="False" __designer:wfdid="w29"></asp:Label><asp:Label
                                    ID="lbl_state" runat="server" Font-Bold="False" Visible="False" __designer:wfdid="w30"></asp:Label><asp:Label
                                        ID="lbl_capacitychanged" runat="server" Font-Bold="False" Visible="False" __designer:wfdid="w31"></asp:Label></strong><asp:Label
                                            ID="lbl_hidden" runat="server" __designer:wfdid="w38" Visible="False">0</asp:Label><asp:Label
                                                ID="lbl_finance" runat="server" Visible="False" Text="0" __designer:wfdid="w39"></asp:Label><asp:Label
                                                    ID="lbl_level" runat="server" Visible="False" __designer:wfdid="w40"></asp:Label><asp:Label
                                                        ID="lbl_date" runat="server" Visible="False" __designer:wfdid="w41"></asp:Label>
                        </td>
                    </tr>
                    <tr>
                        <td style="width: 374px">
                            <asp:Label ID="Label8" runat="server" Font-Bold="True" Height="19px" Text="Centre Code"
                                Width="93px"></asp:Label>
                        </td>
                        <td style="width: 1204px">
                            <asp:DropDownList ID="Drp_centre" runat="server" AutoPostBack="True" Enabled="False"
                                OnSelectedIndexChanged="Drp_centre_SelectedIndexChanged" Width="237px">
                            </asp:DropDownList>
                        </td>
                        <td style="width: 984px">
                            &nbsp;
                        </td>
                        <td>
                        </td>
                    </tr>
                    <tr>
                        <td style="width: 930px" colspan="4">
                            <asp:Menu ID="Menu1" runat="server" BackColor="#FFFBD6" CssClass="menuTabs" DynamicHorizontalOffset="2"
                                Font-Names="Verdana" Font-Size="0.8em" ForeColor="#990000" Height="25px" OnMenuItemClick="Menu1_MenuItemClick"
                                Orientation="Horizontal" StaticMenuItemStyle-CssClass="tab" StaticSelectedStyle-CssClass="selectedTab"
                                StaticSubMenuIndent="10px" Style="font-size: medium" Visible="False" Width="930px">
                                <StaticMenuItemStyle CssClass="tab" HorizontalPadding="5px" VerticalPadding="2px" />
                                <DynamicHoverStyle BackColor="#990000" ForeColor="White" />
                                <DynamicMenuStyle BackColor="#FFFBD6" />
                                <StaticSelectedStyle BackColor="#FFCC66" CssClass="selectedTab" />
                                <DynamicSelectedStyle BackColor="#FFCC66" />
                                <DynamicMenuItemStyle HorizontalPadding="5px" VerticalPadding="2px" />
                                <Items>
                                    <asp:MenuItem Selected="True" Text="Personal Details" Value="0"></asp:MenuItem>
                                    <asp:MenuItem Text="Financial Details" Value="1"></asp:MenuItem>
                                    <asp:MenuItem Text="Venue Details" Value="2"></asp:MenuItem>
                                    <asp:MenuItem Text="Venue Capacity" Value="3"></asp:MenuItem>
                                </Items>
                                <StaticHoverStyle BackColor="#990000" ForeColor="White" />
                            </asp:Menu>
                        </td>
                    </tr>
                </tbody>
            </table>
            <div class="tabBody">
                <asp:MultiView ID="MultiView1" runat="server" Visible="False" ActiveViewIndex="0">
                    <asp:View ID="View1" OnActivate="View1_Activate" runat="server">
                        <table style="background-color: #ffffcc">
                            <tbody>
                                <tr>
                                    <td colspan="4">
                                        <asp:GridView ID="grd_pers" runat="server" Height="200px" Font-Size="Small" Width="930px"
                                            BackColor="#DEBA84" OnSelectedIndexChanged="grd_pers_SelectedIndexChanged" DataKeyNames="staff_code"
                                            AutoGenerateSelectButton="True" CellPadding="3" CellSpacing="2" DataSourceID="staffdatasource"
                                            AutoGenerateColumns="False">
                                            <RowStyle BackColor="#FFF7E7" ForeColor="#8C4510"></RowStyle>
                                            <Columns>
                                                <asp:TemplateField HeaderText="staff_code" SortExpression="staff_code" Visible="False">
                                                    <EditItemTemplate>
                                                        <asp:Label runat="server" Text='<%# Eval("staff_code") %>' ID="Label1"></asp:Label>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="Label1" runat="server" Visible="False" Text='<%# Bind("staff_code") %>'
                                                            __designer:wfdid="w4"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:BoundField DataField="staff_name" HeaderText="Name" SortExpression="staff_name">
                                                </asp:BoundField>
                                                <asp:BoundField DataField="staff_designation" HeaderText="Designation" SortExpression="staff_designation">
                                                </asp:BoundField>
                                                <asp:BoundField DataField="staff_office_name" HeaderText="Office Name" SortExpression="staff_office_name">
                                                </asp:BoundField>
                                                <asp:TemplateField HeaderText="Office Address" SortExpression="staff_office_add1">
                                                    <EditItemTemplate>
                                                        <asp:TextBox runat="server" Text='<%# Bind("staff_office_add1") %>' ID="TextBox2"></asp:TextBox>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="Label2" runat="server" Text='<%# Bind("staff_office_add1") %>' __designer:wfdid="w11"></asp:Label>
                                                        <asp:Label ID="Label12" runat="server" Text='<%# Bind("staff_office_add2") %>' __designer:wfdid="w9"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="Office State" SortExpression="staff_office_state">
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="TextBox1" runat="server" Text='<%# Bind("staff_office_state") %>'
                                                            __designer:wfdid="w7"></asp:TextBox>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        &nbsp;<asp:DropDownList ID="DropDownList1" runat="server" __designer:wfdid="w5" Enabled="False"
                                                            DataSourceID="SqlDataSource1" DataTextField="state_name" DataValueField="state_code"
                                                            SelectedValue='<%# Bind("staff_office_state") %>' Width="100">
                                                            <asp:ListItem Selected="True" Value="0">Select</asp:ListItem>
                                                        </asp:DropDownList>
                                                        &nbsp;
                                                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" SelectCommand="SELECT [state_code], [state_name] FROM [g_state_codes]"
                                                            ConnectionString="<%$ ConnectionStrings:doeaccConnectionString %>" __designer:wfdid="w6">
                                                        </asp:SqlDataSource>
                                                    </ItemTemplate>
                                                    <ItemStyle Width="120px"></ItemStyle>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="Residance Address" SortExpression="staff_residance_add1">
                                                    <EditItemTemplate>
                                                        <asp:TextBox runat="server" Text='<%# Bind("staff_residance_add1") %>' ID="TextBox3"></asp:TextBox>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label runat="server" Text='<%# Bind("staff_residance_add1") %>' ID="Label3"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:BoundField DataField="staff_residance_city" HeaderText="Residance City" SortExpression="staff_residance_city">
                                                </asp:BoundField>
                                                <asp:TemplateField HeaderText="Residence State">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="DropDownList2" runat="server" __designer:wfdid="w29" Width="100"
                                                            Enabled="False" DataSourceID="statedatasource" DataTextField="state_name" DataValueField="state_code"
                                                            SelectedValue='<%# Bind("staff_residance_state") %>'>
                                                        </asp:DropDownList>
                                                    </ItemTemplate>
                                                    <ItemStyle Width="120px"></ItemStyle>
                                                </asp:TemplateField>
                                                <asp:BoundField DataField="exam" HeaderText="Exam" SortExpression="exam">
                                                    <ItemStyle Width="150px"></ItemStyle>
                                                </asp:BoundField>
                                            </Columns>
                                            <FooterStyle BackColor="#F7DFB5" ForeColor="#8C4510"></FooterStyle>
                                            <PagerStyle HorizontalAlign="Center" ForeColor="#8C4510"></PagerStyle>
                                            <EmptyDataTemplate>
                                                Add details for selected centre code
                                            </EmptyDataTemplate>
                                            <SelectedRowStyle BackColor="#738A9C" Font-Bold="True" ForeColor="White"></SelectedRowStyle>
                                            <HeaderStyle BackColor="#A55129" Font-Bold="True" ForeColor="White"></HeaderStyle>
                                        </asp:GridView>
                                        <asp:SqlDataSource ID="staffdatasource" runat="server" SelectCommand="SELECT st.[staff_type], st.[staff_code], st.[staff_name], st.[staff_designation], &#13;&#10;st.[staff_office_name], st.[staff_office_state], st.[staff_office_add1],st.[staff_office_add2], &#13;&#10;st.[staff_office_phone_number], st.[staff_office_fax], st.[staff_residance_add1],st.[staff_residance_add2],&#13;&#10; st.[staff_residance_city], st.[staff_residance_state],st.[staff_office_std_code] &#13;&#10; ,left(DATENAME(month,convert(date,ltrim(rtrim(str(v.exam_month)))+'-01-'+ltrim(rtrim(str(v.exam_year ))))),3) +'-'+ltrim(rtrim(str(v.exam_year ))) exam&#13;&#10;&#13;&#10; FROM [e_staff_personal_details] st left join e_exam_venues v&#13;&#10; on st.centre_numeric= v.centre_numeric and st.staff_code = v.staff_code&#13;&#10;&#13;&#10;&#13;&#10; WHERE st.[centre_numeric] = @centre_numeric and &#13;&#10; st.[staff_type]=(select activity_value from e_parameters &#13;&#10; where activity_id=203 ) and whether_active='Y' &#13;&#10;"
                                            ConnectionString="<%$ ConnectionStrings:ExamConnectionString %>">
                                            <SelectParameters>
                                                <asp:ControlParameter ControlID="Drp_centre" PropertyName="SelectedValue" Name="centre_numeric"
                                                    Type="Decimal"></asp:ControlParameter>
                                            </SelectParameters>
                                        </asp:SqlDataSource>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 31px">
                                        <asp:Label ID="Acceptanc" runat="server" Height="19px" Width="96px" Font-Bold="True"
                                            Text="Name"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 31px">
                                        <asp:TextBox ID="Txtname" TabIndex="5" runat="server" Height="12px" Width="194px"></asp:TextBox><asp:RequiredFieldValidator
                                            ID="reqd_name" runat="server" Display="Dynamic" SetFocusOnError="True" ErrorMessage="Name Required"
                                            ControlToValidate="Txtname"></asp:RequiredFieldValidator>
                                    </td>
                                    <td style="width: 96px; height: 31px">
                                        <asp:Label ID="Label1" runat="server" Height="19px" Width="86px" Font-Bold="True"
                                            Text="Designation"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 31px">
                                        &nbsp;<asp:TextBox ID="Txt_designation" TabIndex="10" runat="server" Height="12px"
                                            Width="110px"></asp:TextBox>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator7" runat="server" Display="Dynamic"
                                            SetFocusOnError="True" ErrorMessage="Designation Required" ControlToValidate="Txt_designation"></asp:RequiredFieldValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 31px">
                                        <asp:Label ID="Label2" runat="server" Height="19px" Width="102px" Font-Bold="True"
                                            Text="Organization"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 31px">
                                        <asp:TextBox ID="txt_organization" TabIndex="15" runat="server" Height="12px" Width="201px"></asp:TextBox>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator8" runat="server" Display="Dynamic"
                                            SetFocusOnError="True" ErrorMessage="Organization Required" ControlToValidate="Txt_organization"></asp:RequiredFieldValidator>
                                    </td>
                                    <td style="width: 96px; height: 31px">
                                        <asp:Label ID="Label3" runat="server" Height="19px" Width="88px" Font-Bold="True"
                                            Text="PAN"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 31px">
                                        <asp:TextBox ID="txt_pan" TabIndex="20" runat="server" Height="12px" Width="112px"
                                            __designer:wfdid="w33" MaxLength="10"></asp:TextBox><asp:RegularExpressionValidator
                                                ID="RegularExpressionValidator4" runat="server" __designer:wfdid="w34" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage="First 5 characters 4 digits then alphabet"
                                                ControlToValidate="txt_pan" ValidationExpression="[a-zA-Z]{5}\d{4}[a-zA-Z]"></asp:RegularExpressionValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td colspan="4">
                                        <asp:Label ID="Label4" runat="server" Width="747px" Font-Bold="True" Text="<u>ADDRESS FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DESPATCHED</u>"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 27px">
                                        <asp:Label ID="Label17" runat="server" Height="19px" Width="114px" Font-Bold="True"
                                            Text="Address-Office"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 27px">
                                        <asp:TextBox ID="Txtofficeadd1" TabIndex="25" runat="server" Height="24px" Width="272px"
                                            MaxLength="50" SkinID="RequiredTextBox"></asp:TextBox><asp:RequiredFieldValidator
                                                ID="RequiredFieldValidator5" runat="server" Height="19px" Width="155px" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage="Office Address Required" ControlToValidate="Txtofficeadd1"></asp:RequiredFieldValidator>
                                    </td>
                                    <td style="width: 96px; height: 27px">
                                        <asp:Label ID="Label18" runat="server" Height="19px" Width="64px" Font-Bold="True"
                                            Text="City"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 27px">
                                        <asp:TextBox ID="txtofficecity" TabIndex="40" runat="server" Height="13px" Width="122px"
                                            MaxLength="30" SkinID="RequiredTextBox"></asp:TextBox><asp:RequiredFieldValidator
                                                ID="RequiredFieldValidator3" runat="server" Height="19px" Width="135px" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage="Office City Required" ControlToValidate="txtofficecity"></asp:RequiredFieldValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 1px">
                                    </td>
                                    <td style="vertical-align: top; width: 371px; height: 1px">
                                        <asp:TextBox ID="Txtofficeadd2" TabIndex="30" runat="server" Height="26px" Width="273px"
                                            MaxLength="50"></asp:TextBox>
                                    </td>
                                    <td style="width: 96px; height: 1px">
                                        <asp:Label ID="Label16" runat="server" Height="19px" Width="64px" Font-Bold="True"
                                            Text="State"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 1px">
                                        &nbsp;<asp:DropDownList ID="drpcorrstate" runat="server" Height="35px" __designer:wfdid="w5"
                                            Enabled="False" DataSourceID="statedatasource" DataValueField="state_code" DataTextField="state_name">
                                        </asp:DropDownList>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator1" runat="server" Height="19px"
                                            Width="142px" Display="Dynamic" SetFocusOnError="True" ErrorMessage="Office State Required"
                                            ControlToValidate="drpcorrstate" InitialValue="Select State"></asp:RequiredFieldValidator>
                                        <asp:SqlDataSource ID="statedatasource" runat="server" SelectCommand="SELECT [state_code], [state_name] FROM [g_state_codes]"
                                            ConnectionString="<%$ ConnectionStrings:doeaccConnectionString %>" __designer:wfdid="w6">
                                        </asp:SqlDataSource>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 16px">
                                    </td>
                                    <td style="width: 371px; height: 16px">
                                        <asp:TextBox ID="Txtofficeadd3" TabIndex="35" runat="server" Height="25px" Width="274px"
                                            MaxLength="50"></asp:TextBox>
                                    </td>
                                    <td style="width: 96px; height: 16px">
                                        <asp:Label ID="Label13" runat="server" Height="19px" Width="81px" Font-Bold="True"
                                            Text="PIN Code"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 16px">
                                        <asp:TextBox ID="txtofficepin" TabIndex="50" runat="server" Height="13px" Width="86px"
                                            MaxLength="6"></asp:TextBox><asp:CompareValidator ID="Comparecorrpin" runat="server"
                                                Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid Pincode" ControlToValidate="txtofficepin"
                                                ValueToCompare="99999" Type="Integer" Operator="GreaterThan"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 24px">
                                        <asp:Label ID="Label5" runat="server" Width="131px" Font-Bold="True" Text="Address-Residence"></asp:Label>
                                    </td>
                                    <td style="vertical-align: top; width: 371px; height: 24px">
                                        <asp:TextBox ID="txtresiadd1" TabIndex="55" runat="server" Height="25px" Width="275px"
                                            MaxLength="50" SkinID="RequiredTextBox"></asp:TextBox><asp:RequiredFieldValidator
                                                ID="RequiredFieldValidator10" runat="server" Height="19px" Width="181px" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage="Residence Address Required" ControlToValidate="txtresiadd1"></asp:RequiredFieldValidator>
                                    </td>
                                    <td style="vertical-align: top; width: 96px; height: 24px">
                                        <asp:Label ID="Label7" runat="server" Height="19px" Width="64px" Font-Bold="True"
                                            Text="City"></asp:Label>
                                    </td>
                                    <td style="vertical-align: top; width: 362px; height: 24px">
                                        <asp:TextBox ID="txtresicity" TabIndex="70" runat="server" Height="13px" Width="122px"
                                            MaxLength="30" SkinID="RequiredTextBox"></asp:TextBox><asp:RequiredFieldValidator
                                                ID="RequiredFieldValidator11" runat="server" Height="19px" Width="150px" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage="Residence City Required" ControlToValidate="txtresicity"></asp:RequiredFieldValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 9px">
                                    </td>
                                    <td style="width: 371px; height: 9px">
                                        <asp:TextBox ID="txtresiadd2" TabIndex="60" runat="server" Height="25px" Width="277px"
                                            MaxLength="50"></asp:TextBox>
                                    </td>
                                    <td style="width: 96px; height: 9px">
                                        <asp:Label ID="Label10" runat="server" Height="19px" Width="64px" Font-Bold="True"
                                            Text="State"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 9px">
                                        <asp:DropDownList ID="drpresistate" TabIndex="75" runat="server" Height="35px" Width="138px"
                                            AutoPostBack="True" DataSourceID="SqlDataSource3" SkinID="RequiredDropDownList"
                                            DataValueField="state_code" DataTextField="state_name" AppendDataBoundItems="True">
                                            <asp:ListItem>Select State</asp:ListItem>
                                        </asp:DropDownList>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator12" runat="server" Height="19px"
                                            Width="159px" Display="Dynamic" SetFocusOnError="True" ErrorMessage="Residence State Required"
                                            ControlToValidate="drpresistate" InitialValue="Select State"></asp:RequiredFieldValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 18px">
                                    </td>
                                    <td style="width: 371px; height: 18px">
                                        <asp:TextBox ID="txtresiadd3" TabIndex="65" runat="server" Height="22px" Width="277px"
                                            MaxLength="50"></asp:TextBox>
                                    </td>
                                    <td style="width: 96px; height: 18px">
                                        <asp:Label ID="Label30" runat="server" Height="19px" Width="92px" Font-Bold="True"
                                            Text="PIN Code"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 18px">
                                        <asp:TextBox ID="txtresipin" TabIndex="80" runat="server" Height="13px" Width="86px"
                                            MaxLength="6" OnTextChanged="txtresipin_TextChanged"></asp:TextBox><asp:CompareValidator
                                                ID="CompareValidator3" runat="server" Display="Dynamic" SetFocusOnError="True"
                                                ErrorMessage="Invalid Pincode" ControlToValidate="txtresipin" ValueToCompare="99999"
                                                Type="Integer" Operator="GreaterThan"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="height: 16px" colspan="4">
                                        <asp:Label ID="Label6" runat="server" Width="537px" Font-Bold="True" Text="Telephone Numbers (With STD CODE)"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 16px">
                                        <asp:Label ID="Label31" runat="server" Font-Bold="True" Text="Office"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 16px">
                                        <asp:TextBox ID="Txtstd" TabIndex="90" runat="server" Height="13px" Width="49px"
                                            MaxLength="6"></asp:TextBox>-<asp:TextBox ID="Txtphone" TabIndex="95" runat="server"
                                                Height="13px" Width="84px" MaxLength="8"></asp:TextBox><asp:CompareValidator ID="CompareValidator2"
                                                    runat="server" Height="19px" Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid STD"
                                                    ControlToValidate="Txtstd" ValueToCompare="0" Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator><asp:CompareValidator
                                                        ID="CompareValidator1" runat="server" Height="19px" Display="Dynamic" SetFocusOnError="True"
                                                        ErrorMessage="Invalid Phone" ControlToValidate="Txtphone" ValueToCompare="0"
                                                        Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator>
                                    </td>
                                    <td style="width: 96px; height: 16px">
                                        <asp:Label ID="Label32" runat="server" Font-Bold="True" Text="Residence"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 16px">
                                        <asp:TextBox ID="txtresstd" TabIndex="100" runat="server" Height="13px" Width="49px"
                                            MaxLength="6"></asp:TextBox>-<asp:TextBox ID="txtresphone" TabIndex="110" runat="server"
                                                Height="13px" Width="84px" MaxLength="8"></asp:TextBox>&nbsp;
                                        <asp:CompareValidator ID="CompareValidator5" runat="server" Height="19px" Display="Dynamic"
                                            SetFocusOnError="True" ErrorMessage="Invalid STD" ControlToValidate="txtresstd"
                                            ValueToCompare="0" Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator>
                                        <asp:CompareValidator ID="CompareValidator6" runat="server" Height="19px" Display="Dynamic"
                                            SetFocusOnError="True" ErrorMessage="Invalid Phone" ControlToValidate="txtresphone"
                                            ValueToCompare="0" Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 21px">
                                        <asp:Label ID="Label34" runat="server" Width="130px" Font-Bold="True" Text="Mobile Number"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 21px">
                                        <asp:TextBox ID="Txtmobile" TabIndex="115" runat="server" Height="13px" Width="86px"
                                            MaxLength="10"></asp:TextBox>
                                        <asp:RegularExpressionValidator ID="RegularExpressionValidator2" runat="server" Height="19px"
                                            Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid Mobile" ControlToValidate="Txtmobile"
                                            ValidationExpression="\d{10}$"></asp:RegularExpressionValidator>
                                    </td>
                                    <td style="width: 96px; height: 21px">
                                        <asp:Label ID="Label36" runat="server" Width="34px" Font-Bold="True" Text="FAX"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 21px">
                                        <asp:TextBox ID="txtfaxno" TabIndex="120" runat="server" Height="13px" Width="84px"
                                            MaxLength="8"></asp:TextBox>
                                        <asp:CompareValidator ID="CompareValidator8" runat="server" Height="19px" Display="Dynamic"
                                            SetFocusOnError="True" ErrorMessage="Invalid Fax no." ControlToValidate="txtfaxno"
                                            ValueToCompare="0" Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 21px">
                                        <asp:Label ID="Label37" runat="server" Font-Bold="True" Text="E-Mail ID"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 21px">
                                        <asp:TextBox ID="Txtemail" TabIndex="125" runat="server" Height="25px" Width="280px"></asp:TextBox><asp:RegularExpressionValidator
                                            ID="RegularExpressionValidator1" runat="server" Display="Dynamic" SetFocusOnError="True"
                                            ErrorMessage="Invalid Email" ControlToValidate="Txtemail" ValidationExpression="\w+([-+.']\w+)*@\w+([-.]\w+)*\.\w+([-.]\w+)*"></asp:RegularExpressionValidator>
                                    </td>
                                    <td style="width: 96px; height: 21px">
                                        <asp:Label ID="Label25" runat="server" Width="137px" Font-Bold="True" Text="Preferred address for correspondence"
                                            __designer:wfdid="w5"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 21px">
                                        <asp:DropDownList ID="drp_pref_address" TabIndex="85" runat="server" __designer:wfdid="w6"
                                            AppendDataBoundItems="True">
                                            <asp:ListItem Value="S">Select</asp:ListItem>
                                            <asp:ListItem Selected="True" Value="R">Residence</asp:ListItem>
                                            <asp:ListItem Value="V">Venue</asp:ListItem>
                                            <asp:ListItem Value="O">Office</asp:ListItem>
                                        </asp:DropDownList>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator16" runat="server" __designer:wfdid="w1"
                                            SetFocusOnError="True" ErrorMessage="Residence Required" ControlToValidate="drp_pref_address"
                                            InitialValue="S"></asp:RequiredFieldValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="height: 21px" colspan="4">
                                        <asp:Label ID="Label38" runat="server" Width="773px" Font-Bold="True" Text="ALTERNATE OFFICIAL<br> (<u>Details of the official who will be looking after the examination in the absence of the Examination Superintendent</u>)"
                                            ForeColor="#C00000"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 21px">
                                        <asp:Label ID="Label24" runat="server" Height="19px" Width="155px" Font-Bold="True"
                                            Text="Name"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 21px">
                                        <asp:TextBox ID="txtalternate" TabIndex="130" runat="server" Height="12px" Width="225px"></asp:TextBox>
                                    </td>
                                    <td style="width: 96px; height: 21px">
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator13" runat="server" Width="127px"
                                            Display="Dynamic" SetFocusOnError="True" ErrorMessage="Name Required" ControlToValidate="txtalternate"></asp:RequiredFieldValidator>
                                    </td>
                                    <td style="width: 362px; height: 21px">
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 112px; height: 17px">
                                        <asp:Label ID="Label39" runat="server" Width="160px" Font-Bold="True" Text="Telephone Number"></asp:Label>
                                    </td>
                                    <td style="width: 371px; height: 17px">
                                        <asp:TextBox ID="txtalternatestd" TabIndex="135" runat="server" Height="13px" Width="49px"
                                            MaxLength="6"></asp:TextBox>-<asp:TextBox ID="txtalternatephone" TabIndex="140" runat="server"
                                                Height="13px" Width="84px" MaxLength="8"></asp:TextBox><asp:CompareValidator ID="CompareValidator9"
                                                    runat="server" Height="19px" Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid STD"
                                                    ControlToValidate="txtalternatestd" ValueToCompare="0" Type="Integer" Operator="GreaterThan"></asp:CompareValidator><asp:CompareValidator
                                                        ID="CompareValidator10" runat="server" Height="19px" Display="Dynamic" SetFocusOnError="True"
                                                        ErrorMessage="Invalid Phone" ControlToValidate="txtalternatephone" ValueToCompare="0"
                                                        Type="Integer" Operator="GreaterThan"></asp:CompareValidator>
                                    </td>
                                    <td style="width: 96px; height: 17px">
                                        <asp:Label ID="Label40" runat="server" Width="155px" Font-Bold="True" Text="Mobile Number"
                                            __designer:wfdid="w2"></asp:Label>
                                    </td>
                                    <td style="width: 362px; height: 17px">
                                        <asp:TextBox ID="txtalternatemobile" TabIndex="145" runat="server" Height="13px"
                                            Width="86px" __designer:wfdid="w3" MaxLength="10"></asp:TextBox><asp:RegularExpressionValidator
                                                ID="RegularExpressionValidator3" runat="server" Height="19px" __designer:wfdid="w4"
                                                Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid Mobile" ControlToValidate="txtalternatemobile"
                                                ValidationExpression="\d{10}$"></asp:RegularExpressionValidator>
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                    </asp:View>
                    <asp:View ID="View2" OnActivate="View2_Activate" runat="server">
                        <table style="vertical-align: top; width: 930px; background-color: #ffffcc">
                            <tbody>
                                <tr>
                                    <td colspan="4">
                                        <asp:Label ID="lbl_message_finance" runat="server" Width="953px" Font-Bold="True"
                                            Text="Select staff member to enter / see financial details"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 30px">
                                        <asp:Label ID="lbl_pref" runat="server" Width="127px" Font-Bold="True" Visible="False"
                                            Text="Preference for receipt of advance"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 30px">
                                        <asp:DropDownList ID="drp_pref" TabIndex="5" runat="server" Width="176px" Visible="False"
                                            AutoPostBack="True" OnSelectedIndexChanged="drp_pref_SelectedIndexChanged" DataSourceID="preftypeDataSource"
                                            DataValueField="mode_advance_receipt" DataTextField="description">
                                            <asp:ListItem Value="0">Select</asp:ListItem>
                                        </asp:DropDownList>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator15" runat="server" Width="133px"
                                            Display="Dynamic" SetFocusOnError="True" ErrorMessage="Preference Required" ControlToValidate="drp_acctype"
                                            InitialValue="Select"></asp:RequiredFieldValidator>
                                    </td>
                                    <td style="width: 218px; height: 30px">
                                        <asp:Label ID="lbl_multicity" runat="server" Height="39px" Width="192px" Font-Bold="True"
                                            Visible="False" Text="MultiCity Cheque/DD should be  drawn in favour of"></asp:Label>
                                    </td>
                                    <td style="width: 209px; height: 30px">
                                        <asp:TextBox ID="txtmulticity" TabIndex="10" runat="server" Width="180px" Visible="False"></asp:TextBox>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="border-top-style: solid; border-right-style: solid; border-left-style: solid;
                                        height: 21px; text-align: center; border-bottom-style: solid" colspan="4">
                                        <asp:Label ID="lbl_funds" runat="server" Font-Bold="True" Text="<u>For Electronic Transfer of Funds (Core Banking System)</u>"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="vertical-align: top; width: 148px; height: 3px">
                                        <asp:Label Style="vertical-align: top" ID="lblaccname" runat="server" Width="160px"
                                            Font-Bold="True" Visible="False" Text="Name of A/C Holder"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 3px">
                                        <asp:TextBox ID="txt_accname" TabIndex="15" runat="server" Width="176px" Visible="False"></asp:TextBox>
                                    </td>
                                    <td style="vertical-align: top; width: 218px; height: 3px">
                                        <asp:Label ID="lblacctype" runat="server" Width="173px" Font-Bold="True" Visible="False"
                                            Text="Account Type (SB/CS)"></asp:Label>
                                    </td>
                                    <td style="vertical-align: top; width: 209px; height: 3px">
                                        <asp:DropDownList ID="drp_acctype" TabIndex="20" runat="server" Width="187px" Visible="False"
                                            DataSourceID="acctypedatasource" DataValueField="account_type" DataTextField="account_desc"
                                            AppendDataBoundItems="True">
                                            <asp:ListItem Value="0">Select</asp:ListItem>
                                        </asp:DropDownList>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 1px">
                                        <asp:Label ID="lbl_accbank" runat="server" Width="135px" Font-Bold="True" Visible="False"
                                            Text="Name of the Bank"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 1px">
                                        <asp:DropDownList ID="drp_bank" TabIndex="25" runat="server" Width="173px" Visible="False"
                                            AutoPostBack="True" DataSourceID="SqlDataSource11" SkinID="RequiredDropDownList"
                                            DataValueField="bank_code" DataTextField="bank_name" AppendDataBoundItems="True">
                                            <asp:ListItem Selected="True" Value="0">Select </asp:ListItem>
                                        </asp:DropDownList>
                                        &nbsp;&nbsp;
                                    </td>
                                    <td style="width: 218px; height: 1px">
                                        <asp:Label ID="lbl_accbranch" runat="server" Width="99px" Font-Bold="True" Visible="False"
                                            Text="Branch Name"></asp:Label>
                                    </td>
                                    <td style="width: 209px; height: 1px">
                                        <asp:TextBox ID="txt_accbranch" TabIndex="30" runat="server" Width="191px" Visible="False"></asp:TextBox>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 16px">
                                        <asp:Label ID="lbl_accno" runat="server" Width="138px" Font-Bold="True" Visible="False"
                                            Text="Account Number"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 16px">
                                        <asp:TextBox ID="txt_accno" TabIndex="35" runat="server" Width="205px" Visible="False"
                                            MaxLength="18"></asp:TextBox>
                                        <asp:CompareValidator ID="CompareValidator13" runat="server" __designer:wfdid="w18"
                                            ErrorMessage="Should be number" ControlToValidate="txt_accno" Type="Double" Operator="DataTypeCheck"></asp:CompareValidator>
                                    </td>
                                    <td style="width: 218px; height: 16px">
                                        <asp:Label ID="lbl_ifsc" runat="server" Width="94px" Font-Bold="True" Visible="False"
                                            Text="IFSC Code"></asp:Label>
                                    </td>
                                    <td style="width: 209px; height: 16px">
                                        <asp:TextBox ID="txt_ifsc" TabIndex="40" runat="server" Width="193px" Visible="False"
                                            MaxLength="20"></asp:TextBox>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 18px">
                                        <asp:Label ID="lbl_city" runat="server" Height="19px" Width="64px" Font-Bold="True"
                                            Visible="False" Text="City"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 18px">
                                        <asp:TextBox ID="txt_acccity" TabIndex="45" runat="server" Height="13px" Width="176px"
                                            Visible="False" MaxLength="30" SkinID="RequiredTextBox"></asp:TextBox>
                                    </td>
                                    <td style="width: 218px; height: 18px">
                                    </td>
                                    <td style="width: 209px; height: 18px">
                                    </td>
                                </tr>
                                <tr>
                                    <td style="border-top-style: solid; border-right-style: solid; border-left-style: solid;
                                        height: 18px; text-align: center; border-bottom-style: solid" colspan="4">
                                        <asp:Label Style="text-align: center" ID="lbl_accom" runat="server" Font-Bold="True"
                                            Visible="False" Text="Accomodation Details" Font-Underline="True" __designer:wfdid="w1"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 19px" colspan="1">
                                        <asp:Label ID="lbl_room_rent" runat="server" Font-Bold="True" Visible="False" Text="Room Rent"
                                            __designer:wfdid="w2"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 19px" colspan="1">
                                        <asp:TextBox ID="txt_room_rent" TabIndex="50" runat="server" Width="58px" Visible="False"
                                            __designer:wfdid="w5"></asp:TextBox><asp:CompareValidator ID="CompareValidator17"
                                                runat="server" Width="151px" __designer:wfdid="w6" ErrorMessage="Should be number"
                                                ControlToValidate="txt_room_rent" Type="Integer" Operator="DataTypeCheck"></asp:CompareValidator>
                                    </td>
                                    <td style="width: 218px; height: 19px" colspan="1">
                                        <asp:Label ID="lbl_no_of_rooms" runat="server" Font-Bold="True" Visible="False" Text="No. of rooms"
                                            __designer:wfdid="w8"></asp:Label>
                                    </td>
                                    <td style="height: 19px">
                                        &nbsp;<asp:TextBox ID="txt_no_of_rooms" TabIndex="55" runat="server" Width="81px"
                                            Visible="False" __designer:wfdid="w10"></asp:TextBox><asp:CompareValidator ID="CompareValidator18"
                                                runat="server" Width="120px" __designer:wfdid="w11" ErrorMessage="Should be number"
                                                ControlToValidate="txt_no_of_rooms" Type="Integer" Operator="DataTypeCheck"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 19px" colspan="1">
                                        <asp:Label ID="lbl_accom_in_favour" runat="server" Width="190px" Font-Bold="True"
                                            Visible="False" Text="Accomodation in favour of" __designer:wfdid="w2"></asp:Label>
                                    </td>
                                    <td style="height: 19px" colspan="2">
                                        <asp:TextBox ID="txt_accom_in_favour" TabIndex="60" runat="server" Width="454px"
                                            Visible="False" __designer:wfdid="w1"></asp:TextBox>
                                    </td>
                                    <td style="height: 19px">
                                    </td>
                                </tr>
                                <tr>
                                    <td style="border-top-style: solid; border-right-style: solid; border-left-style: solid;
                                        height: 19px; text-align: center; text-decoration: underline; border-bottom-style: solid"
                                        colspan="4">
                                        <asp:Label ID="lbl_additional" runat="server" Font-Bold="True" Visible="False" Text="Additional Advance"
                                            __designer:wfdid="w4"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 19px" colspan="1">
                                        <asp:Label ID="lbl_advance_in_favour" runat="server" Font-Bold="True" Visible="False"
                                            Text="Advance in favour of" __designer:wfdid="w12"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 19px" colspan="1">
                                        <asp:TextBox ID="txt_advance_in_favour" TabIndex="65" runat="server" Width="176px"
                                            Visible="False" __designer:wfdid="w13"></asp:TextBox>
                                    </td>
                                    <td style="width: 218px; height: 19px" colspan="1">
                                        <asp:Label ID="lbl_advance_amount" runat="server" Font-Bold="True" Visible="False"
                                            Text="Advance Amount (in Rs.)" __designer:wfdid="w15"></asp:Label>
                                    </td>
                                    <td style="height: 19px">
                                        <asp:TextBox ID="txt_advance_amount" TabIndex="70" runat="server" Width="99px" Visible="False"
                                            __designer:wfdid="w16"></asp:TextBox>&nbsp;<asp:CompareValidator ID="CompareValidator19"
                                                runat="server" Width="117px" __designer:wfdid="w17" ErrorMessage="Should be number"
                                                ControlToValidate="txt_advance_amount" Type="Integer" Operator="DataTypeCheck"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 19px" colspan="1">
                                        <asp:Label ID="lbl_advance_purpose" runat="server" Font-Bold="True" Visible="False"
                                            Text="Advance required for" __designer:wfdid="w12"></asp:Label>
                                    </td>
                                    <td style="width: 222px; height: 19px" colspan="1">
                                        <asp:TextBox ID="txt_advance_purpose" TabIndex="75" runat="server" Width="176px"
                                            Visible="False" __designer:wfdid="w19"></asp:TextBox>
                                    </td>
                                    <td style="width: 218px; height: 19px" colspan="1">
                                        <asp:Label ID="lbl_remarks" runat="server" Font-Bold="True" Visible="False" Text="Any other remarks"
                                            __designer:wfdid="w15"></asp:Label>
                                    </td>
                                    <td style="height: 19px">
                                        <asp:TextBox ID="txt_remarks" TabIndex="80" runat="server" Visible="False" __designer:wfdid="w21"></asp:TextBox>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 148px; height: 10px" colspan="1">
                                        <asp:SqlDataSource ID="preftypeDataSource" runat="server" SelectCommand="select 0 mode_advance_receipt,'Select' [description]&#13;&#10;union&#13;&#10;SELECT [mode_advance_receipt], [description] FROM [g_mode_advance_receipt]"
                                            ConnectionString="<%$ ConnectionStrings:ExamConnectionString %>" __designer:wfdid="w22">
                                        </asp:SqlDataSource>
                                    </td>
                                    <td style="width: 222px; height: 10px" colspan="1">
                                        <asp:SqlDataSource ID="SqlDataSource11" runat="server" SelectCommand="SELECT [bank_code], [bank_name] FROM [g_bank_codes]"
                                            ConnectionString="<%$ ConnectionStrings:doeaccConnectionString %>" __designer:wfdid="w23">
                                        </asp:SqlDataSource>
                                    </td>
                                    <td style="width: 218px; height: 10px" colspan="1">
                                        <asp:SqlDataSource ID="acctypedatasource" runat="server" SelectCommand="SELECT [account_type], [account_desc] FROM [g_bank_account_types]"
                                            ConnectionString="<%$ ConnectionStrings:ExamConnectionString %>" __designer:wfdid="w24">
                                        </asp:SqlDataSource>
                                    </td>
                                    <td style="height: 10px">
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                    </asp:View>
                    <asp:View ID="View3" OnActivate="View3_Activate" runat="server">
                        <table style="vertical-align: top; width: 930px; background-color: #ffffcc">
                            <tbody>
                                <tr>
                                    <td style="height: 146px" colspan="4">
                                        <asp:GridView ID="grd_venue" runat="server" Height="158px" Font-Size="Small" Width="930px"
                                            BorderWidth="1px" BorderStyle="None" BackColor="#DEBA84" BorderColor="#DEBA84"
                                            OnSelectedIndexChanged="grd_venue_SelectedIndexChanged" DataKeyNames="venue_code"
                                            AutoGenerateSelectButton="True" CellPadding="3" CellSpacing="2" DataSourceID="SqlDataSource1"
                                            AutoGenerateColumns="False" OnRowDataBound="grd_venue_RowDataBound">
                                            <FooterStyle BackColor="#F7DFB5" ForeColor="#8C4510"></FooterStyle>
                                            <Columns>
                                                <asp:BoundField ReadOnly="True" DataField="centre_numeric" Visible="False" SortExpression="centre_numeric"
                                                    HeaderText="centre_numeric"></asp:BoundField>
                                                <asp:TemplateField SortExpression="venue_code" Visible="False" HeaderText="venue_code">
                                                    <EditItemTemplate>
                                                        <asp:Label ID="Label1" runat="server" Text='<%# Eval("venue_code") %>'></asp:Label>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="Label1" runat="server" Text='<%# Bind("venue_code") %>' __designer:wfdid="w1"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField SortExpression="venue_add1" HeaderText="Venue Address">
                                                    <EditItemTemplate>
                                                        <asp:TextBox runat="server" Text='<%# Bind("venue_add1") %>' ID="TextBox2"></asp:TextBox>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="Label2" runat="server" Text='<%# Bind("venue_add1") %>'></asp:Label>
                                                        <asp:Label ID="Label11" runat="server" Text='<%# Eval("venue_add2") %>'></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:BoundField DataField="venue_city" SortExpression="venue_city" HeaderText="Venue City">
                                                </asp:BoundField>
                                                <asp:TemplateField SortExpression="venue_state" Visible="False" HeaderText="Venue State">
                                                    <EditItemTemplate>
                                                        <asp:TextBox runat="server" Text='<%# Bind("venue_state") %>' ID="TextBox1"></asp:TextBox>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        &nbsp;<asp:TextBox ID="TextBox2" runat="server" Text='<%# Bind("venue_state") %>'></asp:TextBox>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:BoundField DataField="venue_seating_capacity" SortExpression="venue_seating_capacity"
                                                    HeaderText="Seating Capacity"></asp:BoundField>
                                                <asp:TemplateField HeaderText="Superintendent">
                                                    <ItemTemplate>
                                                        &nbsp;<asp:TextBox ID="Txt_super" runat="server" __designer:wfdid="w2" Enabled="False"></asp:TextBox>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="Already Selected&lt;br&gt;(Uncheck to deselect for current exam)">
                                                    <ItemStyle HorizontalAlign="Center"></ItemStyle>
                                                    <ItemTemplate>
                                                        <asp:CheckBox ID="chk_already_selected" runat="server" AutoPostBack="True" OnCheckedChanged="chk_already_selected_CheckedChanged">
                                                        </asp:CheckBox>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField Visible="False" HeaderText="Staff Code">
                                                    <ItemTemplate>
                                                        <asp:Label ID="Lbl_sup" runat="server" Width="43px" Visible="False" __designer:wfdid="w3"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField Visible="False" HeaderText="levels">
                                                    <ItemTemplate>
                                                        <asp:Label ID="Lbl_levels" runat="server" Width="47px" __designer:wfdid="w4"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                            </Columns>
                                            <RowStyle BackColor="#FFF7E7" ForeColor="#8C4510"></RowStyle>
                                            <EmptyDataTemplate>
                                                Enter details of venue
                                            </EmptyDataTemplate>
                                            <SelectedRowStyle BackColor="#738A9C" ForeColor="White" Font-Bold="True"></SelectedRowStyle>
                                            <PagerStyle ForeColor="#8C4510" HorizontalAlign="Center"></PagerStyle>
                                            <HeaderStyle BackColor="#A55129" ForeColor="White" Font-Bold="True"></HeaderStyle>
                                        </asp:GridView>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="height: 39px" colspan="4">
                                        <strong><span style="text-decoration: underline">ADDRESS OF VENUE WHERE EXAMINATION
                                            WOULD BE HELD ALONGWITH A PERMANENT LANDMARK (IF ANY) </span></strong>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 42px; height: 5px">
                                        <asp:Label ID="Label9" runat="server" Height="19px" Width="119px" Font-Bold="True"
                                            Text="Address"></asp:Label>
                                    </td>
                                    <td style="width: 177px; height: 5px">
                                        <asp:TextBox ID="txtvenueadd1" TabIndex="5" runat="server" Height="13px" Width="372px"
                                            MaxLength="50" SkinID="RequiredTextBox"></asp:TextBox><asp:RequiredFieldValidator
                                                ID="RequiredFieldValidator2" runat="server" Height="19px" Width="120px" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage="Address Required" ControlToValidate="txtvenueadd1"></asp:RequiredFieldValidator>
                                    </td>
                                    <td style="width: 61px; height: 5px">
                                        <asp:Label ID="Label14" runat="server" Height="19px" Width="64px" Font-Bold="True"
                                            Text="City"></asp:Label>
                                    </td>
                                    <td style="width: 145px; height: 5px">
                                        <asp:TextBox ID="txtvenuecity" TabIndex="20" runat="server" Height="13px" Width="119px"
                                            MaxLength="30" SkinID="RequiredTextBox"></asp:TextBox><asp:RequiredFieldValidator
                                                ID="RequiredFieldValidator4" runat="server" Height="19px" Width="88px" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage=" City Required" ControlToValidate="txtvenuecity"></asp:RequiredFieldValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 42px; height: 14px">
                                    </td>
                                    <td style="width: 177px; height: 14px">
                                        <asp:TextBox ID="txtvenueadd2" TabIndex="10" runat="server" Width="372px"></asp:TextBox>
                                    </td>
                                    <td style="width: 61px; height: 14px">
                                        <asp:Label ID="Label15" runat="server" Height="19px" Width="64px" Font-Bold="True"
                                            Text="State"></asp:Label>
                                    </td>
                                    <td style="width: 145px; height: 14px">
                                        <asp:DropDownList ID="drp_venuestate" TabIndex="25" runat="server" Height="20px"
                                            Width="138px" AutoPostBack="True" Enabled="False" DataSourceID="SqlDataSource3"
                                            SkinID="RequiredDropDownList" DataValueField="state_code" DataTextField="state_name"
                                            AppendDataBoundItems="True">
                                            <asp:ListItem>Select State</asp:ListItem>
                                        </asp:DropDownList>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator6" runat="server" Height="19px"
                                            Width="95px" Display="Dynamic" SetFocusOnError="True" ErrorMessage="State Required"
                                            ControlToValidate="drp_venuestate" InitialValue="Select State"></asp:RequiredFieldValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 42px; height: 35px">
                                    </td>
                                    <td style="width: 177px; height: 35px">
                                        <asp:TextBox ID="txtvenueadd3" TabIndex="15" runat="server" Width="375px"></asp:TextBox>
                                    </td>
                                    <td style="width: 61px; height: 35px">
                                        <asp:Label ID="Label19" runat="server" Height="19px" Width="67px" Font-Bold="True"
                                            Text="PIN Code"></asp:Label>
                                    </td>
                                    <td style="width: 145px; height: 35px">
                                        <asp:TextBox ID="txtvenuepin" TabIndex="30" runat="server" Height="13px" Width="86px"
                                            MaxLength="6"></asp:TextBox>
                                        <asp:CompareValidator ID="CompareValidator4" runat="server" Display="Dynamic" SetFocusOnError="True"
                                            ErrorMessage="Invalid Pincode" ControlToValidate="txtvenuepin" ValueToCompare="99999"
                                            Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 42px; height: 36px">
                                        <asp:Label ID="Label20" runat="server" Width="129px" Font-Bold="True" Text="Venue Phone<br> With STD Code"></asp:Label>
                                    </td>
                                    <td style="width: 177px; height: 36px">
                                        <asp:TextBox ID="txtvenuestd" TabIndex="35" runat="server" Height="13px" Width="49px"
                                            MaxLength="6"></asp:TextBox>-<asp:TextBox ID="txtvenuephone" TabIndex="40" runat="server"
                                                Height="13px" Width="84px" MaxLength="8"></asp:TextBox>
                                        <asp:CompareValidator ID="CompareValidator7" runat="server" Height="19px" Display="Dynamic"
                                            SetFocusOnError="True" ErrorMessage="Invalid STD" ControlToValidate="txtvenuestd"
                                            ValueToCompare="0" Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator>
                                        <asp:CompareValidator ID="CompareValidator11" runat="server" Height="19px" BorderStyle="Groove"
                                            Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid Phone" ControlToValidate="txtvenuephone"
                                            ValueToCompare="0" Type="Integer" Operator="GreaterThanEqual"></asp:CompareValidator>&nbsp;&nbsp;&nbsp;&nbsp;
                                    </td>
                                    <td style="width: 61px; height: 36px">
                                        <asp:Label ID="Label21" runat="server" Font-Bold="True" Text="FAX"></asp:Label>
                                    </td>
                                    <td style="width: 145px; height: 36px">
                                        <asp:TextBox ID="txtvenuefax" TabIndex="45" runat="server" Height="13px" Width="84px"
                                            MaxLength="8"></asp:TextBox>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 42px; height: 30px">
                                        <asp:Label ID="Label26" runat="server" Width="109px" Font-Bold="True" Text="E Mail Id"
                                            __designer:wfdid="w5"></asp:Label>
                                    </td>
                                    <td style="width: 177px; height: 30px">
                                        &nbsp;<asp:TextBox ID="txt_emailid" TabIndex="50" runat="server" Height="35px" Width="298px"
                                            __designer:wfdid="w6"></asp:TextBox>
                                        <asp:RegularExpressionValidator ID="RegularExpressionValidator5" runat="server" Width="95px"
                                            __designer:wfdid="w7" Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid Email id"
                                            ControlToValidate="txt_emailid" ValidationExpression="\w+([-+.']\w+)*@\w+([-.]\w+)*\.\w+([-.]\w+)*"></asp:RegularExpressionValidator>
                                    </td>
                                    <td style="width: 61px; height: 30px">
                                        <asp:Label ID="Label23" runat="server" Width="175px" Font-Bold="True" Visible="False"
                                            Text="Max. students that can be accomodated per session" __designer:wfdid="w2"></asp:Label>
                                    </td>
                                    <td style="width: 145px; height: 30px">
                                        <asp:TextBox ID="txt_venue_capacity" TabIndex="55" runat="server" Width="53px" Visible="False"
                                            __designer:wfdid="w3"></asp:TextBox><asp:CompareValidator ID="CompareValidator16"
                                                runat="server" Width="209px" Visible="False" __designer:wfdid="w4" Display="Dynamic"
                                                SetFocusOnError="True" ErrorMessage="Venue capacity should be numeric" ControlToValidate="txt_venue_capacity"
                                                Type="Integer" Operator="DataTypeCheck"></asp:CompareValidator>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 42px; height: 30px">
                                        <asp:Label ID="Label27" runat="server" Height="19px" Width="143px" Font-Bold="True"
                                            Text="Exam Superintendent" __designer:wfdid="w5"></asp:Label>
                                    </td>
                                    <td style="width: 177px; height: 30px">
                                        <asp:DropDownList ID="Drp_sup" TabIndex="60" runat="server" Width="158px" __designer:wfdid="w4"
                                            DataSourceID="SqlDataSource2" DataValueField="staff_code" DataTextField="staff_name"
                                            AppendDataBoundItems="True">
                                            <asp:ListItem Value="0">Select</asp:ListItem>
                                        </asp:DropDownList>
                                        <asp:RequiredFieldValidator ID="RequiredFieldValidator14" runat="server" __designer:wfdid="w8"
                                            Display="Dynamic" SetFocusOnError="True" ErrorMessage="Superintendent Required"
                                            ControlToValidate="Drp_sup" InitialValue="0"></asp:RequiredFieldValidator>
                                        <asp:CustomValidator ID="CustomValidator2" runat="server" __designer:wfdid="w2" Display="Dynamic"
                                            SetFocusOnError="True" ErrorMessage="Already Allocated" ControlToValidate="Drp_sup"
                                            OnServerValidate="CustomValidator2_ServerValidate"></asp:CustomValidator>
                                        <asp:SqlDataSource ID="SqlDataSource2" runat="server" SelectCommand="select staff_name,staff_code from e_staff_personal_details&#13;&#10;where whether_active='Y' and staff_type =(select &#13;&#10;activity_value  from e_parameters where activity_id=203)&#13;&#10;and centre_numeric= @centre_numeric "
                                            ConnectionString="<%$ ConnectionStrings:ExamConnectionString %>" __designer:wfdid="w7">
                                            <SelectParameters>
                                                <asp:ControlParameter ControlID="Drp_centre" PropertyName="SelectedValue" Name="centre_numeric">
                                                </asp:ControlParameter>
                                            </SelectParameters>
                                        </asp:SqlDataSource>
                                    </td>
                                    <td style="width: 61px; height: 30px">
                                        <asp:Label ID="Label28" runat="server" Height="44px" Width="176px" Font-Bold="True"
                                            Text="Levels for which exam is to be conducted" __designer:wfdid="w5"></asp:Label>
                                    </td>
                                    <td style="width: 145px; height: 30px">
                                        <asp:TextBox ID="txt_levels" TabIndex="65" runat="server" Width="67px" __designer:wfdid="w26"
                                            MaxLength="4"></asp:TextBox><strong>(OABC)<br />
                                                <asp:RequiredFieldValidator ID="RequiredFieldValidator9" runat="server" __designer:wfdid="w27"
                                                    Display="Dynamic" SetFocusOnError="True" ErrorMessage="Levels Required" ControlToValidate="txt_levels"></asp:RequiredFieldValidator><br />
                                                <asp:CustomValidator ID="CustomValidator1" runat="server" __designer:wfdid="w1" Display="Dynamic"
                                                    SetFocusOnError="True" ErrorMessage="Invalid Modules" ControlToValidate="txt_levels"
                                                    OnServerValidate="CustomValidator1_ServerValidate"></asp:CustomValidator></strong>
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                    </asp:View>
                    <asp:View ID="View4" OnActivate="View4_Activate" runat="server">
                        <table style="width: 930px">
                            <tbody>
                                <tr>
                                    <td style="width: 930px; height: 13px">
                                        <asp:Label ID="Label22" runat="server" Width="732px" Font-Bold="True" Text="Maximum number of candidates which may have to be accomodated each day"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 930px; height: 21px">
                                        <asp:Label ID="lbl_venueaddress" runat="server" Font-Bold="True" Text="Venue :- "
                                            Font-Underline="True" __designer:wfdid="w7"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 930px; height: 21px">
                                        <asp:Label ID="Label29" runat="server" Font-Bold="True" Text="Capacity :" __designer:wfdid="w15"></asp:Label>
                                        <asp:TextBox ID="Txt_capacity" runat="server" Width="63px" __designer:wfdid="w16"></asp:TextBox>
                                        <asp:RegularExpressionValidator ID="RegularExpressionValidator6" runat="server" __designer:wfdid="w17"
                                            Display="Dynamic" SetFocusOnError="True" ErrorMessage="Invalid Capacity Entered"
                                            ControlToValidate="Txt_capacity" ValidationExpression="\d{1,4}"></asp:RegularExpressionValidator>
                                        <asp:Button ID="Button2" runat="server" Text="Fill Capacities" __designer:wfdid="w18"
                                            OnClick="Button2_Click"></asp:Button>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="width: 930px; height: 21px">
                                        <asp:GridView ID="grd_capacity" runat="server" Height="124px" Font-Size="Small" Width="930px"
                                            BorderWidth="1px" BorderStyle="None" BackColor="#DEBA84" BorderColor="#DEBA84"
                                            OnSelectedIndexChanged="grd_capacity_SelectedIndexChanged" CellPadding="3" CellSpacing="2"
                                            DataSourceID="venuecapacitydatasource" AutoGenerateColumns="False" OnRowDataBound="grd_capacity_RowDataBound">
                                            <FooterStyle BackColor="#F7DFB5" ForeColor="#8C4510"></FooterStyle>
                                            <Columns>
                                                <asp:TemplateField SortExpression="venue_identity" Visible="False" HeaderText="venue_identity">
                                                    <EditItemTemplate>
                                                        <asp:Label runat="server" Text='<%# Eval("venue_identity") %>' ID="Label1"></asp:Label>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="lbl_videntity" runat="server" Text='<%# Bind("venue_identity") %>'
                                                            __designer:wfdid="w19"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField SortExpression="level_code" HeaderText="Level">
                                                    <EditItemTemplate>
                                                        <asp:Label runat="server" Text='<%# Eval("level_code") %>' ID="Label2"></asp:Label>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="lbl_lvl" runat="server" Text='<%# Bind("level_code") %>' __designer:wfdid="w14"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField SortExpression="exam_date" HeaderText="Exam Date">
                                                    <EditItemTemplate>
                                                        <asp:Label runat="server" Text='<%# Eval("exam_date") %>' ID="Label3"></asp:Label>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="lbl_exam" runat="server" Text='<%# Bind("exam_date") %>' __designer:wfdid="w12"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField SortExpression="session" HeaderText="Session">
                                                    <EditItemTemplate>
                                                        <asp:Label runat="server" Text='<%# Eval("session") %>' ID="Label4"></asp:Label>
                                                    </EditItemTemplate>
                                                    <ItemTemplate>
                                                        <asp:Label ID="lbl_session" runat="server" Text='<%# Bind("session") %>' __designer:wfdid="w13"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField SortExpression="capacity" HeaderText="Capacity">
                                                    <EditItemTemplate>
                                                        <asp:TextBox runat="server" Text='<%# Bind("capacity") %>' ID="TextBox1"></asp:TextBox>
                                                    </EditItemTemplate>
                                                    <ItemStyle HorizontalAlign="Center"></ItemStyle>
                                                    <ItemTemplate>
                                                        <asp:TextBox ID="txt_capacity" runat="server" Width="81px" Text='<%# bind("capacity") %>'
                                                            __designer:wfdid="w20" MaxLength="4"></asp:TextBox>
                                                        <asp:CompareValidator ID="CompareValidator15" runat="server" __designer:wfdid="w21"
                                                            Display="Dynamic" SetFocusOnError="True" ErrorMessage="Only integers allowed"
                                                            ControlToValidate="txt_capacity" Type="Integer" Operator="DataTypeCheck"></asp:CompareValidator>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                            </Columns>
                                            <RowStyle BackColor="#FFF7E7" ForeColor="#8C4510"></RowStyle>
                                            <SelectedRowStyle BackColor="#738A9C" ForeColor="White" Font-Bold="True"></SelectedRowStyle>
                                            <PagerStyle ForeColor="#8C4510" HorizontalAlign="Center"></PagerStyle>
                                            <HeaderStyle BackColor="#A55129" ForeColor="White" Font-Bold="True"></HeaderStyle>
                                        </asp:GridView>
                                        <asp:SqlDataSource ID="venuecapacitydatasource" runat="server" SelectCommand="SELECT level_order, [venue_identity], e_venues_capacity.[level_code] as level_code, convert(varchar,[exam_date],103) as exam_date, e_venues_capacity.[session] as session, [capacity] FROM [e_venues_capacity],g_level_exam_sessions  where venue_identity=(select venue_identity from e_exam_venues where venue_code=@venue_code and centre_numeric=@centre_numeric and exam_month=@exam_month and exam_year=@exam_year)   and e_venues_capacity.level_code=g_level_exam_sessions.level_code and e_venues_capacity.session=g_level_exam_sessions.session_code order by level_order,exam_date,session desc"
                                            ConnectionString="<%$ ConnectionStrings:ExamConnectionString %>">
                                            <SelectParameters>
                                                <asp:ControlParameter PropertyName="SelectedValue" Name="venue_code" ControlID="grd_venue">
                                                </asp:ControlParameter>
                                                <asp:ControlParameter PropertyName="SelectedValue" Name="centre_numeric" ControlID="Drp_centre">
                                                </asp:ControlParameter>
                                                <asp:SessionParameter SessionField="next_exam_month" Name="exam_month"></asp:SessionParameter>
                                                <asp:SessionParameter SessionField="next_exam_year" Name="exam_year"></asp:SessionParameter>
                                            </SelectParameters>
                                        </asp:SqlDataSource>
                                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" SelectCommand="SELECT  [centre_numeric], [venue_code], [venue_add1],[venue_add2], [venue_city],[venue_state],[venue_seating_capacity]  FROM [e_venues_mas] WHERE ([centre_numeric] = @centre_numeric) and whether_active='Y'"
                                            ConnectionString="<%$ ConnectionStrings:ExamConnectionString %>" __designer:wfdid="w5">
                                            <SelectParameters>
                                                <asp:ControlParameter PropertyName="SelectedValue" Type="Decimal" Name="centre_numeric"
                                                    ControlID="Drp_centre"></asp:ControlParameter>
                                            </SelectParameters>
                                        </asp:SqlDataSource>
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                    </asp:View>
                </asp:MultiView>
            </div>
            <table>
                <tbody>
                    <tr>
                        <td>
                            <asp:Button ID="cmd_modify" TabIndex="380" OnClick="cmd_modify_Click" runat="server"
                                Height="24px" Width="68px" Text="Save"></asp:Button>
                        </td>
                        <td>
                            &nbsp;&nbsp;
                            <asp:Button ID="Button1" OnClick="Button1_Click" runat="server" CausesValidation="False"
                                Text="Clear Form"></asp:Button>
                        </td>
                    </tr>
                </tbody>
            </table>
            <asp:ValidationSummary ID="ValidationSummary1" runat="server" ShowMessageBox="True"
                ShowSummary="False"></asp:ValidationSummary>
        </ContentTemplate>
    </asp:UpdatePanel>
    <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:doeaccConnectionString %>"
        SelectCommand="SELECT * FROM [g_state_codes] &#13;&#10;where LEN(state_code)>1&#13;&#10;ORDER BY [state_name]&#13;&#10;">
    </asp:SqlDataSource>
</asp:Content>
