<%@ Page Title="Hold Request Document Upload" Language="C#" MasterPageFile="~/MasterPages/main.master" AutoEventWireup="true"
    CodeFile="UpdationHoldDocUpload.aspx.cs" Inherits="HO_UpdationHoldDocUpload"
    Debug="true" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%--<%@ Register Src="../UserControl/ToggleView.ascx" TagName="ToggleView" TagPrefix="uc2" %>--%>
<%@ Register Src="../UserControl/PagingBar.ascx" TagName="PagingBar" TagPrefix="uc3" %>
<%@ Register Src="../UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc4" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
    <asp:Label ID="lblHeading" runat="server" Text="Hold Request Document Upload"></asp:Label>
</asp:Content>
<%--<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
    <uc2:toggleview ID="btnMode" OnBtnMode_Click="ToggleViewMode_Changed" runat="server" />

</asp:Content>--%>
<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
    <uc4:BreadCrumb ID="BreadCrumb2" runat="server" />
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">

    <!-- Registration Number Search -->
    <table class="sample2" cellpadding="5" cellspacing="0" width="100%">

        <tr>
            <td style="width: 20%;">
                <b>Registration Number :</b>
            </td>

            <td style="width: 30%;">
                <asp:TextBox ID="txtRegistrationNo"
                    runat="server"
                    Width="250px"
                    MaxLength="20">
                </asp:TextBox>
            </td>

            <td style="width: 20%;">
                <asp:Button ID="btnView"
                    runat="server"
                    Text="View"
                    OnClick="btnView_Click" />
            </td>

            <td style="width: 30%;">
                <asp:Button ID="btnReset"
                    runat="server"
                    Text="Reset"
                    OnClick="btnReset_Click" />
            </td>
        </tr>

    </table>
    &nbsp;&nbsp;

  <div style="margin: 10px 0; padding: 10px; border: 1px solid #ccc; background-color: #f8f8f8;">
      <b>Note:</b>
      <ol style="margin: 5px 0 0 20px; padding-left: 15px;">
          <li>Before re-uploading the document, click <b>View</b> to review the document
            previously uploaded by the candidate for the selected field.
          </li> 
          <li>After re-uploading the document, click <b>View</b> to review the document
   re-uploaded by the HO for the selected field.
</li>
      </ol>
  </div>
    &nbsp;&nbsp;
        <asp:GridView ID="gvMain"
            runat="server"
            Width="100%"
            AutoGenerateColumns="False"
            DataKeyNames="ID,requestNo"
            AllowSorting="True"
            OnSorting="gvMain_Sorting"
            OnRowDataBound="gvMain_RowDataBound"
            OnRowCommand="gvMain_RowCommand"
            EmptyDataText="No record found.">

            <Columns>

                <%-- Serial Number --%>
                <asp:BoundField
                    DataField="SNo"
                    HeaderText="S.No"
                    ReadOnly="true">
                    <ItemStyle HorizontalAlign="left" />
                    <HeaderStyle Width="5%" Wrap="False" />
                </asp:BoundField>


                <%-- Annexure Number --%>
                <asp:BoundField
                    DataField="AnnxNumb"
                    HeaderText="Annex No"
                    ReadOnly="true">
                    <ItemStyle HorizontalAlign="Left" />
                    <HeaderStyle Width="10%" Wrap="False" />
                </asp:BoundField>


                <%-- Request Number --%>
                <asp:BoundField
                    DataField="requestNo"
                    HeaderText="Request No"
                    SortExpression="requestNo"
                    ReadOnly="true">
                    <HeaderStyle Width="10%" Wrap="False" />
                    <ItemStyle HorizontalAlign="Left" />
                </asp:BoundField>


                <%-- Requested detail --%>
                <asp:BoundField
                    DataField="updateField"
                    HeaderText="Request Details"
                    SortExpression="updateField"
                    ReadOnly="true">
                    <HeaderStyle Width="25%" Wrap="False" />
                    <ItemStyle HorizontalAlign="Left" />
                </asp:BoundField>


                <%-- New Updation Value --%>
                <asp:BoundField
                    DataField="newValue"
                    HeaderText="Requested Updation"
                    SortExpression="newValue"
                    ReadOnly="true">
                    <HeaderStyle Width="25%" Wrap="False" />
                    <ItemStyle HorizontalAlign="Left" />
                </asp:BoundField>


                <%-- Upload Document --%>
                <asp:TemplateField HeaderText="Re-Upload Document">
                    <HeaderStyle Width="20%" Wrap="False" />
                    <ItemStyle HorizontalAlign="Left" />
                    <ItemTemplate>

                        <asp:FileUpload
                            ID="fileDocument"
                            runat="server"
                            onkeypress="return false;"
                            Width="250px" />

                        <br />

                        <asp:Button
                            ID="btnUpload"
                            runat="server"
                            Text="Upload"
                            CommandName="Re-UploadDocument"
                            CommandArgument='<%# Eval("ID") %>' />

                        &nbsp;

                <asp:Button
                    ID="btnViewDocument"
                    runat="server"
                    Text="View"
                    Visible='<%# !string.IsNullOrEmpty(Convert.ToString(Eval("FilePath"))) %>'
                    CommandName="ViewDocument"
                    CommandArgument='<%# Eval("ID") %>' />

                        <br />

                        <asp:Label
                            ID="lblUploadMessage"
                            runat="server"
                            ForeColor="Green">
                        </asp:Label>

                        <br />

                        <asp:Label
                            ID="lblUploadedFile"
                            runat="server">
                        </asp:Label>

                        <asp:RegularExpressionValidator
                            ID="regDocument"
                            runat="server"
                            ControlToValidate="fileDocument"
                            ValidationExpression="([a-zA-Z0-9\s_\\.\-:])+(.PDF|.pdf)$"
                            ForeColor="Red"
                            ErrorMessage="Please select a valid PDF file."
                            Display="Dynamic" />

                    </ItemTemplate>

                </asp:TemplateField>
            </Columns>

            <PagerSettings Visible="False" />

        </asp:GridView>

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
    <br/>
    <asp:Button ID="btnFinalReUpload"
    runat="server"
        visible ="false"
    Text="Final Re-upload"
    OnClick="btnFinalReUpload_Click"
    CssClass="btn btn-success" />

</asp:Content>
<asp:Content ID="Content6" ContentPlaceHolderID="cphNavigation" runat="Server">
</asp:Content>
<asp:Content ID="Content7" ContentPlaceHolderID="cthRightPannel" runat="Server">
</asp:Content>






























