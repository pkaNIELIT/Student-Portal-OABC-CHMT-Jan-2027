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
           MONTH / YEAR TOOLBAR (read only: comes from HQ setting)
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
            background: #eef2f6;
            color: #1c2e3f;
            margin-right: 14px;
            font-size: 13px;
        }

        .oabc-toolbar .hq-note {
            font-size: 11.5px;
            color: #5c7690;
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
            flex-wrap: wrap;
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

        .freeze-wrap {
            margin-left: auto;
            flex: 0 0 auto;
            align-self: flex-start;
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
            z-index: 3000;
            padding: 20px;
            overflow-y: auto;
        }

        .modal-box {
            background: #ffffff;
            border-radius: 10px;
            width: 100%;
            max-width: 470px;
            padding: 28px 30px 24px;
            text-align: center;
            box-shadow: 0 12px 40px rgba(0, 0, 0, 0.35);
            border: none;
            margin: auto;
            max-height: calc(100vh - 40px);
            overflow-y: auto;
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
           CITY / EXAM CENTER CARDS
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
            min-width: 1500px;
            font-size: 12px;
            border-collapse: collapse;
            table-layout: auto;
            margin: 0;
        }

        table.venue-table th {
            text-align: left;
            font-size: 12px;
            font-weight: 700;
            color: #154a75;
            background: #eaf2fa;
            border: 1px solid #cfe1f2;
            padding: 8px 6px;
            white-space: nowrap;
            vertical-align: middle;
        }

        table.venue-table td {
            padding: 7px 6px;
            border: 1px solid #e3ecf3;
            vertical-align: middle;
            color: #1c2e3f;
            line-height: 1.35;
            overflow-wrap: normal;
            word-break: normal;
        }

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
        table.venue-table .c-fin      { width: 100px; white-space: nowrap; }
        table.venue-table .cx-cell    { min-width: 110px; }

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

        table.venue-table tr.pri-mover td {
            background: #fbd5d5 !important;
            color: #8a1c1c !important;
        }

        table.venue-table tr.pri-moved td {
            background: #fff0b3 !important;
        }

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

        .pri-btn.rc-freeze-btn {
            background: #c62828;
            border-color: #a01f1f;
        }

        .pri-btn.rc-freeze-btn:hover {
            background: #a01f1f;
        }

        .pri-btn.rc-unfreeze-btn {
            background: #2e7d32;
            border-color: #1e6a24;
        }

        .pri-btn.rc-unfreeze-btn:hover {
            background: #1e6a24;
        }

        /* ===== City Change Request (students an RC transferred to HQ) ===== */
        .pri-btn.cc-btn {
            background: #546e7a;
            border-color: #3d525b;
        }

        .pri-btn.cc-btn:hover {
            background: #3d525b;
        }

        .pri-btn.cc-btn.cc-has {
            background: #ef6c00;
            border-color: #bf5600;
        }

        .pri-btn.cc-btn.cc-has:hover {
            background: #bf5600;
        }

        .pri-btn.cc-btn .cc-n {
            font-weight: 700;
            margin-left: 3px;
        }

        .cc-panel {
            background: #fff;
            color: #222;
            max-width: 1350px;
            margin: 20px auto;
            padding: 16px 18px;
            border-radius: 6px;
            font-family: Arial, Helvetica, sans-serif;
            font-size: 13px;
            font-weight: normal;
            box-shadow: 0 4px 18px rgba(0,0,0,.35);
        }

        .cc-top {
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 2px solid #2c5d86;
            padding-bottom: 8px;
            margin-bottom: 10px;
            font-size: 15px;
        }

        .cc-top input[type=button] {
            padding: 5px 16px;
            cursor: pointer;
            margin-left: 6px;
        }

        .cc-tool {
            position: sticky;
            top: 0;
            background: #fff;
            padding: 6px 0;
            border-bottom: 1px solid #ddd;
            z-index: 3;
            display: flex;
            gap: 14px;
            align-items: center;
            flex-wrap: wrap;
        }

        .cc-wrap {
            max-height: 58vh;
            overflow: auto;
            border: 1px solid #c3d0db;
            margin-top: 6px;
        }

        .cc-tbl {
            border-collapse: collapse;
            width: 100%;
        }

        .cc-tbl th {
            position: sticky;
            top: 0;
            background: #e6eef5;
            border: 1px solid #c3d0db;
            padding: 5px 8px;
            text-align: left;
            z-index: 2;
        }

        .cc-tbl td {
            border: 1px solid #c3d0db;
            padding: 4px 8px;
            vertical-align: middle;
        }

        .cc-tbl tr:nth-child(even) {
            background: #fafcfe;
        }

        .cc-tbl tr.hqdone {
            background: #e8f5e9;
        }

        .cc-bar {
            margin: 8px 0;
            padding: 8px 10px;
            border: 1px solid #e0c36a;
            background: #fff8e1;
            display: flex;
            gap: 10px;
            align-items: center;
            flex-wrap: wrap;
        }

        /* ---- City Change Request: city drop down with venues and seats left ---- */
        .ccd-btn { min-width: 220px; max-width: 280px; text-align: left; padding: 5px 8px; border: 1px solid #8fa3b8; border-radius: 3px; background: #fff; color: #17324d; font-size: 12px; cursor: pointer; white-space: normal; }
        .ccd-btn:hover { border-color: #1f5fa8; background: #f2f7fd; }
        .ccd-btn[disabled] { background: #eef3ee; color: #1b5e20; cursor: default; border-color: #c9d6c9; }
        #hqDdPanel { display: none; position: fixed; z-index: 100000; width: 470px; max-width: calc(100vw - 20px); background: #fff; border: 1px solid #1f5fa8; border-radius: 5px; box-shadow: 0 8px 24px rgba(0,0,0,.35); font-size: 12px; color: #222; }
        #hqDdPanel .ccd-top { padding: 8px; border-bottom: 1px solid #d5dfeb; background: #f2f7fd; border-radius: 5px 5px 0 0; }
        #hqDdPanel .ccd-top input { width: 100%; box-sizing: border-box; padding: 5px; font-size: 12px; }
        #hqDdPanel .ccd-help { margin-top: 5px; color: #555; line-height: 1.35; }
        #hqDdBody { overflow-y: auto; max-height: 360px; }
        .ccd-gh { position: sticky; top: 0; padding: 5px 8px; background: #e3edf8; font-weight: bold; color: #17324d; border-bottom: 1px solid #c9d6e6; cursor: default; }
        .ccd-gh.tog { cursor: pointer; }
        .ccd-it { padding: 6px 8px; border-bottom: 1px solid #edf1f6; cursor: pointer; }
        .ccd-it:hover { background: #fff8dc; }
        .ccd-city { display: flex; justify-content: space-between; gap: 8px; align-items: baseline; }
        .ccd-city b { font-size: 13px; }
        .ccd-ok { color: #1b5e20; font-weight: bold; }
        .ccd-bad { color: #b71c1c; font-weight: bold; }
        .ccd-low { color: #b71c1c; font-weight: bold; }
        .ccd-v { margin: 3px 0 0 10px; padding-left: 7px; border-left: 3px solid #c9d6e6; line-height: 1.5; }
        .ccd-v.vbad { border-left-color: #d9534f; background: #fff3f2; }
        .ccd-v .vn { color: #17324d; font-weight: 600; }
        .ccd-msg { padding: 14px 10px; color: #444; }
        .shbtn {
            padding: 3px 12px;
            border: 1px solid #555;
            border-radius: 3px;
            color: #fff;
            font-weight: bold;
            cursor: pointer;
            font-size: 12px;
        }

        .shmove {
            background: #2e7d32;
            border-color: #1b5e20;
        }

        .shrev {
            background: #c62828;
            border-color: #8e1b1b;
        }

        .shbtn[disabled] {
            opacity: .45;
            cursor: default;
        }

        .rc-frozen-tag {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 10px;
            background: #fde7e7;
            color: #a01f1f;
            border: 1px solid #efb1b1;
            font-size: 11.5px;
            font-weight: 700;
            cursor: help;
            white-space: nowrap;
        }

        .rc-sel {
            font-size: 12px;
            color: #356784;
            white-space: nowrap;
            cursor: pointer;
        }

        .rc-freeze-bar .chk-label {
            font-size: 13px;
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

            .stat-strip {
                gap: 8px;
                flex-wrap: wrap;
            }

            .stat-box {
                min-width: calc(50% - 8px);
            }

            table.venue-table {
                min-width: 1550px;
            }
        }

        @media (max-width: 480px) {

            body {
                font-size: 12px;
            }

            .oabc-wrap {
                padding: 0 8px 30px;
            }

            .oabc-toolbar {
                padding: 10px 12px;
            }

            .oabc-toolbar select {
                width: 100%;
                margin-right: 0;
            }

            .stat-box {
                width: 100%;
                min-width: 100%;
            }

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


        /* =========================================================
           LOADER
           ========================================================= */

        #pageLoader {
            display: none;
            position: fixed;
            top: 0; left: 0; right: 0; bottom: 0;
            z-index: 4000;
            background: rgba(15, 30, 46, 0.45);
            align-items: center;
            justify-content: center;
            flex-direction: column;
            color: #ffffff;
            text-align: center;
        }

        #pageLoader.show { display: flex; }

        #pageLoader .ld-spin {
            width: 48px;
            height: 48px;
            border: 5px solid rgba(255, 255, 255, 0.35);
            border-top-color: #ffffff;
            border-radius: 50%;
            animation: ldSpin 0.8s linear infinite;
        }

        #pageLoader .ld-msg {
            margin-top: 14px;
            padding: 0 20px;
            font-size: 14px;
            font-weight: 700;
        }

        @keyframes ldSpin { to { transform: rotate(360deg); } }


        /* =========================================================
           HEADER BANNER
           ========================================================= */

        .oabc-hero {
            position: relative;
            overflow: hidden;
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 14px 24px;
            margin: 0 0 20px;
            padding: 22px 28px 22px 32px;
            border-radius: 12px;
            color: #ffffff;
            background:
                radial-gradient(circle at 92% 18%, rgba(255, 255, 255, 0.16) 0, rgba(255, 255, 255, 0) 38%),
                linear-gradient(115deg, #0b3556 0%, #145a86 55%, #1f7fa8 100%);
            box-shadow: 0 8px 22px rgba(11, 53, 86, 0.22);
        }

        .oabc-hero::before {
            content: "";
            position: absolute;
            left: 0; top: 0; bottom: 0;
            width: 7px;
            background: linear-gradient(180deg, #ffb347, #f08a00);
        }

        .oabc-hero .hero-text { flex: 1 1 420px; min-width: 0; }

        .oabc-hero .hero-eyebrow {
            display: inline-block;
            margin-bottom: 6px;
            padding: 2px 10px;
            border-radius: 10px;
            background: rgba(255, 255, 255, 0.14);
            color: #ffd9a0 !important;
            font-size: 10.5px;
            font-weight: 700;
            letter-spacing: 1.2px;
            text-transform: uppercase;
        }

        .oabc-hero h1 {
            margin: 0;
            font-size: 25px;
            line-height: 1.25;
            font-weight: 800;
            letter-spacing: 0.2px;
            color: #ffffff !important;
        }

        .oabc-hero p {
            margin: 6px 0 0;
            font-size: 12.5px;
            color: #d3e6f4 !important;
        }

        .oabc-hero .hero-path {
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 6px;
            font-size: 12px;
            font-weight: 700;
        }

        .oabc-hero .hero-path span.chip {
            padding: 6px 14px;
            border-radius: 18px;
            background: rgba(255, 255, 255, 0.13);
            border: 1px solid rgba(255, 255, 255, 0.28);
            color: #ffffff;
            white-space: nowrap;
        }

        .oabc-hero .hero-path span.sep { color: #ffb347; font-size: 15px; }

        .oabc-toolbar,
        .action-bar {
            border: 1px solid #dbe7f1;
            border-radius: 10px;
            box-shadow: 0 2px 8px rgba(20, 60, 100, 0.06);
        }

        .oabc-toolbar { border-left: 4px solid #f08a00; }

        .stat-box {
            border: 1px solid #dbe7f1;
            border-top: 3px solid #1f7fa8;
            border-radius: 10px;
            box-shadow: 0 2px 8px rgba(20, 60, 100, 0.06);
        }

        .stat-box .num { color: #0b3556; }

        .rc-card, .center-card { border-radius: 10px; }

        @media (max-width: 768px) {
            .oabc-hero { padding: 18px 18px 18px 24px; }
            .oabc-hero h1 { font-size: 20px; }
            .oabc-hero .hero-path { display: none; }
        }


        /* =========================================================
           HQ REPORTS (Candidate Demand / Venue Capacity)
           ========================================================= */

        .rpt-bar { display: flex; align-items: center; flex-wrap: wrap; gap: 12px; background: #ffffff; border: 1px solid #dbe7f1; border-left: 4px solid #1f7fa8; border-radius: 10px; padding: 12px 18px; margin-bottom: 18px; box-shadow: 0 2px 8px rgba(20, 60, 100, 0.06); }
        .rpt-bar .rpt-hint { flex: 1 1 320px; font-size: 12px; color: #5c7690; }
        .rpt-bar .rpt-hint b { color: #154a75; }
        .rpt-btn { padding: 10px 18px; border-radius: 4px; border: 1px solid #0d47a1; background: #1565c0; color: #ffffff; font-weight: 700; font-size: 13px; cursor: pointer; }
        .rpt-btn:hover { background: #0d47a1; }
        .rpt-btn.alt { background: #2e7d32; border-color: #1e6a24; }
        .rpt-btn.alt:hover { background: #1e6a24; }

        .rpt-overlay { position: fixed; top: 0; left: 0; right: 0; bottom: 0; z-index: 3500; background: #e9eff5; overflow: auto; }
        .rpt-tools { position: sticky; top: 0; z-index: 2; display: flex; justify-content: space-between; align-items: center; gap: 10px; padding: 10px 24px; background: #0b3556; color: #ffffff; }
        .rpt-tools b { font-size: 14px; }
        .rpt-tools input { padding: 7px 18px; border-radius: 3px; border: 1px solid #b8c4cf; background: #ffffff; color: #1c2e3f; font-weight: 700; cursor: pointer; margin-left: 8px; }
        .rpt-paper { background: #ffffff; max-width: 1250px; margin: 18px auto 40px; padding: 28px 32px; box-shadow: 0 4px 18px rgba(0, 0, 0, 0.2); color: #1c2e3f; font-family: Verdana, 'Segoe UI', Arial, sans-serif; font-size: 12px; }

        .rp-head { border-bottom: 3px solid #145a86; padding-bottom: 10px; margin-bottom: 14px; }
        .rp-org { font-size: 11px; letter-spacing: 1px; text-transform: uppercase; color: #5c7690; font-weight: 700; }
        .rp-head h1 { margin: 4px 0 2px; font-size: 22px; color: #0b3556; }
        .rp-sub { font-size: 12px; color: #4a5b6b; }
        .rp-meta { margin-top: 8px; font-size: 11.5px; color: #4a5b6b; }
        .rp-meta span { margin-right: 22px; }
        .rp-how { background: #f3f8fc; border: 1px solid #cfe1f2; border-left: 4px solid #1f7fa8; border-radius: 4px; padding: 10px 16px; margin: 12px 0 16px; font-size: 12px; line-height: 1.5; }
        .rp-how ol { margin: 6px 0 0 18px; padding: 0; }
        .rp-how li { margin-bottom: 4px; }
        .rp-h2 { font-size: 15px; color: #0b3556; margin: 18px 0 8px; }
        .rp-warn { background: #fff4e0; border: 1px solid #e3c98a; color: #7a5200; padding: 6px 12px; margin-bottom: 8px; border-radius: 3px; }
        .rp-empty { padding: 30px; text-align: center; color: #5c7690; }

        .rp-cards { display: flex; flex-wrap: wrap; gap: 10px; margin: 6px 0 12px; }
        .rp-card { flex: 1 1 150px; border: 1px solid #cfe1f2; border-top: 4px solid #1f7fa8; border-radius: 6px; padding: 8px 12px; background: #f9fcff; }
        .rp-card-ok { border-top-color: #2e7d32; background: #f2faf3; }
        .rp-card-bad { border-top-color: #c62828; background: #fdf4f4; }
        .rp-cn { display: block; font-size: 22px; font-weight: 700; color: #0b3556; }
        .rp-card-bad .rp-cn { color: #b71c1c; }
        .rp-card-ok .rp-cn { color: #256b30; }
        .rp-cl { font-size: 11px; color: #5c7690; }

        table.rp-t { width: 100%; border-collapse: collapse; margin: 4px 0 8px; font-size: 11.5px; }
        table.rp-t th { background: #e6eef5; color: #154a75; border: 1px solid #b9cadb; padding: 6px 7px; text-align: left; vertical-align: middle; }
        table.rp-t td { border: 1px solid #cdd9e4; padding: 5px 7px; vertical-align: top; }
        table.rp-t td.rp-n { text-align: center; white-space: nowrap; }
        table.rp-t td.rp-lv { font-weight: 700; white-space: nowrap; }
        table.rp-t tr.rp-tot td { background: #f1f5f9; font-weight: 700; }
        .rp-b { font-weight: 700; }
        .rp-bad { color: #b71c1c; font-weight: 700; }
        .rp-ok { color: #256b30; font-weight: 700; }
        .rp-mute { color: #8a97a3; }
        .rp-badtxt { color: #b71c1c; font-weight: 700; }
        .rp-pad { padding: 6px 2px; }
        .rp-note2 { font-size: 11px; color: #4a5b6b; margin: 3px 0 2px; }

        table.rp-mod { border-collapse: collapse; margin: 0; }
        table.rp-mod th { background: #f3f6f9; border: 1px solid #c3d0db; padding: 3px 8px; font-size: 11px; text-align: center; color: #34495e; }
        table.rp-mod td { border: 1px solid #c3d0db; padding: 3px 8px; text-align: center; font-weight: 700; }
        table.rp-mod .rp-hi { background: #fff0b3; }

        .rp-rc { margin-top: 22px; page-break-before: always; }
        .rp-rch { background: #0b3556; color: #ffffff; padding: 8px 14px; font-size: 14px; font-weight: 700; border-radius: 4px 4px 0 0; display: flex; justify-content: space-between; flex-wrap: wrap; gap: 6px; }
        .rp-rch span { font-size: 11.5px; font-weight: 400; color: #ffd9a0; }
        .rp-city { border: 1px solid #cfe1f2; border-top: none; padding: 8px 12px 10px; page-break-inside: avoid; }
        .rp-cityh { font-size: 13px; color: #8a5b00; background: #fff8e8; border: 1px solid #ead9ad; padding: 5px 10px; margin: 2px 0 6px; }
        .rp-cityr { float: right; font-size: 11.5px; color: #5c7690; }
        .rp-sub2 { font-weight: 700; color: #154a75; margin: 6px 0 2px; font-size: 11.5px; }
        .rp-action { background: #fff4f4; border: 1px solid #efb1b1; color: #7a1f1f; padding: 6px 10px; margin: 2px 0 6px; font-size: 11.5px; }
        .rp-chip { display: inline-block; padding: 1px 8px; border-radius: 10px; font-size: 10.5px; font-weight: 700; border: 1px solid #b7cbe0; background: #eef3f8; color: #1f4d75; margin: 1px 2px; white-space: nowrap; }
        .rp-c-ok { background: #e6f4e8; color: #256b30; border-color: #b9dcc0; }
        .rp-c-bad { background: #fde7e7; color: #a01f1f; border-color: #efb1b1; }
        .rp-c-warn { background: #fff0cc; color: #7a5200; border-color: #e3c98a; }
        .rp-c-mute { background: #eceff2; color: #5c6b78; border-color: #cdd5dc; }
        .rp-foot { margin-top: 22px; padding-top: 8px; border-top: 1px solid #cdd9e4; font-size: 11px; color: #5c7690; text-align: center; }

        @media print {
            @page { size: A4 landscape; margin: 10mm; }
            html, body { background: #ffffff !important; }
            .oabc-wrap, #pageLoader, .rpt-tools, .modal-overlay { display: none !important; }
            .rpt-overlay { position: static; overflow: visible; background: #ffffff; }
            .rpt-paper { box-shadow: none; margin: 0; padding: 0; max-width: none; }
            table.rp-t th, table.rp-mod th, .rp-rch, .rp-chip, .rp-card, .rp-cityh, table.rp-mod .rp-hi { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
            table.rp-t tr { page-break-inside: avoid; }
        }

    </style>
</head>

<body>
    <form id="form1" runat="server">

        <!-- Loader: shown by the script at the bottom while the server is working -->
        <div id="pageLoader"><div class="ld-spin"></div><div class="ld-msg" id="pageLoaderMsg">Loading, please wait...</div></div>

        <div class="oabc-wrap">

            <!-- PAGE HEADER -->
            <div class="oabc-hero">
                <div class="hero-text">
                    <span class="hero-eyebrow">Head Office &middot; Exam Venue Management</span>
                    <h1>OABC and CHMT'O' Finalized Venues and Level</h1>
                    <p>
                        Drill down from a Regional Center to its cities (exam centers),
                        then to the venues in each city.
                    </p>
                </div>
                <div class="hero-path">
                    <span class="chip">Regional Center</span><span class="sep">&rsaquo;</span>
                    <span class="chip">City (Exam Center)</span><span class="sep">&rsaquo;</span>
                    <span class="chip">Venues</span>
                </div>
            </div>


            <!-- MESSAGE -->
            <asp:Panel ID="pnlMsg" runat="server" Visible="false">
                <asp:Label ID="lblMsg" runat="server" />
            </asp:Panel>


            <!-- MONTH / YEAR (filled from HQ_Auth_RC_to_find_Venue_in_Exam_Cycle where HQAuthRC = 1; cannot be changed here) -->
            <div class="oabc-toolbar">

                <label for="<%= ddlMonth.ClientID %>">Month</label>
                <asp:DropDownList ID="ddlMonth" runat="server" Enabled="false" />

                <label for="<%= ddlYear.ClientID %>">Year</label>
                <asp:DropDownList ID="ddlYear" runat="server" Enabled="false" />

                <span class="hq-note">Exam cycle set by HQ</span>

            </div>


            <!-- RESULTS -->
            <asp:Panel ID="pnlResults" runat="server" Visible="false">


                <!-- STATISTICS + FINAL FREEZE BUTTON (far right) -->
                <div class="stat-strip">

                    <div class="stat-box">
                        <span class="num"><asp:Literal ID="lblPeriod" runat="server" /></span>
                        <span class="lbl">Period</span>
                    </div>

                    <div class="stat-box">
                        <span class="num"><asp:Literal ID="lblStatRC" runat="server" /></span>
                        <span class="lbl">Regional Centers</span>
                    </div>

                    <div class="stat-box">
                        <span class="num"><asp:Literal ID="lblStatCity" runat="server" /></span>
                        <span class="lbl">Cities</span>
                    </div>

                    <div class="stat-box">
                        <span class="num"><asp:Literal ID="lblStatVenue" runat="server" /></span>
                        <span class="lbl">Venues</span>
                    </div>

                    <!-- CITY CHANGE: opens the HQ City Change Request page -->
                    <div class="stat-box" style="display:flex; align-items:center; justify-content:center; padding:0 12px;">
                        <asp:HyperLink ID="lnkCityChange" runat="server" NavigateUrl="OABC_CityChange.aspx"
                            Text="City Change" ToolTip="Open City Change Request page"
                            CssClass="btn-action"
                            style="display:inline-block; text-decoration:none; background:#154a75; color:#ffffff; border:1px solid #0b3556; padding:8px 16px; border-radius:3px; font-weight:600;" />
                    </div>

                    <div class="stat-box" style="display:flex; align-items:center; justify-content:center; padding:0 12px;">
                        <input type="button" value="Move Log" onclick="hqLogOpen();"
                            style="cursor:pointer; background:#154a75; color:#fff; border:1px solid #0b3556; padding:8px 16px; border-radius:3px; font-weight:600; font-size:13px;" />
                    </div>

                    <!-- BULK CITY CHANGE: popup on this page (city to city / venue to venue, inside one Regional Center) -->
                    <div class="stat-box" style="display:flex; align-items:center; justify-content:center; flex-direction:column; gap:6px; padding:0 12px;">
                        <input type="button" id="btnBulkCityChange" value="Bulk City Change" onclick="hqBulkOpen();"
                            title="Move ALL students of one city (or venue) to another city (or venue) of the same Regional Center"
                            style="display:inline-block; cursor:pointer; background:#154a75; color:#ffffff; border:1px solid #0b3556; padding:8px 16px; border-radius:3px; font-weight:600; font-size:13px;" />
                        <input type="button" value="Bulk Change Log" onclick="hqBulkLogOpen();"
                            style="cursor:pointer; background:#ffffff; color:#154a75; border:1px solid #154a75; padding:5px 16px; border-radius:3px; font-weight:600; font-size:12px;" />
                    </div>

                    <div class="freeze-wrap">
                        <asp:Button
                            ID="btnFreeze"
                            runat="server"
                            Text="Final Freeze"
                            ToolTip="Enabled only when every Regional Center is frozen"
                            CssClass="btn-action btn-freeze"
                            OnClick="btnFreeze_Click"
                            style="background:#c62828; color:#ffffff; border:1px solid #a01f1f;" />

                        <!-- shown only after the venues were transferred to DOEACC successfully (sitting frozen) -->
                        <asp:Button
                            ID="btnAllocate"
                            runat="server"
                            Text="Allocate candidate venues"
                            CssClass="btn-action"
                            Visible="false"
                            CausesValidation="false"
                            OnClick="btnAllocate_Click"
                            style="background:#1565c0; color:#ffffff; border:1px solid #0d47a1;" />
                    </div>

                </div>


                <!-- FROZEN BANNER -->
                <asp:Panel
                    ID="pnlFrozenBanner"
                    runat="server"
                    Visible="false"
                    CssClass="oabc-alert success">
                    <asp:Literal ID="litFrozenInfo" runat="server" />
                </asp:Panel>

                <!-- Venue transfer result (counts + PDF link), shown after a successful freeze -->
                <asp:Panel
                    ID="pnlSyncReport"
                    runat="server"
                    Visible="false"
                    style="margin:8px 0;padding:10px 14px;border:1px solid #b8c4cf;background:#f7fafc;border-radius:3px;">
                    <asp:Literal ID="litSyncReport" runat="server" />
                </asp:Panel>


                <!-- HQ REPORTS: two print-ready reports for senior officers -->
                <div class="rpt-bar">
                    <div class="rpt-hint">
                        <b>HQ Reports</b> (read only, printable): see which Regional Center and city needs what, before freezing.
                        <br />
                        <b>Report 1</b> shows how many candidates (seats needed) each level has in every city, module-wise.
                        <b>Report 2</b> shows venues created (with venue code), seats still short and signed PDFs pending.
                    </div>
                    <asp:Button
                        ID="btnRptCand"
                        runat="server"
                        Text="Report 1: Candidate Demand (Seats Needed)"
                        CssClass="rpt-btn"
                        CausesValidation="false"
                        OnClick="btnRptCand_Click" />
                    <asp:Button
                        ID="btnRptCap"
                        runat="server"
                        Text="Report 2: Venue Capacity &amp; Freeze Readiness"
                        CssClass="rpt-btn alt"
                        CausesValidation="false"
                        OnClick="btnRptCap_Click" />
                </div>


                <!-- RC FREEZE BAR -->
                <asp:Panel
                    ID="pnlRcFreezeBar"
                    runat="server"
                    CssClass="action-bar rc-freeze-bar">

                    <div class="action-hint">

                        <label class="chk-label">
                            <input
                                type="checkbox"
                                id="rcSelAll"
                                onclick="var c=document.getElementsByName('rcSel');for(var i=0;i&lt;c.length;i++){c[i].checked=this.checked;}" />
                            <b>Select all Regional Centers</b>
                        </label>
                        &nbsp;&middot;&nbsp;
                        <b><asp:Literal ID="litRcFreezeCount" runat="server" /></b>
                        <br />

                        <b>Freeze</b> locks a Regional Center: it can change nothing until you press <b>Unfreeze</b>.
                        Use the red <b>Freeze</b> button in an RC header, or tick several RCs and press <b>Freeze selected</b>.
                        <b>Final Freeze</b> (top right) works only after every Regional Center is frozen.

                    </div>

                    <div class="action-btns">

                        <asp:Button
                            ID="btnUnfreezeSelected"
                            runat="server"
                            Text="Unfreeze selected"
                            CssClass="btn-action"
                            CausesValidation="false"
                            OnClick="btnUnfreezeSelected_Click"
                            style="background:#2e7d32; color:#ffffff; border:1px solid #1e6a24;" />

                        <asp:Button
                            ID="btnFreezeSelected"
                            runat="server"
                            Text="Freeze selected"
                            CssClass="btn-action"
                            CausesValidation="false"
                            OnClick="btnFreezeSelected_Click"
                            style="background:#c62828; color:#ffffff; border:1px solid #a01f1f;" />

                    </div>

                </asp:Panel>


                <!-- RC FREEZE / UNFREEZE POPUP -->
                <asp:Panel
                    ID="pnlRcFreezeConfirm"
                    runat="server"
                    Visible="false"
                    CssClass="modal-overlay">

                    <div class="modal-box">

                        <div class="modal-icon">!</div>

                        <div class="modal-title">
                            <asp:Literal ID="litRcFreezeTitle" runat="server" />
                        </div>

                        <div class="modal-msg">
                            <b><asp:Literal ID="litRcFreezeNames" runat="server" /></b>
                            (<asp:Literal ID="litRcFreezePeriod" runat="server" />)
                        </div>

                        <div class="modal-msg">
                            <asp:Literal ID="litRcFreezeMsg" runat="server" />
                        </div>

                        <div class="modal-btns">

                            <asp:Button
                                ID="btnCancelRcFreeze"
                                runat="server"
                                Text="Cancel"
                                CssClass="btn btn-cancel"
                                CausesValidation="false"
                                OnClick="btnCancelRcFreeze_Click"
                                style="background:#e8edf2 !important; background-image:none !important; color:#2c3e50 !important; border:1px solid #b8c4cf !important; border-radius:3px !important;" />

                            <asp:Button
                                ID="btnConfirmRcFreeze"
                                runat="server"
                                Text="Confirm freeze"
                                CssClass="btn btn-confirm"
                                CausesValidation="false"
                                OnClick="btnConfirmRcFreeze_Click"
                                UseSubmitBehavior="false"
                                OnClientClick="this.disabled=true;" />

                        </div>

                    </div>

                </asp:Panel>


                <!-- FINAL FREEZE POPUP -->
                <asp:Panel
                    ID="pnlFreezeConfirm"
                    runat="server"
                    Visible="false"
                    CssClass="modal-overlay">

                    <div class="modal-box">

                        <div class="modal-icon">!</div>

                        <div class="modal-title">Final Freeze</div>

                        <div class="modal-msg">

                            All Regional Centers are frozen. You are about to do the Final Freeze of
                            <b><asp:Literal ID="litFreezePeriod" runat="server" /></b>.

                            The venue data will first be transferred to DOEACC.
                            After freezing, nobody can edit anything on this page,
                            and the Regional Centers can no longer edit either.

                        </div>

                        <div class="modal-warn">This cannot be undone.</div>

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
                                UseSubmitBehavior="false"
                                OnClientClick="this.disabled=true; this.value='Transferring, please wait...';"
                                style="background:#c62828 !important; background-image:none !important; color:#ffffff !important; border:1px solid #a01f1f !important; border-radius:3px !important;" />

                        </div>

                    </div>

                </asp:Panel>


                <!-- ALLOCATE CANDIDATE VENUES POPUP -->
                <asp:Panel
                    ID="pnlAllocConfirm"
                    runat="server"
                    Visible="false"
                    CssClass="modal-overlay">

                    <div class="modal-box">

                        <div class="modal-icon">?</div>

                        <div class="modal-title">Allocate candidate venues</div>

                        <div class="modal-msg">

                            Candidates of <b><asp:Literal ID="litAllocPeriod" runat="server" /></b>
                            will be allocated to venues for <b>all Regional Centers</b> and
                            <b>all cities (exam centres)</b> listed on this page
                            (<b><asp:Literal ID="litAllocCount" runat="server" /></b>).

                            Allocation follows venue priority, finalized levels and capacity.
                            It can take some time, please do not close the page.

                        </div>

                        <div class="modal-warn">Running it again recalculates the allocation from scratch.</div>

                        <div class="modal-btns">

                            <asp:Button
                                ID="btnCancelAlloc"
                                runat="server"
                                Text="Cancel"
                                CssClass="btn btn-cancel"
                                CausesValidation="false"
                                OnClick="btnCancelAlloc_Click"
                                style="background:#e8edf2 !important; background-image:none !important; color:#2c3e50 !important; border:1px solid #b8c4cf !important; border-radius:3px !important;" />

                            <asp:Button
                                ID="btnConfirmAlloc"
                                runat="server"
                                Text="Confirm allocate"
                                CssClass="btn btn-confirm"
                                CausesValidation="false"
                                OnClick="btnConfirmAlloc_Click"
                                UseSubmitBehavior="false"
                                OnClientClick="this.disabled=true; this.value='Allocating, please wait...';"
                                style="background:#1565c0 !important; background-image:none !important; color:#ffffff !important; border:1px solid #0d47a1 !important; border-radius:3px !important;" />

                        </div>

                    </div>

                </asp:Panel>


                <!-- FLOW -->
                <asp:Literal ID="litFlow" runat="server" />


                <!-- REGIONAL CENTER REPEATER -->
                <asp:Repeater
                    ID="rptRC"
                    runat="server"
                    OnItemCommand="rptRC_ItemCommand"
                    OnItemDataBound="rptRC_ItemDataBound">

                    <ItemTemplate>

                        <asp:Panel ID="pnlRCCard" runat="server" CssClass="rc-card">

                            <!-- RC HEADER -->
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

                                <div class="rc-right">

                                    <span class="meta">
                                        <%# Eval("Total_Centers") %> cities
                                        &middot;
                                        <%# Eval("Total_Venues") %> venues
                                    </span>

                                    <%# CityChangeBtn(Eval("ID"), Eval("Name")) %>

                                    <%# RcFreezeTag(Eval("ID")) %>

                                    <%# RcSelBox(Eval("ID")) %>

                                    <asp:LinkButton
                                        ID="btnRcFreeze"
                                        runat="server"
                                        CssClass="pri-btn rc-freeze-btn"
                                        CommandName="RcFreeze"
                                        CommandArgument='<%# Eval("ID") %>'
                                        CausesValidation="false"
                                        ToolTip="Freeze this Regional Center: it can change nothing until you unfreeze it"
                                        Text="Freeze" />

                                    <asp:LinkButton
                                        ID="btnRcUnfreeze"
                                        runat="server"
                                        CssClass="pri-btn rc-unfreeze-btn"
                                        CommandName="RcUnfreeze"
                                        CommandArgument='<%# Eval("ID") %>'
                                        CausesValidation="false"
                                        ToolTip="Unfreeze this Regional Center so it can change its venues again"
                                        Text="Unfreeze" />

                                </div>

                            </div>


                            <!-- RC BODY / CITIES -->
                            <asp:Panel
                                ID="pnlCenterBody"
                                runat="server"
                                CssClass="rc-body"
                                Visible="false">

                                <asp:Repeater
                                    ID="rptCenter"
                                    runat="server"
                                    OnItemCommand="rptCenter_ItemCommand"
                                    OnItemDataBound="rptCenter_ItemDataBound">

                                    <ItemTemplate>

                                        <asp:Panel ID="pnlCenterCard" runat="server" CssClass="center-card">

                                            <!-- CITY HEADER -->
                                            <div class="center-head">

                                                <asp:LinkButton
                                                    ID="lnkCenter"
                                                    runat="server"
                                                    CssClass="lnk"
                                                    CommandName="ToggleCenter"
                                                    CommandArgument='<%# Eval("ID") %>'>

                                                    <%# CurrentRcNo %>.<%# Container.ItemIndex + 1 %>
                                                    City - <%# Eval("Name") %>
                                                    (<%# Eval("Code") %>)

                                                    <%# (bool)Eval("Is_Enabled")
                                                        ? ""
                                                        : "<em class=\"tag\">Disabled</em>"
                                                    %>

                                                </asp:LinkButton>

                                                <span class="meta">

                                                    <asp:LinkButton
                                                        ID="btnSetPri"
                                                        runat="server"
                                                        CssClass="pri-btn"
                                                        CommandName="SetPriority"
                                                        CommandArgument='<%# Eval("ID") %>'
                                                        CausesValidation="false"
                                                        Text="Set Priority" />

                                                    &nbsp;&nbsp;

                                                    <%# Eval("Total_Venues") %> venues

                                                </span>

                                            </div>


                                            <!-- VENUE BODY -->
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
                                                    No venues recorded for this city (exam center).
                                                </asp:Panel>

                                                <asp:Panel ID="pnlVenueList" runat="server">
                                                    <asp:Literal ID="litVenueTable" runat="server" />
                                                </asp:Panel>

                                            </asp:Panel>

                                        </asp:Panel>

                                    </ItemTemplate>

                                </asp:Repeater>


                                <!-- NO CITY -->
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

        <!-- HQ REPORT VIEWER (filled by Report 1 / Report 2; view state off so the big report is not stored in the page) -->
        <asp:Panel ID="pnlReport" runat="server" Visible="false" EnableViewState="false" CssClass="rpt-overlay">
            <div class="rpt-tools">
                <b>HQ Report</b>
                <span>
                    <input type="button" value="Print / Save as PDF" onclick="window.print();" />
                    <input type="button" value="Close" onclick="rptClose();" />
                </span>
            </div>
            <div class="rpt-paper">
                <asp:Literal ID="litReport" runat="server" EnableViewState="false" />
            </div>
        </asp:Panel>
        <script type="text/javascript">
            function rptClose() {
                var o = document.getElementById('<%= pnlReport.ClientID %>');
                if (o) o.style.display = 'none';
                document.body.style.overflow = '';
            }
            window.addEventListener('load', function () {
                setTimeout(function () {
                    var o = document.getElementById('<%= pnlReport.ClientID %>');
                    if (o) { document.body.style.overflow = 'hidden'; o.scrollTop = 0; }
                }, 200);
            });
        </script>

        <!-- VENUE PRIORITY: drag & drop + swap (browser side). The database is written by "Save levels, priority & finalize". -->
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

        <!-- Loader: appears when a button / link posts the page and the server takes time -->
        <script type="text/javascript">
            (function () {
                var loader = document.getElementById('pageLoader');
                var msg = document.getElementById('pageLoaderMsg');

                function show(text) {
                    if (!loader) return;
                    msg.textContent = text || 'Loading, please wait...';
                    loader.className = 'show';
                    document.body.style.overflow = 'hidden';
                }
                function hide() { if (loader) loader.className = ''; document.body.style.overflow = document.querySelector('.modal-overlay') ? 'hidden' : ''; }

                function textFor(target) {
                    target = target || '';
                    if (target.indexOf('btnConfirmFreeze') >= 0) return 'Transferring venues to DOEACC, please wait. Do not close the page...';
                    if (target.indexOf('btnConfirmAlloc') >= 0) return 'Allocating candidate venues, this can take some time. Do not close the page...';
                    if (target.indexOf('btnRptCand') >= 0) return 'Building Report 1 (candidate demand) for all Regional Centers, please wait...';
                    if (target.indexOf('btnRptCap') >= 0) return 'Building Report 2 (venue capacity) for all Regional Centers, please wait...';
                    return 'Loading, please wait...';
                }

                // 1) LinkButtons and buttons with UseSubmitBehavior=false go through __doPostBack
                if (typeof window.__doPostBack === 'function') {
                    var original = window.__doPostBack;
                    window.__doPostBack = function (target, argument) {
                        show(textFor(target));
                        return original(target, argument);
                    };
                }

                // 2) normal submit buttons (Save levels, Accept / Reject ...)
                //    PDF View / Download are skipped: they open a new tab or download a file and the page stays.
                document.addEventListener('submit', function (e) {
                    var s = e.submitter || document.activeElement;
                    var n = s && s.name ? s.name : '';
                    if (n === 'pdfView' || n === 'pdfDownload') return;
                    show(textFor(n));
                }, false);

                // back / forward button brings the page from cache: make sure the loader is closed
                window.addEventListener('pageshow', hide);
            })();
        </script>

        <!-- RC freeze: "Select all Regional Centers" follows the single tick boxes -->
        <script type="text/javascript">
            (function () {
                document.addEventListener('change', function (e) {
                    var t = e.target;
                    if (!t || t.name !== 'rcSel') return;
                    var all = document.getElementById('rcSelAll');
                    if (!all) return;
                    var c = document.getElementsByName('rcSel');
                    var every = c.length > 0;
                    for (var i = 0; i < c.length; i++) { if (!c[i].checked) { every = false; break; } }
                    all.checked = every;
                });
            })();
        </script>

        <!-- CITY CHANGE REQUEST: students an RC transferred to HQ. Filled by the page methods HqCcList / HqCcMove / HqCcRevert (AJAX). -->
        <div id="hqCcBox" style="display:none;position:fixed;top:0;left:0;right:0;bottom:0;z-index:99999;background:rgba(0,0,0,.55);padding:20px;overflow:auto;">
            <div class="cc-panel">
                <div class="cc-top">
                    <b id="hqCcTitle">City Change Request</b>
                    <span>
                        <input type="button" value="Refresh" onclick="hqCcReload();" />
                        <input type="button" value="Close" onclick="hqCcClose();" />
                    </span>
                </div>
                <div id="hqCcBody">Loading...</div>
            </div>
        </div>
<div id="hqBulkLogBox" style="display:none;position:fixed;top:0;left:0;right:0;bottom:0;z-index:99990;background:rgba(0,0,0,.55);padding:20px;overflow:auto;">
    <div style="background:#fff;color:#222;margin:30px auto;max-width:950px;padding:16px;border-radius:6px;font-size:13px;">
        <b style="font-size:16px;">Bulk City Change - previous logs</b>
        <input type="button" value="Close" style="float:right;" onclick="document.getElementById('hqBulkLogBox').style.display='none';" />
        <input type="button" value="Download PDF" style="float:right;margin-right:8px;" onclick="window.location.href = location.pathname + '?bulklogpdf=1';" />
        <div id="hqBulkLogNote" style="margin:10px 0;font-weight:bold;"></div>
        <div style="overflow:auto;max-height:65vh;"><table id="hqBulkLogTbl" style="border-collapse:collapse;width:100%;"></table></div>
    </div>
</div>
<script type="text/javascript">
    (function () {
        var TOK = '<%= CcToken() %>';
        function el(i) { return document.getElementById(i); }
        window.hqBulkLogOpen = function () {
            var t = el('hqBulkLogTbl'), note = el('hqBulkLogNote');
            el('hqBulkLogBox').style.display = 'block';
            t.innerHTML = '';
            note.textContent = 'Loading...';
            var x = new XMLHttpRequest();
            x.open('POST', location.pathname + '/HqBulkLog', true);
            x.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
            x.onreadystatechange = function () {
                if (x.readyState != 4) return;
                var d = null;
                try { d = JSON.parse(x.responseText).d; } catch (e) { }
                if (x.status != 200 || !d || !d.Ok) { note.textContent = (d && d.Msg) || 'Could not read the logs.'; return; }
                note.textContent = d.Rows.length ? d.Rows.length + ' entries, newest first' : 'No bulk change has been made yet.';
                if (!d.Rows.length) return;
                [['Date & time', 'Done by', 'From', 'To', 'Remarks']].concat(d.Rows).forEach(function (r, i) {
                    var tr = t.insertRow(-1);
                    r.forEach(function (v) {
                        var c = tr.insertCell(-1);
                        c.textContent = v;
                        c.style.cssText = 'border:1px solid #c3d0db;padding:4px 8px;' + (i ? '' : 'background:#e6eef5;font-weight:bold;');
                    });
                });
            };
            x.send(JSON.stringify({ tok: TOK }));
        };
    })();
</script>
<div id="hqLogBox" style="display:none;position:fixed;top:0;left:0;right:0;bottom:0;z-index:99990;background:rgba(0,0,0,.55);padding:20px;overflow:auto;">
    <div style="background:#fff;color:#222;margin:10px auto;max-width:1200px;padding:16px;border-radius:6px;font-size:13px;">
        <b style="font-size:16px;">Student Move Log</b>
        <div style="margin:10px 0;">
            <input type="text" id="hqLogQ" placeholder="Search reg. no / name / phone / email / city / user" style="width:320px;padding:4px;" />
            <input type="button" value="Export CSV" id="hqLogCsv" />
            <input type="button" value="Close" onclick="document.getElementById('hqLogBox').style.display='none';" />
            <input type="button" value="Send Emails" onclick="window.open('OABC_SendEmail.aspx', '_blank');" />
            <span id="hqLogNote" style="margin-left:10px;font-weight:bold;"></span>
        </div>
        <div style="overflow:auto;max-height:70vh;"><table id="hqLogTbl" style="border-collapse:collapse;width:100%;"></table></div>
    </div>
</div>
<script type="text/javascript">
    (function () {
        var TOK = '<%= CcToken() %>', rows = [], shown = [];
        var H = ['Date & time', 'Action', 'Done by', 'RC', 'Exam', 'Case', 'Reg. No.', 'Student', 'Phone', 'Email', 'Level', 'From city', 'To city'];
        function el(i) { return document.getElementById(i); }
        function draw() {
            var q = el('hqLogQ').value.toLowerCase(), t = el('hqLogTbl');
            shown = rows.filter(function (r) { return r.join(' ').toLowerCase().indexOf(q) >= 0; });
            t.innerHTML = '';
            [H].concat(shown).forEach(function (r, i) {
                var tr = t.insertRow(-1);
                r.forEach(function (v) {
                    var c = tr.insertCell(-1);
                    c.textContent = v;
                    c.style.cssText = 'border:1px solid #c3d0db;padding:4px 6px;' + (i ? '' : 'background:#e6eef5;font-weight:bold;');
                });
            });
            el('hqLogNote').textContent = shown.length + ' entries';
        }
        window.hqLogOpen = function () {
            el('hqLogBox').style.display = 'block';
            el('hqLogTbl').innerHTML = '';
            el('hqLogNote').textContent = 'Loading...';
            var x = new XMLHttpRequest();
            x.open('POST', location.pathname + '/HqMoveLog', true);
            x.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
            x.onreadystatechange = function () {
                if (x.readyState != 4) return;
                var d = null;
                try { d = JSON.parse(x.responseText).d; } catch (e) { }
                if (x.status != 200 || !d || !d.Ok) { el('hqLogNote').textContent = (d && d.Msg) || 'Could not read the log.'; return; }
                rows = d.Rows; draw();
            };
            x.send(JSON.stringify({ tok: TOK }));
        };
        el('hqLogQ').onkeyup = draw;
        el('hqLogQ').onkeydown = function (e) { if (e.keyCode == 13) e.preventDefault(); };
        el('hqLogCsv').onclick = function () {
            var csv = [H].concat(shown).map(function (r) {
                return r.map(function (v) {
                    v = String(v);
                    if (/^[=+\-@]/.test(v)) v = "'" + v;
                    return '"' + v.replace(/"/g, '""') + '"';
                }).join(',');
            }).join('\r\n');
            var a = document.createElement('a');
            a.href = URL.createObjectURL(new Blob(['\ufeff' + csv], { type: 'text/csv;charset=utf-8' }));
            a.download = 'student_move_log.csv';
            document.body.appendChild(a); a.click(); document.body.removeChild(a);
        };
    })();
</script>
        <script type="text/javascript">
            (function () {
                var TOK = '<%= CcToken() %>';
                var CC = { rc: 0, name: '', cities: [] };
                function el(i) { return document.getElementById(i); }
                window.hqCcEl = el;

                function post(method, data, done) {
                    var x = new XMLHttpRequest();
                    x.open('POST', location.pathname + '/' + method, true);
                    x.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
                    x.onreadystatechange = function () {
                        if (x.readyState != 4) return;
                        var r = null; try { r = JSON.parse(x.responseText); } catch (e) { }
                        if (x.status == 200 && r && r.d) { done(r.d); }
                        else { done({ Ok: false, Msg: 'The server could not be reached. Nothing was changed - please try again.', Items: [] }); }
                    };
                    x.send(JSON.stringify(data));
                }

                function note(t, ok) { var n = el('hqNote'); if (n) { n.textContent = t; n.style.color = ok ? '#1b5e20' : '#b71c1c'; } }

                // pending / moved counters in the popup and the number on the button of the Regional Center
                function count() {
                    var rows = document.querySelectorAll('tr.hqrow'), p = 0, d = 0;
                    for (var i = 0; i < rows.length; i++) { if (rows[i].getAttribute('data-done') == '1') d++; else p++; }
                    var a = el('hqCntP'), b = el('hqCntD'); if (a) a.textContent = p; if (b) b.textContent = d;
                    var n = el('hqCcN_' + CC.rc), btn = el('hqCcBtn_' + CC.rc);
                    if (n) n.textContent = '(' + p + ' pending to move)';
                    if (btn) { if (p > 0) btn.className = 'pri-btn cc-btn cc-has'; else btn.className = 'pri-btn cc-btn'; }
                }

                function esc(s) { return String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }

                var LOW = 5;   // less than 5 seats left = red "Less capacity left"
                var LN = { O: 'O Level', A14: 'A (1-4)', A510: 'A (5-10)', B: 'B Level', C: 'C Level' };
                function lname(k) { return LN[k] || k; }
                function needOf(s) { var a = (s || '').split('+'), r = []; for (var i = 0; i < a.length; i++) if (a[i]) r.push(a[i]); return r; }

                // seats text of one level: green number, or red "Less capacity left" / "No capacity left"
                function seatHtml(left, cap) {
                    if (left <= 0) return '<span class="ccd-bad">No capacity left</span>';
                    if (left < LOW) return '<span class="ccd-low">Less capacity left (' + left + ' of ' + cap + ')</span>';
                    return '<span class="ccd-ok">' + left + ' of ' + cap + ' seats left</span>';
                }

                // what to show for one city, for a student who needs the levels in need[]
                //   state: ok | low | full | partial (holds only some of his levels) | none (no venue for his level)
                function cityInfo(c, need) {
                    var held = 0, min = null, i, k, s;
                    for (i = 0; i < need.length; i++) {
                        k = need[i];
                        if (c.K.indexOf('|' + k + '|') >= 0) {
                            held++;
                            for (var j = 0; j < c.S.length; j++) if (c.S[j].K == k) { if (min === null || c.S[j].Left < min) min = c.S[j].Left; }
                        }
                    }
                    var st = 'none';
                    if (need.length && held == need.length) st = (min === null ? 'ok' : (min <= 0 ? 'full' : (min < LOW ? 'low' : 'ok')));
                    else if (held > 0) st = 'partial';
                    var ven = [];
                    for (i = 0; i < c.V.length; i++) {
                        var v = c.V[i], ls = [];
                        for (var q = 0; q < v.L.length; q++) for (k = 0; k < need.length; k++) if (v.L[q].K == need[k]) ls.push(v.L[q]);
                        if (ls.length) ven.push({ v: v, l: ls });
                    }
                    return { st: st, min: min, ven: ven, held: held };
                }

                function badge(inf, need) {
                    if (inf.st == 'ok') return '<span class="ccd-ok">' + inf.min + ' seats left</span>';
                    if (inf.st == 'low') return '<span class="ccd-low">Less capacity left (' + inf.min + ')</span>';
                    if (inf.st == 'full') return '<span class="ccd-bad">No capacity left</span>';
                    if (inf.st == 'partial') return '<span class="ccd-bad">No venue for all his levels</span>';
                    return '<span class="ccd-bad">No venue for his level yet</span>';
                }

                // "Held in" column: how many cities / Regional Centers already hold all levels of the student
                function held() {
                    var rows = document.querySelectorAll('tr.hqrow');
                    for (var r = 0; r < rows.length; r++) {
                        var tr = rows[r], id = tr.id.substring(4), need = needOf(tr.getAttribute('data-need')), from = tr.getAttribute('data-from');
                        var td = el('hqH_' + id); if (!td) continue;
                        if (!CC.cities.length) { td.textContent = CC.loading ? 'Loading...' : ''; td.style.color = '#555'; continue; }
                        var n = 0, rcs = {}, nr = 0;
                        for (var i = 0; i < CC.cities.length; i++) {
                            var c = CC.cities[i]; if (c.C == from) continue;
                            var all = true;
                            for (var k = 0; k < need.length; k++) { if (c.K.indexOf('|' + need[k] + '|') < 0) { all = false; break; } }
                            if (all) { n++; if (!rcs[c.R]) { rcs[c.R] = 1; nr++; } }
                        }
                        if (n > 0) { td.textContent = n + ' cit' + (n == 1 ? 'y' : 'ies') + ' of ' + nr + ' RC' + (nr == 1 ? '' : 's'); td.style.color = '#1b5e20'; td.style.fontWeight = 'normal'; }
                        else { td.textContent = 'No city holds it yet'; td.style.color = '#b71c1c'; td.style.fontWeight = 'bold'; }
                    }
                }

                // ---------------- the city drop down (city + venues + seats left) ----------------
                var DD = { id: 0, q: '', show3: false };
                function panel() {
                    var P = el('hqDdPanel');
                    if (P) return P;
                    P = document.createElement('div'); P.id = 'hqDdPanel';
                    P.innerHTML = '<div class="ccd-top"><input type="text" id="hqDdQ" placeholder="Type to search a city, RC or venue..." autocomplete="off" />' +
                        '<div class="ccd-help">Under every city you see the venues that hold his level and the <b>seats left</b>. ' +
                        '<span class="ccd-ok">Green</span> = seats available, <span class="ccd-bad">red</span> = less than ' + LOW + ' seats or no capacity left. ' +
                        'Click a city to choose it. Only the cities allowed for this case are listed.</div></div><div id="hqDdBody"></div>';
                    el('hqCcBox').appendChild(P);
                    el('hqDdQ').addEventListener('keyup', function () { DD.q = this.value; DD.show3 = false; drawDd(); });
                    P.addEventListener('click', function (e) {
                        var t = e.target;
                        while (t && t !== P) {
                            if (t.getAttribute && t.getAttribute('data-c')) { pick(t.getAttribute('data-c')); return; }
                            if (t.getAttribute && t.getAttribute('data-tog')) { DD.show3 = !DD.show3; drawDd(); return; }
                            t = t.parentNode;
                        }
                    });
                    return P;
                }
                function drawDd() {
                    var B = el('hqDdBody'), btn = el('hqDB_' + DD.id);
                    if (!B || !btn) return;
                    var need = needOf(btn.getAttribute('data-need')), from = btn.getAttribute('data-from');
                    if (!CC.cities.length) {
                        B.innerHTML = CC.loading ? '<div class="ccd-msg">Loading cities, venues and seats left... please wait.</div>'
                            : '<div class="ccd-msg ccd-bad">' + esc(CC.err || 'No cities found.') + '</div>';
                        return;
                    }
                    var q = (DD.q || '').toLowerCase(), g1 = [], g2 = [], g3 = [], i, j;
                    for (i = 0; i < CC.cities.length; i++) {
                        var c = CC.cities[i]; if (c.C == from) continue;
                        if ((btn.getAttribute('data-allow') || '').indexOf('|' + c.C + '|') < 0) continue;
                        var inf = cityInfo(c, need);
                        if (q) {
                            var hay = (c.N + ' ' + c.C + ' ' + c.R).toLowerCase();
                            for (j = 0; j < inf.ven.length; j++) hay += ' ' + (inf.ven[j].v.N + ' ' + inf.ven[j].v.C).toLowerCase();
                            if (hay.indexOf(q) < 0) continue;
                        }
                        var it = { c: c, inf: inf };
                        if (inf.st == 'ok' || inf.st == 'low') g1.push(it); else if (inf.st == 'full') g2.push(it); else g3.push(it);
                    }
                    var h = '';
                    function one(it) {
                        var c = it.c, inf = it.inf, o = '<div class="ccd-it" data-c="' + esc(c.C) + '"><div class="ccd-city"><b>' + esc(c.N) + ' (' + esc(c.R) + ')</b>' + badge(inf, need) + '</div>';
                        for (var a = 0; a < inf.ven.length; a++) {
                            var v = inf.ven[a].v, ls = inf.ven[a].l, bad = false, t = [];
                            for (var b = 0; b < ls.length; b++) { if (ls[b].Left <= 0) bad = true; t.push(lname(ls[b].K) + ': ' + seatHtml(ls[b].Left, ls[b].Cap)); }
                            o += '<div class="ccd-v' + (bad ? ' vbad' : '') + '"><span class="vn">' + esc(v.N || 'Venue') + (v.C ? ' (' + esc(v.C) + ')' : '') + '</span><br />' + t.join(' &nbsp;|&nbsp; ') + '</div>';
                        }
                        if (inf.st == 'partial') {
                            var miss = []; for (var m = 0; m < need.length; m++) if (c.K.indexOf('|' + need[m] + '|') < 0) miss.push(lname(need[m]));
                            o += '<div class="ccd-v vbad"><span class="ccd-bad">No venue for ' + esc(miss.join(', ')) + ' yet</span></div>';
                        }
                        return o + '</div>';
                    }
                    h += '<div class="ccd-gh">Cities with a venue and seats for his level(s) - ' + g1.length + '</div>';
                    if (!g1.length) h += '<div class="ccd-msg">No city with seats left' + (q ? ' for this search' : '') + '.</div>';
                    for (i = 0; i < g1.length; i++) h += one(g1[i]);
                    if (g2.length) { h += '<div class="ccd-gh">Cities with a venue but NO capacity left - ' + g2.length + '</div>'; for (i = 0; i < g2.length; i++) h += one(g2[i]); }
                    if (g3.length) {
                        var open3 = DD.show3 || !!q;
                        h += '<div class="ccd-gh tog" data-tog="1">Cities with no venue for his level yet - ' + g3.length + ' &nbsp;<span style="font-weight:normal;color:#1f5fa8;">(' + (open3 ? 'hide' : 'click to show') + ')</span></div>';
                        if (open3) for (i = 0; i < g3.length; i++) h += one(g3[i]);
                    }
                    B.innerHTML = h;
                }
                function placeDd() {
                    var P = el('hqDdPanel'), btn = el('hqDB_' + DD.id); if (!P || !btn) return;
                    var r = btn.getBoundingClientRect(), vw = window.innerWidth, vh = window.innerHeight;
                    var w = Math.min(470, vw - 20), left = Math.max(10, Math.min(r.left, vw - w - 10));
                    var below = vh - r.bottom - 12, above = r.top - 12, top, maxH;
                    if (below >= 300 || below >= above) { top = r.bottom + 2; maxH = below; } else { maxH = above; top = Math.max(8, r.top - 2 - Math.min(maxH, 470)); }
                    P.style.left = left + 'px'; P.style.top = top + 'px'; P.style.width = w + 'px';
                    el('hqDdBody').style.maxHeight = Math.max(160, Math.min(380, maxH - 120)) + 'px';
                }
                function closeDd() { var P = el('hqDdPanel'); if (P) P.style.display = 'none'; DD.id = 0; }
                window.hqCcDd = function (id) {
                    var btn = el('hqDB_' + id); if (!btn || btn.disabled) return;
                    if (DD.id == id && el('hqDdPanel') && el('hqDdPanel').style.display == 'block') { closeDd(); return; }
                    var P = panel(); DD.id = id; DD.q = ''; DD.show3 = false; el('hqDdQ').value = '';
                    P.style.display = 'block'; placeDd(); drawDd();
                    if (!CC.cities.length && !CC.loading) loadCities();
                    setTimeout(function () { var q = el('hqDdQ'); if (q) q.focus(); }, 0);
                };
                function pick(code) {
                    var id = DD.id, hid = el('hqSel_' + id), btn = el('hqDB_' + id), cb = el('hqCb_' + id); if (!hid || !btn) { closeDd(); return; }
                    var c = null, i; for (i = 0; i < CC.cities.length; i++) if (CC.cities[i].C == code) { c = CC.cities[i]; break; }
                    if (!c) { closeDd(); return; }
                    var inf = cityInfo(c, needOf(btn.getAttribute('data-need')));
                    hid.value = c.C;
                    hid.setAttribute('data-h', inf.st == 'full' ? 'full' : (inf.st == 'partial' || inf.st == 'none' ? 'none' : (inf.st == 'low' ? 'low' : 'ok')));
                    var note = inf.st == 'ok' ? inf.min + ' seats left' : (inf.st == 'low' ? 'less capacity left (' + inf.min + ')' : (inf.st == 'full' ? 'no capacity left' : 'no venue for his level yet'));
                    btn.innerHTML = '<b>' + esc(c.N + ' (' + c.R + ')') + '</b><br /><span class="' + (inf.st == 'ok' ? 'ccd-ok' : 'ccd-bad') + '">' + esc(note) + '</span>';
                    if (cb) cb.checked = true;
                    closeDd();
                }
                document.addEventListener('mousedown', function (e) {
                    var P = el('hqDdPanel'); if (!P || P.style.display != 'block') return;
                    var t = e.target; while (t) { if (t === P || (t.className && String(t.className).indexOf('ccd-btn') >= 0)) return; t = t.parentNode; }
                    closeDd();
                });
                window.addEventListener('scroll', function (e) { var P = el('hqDdPanel'); if (P && P.style.display == 'block' && !(P.contains(e.target))) closeDd(); }, true);
                window.addEventListener('resize', function () { closeDd(); });

                // the cities + venues + seats left (usp_HQ_CityChange_CityVenueDropdown). Read when the popup opens and after every Move / Revert.
                function loadCities() {
                    CC.loading = true; CC.err = ''; held();
                    post('HqCcCities', { tok: TOK }, function (d) {
                        CC.loading = false;
                        if (d.Ok) {
                            CC.cities = d.Cities || [];
                            for (var i = 0; i < CC.cities.length; i++) { var c = CC.cities[i]; c.K = '|' + (c.K || '') + '|'; c.V = c.V || []; c.S = c.S || []; }
                        } else { CC.cities = []; CC.err = d.Msg || 'Could not read the cities.'; }
                        held();
                        if (DD.id && el('hqDdPanel') && el('hqDdPanel').style.display == 'block') drawDd();
                    });
                }
                window.hqCcLoadCities = loadCities;

                window.hqCcOpen = function (rc, name) {
                    CC.rc = rc; CC.name = name; CC.cities = [];
                    el('hqCcBox').style.display = 'block';
                    document.body.style.overflow = 'hidden';
                    el('hqCcTitle').textContent = 'Pending Freeze Cases - RC ' + name;
                    hqCcReload();
                };
                window.hqCcClose = function () {
                    closeDd();
                    el('hqCcBox').style.display = 'none';
                    document.body.style.overflow = '';
                    return false;
                };
                window.hqCcReload = function () {
                    closeDd();
                    el('hqCcBody').innerHTML = 'Loading...';
                    loadCities();
                    post('HqCcList', { tok: TOK, rcId: CC.rc }, function (d) {
                        if (!d.Ok) { var m = document.createElement('div'); m.style.cssText = 'color:#b71c1c;font-weight:bold;margin:12px 0;'; m.textContent = d.Msg || 'Could not read the list.'; el('hqCcBody').innerHTML = ''; el('hqCcBody').appendChild(m); return; }
                        el('hqCcBody').innerHTML = d.Html;
                        held(); count();
                    });
                };

                function busy(id, on) {
                    var m = el('hqM_' + id), v = el('hqV_' + id);
                    if (m && m.getAttribute('data-st') != 'D') m.disabled = on;
                    if (v) v.disabled = on;
                }
                function setState(id, state, text, toText) {
                    var tr = el('hqR_' + id); if (!tr) return;
                    var mv = el('hqM_' + id), rv = el('hqV_' + id), st = el('hqS_' + id), cb = el('hqCb_' + id), hid = el('hqSel_' + id), db = el('hqDB_' + id);
                    var done = (state == 'D');
                    tr.setAttribute('data-done', done ? '1' : '0');
                    tr.className = 'hqrow' + (done ? ' hqdone' : '');
                    if (mv) { mv.setAttribute('data-st', state); mv.disabled = done; mv.textContent = done ? 'Moved' : 'Move'; }
                    if (rv) { rv.style.display = done ? 'inline-block' : 'none'; rv.disabled = false; }
                    if (st) { st.textContent = text; st.style.color = done ? '#1b5e20' : '#333'; st.style.fontWeight = done ? 'bold' : 'normal'; }
                    if (cb) { cb.checked = false; cb.disabled = done; }
                    if (hid) { hid.value = ''; hid.setAttribute('data-h', ''); }
                    if (db) {
                        if (done) { db.textContent = toText || ''; db.disabled = true; }
                        else { db.textContent = '-- Choose city (RC) --'; db.disabled = false; }
                    }
                    count();
                }

                function apply(d, ids) {
                    var its = d.Items || [], okc = 0, bad = 0, i;
                    if (!its.length) {
                        for (i = 0; i < ids.length; i++) busy(ids[i], false);
                        var full = (d.Msg || 'Nothing was changed.') +
                                   (d.Error ? '\n\n' + d.Error : '') +
                                   (d.Sent ? '\n\n' + d.Sent : '');
                        note(d.Msg || 'Nothing was changed.', false); alert(full); return;
                    }
                    for (i = 0; i < its.length; i++) {
                        var it = its[i]; busy(it.NotifId, false);
                        if (it.Ok) { okc++; setState(it.NotifId, 'D', 'Moved to ' + it.To, it.To); }
                        else { bad++; var st = el('hqS_' + it.NotifId); if (st) { st.textContent = it.Msg; st.style.color = '#b71c1c'; } }
                    }
                    if (okc > 0) loadCities();   // seats left go down for the city the students were moved to
                    note(okc + ' student(s) moved' + (bad ? (', ' + bad + ' not moved (see the Status column)') : '') + '. Each move can be reverted with the red Revert button.', bad == 0);
                }
                function run(ids, mv) {
                    for (var i = 0; i < ids.length; i++) busy(ids[i], true);
                    post('HqCcMove', { tok: TOK, moves: mv.join(',') }, function (d) { apply(d, ids); });
                }
                // data-h of the chosen city: ok | low | full (no capacity left) | none (no venue for his level)
                function cityFlag(hid) { return hid ? hid.getAttribute('data-h') : ''; }

                window.hqCcMove = function (id) {
                    var sel = el('hqSel_' + id);
                    if (!sel || !sel.value) { alert('Please choose the new city first (click "Choose city").'); return; }
                    var f = cityFlag(sel);
                    if (f == 'none' && !confirm('The selected city has no venue for the level(s) of this student yet.\n\nMove him there anyway?')) return;
                    if (f == 'full' && !confirm('The selected city has NO capacity left for the level(s) of this student.\n\nMove him there anyway?')) return;
                    run(['' + id], [id + '~' + sel.value]);
                };
                window.hqCcMoveSel = function () {
                    var cbs = document.querySelectorAll('input.hqcb:checked'), ids = [], mv = [], skipped = 0, other = 0, full = 0;
                    for (var i = 0; i < cbs.length; i++) {
                        var id = cbs[i].value, tr = el('hqR_' + id);
                        if (!tr || tr.style.display == 'none' || tr.getAttribute('data-done') == '1') continue;
                        var sel = el('hqSel_' + id);
                        if (!sel || !sel.value) { skipped++; continue; }
                        if (cityFlag(sel) == 'none') other++;
                        if (cityFlag(sel) == 'full') full++;
                        ids.push(id); mv.push(id + '~' + sel.value);
                    }
                    if (!ids.length) { alert('Please tick at least one student and choose a city for him' + (skipped ? ' (' + skipped + ' ticked row(s) have no city chosen).' : '.')); return; }
                    var q = 'Move ' + ids.length + ' ticked student(s) to the selected cities?' + (skipped ? '\n(' + skipped + ' ticked row(s) without a chosen city are skipped.)' : '') +
                        (other ? '\n\n' + other + ' of them go to a city that has no venue for their level yet.' : '') +
                        (full ? '\n\n' + full + ' of them go to a city that has NO capacity left for their level.' : '') + '\n\nEvery move can be reverted with the red Revert button.';
                    if (!confirm(q)) return;
                    run(ids, mv);
                };
                window.hqCcRevert = function (id) {
                    if (!confirm('Revert this student to his original city?')) return;
                    busy(id, true);
                    post('HqCcRevert', { tok: TOK, notifId: parseInt(id, 10) }, function (d) {
                        busy(id, false);
                        if (d.Ok) { hqCcReload(); }
                        else { note(d.Msg || 'Could not revert.', false); alert(d.Msg || 'Could not revert.'); }
                    });
                };
                window.hqCcSelAll = function (on) {
                    var l = document.querySelectorAll('input.hqcb');
                    for (var i = 0; i < l.length; i++) {
                        var tr = el('hqR_' + l[i].value);
                        if (tr && tr.style.display != 'none' && tr.getAttribute('data-done') != '1') l[i].checked = on;
                    }
                };
                window.hqCcFilter = function () {
                    var t = (el('hqSearch').value || '').toLowerCase(), rows = document.querySelectorAll('tr.hqrow');
                    for (var i = 0; i < rows.length; i++) rows[i].style.display = (rows[i].getAttribute('data-s').indexOf(t) >= 0) ? '' : 'none';
                };
            })();
        </script>

        <!-- Message on top: scroll it into view automatically; page behind a popup does not scroll -->
        <script type="text/javascript">
            (function () {
                window.addEventListener('load', function () {
                    setTimeout(function () {
                        var m = document.getElementById('<%= pnlMsg.ClientID %>');
                        if (m) m.scrollIntoView({ block: 'start' });
                        document.body.style.overflow = document.querySelector('.modal-overlay') ? 'hidden' : '';
                    }, 80);
                });
            })();
        </script>

        <!-- BULK CITY / VENUE CHANGE POPUP. Page methods HqBulkData / HqBulkMove (AJAX). Only inside one Regional Center. -->
        <style type="text/css">
            .bk-dd { position: relative; margin-bottom: 12px; }
            .bk-btn { width: 100%; text-align: left; padding: 7px 10px; border: 1px solid #8fb0cc; background: #fff; cursor: pointer; font-size: 13px; border-radius: 3px; }
            .bk-btn[disabled] { background: #eee; cursor: not-allowed; color: #888; }
            .bk-list { display: none; position: absolute; left: 0; right: 0; top: 100%; z-index: 100000; background: #fff; border: 1px solid #154a75; max-height: 300px; overflow-y: auto; box-shadow: 0 4px 14px rgba(0,0,0,.3); }
            .bk-row { padding: 6px 10px; border-bottom: 1px solid #e3edf5; cursor: pointer; font-size: 13px; }
            .bk-row:hover { background: #e8f1f9; }
            .bk-row small { display: block; color: #5c7690; font-size: 11px; }
            .bk-g { color: #1b5e20; font-weight: bold; }
            .bk-r { color: #b71c1c; font-weight: bold; }
            .bk-hd { background: #154a75; color: #fff; padding: 4px 10px; font-size: 12px; position: sticky; top: 0; }
            #bkFly { display: none; position: fixed; z-index: 100001; background: #fff; border: 1px solid #154a75; box-shadow: 0 4px 14px rgba(0,0,0,.35); min-width: 320px; max-width: 440px; max-height: 70vh; overflow-y: auto; font-size: 12.5px; }
            #bkFly .bk-v { padding: 6px 10px; border-bottom: 1px solid #e3edf5; }
            #bkFly .bk-v.pick { cursor: pointer; }
            #bkFly .bk-v.pick:hover { background: #e8f1f9; }
            #bkFly .bk-v.off { color: #888; }
            .bk-lbl { font-weight: bold; display: block; margin-bottom: 4px; }
            #bkInfo { border: 1px solid #b9d3e8; background: #f4f9fd; padding: 8px 10px; font-size: 12.5px; margin-bottom: 12px; min-height: 40px; }
        </style>
        <div id="hqBulkBox" style="display:none;position:fixed;top:0;left:0;right:0;bottom:0;z-index:99999;background:rgba(0,0,0,.55);padding:20px;overflow:auto;">
            <div style="background:#fff;max-width:640px;margin:30px auto;border-radius:4px;border:1px solid #154a75;box-shadow:0 6px 24px rgba(0,0,0,.35);">
                <div style="background:#154a75;color:#fff;padding:12px 16px;display:flex;justify-content:space-between;align-items:center;">
                    <b style="font-size:16px;">Bulk City Change</b>
                    <input type="button" value="Close" onclick="hqBulkClose();" />
                </div>
                <div style="padding:16px;">
                    <div style="font-size:12px;color:#5c7690;margin-bottom:10px;">
                        Exam cycle enabled by HQ. Students move only inside ONE Regional Center. All students of the source city move to the destination city.
                         A PDF of the shifted students downloads automatically.
                    </div>
                    <div style="margin-bottom:12px;">
                        <label style="margin-right:18px;"><input type="radio" name="bkMode" value="city" checked="checked" onclick="hqBulkMode('city');" /> <b>City to city change</b></label>
                      <%--  <label><input type="radio" name="bkMode" value="venue" onclick="hqBulkMode('venue');" /> <b>Venue to venue change</b></label>--%>
                    </div>
                    <span class="bk-lbl" id="bkSrcLbl">Source city</span>
                    <div class="bk-dd">
                        <button type="button" class="bk-btn" id="bkSrcBtn" onclick="hqBulkToggle('src');">Loading...</button>
                        <div class="bk-list" id="bkSrcList"></div>
                    </div>
                    <span class="bk-lbl" id="bkDstLbl">Destination city (same Regional Center only)</span>
                    <div class="bk-dd">
                        <button type="button" class="bk-btn" id="bkDstBtn" onclick="hqBulkToggle('dst');" disabled="disabled">Select the source first</button>
                        <div class="bk-list" id="bkDstList"></div>
                    </div>
                    <div id="bkInfo"></div>
                    <div id="hqBulkNote" style="min-height:20px;font-weight:bold;margin-bottom:12px;"></div>
                    <input type="button" id="hqBulkGo" value="Move" onclick="hqBulkMove();" disabled="disabled" style="background:#2e7d32;color:#fff;border:1px solid #1b5e20;padding:8px 22px;border-radius:3px;font-weight:bold;cursor:pointer;" />
                </div>
            </div>
        </div>
        <div id="bkFly"></div>
        <script type="text/javascript">
            (function () {
                var TOK = '<%= CcToken() %>';
                var busy = false, MODE = 'city', D = null, flyT = null;
                var SEL = { src: null, dst: null };            // { city: 'LKO', ven: '' | venue code }
                var CITY = {}, VBC = {}, VEN = {}, MM = {};
                function el(i) { return document.getElementById(i); }
                function esc(s) { return String(s == null ? '' : s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }
                function split(s) { return s ? String(s).split('|') : []; }
                function lvn(k) { return k === 'A14' ? 'A (1-4)' : (k === 'A510' ? 'A (5-10)' : k); }
                function lvs(a) { var o = []; for (var i = 0; i < a.length; i++) o.push(lvn(a[i])); return o.join(', '); }
                function post(method, data, done) {
                    var x = new XMLHttpRequest();
                    x.open('POST', location.pathname + '/' + method, true);
                    x.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
                    x.onreadystatechange = function () {
                        if (x.readyState != 4) return;
                        var r = null; try { r = JSON.parse(x.responseText); } catch (e) { }
                        if (x.status == 200 && r && r.d) { done(r.d); }
                        else { done({ Ok: false, Msg: 'The server could not be reached. Nothing was changed - please try again.' }); }
                    };
                    x.send(JSON.stringify(data));
                }
                function note(t, ok) { var n = el('hqBulkNote'); n.textContent = t; n.style.color = ok ? '#1b5e20' : '#b71c1c'; }

                // ---------- data ----------
                function index(d) {
                    CITY = {}; VBC = {}; VEN = {}; MM = {}; var i;
                    for (i = 0; i < d.Cities.length; i++) CITY[d.Cities[i].C] = d.Cities[i];
                    for (i = 0; i < d.Vens.length; i++) { var v = d.Vens[i]; (VBC[v.C] = VBC[v.C] || []).push(v); if (v.K) VEN[v.K] = v; }
                    for (i = 0; i < d.Mods.length; i++) {
                        var m = d.Mods[i], a = (MM[m.C] = MM[m.C] || {}), b = (a[m.K] = a[m.K] || {}), c = (b[m.V] = b[m.V] || {});
                        c[m.M] = (c[m.M] || 0) + m.N;
                    }
                }
                // module wise counts of one level: ven '*' = the whole city, '' = not yet in a venue, else one venue code
                function agg(city, ven, lvl) {
                    var out = {}, a = MM[city], k, m;
                    if (!a) return out;
                    for (k in a) { if (ven !== '*' && k !== ven) continue; var l = a[k][lvl]; if (!l) continue; for (m in l) out[m] = (out[m] || 0) + l[m]; }
                    return out;
                }
                function levelsOf(city, ven) {
                    var a = MM[city], o = [], seen = {}, k, l;
                    if (!a) return o;
                    for (k in a) { if (ven !== '*' && k !== ven) continue; for (l in a[k]) if (!seen[l]) { seen[l] = 1; o.push(l); } }
                    return o.sort();
                }
                function mx(o) { var r = 0, k; for (k in o) if (o[k] > r) r = o[k]; return r; }
                function plus(a, b) { var o = {}, k; for (k in a) o[k] = a[k]; for (k in b) o[k] = (o[k] || 0) + b[k]; return o; }
                function holds(v, l) { return split(v.L).indexOf(l) >= 0; }

                // the students that would move: { level: {module: n} }
                function moving() {
                    var s = SEL.src; if (!s) return null;
                    var key = MODE === 'city' ? '*' : s.ven, lv = levelsOf(s.city, key), mv = {};
                    for (var i = 0; i < lv.length; i++) mv[lv[i]] = agg(s.city, key, lv[i]);
                    return mv;
                }
                function movingCount() {
                    var s = SEL.src; if (!s) return 0;
                    return MODE === 'city' ? CITY[s.city].St : VEN[s.ven].St;
                }
                // destination CITY (city to city): per level capacity of its venues - busiest module after the move
                function evalCity(dc, mv) {
                    var r = { miss: [], short: 0, lines: [] }, vs = VBC[dc] || [], l, i;
                    for (l in mv) {
                        var cap = 0, held = false;
                        for (i = 0; i < vs.length; i++) if (holds(vs[i], l)) { held = true; cap += vs[i].Cap; }
                        if (!held) { r.miss.push(l); continue; }
                        var left = cap - mx(plus(agg(dc, '*', l), mv[l]));
                        r.lines.push({ l: l, left: left }); if (left < 0) r.short += -left;
                    }
                    r.ok = r.miss.length === 0 && r.short === 0;
                    return r;
                }
                // one VENUE
                function evalVen(v, mv) {
                    var r = { miss: [], short: 0, lines: [] }, l;
                    for (l in mv) {
                        if (!holds(v, l)) { r.miss.push(l); continue; }
                        var left = v.Cap - mx(plus(v.K ? agg(v.C, v.K, l) : {}, mv[l]));
                        r.lines.push({ l: l, left: left }); if (left < 0) r.short += -left;
                    }
                    r.ok = r.miss.length === 0 && r.short === 0;
                    return r;
                }
                function statusHtml(r) {
                    var p = [], i;
                    if (r.miss.length) p.push('<span class="bk-r">level ' + esc(lvs(r.miss)) + ' not held</span>');
                    for (i = 0; i < r.lines.length; i++) {
                        var L = r.lines[i];
                        p.push(L.left >= 0 ? '<span class="bk-g">' + esc(lvn(L.l)) + ': ' + L.left + ' seats left</span>'
                                           : '<span class="bk-r">' + esc(lvn(L.l)) + ': short by ' + (-L.left) + '</span>');
                    }
                    return p.join(' &middot; ');
                }

                // ---------- lists ----------
                function cityRowHtml(side, c, st) {
                    var lv = split(c.SL), h = '<div class="bk-row" data-side="' + side + '" data-c="' + esc(c.C) + '">';
                    h += '<b>' + esc(c.N) + '</b> (' + esc(c.C) + ')';
                    if (MODE === 'city') return h + ' &ndash; ' + c.St + ' students</div>';
                    if (side === 'src') {
                        h += ' &ndash; ' + c.St + ' students' + (c.St !== c.Un ? ' (' + c.Un + ' without venue)' : '');
                        h += '<small>Levels of the students: ' + esc(lvs(lv)) + '</small>';
                    } else {
                        h += '<small>Venues hold: ' + esc(lvs(split(c.VL))) + '</small>';
                        if (st) h += '<small>' + statusHtml(st) + '</small>';
                    }
                    return h + '</div>';
                }
                function sortCities(a) { a.sort(function (x, y) { return (x.N || x.C).localeCompare(y.N || y.C); }); return a; }
                function renderList(side) {
                    var box = el(side === 'src' ? 'bkSrcList' : 'bkDstList'), h = '', i, c, arr = [];
                    if (!D) { box.innerHTML = ''; return; }
                    if (side === 'src') {
                        for (i = 0; i < D.Cities.length; i++) if (D.Cities[i].St > 0) arr.push(D.Cities[i]);
                        sortCities(arr);
                        h = '<div class="bk-hd">Cities with students (' + arr.length + ')</div>';
                        for (i = 0; i < arr.length; i++) h += cityRowHtml('src', arr[i], null);
                    } else {
                        var sc = CITY[SEL.src.city], mv = moving();
                        for (i = 0; i < D.Cities.length; i++) {
                            c = D.Cities[i];
                            if (c.RcId !== sc.RcId) continue;
                            if (MODE === 'city' && c.C === sc.C) continue;
                            arr.push(c);
                        }
                        sortCities(arr);
                        h = '<div class="bk-hd">Cities of RC ' + esc(sc.R) + ' (' + arr.length + ')</div>';
                        for (i = 0; i < arr.length; i++) {
                            c = arr[i];
                            var st;
                            if (MODE === 'city') st = evalCity(c.C, mv);
                            else {
                                var vs = VBC[c.C] || [], anyOk = false, j; st = { miss: [], short: 0, lines: [], ok: false };
                                for (j = 0; j < vs.length; j++) if (vs[j].K && !(vs[j].K === SEL.src.ven) && evalVen(vs[j], mv).ok) { anyOk = true; break; }
                                st.ok = anyOk; st.txt = anyOk ? 'a venue here has seats' : 'no venue here can take them';
                            }
                            var row = cityRowHtml('dst', c, MODE === 'city' ? st : null);
                            if (MODE === 'venue') row = row.replace('</div>', '<small>' + (st.ok ? '<span class="bk-g">' : '<span class="bk-r">') + esc(st.txt) + '</span></small></div>');
                            if (MODE === 'venue') row = row.replace('class="bk-row"', 'class="bk-row" style="border-left:5px solid ' + (st.ok ? '#2e7d32' : '#c62828') + ';"');
                            h += row;
                        }
                        if (!arr.length) h += '<div class="bk-row">No other city in this Regional Center.</div>';
                    }
                    box.innerHTML = h;
                }

                // ---------- flyout (venues of the hovered city) ----------
                function flyHtml(side, code) {
                    var c = CITY[code], vs = VBC[code] || [], mv = side === 'dst' ? moving() : null, h = '', i;
                    h += '<div class="bk-hd">' + esc(c.N) + ' - venues' + (MODE === 'venue' ? ' (click a venue)' : '') + '</div>';
                    if (!vs.length) return h + '<div class="bk-v off">No venue with a level is created in this city yet.</div>';
                    for (i = 0; i < vs.length; i++) {
                        var v = vs[i], pick = false, st = null, cls = 'bk-v';
                        h += '';
                        if (side === 'dst') {
                            st = evalVen(v, mv);
                            pick = MODE === 'venue' && !!v.K && v.K !== SEL.src.ven;
                        } else {
                            pick = MODE === 'venue' && !!v.K && v.St > 0;
                        }
                        if (pick) cls += ' pick'; else if (MODE === 'venue') cls += ' off';
                        h += '<div class="' + cls + '"' + (pick ? ' data-k="' + esc(v.K) + '" data-c="' + esc(v.C) + '"' : '') + '>';
                        h += '<b>' + esc(v.N) + '</b> [' + esc(v.K || 'no venue code') + ']' + (v.P ? ' &middot; ' + esc(v.P) : '');
                        h += '<br />Capacity <b>' + v.Cap + '</b> &middot; students ' + v.St + ' &middot; levels: ' + esc(lvs(split(v.L)));
                        if (st) h += '<br />' + (st.ok ? '<span class="bk-g">Fits: </span>' : '<span class="bk-r">Does not fit: </span>') + statusHtml(st);
                        h += '</div>';
                    }
                    return h;
                }
                function showFly(side, code, row) {
                    if (MODE === 'city') return;   // city to city: no hover sub menu
                    clearTimeout(flyT);
                    var f = el('bkFly'); f.innerHTML = flyHtml(side, code); f.setAttribute('data-side', side); f.style.display = 'block';
                    var r = row.getBoundingClientRect(), left = r.right + 2, top = r.top;
                    if (left + f.offsetWidth > window.innerWidth) left = Math.max(4, r.left - f.offsetWidth - 2);
                    if (top + f.offsetHeight > window.innerHeight) top = Math.max(4, window.innerHeight - f.offsetHeight - 4);
                    f.style.left = left + 'px'; f.style.top = top + 'px';
                }
                function hideFly() { clearTimeout(flyT); flyT = setTimeout(function () { el('bkFly').style.display = 'none'; }, 250); }
                function closeLists() { el('bkSrcList').style.display = 'none'; el('bkDstList').style.display = 'none'; el('bkFly').style.display = 'none'; }

                function wire(side) {
                    var box = el(side === 'src' ? 'bkSrcList' : 'bkDstList');
                    box.onmouseover = function (e) { var r = e.target.closest ? e.target.closest('.bk-row') : null; if (r && r.getAttribute('data-c')) showFly(side, r.getAttribute('data-c'), r); };
                    box.onmouseout = hideFly;
                    box.onclick = function (e) {
                        var r = e.target.closest ? e.target.closest('.bk-row') : null;
                        if (!r || !r.getAttribute('data-c')) return;
                        if (MODE === 'city') pick(side, { city: r.getAttribute('data-c'), ven: '' });
                        else showFly(side, r.getAttribute('data-c'), r);          // venue mode: the venue is chosen in the flyout
                    };
                }
                var fly = null;
                function wireFly() {
                    fly = el('bkFly');
                    fly.onmouseover = function () { clearTimeout(flyT); };
                    fly.onmouseout = hideFly;
                    fly.onclick = function (e) {
                        var v = e.target.closest ? e.target.closest('.bk-v.pick') : null;
                        if (!v) return;
                        pick(fly.getAttribute('data-side'), { city: v.getAttribute('data-c'), ven: v.getAttribute('data-k') });
                    };
                }

                // ---------- selection ----------
                function label(side) {
                    var s = SEL[side]; if (!s) return side === 'src' ? 'Select source' : 'Select destination';
                    var c = CITY[s.city];
                    if (MODE === 'city') return c.N + ' (' + c.C + ')' + ' - ' + c.St + ' students';
                    var v = VEN[s.ven];
                    return v.N + ' [' + v.K + '] - ' + c.N + (side === 'src' ? ' - ' + v.St + ' students' : '');
                }
                function pick(side, sel) {
                    SEL[side] = sel;
                    if (side === 'src') SEL.dst = null;
                    closeLists(); refresh();
                }
                function refresh() {
                    el('bkSrcBtn').textContent = label('src');
                    var dbtn = el('bkDstBtn');
                    dbtn.disabled = !SEL.src;
                    dbtn.textContent = SEL.src ? label('dst') : 'Select the source first';
                    var info = el('bkInfo'), go = el('hqBulkGo'), h = '', ok = false;
                    if (!SEL.src) { info.innerHTML = 'Select the source.'; }
                    else {
                        var s = SEL.src, sc = CITY[s.city], mv = moving(), lv = [], l;
                        for (l in mv) lv.push(l);
                        h += '<b>Source:</b> ' + movingCount() + ' student(s) &middot; RC ' + esc(sc.R) + ' &middot; levels: ' + esc(lvs(lv.sort()) || 'none found');
                        if (MODE === 'venue') h += ' &middot; venue capacity ' + VEN[s.ven].Cap;
                        else { var cap = 0, vs = VBC[s.city] || [], i; for (i = 0; i < vs.length; i++) cap += vs[i].Cap; h += ' &middot; city venues capacity (all levels) ' + cap; }
                        if (SEL.dst) {
                            var d = SEL.dst, r = MODE === 'city' ? evalCity(d.city, mv) : evalVen(VEN[d.ven], mv);
                            h += '<br /><b>Destination:</b> ' + statusHtml(r);
                            if (r.miss.length && MODE === 'venue') h += '<br /><span class="bk-r">The destination must hold every level of the students. Move is blocked.</span>';
                            else if (r.miss.length) h += '<br /><span class="bk-r">No venue for some levels. You can still move, you will be asked to confirm.</span>';
                            else if (r.short > 0) h += '<br /><span class="bk-r">Not enough seats. You can still move, you will be asked to confirm.</span>';
                            ok = MODE === 'city' ? movingCount() > 0 : r.miss.length === 0 && lv.length > 0;
                        }
                    }
                    if (MODE === 'city' && SEL.src) {   // only the two student counts; capacity never blocks a move
                        h = '<b>Source:</b> ' + CITY[SEL.src.city].St + ' student(s)';
                        if (SEL.dst) h += '<br /><b>Destination:</b> ' + CITY[SEL.dst.city].St + ' student(s)';
                        ok = !!SEL.dst && CITY[SEL.src.city].St > 0;
                    }
                    info.innerHTML = h;
                    go.disabled = !ok;
                }

                function load(after) {
                    var fail = 'Could not read the cities. Please reload the page and try again.';
                    var x = new XMLHttpRequest();
                    x.open('POST', location.pathname + '?bulkdata=1', true);
                    x.setRequestHeader('X-Tok', TOK);
                    x.onreadystatechange = function () {
                        if (x.readyState != 4) return;
                        var d = null; try { d = JSON.parse(x.responseText); } catch (e) { }
                        if (x.status != 200 || !d || !d.Ok) {
                            note((d && d.Msg) || fail + ' (HTTP ' + x.status + ')', false);
                            return;
                        }
                        D = d; index(d); wire('src'); wire('dst'); wireFly();
                        if (after) after();
                    };
                    x.send();
                }
                window.hqBulkOpen = function () {
                    el('hqBulkBox').style.display = 'block';
                    SEL = { src: null, dst: null }; closeLists();
                    el('bkSrcBtn').textContent = 'Loading...'; el('bkInfo').innerHTML = '';
                    note('Loading cities and venues...', true);
                    load(function () { note('', true); renderList('src'); refresh(); });
                };
                window.hqBulkClose = function () { if (!busy) { closeLists(); el('hqBulkBox').style.display = 'none'; } };
                window.hqBulkMode = function (m) {
                    MODE = m; SEL = { src: null, dst: null }; closeLists();
                    el('bkSrcLbl').textContent = m === 'city' ? 'Source city' : 'Source venue (hover a city, click a venue)';
                    el('bkDstLbl').textContent = m === 'city' ? 'Destination city (same Regional Center only)' : 'Destination venue (same Regional Center only)';
                    if (D) renderList('src');
                    refresh();
                };
                window.hqBulkToggle = function (side) {
                    var box = el(side === 'src' ? 'bkSrcList' : 'bkDstList');
                    var show = box.style.display !== 'block';
                    closeLists();
                    if (show && D) { renderList(side); box.style.display = 'block'; }
                };
                document.addEventListener('click', function (e) {
                    if (e.target && e.target.closest && !e.target.closest('.bk-dd') && !e.target.closest('#bkFly')) closeLists();
                });
                window.hqBulkMove = function () {
                    if (busy || !SEL.src || !SEL.dst) return;
                    var mv = moving(), r = MODE === 'city' ? evalCity(SEL.dst.city, mv) : evalVen(VEN[SEL.dst.ven], mv);
                    if (r.miss.length && MODE === 'venue') { note('The destination does not hold every level of the students.', false); return; }
                    var srcCode = MODE === 'city' ? SEL.src.city : SEL.src.ven, dstCode = MODE === 'city' ? SEL.dst.city : SEL.dst.ven;
                    var msg = 'Move ALL ' + movingCount() + ' student(s) of\n' + label('src') + '\nto\n' + label('dst') + ' ?';
                    if (MODE === 'city') r = { miss: [], short: 0 };
                    if (r.short > 0) msg += '\n\nWARNING: the destination is short of ' + r.short + ' seat(s).';
                    if (r.miss.length) msg += '\n\nWARNING: the destination has no venue for some levels.';
                    msg += '\n\nIf the Regional Center is frozen, it will be unfrozen.';
                    if (!window.confirm(msg)) return;
                    busy = true; el('hqBulkGo').disabled = true; note('Moving students, please wait...', true);
                    post('HqBulkMove', { tok: TOK, mode: MODE, src: srcCode, dst: dstCode }, function (res) {
                        busy = false;
                        if (!res.Ok) { note(res.Msg || 'Nothing was changed.', false); refresh(); return; }
                        note(res.Msg, true);
                        if (res.PdfId) {
                            var f = document.createElement('iframe'); f.style.display = 'none';
                            f.src = location.pathname + '?bulkpdf=' + encodeURIComponent(res.PdfId);
                            document.body.appendChild(f);
                        }
                        SEL = { src: null, dst: null };
                        load(function () { refresh(); });
                    });
                };
            })();
        </script>

    </form>
</body>
</html>
