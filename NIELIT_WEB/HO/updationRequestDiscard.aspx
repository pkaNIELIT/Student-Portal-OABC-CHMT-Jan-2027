<%@ Page Title="Discarding Candidate Updation Request" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true"
    CodeFile="updationRequestDiscard.aspx.cs" Inherits="HO_updationRequestDiscard"
    Debug="true" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%@ Register Src="../UserControl/SearchBar.ascx" TagName="SearchBar" TagPrefix="uc1" %>
<%@ Register Src="../UserControl/ToggleView.ascx" TagName="ToggleView" TagPrefix="uc2" %>
<%@ Register Src="../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc4" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    <asp:Label ID="lblHeading" runat="server" Text="Discarding Candidate Updation Request"></asp:Label>
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
    <uc2:ToggleView ID="btnMode" OnBtnMode_Click="ToggleViewMode_Changed" runat="server" />

    <uc1:SearchBar ID="ucSearchBar" OnLnkBtnResetSearch="SearchBar_Reset" SearchTextToolTip="Search by Annexure No or Status "
        OnLnkBtnGO="SearchBar_ApplySearch" runat="server" AutoCompleteFirstRowSelected="True"
        AutoCompleteMinimumPrefixLength="1" AutoCompleteServiceMethod="GetSearchText"
        AutoCompleteCompletionSetCount="10" />
</asp:Content>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc4:BreadCrumb ID="BreadCrumb2" runat="server" />
</asp:Content>
<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <asp:MultiView ID="mltvTab" runat="server" ActiveViewIndex="0">
        <asp:View ID="List" runat="server">

            <div id="divGrid" runat="server">
                <asp:UpdatePanel EnableViewState="true" ID="uPnlGrid" UpdateMode="Conditional" runat="server">
                    <ContentTemplate>
                        <table id="popup" clientidmode="Static" runat="server" cellpadding="2" cellspacing="0"
                            class="ActionPopup" style="width: 100px; height: 40px;">
                            <tr>
                                <td align="left"></td>
                            </tr>
                        </table>
                        <asp:GridView ID="gvMain" runat="server" Width="100%"
                            AutoGenerateColumns="False"
                            DataKeyNames="requestNo"
                            AllowSorting="True"
                            OnSorting="gvMain_Sorting"
                            OnRowDataBound="gvMain_RowDataBound"
                            OnRowCommand="gvMain_RowCommand"
                            EmptyDataText="No record found.">
                            <Columns>

                                <%-- Serial Number --%>
                                <asp:BoundField DataField="SNo" HeaderText="#" ReadOnly="true">
                                    <ItemStyle HorizontalAlign="Right" />
                                    <HeaderStyle Width="4%" />
                                </asp:BoundField>

                                <%-- Registrtion number --%>
                                <asp:HyperLinkField
                                    DataNavigateUrlFields="requestNo"
                                    DataNavigateUrlFormatString="UpdationRequestDiscard.aspx?Key={0}&Back=1"
                                    DataTextField="regnNo"
                                    HeaderText="Registration No"
                                    SortExpression="regnNo">
                                    <HeaderStyle Width="10%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:HyperLinkField>

                                <%-- Annexure Number --%>
                                <asp:BoundField DataField="AnnxNumb" HeaderText="Annex No" ReadOnly="true">
                                    <ItemStyle HorizontalAlign="Left" />
                                    <HeaderStyle Width="8%" />
                                </asp:BoundField>

                                <%-- Request Number --%>
                                <asp:HyperLinkField
                                    DataNavigateUrlFields="requestNo"
                                    DataNavigateUrlFormatString="UpdationRequestDiscard.aspx?Key={0}&Back=1"
                                    DataTextField="requestNo"
                                    HeaderText="Request No"
                                    SortExpression="requestNo">
                                    <HeaderStyle Width="10%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:HyperLinkField>

                                <%-- Update Field --%>
                                <%-- <asp:HyperLinkField
                                    DataNavigateUrlFields="requestNo"
                                    DataNavigateUrlFormatString="UpdationRequestDocVerification.aspx?Key={0}&Back=1"
                                    DataTextField="updateFieldID"
                                    HeaderText="Request Details"
                                    SortExpression="updateFieldID">
                                    <HeaderStyle Width="26%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:HyperLinkField>--%>

                                <%-- Update Value --%>
                                <%--<asp:HyperLinkField
                                    DataNavigateUrlFields="requestNo"
                                    DataNavigateUrlFormatString="UpdationRequestDocVerification.aspx?Key={0}&Back=1"
                                    DataTextField="newValue"
                                    HeaderText="Requested Updation"
                                    SortExpression="newValue">
                                    <HeaderStyle Width="28%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:HyperLinkField>--%>

                                <%-- Requested date --%>
                                <asp:BoundField DataField="enterDate" HeaderText="Request Date"
                                    SortExpression="enterDate" DataFormatString="{0:dd/MM/yyyy}">
                                    <HeaderStyle Width="10%" />
                                    <ItemStyle HorizontalAlign="Left" />
                                </asp:BoundField>


                                <asp:HyperLinkField
                                    HeaderText="Status"
                                    DataTextField="Status"
                                    DataNavigateUrlFields="requestNo"
                                    DataNavigateUrlFormatString="UpdationRequestDiscard.aspx?Key={0}&Back=1">
                                    <ItemStyle HorizontalAlign="Center" Width="5%" />
                                </asp:HyperLinkField>

                                <asp:TemplateField HeaderText="Action">
                                    <ItemTemplate>
                                        <asp:Button
                                            ID="btnDiscard"
                                            runat="server"
                                            Text="Discard"
                                            CommandName="DiscardRequest"
                                            CommandArgument='<%# Eval("requestNo") %>'
                                            OnClientClick="return confirm('Are you sure you want to discard this request?');" />
                                    </ItemTemplate>

                                    <HeaderStyle Width="10%" />
                                    <ItemStyle HorizontalAlign="Center" />
                                </asp:TemplateField>

                                <asp:TemplateField HeaderText="Action">
                                    <ItemTemplate>
                                        <asp:Button
                                            ID="btnRestore"
                                            runat="server"
                                            Text="Restore"
                                            CommandName="RestoredRequest"
                                            CommandArgument='<%# Eval("requestNo") %>'
                                            OnClientClick="return confirm('Are you sure you want to Restore this request?');" />
                                    </ItemTemplate>

                                    <HeaderStyle Width="10%" />
                                    <ItemStyle HorizontalAlign="Center" />
                                </asp:TemplateField>

                            </Columns>
                            <PagerSettings Visible="False" />
                        </asp:GridView>
                        <asp:HiddenField ID="hfActionID"
                            runat="server" />
                        <asp:HiddenField ID="hfcode"
                            runat="server" />
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>

            <div id="divNavigation" runat="server">
                <asp:UpdatePanel ID="uPnlNavigation" RenderMode="Inline"
                    runat="server"
                    UpdateMode="Conditional">
                    <ContentTemplate>
                        <uc3:PagingBar
                            ID="PagingBar1"
                            runat="server"
                            OnPageIndexChanged="PageIndexChanged" />
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>
        </asp:View>

        <!-- VIEW 2  -->

        <asp:View ID="New" runat="server">
            <asp:Label ID="lblErrorMsg" runat="server" ForeColor="Green" EnableViewState="false" />

            <br />
            <asp:Label ID="LabelNote" runat="server" ForeColor="black" Style="font-size: 14px;">
            <b>Please Read Carefully:</b><br />
            &bull; If any document requires further review, the entire request should be placed On Hold. In such cases, do not verify or reject any document. Click the 'Hold Request' button.<br />
            &bull; If one or more documents are found to be incorrect and are rejected, carefully review the request before clicking the Final Submit button.
            </asp:Label>

            <br />
            <br />

            <table class="sample2" cellpadding="2" cellspacing="0" width="100%">
                <tr>
                    <td><b>Registration Number :</b></td>
                    <td>
                        <asp:Label ID="lblregnNumber" runat="server" />
                    </td>

                    <td><b>Request No :</b></td>
                    <td>
                        <asp:Label ID="lblRequestNo" runat="server" />
                    </td>

                    <td><b>Annexure Number :</b></td>
                    <td>
                        <asp:Label ID="lblAnnexureNumber" runat="server" />
                    </td>
                </tr>
            </table>

            <br />

            <asp:GridView ID="gvDocuments"
                runat="server"
                AutoGenerateColumns="False"
                Width="1200px"
                DataKeyNames="ID">
                <%--OnRowCommand="gvDocuments_RowCommand" OnSelectedIndexChanged="gvDocuments_SelectedIndexChanged">--%>
                <Columns>
                    <asp:BoundField
                        DataField="UpdateField"
                        HeaderText="Request Details" />
                    <asp:BoundField
                        DataField="UpdateValue"
                        HeaderText="Requested Updation" />

                    <%--  <asp:BoundField
                        DataField="reupload"
                        HeaderText="Re-Uploaded" />--%>


                    <asp:TemplateField HeaderText="Document">
                        <ItemTemplate>
                            <asp:HyperLink ID="lnkDocument"
                                runat="server"
                                Text='<%# Eval("FileName") %>'
                                NavigateUrl='<%# Eval("FilePath") %>'
                                Target="_blank" />
                        </ItemTemplate>
                    </asp:TemplateField>

                    <%-- <asp:TemplateField HeaderText="Verification">
                        <ItemTemplate>

                            <asp:Button ID="btnVerify"
                                runat="server"
                                Text='<%# Convert.ToBoolean(Eval("docsVerified")) ? "Verified" : "Verify" %>'
                                CommandName="Verify"
                                CommandArgument='<%# Eval("ID") %>'
                                Enabled='<%# !Convert.ToBoolean(Eval("docsVerified")) %>' />

                        </ItemTemplate>
                    </asp:TemplateField>--%>

                    <%-- <asp:TemplateField HeaderText="Rejection">
                        <ItemTemplate>

                            <asp:Button ID="btnReject"
                                runat="server"
                                Text='<%# Convert.ToBoolean(Eval("docsRejected")) ? "Rejected" : "Reject" %>'
                                CommandName="Reject"
                                CommandArgument='<%# Eval("ID") %>'
                                Enabled='<%# !Convert.ToBoolean(Eval("docsRejected")) %>' />

                        </ItemTemplate>
                    </asp:TemplateField>--%>

                    <%--  <asp:TemplateField HeaderText="Hold">
                        <ItemTemplate>
                            <asp:Button ID="btnHold"
                                runat="server"
                                Text='<%# Convert.ToBoolean(Eval("docsHold")) ? "On Hold" : "Hold" %>'
                                CommandName="Hold"
                                CommandArgument='<%# Eval("ID") %>' Enabled='<%# !Convert.ToBoolean(Eval("docsHold")) %>' />

                        </ItemTemplate>
                    </asp:TemplateField>--%>


                    <%--<asp:TemplateField HeaderText="Remark">
                        <ItemTemplate>
                            <asp:TextBox ID="txtRemark"
                                runat="server"
                                Text='<%# (Convert.ToInt32(Eval("requestStatusID")) == 13 || Convert.ToInt32(Eval("requestStatusID")) == 10) ? Eval("Remark") : "" %>'
                                Width="150px"
                                TextMode="MultiLine"
                                Rows="2"></asp:TextBox>
                        </ItemTemplate>
                    </asp:TemplateField>--%>
                </Columns>
            </asp:GridView>
            <br />

            <%--            <asp:Label ID="LabelReject" runat="server" ForeColor="Red" Style="font-size: 14px;">
            <b>Note:</b><br />
            &bull; In case any document is found to be incorrect or invalid, please enter the reason for rejection in the <b>Remark</b> field and then click the <b>Reject</b> button to reject that document.<br />
            &bull; Please ensure that the remarks entered are clear, specific, and appropriate, as they will be communicated to the candidate for necessary corrective action.
            </asp:Label>

            <br />--%>


            <%--            <h3 style="color: #006699; margin-bottom: 8px;">Verified/Rejected Records </h3>

            <asp:GridView ID="gvVerifiedDocuments"
                runat="server"
                AutoGenerateColumns="False"
                Width="100%"
                DataKeyNames="ID"
                EmptyDataText="No verified documents found.">

                <Columns>

                    <asp:BoundField
                        DataField="UpdateField"
                        HeaderText="Request Details" />

                    <asp:BoundField
                        DataField="FileName"
                        HeaderText="Document Name" />

                    <asp:TemplateField HeaderText="Document">
                        <ItemTemplate>
                            <asp:HyperLink ID="lnkVerifiedDocument"
                                runat="server"
                                Text="View Document"
                                NavigateUrl='<%# Eval("FilePath") %>'
                                Target="_blank" />
                        </ItemTemplate>
                    </asp:TemplateField>--%>

            <%--<asp:TemplateField HeaderText="Status">
                        <ItemTemplate>
                            <asp:Label ID="lblStatus"
                                runat="server"
                                Text="Verified"
                                ForeColor="Green"
                                Font-Bold="true" />
                        </ItemTemplate>
                    </asp:TemplateField>--%>

            <%--  <asp:TemplateField HeaderText="Status">
                        <ItemTemplate>
                            <asp:Label ID="lblStatus"
                                runat="server"
                                Text='<%# Eval("VerificationStatus") %>'
                                ForeColor='<%# Eval("VerificationStatus").ToString() == "Rejected" ? System.Drawing.Color.Red : System.Drawing.Color.Green %>'
                                Font-Bold="true" />
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:BoundField
                        DataField="docsVerifiedOn"
                        HeaderText="Verified On"
                        DataFormatString="{0:dd-MMM-yyyy HH:mm}" />

                </Columns>

            </asp:GridView>--%>
            <br />
            <asp:Button ID="btnBack"
                runat="server"
                Text="Back"
                OnClick="btnBack_Click" />
            &nbsp;&nbsp;
           <%-- <asp:Button ID="btnFinalSubmit"
                Visible="false"
                runat="server"
                Text="Final Submit"
                OnClick="btnFinalSubmit_Click"
                OnClientClick="return confirm('No further changes can be made once Final Submit is done.\n\nClick OK to proceed or Cancel to stay on this page.');" />--%>
            <%--&nbsp;&nbsp;
            <asp:Button ID="BtnKeepOnHold"
                runat="server"
                Text="Hold Request"
                OnClick="BtnKeepOnHold_Click" />--%>
        </asp:View>
    </asp:MultiView>
</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>






























