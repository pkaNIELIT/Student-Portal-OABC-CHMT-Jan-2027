<%@ Page Language="C#" AutoEventWireup="false" CodeFile="DLCInstDetail.aspx.cs" Inherits="DLCInstDetail" %>

<!DOCTYPE html PUBLIC "-//W3C//DTD XHTML 1.0 Transitional//EN" "http://www.w3.org/TR/xhtml1/DTD/xhtml1-transitional.dtd">

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>Untitled Page</title>
</head>
<body>
    <form id="form1" runat="server" style="background-color :white">
    <div align="center">
    <asp:Label ID="Label1" runat="server" Font-Bold="True" Text="Institute Detail"></asp:Label>
    <br />
   
    <asp:DetailsView ID="DetailsView1" runat="server" AutoGenerateRows="False" 
        DataKeyNames="CCC_NO" DataSourceID="InstDetails" Height="50px" Width="400px">
        <Fields>
            <asp:BoundField DataField="CCC_NO" HeaderText="CCC_NO" ReadOnly="True" 
                SortExpression="CCC_NO" />
            <asp:BoundField DataField="CCC_NO1" HeaderText="CCC_NO1" 
                SortExpression="CCC_NO1" />
            <asp:BoundField DataField="CCC_NO2" HeaderText="CCC_NO2" 
                SortExpression="CCC_NO2" />
            <asp:BoundField DataField="INST_NAME" HeaderText="INST_NAME" 
                SortExpression="INST_NAME" />
            <asp:BoundField DataField="CONTACT_PERSON" HeaderText="CONTACT_PERSON" 
                SortExpression="CONTACT_PERSON" />
            <asp:BoundField DataField="ADD1" HeaderText="ADD1" SortExpression="ADD1" />
            <asp:BoundField DataField="ADD2" HeaderText="ADD2" SortExpression="ADD2" />
            <asp:BoundField DataField="CITY" HeaderText="CITY" SortExpression="CITY" />
            <asp:BoundField DataField="PIN" HeaderText="PIN" SortExpression="PIN" />
            <asp:BoundField DataField="STATE" HeaderText="STATE" SortExpression="STATE" />
            <asp:BoundField DataField="LABEL" HeaderText="LABEL" SortExpression="LABEL" />
            <asp:BoundField DataField="MOBILE" HeaderText="MOBILE" 
                SortExpression="MOBILE" />
            <asp:BoundField DataField="VALID_ACC" HeaderText="VALID_ACC" 
                SortExpression="VALID_ACC" />
            <asp:BoundField DataField="level" HeaderText="level" SortExpression="level" />
            <asp:BoundField DataField="REMARKS" HeaderText="REMARKS" 
                SortExpression="REMARKS" />
            <asp:BoundField DataField="DATE_OF_ISSUE_OF_LETTER" 
                HeaderText="DATE_OF_ISSUE_OF_LETTER" SortExpression="DATE_OF_ISSUE_OF_LETTER" />
            <asp:CheckBoxField DataField="FieldingYN" HeaderText="FieldingYN" 
                SortExpression="FieldingYN" />
            <asp:CheckBoxField DataField="FacilitationCentreYN" 
                HeaderText="FacilitationCentreYN" SortExpression="FacilitationCentreYN" />
        </Fields>
    </asp:DetailsView>
    
        
    
   
    <asp:SqlDataSource ID="InstDetails" runat="server" 
        ConnectionString="<%$ ConnectionStrings:rvLogin %>" 
        SelectCommand="SELECT [CCC_NO], [CCC_NO1], [CCC_NO2], [INST_NAME], [CONTACT PERSON] AS CONTACT_PERSON, [ADD1], [ADD2], [CITY], [PIN], [STATE], [LABEL], [MOBILE], [VALID_ACC], [level], [REMARKS], [DATE OF ISSUE OF LETTER] AS DATE_OF_ISSUE_OF_LETTER, [FieldingYN], [FacilitationCentreYN] FROM [ccc_master] WHERE ([CCC_NO] = @CCC_NO)">
        <SelectParameters>
            <asp:QueryStringParameter Name="CCC_NO" QueryStringField="Inst" Type="String" />
        </SelectParameters>
    </asp:SqlDataSource>
     </div>
    </form>
</body>
</html>
