<%@ Page Language="C#" AutoEventWireup="true" CodeFile="OABC_finalized_venue.aspx.cs" Inherits="OABC_finalized_venue" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>Regional Center &raquo; City (Exam Center) &raquo; Venues</title>
    <meta name="color-scheme" content="light only" />
    <meta name="darkreader-lock" />

    <style type="text/css">

        /* =========================================================
           GLOBAL
           ========================================================= */

        html {
            color-scheme: light only !important;
            background: #eef5fb !important;
        }

        * {
            box-sizing: border-box;
        }

        html,
        body {
            min-height: 100%;
            background: #eef5fb !important;
        }

        body {
            font-family: Verdana, 'Segoe UI', Arial, sans-serif;
            font-size: 12.5px;
            color: #1c2e3f !important;
            margin: 0;
        }

        .oabc-wrap {
            max-width: 1700px;
            margin: 0 auto;
            padding: 0 20px 60px;
        }


        /* =========================================================
           PAGE HEADER
           ========================================================= */

        .oabc-header {
            background: #154a75;
            color: #ffffff;
            border-bottom: 4px solid #a9c9e3;
            padding: 16px 18px;
            margin: 0 -20px 18px;
        }

        .oabc-header h1 {
            margin: 0;
            font-size: 22px;
            font-weight: 700;
            color: #ffffff;
        }

        .oabc-header h2 {
            margin: 0;
            font-size: 19px;
            font-weight: 700;
            color: #ffffff;
        }

        .oabc-header p {
            margin: 4px 0 0;
            font-size: 12px;
            color: #cfe1f2;
        }


        /* =========================================================
           MONTH / YEAR TOOLBAR
           ========================================================= */

        .oabc-toolbar {
            background: #ffffff;
            border: 1px solid #d5e3ef;
            border-radius: 3px;
            padding: 14px 18px;
            margin-bottom: 18px;
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px;
        }

        .oabc-toolbar label {
            font-weight: 700;
            color: #154a75;
        }

        .oabc-toolbar select {
            padding: 7px 10px;
            border: 1px solid #a9c0d6;
            border-radius: 3px;
            background: #ffffff;
            color: #1c2e3f;
            margin-right: 14px;
            font-size: 13px;
        }

        .oabc-toolbar .btn {
            padding: 8px 24px;
            background: #154a75;
            color: #ffffff;
            border: 1px solid #103a5c;
            border-radius: 3px;
            font-weight: 700;
            font-size: 13px;
            cursor: pointer;
        }

        .oabc-toolbar .btn:hover {
            background: #103a5c;
        }


        /* =========================================================
           MESSAGES
           ========================================================= */

        .oabc-alert {
            padding: 11px 16px;
            border-radius: 3px;
            margin-bottom: 16px;
            font-weight: 600;
            border: 1px solid;
        }

        .oabc-alert.error {
            background: #fbeaea;
            color: #9c2b2b;
            border-color: #e3b3b3;
        }

        .oabc-alert.success {
            background: #e9f5ea;
            color: #256b30;
            border-color: #b9dcc0;
        }

        .oabc-alert.info {
            background: #eaf2fb;
            color: #154a75;
            border-color: #a9c9e3;
        }


        /* =========================================================
           FLOW
           ========================================================= */

        .flow {
            margin-bottom: 16px;
        }

        .flow .step {
            display: inline-block;
            padding: 5px 13px;
            border-radius: 20px;
            background: #ffffff;
            color: #5c7690;
            font-size: 12px;
            margin-right: 4px;
            font-weight: 600;
            border: 1px solid #cfe1f2;
        }

        .flow .step b {
            margin-right: 6px;
        }

        .flow .step.active {
            background: #154a75;
            color: #ffffff;
            border-color: #154a75;
        }

        .flow .step.done {
            background: #dcecf6;
            color: #154a75;
            border-color: #a9c9e3;
        }

        .flow .arrow {
            color: #9db4c9;
            margin: 0 4px;
        }


        /* =========================================================
           SUMMARY BOXES  +  FREEZE BUTTON (far right)
           ========================================================= */

        .stat-strip {
            display: flex;
            align-items: flex-start;
            gap: 12px;
            margin-bottom: 18px;
            width: 100%;
            flex-wrap: nowrap;
        }

        .stat-box {
            background: #ffffff;
            border: 1px solid #b9d3e8;
            border-radius: 3px;
            padding: 11px 18px;
            min-width: 130px;
            flex: 0 0 auto;
        }

        .stat-box .num {
            font-size: 20px;
            font-weight: 700;
            display: block;
            color: #154a75;
        }

        .stat-box .lbl {
            font-size: 11.5px;
            color: #5c7690;
        }

        /* Wrapper that pushes the Freeze button to the far right of the strip */
        .freeze-wrap {
            margin-left: auto;        /* takes all free space on the left */
            flex: 0 0 auto;
            align-self: flex-start;   /* top aligned with the stat boxes; use "center" to centre it */
        }


        /* =========================================================
           ACTION BAR
           ========================================================= */

        .action-bar {
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 12px;
            background: #ffffff;
            border: 1px solid #d5e3ef;
            border-radius: 3px;
            padding: 12px 18px;
            margin-bottom: 18px;
        }

        .action-hint {
            font-size: 12px;
            color: #5c7690;
            flex: 1 1 380px;
        }

        .action-hint b {
            color: #154a75;
        }

        .action-btns {
            display: flex;
            gap: 10px;
            flex-wrap: wrap;
            margin-left: auto;
        }

        .btn-action,
        .modal-btns .btn {
            padding: 9px 20px;
            border-radius: 3px;
            border: 1px solid;
            font-weight: 700;
            font-size: 13px;
            cursor: pointer;
            color: #ffffff;
        }

        .btn-save-access {
            background: #154a75;
            border-color: #103a5c;
        }

        .btn-save-access:hover {
            background: #103a5c;
        }

        .btn-freeze {
            background: #c62828 !important;
            border: 1px solid #a01f1f !important;
            color: #ffffff !important;
        }

        .btn-freeze:hover {
            background: #a01f1f !important;
        }


        /* =========================================================
           FREEZE POPUP
           ========================================================= */

        .modal-overlay {
            position: fixed;
            top: 0;
            left: 0;
            right: 0;
            bottom: 0;
            background: rgba(15, 30, 46, 0.55);
            display: flex;
            align-items: center;
            justify-content: center;
            z-index: 1000;
            padding: 20px;
        }

        /* red top border REMOVED */
        .modal-box {
            background: #ffffff;
            border-radius: 10px;
            width: 100%;
            max-width: 470px;
            padding: 28px 30px 24px;
            text-align: center;
            box-shadow: 0 12px 40px rgba(0, 0, 0, 0.35);
            border: none;
        }

        .modal-icon {
            width: 52px;
            height: 52px;
            border-radius: 50%;
            margin: 0 auto 12px;
            background: #fdeaea;
            color: #c62828;
            font-size: 30px;
            font-weight: 700;
            line-height: 52px;
        }

        .modal-title {
            font-size: 19px;
            font-weight: 700;
            color: #1c2e3f;
            margin-bottom: 10px;
        }

        .modal-msg {
            color: #4a5b6b;
            font-size: 13.5px;
            margin-bottom: 8px;
        }

        .modal-msg b {
            color: #a01f1f;
        }

        .modal-warn {
            color: #a01f1f;
            font-weight: 700;
            margin-bottom: 20px;
            font-size: 13px;
        }

        .modal-btns {
            display: flex;
            justify-content: center;
            gap: 12px;
        }

        .modal-btns .btn {
            min-width: 150px;
        }

        /* Confirm button: RED (strong selectors to beat older global styles) */
        .modal-btns input.btn-confirm,
        .modal-btns .btn.btn-confirm,
        input.btn-confirm {
            background: #c62828 !important;
            background-image: none !important;
            border: 1px solid #a01f1f !important;
            color: #ffffff !important;
            border-radius: 3px !important;
            padding: 9px 20px !important;
            font-weight: 700 !important;
            font-size: 13px !important;
            cursor: pointer;
            box-shadow: none !important;
        }

        .modal-btns input.btn-confirm:hover,
        .modal-btns .btn.btn-confirm:hover,
        input.btn-confirm:hover {
            background: #a01f1f !important;
            background-image: none !important;
        }

        /* Cancel button: light grey */
        .modal-btns input.btn-cancel,
        .modal-btns .btn.btn-cancel,
        input.btn-cancel {
            background: #e8edf2 !important;
            background-image: none !important;
            border: 1px solid #b8c4cf !important;
            color: #2c3e50 !important;
            border-radius: 3px !important;
            padding: 9px 20px !important;
            font-weight: 700 !important;
            font-size: 13px !important;
            cursor: pointer;
            box-shadow: none !important;
        }

        .modal-btns input.btn-cancel:hover,
        .modal-btns .btn.btn-cancel:hover,
        input.btn-cancel:hover {
            background: #d8e0e8 !important;
            background-image: none !important;
        }


        /* =========================================================
           REGIONAL CENTER CARDS
           BLUE COLOR
           ========================================================= */

        .rc-card {
            background: #eef6ff;
            border: 1px solid #9fc5e8;
            border-left: 5px solid #2878b5;
            border-radius: 5px;
            margin-bottom: 12px;
            overflow: hidden;
        }

        .rc-card.nodata {
            background: #f4f6f8;
        }

        .rc-card.nodata .lnk {
            color: #8a97a3;
        }

        .rc-card.open {
            border-left-color: #155a8a;
        }

        .rc-head {
            padding: 13px 16px;
            display: flex;
            align-items: center;
            gap: 12px;
            flex-wrap: wrap;
            background: #dceeff;
        }

        .rc-head .lnk {
            font-weight: 700;
            font-size: 14px;
            text-decoration: none;
            color: #155a8a;
            flex: 1 1 260px;
        }

        .rc-head .lnk:hover {
            text-decoration: underline;
        }

        .rc-head .lnk::before {
            content: "\25B8";
            margin-right: 8px;
            color: #2878b5;
        }

        .rc-card.open .rc-head .lnk::before {
            content: "\25BE";
            color: #155a8a;
        }

        .rc-right {
            display: flex;
            align-items: center;
            gap: 16px;
            margin-left: auto;
            flex-wrap: wrap;
        }

        .rc-right span.meta {
            font-size: 12.5px;
            color: #356784;
            white-space: nowrap;
        }

        .rc-body {
            padding: 4px 16px 16px 16px;
            border-top: 1px solid #b9d7ef;
            background: #f4f9fe;
        }

        .tag {
            font-style: normal;
            font-size: 11px;
            background: #eef2f5;
            color: #5c7690;
            border: 1px solid #d3dde5;
            border-radius: 3px;
            padding: 1px 7px;
            margin-left: 6px;
            font-weight: 600;
        }

        .rc-card.nodata .tag,
        .center-card.disabled .tag {
            background: #ececec;
            color: #8a8f98;
        }


        /* =========================================================
           RC ACCESS BOX
           ========================================================= */

        .access-box {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            background: #eef5fb;
            border: 1px solid #b9d3e8;
            border-radius: 3px;
            padding: 4px 12px;
            cursor: help;
        }

        .access-box .access-lbl {
            font-size: 11.5px;
            font-weight: 700;
            color: #5c7690;
            margin-right: 2px;
        }

        .access-box .chk-label {
            margin-right: 4px;
        }


        /* =========================================================
           CITY / EXAM CENTER CARDS
           YELLOW / GOLD COLOR
           ========================================================= */

        .center-card {
            background: #fff8e8;
            border: 1px solid #e3c98a;
            border-left: 5px solid #c88a00;
            border-radius: 5px;
            margin: 10px 0;
        }

        .center-card.disabled {
            background: #f4f6f8;
        }

        .center-card.disabled .lnk {
            color: #8a97a3;
        }

        .center-card.open {
            border-left-color: #a86f00;
        }

        .center-head {
            padding: 10px 14px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 6px;
            background: #fff1c9;
        }

        .center-head .lnk {
            text-decoration: none;
            color: #8a5b00;
            font-weight: 700;
        }

        .center-head .lnk:hover {
            text-decoration: underline;
        }

        .center-head .lnk::before {
            content: "\25B8";
            margin-right: 7px;
            color: #c88a00;
        }

        .center-card.open .center-head .lnk::before {
            content: "\25BE";
            color: #a86f00;
        }

        .center-head span.meta {
            font-size: 12.5px;
            color: #80652f;
        }

        .center-body {
            padding: 0 14px 14px 14px;
            border-top: 1px solid #ead9ad;
            background: #fffaf0;
        }


        /* =========================================================
           VENUE TABLE
           ========================================================= */

        /* The table sits inside a scroll box: if the screen is narrow the
           table scrolls sideways INSIDE the card instead of spilling out. */
        .tbl-scroll {
            width: 100%;
            overflow-x: auto;
            margin-top: 10px;
            border: 1px solid #cfe1f2;
            border-radius: 4px;
            background: #ffffff;
            -webkit-overflow-scrolling: touch;
        }

        table.venue-table {
            width: 100%;
            min-width: 1250px;          /* keeps every column readable */
            font-size: 12px;
            border-collapse: collapse;
            table-layout: auto;
            margin: 0;
        }

        table.venue-table.consent-table {
            min-width: 1100px;
        }

        table.venue-table th {
            text-align: left;
            font-size: 12px;
            font-weight: 700;
            color: #154a75;
            background: #eaf2fa;
            border: 1px solid #cfe1f2;
            padding: 8px 6px;
            white-space: nowrap;        /* headers never break in the middle */
            vertical-align: middle;
        }

        table.venue-table td {
            padding: 7px 6px;
            border: 1px solid #e3ecf3;
            vertical-align: middle;
            color: #1c2e3f;
            line-height: 1.35;
            overflow-wrap: normal;
            word-break: normal;         /* no more letter-by-letter breaking */
        }

        /* zebra rows */
        table.venue-table tr:nth-child(even) td {
            background: #fffdf6;
        }

        table.venue-table tr:hover td {
            background: #f0f6fb;
        }

        table.venue-table tr.inactive-row td {
            color: #9c2b2b;
            background: #fbeaea;
        }

        /* ---- column widths (by meaning, not by position) ---- */
        table.venue-table .c-num      { width: 36px;  text-align: center; white-space: nowrap; }
        table.venue-table .c-pri      { width: 60px;  text-align: center; white-space: nowrap; }
        table.venue-table .c-venue_id { width: 60px;  white-space: nowrap; }
        table.venue-table .c-es_name  { min-width: 70px; }
        table.venue-table .c-es_phone { min-width: 95px; white-space: nowrap; }
        table.venue-table .c-es_mail  { min-width: 150px; max-width: 190px; overflow-wrap: anywhere; word-break: break-word; }
        table.venue-table .c-venue_name { min-width: 90px; }
        table.venue-table .c-district_name { min-width: 80px; }
        table.venue-table .c-tent_capacity,
        table.venue-table .c-final_capacity { width: 70px; text-align: center; white-space: nowrap; }
        table.venue-table .c-address  { min-width: 100px; max-width: 200px; }
        table.venue-table td.level-cell { min-width: 140px; width: 140px; }
        table.venue-table .c-fin      { width: 100px; white-space: nowrap; }
        table.venue-table .cx-cell    { min-width: 110px; }

        /* Levels: 3 + 2 tidy grid instead of ragged wrapping */
        td.level-cell .lvl-grid {
            display: grid;
            grid-template-columns: repeat(3, auto);
            gap: 5px 8px;
            justify-content: start;
        }

        td.level-cell .lvl-grid .chk-label {
            margin: 0;
            white-space: nowrap;
        }

        .chk-label {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            margin-right: 8px;
            font-size: 12.5px;
            font-weight: 600;
            color: #154a75;
            cursor: pointer;
        }

        .chk-label input[type="checkbox"] {
            margin: 0;
            cursor: pointer;
            accent-color: #154a75;
            width: 15px;
            height: 15px;
        }


        /* =========================================================
           VENUE PRIORITY (drag & drop / swap)
           ========================================================= */

        table.pri-table td.pri-cell {
            white-space: nowrap;
        }

        .drag-handle {
            cursor: grab;
            color: #5c7690;
            font-size: 15px;
            user-select: none;
            margin-right: 4px;
        }

        .drag-row {
            cursor: move;
        }

        .drag-row.dragging {
            opacity: 0.4;
        }

        .drag-row.drop-target td {
            box-shadow: inset 0 2px 0 #154a75;
        }

        /* venue you moved = RED ; venues that only shifted = AMBER ; untouched = normal */
        table.venue-table tr.pri-mover td {
            background: #fbd5d5 !important;
            color: #8a1c1c !important;
        }

        table.venue-table tr.pri-moved td {
            background: #fff0b3 !important;
        }

        /* "Set Priority" button in each city header */
        .pri-btn {
            display: inline-block;
            padding: 4px 12px;
            background: #154a75;
            color: #ffffff !important;
            border: 1px solid #103a5c;
            border-radius: 3px;
            font-weight: 700;
            font-size: 12px;
            text-decoration: none !important;
        }

        .pri-btn:hover {
            background: #103a5c;
        }

        .pri-btn-on {
            background: #c88a00;
            border-color: #a86f00;
        }

        .swap-box {
            margin-top: 12px;
            padding: 9px 12px;
            background: #eaf2fa;
            border: 1px solid #cfe1f2;
            border-radius: 3px;
        }

        .swap-box input[type="number"] {
            width: 70px;
            padding: 5px 6px;
            border: 1px solid #a9c0d6;
            border-radius: 3px;
        }

        .swap-box .swap-btn {
            padding: 6px 18px;
            background: #154a75;
            color: #ffffff;
            border: 1px solid #103a5c;
            border-radius: 3px;
            font-weight: 700;
            cursor: pointer;
        }

        .swap-box .swap-btn:hover {
            background: #103a5c;
        }

        .pri-legend {
            margin-left: 16px;
            font-size: 11.5px;
            color: #5c7690;
        }

        .pri-legend .lg {
            display: inline-block;
            width: 12px;
            height: 12px;
            border: 1px solid #b8c4cf;
            vertical-align: middle;
            margin-right: 3px;
        }

        .pri-legend .lg-mover {
            background: #fbd5d5;
            border-color: #c62828;
        }

        .pri-legend .lg-moved {
            background: #fff0b3;
            border-color: #c88a00;
        }


        /* =========================================================
           SAVE LEVEL BUTTON
           ========================================================= */

        .save-levels-wrap {
            text-align: right;
            margin-top: 12px;
        }

        .save-levels-btn {
            padding: 8px 20px;
            background: #256b30;
            color: #ffffff;
            border: 1px solid #1c5325;
            border-radius: 3px;
            font-weight: 700;
            cursor: pointer;
            font-size: 13px;
        }

        .save-levels-btn:hover {
            background: #1c5325;
        }


        /* =========================================================
           EMPTY MESSAGE
           ========================================================= */

        .empty-note {
            color: #8a97a3;
            font-style: italic;
            padding: 8px 0;
        }


        /* =========================================================
           RESPONSIVE
           ========================================================= */

        @media (max-width: 768px) {

            .oabc-wrap {
                padding: 0 12px 40px;
            }

            .oabc-header {
                margin: 0 -12px 15px;
            }

            .oabc-header h1 {
                font-size: 19px;
            }

            .oabc-header h2 {
                font-size: 17px;
            }

            .rc-head,
            .center-head {
                padding: 11px 12px;
            }

            .rc-right {
                width: 100%;
                margin-left: 0;
                gap: 8px;
            }

            .rc-right span.meta {
                white-space: normal;
            }

            .access-box {
                flex-wrap: wrap;
            }

            .stat-strip {
                gap: 8px;
                flex-wrap: wrap;   /* boxes wrap instead of overflowing on small screens */
            }

            .stat-box {
                min-width: calc(50% - 8px);
            }

            table.venue-table {
                min-width: 1300px;
            }
        }

        @media (max-width: 480px) {

            body {
                font-size: 12px;
            }

            .oabc-wrap {
                padding: 0 8px 30px;
            }

            .oabc-header {
                margin: 0 -8px 12px;
                padding: 13px 12px;
            }

            .oabc-header h1 {
                font-size: 16px;
            }

            .oabc-header h2 {
                font-size: 15px;
            }

            .oabc-header p {
                font-size: 11px;
            }

            .oabc-toolbar {
                padding: 10px 12px;
            }

            .oabc-toolbar select {
                width: 100%;
                margin-right: 0;
            }

            .oabc-toolbar .btn {
                width: 100%;
            }

            .stat-box {
                width: 100%;
                min-width: 100%;
            }

            /* Freeze button becomes full width on phones */
            .freeze-wrap {
                width: 100%;
                margin-left: 0;
            }

            .freeze-wrap .btn-freeze {
                width: 100%;
            }

            .action-bar {
                padding: 10px 12px;
            }

            .action-btns {
                width: 100%;
            }

            .action-btns button {
                width: 100%;
            }

            .rc-head .lnk,
            .center-head .lnk {
                flex: 1 1 100%;
                font-size: 13px;
            }

            .rc-right {
                width: 100%;
            }

            .center-head {
                align-items: flex-start;
            }

            .center-head span.meta {
                width: 100%;
            }

            .modal-box {
                padding: 22px 18px 20px;
            }

            .modal-btns {
                flex-direction: column;
            }

            .modal-btns .btn {
                width: 100%;
            }
        }

    </style>
</head>

<body>
    <form id="form1" runat="server">

        <div class="oabc-wrap">

            <!-- =====================================================
                 PAGE HEADER
                 ===================================================== -->
            <div class="oabc-header">
                <h1>OABC and CHMT'O' Finalized Venues and Level</h1>
            </div>
            <div class="oabc-header">
                <h2>Regional Center &raquo; City (Exam Center) &raquo; Venues</h2>
                <p>
                    Drill down from a Regional Center to its cities (exam centers),
                    then to the venues in each city.
                </p>
            </div>


            <!-- =====================================================
                 MESSAGE
                 ===================================================== -->

            <asp:Panel ID="pnlMsg" runat="server" Visible="false">
                <asp:Label ID="lblMsg" runat="server" />
            </asp:Panel>


            <!-- =====================================================
                 MONTH / YEAR TOOLBAR
                 ===================================================== -->

            <div class="oabc-toolbar">

                <label for="<%= ddlMonth.ClientID %>">
                    Month
                </label>

                <asp:DropDownList
                    ID="ddlMonth"
                    runat="server" />

                <label for="<%= ddlYear.ClientID %>">
                    Year
                </label>

                <asp:DropDownList
                    ID="ddlYear"
                    runat="server" />

                <asp:Button
                    ID="btnLoad"
                    runat="server"
                    Text="Load"
                    CssClass="btn"
                    OnClick="btnLoad_Click" />

            </div>


            <!-- =====================================================
                 RESULTS
                 ===================================================== -->

            <asp:Panel
                ID="pnlResults"
                runat="server"
                Visible="false">


                <!-- =================================================
                     STATISTICS  +  FREEZE BUTTON (far right)
                     ================================================= -->

                <div class="stat-strip">

                    <div class="stat-box">
                        <span class="num">
                            <asp:Literal
                                ID="lblPeriod"
                                runat="server" />
                        </span>
                        <span class="lbl">
                            Period
                        </span>
                    </div>

                    <div class="stat-box">
                        <span class="num">
                            <asp:Literal
                                ID="lblStatRC"
                                runat="server" />
                        </span>
                        <span class="lbl">
                            Regional Centers
                        </span>
                    </div>

                    <div class="stat-box">
                        <span class="num">
                            <asp:Literal
                                ID="lblStatCity"
                                runat="server" />
                        </span>
                        <span class="lbl">
                            Cities
                        </span>
                    </div>

                    <div class="stat-box">
                        <span class="num">
                            <asp:Literal
                                ID="lblStatVenue"
                                runat="server" />
                        </span>
                        <span class="lbl">
                            Venues
                        </span>
                    </div>

                    <!-- Wrapper pushes the red button to the far right -->
                    <div class="freeze-wrap">
                        <asp:Button
                            ID="btnFreeze"
                            runat="server"
                            Text="Freeze"
                            CssClass="btn-action btn-freeze"
                            OnClick="btnFreeze_Click" 
                             style="background:#c62828; color:#ffffff; border:1px solid #a01f1f;" />
                    </div>

                </div>


                <!-- =================================================
                     FROZEN BANNER
                     ================================================= -->

                <asp:Panel
                    ID="pnlFrozenBanner"
                    runat="server"
                    Visible="false"
                    CssClass="oabc-alert success">

                    <asp:Literal
                        ID="litFrozenInfo"
                        runat="server" />

                </asp:Panel>


                <!-- =================================================
                     ACTION BAR
                     ================================================= -->

                <asp:Panel
                    ID="pnlActions"
                    runat="server"
                    CssClass="action-bar">

                    <div class="action-hint">

                        <b>View</b> = the Regional Center can see its venue levels.
                        <b>Edit</b> = it can change them. Tick both for
                        <b>View and Edit</b>. Nothing ticked = the Regional Center
                        sees nothing.

                        Press <b>Save RC access</b> after ticking.

                    </div>

                    <div class="action-btns">

                        <button
                            type="submit"
                            name="saveAccessAll"
                            value="1"
                            class="btn-action btn-save-access">

                            Save RC access (View / Edit)

                        </button>

                    </div>

                </asp:Panel>


                <!-- =================================================
                     FREEZE POPUP
                     ================================================= -->

                <asp:Panel
                    ID="pnlFreezeConfirm"
                    runat="server"
                    Visible="false"
                    CssClass="modal-overlay">

                    <div class="modal-box">

                        <div class="modal-icon">
                            !
                        </div>

                        <div class="modal-title">
                            Freeze &amp; Finalize
                        </div>

                        <div class="modal-msg">

                            You are about to freeze
                            <b>
                                <asp:Literal
                                    ID="litFreezePeriod"
                                    runat="server" />
                            </b>.

                            After freezing, nobody can edit anything on this page,
                            and the Regional Centers can no longer edit either.

                        </div>

                        <div class="modal-warn">
                            This cannot be undone.
                        </div>

                        <div class="modal-btns">

                            <asp:Button
                                ID="btnCancelFreeze"
                                runat="server"
                                Text="Cancel"
                                CssClass="btn btn-cancel"
                                OnClick="btnCancelFreeze_Click"
                                style="background:#e8edf2 !important; background-image:none !important; color:#2c3e50 !important; border:1px solid #b8c4cf !important; border-radius:3px !important;" />

                            <asp:Button
                                ID="btnConfirmFreeze"
                                runat="server"
                                Text="Confirm all frozen"
                                CssClass="btn btn-confirm"
                                OnClick="btnConfirmFreeze_Click"
                                style="background:#c62828 !important; background-image:none !important; color:#ffffff !important; border:1px solid #a01f1f !important; border-radius:3px !important;" />

                        </div>

                    </div>

                </asp:Panel>


                <!-- =================================================
                     FLOW
                     ================================================= -->

                <asp:Literal
                    ID="litFlow"
                    runat="server" />


                <!-- =================================================
                     REGIONAL CENTER REPEATER
                     ================================================= -->

                <asp:Repeater
                    ID="rptRC"
                    runat="server"
                    OnItemCommand="rptRC_ItemCommand"
                    OnItemDataBound="rptRC_ItemDataBound">

                    <ItemTemplate>

                        <asp:Panel
                            ID="pnlRCCard"
                            runat="server"
                            CssClass="rc-card">

                            <!-- ================================
                                 RC HEADER
                                 ================================ -->

                            <div class="rc-head">

                                <asp:LinkButton
                                    ID="lnkRC"
                                    runat="server"
                                    CssClass="lnk"
                                    CommandName="ToggleRC"
                                    CommandArgument='<%# Eval("ID") %>'>

                                    <%# Container.ItemIndex + 1 %>.
                                    RC - <%# Eval("Name") %>
                                    (<%# Eval("Code") %>)

                                    <%# CenterTags(
                                        Eval("Enabled_Centers"),
                                        Eval("Total_Centers")
                                    ) %>

                                </asp:LinkButton>


                                <!-- ============================
                                     RC RIGHT SIDE
                                     ============================ -->

                                <div class="rc-right">

                                    <span class="meta">

                                        <%# Eval("Total_Centers") %>
                                        cities

                                        &middot;

                                        <%# Eval("Total_Venues") %>
                                        venues

                                    </span>

                                    <%#
                                        AccessBox(
                                            Eval("ID"),
                                            Eval("Can_View"),
                                            Eval("Can_Edit"),
                                            Eval("Updated_By"),
                                            Eval("Updated_By_Name"),
                                            Eval("Updated_On")
                                        )
                                    %>

                                </div>

                            </div>


                            <!-- ================================
                                 RC BODY / CITIES
                                 ================================ -->

                            <asp:Panel
                                ID="pnlCenterBody"
                                runat="server"
                                CssClass="rc-body"
                                Visible="false">

                                <div style="margin:0 0 10px;">
                                    <asp:LinkButton
                                        ID="btnRcReport"
                                        runat="server"
                                        CssClass="pri-btn"
                                        CommandName="RcReport"
                                        CommandArgument='<%# Eval("ID") %>'
                                        CausesValidation="false"
                                        Text="Capacity Report (all cities)" />
                                </div>

                                <asp:Literal
                                    ID="litRcReport"
                                    runat="server" />

                                <asp:Repeater
                                    ID="rptCenter"
                                    runat="server"
                                    OnItemCommand="rptCenter_ItemCommand"
                                    OnItemDataBound="rptCenter_ItemDataBound">

                                    <ItemTemplate>

                                        <asp:Panel
                                            ID="pnlCenterCard"
                                            runat="server"
                                            CssClass="center-card">

                                            <!-- ============================
                                                 CITY HEADER
                                                 ============================ -->

                                            <div class="center-head">

                                                <asp:LinkButton
                                                    ID="lnkCenter"
                                                    runat="server"
                                                    CssClass="lnk"
                                                    CommandName="ToggleCenter"
                                                    CommandArgument='<%# Eval("ID") %>'>

                                                    <%# CurrentRcNo %>.<%#
                                                    Container.ItemIndex + 1 %>
                                                    City - <%# Eval("Name") %>
                                                    (<%# Eval("Code") %>)

                                                    <%# (bool)Eval("Is_Enabled")
                                                        ? ""
                                                        : "<em class=\"tag\">Disabled</em>"
                                                    %>

                                                </asp:LinkButton>


                                                <span class="meta">
                                                    <asp:LinkButton
    ID="btnReport"
    runat="server"
    CssClass="pri-btn"
    CommandName="Report"
    CommandArgument='<%# Eval("ID") %>'
    CausesValidation="false"
    Text="Report" />

&nbsp;&nbsp;

                                                    <asp:LinkButton
    ID="btnConsent"
    runat="server"
    CssClass="pri-btn"
    CommandName="ConsentForm"
    CommandArgument='<%# Eval("ID") %>'
    CausesValidation="false"
    Text="Consent Form" />

&nbsp;&nbsp;

                                                    <asp:LinkButton
                                                        ID="btnSetPri"
                                                        runat="server"
                                                        CssClass="pri-btn"
                                                        CommandName="SetPriority"
                                                        CommandArgument='<%# Eval("ID") %>'
                                                        CausesValidation="false"
                                                        Text="Set Priority" />

                                                    &nbsp;&nbsp;

                                                    <%# Eval("Total_Venues") %>
                                                    venues

                                                </span>

                                            </div>


                                            <!-- ============================
                                                 VENUE BODY
                                                 ============================ -->

                                            <asp:Panel
                                                ID="pnlVenueBody"
                                                runat="server"
                                                CssClass="center-body"
                                                Visible="false">

                                                <asp:Panel
                                                    ID="pnlNoVenue"
                                                    runat="server"
                                                    Visible="false"
                                                    CssClass="empty-note">

                                                    No venues recorded for this
                                                    city (exam center).

                                                </asp:Panel>


                                                <asp:Panel
                                                    ID="pnlVenueList"
                                                    runat="server">

                                                    <asp:Literal
                                                        ID="litVenueTable"
                                                        runat="server" />

                                                </asp:Panel>

                                            </asp:Panel>

                                        </asp:Panel>

                                    </ItemTemplate>

                                </asp:Repeater>


                                <!-- ================================
                                     NO CITY
                                     ================================ -->

                                <asp:Panel
                                    ID="pnlNoCenter"
                                    runat="server"
                                    Visible="false"
                                    CssClass="empty-note">

                                    No cities (exam centers) found under this
                                    Regional Center for the selected exam.

                                </asp:Panel>

                            </asp:Panel>

                        </asp:Panel>

                    </ItemTemplate>

                </asp:Repeater>

            </asp:Panel>

        </div>

        <!-- =========================================================
             VENUE PRIORITY: drag & drop + swap (browser side).
             The database is written by "Save levels, priority & finalize".
             ========================================================= -->
        <script type="text/javascript">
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

    </form>
</body>
</html>
