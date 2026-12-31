Imports System.Data.SqlClient
Imports System.Data
Imports System.Exception
Partial Class exam_5_accept_superintendent
    Inherits System.Web.UI.Page
    Dim con As New SqlConnection()
    Dim upquery, upquery1, addquery As String
    Dim trans As SqlTransaction


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        'Display the list of centres
        If Not Page.IsPostBack Then
            Dim link As New HtmlLink
            link.Href = "menustyle.css"
            link.Attributes.Add(HtmlTextWriterAttribute.Rel.ToString(), "stylesheet")
            Page.Header.Controls.Add(link)
            fill_centre_drpdown()
            Me.lbl_month.Text = Session("next_exam_month")
            Me.lbl_year.Text = Session("next_exam_year")
            'btn_Switch.Text = "Switch Prev Exam"
            'btn_Switch.BackColor = System.Drawing.Color.LightGreen
            Me.cmd_modify.Visible = False
            Me.Button1.Visible = False
        End If
    End Sub
    Protected Sub chkCopyPermanetAdderss_CheckedChanged(ByVal sender As Object, ByVal e As System.EventArgs)
    End Sub
    Protected Sub Drp_centre_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs)
        'Selected centre details shoulde be displayed in venue and personal details tabs
        If Me.Drp_centre.SelectedValue <> 0 Then
            Me.Menu1.Visible = True
            Me.MultiView1.Visible = True
            Me.cmd_modify.Visible = True
            Me.Button1.Visible = True
            Dim drcentre As SqlDataReader
            Dim cmdcentre As New SqlCommand
            Try
                Dim s As String
                s = "SELECT state_code " _
                    & " from e_exam_centre_mas,doeacc.dbo.g_state_codes where e_exam_centre_mas.centre_state_code=doeacc.dbo.g_state_codes.state_code" _
                    & " and centre_numeric=" & Me.Drp_centre.SelectedValue

                cmdcentre.Connection = rkUtility.getExamConn
                cmdcentre.CommandText = s
                cmdcentre.CommandTimeout = 0
                drcentre = cmdcentre.ExecuteReader
                If drcentre.Read Then
                    Me.lbl_state.Text = drcentre("state_code")
                End If
                drcentre.Close()

                clearform()

                '' ''***** <Added on 31-03-11> To Clear Exam Suprintendent
                ' ''Drp_sup.SelectedIndex = 0
                '' ''*** Till Here

                Me.grd_venue.DataBind()

                Me.grd_pers.DataBind()

                Me.drp_venuestate.DataBind()
                Me.drp_venuestate.SelectedValue = Me.lbl_state.Text
                Me.drpcorrstate.SelectedValue = Me.lbl_state.Text
                hidefinance()

                'Drp_sup.Items.Clear()
                Drp_sup.Items.Clear()  ' Uncommented on 31-03-11
                Drp_sup.DataBind()
            Catch ex As Exception
                Me.LBLERROR.Visible = True
                LBLERROR.Text = ex.ToString
            Finally
                cmdcentre.Dispose()
            End Try
        End If
    End Sub
    Protected Sub grd_pers_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs)
        clearform()
        dispdetails()
        If Not Me.grd_pers.SelectedValue Is Nothing Then
            Me.lbl_message_finance.Visible = False
            'Added New Method  dispfinance1() on 06-06-2016 by shashank due to issue in entry of Finance details of ES
            dispfinance1()
            Me.lbl_pref.Visible = True
            Me.drp_pref.Visible = True
        Else
            hidefinance()
        End If
    End Sub
    Protected Sub Menu1_MenuItemClick(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.MenuEventArgs)
        'Tabbed pages selection
        Me.MultiView1.ActiveViewIndex = Me.Menu1.SelectedValue
        Drp_sup.Items.Clear()
        Drp_sup.DataBind()

    End Sub
    Protected Sub cmd_modify_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles cmd_modify.Click
        Dim cmd, cmd1 As New SqlCommand
        cmd.Connection = rkUtility.getExamConn
        cmd1.Connection = rkUtility.getExamConn
        'Personal Details edit/enter
        If Me.grd_pers.SelectedValue Is Nothing And Me.Txtname.Text.Trim.Length <> 0 And Page.IsValid Then
            'Adding personal details
            insertpers()
            Me.grd_pers.DataBind()
            rkMessageBox("Personal details Added")
        Else
            If Not Me.grd_pers.SelectedValue Is Nothing And Me.Txtname.Text.Trim.Length <> 0 And Page.IsValid Then
                'Updating existing record in personal_details
                updatepers()
                Me.grd_pers.DataBind()
                rkMessageBox("Details Updated")
            End If
        End If

        'Venue Details Edit/Enter
        '  
        If Me.grd_venue.SelectedValue Is Nothing And Me.txtvenueadd1.Text.Trim.Length <> 0 Then
            insertvenue()
        Else
            If Page.IsValid Then
                If Me.txtvenueadd1.Text.Trim.Length <> 0 Then
                    'Updating existing record in venue
                    'Record not selected for exam but venue is present
                    If Me.lbl_hidden.Text = "0" Then
                        Try
                            upquery1 = "update e_venues_mas set venue_add1='" & Me.txtvenueadd1.Text & "',venue_add2='" _
                            & Me.txtvenueadd2.Text & "',venue_add3='" & Me.txtvenueadd3.Text & "', venue_city='" _
                            & Me.txtvenuecity.Text & "',venue_state='" & Me.drp_venuestate.SelectedValue & "',venue_pin=" _
                            & IIf(Me.txtvenuepin.Text.Trim.Length = 0, "NULL", Me.txtvenuepin.Text) & ",venue_std_code=" _
                            & IIf(Me.txtvenuestd.Text.Trim.Length = 0, "NULL", Me.txtvenuestd.Text) _
                            & ",venue_phone_number=" & IIf(Me.txtvenuephone.Text.Trim.Length = 0, "NULL", Me.txtvenuephone.Text) _
                            & ",venue_fax_number=" & IIf(Me.txtvenuefax.Text.Trim.Length = 0, "NULL", Me.txtvenuefax.Text) _
                            & ",venue_email='" & Me.txt_emailid.Text & "' where centre_numeric=" _
                            & Me.Drp_centre.SelectedValue & " and venue_code=" & Me.grd_venue.SelectedValue
                            cmd.CommandText = upquery1
                            cmd.CommandTimeout = 0
                            cmd.ExecuteNonQuery()
                            Dim insquery1 As String

                            insquery1 = "insert into e_exam_venues(exam_month,exam_year,centre_numeric,venue_code," _
                            & "user_id,entry_date,staff_code,levels_allowed) values(" & Session("next_exam_month") & "," & Session("next_exam_year") _
                            & "," & Me.Drp_centre.SelectedValue & "," & Me.grd_venue.SelectedValue & "," & Session("uid") & ",getdate()," & Drp_sup.SelectedValue & ",'" & txt_levels.Text.ToUpper & "')"
                            cmd1.CommandText = insquery1
                            cmd1.CommandTimeout = 0
                            cmd1.ExecuteNonQuery()
                        Catch ex As Exception
                            Me.LBLERROR.Text = ex.ToString
                            Me.LBLERROR.Visible = True
                        End Try
                        cmd.Dispose()
                        Me.grd_venue.DataBind()
                        rkMessageBox("Venue saved")
                        Me.lbl_hidden.Text = "1"
                    Else
                        If Me.lbl_hidden.Text = "1" Then
                            'Venue details present and already selected for exam
                            Try
                                upquery1 = "update e_venues_mas set venue_add1='" & Me.txtvenueadd1.Text & "',venue_add2='" _
                                & Me.txtvenueadd2.Text & "',venue_add3='" & Me.txtvenueadd3.Text & "', venue_city='" _
                                & Me.txtvenuecity.Text & "',venue_state='" & Me.drp_venuestate.SelectedValue & "',venue_pin=" _
                                & IIf(Me.txtvenuepin.Text.Trim.Length = 0, "NULL", Me.txtvenuepin.Text) & ",venue_std_code=" _
                                & IIf(Me.txtvenuestd.Text.Trim.Length = 0, "NULL", Me.txtvenuestd.Text) _
                                & ",venue_phone_number=" & IIf(Me.txtvenuephone.Text.Trim.Length = 0, "NULL", Me.txtvenuephone.Text) _
                                & ",venue_fax_number=" & IIf(Me.txtvenuefax.Text.Trim.Length = 0, "NULL", Me.txtvenuefax.Text) _
                                & ",venue_email='" & Me.txt_emailid.Text & "' where centre_numeric=" _
                                & Me.Drp_centre.SelectedValue & " and venue_code=" & Me.grd_venue.SelectedValue
                                cmd.CommandText = upquery1
                                cmd.CommandTimeout = 0
                                cmd.ExecuteNonQuery()

                                Dim updquery1 As String
                                updquery1 = "update e_exam_venues set levels_allowed='" & txt_levels.Text.ToUpper & "',staff_code=" & Drp_sup.SelectedValue & "" _
                                & " where exam_month=" & Session("next_exam_month") & " and exam_year=" & Session("next_exam_year") & "" _
                                & " and centre_numeric=" & Me.Drp_centre.SelectedValue & " and venue_code=" & Me.grd_venue.SelectedValue & ""
                                cmd1.CommandText = updquery1
                                cmd1.CommandTimeout = 0
                                cmd1.ExecuteNonQuery()
                                Me.grd_venue.DataBind()

                                'If capacities present in e_venues_capacity for level stored in txt_levels,nothing to be done ,
                                'else insert capacities for that level, if not exist in txt_levels but in e_venues_capacity
                                'then delete from e_venues_capacity (ANITA)
                                delete_insert_capacities(grd_venue.SelectedValue, Drp_centre.SelectedValue)

                                If Me.grd_capacity.Visible = True And Me.grd_capacity.Rows.Count > 0 And Me.lbl_capacitychanged.Text.Trim.Length <> 0 And Page.IsValid Then
                                    'insertcapacity(Me.grd_capacity)
                                    Try
                                        Dim flag As Integer = 0
                                        Dim videntity As Label
                                        For Each r As GridViewRow In grd_capacity.Rows
                                            Dim tcapacity As TextBox = r.FindControl("txt_capacity")
                                            If tcapacity.Text.Trim.Length <> 0 Then
                                                Dim capacity As Integer
                                                capacity = tcapacity.Text
                                                Dim lbledate As Label = r.FindControl("lbl_exam")
                                                Dim lbllvl As Label = r.FindControl("lbl_lvl")
                                                Dim lblsessn As Label = r.FindControl("lbl_session")
                                                videntity = r.FindControl("lbl_videntity")
                                                updatecapacity(videntity.Text, lbllvl.Text, doeacc_validation_functions_exam.DateToMMDDYYYY(lbledate.Text), lblsessn.Text, capacity)
                                                flag = 1
                                            End If
                                        Next
                                        If flag = 1 Then
                                            update_capacity_in_venuesmas(videntity.Text)
                                        End If
                                    Catch ex As Exception
                                        MsgBox(ex.Message)
                                        Me.LBLERROR.Text = ex.Message
                                        Me.LBLERROR.Visible = True
                                    End Try
                                End If
                            Catch ex As Exception
                                Me.LBLERROR.Text = ex.ToString()
                                Me.LBLERROR.Visible = True
                            End Try
                            cmd.Dispose()
                            If Page.IsValid Then
                                Me.grd_venue.DataBind()
                                rkMessageBox("Venue Updated")
                            End If
                        End If
                    End If
                End If
            End If

            'Inserting finance details
            If Me.lbl_finance.Text = "0" And Not Me.grd_pers.SelectedValue Is Nothing Then
                insertfinance()
            Else
                If Me.lbl_finance.Text = "1" And Not Me.grd_pers.SelectedValue Is Nothing Then
                    Try
                        If Page.IsValid Then
                            'Updating a record in financial details
                            Dim staffcode As Integer = grd_pers.SelectedValue
                            Dim upquery As String = "update e_staff_finacial_details set pref_adv_receipt=" _
                            & Me.drp_pref.SelectedValue & ",multicity_cheque_in_favour='" & Me.txtmulticity.Text _
                            & "',eft_name='" & Me.txt_accname.Text & "',eft_account_type=" & IIf(Me.drp_acctype.SelectedValue, Me.drp_acctype.SelectedValue, "NULL") _
                            & ",eft_account_number=" & IIf(Me.txt_accno.Text.Trim.Length = 0, "NULL", Me.txt_accno.Text) & ",eft_bank_code=" _
                            & IIf(Me.drp_bank.SelectedValue, Me.drp_bank.SelectedValue, "NULL") & ",eft_bank_branch='" _
                            & Me.txt_accbranch.Text & "',eft_ifsc_code='" & Me.txt_ifsc.Text & "',eft_city='" & Me.txt_acccity.Text _
                            & "',user_id=" & Session("uid") & ",entry_date='" & rkUtility.getServerDate & "',accom_in_favour='" & Me.txt_accom_in_favour.Text _
                            & "' , number_of_rooms=" & IIf(Me.txt_no_of_rooms.Text.Trim.Length <> 0, Me.txt_no_of_rooms.Text, "NULL") _
                            & ",room_rent=" & IIf(Me.txt_room_rent.Text.Trim.Length <> 0, Me.txt_room_rent.Text.Trim, 0) & ",add_adv_in_favour='" & Me.txt_advance_in_favour.Text _
                            & "',add_adv_amount=" & IIf(Me.txt_advance_amount.Text.Trim.Length <> 0, Me.txt_advance_amount.Text, "NULL") _
                            & ", add_adv_reqd_for='" & Me.txt_advance_purpose.Text & "',other_remarks='" & Me.txt_remarks.Text _
                            & "' where staff_type = " & get_activity_desc() & " And " _
                            & " staff_code=" & staffcode & " and exam_month=" & Session("next_exam_month") & " and exam_year=" _
                            & Session("next_exam_year")
                            cmd.CommandText = upquery
                            cmd.CommandTimeout = 0
                            'Me.LBLERROR.Text = upquery
                            'Me.LBLERROR.Visible = True
                            cmd.ExecuteNonQuery()
                            rkMessageBox("Financial Details Updated")
                        End If
                    Catch ex As Exception
                        Me.LBLERROR.Text = ex.ToString
                        Me.LBLERROR.Visible = True
                    Finally
                        cmd.Dispose()
                    End Try

                End If
            End If
        End If
        Me.grd_pers.DataBind()
    End Sub
    Private Function gencode() As Integer
        'Generation of new staff code for adding records
        Dim cmd As New SqlCommand
        Try
            cmd.Connection = rkUtility.getExamConn
            Dim sql As String = "select max(isnull(staff_code,0)) from e_staff_personal_details "
            cmd.CommandText = sql
            Dim scode As Integer = cmd.ExecuteScalar
            If scode = 0 Then
                Return 1
            Else
                Return scode + 1
            End If

        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        Finally
            cmd.Dispose()
        End Try
    End Function

    Private Function genvenuecode(ByVal cn As Integer) As Integer
        'Generation of new staff code for adding records
        Dim cmd As New SqlCommand
        Try

            cmd.Connection = rkUtility.getExamConn
            Dim sql As String = "select max(isnull(venue_code,0)) from e_venues_mas where centre_numeric= " & cn
            cmd.CommandText = sql
            Dim vcode As Integer = cmd.ExecuteScalar
            If vcode = 0 Then
                Return 1
            Else
                Return vcode + 1
            End If


        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        Finally
            cmd.Dispose()
        End Try
    End Function
    Protected Sub Button1_Click(ByVal sender As Object, ByVal e As System.EventArgs)
        'Button to Clear the form
        Me.grd_pers.SelectedIndex = -1
        Me.grd_venue.SelectedIndex = -1
        clearform()
    End Sub
    Private Sub clearform()
        'Clearing the form
        Dim ctl As New Control
        For Each ctl In MultiView1.Views(0).Controls
            If TypeOf ctl Is TextBox Then
                Dim txtControl As TextBox = DirectCast(ctl, TextBox)
                txtControl.Text = String.Empty
            End If
        Next
        For Each ctl In MultiView1.Views(2).Controls
            If TypeOf ctl Is TextBox Then
                Dim txtControl As TextBox = DirectCast(ctl, TextBox)
                txtControl.Text = String.Empty
            End If
        Next
        For Each ctl In MultiView1.Views(1).Controls
            If TypeOf ctl Is TextBox Then
                Dim txtControl As TextBox = DirectCast(ctl, TextBox)
                txtControl.Text = String.Empty
            End If
        Next
        Me.drpresistate.SelectedIndex = -1
        Me.drp_pref.SelectedIndex = -1
        Me.drp_bank.SelectedIndex = -1
        Me.drp_pref_address.SelectedIndex = 0
        hidefinance()
        Me.lbl_multicity.Visible = False
        Me.txtmulticity.Visible = False
        Me.grd_capacity.Visible = False
        Me.lbl_hidden.Text = "0"
        Me.lbl_capacitychanged.Text = ""
    End Sub
    Private Sub dispvenue()
        'Retrieving records from grid to textboxes for editing
        Try
            Dim det As String
            det = "Select venue_add1,isnull(venue_add2,'') venue_add2,isnull(venue_add3,'') venue_add3,venue_city,isnull(venue_state,'') venue_state," _
            & "isnull(venue_pin,0) venue_pin,isnull(venue_std_code,0) venue_std_code ,venue_email," _
            & "isnull(venue_phone_number,0) venue_phone_number,isnull(venue_fax_number,0) venue_fax_number,isnull(venue_seating_capacity,0) venue_seating_capacity" _
            & " from e_venues_mas where centre_numeric=" & Me.Drp_centre.SelectedValue & " and venue_code=" & Me.grd_venue.SelectedValue
            Dim cmd As New SqlCommand(det, rkUtility.getExamConn)

            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader()
            If dr.Read Then
                Me.txtvenueadd1.Text = dr("venue_add1")
                If (dr("venue_add2").ToString().Trim.Length <> 0) Then
                    Me.txtvenueadd2.Text = dr("venue_add2")
                End If
                If (dr("venue_add3").ToString().Trim.Length <> 0) Then
                    Me.txtvenueadd3.Text = dr("venue_add3")
                End If
                Me.txtvenuecity.Text = dr("venue_city")
                If dr("venue_state").ToString().Trim.Length <> 0 Then
                    Me.drp_venuestate.SelectedValue = dr("venue_state").ToString()
                End If
                If dr("venue_pin") <> 0 Then
                    Me.txtvenuepin.Text = dr("venue_pin")
                End If
                If dr("venue_std_code") <> 0 Then
                    Me.txtvenuestd.Text = dr("venue_std_code")
                End If
                If dr("venue_phone_number") <> 0 Then
                    Me.txtvenuephone.Text = dr("venue_phone_number")

                End If
                If (dr("venue_fax_number").ToString().Trim.Length <> 0) Then
                    Me.txtvenuefax.Text = dr("venue_fax_number")
                End If
                'If (dr("venue_seating_capacity").ToString().Trim.Length <> 0) Then
                '    Me.txt_venue_capacity.Text = dr("venue_seating_capacity")
                'End If
                If (dr("venue_email").ToString().Trim.Length <> 0) Then
                    Me.txt_emailid.Text = dr("venue_email")
                End If
            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString()
            Me.LBLERROR.Visible = True
        End Try
    End Sub
    Protected Sub grd_venue_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs)
        Dim cb_select As CheckBox = CType(Me.grd_venue.SelectedRow.FindControl("chk_already_selected"), CheckBox)
        If cb_select.Checked Then
            Me.lbl_hidden.Text = "1"
            Dim sup As Label = CType(Me.grd_venue.SelectedRow.FindControl("lbl_sup"), Label)
            If sup.Text.Trim.Length <> 0 Then
                Drp_sup.SelectedValue = sup.Text
            Else
                'Drp_sup.SelectedValue = 0   '<commented on: 31-03-111>
                Drp_sup.SelectedIndex = 0   '<Added on: 31-03-11>
            End If
            Dim lvl As Label = CType(Me.grd_venue.SelectedRow.FindControl("lbl_levels"), Label)
            txt_levels.Text = lvl.Text
        Else
            Me.lbl_hidden.Text = "0"

            'Drp_sup.SelectedValue = 0   '<commented on: 31-03-111>
            Drp_sup.SelectedIndex = 0   '<Added on: 31-03-11>
            txt_levels.Text = ""
        End If
        dispvenue()
        Me.grd_capacity.DataBind()
    End Sub

    Sub show_sup_levels(ByVal vc As Integer)
        Try
            Dim det As String
            det = "Select levels_allowed,isnull(staff_code,0) staff_code from e_exam_venues where " _
            & " exam_month=" & Session("next_exam_month") & " and exam_year=" & Session("next_exam_year") & "" _
            & " and venue_code=" & vc & " and centre_numeric=" & Drp_centre.SelectedValue

            Dim cmd As New SqlCommand(det, rkUtility.getExamConn)
            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader()
            If dr.Read Then
                Me.txt_levels.Text = dr("levels_allowed")
                'Me.Drp_sup.SelectedValue = dr("staff_code")
                'Else
                '    Me.txt_levels.Text = ""
                '    Me.Drp_sup.SelectedValue = 0
            End If
            dr.Close()
        Catch ex As Exception
            Me.LBLERROR.Text = ex.Message
            Me.LBLERROR.Visible = True
        End Try
    End Sub

    Private Sub dispfinance()
        'Retrieving records from grid to textboxes for editing
        Try
            Dim det As String
            'det = "Select staff_code,isnull(pref_adv_receipt,0) pref_adv_receipt,isnull(multicity_cheque_in_favour,'') multicity_cheque_in_favour,isnull(eft_name,'') eft_name," _
            '& "isnull(eft_account_type,0) eft_account_type,isnull(eft_account_number,0) eft_account_number," _
            '& "isnull(eft_bank_code,0) eft_bank_code,isnull(eft_bank_branch,'') eft_bank_branch," _
            '& "isnull(eft_ifsc_code,'') eft_ifsc_code,isnull(eft_city,'') eft_city,accom_in_favour," _
            '& " isnull(number_of_rooms,0) number_of_rooms,isnull(room_rent,0) room_rent,add_adv_in_favour,isnull(add_adv_amount,0) add_adv_amount,add_adv_reqd_for," _
            '& " other_remarks from e_staff_finacial_details" _
            '& " where staff_type=" & get_activity_desc() & " and staff_code = " & Me.grd_pers.SelectedValue & " And exam_month = " _
            '& Session("next_exam_month") & " and exam_year=" & Session("next_exam_year")

            det = "Select top 1 exam_month, exam_year, staff_code,isnull(pref_adv_receipt,0) pref_adv_receipt,isnull(multicity_cheque_in_favour,'') multicity_cheque_in_favour,isnull(eft_name,'') eft_name," _
            & "isnull(eft_account_type,0) eft_account_type,isnull(eft_account_number,0) eft_account_number," _
            & "isnull(eft_bank_code,0) eft_bank_code,isnull(eft_bank_branch,'') eft_bank_branch," _
            & "isnull(eft_ifsc_code,'') eft_ifsc_code,isnull(eft_city,'') eft_city,accom_in_favour," _
            & " isnull(number_of_rooms,0) number_of_rooms,isnull(room_rent,0) room_rent,add_adv_in_favour,isnull(add_adv_amount,0) add_adv_amount,add_adv_reqd_for," _
            & " other_remarks from e_staff_finacial_details" _
            & " where staff_type=" & get_activity_desc() & " and staff_code = " & Me.grd_pers.SelectedValue & " and ISNULL(eft_account_number,0)<>0 order by exam_year desc ,exam_month  desc  "


            Dim cmd As New SqlCommand(det, rkUtility.getExamConn)

            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader()
            If dr.Read Then
                ''''Added by vivek on 13-10-2015
                If dr("exam_month") = Session("next_exam_month") And dr("exam_year") = Session("next_exam_year") Then
                    Me.lbl_finance.Text = "1"
                Else
                    Me.lbl_finance.Text = "0"
                End If
                ''''''''''''''''''''''''''''''''
                Me.drp_pref.Visible = True
                Me.lbl_pref.Visible = True
                Me.drp_pref.DataBind()
                Me.drp_pref.SelectedValue = dr("pref_adv_receipt")
                enablefinance()
                If (dr("multicity_cheque_in_favour").ToString().Trim.Length <> 0) Then
                    Me.txtmulticity.Text = dr("multicity_cheque_in_favour")
                End If

                If dr("eft_name").ToString.Trim.Length <> 0 Then
                    Me.txt_accname.Text = dr("eft_name")
                End If
                Me.txt_accno.Text = dr("eft_account_number")
                Me.drp_acctype.DataBind()
                Me.drp_acctype.SelectedValue = dr("eft_account_type")
                Me.drp_bank.DataBind()
                If dr("eft_bank_code") Is Nothing Then
                    Me.drp_bank.SelectedValue = 0
                Else
                    Me.drp_bank.SelectedValue = dr("eft_bank_code")
                End If

                If dr("eft_bank_branch").ToString.Trim.Length <> 0 Then
                    Me.txt_accbranch.Text = dr("eft_bank_branch")
                End If
                If dr("eft_ifsc_code").ToString.Trim.Length <> 0 Then
                    Me.txt_ifsc.Text = dr("eft_ifsc_code")
                End If
                If dr("eft_city").ToString.Trim.Length <> 0 Then
                    Me.txt_acccity.Text = dr("eft_city")
                End If
                If Not dr("number_of_rooms") Is Nothing Then
                    Me.txt_no_of_rooms.Text = dr("number_of_rooms")
                End If

                If Not dr("room_rent") Is Nothing Then
                    Me.txt_room_rent.Text = dr("room_rent")
                End If
                If dr("add_adv_in_favour").ToString.Trim.Length <> 0 Then
                    Me.txt_advance_in_favour.Text = dr("add_adv_in_favour")
                End If
                If dr("accom_in_favour").ToString.Trim.Length <> 0 Then
                    Me.txt_accom_in_favour.Text = dr("accom_in_favour")
                End If
                If Not dr("add_adv_amount") Is Nothing Then
                    Me.txt_advance_amount.Text = dr("add_adv_amount")
                End If
                If dr("add_adv_reqd_for").ToString.Trim.Length <> 0 Then
                    Me.txt_advance_purpose.Text = dr("add_adv_amount")
                End If
                If dr("other_remarks").ToString.Trim.Length <> 0 Then
                    Me.txt_remarks.Text = dr("other_remarks")
                End If
            Else
                Me.drp_pref.Visible = True
                'Me.drp_pref.SelectedIndex = 0
                Me.lbl_pref.Visible = True
                Me.lbl_finance.Text = "0"
            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.Message
            Me.LBLERROR.Visible = True
        End Try
    End Sub

    Private Sub dispfinance1()
        'Retrieving records from grid to textboxes for editing
        Try
            Dim det As String
            'det = "Select staff_code,isnull(pref_adv_receipt,0) pref_adv_receipt,isnull(multicity_cheque_in_favour,'') multicity_cheque_in_favour,isnull(eft_name,'') eft_name," _
            '& "isnull(eft_account_type,0) eft_account_type,isnull(eft_account_number,0) eft_account_number," _
            '& "isnull(eft_bank_code,0) eft_bank_code,isnull(eft_bank_branch,'') eft_bank_branch," _
            '& "isnull(eft_ifsc_code,'') eft_ifsc_code,isnull(eft_city,'') eft_city,accom_in_favour," _
            '& " isnull(number_of_rooms,0) number_of_rooms,isnull(room_rent,0) room_rent,add_adv_in_favour,isnull(add_adv_amount,0) add_adv_amount,add_adv_reqd_for," _
            '& " other_remarks from e_staff_finacial_details" _
            '& " where staff_type=" & get_activity_desc() & " and staff_code = " & Me.grd_pers.SelectedValue & " And exam_month = " _
            '& Session("next_exam_month") & " and exam_year=" & Session("next_exam_year")

            det = "Select top 1 exam_month, exam_year, staff_code,isnull(pref_adv_receipt,0) pref_adv_receipt,isnull(multicity_cheque_in_favour,'') multicity_cheque_in_favour,isnull(eft_name,'') eft_name," _
            & "isnull(eft_account_type,0) eft_account_type,isnull(eft_account_number,0) eft_account_number," _
            & "isnull(eft_bank_code,0) eft_bank_code,isnull(eft_bank_branch,'') eft_bank_branch," _
            & "isnull(eft_ifsc_code,'') eft_ifsc_code,isnull(eft_city,'') eft_city,accom_in_favour," _
            & " isnull(number_of_rooms,0) number_of_rooms,isnull(room_rent,0) room_rent,add_adv_in_favour,isnull(add_adv_amount,0) add_adv_amount,add_adv_reqd_for," _
            & " other_remarks from e_staff_finacial_details" _
            & " where staff_type=" & get_activity_desc() & " and staff_code = " & Me.grd_pers.SelectedValue & "  order by exam_year desc ,exam_month  desc  "


            Dim cmd As New SqlCommand(det, rkUtility.getExamConn)

            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader()
            If dr.Read Then
                ''''Added by vivek on 13-10-2015
                If dr("exam_month") = Session("next_exam_month") And dr("exam_year") = Session("next_exam_year") Then
                    Me.lbl_finance.Text = "1"
                Else
                    Me.lbl_finance.Text = "0"
                End If
                ''''''''''''''''''''''''''''''''
                Me.drp_pref.Visible = True
                Me.lbl_pref.Visible = True
                Me.drp_pref.DataBind()
                Me.drp_pref.SelectedValue = dr("pref_adv_receipt")
                enablefinance()
                If (dr("multicity_cheque_in_favour").ToString().Trim.Length <> 0) Then
                    Me.txtmulticity.Text = dr("multicity_cheque_in_favour")
                End If

                If dr("eft_name").ToString.Trim.Length <> 0 Then
                    Me.txt_accname.Text = dr("eft_name")
                End If
                Me.txt_accno.Text = dr("eft_account_number")
                Me.drp_acctype.DataBind()
                Me.drp_acctype.SelectedValue = dr("eft_account_type")
                Me.drp_bank.DataBind()
                If dr("eft_bank_code") Is Nothing Then
                    Me.drp_bank.SelectedValue = 0
                Else
                    Me.drp_bank.SelectedValue = dr("eft_bank_code")
                End If

                If dr("eft_bank_branch").ToString.Trim.Length <> 0 Then
                    Me.txt_accbranch.Text = dr("eft_bank_branch")
                End If
                If dr("eft_ifsc_code").ToString.Trim.Length <> 0 Then
                    Me.txt_ifsc.Text = dr("eft_ifsc_code")
                End If
                If dr("eft_city").ToString.Trim.Length <> 0 Then
                    Me.txt_acccity.Text = dr("eft_city")
                End If
                If Not dr("number_of_rooms") Is Nothing Then
                    Me.txt_no_of_rooms.Text = dr("number_of_rooms")
                End If

                If Not dr("room_rent") Is Nothing Then
                    Me.txt_room_rent.Text = dr("room_rent")
                End If
                If dr("add_adv_in_favour").ToString.Trim.Length <> 0 Then
                    Me.txt_advance_in_favour.Text = dr("add_adv_in_favour")
                End If
                If dr("accom_in_favour").ToString.Trim.Length <> 0 Then
                    Me.txt_accom_in_favour.Text = dr("accom_in_favour")
                End If
                If Not dr("add_adv_amount") Is Nothing Then
                    Me.txt_advance_amount.Text = dr("add_adv_amount")
                End If
                If dr("add_adv_reqd_for").ToString.Trim.Length <> 0 Then
                    Me.txt_advance_purpose.Text = dr("add_adv_amount")
                End If
                If dr("other_remarks").ToString.Trim.Length <> 0 Then
                    Me.txt_remarks.Text = dr("other_remarks")
                End If
            Else
                Me.drp_pref.Visible = True
                'Me.drp_pref.SelectedIndex = 0
                Me.lbl_pref.Visible = True
                Me.lbl_finance.Text = "0"
            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.Message
            Me.LBLERROR.Visible = True
        End Try
    End Sub


    Protected Sub txtresipin_TextChanged(ByVal sender As Object, ByVal e As System.EventArgs)

    End Sub

    Protected Sub grd_venue_RowDataBound(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs)
        If e.Row.RowType = DataControlRowType.DataRow Then
            Dim cmd As New SqlCommand
            cmd.Connection = rkUtility.getExamConn
            Dim lbl As Label
            lbl = e.Row.FindControl("Label1")
            Dim sql As String = " select venue_identity,e_exam_venues.staff_code,e_exam_venues.levels_allowed,e_staff_personal_details.staff_name,e_venues_mas.venue_code from e_exam_venues,e_venues_mas,e_staff_personal_details where e_exam_venues.exam_month=" & Session("next_exam_month") & " and e_exam_venues.exam_year=" & Session("next_exam_year") _
            & " and e_exam_venues.centre_numeric=" & Me.Drp_centre.SelectedValue & " and e_exam_venues.venue_code=" & lbl.Text & " and e_venues_mas.centre_numeric=e_exam_venues.centre_numeric and e_exam_venues.staff_code=e_staff_personal_Details.staff_code and e_staff_personal_details.staff_type=(select activity_value  from e_parameters where activity_id=203)"

            Dim dr As SqlDataReader
            cmd.CommandText = sql
            dr = cmd.ExecuteReader
            Dim cb As CheckBox
            Dim sup As TextBox
            Dim lbl_sup As Label
            Dim lvl As Label
            cb = e.Row.FindControl("chk_already_selected")
            sup = e.Row.FindControl("txt_super")
            lbl_sup = e.Row.FindControl("lbl_sup")
            lvl = e.Row.FindControl("lbl_levels")
            If dr.Read() Then
                cb.Checked = True
                cb.Enabled = True
                sup.Text = dr("staff_name")
                lbl_sup.Text = dr("staff_code")
                lvl.Text = dr("levels_allowed")
            Else
                cb.Enabled = False
                cb.Checked = False
                sup.Text = ""
            End If
            sup.DataBind()
        End If
    End Sub

    Protected Sub chk_already_selected_CheckedChanged(ByVal sender As Object, ByVal e As System.EventArgs)
        Me.lbl_hidden.Text = "0"
        Dim cmd As New SqlCommand
        Dim sql As String = ""
        Try
            Dim cb_select As CheckBox = CType(Me.grd_venue.SelectedRow.FindControl("chk_already_selected"), CheckBox)
            Dim finalised As Char
            finalised = check_finalisation(Me.grd_venue.SelectedValue)
            If finalised = "N" Then
                cmd.Connection = rkUtility.getExamConn
                sql = " delete from e_exam_venues where e_exam_venues.exam_month=" & Session("next_exam_month") & " and e_exam_venues.exam_year=" & Session("next_exam_year") _
                & " and e_exam_venues.centre_numeric=" & Me.Drp_centre.SelectedValue & " and e_exam_venues.venue_code=" & Me.grd_venue.SelectedValue
                cmd.CommandText = sql
                cmd.ExecuteNonQuery()
                Me.grd_venue.DataBind()
                rkMessageBox("Removed venue")
                grd_venue.SelectedIndex = -1
                delete_capacity(Me.grd_venue.SelectedValue)
            Else
                rkMessageBox("Cannot Deselect As Venue Has Been finalised")
                Me.grd_venue.DataBind()
                grd_venue.SelectedIndex = -1
            End If
        Catch ex As Exception
            rkMessageBox("Please select the record and then uncheck")
            Me.grd_venue.DataBind()
        End Try
        cmd.Dispose()
    End Sub
    Function check_finalisation(ByVal venue_code As Integer) As Char
        Dim cmd As New SqlCommand
        Dim sql As String = ""
        Dim dr As SqlDataReader
        cmd.Connection = rkUtility.getExamConn
        sql = " select whether_finalized  from e_exam_venues where e_exam_venues.exam_month=" & Session("next_exam_month") & " and e_exam_venues.exam_year=" & Session("next_exam_year") _
        & " and e_exam_venues.centre_numeric=" & Me.Drp_centre.SelectedValue & " and e_exam_venues.venue_code=" & Me.grd_venue.SelectedValue
        cmd.CommandText = sql
        dr = cmd.ExecuteReader
        dr.Read()
        If dr("whether_finalized") = "Y" Then
            dr.Close()
            Return "Y"
        Else
            dr.Close()
            Return "N"
        End If
        cmd.Dispose()
    End Function
    'Fill the list of centres in dropdownlist
    Private Sub fill_centre_drpdown()
        Dim drcentre As SqlDataReader
        Dim cmdcentre As New SqlCommand
        Try
            Dim s As String
            s = "SELECT centre_numeric,centre_code,centre_name,state_name " _
                & " from e_exam_centre_mas,doeacc.dbo.g_state_codes where e_exam_centre_mas.centre_state_code=doeacc.dbo.g_state_codes.state_code order by centre_code"
            Dim Lst1 As New ListItem
            cmdcentre.Connection = rkUtility.getExamConn
            cmdcentre.CommandText = s
            drcentre = cmdcentre.ExecuteReader
            Me.Drp_centre.Items.Clear()
            Lst1.Text = "Centre Code , Name , State Name"
            Lst1.Value = 0
            Drp_centre.Items.Add(Lst1)
            While drcentre.Read
                If drcentre("centre_code") <> "INVAL" Then
                    Dim Lst As New ListItem
                    Lst.Text = drcentre("centre_code") & " , " & drcentre("centre_name") & " , " & drcentre("state_name")
                    Lst.Value = drcentre("centre_numeric")
                    Drp_centre.Items.Add(Lst)
                    Lst = Nothing
                End If
            End While
            drcentre.Close()
        Catch ex As Exception
            Me.LBLERROR.Visible = True
            LBLERROR.Text = ex.ToString
        Finally
            cmdcentre.Dispose()
        End Try
    End Sub
    Private Sub dispdetails()
        'Retrieving personal details records from grid to textboxes for editing
        Dim det As String
        det = "Select staff_name,staff_designation,staff_office_name,staff_office_add1," _
        & "isnull(staff_office_add2,'') staff_office_add2,isnull(staff_office_add3,'') staff_office_add3,staff_office_city,staff_office_state," _
        & "isnull(staff_office_pin,0) staff_office_pin,isnull(staff_office_std_code,0) staff_office_std_code," _
        & "isnull(staff_office_phone_number,0) staff_office_phone_number,isnull(staff_office_fax,0) staff_office_fax," _
        & "staff_residance_add1,isnull(staff_residance_add2,'') staff_residance_add2,isnull(staff_residance_add3,'') staff_residance_add3,isnull(staff_residance_city,'') staff_residance_city," _
        & "staff_residance_state,isnull(staff_residance_pin,0) staff_residance_pin,isnull(staff_residance_std_code,0) staff_residance_std_code,isnull(staff_residance_phone_number,0) staff_residance_phone_number," _
        & "isnull(staff_mobile_number,0) staff_mobile_number,isnull(staff_office_fax,0) staff_office_fax,isnull(staff_email_address,'') staff_email_address,isnull(staff_pan,'') staff_pan,isnull(alternate_official,'') alternate_official,isnull(alternate_official_std_code,0) alternate_official_std_code," _
        & "isnull(alternate_official_phone_number,0) alternate_official_phone_number, isnull(alternate_official_mobile_number,0) alternate_official_mobile_number,preferred_address from e_staff_personal_details where staff_type=" & get_activity_desc() & " and staff_code=" & Me.grd_pers.SelectedValue
        Dim cmd As New SqlCommand(det, rkUtility.getExamConn)
        Try
            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader()
            If dr.Read Then
                Me.Txtname.Text = dr("staff_name")
                Me.Txt_designation.Text = dr("staff_designation")
                Me.txt_organization.Text = dr("staff_office_name")
                If (dr("staff_pan").ToString().Trim.Length <> 0) Then
                    Me.txt_pan.Text = dr("staff_pan")
                End If
                Me.Txtofficeadd1.Text = dr("staff_office_add1")
                If (dr("staff_office_add2").ToString().Trim.Length <> 0) Then
                    Me.Txtofficeadd2.Text = dr("staff_office_add2")
                End If
                If (dr("staff_office_add3").ToString().Trim.Length <> 0) Then
                    Me.Txtofficeadd3.Text = dr("staff_office_add3")
                End If
                Me.txtofficecity.Text = dr("staff_office_city")
                Me.drpcorrstate.SelectedValue = dr("staff_office_state").ToString()
                If dr("staff_office_pin") <> 0 Then
                    Me.txtofficepin.Text = dr("staff_office_pin")
                End If
                If dr("staff_office_std_code") <> 0 Then
                    Me.Txtstd.Text = dr("staff_office_std_code")
                End If
                If dr("staff_office_phone_number") <> 0 Then
                    Me.Txtphone.Text = dr("staff_office_phone_number")
                End If
                Me.txtresiadd1.Text = dr("staff_residance_add1")
                If (dr("staff_residance_add2").ToString().Trim.Length <> 0) Then
                    Me.txtresiadd2.Text = dr("staff_residance_add2")
                End If
                If (dr("staff_residance_add3").ToString().Trim.Length <> 0) Then
                    Me.txtresiadd3.Text = dr("staff_residance_add3")
                End If
                Me.txtresicity.Text = dr("staff_residance_city")
                Me.drpresistate.SelectedValue = dr("staff_residance_state")
                If dr("staff_residance_pin") <> 0 Then
                    Me.txtresipin.Text = dr("staff_residance_pin")
                End If
                If dr("staff_residance_std_code") <> 0 Then
                    Me.txtresstd.Text = dr("staff_residance_std_code")
                End If
                If dr("staff_residance_phone_number") <> 0 Then
                    Me.txtresphone.Text = dr("staff_residance_phone_number")
                End If
                If dr("staff_mobile_number") <> 0 Then
                    Me.Txtmobile.Text = dr("staff_mobile_number")
                End If
                If (dr("staff_office_fax").ToString().Trim.Length <> 0) Then
                    Me.txtfaxno.Text = dr("staff_office_fax")
                End If
                If (dr("staff_email_address").ToString().Trim.Length <> 0) Then
                    Me.Txtemail.Text = dr("staff_email_address")
                End If
                If (dr("alternate_official").ToString().Trim.Length <> 0) Then
                    Me.txtalternate.Text = dr("alternate_official")
                End If
                If dr("alternate_official_std_code") <> 0 Then
                    Me.txtalternatestd.Text = dr("alternate_official_std_code")
                End If
                If dr("alternate_official_phone_number") <> 0 Then
                    Me.txtalternatephone.Text = dr("alternate_official_phone_number")
                End If
                If dr("alternate_official_mobile_number") <> 0 Then
                    Me.txtalternatemobile.Text = dr("alternate_official_mobile_number")
                End If
                Me.drp_pref_address.SelectedValue = dr("preferred_address")

            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        Finally
            cmd.Dispose()
        End Try
    End Sub

    Protected Sub drp_pref_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs)

        If Me.drp_pref.SelectedValue = 1 Or Me.drp_pref.SelectedValue = 3 Then
            enablefinance()

            Me.txt_accname.Text = ""
            Me.drp_acctype.SelectedIndex = -1
            Me.txt_accno.Text = ""
            Me.drp_bank.SelectedIndex = -1
            Me.txt_accbranch.Text = ""
            Me.txt_ifsc.Text = ""
            Me.txt_acccity.Text = ""

        Else
            If Me.drp_pref.SelectedValue = 2 Then
                enablefinance()
                Me.txtmulticity.Text = ""
            End If
        End If


    End Sub
    Private Sub rkMessageBox(ByVal msg As String)
        Dim rkMSG As String = String.Format("alert('" & msg & "')")
        ScriptManager.RegisterStartupScript(Page, Page.GetType(), "rkMSG", rkMSG, True)
    End Sub
    Private Sub enablefinance()
        Me.lbl_multicity.Visible = True
        Me.txtmulticity.Visible = True
        Me.lblaccname.Visible = True
        Me.txt_accname.Visible = True
        Me.lblacctype.Visible = True
        Me.drp_acctype.Visible = True
        Me.lbl_accno.Visible = True
        Me.txt_accno.Visible = True
        Me.lbl_accbank.Visible = True
        Me.drp_bank.Visible = True
        Me.lbl_accbranch.Visible = True
        Me.txt_accbranch.Visible = True
        Me.lbl_ifsc.Visible = True
        Me.txt_ifsc.Visible = True
        Me.lbl_city.Visible = True
        Me.txt_acccity.Visible = True
        Me.lbl_funds.Visible = True
        Me.txt_remarks.Visible = True
        Me.txt_no_of_rooms.Visible = True
        Me.txt_advance_in_favour.Visible = True
        Me.txt_advance_amount.Visible = True
        Me.txt_advance_purpose.Visible = True
        Me.txt_accom_in_favour.Visible = True
        Me.txt_room_rent.Visible = True
        Me.lbl_accom.Visible = True
        Me.lbl_remarks.Visible = True
        Me.lbl_room_rent.Visible = True
        Me.lbl_no_of_rooms.Visible = True
        Me.lbl_advance_amount.Visible = True
        Me.lbl_advance_in_favour.Visible = True
        Me.lbl_advance_purpose.Visible = True
        Me.lbl_additional.Visible = True
        Me.lbl_accom_in_favour.Visible = True
    End Sub

    Private Sub hidefinance()
        Me.lbl_message_finance.Visible = True
        Me.lbl_multicity.Visible = False
        Me.txtmulticity.Visible = False
        Me.lblaccname.Visible = False
        Me.txt_accname.Visible = False
        Me.lblacctype.Visible = False
        Me.drp_acctype.Visible = False
        Me.lbl_accno.Visible = False
        Me.txt_accno.Visible = False
        Me.lbl_accbank.Visible = False
        Me.drp_bank.Visible = False
        Me.lbl_accbranch.Visible = False
        Me.txt_accbranch.Visible = False
        Me.lbl_ifsc.Visible = False
        Me.txt_ifsc.Visible = False
        Me.lbl_city.Visible = False
        Me.txt_acccity.Visible = False
        Me.lbl_funds.Visible = False
        Me.txt_remarks.Visible = False
        Me.txt_no_of_rooms.Visible = False
        Me.txt_advance_in_favour.Visible = False
        Me.txt_advance_amount.Visible = False
        Me.txt_advance_purpose.Visible = False
        Me.txt_room_rent.Visible = False
        Me.txt_accom_in_favour.Visible = False
        Me.lbl_accom.Visible = False
        Me.lbl_remarks.Visible = False
        Me.lbl_room_rent.Visible = False
        Me.lbl_no_of_rooms.Visible = False
        Me.lbl_advance_amount.Visible = False
        Me.lbl_advance_in_favour.Visible = False
        Me.lbl_advance_purpose.Visible = False
        Me.lbl_additional.Visible = False
        Me.lbl_accom_in_favour.Visible = False
    End Sub

    Protected Sub grd_capacity_RowDataBound(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs)
        'Capacity to be updated / displayed / added
        Dim flag As Integer = 1
        If e.Row.RowType = DataControlRowType.DataRow Then
            Dim lbllvl As Label = e.Row.FindControl("lbl_lvl")
            Dim lbledate As Label = e.Row.FindControl("lbl_exam")
            Dim txtcap As TextBox = e.Row.FindControl("txt_capacity")
            If Me.lbl_level.Text = lbllvl.Text And flag <> 1 Then
                lbllvl.Visible = False
            Else
                Me.lbl_level.Text = lbllvl.Text
                flag = 2
            End If
            If Me.lbl_date.Text = lbledate.Text Then
                lbledate.Visible = False
            Else
                lbledate.Visible = True
                Me.lbl_date.Text = lbledate.Text
            End If

            If Txt_capacity.Text.Trim.Length <> 0 Then
                If txtcap.Text = 0 Then
                    txtcap.Text = Convert.ToInt16(Txt_capacity.Text)
                End If
            End If
        End If
    End Sub

    Protected Sub grd_capacity_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs)

    End Sub

    Protected Sub View4_Activate(ByVal sender As Object, ByVal e As System.EventArgs)
        Me.Txt_capacity.Text = ""

        Me.Drp_centre.Enabled = False

        If Me.grd_venue.SelectedIndex = -1 Then
            Me.grd_capacity.Visible = False
            Me.Label22.Text = "Please select a venue to enter capacity"
            Me.lbl_venueaddress.Visible = False
        Else
            If Me.lbl_hidden.Text = "1" Then
                Me.grd_capacity.Visible = True
                Me.Label22.Text = "Maximum number of candidates which may have to be accomodated each day"
                Me.lbl_venueaddress.Text = " " & Me.txtvenueadd1.Text.Trim & " " & Me.txtvenueadd2.Text.Trim & " " & Me.txtvenuecity.Text.Trim
                Dim x As Integer = checkvenue()
                'If x = 0 Then
                'NO CAPACITIES IN E_VENUES_CAPACITY FOR THIS VENUE IDENTITY So first time ask capacity

                'End If
                Me.lbl_venueaddress.Visible = True
                ' insertvenuecap()
                delete_insert_capacities(grd_venue.SelectedValue, Drp_centre.SelectedValue)
                Me.Label22.Text = "Maximum number of candidates which may have to be accomodated each day"
                ' Else
                'SOME CAPACITIES ALREADY LYING IN E_VENUES_CAPACITY FOR THIS VENUE IDENTITY
                ' delete_insert_capacities(grd_venue.SelectedValue, Drp_centre.SelectedValue)
                'End If
                Me.grd_capacity.DataBind()
                Me.lbl_capacitychanged.Text = "Changed"

            Else
                Me.Label22.Text = "This venue has not been allocated for current exam.<br> For entering capacity please select/save this venue in" & "'" & "VENUE DETAILS" & "'" & " tab"
                Me.lbl_capacitychanged.Text = ""
                Me.lbl_venueaddress.Visible = False
            End If
        End If
    End Sub
    Private Sub insertcapacity(ByVal grd_cap As GridView)
        Try
            Dim flag As Integer = 0
            Dim videntity As Label
            For Each r As GridViewRow In grd_cap.Rows
                Dim tcapacity As TextBox = r.FindControl("txt_capacity")
                If tcapacity.Text.Trim.Length <> 0 Then
                    Dim capacity As Integer
                    capacity = tcapacity.Text
                    Dim lbledate As Label = r.FindControl("lbl_exam")
                    Dim lbllvl As Label = r.FindControl("lbl_lvl")
                    Dim lblsessn As Label = r.FindControl("lbl_session")
                    videntity = r.FindControl("lbl_videntity")
                    updatecapacity(videntity.Text, lbllvl.Text, doeacc_validation_functions_exam.DateToMMDDYYYY(lbledate.Text), lblsessn.Text, capacity)
                    flag = 1
                End If
            Next
            If flag = 1 Then
                update_capacity_in_venuesmas(videntity.Text)
            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        End Try
    End Sub

    Private Sub updatecapacity(ByVal videntity As Integer, ByVal level As String, ByVal examdate As DateTime, ByVal sesion As String, ByVal caps As Integer)
        Try
            Dim updatequery As String = "update e_venues_capacity set  capacity=" & IIf(caps <> 0, caps, 0) & ",user_id=" & Session("uid") _
            & ",entry_date='" & rkUtility.getServerDate & "' where venue_identity=" _
            & videntity & " and level_code='" & level & "' and exam_date='" & examdate & "' and session='" _
            & sesion & "'"
            Dim cmd As SqlCommand = New SqlCommand(updatequery, rkUtility.getExamConn)
            cmd.ExecuteNonQuery()
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        End Try
    End Sub
    Private Sub insertpers()
        'Insert a new record in personal details
        Dim cmd As SqlCommand = New SqlCommand
        cmd.Connection = rkUtility.getExamConn

        Try
            If Page.IsValid Then
                'Adding a new record to personal details
                Dim staffcode As Integer = gencode()
                Dim insquery As String = "insert into e_staff_personal_details(staff_type,staff_code," _
                & "staff_name,staff_designation,staff_office_name,staff_office_add1,staff_office_add2,staff_office_add3," _
                & "staff_office_city,staff_office_state,staff_office_pin,staff_office_std_code,staff_office_phone_number," _
                & "staff_office_fax,staff_residance_add1,staff_residance_add2,staff_residance_add3,staff_residance_city,staff_residance_state," _
                & "staff_residance_pin,staff_residance_std_code,staff_residance_phone_number,staff_mobile_number,staff_email_address," _
                & "user_id,entry_date,centre_numeric,staff_pan,alternate_official,alternate_official_std_code,alternate_official_phone_number," _
                & "alternate_official_mobile_number,preferred_address) values(" & get_activity_desc() & " ," & staffcode.ToString() & ",'" & Me.Txtname.Text & "','" _
                & Me.Txt_designation.Text & "','" & Me.txt_organization.Text & "','" & Me.Txtofficeadd1.Text _
                & "','" & Me.Txtofficeadd2.Text & "','" & Me.Txtofficeadd3.Text & "','" & Me.txtofficecity.Text _
                & "','" & Me.drpcorrstate.SelectedValue & "'," & IIf(Me.txtofficepin.Text.Trim.Length = 0, "NULL", Me.txtofficepin.Text) _
                & "," & IIf(Me.Txtstd.Text.Trim.Length = 0, "NULL", Me.Txtstd.Text) & "," & IIf(Me.Txtphone.Text.Trim.Length = 0, "NULL", Me.Txtphone.Text.Trim) _
                & "," & IIf(Me.txtfaxno.Text.Trim.Length = 0, "NULL", Me.txtfaxno.Text) _
                & ",'" & Me.txtresiadd1.Text & "','" & Me.txtresiadd2.Text & "','" & Me.txtresiadd3.Text & "','" & Me.txtresicity.Text _
                & "','" & Me.drpresistate.SelectedValue & "'," & IIf(Me.txtresipin.Text.Trim.Length = 0, "NULL", Me.txtresipin.Text) _
                & "," & IIf(Me.txtresstd.Text.Trim.Length = 0, "NULL", Me.txtresstd.Text) & "," & IIf(Me.txtresphone.Text.Trim.Length = 0, "NULL", Me.txtresphone.Text) & "," _
                & IIf(Me.Txtmobile.Text.Trim.Length = 0, "NULL", Me.Txtmobile.Text) _
                & ",'" & Me.Txtemail.Text & "'," & Session("uid") & ",'" & rkUtility.getServerDate & "'," & Me.Drp_centre.SelectedValue & ",'" & Me.txt_pan.Text.ToUpper & "','" _
                & Me.txtalternate.Text & "'," & IIf(Me.txtalternatestd.Text.Trim.Length = 0, "NULL", Me.txtalternatestd.Text) & "," & IIf(Me.txtalternatephone.Text.Trim.Length = 0, "NULL", Me.txtalternatephone.Text) _
                & "," & IIf(Me.txtalternatemobile.Text.Trim.Length = 0, "NULL", Me.txtalternatemobile.Text) & ",'" & Me.drp_pref_address.SelectedValue & "')"
                cmd.CommandText = insquery
                Me.UpdateProgress1.Visible = True
                cmd.CommandTimeout = 0
                cmd.ExecuteNonQuery()

                Me.grd_pers.DataBind()
                rkMessageBox("Personal Details Saved")
                clearform()
            End If
        Catch ex As Exception

            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        Finally
            cmd.Dispose()
        End Try

    End Sub
    Private Sub updatepers()
        'Updating personal details
        Dim cmd As SqlCommand = New SqlCommand

        Try
            cmd.Connection = rkUtility.getExamConn
            If Page.IsValid Then
                Dim upquery As String = "update e_staff_personal_details set staff_name='" _
                & Me.Txtname.Text & "',staff_designation='" & Me.Txt_designation.Text & "',staff_office_name='" _
                & Me.txt_organization.Text & "',staff_office_add1='" & Me.Txtofficeadd1.Text & "',staff_office_add2='" _
                & Me.Txtofficeadd2.Text & "',staff_office_add3='" & Me.Txtofficeadd3.Text & "', staff_office_city='" _
                & Me.txtofficecity.Text & "',staff_office_state='" & Me.drpcorrstate.SelectedValue & "',staff_office_pin=" _
                & IIf(Me.txtofficepin.Text.Trim.Length = 0, "NULL", Me.txtofficepin.Text) & ",staff_office_std_code=" _
                & IIf(Me.Txtstd.Text.Trim.Length = 0, "NULL", Me.Txtstd.Text) & ",staff_office_phone_number=" _
                & IIf(Me.Txtphone.Text.Trim.Length = 0, "NULL", Me.Txtphone.Text) & ",staff_office_fax=" & IIf(Me.txtfaxno.Text.Length <> 0, Me.txtfaxno.Text.Trim, "NULL") _
                & ",staff_residance_add1='" & Me.txtresiadd1.Text _
                & "',staff_residance_add2='" & Me.txtresiadd2.Text & "',staff_residance_add3='" & Me.txtresiadd3.Text _
                & "',staff_residance_city='" & Me.txtresicity.Text & "',staff_residance_state='" & Me.drpresistate.SelectedValue _
                & "',staff_residance_pin=" & IIf(Me.txtresipin.Text.Trim.Length = 0, "NULL", Me.txtresipin.Text) _
                & ",staff_residance_std_code=" & IIf(Me.txtresstd.Text.Trim.Length = 0, "NULL", Me.txtresstd.Text) _
                & ",staff_residance_phone_number=" & IIf(Me.txtresphone.Text.Trim.Length = 0, "NULL", Me.txtresphone.Text) _
                & ",staff_mobile_number=" & IIf(Me.Txtmobile.Text.Trim.Length = 0, "NULL", Me.Txtmobile.Text) _
                & ",staff_email_address='" & Me.Txtemail.Text & "',user_id='" & Session("uid") & "',entry_date='" _
                & rkUtility.getServerDate.ToShortDateString & "',centre_numeric=" & Me.Drp_centre.SelectedValue & ",staff_pan='" _
                & Me.txt_pan.Text.ToUpper & "',alternate_official='" & Me.txtalternate.Text & "', preferred_address='" & Me.drp_pref_address.SelectedValue _
                & "',alternate_official_std_code=" & IIf(Me.txtalternatestd.Text.Trim.Length = 0, "NULL", Me.txtalternatestd.Text) _
                & ",alternate_official_phone_number=" & IIf(Me.txtalternatephone.Text.Trim.Length = 0, "NULL", Me.txtalternatephone.Text) _
                & ",alternate_official_mobile_number=" & IIf(Me.txtalternatemobile.Text.Trim.Length = 0, "NULL", Me.txtalternatemobile.Text) _
                & " where staff_code=" & Me.grd_pers.SelectedValue
                cmd.CommandText = upquery
                cmd.CommandTimeout = 0
                cmd.Transaction = trans
                Me.UpdateProgress1.Visible = True
                cmd.ExecuteNonQuery()

                'trans.Commit()
                Me.grd_pers.DataBind()
                rkMessageBox("Details Updated")
            End If
        Catch ex As Exception
            'trans.Rollback()
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        Finally
            cmd.Dispose()
        End Try
        Me.grd_pers.DataBind()
    End Sub
    Private Sub insertvenue()
        Dim cmd As SqlCommand = New SqlCommand
        Dim cmd1 As SqlCommand = New SqlCommand
        cmd1.Connection = rkUtility.getExamConn
        cmd.Connection = rkUtility.getExamConn

        Try
            'Adding a new record to venue_mas as well as to e_exam_venues
            Dim vcode As Integer = genvenuecode(Me.Drp_centre.SelectedValue)
            If Page.IsValid Then
                Dim insquery As String = "insert into e_venues_mas(centre_numeric,venue_code,venue_add1,venue_add2," _
                & "venue_add3,venue_city,user_id,entry_date, venue_state, venue_pin,venue_std_code" _
                & " ,venue_phone_number,venue_fax_number,venue_email) values(" & Me.Drp_centre.SelectedValue _
                & "," & vcode & ",'" & Me.txtvenueadd1.Text & "','" & Me.txtvenueadd2.Text & "','" _
                & Me.txtvenueadd3.Text & "','" & Me.txtvenuecity.Text & "'," & Session("uid") _
                & ",'" & rkUtility.getServerDate & "','" & Me.drp_venuestate.SelectedValue & "'," & IIf(Me.txtvenuepin.Text.Trim.Length = 0, "NULL", Me.txtvenuepin.Text) _
                & "," & IIf(Me.txtvenuestd.Text.Trim.Length = 0, "NULL", Me.txtvenuestd.Text) & "," & IIf(Me.txtvenuephone.Text.Trim.Length = 0, "NULL", Me.txtvenuephone.Text) _
                & "," & IIf(Me.txtvenuefax.Text.Trim.Length = 0, "NULL", Me.txtvenuefax.Text) & "" _
                & ",'" & Me.txt_emailid.Text & "')"
                cmd.CommandText = insquery
                cmd.CommandTimeout = 0
                cmd.ExecuteNonQuery()
                Dim insquery1 As String
                insquery1 = "insert into e_exam_venues(exam_month,exam_year,centre_numeric,venue_code," _
                & "user_id,entry_date,staff_code,levels_allowed) values(" & Session("next_exam_month") & "," & Session("next_exam_year") _
                & "," & Me.Drp_centre.SelectedValue & "," & vcode.ToString() & "," & Session("uid") & ",getdate()," & Drp_sup.SelectedValue & ",'" & txt_levels.Text & "')"
                Me.UpdateProgress1.Visible = True
                cmd1.CommandText = insquery1
                cmd1.CommandTimeout = 0
                cmd1.ExecuteNonQuery()

                ' trans.Commit()
                Me.grd_venue.DataBind()
                rkMessageBox("Venue Saved")
                grd_venue.SelectedIndex = -1
            End If
        Catch ex As Exception
            'trans.Rollback()
            Me.LBLERROR.Text = ex.ToString()
            Me.LBLERROR.Visible = True
            cmd.Dispose()
        End Try
    End Sub
    Private Function get_activity_desc() As Integer
        Dim conn As SqlConnection = rkUtility.getExamConn
        Dim activityval As Integer = 0
        Dim getactivity As String = "select activity_value from e_parameters where activity_id=203"
        Dim cmd As SqlCommand = New SqlCommand(getactivity, conn)
        Dim dr As SqlDataReader
        dr = cmd.ExecuteReader
        If dr.Read Then
            activityval = dr("activity_value")
            Return activityval
        End If
        Return 0
    End Function

    Protected Sub View1_Activate(ByVal sender As Object, ByVal e As System.EventArgs)
        Me.Drp_centre.Enabled = True
    End Sub

    Protected Sub View3_Activate(ByVal sender As Object, ByVal e As System.EventArgs)
        Me.Drp_centre.Enabled = False
    End Sub

    Protected Sub View2_Activate(ByVal sender As Object, ByVal e As System.EventArgs)
        Me.Drp_centre.Enabled = False

    End Sub
    Private Function checkvenue() As Integer
        Dim cmd As SqlCommand = New SqlCommand
        cmd.Connection = rkUtility.getExamConn
        Try

            Dim vquery As String = "select * from e_venues_capacity where venue_identity=(select venue_identity from" _
            & " e_exam_venues where venue_code=" & Me.grd_venue.SelectedValue & " and centre_numeric=" _
            & Me.Drp_centre.SelectedValue & " and exam_month=" & Session("next_exam_month") & " and exam_year=" & Session("next_exam_year") & " )"
            cmd.CommandText = vquery
            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader()
            If dr.Read Then
                Return 1
            Else
                Return 0
            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        End Try
    End Function
    Private Sub insertvenuecap()
        Dim venuequery As String
        Dim videntity As Integer
        Dim second_sat As New SqlParameter("@p_SecondSat_date", SqlDbType.DateTime)
        Try
            venuequery = "select venue_identity from " _
            & " e_exam_venues where venue_code=" & Me.grd_venue.SelectedValue & " and centre_numeric=" _
            & Me.Drp_centre.SelectedValue & " and exam_month= " & Session("next_exam_month") & " and exam_year=" _
            & Session("next_exam_year")
            Dim cmd As SqlCommand = New SqlCommand(venuequery, rkUtility.getExamConn)
            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader
            If dr.Read Then
                videntity = dr("venue_identity")
            End If
            cmd.Dispose()
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        End Try
        Try
            Dim cmd As SqlCommand = New SqlCommand()
            cmd.Connection = rkUtility.getExamConn
            cmd.CommandType = CommandType.StoredProcedure
            cmd.CommandText = "exam_get_second_saturday"
            Dim next_dt As String = Session("next_exam_month") & "/1/" & Session("next_exam_year")
            cmd.Parameters.Add("@p_StartDate", SqlDbType.DateTime).Value = Convert.ToDateTime(next_dt)
            second_sat.Direction = ParameterDirection.Output
            cmd.Parameters.Add(second_sat)
            cmd.ExecuteNonQuery()
            cmd.Dispose()
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        End Try


        Try
            Dim cnt As Integer
            Dim level_cnt As Integer
            Dim lvl As Char
            For level_cnt = 0 To txt_levels.Text.Trim.Length - 1
                lvl = txt_levels.Text.Trim.Substring(level_cnt, 1)
                For cnt = 1 To 10
                    Dim levelquery As String
                    levelquery = "select * from g_level_exam_sessions where level_code='" & lvl & "' order by level_order,session_code desc"
                    Dim cmd1 As SqlCommand = New SqlCommand(levelquery, rkUtility.getExamConn)
                    Dim dr As SqlDataReader
                    dr = cmd1.ExecuteReader
                    While dr.Read
                        addquery = "insert into e_venues_capacity(venue_identity,level_code,exam_date,session" _
                        & ",capacity,user_id,entry_date) values(" & videntity & ",'" & dr("level_code").ToString & "','" & second_sat.Value.ToString & "','" & dr("session_code").ToString _
                        & "',0," & Session("uid") & ",'" & rkUtility.getServerDate & "')"
                        Dim cmd2 As SqlCommand = New SqlCommand(addquery, rkUtility.getExamConn)
                        cmd2.ExecuteNonQuery()
                    End While
                    second_sat.Value = Convert.ToDateTime(second_sat.Value).AddDays(1)
                Next
            Next level_cnt
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        End Try
    End Sub
    Private Sub insertfinance()
        Dim cmd As SqlCommand = New SqlCommand
        cmd.Connection = rkUtility.getExamConn
        Try
            If Page.IsValid Then
                'Adding a new record to personal details
                Dim staffcode As Integer = grd_pers.SelectedValue
                Dim insquery As String = "insert into e_staff_finacial_details (staff_type,staff_code,exam_month,exam_year,pref_adv_receipt,multicity_cheque_in_favour,eft_name,eft_account_type,eft_account_number,eft_bank_code,eft_bank_branch,eft_ifsc_code,eft_city,accom_in_favour,number_of_rooms,room_rent,add_adv_in_favour,add_adv_amount,add_adv_reqd_for,other_remarks,user_id,entry_date) " _
                & "values(" & get_activity_desc() & "," & staffcode.ToString() & "," & Session("next_exam_month") & "," _
                & Session("next_exam_year") & "," & Me.drp_pref.SelectedValue & ", '" _
                & Me.txtmulticity.Text & "','" & Me.txt_accname.Text & "'," & IIf(Me.drp_acctype.SelectedValue, Me.drp_acctype.SelectedValue, "NULL") _
                & "," & IIf(Me.txt_accno.Text.Trim.Length = 0, "NULL", Me.txt_accno.Text) & "," _
                & IIf(Me.drp_bank.SelectedValue, Me.drp_bank.SelectedValue, "NULL") & ",'" _
                & Me.txt_accbranch.Text & "','" & Me.txt_ifsc.Text & "','" & Me.txt_acccity.Text & "','" & Me.txt_accom_in_favour.Text _
                & "'," & IIf(Me.txt_no_of_rooms.Text.Trim.Length = 0, "NULL", Me.txt_no_of_rooms.Text) & "," _
                & IIf(Me.txt_room_rent.Text.Trim.Length = 0, "NULL", Me.txt_room_rent.Text) & ",'" _
                & Me.txt_advance_in_favour.Text & "'," & IIf(Me.txt_advance_amount.Text.Trim.Length = 0, "NULL", Me.txt_advance_amount.Text) _
                & ",'" & Me.txt_advance_purpose.Text & "','" & Me.txt_remarks.Text & "','" & Session("uid") _
                & "','" & rkUtility.getServerDate & "')"
                cmd.CommandText = insquery
                cmd.CommandTimeout = 0
                cmd.ExecuteNonQuery()
                rkMessageBox("Financial Details Saved")
                Me.lbl_finance.Text = "1"
            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        Finally
            cmd.Dispose()
        End Try
    End Sub

    Protected Sub CustomValidator1_ServerValidate(ByVal source As Object, ByVal args As System.Web.UI.WebControls.ServerValidateEventArgs)
        Dim i As Integer
        args.IsValid = True
        For i = 0 To args.Value.Trim.Length - 1
            If args.Value.ToUpper.Substring(i, 1) = "A" Or args.Value.ToUpper.Substring(i, 1) = "B" Or args.Value.ToUpper.Substring(i, 1) = "C" Or args.Value.ToUpper.Substring(i, 1) = "O" Then

            Else
                args.IsValid = False
                CustomValidator1.ErrorMessage = "Invalid Modules"
                Exit For
            End If
        Next i

    End Sub

    Protected Sub CustomValidator2_ServerValidate(ByVal source As Object, ByVal args As System.Web.UI.WebControls.ServerValidateEventArgs)
        Dim cmd As SqlCommand = New SqlCommand
        cmd.Connection = rkUtility.getExamConn
        Try
            Dim vquery As String
            If Me.grd_venue.SelectedValue Is Nothing And Me.txtvenueadd1.Text.Trim.Length <> 0 Then
                vquery = "select staff_code from e_exam_venues" _
                & " where centre_numeric=" & Me.Drp_centre.SelectedValue & "" _
                & " and exam_month=" & Session("next_exam_month") & "" _
                & " and exam_year=" & Session("next_exam_year") & "" _
                & " and staff_code=" & Drp_sup.SelectedValue
            Else
                vquery = "select staff_code from e_exam_venues" _
                & " where centre_numeric=" & Me.Drp_centre.SelectedValue & "" _
                & " and exam_month=" & Session("next_exam_month") & "" _
                & " and exam_year=" & Session("next_exam_year") & "" _
                & " and staff_code=" & Drp_sup.SelectedValue & " And venue_code <> " & Me.grd_venue.SelectedValue
            End If

            cmd.CommandText = vquery
            Dim dr As SqlDataReader
            dr = cmd.ExecuteReader()
            If dr.Read Then
                args.IsValid = False
                CustomValidator2.ErrorMessage = "Already Allocated"
            Else
                args.IsValid = True
                CustomValidator2.ErrorMessage = ""
            End If
        Catch ex As Exception
            Me.LBLERROR.Text = ex.ToString
            Me.LBLERROR.Visible = True
        End Try
    End Sub
    Sub update_capacity_in_venuesmas(ByVal videntity As Integer)
        Dim cmdCapacity As New SqlCommand
        cmdCapacity.Connection = rkUtility.getExamConn
        cmdCapacity.CommandType = CommandType.StoredProcedure

        cmdCapacity.CommandText = "exam_update_capacity"

        Dim v_Stream_Code As New SqlParameter
        Dim v_Exam_Month As New SqlParameter
        Dim v_Exam_Year As New SqlParameter
        Dim v_venue_identity As New SqlParameter


        cmdCapacity.Parameters.Add("@v_Stream_Code", SqlDbType.Int).Value = Session("stream_code")
        cmdCapacity.Parameters.Add("@v_Exam_Month", SqlDbType.Int).Value = Session("next_exam_month")
        cmdCapacity.Parameters.Add("@v_Exam_Year", SqlDbType.Int).Value = Session("next_exam_year")
        cmdCapacity.Parameters.Add("@v_venue_identity", SqlDbType.BigInt).Value = videntity


        cmdCapacity.Parameters("@v_Stream_Code").Direction = ParameterDirection.Input
        cmdCapacity.Parameters("@v_Exam_Month").Direction = ParameterDirection.Input
        cmdCapacity.Parameters("@v_Exam_Year").Direction = ParameterDirection.Input
        cmdCapacity.Parameters("@v_venue_identity").Direction = ParameterDirection.Input

        cmdCapacity.ExecuteNonQuery()
        cmdCapacity.Dispose()
    End Sub
    Sub delete_capacity(ByVal venuecode As Integer)
        Dim cmdCapacity As New SqlCommand
        cmdCapacity.Connection = rkUtility.getExamConn
        cmdCapacity.CommandType = CommandType.StoredProcedure

        cmdCapacity.CommandText = "exam_delete_capacity"

        Dim v_Centre_Numeric As New SqlParameter
        Dim v_Exam_Month As New SqlParameter
        Dim v_Exam_Year As New SqlParameter
        Dim v_venue_code As New SqlParameter


        cmdCapacity.Parameters.Add("@v_Centre_Numeric", SqlDbType.BigInt).Value = Drp_centre.SelectedValue
        cmdCapacity.Parameters.Add("@v_Exam_Month", SqlDbType.Int).Value = Session("next_exam_month")
        cmdCapacity.Parameters.Add("@v_Exam_Year", SqlDbType.Int).Value = Session("next_exam_year")
        cmdCapacity.Parameters.Add("@v_venue_code", SqlDbType.BigInt).Value = venuecode


        cmdCapacity.Parameters("@v_Centre_Numeric").Direction = ParameterDirection.Input
        cmdCapacity.Parameters("@v_Exam_Month").Direction = ParameterDirection.Input
        cmdCapacity.Parameters("@v_Exam_Year").Direction = ParameterDirection.Input
        cmdCapacity.Parameters("@v_venue_code").Direction = ParameterDirection.Input
        cmdCapacity.ExecuteNonQuery()
        cmdCapacity.Dispose()
    End Sub
    Sub delete_insert_capacities(ByVal venue As Integer, ByVal centre As Integer)
        Try
            Dim cmdCapacity As New SqlCommand
            cmdCapacity.Connection = rkUtility.getExamConn
            cmdCapacity.CommandType = CommandType.StoredProcedure

            cmdCapacity.CommandText = "exam_delete_insert_capacity"

            Dim v_Centre_Numeric As New SqlParameter
            Dim v_Exam_Month As New SqlParameter
            Dim v_Exam_Year As New SqlParameter
            Dim v_venue_code As New SqlParameter
            Dim v_cap As New SqlParameter
            Dim v_uid As New SqlParameter
            Dim cap As Integer
            If Txt_capacity.Text.Trim.Length <> 0 Then
                cap = Convert.ToInt16(Txt_capacity.Text)
            Else
                cap = 0
            End If


            cmdCapacity.Parameters.Add("@v_Centre_Numeric", SqlDbType.BigInt).Value = centre
            cmdCapacity.Parameters.Add("@v_Exam_Month", SqlDbType.Int).Value = Session("next_exam_month")
            cmdCapacity.Parameters.Add("@v_Exam_Year", SqlDbType.Int).Value = Session("next_exam_year")
            cmdCapacity.Parameters.Add("@v_venue_code", SqlDbType.BigInt).Value = venue
            cmdCapacity.Parameters.Add("@v_cap", SqlDbType.Int).Value = cap
            cmdCapacity.Parameters.Add("@v_uid", SqlDbType.BigInt).Value = Session("uid")


            cmdCapacity.Parameters("@v_Centre_Numeric").Direction = ParameterDirection.Input
            cmdCapacity.Parameters("@v_Exam_Month").Direction = ParameterDirection.Input
            cmdCapacity.Parameters("@v_Exam_Year").Direction = ParameterDirection.Input
            cmdCapacity.Parameters("@v_venue_code").Direction = ParameterDirection.Input
            cmdCapacity.Parameters("@v_cap").Direction = ParameterDirection.Input
            cmdCapacity.Parameters("@v_uid").Direction = ParameterDirection.Input

            cmdCapacity.ExecuteNonQuery()
            cmdCapacity.Dispose()
        Catch ex As Exception

        End Try


    End Sub


    Protected Sub Button2_Click(ByVal sender As Object, ByVal e As System.EventArgs)
        grd_capacity.DataBind()
    End Sub


    'Protected Sub btn_Switch_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btn_Switch.Click
    '    Dim confirmValue As String = Request.Form("confirm_value")
    '    If confirmValue = "Yes" Then
    '        If btn_Switch.Text = "Switch Next Exam" Then
    '            btn_Switch.Text = "Switch Prev Exam"
    '            btn_Switch.BackColor = System.Drawing.Color.LightYellow
    '            ''Drpfrommonth.SelectedValue = Session("next_exam_month")
    '            lbl_year.Text = Session("next_exam_year")
    '            lbl_month.Text = Session("next_exam_month")
    '        Else
    '            btn_Switch.Text = "Switch Next Exam"
    '            btn_Switch.BackColor = System.Drawing.Color.LightGreen
    '            '' Drpfrommonth.SelectedValue = Session("prev_exam_month")
    '            lbl_year.Text = Session("prev_exam_year")
    '            lbl_month.Text = Session("prev_exam_month")
    '        End If
    '    End If
    'End Sub
End Class
