using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Configuration;
using System.Web.UI;
using System.Web.UI.WebControls;

using System.Diagnostics;
using System.Globalization;

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualBasic;
using DocumentFormat.OpenXml.Office.Word;


partial class rptDLCInstituteDetail : System.Web.UI.Page
{
    private SqlConnection conString = new SqlConnection();
    private int ccc_no;
    private int ccc_no1;
    private int ccc_no2;
    private string cic = "";


    protected void Page_Load(object sender, System.EventArgs e)
    {
        // Response.Buffer = True
        // Response.ExpiresAbsolute = DateTime.Now.AddDays(-1)
        // Response.Expires = -1500
        // Response.CacheControl = "no-cache"
        TextBox1.Focus();
        btnName.Attributes.Add("onclick", "openPopUp1('DLCInstDetail.aspx')");
        btnCity.Attributes.Add("onclick", "openPopUp2('DLCInstDetail.aspx')");
        btnEmail.Attributes.Add("onclick", "openPopUp3('DLCInstDetail.aspx')");
        btnPin.Attributes.Add("onclick", "openPopUp4('DLCInstDetail.aspx')");
    }


    protected void Button1_Click(object sender, System.EventArgs e)
    {
        if(DropDownList_ReportType.SelectedValue =="0")
        {
            lblError.Text = "Please select institute type";
            return;
        }
        conString.ConnectionString = WebConfigurationManager.ConnectionStrings["rvLogin"].ConnectionString;
        try
        {
            if (conString.State == ConnectionState.Open)
                conString.Close();
            else
            {
                conString.Open();
            }
            string selectCommand="";
            
            string selectCommand1="";
            string selectCommand2=""; 
            string selectCommand3=""; 
            if(DropDownList_ReportType.SelectedValue=="1")
            {
                     selectCommand = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where INST_NAME like (select INST_NAME from GovtInstt_Accr_Remarks where ref_no1=@RefNo)";
                     selectCommand1 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where CITY like (select INST_CITY from GovtInstt_Accr_Remarks where ref_no1=@RefNo)";
                     selectCommand2 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where EMAIL like (select INST_EMAIL from GovtInstt_Accr_Remarks where ref_no1=@RefNo)";
                     selectCommand3 = " SELECT (CCC_NO + ', ' + INST_NAME + ', ' + CITY) AS INST_NAME, CCC_NO "+  " FROM ccc_master  WHERE PIN LIKE ( SELECT INST_PIN   FROM GovtInstt_Accr_Remarks    WHERE ref_no1 = @RefNo)";   

            }
            if (DropDownList_ReportType.SelectedValue == "2")
            {
                selectCommand = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where INST_NAME like (select INST_NAME from Facilitation_Accr_Remarks where ref_no1=@RefNo)";
                selectCommand1 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where CITY like (select INST_CITY from Facilitation_Accr_Remarks where ref_no1=@RefNo)";
                selectCommand2 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where EMAIL like (select INST_EMAIL from Facilitation_Accr_Remarks where ref_no1=@RefNo)";
                selectCommand3 = " SELECT (CCC_NO + ', ' + INST_NAME + ', ' + CITY) AS INST_NAME, CCC_NO " + " FROM ccc_master  WHERE PIN LIKE ( SELECT INST_PIN   FROM Facilitation_Accr_Remarks    WHERE ref_no1 = @RefNo)";

            }
        
            if (DropDownList_ReportType.SelectedValue == "3")
            {
            selectCommand = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where INST_NAME like (select INST_NAME from Inst_Accr_Remarks  where ref_no1=@RefNo)";
            selectCommand1 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where CITY like (select INST_CITY from Inst_Accr_Remarks  where ref_no1=@RefNo)";
            selectCommand2 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where EMAIL like (select INST_EMAIL from Inst_Accr_Remarks  where ref_no1=@RefNo)";
                selectCommand3 = " SELECT (CCC_NO + ', ' + INST_NAME + ', ' + CITY) AS INST_NAME, CCC_NO " + " FROM ccc_master  WHERE PIN LIKE ( SELECT INST_PIN   FROM Inst_Accr_Remarks    WHERE ref_no1 = @RefNo)";

            }
            if (DropDownList_ReportType.SelectedValue == "4")
            {
                selectCommand = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where INST_NAME like (select INST_NAME from ITITC_Accr_Remarks   where ref_no1=@RefNo)";
                selectCommand1 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where CITY like (select INST_CITY from ITITC_Accr_Remarks   where ref_no1=@RefNo)";
                selectCommand2 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where EMAIL like (select INST_EMAIL from ITITC_Accr_Remarks   where ref_no1=@RefNo)";
                selectCommand3 = " SELECT (CCC_NO + ', ' + INST_NAME + ', ' + CITY) AS INST_NAME, CCC_NO " + " FROM ccc_master  WHERE PIN LIKE ( SELECT INST_PIN   FROM ITITC_Accr_Remarks    WHERE ref_no1 = @RefNo)";

            }
            if (DropDownList_ReportType.SelectedValue == "5")
            {
                selectCommand = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where INST_NAME like (select INST_NAME from NCPUL_Accr_Remarks   where ref_no1=@RefNo)";
                selectCommand1 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where CITY like (select INST_CITY from NCPUL_Accr_Remarks   where ref_no1=@RefNo)";
                selectCommand2 = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " + " from ccc_master where EMAIL like (select INST_EMAIL from NCPUL_Accr_Remarks   where ref_no1=@RefNo)";
                selectCommand3 = " SELECT (CCC_NO + ', ' + INST_NAME + ', ' + CITY) AS INST_NAME, CCC_NO " + " FROM ccc_master  WHERE PIN LIKE ( SELECT INST_PIN   FROM NCPUL_Accr_Remarks    WHERE ref_no1 = @RefNo)";

            }
            SqlCommand sqlcommand1 = new SqlCommand(selectCommand, conString);
                sqlcommand1.Parameters.Add("@RefNo", SqlDbType.VarChar).Value = TextBox1.Text.Trim();
            SqlCommand sqlcommand2 = new SqlCommand(selectCommand1, conString);
            sqlcommand2.Parameters.Add("@RefNo", SqlDbType.VarChar).Value = TextBox1.Text.Trim();
            SqlCommand sqlcommand3 = new SqlCommand(selectCommand2, conString);
            sqlcommand3.Parameters.Add("@RefNo", SqlDbType.VarChar).Value = TextBox1.Text.Trim();
            SqlCommand sqlcommand4 = new SqlCommand(selectCommand3, conString);
            sqlcommand4.Parameters.Add("@RefNo", SqlDbType.VarChar).Value = TextBox1.Text.Trim();

            DataSet ds = new DataSet();
                DataSet ds1 = new DataSet();
                DataSet ds2 = new DataSet();
                DataSet ds3 = new DataSet();
                SqlDataAdapter da = new SqlDataAdapter();
                SqlDataAdapter da1 = new SqlDataAdapter();
                SqlDataAdapter da2 = new SqlDataAdapter();
                SqlDataAdapter da3 = new SqlDataAdapter();
                da.SelectCommand = sqlcommand1;
                da1.SelectCommand = sqlcommand2;
                da2.SelectCommand = sqlcommand3;
                da3.SelectCommand = sqlcommand4;
                da.Fill(ds);
                da1.Fill(ds1);
                da2.Fill(ds2);
                da3.Fill(ds3);
                if (ds.Tables[0].Rows.Count > 0)
                {
                    DdlInstListName.Items.Clear();
                    DdlInstListName.DataSource = ds.Tables[0];
                    DdlInstListName.DataTextField = "INST_NAME";
                    DdlInstListName.DataValueField = "CCC_NO";
                    DdlInstListName.DataBind();
                }
                else
                    DdlInstListName.Items.Clear();
                if (ds1.Tables[0].Rows.Count > 0)
                {
                    DdlInstListCity.Items.Clear();
                    DdlInstListCity.DataSource = ds1.Tables[0];
                    DdlInstListCity.DataTextField = "INST_NAME";
                    DdlInstListCity.DataValueField = "CCC_NO";
                    DdlInstListCity.DataBind();
                }
                else
                    DdlInstListCity.Items.Clear();
                if (ds2.Tables[0].Rows.Count > 0)
                {
                    DdlInstListEmail.Items.Clear();
                    DdlInstListEmail.DataSource = ds2.Tables[0];
                    DdlInstListEmail.DataTextField = "INST_NAME";
                    DdlInstListEmail.DataValueField = "CCC_NO";
                    DdlInstListEmail.DataBind();
                }
                else
                    DdlInstListEmail.Items.Clear();
                if (ds3.Tables[0].Rows.Count > 0)
                {
                    DdlInstListPin.Items.Clear();
                    DdlInstListPin.DataSource = ds3.Tables[0];
                    DdlInstListPin.DataTextField = "INST_NAME";
                    DdlInstListPin.DataValueField = "CCC_NO";
                    DdlInstListPin.DataBind();
                }
                else
                    DdlInstListPin.Items.Clear();
                // DDLInstList.Visible = False
                conString.Close();
            
        }
        catch (Exception EX)
        {
            Response.Redirect("rptDLCInstituteDetail.aspx");
        }
        finally
        {
            conString.Close();
        }
    }
}


//public partial class rptDLCInstituteDetail : System.Web.UI.Page
//{
//    protected void Page_Load(object sender, EventArgs e)
//    {
//        Response.CacheControl = "no-cache";
//        Response.AddHeader("Pragma", "no-cache");
//        Response.Expires = -15000;     

//    }

//    protected DataTable GetData()
//    {
//        DataTable dt = new DataTable();
//        string connectionstring = ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
//        using (SqlConnection con = new SqlConnection(connectionstring))
//        {
//            using (SqlCommand cmd = new SqlCommand("sp_GetCCCMaster", con))
//            {
//                cmd.CommandType = CommandType.StoredProcedure;
//                cmd.CommandTimeout = 20000;
//                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
//                {
//                    da.Fill(dt);
//                }

//            }
//        }
//        // Add S.No column
//        if (!dt.Columns.Contains("S.No"))
//        {
//            dt.Columns.Add("S.No", typeof(int));
//            dt.Columns["S.No"].SetOrdinal(0);
//        }

//        for (int i = 0; i < dt.Rows.Count; i++)
//        {
//            dt.Rows[i]["S.No"] = i + 1;
//        }
//        // Apply search filter
//        string searchString = ucSearchBar.SearchText.Trim().ToUpper();

//        if (!string.IsNullOrEmpty(searchString))
//        {
//            var dv = dt.DefaultView;
//            dv.RowFilter = "CCC_No LIKE '%" + searchString + "%' " +                          
//                           "OR CITY LIKE '%" + searchString + "%'";
//            dt = dv.ToTable();
//        }

//        return dt;
//    }  

//    public void BindGrid()
//    {
//        btnshowdata.Visible = false;
//        btnexport.Visible = true;

//        DataTable dt = GetData();

//        PagingBar1.Bind(dataSource: dt, sourceGridView: ref grdemployee);

//        uPnlGrid.Update();
//        uPnlNavigation.Update();

//        btnexport.Visible = dt.Rows.Count > 0;
//        if (dt.Rows.Count == 0)
//        {
//            btnexport.Visible = false;
//            lblerrormsg.Text = "No data to export.";
//        }
//        else
//        {
//            btnexport.Visible = true;
//            lblerrormsg.Text = "";
//        }
//    }

//    protected void SearchBar_ApplySearch(object sender, EventArgs e)
//    {
//        try
//        {
//            PagingBar1.CurrentPageIndex = 0;
//            grdemployee.PageIndex = PagingBar1.CurrentPageIndex;
//        }
//        catch (Exception ex)
//        {
//          //  ShowAlert(ex.Message, true);
//        }
//    }

//    protected void SearchBar_Reset(object sender, EventArgs e)
//    {
//        try
//        {
//            PagingBar1.CurrentPageIndex = 0;
//            grdemployee.PageIndex = PagingBar1.CurrentPageIndex;
//        }
//        catch (Exception ex)
//        {
//          //  ShowAlert(ex.Message, true);
//        }
//    }

//    protected void PageIndexChanged(Int32 NewPageIndex)
//    {
//        try
//        {
//            grdemployee.PageIndex = PagingBar1.CurrentPageIndex;
//            BindGrid();
//        }
//        catch (Exception ex)
//        {
//           // ShowAlert(ex.Message, true);
//        }
//    }

//    public override void VerifyRenderingInServerForm(System.Web.UI.Control control)
//    {

//    }

//    protected void btnexport_Click(object sender, EventArgs e)
//    {
//        try
//        {
//            DataTable dt = GetData();

//            if (dt.Rows.Count == 0)
//            {
//                lblerrormsg.Text = "No data to export";
//                return;
//            }

//            GridView grid = new GridView();
//            grid.DataSource = dt;
//            grid.DataBind();

//            Response.Clear();
//            Response.Buffer = true;
//            Response.Charset = "";

//            string fileName = "DLCInstituteData_" + DateTime.Now.ToString("ddMMyyyy") + ".xls";

//            Response.ContentType = "application/vnd.ms-excel";
//            Response.AddHeader("Content-Disposition", "attachment;filename=" + fileName);

//            using (StringWriter sw = new StringWriter())
//            {
//                using (HtmlTextWriter hw = new HtmlTextWriter(sw))
//                {
//                    grid.GridLines = GridLines.Both;
//                    grid.HeaderStyle.Font.Bold = true;

//                    grid.RenderControl(hw);

//                    Response.Output.Write(sw.ToString());
//                    Response.Flush();
//                    Response.End();
//                }
//            }
//        }
//        catch (Exception ex)
//        {
//            lblerrormsg.Text = "Error: " + ex.Message;
//            lblerrormsg.ForeColor = System.Drawing.Color.Red;
//        }
//    }

//    protected void btnshowdata_Click(object sender, EventArgs e)
//    {
//        BindGrid();
//    }
//}
////Imports System.Web.Configuration
////Imports System.Data
////Imports System.Data.SqlClient
////Partial Class ReVarification_CSC
////    Inherits System.Web.UI.Page
////    Dim conString As New SqlConnection
////    Dim ccc_no As Integer
////    Dim ccc_no1 As Integer
////    Dim ccc_no2 As Integer
////    Dim cic As String = ""


////    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
////        'Response.Buffer = True
////        'Response.ExpiresAbsolute = DateTime.Now.AddDays(-1)
////        'Response.Expires = -1500
////        'Response.CacheControl = "no-cache"
////        TextBox1.Focus()
////        btnName.Attributes.Add("onclick", "openPopUp1('DLCInstDetail.aspx')")
////        btnCity.Attributes.Add("onclick", "openPopUp2('DLCInstDetail.aspx')")
////        btnEmail.Attributes.Add("onclick", "openPopUp3('DLCInstDetail.aspx')")
////        btnPin.Attributes.Add("onclick", "openPopUp4('DLCInstDetail.aspx')")

////    End Sub


////    Protected Sub Button1_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnSearch.Click
////        conString.ConnectionString = WebConfigurationManager.ConnectionStrings("RvLogin").ConnectionString
////        Try
////            If conString.State = ConnectionState.Open Then
////                conString.Close()
////            Else
////                conString.Open()
////                Dim selectCommand As String = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " & _
////                " from ccc_master where INST_NAME like (select CSC_NAME from CSC_SPV_NEW_REMARKS where ref_no1='" & TextBox1.Text & "')"
////                Dim selectCommand1 As String = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " & _
////                " from ccc_master where CITY like (select CSC_CITY from CSC_SPV_NEW_REMARKS where ref_no1='" & TextBox1.Text & "')"
////                Dim selectCommand2 As String = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " & _
////                " from ccc_master where EMAIL like (select CSC_EMAIL from CSC_SPV_NEW_REMARKS where ref_no1='" & TextBox1.Text & "')"
////                Dim selectCommand3 As String = "select (CCC_NO+', '+INST_NAME+', '+CITY) INST_NAME,CCC_NO " & _
////                " from ccc_master where PIN like (select CSC_PIN from CSC_SPV_NEW_REMARKS where ref_no1='" & TextBox1.Text & "')"
////                Dim sqlcommand1 As New SqlCommand(selectCommand, conString)
////                Dim sqlcommand2 As New SqlCommand(selectCommand1, conString)
////                Dim sqlcommand3 As New SqlCommand(selectCommand2, conString)
////                Dim sqlcommand4 As New SqlCommand(selectCommand3, conString)

////                Dim ds As New DataSet()
////                Dim ds1 As New DataSet()
////                Dim ds2 As New DataSet()
////                Dim ds3 As New DataSet()
////                Dim da As New SqlDataAdapter()
////                Dim da1 As New SqlDataAdapter()
////                Dim da2 As New SqlDataAdapter()
////                Dim da3 As New SqlDataAdapter()
////                da.SelectCommand = sqlcommand1
////                da1.SelectCommand = sqlcommand2
////                da2.SelectCommand = sqlcommand3
////                da3.SelectCommand = sqlcommand4
////                da.Fill(ds)
////                da1.Fill(ds1)
////                da2.Fill(ds2)
////                da3.Fill(ds3)
////                If ds.Tables(0).Rows.Count > 0 Then
////                    DdlInstListName.Items.Clear()
////                    DdlInstListName.DataSource = ds.Tables(0)
////                    DdlInstListName.DataTextField = "INST_NAME"
////                    DdlInstListName.DataValueField = "CCC_NO"
////                    DdlInstListName.DataBind()
////                Else
////                    DdlInstListName.Items.Clear()
////                End If
////                If ds1.Tables(0).Rows.Count > 0 Then
////                    DdlInstListCity.Items.Clear()
////                    DdlInstListCity.DataSource = ds1.Tables(0)
////                    DdlInstListCity.DataTextField = "INST_NAME"
////                    DdlInstListCity.DataValueField = "CCC_NO"
////                    DdlInstListCity.DataBind()
////                Else
////                    DdlInstListCity.Items.Clear()
////                End If
////                If ds2.Tables(0).Rows.Count > 0 Then
////                    DdlInstListEmail.Items.Clear()
////                    DdlInstListEmail.DataSource = ds2.Tables(0)
////                    DdlInstListEmail.DataTextField = "INST_NAME"
////                    DdlInstListEmail.DataValueField = "CCC_NO"
////                    DdlInstListEmail.DataBind()
////                Else
////                    DdlInstListEmail.Items.Clear()
////                End If
////                If ds3.Tables(0).Rows.Count > 0 Then
////                    DdlInstListPin.Items.Clear()
////                    DdlInstListPin.DataSource = ds3.Tables(0)
////                    DdlInstListPin.DataTextField = "INST_NAME"
////                    DdlInstListPin.DataValueField = "CCC_NO"
////                    DdlInstListPin.DataBind()
////                Else
////                    DdlInstListPin.Items.Clear()
////                End If
////                'DDLInstList.Visible = False
////                conString.Close()

////            End If
////        Catch EX As Exception

////            Response.Redirect("ReVarification_CSC.aspx")
////        Finally
////            conString.Close()

////        End Try
////    End Sub
////End Class







