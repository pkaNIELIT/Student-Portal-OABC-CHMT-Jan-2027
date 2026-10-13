<%@ Page Title="Post Exam Application Report" Language="C#" MasterPageFile="~/MasterPages/main.master"
	AutoEventWireup="true" CodeFile="PostExamApplicationFilter.aspx.cs"
	Inherits="HO_PostExamApplicationFilter" Debug="false" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>
<%@ Register Src="~/UserControl/BreadCrumb.ascx" TagName="BreadCrumb" TagPrefix="uc1" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="Server">
	<style type="text/css">
        .ddlNormal {
            width: 200px !important;
        }
		.sample2 select {
			width: 96% !important;
			height: 24px !important;
			font-size: 12px !important;
			box-sizing: border-box !important;
		}
		.filter-card {
			background: #ffffff;
			border: 1px solid #dce3ea;
			border-radius: 6px;
			padding: 22px 28px 14px;
			margin-bottom: 20px;
			box-shadow: 0 2px 8px rgba(44,62,80,.08);
		}
		.filter-label {
			font-weight: 600;
			font-size: 13px;
			color: #34495e;
			margin-bottom: 5px;
			display: block;
		}
		.filter-label .req { color: #e74c3c; margin-left: 2px; }
		.section-divider {
			border: none;
			border-top: 2px solid #e8ecf0;
			margin: 6px 0 18px;
		}
		.rpt-table           { border-collapse: collapse; width: 100%; font-size: 13px; }
		.rpt-table th        { background: #2c3e50; color: #fff; padding: 8px 6px; text-align: center; white-space: nowrap; }
		.rpt-table td        { padding: 7px 6px; border-bottom: 1px solid #e5e5e5; vertical-align: middle; }
		.rpt-table tr.gdrow1:hover td,
		.rpt-table tr.gdalternate1:hover td { background: #f5f9ff; }
	</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="chpHeading" runat="Server">
	Post-Exam Application Report (Re-Totaling / Disclosure)
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="cphAddNew" runat="Server">
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="cphBreadScrum" runat="Server">
	<uc1:BreadCrumb ID="BreadCrumb1" runat="server" />
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="cphContents" runat="Server">
	<script src="../../Script/GlobalFunction.js" type="text/javascript"></script>

	<div class="container-fluid">

		<asp:Label ID="lblError" runat="server" CssClass="error" Visible="false"
			style="display:block; margin-bottom:8px;" />

		<%-- Filter Panel --%>
		<asp:UpdatePanel ID="upFilters" runat="server" UpdateMode="Conditional">
			<ContentTemplate>

				<table class="sample2" width="100%" border="0" cellpadding="2" cellspacing="0">
					<%-- Labels Row 1 --%>
					<tr>
						<td style="width: 33%;">
							<asp:Label ID="lblAppType" runat="server" SkinID="CaptionLabel" Text="Application Type"></asp:Label>
							<span style="color:red;">*</span>
						</td>
						<td style="width: 33%;">
							<asp:Label ID="lblCourseCat" runat="server" SkinID="CaptionLabel" Text="Course Category"></asp:Label>
							<span style="color:red;">*</span>
						</td>
						<td style="width: 34%;">
							<asp:Label ID="lblCourse" runat="server" SkinID="CaptionLabel" Text="Course Name"></asp:Label>
							<span style="color:red;">*</span>
						</td>
					</tr>
					<%-- Dropdowns Row 1 --%>
					<tr class="even">
						<td>
							<asp:DropDownList ID="ddlApplicationType" runat="server" Height="22px" SkinID="ddl250"
								AutoPostBack="true" OnSelectedIndexChanged="ddlApplicationType_SelectedIndexChanged">
								<asp:ListItem Value="0" Text="-- Select Application Type --" />
							</asp:DropDownList>
						</td>
						<td>
							<asp:DropDownList ID="ddlCourseCategory" runat="server" Height="22px" SkinID="ddl250"
								AutoPostBack="true" OnSelectedIndexChanged="ddlCourseCategory_SelectedIndexChanged">
								<asp:ListItem Value="0" Text="-- Select Course Category --" />
							</asp:DropDownList>
						</td>
						<td>
							<asp:DropDownList ID="ddlCourseName" runat="server" Height="22px" SkinID="ddl250">
								<asp:ListItem Value="0" Text="-- Select Course --" />
							</asp:DropDownList>
						</td>
					</tr>
					<%-- Labels Row 2 --%>
					<tr>
						<td>
							<asp:Label ID="lblYear" runat="server" SkinID="CaptionLabel" Text="Exam Year"></asp:Label>
							<span style="color:red;">*</span>
						</td>
						<td>
							<asp:Label ID="lblMonth" runat="server" SkinID="CaptionLabel" Text="Exam Month"></asp:Label>
							<span style="color:red;">*</span>
						</td>
						<td>
							<asp:Label ID="lblPayStatus" runat="server" SkinID="CaptionLabel" Text="Payment Status"></asp:Label>
						</td>
					</tr>
					<%-- Dropdowns Row 2 --%>
					<tr class="even">
						<td>
							<asp:DropDownList ID="ddlExamYear" runat="server" Height="22px" SkinID="ddl250"
								AutoPostBack="true" OnSelectedIndexChanged="ddlExamYear_SelectedIndexChanged">
								<asp:ListItem Value="0" Text="-- Select Year --" />
							</asp:DropDownList>
						</td>
						<td>
							<asp:DropDownList ID="ddlExamMonth" runat="server" Height="22px" SkinID="ddl250">
								<asp:ListItem Value="0" Text="-- Select Month --" />
							</asp:DropDownList>
						</td>
						<td>
							<asp:DropDownList ID="ddlPaymentStatus" runat="server" Height="22px" SkinID="ddl250"
								AutoPostBack="true" OnSelectedIndexChanged="ddlPaymentStatus_SelectedIndexChanged">
								<asp:ListItem Value="0" Text="-- All --" />
							</asp:DropDownList>
						</td>
					</tr>
				</table>

				<div style="text-align: right; margin-top: 10px; margin-bottom: 10px;">
					<asp:Button ID="btnShowReport" runat="server" Text="View Report" OnClick="btnShowReport_Click" />
				</div>

			</ContentTemplate>
		</asp:UpdatePanel>

		<hr class="section-divider" />

		<%-- Results Container --%>
		<asp:UpdatePanel ID="upResults" runat="server" UpdateMode="Conditional">
			<Triggers>
				<asp:AsyncPostBackTrigger ControlID="btnShowReport" EventName="Click" />
			</Triggers>
			<ContentTemplate>

				<div id="divResults" runat="server" visible="false" style="overflow-x:auto;">
					<asp:Label ID="lblSubHeader" runat="server"
						style="display:block; margin-bottom:10px; font-size:13px; font-weight:bold;" />
					<div id="divReportData" runat="server" style="width:100%;"></div>
					<asp:Label ID="lblReportError" runat="server" CssClass="error" Visible="false"
						style="display:block; margin-top:8px;" />
				</div>

			</ContentTemplate>
		</asp:UpdatePanel>

	</div>

</asp:Content>