<%@ Page Language="C#" AutoEventWireup="true"
    MasterPageFile="~/Site.master"
    CodeBehind="vehicle_management.aspx.cs"
    Inherits="car_WebApplication1.vehicle_management" %>

<%@ Register Assembly="System.Web.Extensions" Namespace="System.Web.UI" TagPrefix="asp" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    &nbsp;
    <asp:ScriptManager ID="ScriptManager1" runat="server" EnablePageMethods="true"></asp:ScriptManager>
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0/css/all.min.css" />
    <script src="https://code.jquery.com/jquery-3.6.0.min.js"></script>
    <script src="https://maxcdn.bootstrapcdn.com/bootstrap/4.5.2/js/bootstrap.min.js"></script>
    
    <style>
        .table th, .grid-view th, [id$="gvInsurance"] th, [id$="gvMaintenance"] th, [id$="gvLicense"] th {
            background-color: #a50d25 !important;
            color: white !important;
            font-weight: bold !important;
            padding: 12px !important;
            text-align: center !important;
            border-bottom: 2px solid #a50d25 !important;
        }
        [id$="gvInsurance"] th:hover, [id$="gvMaintenance"] th:hover, [id$="gvLicense"] th:hover {
            background-color: #a50d25 !important;
        }
        .table-striped tbody tr:hover { background-color: rgba(200, 16, 46, 0.05); transition: all 0.3s; }
        .pagination-ys { background: #f8f9fa; padding: 10px; text-align: center; border-radius: 0 0 10px 10px; }
        .pagination-ys a, .pagination-ys span { display: inline-block; padding: 5px 10px; margin: 0 2px; border: 1px solid #dee2e6; border-radius: 4px; text-decoration: none; color: #a50d25; font-weight: bold; transition: all 0.3s; }
        .pagination-ys a:hover { background-color: #a50d25; color: white; border-color: #c8102e; }
        .pagination-ys span { background-color: #a50d25; color: white; border-color: #c8102e; }
        .page-title { font-weight: bold; color: #000; text-align: center; margin-bottom: 30px; }
        .entry-box, .search-box { border: 2px solid #000; border-radius: 14px; padding: 25px; background-color: #fff; margin-bottom: 20px; }
        .result-box { border: 2px solid #000; border-radius: 14px; padding: 25px; margin-top: 20px; background-color: #f9f9f9; }
        .form-label { font-weight: bold; }
        .form-control { text-align: right; }
        .btn-save { background-color: #a50d25; border-color: #c8102e; color: white; font-weight: bold; height: 50px; width: 100%; }
        .btn-save:hover { background-color: #a50d25; }
        .btn-clear, .btn-back { background-color: #6c757d; color: #fff; font-weight: bold; height: 50px; width: 100%; }
        .btn-clear:hover, .btn-back:hover { background-color: #5a6268; }
        .btn-search { background-color: #a50d25; color: #fff; font-weight: bold; height: 50px; width: 100%; }
        .btn-search:hover { background-color: #a50d25; }
        .btn-tab { background-color: transparent; border: none; color: #495057; font-weight: bold; padding: 10px 20px; margin: 0 2px; border-radius: 0; cursor: pointer; }
        .btn-tab.active { color: #a50d25; border-bottom: 3px solid #c8102e; background-color: transparent; }
        .btn-tab:hover { color: #a50d25; }
        .car-number-container { display: flex; align-items: center; gap: 5px; flex-wrap: wrap; background: #f8f9fa; padding: 10px; border-radius: 8px; border: 1px solid #dee2e6; }
        .car-letter-box { width: 55px; }
        .car-number-single-box { width: 100px; }
        .car-letter, .car-number-single { text-align: center; font-size: 18px; font-weight: bold; direction: ltr; }
        .car-letter { background: #fff3f3; border-color: #ce1126; }
        .car-number-single { background: #f0f0f0; border-color: #333; letter-spacing: 2px; }
        .car-number-separator { font-size: 20px; font-weight: bold; color: #ce1126; margin: 0 5px; }
        .car-letter:focus, .car-number-single:focus { outline: none; box-shadow: 0 0 0 3px rgba(206, 17, 38, 0.25); border-color: #ce1126; }
        .car-letter.error, .car-number-single.error { border-color: #dc3545; background-color: #fff8f8; }
        .car-letter.valid, .car-number-single.valid { border-color: #28a745; background-color: #f0fff0; }
        .section-header { background: linear-gradient(90deg, #ce1126, #ffffff); padding: 10px 15px; border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #000; overflow: auto; }
        .info-card { background: white; border-radius: 10px; padding: 15px; margin-bottom: 20px; box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1); }
        .required-field::after { content: " *"; color: #ce1126; font-weight: bold; }
        .info-label { font-size: 13px; color: #666; margin-bottom: 5px; }
        .info-value { font-size: 16px; font-weight: bold; color: #333; }
        .warning-box { background: #fff3cd; border-right: 4px solid #ffc107; padding: 12px; margin-top: 15px; border-radius: 8px; color: #856404; font-weight: bold; }
        .km-display-box { background-color: #e3f2fd; text-align: center; padding: 20px; border-radius: 10px; border: 2px solid #0d6efd; box-shadow: 0 2px 8px rgba(13, 110, 253, 0.2); }
        .km-label { font-size: 16px; color: #666; margin-bottom: 5px; }
        .km-value { font-size: 48px; font-weight: bold; line-height: 1.2; }
        .km-unit { font-size: 18px; opacity: 0.8; }
        .km-date { font-size: 14px; color: #666; margin-top: 5px; }
        .km-icon { font-size: 24px; margin-bottom: 10px; }
        .section-buttons { display: flex; gap: 10px; flex-wrap: wrap; margin-bottom: 20px; }
        .btn-section { background-color: #343a40; color: white; border: none; padding: 10px 20px; border-radius: 8px; font-weight: bold; cursor: pointer; transition: all 0.3s; }
        .btn-section:hover { background-color: #23272b; transform: translateY(-2px); }
        .btn-section.active { background-color: #a50d25; }
        .btn-section i { margin-left: 8px; }
        .section-container { display: none; animation: fadeIn 0.5s; }
        .section-container.active { display: block; }
        @keyframes fadeIn { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: translateY(0); } }
        .badge-count { background-color: #a50d25; color: white; border-radius: 50%; padding: 2px 8px; margin-right: 5px; font-size: 12px; }
        .table { width: 100%; margin-bottom: 1rem; background-color: transparent; border-collapse: collapse; }
        .table th { background-color: #343a40; color: white; padding: 12px; font-weight: bold; text-align: center; }
        .table td { padding: 10px; text-align: center; border-bottom: 1px solid #dee2e6; }
        .table-striped tbody tr:nth-of-type(odd) { background-color: rgba(0, 0, 0, .05); }
        .table-bordered { border: 1px solid #dee2e6; }
        .status-active { color: #28a745; font-weight: bold; }
        .status-expired { color: #dc3545; font-weight: bold; }
        .status-warning { color: #ffc107; font-weight: bold; }
        .cost-column { color: #a50d25; font-weight: bold; }
        .km-column { color: #0d6efd; font-weight: bold; }
        .chassis-valid { border-color: #28a745 !important; background-color: #f0fff0 !important; }
        .chassis-invalid { border-color: #dc3545 !important; background-color: #fff8f8 !important; }
        .validation-message { font-size: 12px; margin-top: 5px; }
        .validation-message.error { color: #dc3545; }
        .validation-message.success { color: #28a745; }
        .btn-sm { padding: 5px 10px; font-size: 12px; margin: 0 2px; border-radius: 4px; cursor: pointer; }
        .btn-info { background-color: #17a2b8; border-color: #17a2b8; color: white; border: none; }
        .btn-info:hover { background-color: #138496; }
        .btn-warning { background-color: #ffc107; border-color: #ffc107; color: #000; border: none; }
        .btn-warning:hover { background-color: #e0a800; }
        .float-left { float: left !important; }
        .modal { z-index: 1050; }
        .modal-backdrop { z-index: 1040; }
        .modal-header .close { padding: 1rem; margin: -1rem -1rem -1rem auto; cursor: pointer; color: white; opacity: 1; background: transparent; border: none; font-size: 28px; }
        .modal-header .close:hover { color: white; opacity: 0.8; }
        .document-card { border: 1px solid #dee2e6; border-radius: 8px; margin-bottom: 10px; transition: all 0.3s; }
        .document-card:hover { box-shadow: 0 2px 8px rgba(0,0,0,0.1); }
        .document-icon { font-size: 40px; color: #a50d25; }
        .document-info { padding: 10px; }
        .doc-type { font-weight: bold; color: #a50d25; }
        .file-name { font-size: 12px; color: #666; }
        .alert-card {
            border: 2px solid #ffc107;
            border-radius: 10px;
            padding: 15px;
            margin-bottom: 20px;
            background-color: #fff3cd;
        }
        .alert-header {
            color: #856404;
            font-weight: bold;
            font-size: 18px;
            margin-bottom: 10px;
        }
        .alert-item {
            background-color: white;
            border-right: 4px solid #dc3545;
            padding: 15px;
            margin-bottom: 15px;
            border-radius: 5px;
            transition: all 0.3s ease;
        }
        .alert-item-warning {
            border-right-color: #ffc107;
            background-color: #fffbf0;
        }
        .alert-item-success {
            border-right-color: #28a745;
            background-color: #f0fff4;
        }
        .badge-danger {
            background-color: #dc3545;
            color: white;
            padding: 5px 10px;
            border-radius: 5px;
            font-size: 12px;
        }
        .badge-warning {
            background-color: #ffc107;
            color: #212529;
            padding: 5px 10px;
            border-radius: 5px;
            font-size: 12px;
        }
        .badge-success {
            background-color: #28a745;
            color: white;
            padding: 5px 10px;
            border-radius: 5px;
            font-size: 12px;
        }
        .alert-message-text {
            background-color: #fff3cd;
            border-radius: 5px;
            padding: 8px 12px;
            color: #856404;
            font-weight: bold;
            margin: 5px 0;
        }
        /* سجل الصيانة - نفس شكل الجدول في vehicle_maintenance_history.aspx */
        .maint-grid { width: 100%; border-collapse: collapse; margin-top: 20px; background: white; border-radius: 10px; overflow: hidden; box-shadow: 0 0 20px rgba(0,0,0,0.1); }
        .maint-grid th { background-color: #a50d25; color: white; font-weight: bold; padding: 12px; text-align: center; font-size: 14px; }
        .maint-grid td { padding: 12px 8px; vertical-align: middle; border-bottom: 1px solid #dee2e6; text-align: center; }
        .maint-grid tr:hover { background-color: #f5f5f5; }
        .maint-grid .km-column { font-weight: bold; color: #28a745; }
        .maint-grid .cost-column { color: #a50d25; font-weight: bold; }
        .maint-grid .notes-column { max-width: 200px; white-space: normal; word-wrap: break-word; text-align: right; font-size: 13px; color: #666; padding: 8px !important; }
        .maint-grid .notes-column div { max-height: 60px; overflow-y: auto; padding: 5px; background-color: #f9f9f9; border-radius: 4px; border-right: 3px solid #c8102e; }
        .maint-grid .parts-list { max-width: 200px; font-size: 12px; text-align: right; }
        .maint-grid .parts-list li { margin: 2px 0; color: #495057; }
        /* chassis = primary key (read-only look) */
        .chassis-key { direction: ltr; text-align: left; font-weight: bold; letter-spacing: 1px; }
        .chassis-locked { background-color: #e9ecef !important; cursor: not-allowed; }
        .pk-note { font-size: 12px; color: #856404; margin-top: 5px; display: block; }
        @media (max-width: 768px) {
            .car-letter-box { width: 45px; }
            .car-number-single-box { width: 80px; }
            .car-number-separator { font-size: 16px; }
            .km-value { font-size: 32px; }
            .section-buttons { flex-direction: column; }
            .status-active {
                color: #28a745;
                font-weight: bold;
                background-color: #d4edda;
                padding: 3px 8px;
                border-radius: 12px;
                display: inline-block;
            }
            .status-warning {
                color: #ffc107;
                font-weight: bold;
                background-color: #fff3cd;
                padding: 3px 8px;
                border-radius: 12px;
                display: inline-block;
            }
            .status-expired {
                color: #dc3545;
                font-weight: bold;
                background-color: #f8d7da;
                padding: 3px 8px;
                border-radius: 12px;
                display: inline-block;
            }
            .modal { z-index: 1050; }
            .modal-backdrop { z-index: 1040; }
            .modal-header { background-color: #a50d25; color: white; border-radius: 10px 10px 0 0; }
            .modal-header .close { color: white; opacity: 1; }
            .modal-header .close:hover { color: white; opacity: 0.8; }
            .detail-row { margin-bottom: 15px; border-bottom: 1px solid #eee; padding-bottom: 10px; }
            .detail-label { font-weight: bold; color: #a50d25; font-size: 14px; margin-bottom: 5px; }
            .detail-value { font-size: 16px; color: #333; }
            .insurance-status-active { color: #28a745; font-weight: bold; background-color: #d4edda; padding: 5px 10px; border-radius: 20px; display: inline-block; }
            .insurance-status-expired { color: #dc3545; font-weight: bold; background-color: #f8d7da; padding: 5px 10px; border-radius: 20px; display: inline-block; }
            .insurance-status-warning { color: #ffc107; font-weight: bold; background-color: #fff3cd; padding: 5px 10px; border-radius: 20px; display: inline-block; }
            .status-active { background-color: #d4edda; color: #155724; border: 1px solid #c3e6cb; }
            .status-expired { background-color: #f8d7da; color: #721c24; border: 1px solid #f5c6cb; }
            .status-warning { background-color: #fff3cd; color: #856404; border: 1px solid #ffeeba; }
        }

        /* ===== تبويبات الترخيص / التأمين / الصيانة داخل قسم التعديل (scoped under .vfm) ===== */
.vfm .page-title{font-weight:bold;color:#000;text-align:center;margin-bottom:30px;font-size:32px}
.vfm .main-box{border:2px solid #000;border-radius:14px;padding:30px;background-color:#fff;margin-bottom:20px}
.vfm .section-header{background:linear-gradient(90deg,#ce1126,#ffffff);padding:12px 18px;border-radius:8px;margin-bottom:20px;font-weight:bold;color:#000;overflow:auto;font-size:18px}
.vfm .form-label{font-weight:bold;font-size:15px;margin-bottom:6px}
.vfm .required-field::after{content:" *";color:#ce1126;font-weight:bold}
.vfm .btn-save{background-color:#a50d25;border-color:#c8102e;color:white;font-weight:bold;height:52px;width:100%;font-size:17px}
.vfm .btn-save:hover{background-color:#a50d25}
.vfm .btn-back{background-color:#6c757d;color:#fff;font-weight:bold;height:52px;width:100%;font-size:17px}
.vfm .btn-back:hover{background-color:#5a6268}
.vfm .btn-renew{background-color:#28a745;border-color:#28a745;color:white;font-weight:bold;height:42px;padding:0 25px;font-size:15px}
.vfm .btn-renew:hover{background-color:#218838}
.vfm .btn-sm{padding:6px 12px;font-size:13px;margin:0 2px;border-radius:4px;cursor:pointer;border:none}
.vfm .btn-info{background-color:#17a2b8;color:white}
.vfm .btn-info:hover{background-color:#138496}
.vfm .btn-danger{background-color:#dc3545;color:white}
.vfm .btn-danger:hover{background-color:#c82333}
.vfm .btn-overhaul{background-color:#ff9800;border-color:#ff9800;color:white;font-weight:bold;height:48px;font-size:15px}
.vfm .btn-overhaul:hover{background-color:#e68900;color:white}
.vfm .btn-clear-overhaul{background-color:#6c757d;border-color:#6c757d;color:white;font-weight:bold;height:48px;font-size:15px}
.vfm .btn-clear-overhaul:hover{background-color:#5a6268;color:white}
.vfm .btn-add-part{background-color:#28a745;border-color:#28a745;color:white;font-weight:bold;margin-top:10px;height:40px;font-size:14px;padding:0 20px}
.vfm .btn-add-part:hover{background-color:#218838}
.vfm .car-info-card{background:#808080;color:white;border-radius:10px;padding:18px;margin-bottom:20px}
.vfm .car-number-display{font-size:32px;font-weight:bold;text-align:center;letter-spacing:2px}
.vfm .chassis-display{font-size:16px;text-align:center;margin-top:6px;direction:ltr;letter-spacing:1px}
.vfm .current-license-card{background:linear-gradient(135deg,#667eea 0%,#764ba2 100%);color:white;border-radius:10px;padding:25px;margin-bottom:20px;box-shadow:0 4px 15px rgba(0,0,0,0.1)}
.vfm .current-license-label{font-size:14px;opacity:0.9;margin-bottom:5px}
.vfm .current-license-value{font-size:20px;font-weight:bold}
.vfm .nav-tabs-custom{border-bottom:2px solid #dee2e6;margin-bottom:20px;display:flex;flex-wrap:wrap;gap:2px}
.vfm .nav-tabs-custom .nav-item{margin-bottom:-2px}
.vfm .nav-tabs-custom .nav-link{background:transparent;border:none;color:#495057;font-weight:bold;padding:12px 24px;border-radius:0;cursor:pointer;transition:all 0.3s;position:relative;font-size:16px}
.vfm .nav-tabs-custom .nav-link:hover{color:#a50d25;background:#f8f9fa}
.vfm .nav-tabs-custom .nav-link.active{color:#a50d25;border-bottom:3px solid #c8102e;background:transparent}
.vfm .nav-tabs-custom .nav-link .badge-count{background-color:#a50d25;color:white;border-radius:50%;padding:2px 8px;margin-right:5px;font-size:12px}
.vfm .tab-content{padding:15px 0}
.vfm .tab-pane{display:none;animation:fadeIn 0.4s}
.vfm .tab-pane.active{display:block}
@keyframes fadeIn{from{opacity:0;transform:translateY(10px)}to{opacity:1;transform:translateY(0)}}
.vfm .grid-view{width:100%;border-collapse:collapse;background:white;border-radius:10px;overflow:hidden;box-shadow:0 0 20px rgba(0,0,0,0.1)}
.vfm .grid-view th{background-color:#a50d25;color:white;font-weight:bold;padding:14px;text-align:center;font-size:14px}
.vfm .grid-view td{padding:12px;border-bottom:1px solid #dee2e6;text-align:center;font-size:14px}
.vfm .grid-view tr:hover{background-color:#f5f5f5}
.vfm .grid-view .cost-column{color:#a50d25;font-weight:bold}
.vfm .grid-view .km-column{color:#28a745;font-weight:bold}
.vfm .pagination-ys{background:#f8f9fa;padding:10px;text-align:center;border-radius:0 0 10px 10px}
.vfm .pagination-ys a,.vfm .pagination-ys span{display:inline-block;padding:5px 10px;margin:0 2px;border:1px solid #dee2e6;border-radius:4px;text-decoration:none;color:#a50d25;font-weight:bold}
.vfm .pagination-ys a:hover{background-color:#a50d25;color:white}
.vfm .pagination-ys span{background-color:#a50d25;color:white}
.vfm .status-active{color:#28a745;font-weight:bold;background:#d4edda;padding:4px 12px;border-radius:12px;display:inline-block;font-size:13px}
.vfm .status-expired{color:#dc3545;font-weight:bold;background:#f8d7da;padding:4px 12px;border-radius:12px;display:inline-block;font-size:13px}
.vfm .status-warning{color:#ffc107;font-weight:bold;background:#fff3cd;padding:4px 12px;border-radius:12px;display:inline-block;font-size:13px}
.vfm .engine-overhaul-card{background:linear-gradient(135deg,#fff8e1 0%,#ffe0b2 100%);border:2px solid #ff9800 !important;border-radius:10px;padding:25px;margin-bottom:20px}
.vfm .overhaul-status{padding:12px;border-radius:8px;font-weight:bold;text-align:center;font-size:17px}
.vfm .overhaul-warning{background-color:#ffebee;border:1px solid #f44336}
.vfm .overhaul-good{background-color:#e8f5e9;border:1px solid #4caf50}
.vfm .overhaul-warning-text{color:#f44336;font-weight:bold}
.vfm .overhaul-info-text{color:#ff9800;font-weight:bold}
.vfm .overhaul-success-text{color:#4caf50;font-weight:bold}
.vfm .insurance-info-card{background:#e8f4f8;border-right:4px solid #17a2b8;padding:18px;margin-top:15px;border-radius:8px}
.vfm .insurance-label{font-size:13px;color:#666;margin-bottom:3px}
.vfm .insurance-value{font-size:15px;font-weight:bold;color:#333}
.vfm .current-odometer{background-color:#e8f5e9;border:2px solid #28a745;border-radius:10px;padding:18px;margin-bottom:20px;text-align:center}
.vfm .current-odometer-label{font-size:18px;color:#28a745;font-weight:bold}
.vfm .current-odometer-value{font-size:32px;font-weight:bold;color:#28a745}
.vfm .statistics-card{background-color:#f8f9fa;border-radius:10px;padding:18px;text-align:center;box-shadow:0 2px 4px rgba(0,0,0,0.1);margin-bottom:15px}
.vfm .statistics-value{font-size:28px;font-weight:bold;color:#c8102e}
.vfm .statistics-card h5{font-size:17px;margin-bottom:10px}
.vfm .alert-warning-custom{background-color:#fff3cd;border-color:#ffc107;color:#856404;padding:15px;border-radius:8px;margin-bottom:20px;text-align:center;font-size:16px}
.vfm .parts-container{border:1px solid #dee2e6;border-radius:8px;padding:18px;margin-top:10px;background-color:#f8f9fa}
.vfm .part-row{margin-bottom:10px;display:flex;gap:10px;align-items:center}
.vfm .modal-custom{display:none;position:fixed;top:0;left:0;width:100%;height:100%;background:rgba(0,0,0,0.6);z-index:10000;direction:rtl}
.vfm .modal-custom .modal-content{position:absolute;top:50%;left:50%;transform:translate(-50%,-50%);width:85%;max-width:850px;background:white;border-radius:12px;box-shadow:0 5px 25px rgba(0,0,0,0.3)}
.vfm .modal-custom .modal-header{background:#a50d25;color:white;padding:18px 25px;border-radius:12px 12px 0 0;display:flex;justify-content:space-between;align-items:center;font-size:18px}
.vfm .modal-custom .modal-header .close{background:none;border:none;color:white;font-size:32px;cursor:pointer}
.vfm .modal-custom .modal-body{padding:25px;max-height:450px;overflow-y:auto;font-size:16px}
.vfm .modal-custom .modal-footer{padding:15px 25px;border-top:1px solid #ddd;text-align:left}
.vfm .modal-custom .modal-footer .btn-secondary{background:#6c757d;color:white;border:none;padding:10px 25px;border-radius:5px;cursor:pointer;font-size:15px}
.vfm .form-control{font-size:15px;padding:10px 14px;height:42px}
.vfm .form-control[type="date"]{height:42px}
.vfm textarea.form-control{height:auto;min-height:70px}
.vfm select.form-control{height:42px;padding:8px 12px}
.vfm .alert{font-size:16px;padding:15px 20px}
.vfm .float-left{float:left !important}
@media (max-width:768px){
.vfm .main-box{padding:15px !important}
.vfm .current-license-value{font-size:16px !important}
.vfm .car-number-display{font-size:22px !important}
.vfm .grid-view th,.vfm .grid-view td{font-size:12px !important;padding:8px !important}
.vfm .nav-tabs-custom .nav-link{font-size:14px !important;padding:10px 15px !important}
.vfm .modal-custom .modal-content{width:95%;max-width:95%}
.vfm .btn-save,.vfm .btn-back{height:46px !important;font-size:15px !important}
.vfm .section-header{font-size:15px !important;padding:10px 14px !important}
.vfm .form-control{font-size:14px !important;height:38px !important;padding:8px 12px !important}
.vfm .current-odometer-value{font-size:26px !important}
.vfm .statistics-value{font-size:22px !important}
}
@media (min-width:769px) and (max-width:1024px){
.vfm .main-box{padding:25px}
}
    </style>

    <div class="container mt-4" dir="rtl">
        <div class="text-center mb-4">
            <h2 class="page-title">إدارة المركبات</h2>
        </div>

        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

        <div class="text-center mb-4" style="border-bottom: 2px solid #dee2e6;">
            <asp:Button ID="btnTabEntry" runat="server" Text="إدخال سيارة جديدة" CssClass="btn-tab active" OnClick="BtnTabEntry_Click" CausesValidation="false" />
            <asp:Button ID="btnTabSearch" runat="server" Text="استعلام عن بيانات سيارة" CssClass="btn-tab" OnClick="BtnTabSearch_Click" CausesValidation="false" />
            <asp:Button ID="btnTabEdit" runat="server" Text="تعديل بيانات السيارة" CssClass="btn-tab" OnClick="BtnTabEdit_Click" CausesValidation="false" />
        </div>

        <asp:MultiView ID="MainMultiView" runat="server" ActiveViewIndex="0">

            <!-- ENTRY VIEW -->
            <asp:View ID="viewEntry" runat="server">
                <div class="entry-box">

                    <div class="section-header">
                        <i class="fas fa-car"></i> رقم السيارة <span class="required-field"></span>
                    </div>
                    <div class="info-card">
                        <div class="row align-items-end">
                            <div class="col-md-12">
                                <label class="form-label required-field">رقم السيارة</label>
                                <div class="car-number-container mb-2">
                                    <div class="car-letter-box">
                                        <asp:TextBox ID="txtCarLetter1" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="أ" onkeyup="moveToNext(this, 'txtCarLetter2');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, ''); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox>
                                    </div>
                                    <div class="car-letter-box">
                                        <asp:TextBox ID="txtCarLetter2" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="ب" onkeyup="moveToNext(this, 'txtCarLetter3');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtCarLetter1'); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox>
                                    </div>
                                    <div class="car-letter-box">
                                        <asp:TextBox ID="txtCarLetter3" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="ج" onkeyup="moveToNext(this, 'txtCarNumbers');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtCarLetter2'); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox>
                                    </div>
                                    <span class="car-number-separator">-</span>
                                    <div class="car-number-single-box">
                                        <asp:TextBox ID="txtCarNumbers" runat="server" CssClass="form-control car-number-single" MaxLength="4" placeholder="1234" onkeypress="return isNumber(event);" autocomplete="off"></asp:TextBox>
                                    </div>
                                </div>
                                <small class="text-muted">الصيغة: 1-3 أحرف + 1-4 أرقام</small>
                            </div>
                        </div>
                    </div>

                    <div class="section-header">
                        <i class="fas fa-info-circle"></i> البيانات الأساسية
                    </div>
                    <div class="info-card">
                        <div class="row g-3">
                            <div class="col-md-4">
                                <label class="form-label required-field">نوع السيارة (العلامة التجارية)</label>
                                <asp:UpdatePanel ID="upCarType" runat="server" UpdateMode="Conditional">
                                    <ContentTemplate>
                                        <asp:DropDownList ID="ddlCarType" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="DdlCarType_SelectedIndexChanged">
                                            <asp:ListItem Value="">-- اختر نوع السيارة --</asp:ListItem>
                                        </asp:DropDownList>
                                    </ContentTemplate>
                                </asp:UpdatePanel>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">الموديل</label>
                                <asp:UpdatePanel ID="upCarModel" runat="server" UpdateMode="Conditional">
                                    <ContentTemplate>
                                        <asp:DropDownList ID="ddlCarModel" runat="server" CssClass="form-control">
                                            <asp:ListItem Value="">-- اختر الموديل --</asp:ListItem>
                                        </asp:DropDownList>
                                    </ContentTemplate>
                                    <Triggers>
                                        <asp:AsyncPostBackTrigger ControlID="ddlCarType" EventName="SelectedIndexChanged" />
                                    </Triggers>
                                </asp:UpdatePanel>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">هيكل السيارة</label>
                                <asp:UpdatePanel ID="upCarBody" runat="server" UpdateMode="Conditional">
                                    <ContentTemplate>
                                        <asp:DropDownList ID="ddlCarBody" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="DdlCarBody_SelectedIndexChanged">
                                            <asp:ListItem Value="">-- اختر هيكل السيارة --</asp:ListItem>
                                        </asp:DropDownList>
                                    </ContentTemplate>
                                </asp:UpdatePanel>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">سنة الصنع</label>
                                <asp:UpdatePanel ID="upYear" runat="server" UpdateMode="Conditional">
                                    <ContentTemplate>
                                        <asp:DropDownList ID="ddlYear" runat="server" CssClass="form-control">
                                            <asp:ListItem Value="">-- اختر سنة الصنع --</asp:ListItem>
                                        </asp:DropDownList>
                                    </ContentTemplate>
                                </asp:UpdatePanel>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">حالة السيارة</label>
                                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control">
                                    <asp:ListItem Value="">-- اختر الحالة --</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">نوع الوقود</label>
                                <asp:DropDownList ID="ddlFuelType" runat="server" CssClass="form-control">
                                    <asp:ListItem Value="">-- اختر نوع الوقود --</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">السياره مزوده ب غاز طبيعي</label>
                                <asp:DropDownList ID="ddlNaturalGas" runat="server" CssClass="form-control">
                                    <asp:ListItem Value="">-- اختر --</asp:ListItem>
                                    <asp:ListItem Value="1">نعم</asp:ListItem>
                                    <asp:ListItem Value="0">لا</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">عدد الركاب</label>
                                <asp:TextBox ID="txtPassengers" runat="server" CssClass="form-control" TextMode="Number" min="1"></asp:TextBox>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label required-field">العداد الابتدائي (كم)</label>
                                <asp:TextBox ID="txtInitialKM" runat="server" CssClass="form-control" TextMode="Number" step="0.1" min="0" placeholder="أدخل قراءة العداد الابتدائية"></asp:TextBox>
                                <small class="text-muted">أدخل قراءة العداد عند استلام السيارة</small>
                            </div>
                        </div>
                    </div>

                    <div class="section-header">
                        <i class="fas fa-cogs"></i> البيانات الفنية
                    </div>
                    <div class="info-card">
                        <div class="row g-3">
                            <div class="col-md-6">
                                <label class="form-label required-field">رقم الشاسيه</label>
                                <asp:TextBox ID="txtChassis" runat="server" CssClass="form-control" MaxLength="17" onkeyup="this.value = this.value.toUpperCase(); validateChassisRealTime();" onblur="validateChassisRealTime();" placeholder="مثال: 1HGCM82633A123456"></asp:TextBox>
                                <div id="chassisValidationMessage" class="validation-message"></div>
                            </div>
                            <div class="col-md-6">
                                <label class="form-label required-field">رقم الموتور</label>
                                <asp:TextBox ID="txtMotor" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                    </div>

                    <div class="row mt-4">
                        <div class="col-md-6">
                            <asp:Button ID="btnSave" runat="server" Text="حفظ البيانات" CssClass="btn btn-save" OnClick="BtnSave_Click" OnClientClick="return validateEntryForm();" />
                        </div>
                        <div class="col-md-6">
                            <asp:Button ID="btnClear" runat="server" Text="مسح الحقول" CssClass="btn btn-clear" OnClick="BtnClear_Click" />
                        </div>
                    </div>
                </div>
            </asp:View>

            <!-- SEARCH VIEW -->
            <asp:View ID="viewSearch" runat="server">

                <div class="search-box mb-4">
                    <div class="row align-items-end">

                        <!-- ADMIN: رقم الشاسيه. Hidden by the code-behind for a driver login. -->
                        <div id="colPlateSearch" runat="server" class="col-md-8">
                            <label class="form-label">رقم الشاسيه</label>
                            <asp:TextBox ID="txtSearchChassis" runat="server" CssClass="form-control chassis-key" MaxLength="17" placeholder="اكتب رقم الشاسيه (أو جزءاً منه) للبحث" autocomplete="off" onkeyup="this.value = this.value.toUpperCase();"></asp:TextBox>
                        </div>

                        <!-- DRIVER ONLY: dropdown with the car(s) of this driver -->
                        <div id="colDriverCar" runat="server" class="col-md-8" visible="false">
                            <label class="form-label">السيارة</label>
                            <asp:DropDownList ID="ddlDriverCar" runat="server" CssClass="form-control"></asp:DropDownList>
                        </div>

                        <div class="col-md-4 text-center">
                            <asp:Button ID="btnSearch" runat="server" Text="بحث" CssClass="btn btn-search w-100 mt-3" OnClick="BtnSearch_Click" OnClientClick="return validateSearchForm();" />
                        </div>
                    </div>
                </div>

                <!-- ADMIN: grid of all chassis numbers (before entering one) -->
                <asp:Panel ID="pnlSearchGrid" runat="server">
                <div class="info-card" id="gvSearchChassisCard" runat="server">
                    <div class="section-header"><i class="fas fa-list"></i> أرقام الشاسيه المسجلة في النظام</div>
                    <asp:GridView ID="gvSearchChassis" runat="server" AutoGenerateColumns="False"
                        AllowPaging="True" PageSize="10" DataKeyNames="v_id"
                        OnPageIndexChanging="GvSearchChassis_PageIndexChanging" OnRowCommand="GvSearchChassis_RowCommand"
                        CssClass="table table-bordered table-hover" GridLines="None" Width="100%"
                        EmptyDataText="لا توجد سيارات مسجلة">
                        <Columns>
                            <asp:BoundField DataField="chassis" HeaderText="رقم الشاسيه" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#a50d25" />
                            <asp:TemplateField HeaderText="اختيار">
                                <ItemTemplate>
                                    <asp:LinkButton ID="lnkPick" runat="server" CssClass="btn btn-sm btn-info" CommandName="SelectCar"
                                        CommandArgument='<%# Eval("v_id") %>' CausesValidation="false"><i class="fas fa-hand-pointer"></i> اختيار</asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
                </asp:Panel>

                <div class="result-box" id="resultBox" runat="server" visible="false">
                    <asp:HiddenField ID="hdnVehicleID" runat="server" Value="" />
                    <asp:HiddenField ID="hdnCarNumberId" runat="server" Value="" />
                    <asp:HiddenField ID="hdnCurrentLicenseId" runat="server" Value="0" />

                    <div class="section-header"><i class="fas fa-car"></i> البيانات الأساسية</div>
                    <div class="info-card">
                        <div class="row g-3">
                            <div class="col-md-4">
                                <div class="info-label">رقم السيارة</div>
                                <div class="info-value"><asp:Label ID="lblCarNumber" runat="server" Font-Bold="true" Font-Size="18px"></asp:Label></div>
                            </div>
                            <div class="col-md-4"><label class="form-label">نوع السيارة (العلامة التجارية)</label><asp:TextBox ID="txtType" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">الموديل</label><asp:TextBox ID="txtModel" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">هيكل السيارة</label><asp:TextBox ID="txtCarBody" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">سنة الصنع</label><asp:TextBox ID="txtYear" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">حالة السيارة</label><asp:TextBox ID="txtStatus" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                        </div>
                    </div>

                    <div class="section-header"><i class="fas fa-cogs"></i> البيانات الفنية</div>
                    <div class="info-card">
                        <div class="row g-3">
                            <div class="col-md-6"><label class="form-label">رقم الشاسيه</label><asp:TextBox ID="txtChassisView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-6"><label class="form-label">رقم الموتور</label><asp:TextBox ID="txtMotorView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">نوع الوقود</label><asp:TextBox ID="txtGasView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">السياره مزوده ب غاز طبيعي</label><asp:TextBox ID="txtNaturalGasView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">عدد الركاب</label><asp:TextBox ID="txtPassengersView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">نوع الترخيص</label><asp:TextBox ID="txtLicenseTypeView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                        </div>
                    </div>

                    <div class="section-header"><i class="fas fa-id-card"></i> الترخيص الحالي</div>
                    <div class="info-card">
                        <div class="row g-3">
                            <div class="col-md-3">
                                <label class="form-label">رقم الترخيص</label>
                                <asp:TextBox ID="txtCurrentLicenseNumber" runat="server" CssClass="form-control" ReadOnly="true" />
                            </div>
                            <div class="col-md-3">
                                <label class="form-label">بداية الترخيص</label>
                                <asp:TextBox ID="txtLicenseStartView" runat="server" CssClass="form-control" ReadOnly="true" />
                            </div>
                            <div class="col-md-3">
                                <label class="form-label">نهاية الترخيص</label>
                                <asp:TextBox ID="txtLicenseEndView" runat="server" CssClass="form-control" ReadOnly="true" />
                            </div>
                            <div class="col-md-3">
                                <label class="form-label">وحدة المرور</label>
                                <asp:TextBox ID="txtTrafficUnitView" runat="server" CssClass="form-control" ReadOnly="true" />
                            </div>
                        </div>
                        <div class="warning-box" id="licenseWarning" runat="server" visible="false">
                            <div id="mandatoryInsuranceContainer" style="display: none; margin-top: 15px;"></div>
                            <i class="fas fa-exclamation-triangle"></i>
                            <asp:Label ID="lblLicenseWarning" runat="server"></asp:Label>
                        </div>
                    </div>

                    <!-- ODOMETER INFORMATION CARDS -->
                    <div class="row g-3 mb-3">
                        <div class="col-md-6">
                            <div class="info-card" style="background-color: #e3f2fd; border-right: 4px solid #0d6efd;">
                                <div class="info-label"><i class="fas fa-flag-checkered"></i> العداد الابتدائي (عند الاستلام)</div>
                                <div class="info-value" style="font-size: 24px; color: #0d6efd;">
                                    <asp:Label ID="lblInitialKM" runat="server" Text="0"></asp:Label> <span style="font-size: 14px;">كم</span>
                                </div>
                                <small>أول قراءة عداد مسجلة للسيارة</small>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="info-card" style="background-color: #d1e7dd; border-right: 4px solid #198754;">
                                <div class="info-label"><i class="fas fa-tachometer-alt"></i> العداد الحالي (آخر قراءة)</div>
                                <div class="info-value" style="font-size: 24px; color: #198754;">
                                    <asp:Label ID="lblCurrentKM" runat="server" Text="0"></asp:Label> <span style="font-size: 14px;">كم</span>
                                </div>
                                <small>آخر قراءة عداد مسجلة من أوامر الشغل</small>
                            </div>
                        </div>
                    </div>

                    <!-- Maintenance Alerts Section -->
                    <asp:Panel ID="pnlAlerts" runat="server" Visible="false">
                        <div class="alert-card">
                            <div class="alert-header">
                                <i class="fas fa-exclamation-triangle"></i>
                                تنبيهات الصيانة
                            </div>

                            <asp:Repeater ID="rptAlerts" runat="server" OnItemDataBound="RptAlerts_ItemDataBound">
                                <ItemTemplate>
                                    <div id="alertItem" runat="server" class="alert-item mb-3">
                                        <div class="row mb-2">
                                            <div class="col-md-6">
                                                <strong><i class="fas fa-wrench"></i>
                                                    <asp:Label ID="lblServiceName" runat="server" Font-Size="16px"></asp:Label>
                                                </strong>
                                                <small class="text-muted me-2">
                                                    (<asp:Label ID="lblMaintenanceType" runat="server"></asp:Label>)
                                                </small>
                                            </div>
                                            <div class="col-md-6 text-md-start">
                                                <span id="badgeSpan" runat="server" class="badge">
                                                    <asp:Label ID="lblAlertMessage" runat="server"></asp:Label>
                                                </span>
                                            </div>
                                        </div>

                                        <div class="row mb-2">
                                            <div class="col-12">
                                                <div class="alert-message-text">
                                                    <i class="fas fa-exclamation-triangle"></i>
                                                    <asp:Label ID="lblAlertMessageText" runat="server" Font-Weight="bold"></asp:Label>
                                                </div>
                                            </div>
                                        </div>

                                        <div class="row">
                                            <div class="col-md-6">
                                                <div class="row">
                                                    <div class="col-6">
                                                        <small class="text-muted">
                                                            <i class="fas fa-road"></i> المسافة:
                                                            <asp:Label ID="lblKMInterval" runat="server" CssClass="fw-bold"></asp:Label>
                                                        </small>
                                                    </div>
                                                    <div class="col-6">
                                                        <small class="text-muted">
                                                            <i class="fas fa-clock"></i> الفترة الزمنية:
                                                            <asp:Label ID="lblTimeInterval" runat="server" CssClass="fw-bold"></asp:Label>
                                                        </small>
                                                    </div>
                                                </div>
                                            </div>
                                            <div class="col-md-6">
                                                <div class="row">
                                                    <div class="col-6">
                                                        <small class="text-muted">
                                                            <i class="fas fa-calendar-alt"></i> آخر صيانة:
                                                            <asp:Label ID="lblLastServiceDate" runat="server" CssClass="fw-bold"></asp:Label>
                                                        </small>
                                                    </div>
                                                    <div class="col-6">
                                                        <small class="text-muted">
                                                            <i class="fas fa-hourglass-half"></i> المتبقي:
                                                            <asp:Label ID="lblRemainingDays" runat="server" CssClass="fw-bold"></asp:Label>
                                                        </small>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>

                                        <div class="row mt-2">
                                            <div class="col-md-6">
                                                <small class="text-muted">
                                                    <i class="fas fa-gauge-high"></i> المتبقي في المسافة:
                                                    <asp:Label ID="lblRemainingKM" runat="server" CssClass="fw-bold"></asp:Label>
                                                </small>
                                            </div>
                                            <div class="col-md-6">
                                                <small class="text-info">
                                                    <i class="fas fa-calendar-alt"></i> الصيانة القادمة:
                                                    <asp:Label ID="lblNextDue" runat="server" CssClass="fw-bold"></asp:Label>
                                                </small>
                                            </div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>

                            <asp:Label ID="lblNoAlerts" runat="server"
                                Text="لا توجد تنبيهات للصيانة"
                                CssClass="text-success text-center d-block p-3"
                                Visible="false">
                            </asp:Label>
                        </div>
                    </asp:Panel>

                    <!-- Engine Overhaul Information Section -->
                    <div class="row g-3 mb-3" id="engineOverhaulRow" runat="server" visible="false">
                        <div class="col-md-12">
                            <div class="info-card" style="background: linear-gradient(135deg, #fff8e1 0%, #ffe0b2 100%); border-right: 4px solid #ff9800;">
                                <div class="info-label"><i class="fas fa-oil-can"></i> عمرة الموتور</div>
                                <div class="row mt-2">
                                    <div class="col-md-3">
                                        <div class="info-label" style="font-size: 12px;">تاريخ العمرة</div>
                                        <div class="info-value" style="font-size: 16px; font-weight: bold; color: #ff9800;">
                                            <asp:Label ID="lblEngineOverhaulDate" runat="server" Text="—"></asp:Label>
                                        </div>
                                    </div>
                                    <div class="col-md-3">
                                        <div class="info-label" style="font-size: 12px;">قراءة العداد عند العمرة</div>
                                        <div class="info-value" style="font-size: 16px; font-weight: bold; color: #ff9800;">
                                            <asp:Label ID="lblEngineOverhaulOdometer" runat="server" Text="—"></asp:Label> <span style="font-size: 12px;">كم</span>
                                        </div>
                                    </div>
                                    <div class="col-md-3">
                                        <div class="info-label" style="font-size: 12px;">المسافة منذ العمرة</div>
                                        <div class="info-value" style="font-size: 16px; font-weight: bold; color: #ff9800;">
                                            <asp:Label ID="lblEngineOverhaulDistance" runat="server" Text="—"></asp:Label> <span style="font-size: 12px;">كم</span>
                                        </div>
                                    </div>
                                    <div class="col-md-3">
                                        <div class="info-label" style="font-size: 12px;">تكلفة العمرة</div>
                                        <div class="info-value" style="font-size: 16px; font-weight: bold; color: #ff9800;">
                                            <asp:Label ID="lblEngineOverhaulCost" runat="server" Text="—"></asp:Label> <span style="font-size: 12px;">ج.م</span>
                                        </div>
                                    </div>
                                </div>
                                <div class="row mt-2">
                                    <div class="col-md-12">
                                        <div class="info-label" style="font-size: 12px;">ملاحظات العمرة</div>
                                        <div class="info-value" style="font-size: 14px;">
                                            <asp:Label ID="lblEngineOverhaulNotes" runat="server" Text="—"></asp:Label>
                                        </div>
                                    </div>
                                </div>
                                <div class="row mt-2">
                                    <div class="col-md-12">
                                        <div id="overhaulStatusDiv" runat="server" class="alert" style="padding: 8px; margin-top: 10px; font-size: 13px;">
                                            <asp:Label ID="lblOverhaulStatus" runat="server"></asp:Label>
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>

                    <div class="section-header mt-3"><i class="fas fa-sticky-note"></i> الملاحظات</div>
                    <div class="info-card">
                        <asp:TextBox ID="txtNoteView" runat="server" CssClass="form-control" ReadOnly="true" TextMode="MultiLine" Rows="3" />
                    </div>

                    <div class="section-buttons mt-4">
                        <button type="button" class="btn-section" onclick="showSection('insurance')"><i class="fas fa-shield-alt"></i> التأمين <span class="badge-count" id="insuranceCount">0</span></button>
                        <button type="button" class="btn-section" onclick="showSection('maintenance')"><i class="fas fa-wrench"></i> الصيانة <span class="badge-count" id="maintenanceCount">0</span></button>
                        <button type="button" class="btn-section" onclick="showSection('license')"><i class="fas fa-id-card"></i> سجل التراخيص <span class="badge-count" id="licenseCount">0</span></button>
                    </div>

                    <div id="insuranceSection" class="section-container">
                        <div class="section-header"><i class="fas fa-shield-alt"></i> سجل التأمين</div>
                        <div class="info-card">
                            <asp:UpdatePanel ID="upInsurance" runat="server" UpdateMode="Conditional">
                                <ContentTemplate>
                                    <asp:GridView ID="gvInsurance" runat="server" AutoGenerateColumns="False" 
                                        AllowPaging="True" PageSize="10" OnPageIndexChanging="GvInsurance_PageIndexChanging"
                                        CssClass="table table-bordered table-hover" GridLines="None" Width="100%">
                                        <Columns>
                                            <asp:BoundField DataField="company_name" HeaderText="شركة التأمين" />
                                            <asp:BoundField DataField="insurance_name" HeaderText="نوع التأمين" />
                                            <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                                            <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
                                            <asp:BoundField DataField="cost" HeaderText="التكلفة" DataFormatString="{0:N2}" />
                                            <asp:TemplateField HeaderText="عرض">
                                                <ItemTemplate>
                                                    <asp:LinkButton ID="btnViewInsurance" runat="server" 
                                                        CssClass="btn btn-sm btn-info" 
                                                        OnClick="ViewInsurance_Click"
                                                        CommandArgument='<%# Eval("insurance_id") %>'
                                                        ToolTip="عرض التفاصيل">
                                                        <i class="fas fa-eye"></i> عرض
                                                    </asp:LinkButton>
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                        </Columns>
                                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                                    </asp:GridView>
                                </ContentTemplate>
                            </asp:UpdatePanel>
                        </div>
                    </div>

                    <div id="maintenanceSection" class="section-container">
                        <div class="section-header"><i class="fas fa-wrench"></i> سجل الصيانة</div>
                        <div class="info-card">
                            <asp:UpdatePanel ID="upMaintenance" runat="server" UpdateMode="Conditional">
                                <ContentTemplate>
                                    <asp:GridView ID="gvMaintenance" runat="server" 
                                        CssClass="maint-grid" 
                                        AutoGenerateColumns="False" 
                                        EmptyDataText="لا توجد سجلات صيانة لهذه السيارة"
                                        ShowHeaderWhenEmpty="True"
                                        AllowPaging="True"
                                        PageSize="10"
                                        OnPageIndexChanging="GvMaintenance_PageIndexChanging">
                                        <Columns>
                                            <asp:BoundField DataField="ServiceDate" HeaderText="تاريخ الصيانة" 
                                                DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="False" />
                                            <asp:BoundField DataField="MaintenanceType" HeaderText="نوع الصيانة" />
                                            <asp:TemplateField HeaderText="قطع الغيار">
                                                <ItemTemplate>
                                                    <div class="parts-list">
                                                        <asp:Literal ID="litParts" runat="server" 
                                                            Text='<%# GetMaintenancePartsHtml(Eval("HistoryID")) %>' />
                                                    </div>
                                                </ItemTemplate>
                                                <ItemStyle CssClass="notes-column" />
                                            </asp:TemplateField>
                                            <asp:BoundField DataField="OdometerReading" HeaderText="قراءة العداد (كم)" 
                                                ItemStyle-CssClass="km-column" />
                                            <asp:BoundField DataField="Cost" HeaderText="التكلفة" 
                                                DataFormatString="{0:N2}" ItemStyle-CssClass="cost-column" />
                                            <asp:TemplateField HeaderText="ملاحظات">
                                                <ItemTemplate>
                                                    <div style="max-width: 200px; text-align: right;">
                                                        <%# Eval("Notes") != DBNull.Value && !string.IsNullOrEmpty(Eval("Notes").ToString()) ? Eval("Notes") : "—" %>
                                                    </div>
                                                </ItemTemplate>
                                                <ItemStyle CssClass="notes-column" />
                                            </asp:TemplateField>
                                        </Columns>
                                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                                    </asp:GridView>
                                </ContentTemplate>
                            </asp:UpdatePanel>
                        </div>
                    </div>

                    <div id="licenseSection" class="section-container">
                        <div class="section-header"><i class="fas fa-id-card"></i> سجل التراخيص السابقة</div>
                        <div class="info-card">
                            <asp:UpdatePanel ID="upLicense" runat="server" UpdateMode="Conditional">
                                <ContentTemplate>
                                    <asp:GridView ID="gvLicense" runat="server" 
                                        CssClass="grid-view table table-bordered table-hover" 
                                        AutoGenerateColumns="False" 
                                        EmptyDataText="لا توجد تراخيص سابقة"
                                        ShowHeaderWhenEmpty="True"
                                        AllowPaging="True"
                                        PageSize="5"
                                        OnPageIndexChanging="GvLicense_PageIndexChanging">
                                        <Columns>
                                            <asp:BoundField DataField="license_number" HeaderText="رقم الترخيص" />
                                            <asp:BoundField DataField="license_type" HeaderText="نوع الترخيص" />
                                            <asp:BoundField DataField="issue_date" HeaderText="تاريخ الإصدار" DataFormatString="{0:yyyy-MM-dd}" />
                                            <asp:BoundField DataField="expiry_date" HeaderText="تاريخ الانتهاء" DataFormatString="{0:yyyy-MM-dd}" />
                                            <asp:BoundField DataField="traffic_unit" HeaderText="وحدة المرور" />
                                            <asp:TemplateField HeaderText="الحالة">
                                                <ItemTemplate>
                                                    <asp:Label ID="lblStatus" runat="server" 
                                                        CssClass='<%# Convert.ToDateTime(Eval("expiry_date")) > DateTime.Now ? "status-active" : "status-expired" %>'
                                                        Text='<%# Convert.ToDateTime(Eval("expiry_date")) > DateTime.Now ? "ساري" : "منتهي" %>'>
                                                    </asp:Label>
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                            <asp:TemplateField HeaderText="عرض">
                                                <ItemTemplate>
                                                    <asp:LinkButton ID="btnViewLicense" runat="server" 
                                                        CssClass="btn btn-sm btn-info" 
                                                        OnClick="ViewLicenseDetails_Click"
                                                        CommandArgument='<%# Eval("license_id") %>'
                                                        ToolTip="عرض التفاصيل">
                                                        <i class="fas fa-eye"></i> عرض
                                                    </asp:LinkButton>
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                        </Columns>
                                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                                    </asp:GridView>
                                </ContentTemplate>
                            </asp:UpdatePanel>
                        </div>
                    </div>
                </div> <!-- Close result-box -->
            </asp:View>

            <!-- EDIT VIEW : تعديل بيانات السيارة -->
            <asp:View ID="viewEdit" runat="server">

                <!-- grid of all chassis numbers, then the chassis the user types -->
                <asp:Panel ID="pnlEditFind" runat="server" DefaultButton="btnEditFind" CssClass="search-box mb-4">
                    <div class="row align-items-end">
                        <div class="col-md-8">
                            <label class="form-label">رقم الشاسيه</label>
                            <asp:TextBox ID="txtEditFind" runat="server" CssClass="form-control chassis-key" MaxLength="17" placeholder="اكتب رقم الشاسيه (أو جزءاً منه) للبحث" autocomplete="off" onkeyup="this.value = this.value.toUpperCase();"></asp:TextBox>
                        </div>
                        <div class="col-md-4 text-center">
                            <asp:Button ID="btnEditFind" runat="server" Text="بحث" CssClass="btn btn-search w-100 mt-3" OnClick="BtnEditFind_Click" CausesValidation="false" />
                        </div>
                    </div>
                </asp:Panel>

                <div class="info-card" id="gvEditChassisCard" runat="server">
                    <div class="section-header"><i class="fas fa-list"></i> أرقام الشاسيه المسجلة في النظام</div>
                    <asp:GridView ID="gvEditChassis" runat="server" AutoGenerateColumns="False"
                        AllowPaging="True" PageSize="10" DataKeyNames="v_id"
                        OnPageIndexChanging="GvEditChassis_PageIndexChanging" OnRowCommand="GvEditChassis_RowCommand"
                        CssClass="table table-bordered table-hover" GridLines="None" Width="100%"
                        EmptyDataText="لا توجد سيارات مسجلة">
                        <Columns>
                            <asp:BoundField DataField="chassis" HeaderText="رقم الشاسيه" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#a50d25" />
                            <asp:TemplateField HeaderText="اختيار">
                                <ItemTemplate>
                                    <asp:LinkButton ID="lnkPick" runat="server" CssClass="btn btn-sm btn-info" CommandName="SelectCar"
                                        CommandArgument='<%# Eval("v_id") %>' CausesValidation="false"><i class="fas fa-hand-pointer"></i> اختيار</asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>

                <asp:Panel ID="pnlEditForm" runat="server" Visible="false">

                    <div class="entry-box">
                        <div class="section-header">
                            <i class="fas fa-key"></i> رقم الشاسيه (المفتاح الأساسي - لا يمكن تعديله)
                        </div>
                        <div class="info-card">
                            <div class="row g-3">
                                <div class="col-md-12">
                                    <label class="form-label">رقم الشاسيه</label>
                                    <asp:TextBox ID="txtEditChassis" runat="server" CssClass="form-control chassis-key chassis-locked" ReadOnly="true"></asp:TextBox>
                                    <small class="pk-note"><i class="fas fa-lock"></i> رقم الشاسيه ثابت ولا يمكن تعديله</small>
                                </div>
                            </div>
                        </div>

                        <div class="section-header">
                            <i class="fas fa-edit"></i> تعديل بيانات السيارة
                        </div>
                        <div class="info-card">
                            <div class="row g-3">
                                <div class="col-md-12">
                                    <label class="form-label required-field">رقم السيارة</label>
                                    <div class="car-number-container mb-2">
                                        <div class="car-letter-box">
                                            <asp:TextBox ID="txtEditLetter1" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="أ" onkeyup="moveToNext(this, 'txtEditLetter2');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, ''); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox>
                                        </div>
                                        <div class="car-letter-box">
                                            <asp:TextBox ID="txtEditLetter2" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="ب" onkeyup="moveToNext(this, 'txtEditLetter3');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtEditLetter1'); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox>
                                        </div>
                                        <div class="car-letter-box">
                                            <asp:TextBox ID="txtEditLetter3" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="ج" onkeyup="moveToNext(this, 'txtEditNumbers');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtEditLetter2'); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox>
                                        </div>
                                        <span class="car-number-separator">-</span>
                                        <div class="car-number-single-box">
                                            <asp:TextBox ID="txtEditNumbers" runat="server" CssClass="form-control car-number-single" MaxLength="4" placeholder="1234" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtEditLetter3'); }" onkeypress="return isNumber(event);" autocomplete="off"></asp:TextBox>
                                        </div>
                                    </div>
                                    <small class="text-muted">الصيغة: 1-3 أحرف + 1-4 أرقام</small>
                                </div>

                                <div class="col-md-4">
                                    <label class="form-label required-field">حالة السيارة</label>
                                    <asp:DropDownList ID="ddlEditStatus" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label required-field">نوع الوقود</label>
                                    <asp:DropDownList ID="ddlEditFuelType" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label required-field">السياره مزوده ب غاز طبيعي</label>
                                    <asp:DropDownList ID="ddlEditNaturalGas" runat="server" CssClass="form-control">
                                        <asp:ListItem Value="">-- اختر --</asp:ListItem>
                                        <asp:ListItem Value="1">نعم</asp:ListItem>
                                        <asp:ListItem Value="0">لا</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label required-field">عدد الركاب</label>
                                    <asp:TextBox ID="txtEditPassengers" runat="server" CssClass="form-control" TextMode="Number" min="1"></asp:TextBox>
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label">نوع الترخيص</label>
                                    <asp:DropDownList ID="ddlEditLicenseType" runat="server" CssClass="form-control"></asp:DropDownList>
                                    <small class="text-muted"><asp:Label ID="lblEditLicenseHint" runat="server"></asp:Label></small>
                                </div>
                            </div>
                        </div>

                        <div class="row mt-4">
                            <div class="col-md-6">
                                <asp:Button ID="btnSaveEdit" runat="server" Text="حفظ التعديلات" CssClass="btn btn-save" OnClick="BtnSaveEdit_Click" OnClientClick="return validateEditForm();" />
                            </div>
                            <div class="col-md-6">
                                <asp:Button ID="btnCancelEdit" runat="server" Text="إغلاق" CssClass="btn btn-clear" OnClick="BtnCancelEdit_Click" CausesValidation="false" />
                            </div>
                        </div>
                    </div>

                    <!-- التراخيص / التأمين / الصيانة (نفس صفحة الإدارة المتكاملة) -->
                    <div class="entry-box">
                        <div class="vfm" dir="rtl">

    <asp:Label ID="lblWsMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
    <asp:Label ID="lblWsSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

    <asp:HiddenField ID="hfActiveTab" runat="server" Value="tabLicense" />

    <!-- ===== VEHICLE INFO ===== -->
    <asp:Panel ID="pnlVehicleInfo" runat="server" Visible="false">
        <div class="car-info-card">
            <div class="row">
                <div class="col-md-12">
                    <div class="car-number-display">
                        رقم السيارة: <asp:Label ID="lblWsCarNumber" runat="server"></asp:Label>
                    </div>
                    <div class="chassis-display">
                        رقم الشاسيه: <asp:Label ID="lblChassisInfo" runat="server"></asp:Label>
                    </div>
                </div>
            </div>
        </div>
    </asp:Panel>

    <!-- ===== CURRENT ODOMETER ===== -->
    <asp:Panel ID="pnlCurrentOdometer" runat="server" Visible="false">
        <div class="current-odometer">
            <span class="current-odometer-label">قراءة العداد الحالية (أقصى قراءة):</span>
            <span class="current-odometer-value">
                <asp:Label ID="lblCurrentOdometer" runat="server" Text="0"></asp:Label> كم
            </span>
        </div>
    </asp:Panel>

    <!-- ===== TABS ===== -->
    <asp:Panel ID="pnlTabs" runat="server" Visible="false">
        <div class="nav-tabs-custom" id="vfmMainTabs">
            <div class="nav-item">
                <button type="button" class="nav-link active" data-tab="tabLicense">
                    <i class="fas fa-id-card"></i> الترخيص
                    <asp:Label ID="lblLicenseCount" runat="server" CssClass="badge-count" Text="0"></asp:Label>
                </button>
            </div>
            <div class="nav-item">
                <button type="button" class="nav-link" data-tab="tabInsurance">
                    <i class="fas fa-shield-alt"></i> التأمين
                    <asp:Label ID="lblInsuranceCount" runat="server" CssClass="badge-count" Text="0"></asp:Label>
                </button>
            </div>
            <div class="nav-item">
                <button type="button" class="nav-link" data-tab="tabMaintenance">
                    <i class="fas fa-wrench"></i> الصيانة
                    <asp:Label ID="lblMaintenanceTabCount" runat="server" CssClass="badge-count" Text="0"></asp:Label>
                </button>
            </div>
        </div>

        <div class="tab-content">

            <!-- ===== TAB 1: LICENSE ===== -->
            <div class="tab-pane active" id="tabLicense">
                <div class="section-header">
                    <i class="fas fa-id-card"></i> الترخيص الحالي
                </div>

                <asp:Panel ID="pnlCurrentLicense" runat="server" Visible="false">
                    <div class="current-license-card">
                        <div class="row">
                            <div class="col-md-3">
                                <div class="current-license-label">رقم الترخيص</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentLicenseNumber" runat="server" Text="-"></asp:Label></div>
                            </div>
                            <div class="col-md-3">
                                <div class="current-license-label">نوع الترخيص</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentLicenseType" runat="server" Text="-"></asp:Label></div>
                            </div>
                            <div class="col-md-3">
                                <div class="current-license-label">تاريخ الإصدار</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentIssueDate" runat="server" Text="-"></asp:Label></div>
                            </div>
                            <div class="col-md-3">
                                <div class="current-license-label">تاريخ الانتهاء</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentExpiryDate" runat="server" Text="-"></asp:Label></div>
                            </div>
                        </div>
                        <div class="row mt-3">
                            <div class="col-md-4">
                                <div class="current-license-label">وحدة المرور</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentTrafficUnit" runat="server" Text="-"></asp:Label></div>
                            </div>
                            <div class="col-md-4">
                                <div class="current-license-label">تكلفة التجديد</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentRenewCost" runat="server" Text="-"></asp:Label></div>
                            </div>
                            <div class="col-md-4">
                                <div class="current-license-label">رقم التسجيل</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentRegistrationNumber" runat="server" Text="-"></asp:Label></div>
                            </div>
                        </div>
                        <div class="row mt-2">
                            <div class="col-md-12">
                                <div class="current-license-label">ملاحظات</div>
                                <div class="current-license-value"><asp:Label ID="lblCurrentNotes" runat="server" Text="-"></asp:Label></div>
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <!-- Mandatory Insurance Info -->
                <asp:Panel ID="pnlMandatoryInsuranceInfo" runat="server" Visible="false" CssClass="insurance-info-card">
                    <div class="row">
                        <div class="col-md-12">
                            <strong><i class="fas fa-shield-alt"></i> التأمين الإجباري المرتبط بالترخيص</strong>
                        </div>
                        <div class="col-md-4 mt-2">
                            <div class="insurance-label">شركة التأمين</div>
                            <div class="insurance-value"><asp:Label ID="lblMandatoryInsuranceCompany" runat="server"></asp:Label></div>
                        </div>
                        <div class="col-md-4 mt-2">
                            <div class="insurance-label">التكلفة</div>
                            <div class="insurance-value"><asp:Label ID="lblMandatoryInsuranceCost" runat="server"></asp:Label></div>
                        </div>
                        <div class="col-md-4 mt-2">
                            <div class="insurance-label">ملاحظات</div>
                            <div class="insurance-value"><asp:Label ID="lblMandatoryInsuranceNotes" runat="server"></asp:Label></div>
                        </div>
                    </div>
                </asp:Panel>

                <!-- License Warning -->
                <asp:Panel ID="pnlActiveLicenseWarning" runat="server" Visible="false" CssClass="alert-warning-custom">
                    <i class="fas fa-exclamation-triangle"></i>
                    <asp:Label ID="lblActiveLicenseWarning" runat="server"></asp:Label>
                </asp:Panel>

                <!-- License Form -->
                <asp:Panel ID="pnlLicenseForm" runat="server" Visible="false">
                    <div class="section-header">
                        <i class="fas fa-plus-circle"></i>
                        <asp:Label ID="lblFormTitle" runat="server" Text="إضافة ترخيص جديد"></asp:Label>
                    </div>
                    <div class="row g-3">
                        <div class="col-md-4">
                            <label class="form-label required-field">رقم الترخيص</label>
                            <asp:TextBox ID="txtLicenseNumber" runat="server" CssClass="form-control" MaxLength="50" placeholder="مثال: 123456789"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label required-field">نوع الترخيص</label>
                            <asp:DropDownList ID="ddlLicenseType" runat="server" CssClass="form-control"></asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label required-field">تاريخ الإصدار</label>
                            <asp:TextBox ID="txtIssueDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label required-field">تاريخ الانتهاء</label>
                            <asp:TextBox ID="txtExpiryDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">وحدة المرور</label>
                            <asp:DropDownList ID="ddlTrafficUnit" runat="server" CssClass="form-control"></asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">تكلفة التجديد</label>
                            <asp:TextBox ID="txtRenewCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" placeholder="0.00"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">رقم التسجيل</label>
                            <asp:TextBox ID="txtRegistrationNumber" runat="server" CssClass="form-control" MaxLength="50"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">تاريخ الفحص الفني</label>
                            <asp:TextBox ID="txtTechInspectionDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">انتهاء الفحص الفني</label>
                            <asp:TextBox ID="txtTechInspectionExpiry" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-12">
                            <label class="form-label">ملاحظات الترخيص</label>
                            <asp:TextBox ID="txtLicenseNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" placeholder="ملاحظات إضافية عن الترخيص"></asp:TextBox>
                        </div>

                        <!-- Mandatory Insurance Section -->
                        <div class="col-md-12 mt-3">
                            <hr />
                            <h5 class="text-primary"><i class="fas fa-shield-alt"></i> بيانات التأمين الإجباري</h5>
                            <small class="text-muted">التأمين الإجباري يرتبط بالترخيص ويبدأ وينتهي معه</small>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label required-field">شركة التأمين الإجباري</label>
                            <asp:DropDownList ID="ddlMandatoryInsurance" runat="server" CssClass="form-control"></asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">تكلفة التأمين الإجباري</label>
                            <asp:TextBox ID="txtMandatoryInsuranceCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" placeholder="0.00"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">ملاحظات التأمين</label>
                            <asp:TextBox ID="txtMandatoryInsuranceNotes" runat="server" CssClass="form-control" placeholder="ملاحظات عن التأمين الإجباري"></asp:TextBox>
                        </div>
                    </div>

                    <div class="row mt-4">
                        <div class="col-md-6">
                            <asp:Button ID="btnSaveLicense" runat="server" Text="حفظ الترخيص والتأمين" CssClass="btn btn-save" OnClick="BtnSaveLicense_Click" OnClientClick="return vfmValidateLicense();" />
                        </div>
                        <div class="col-md-6">
                            <asp:Button ID="btnCancelForm" runat="server" Text="إلغاء" CssClass="btn btn-back" OnClick="BtnCancelForm_Click" CausesValidation="false" />
                        </div>
                    </div>
                </asp:Panel>

                <!-- License History -->
                <div class="mt-4">
                    <div class="section-header">
                        <i class="fas fa-history"></i> سجل التراخيص السابقة
                        <asp:Button ID="btnNewLicense" runat="server" Text="+ ترخيص جديد" CssClass="btn btn-renew float-left" OnClick="BtnNewLicense_Click" CausesValidation="false" Visible="false" />
                    </div>
                    <asp:GridView ID="gvLicenseHistory" runat="server"
                        CssClass="grid-view"
                        AutoGenerateColumns="false"
                        EmptyDataText="لا توجد سجلات تراخيص سابقة"
                        AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvLicenseHistory_PageIndexChanging"
                        OnRowDataBound="GvLicenseHistory_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="license_number" HeaderText="رقم الترخيص" />
                            <asp:BoundField DataField="license_type" HeaderText="نوع الترخيص" />
                            <asp:BoundField DataField="issue_date" HeaderText="تاريخ الإصدار" DataFormatString="{0:yyyy-MM-dd}" />
                            <asp:BoundField DataField="expiry_date" HeaderText="تاريخ الانتهاء" DataFormatString="{0:yyyy-MM-dd}" />
                            <asp:BoundField DataField="traffic_unit" HeaderText="وحدة المرور" />
                            <asp:BoundField DataField="renewal_cost" HeaderText="تكلفة التجديد" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="mandatory_insurance" HeaderText="التأمين الإجباري" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <asp:Label ID="lblStatus" runat="server"
                                        CssClass='<%# GetStatusCss(Convert.ToDateTime(Eval("expiry_date"))) %>'
                                        Text='<%# GetStatusText(Convert.ToDateTime(Eval("expiry_date"))) %>'>
                                    </asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="إجراءات">
                                <ItemTemplate>
                                    <asp:LinkButton ID="lnkView" runat="server" CssClass="btn btn-sm btn-info" OnClick="ViewLicense_Click" CommandArgument='<%# Eval("license_id") %>'><i class="fas fa-eye"></i> عرض</asp:LinkButton>
                                    <asp:LinkButton ID="lnkDelete" runat="server" CssClass="btn btn-sm btn-danger" OnClick="DeleteLicense_Click" CommandArgument='<%# Eval("license_id") %>' OnClientClick="return confirm('هل أنت متأكد من حذف هذا الترخيص؟');"><i class="fas fa-trash"></i> حذف</asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>

            <!-- ===== TAB 2: INSURANCE ===== -->
            <div class="tab-pane" id="tabInsurance">
                <div class="section-header">
                    <i class="fas fa-shield-alt"></i> إضافة تأمين تكاملي
                </div>

                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label required-field">شركة التأمين</label>
                        <asp:DropDownList ID="ddlInsuranceCompany" runat="server" CssClass="form-control"></asp:DropDownList>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label required-field">التكلفة</label>
                        <asp:TextBox ID="txtInsuranceCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" placeholder="0.00"></asp:TextBox>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label required-field">تاريخ البداية</label>
                        <asp:TextBox ID="txtInsuranceStartDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label required-field">تاريخ النهاية</label>
                        <asp:TextBox ID="txtInsuranceEndDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">ملاحظات</label>
                        <asp:TextBox ID="txtInsuranceNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2"></asp:TextBox>
                    </div>
                </div>

                <div class="row mt-4">
                    <div class="col-md-6">
                        <asp:Button ID="btnSaveInsurance" runat="server" Text="حفظ التأمين التكاملي" CssClass="btn btn-save" OnClick="BtnSaveInsurance_Click" />
                    </div>
                    <div class="col-md-6">
                        <asp:Button ID="btnClearInsurance" runat="server" Text="رجوع" CssClass="btn btn-back" OnClick="BtnClearInsurance_Click" CausesValidation="false" />
                    </div>
                </div>

                <div class="mt-4">
                    <div class="section-header">
                        <i class="fas fa-history"></i> سجل التأمينات السابقة
                    </div>
                    <asp:GridView ID="gvInsuranceHistory" runat="server"
                        CssClass="grid-view"
                        AutoGenerateColumns="false"
                        EmptyDataText="لا توجد تأمينات سابقة"
                        AllowPaging="true" PageSize="5"
                        OnPageIndexChanging="GvInsuranceHistory_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="company_name" HeaderText="الشركة" />
                            <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                            <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
                            <asp:BoundField DataField="cost" HeaderText="التكلفة" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="notes" HeaderText="ملاحظات" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <asp:Label ID="lblStatus" runat="server"
                                        CssClass='<%# Convert.ToDateTime(Eval("end_date")) > DateTime.Now ? "status-active" : "status-expired" %>'
                                        Text='<%# Convert.ToDateTime(Eval("end_date")) > DateTime.Now ? "ساري" : "منتهي" %>'>
                                    </asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>

            <!-- ===== TAB 3: MAINTENANCE ===== -->
            <div class="tab-pane" id="tabMaintenance">
                <!-- Engine Overhaul Section -->
                <asp:Panel ID="pnlEngineOverhaul" runat="server" Visible="false">
                    <div class="engine-overhaul-card">
                        <div class="section-header" style="background: linear-gradient(90deg, #ff9800, #ffffff);">
                            <i class="fas fa-oil-can"></i> عمرة الموتور
                        </div>

                        <div class="overhaul-status" id="divOverhaulStatus" runat="server" style="margin-bottom: 20px;">
                            <asp:Label ID="lblWsOverhaulStatus" runat="server" Font-Bold="true" Font-Size="16px"></asp:Label>
                        </div>

                        <div class="row g-3">
                            <div class="col-md-3">
                                <label class="form-label">تاريخ عمرة الموتور</label>
                                <asp:TextBox ID="txtEngineOverhaulDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                                <small class="text-muted">اختر تاريخ إجراء العمرة</small>
                            </div>
                            <div class="col-md-3">
                                <label class="form-label">قراءة العداد عند العمرة</label>
                                <asp:TextBox ID="txtEngineOverhaulOdometer" runat="server" CssClass="form-control" TextMode="Number" step="1" min="0" placeholder="كم"></asp:TextBox>
                                <small class="text-muted">أدخل قراءة العداد عند إجراء العمرة</small>
                            </div>
                            <div class="col-md-3">
                                <label class="form-label">تكلفة العمرة</label>
                                <asp:TextBox ID="txtEngineOverhaulCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox>
                                <small class="text-muted">أدخل تكلفة عمرة الموتور</small>
                            </div>
                            <div class="col-md-3">
                                <label class="form-label">ملاحظات العمرة</label>
                                <asp:TextBox ID="txtEngineOverhaulNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="1" placeholder="ملاحظات عن عمرة الموتور"></asp:TextBox>
                            </div>
                        </div>

                        <div class="row mt-3">
                            <div class="col-md-6">
                                <asp:Button ID="btnSaveEngineOverhaul" runat="server"
                                    Text="تسجيل عمرة الموتور"
                                    CssClass="btn btn-overhaul w-100"
                                    OnClick="BtnSaveEngineOverhaul_Click"
                                    OnClientClick="return vfmValidateOverhaul();" />
                            </div>
                            <div class="col-md-6">
                                <asp:Button ID="btnClearEngineOverhaul" runat="server"
                                    Text="مسح بيانات العمرة"
                                    CssClass="btn btn-clear-overhaul w-100"
                                    OnClick="BtnClearEngineOverhaul_Click"
                                    OnClientClick="return confirm('هل أنت متأكد من مسح بيانات عمرة الموتور؟');" />
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <!-- Maintenance Form -->
                <div class="section-header">
                    <i class="fas fa-wrench"></i> إضافة صيانة جديدة
                </div>

                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label">نوع الصيانة</label>
                        <asp:DropDownList ID="ddlMaintenanceType" runat="server" CssClass="form-control">
                            <asp:ListItem Value="">-- اختر نوع الصيانة --</asp:ListItem>
                            <asp:ListItem Value="صيانة دورية">صيانة دورية</asp:ListItem>
                            <asp:ListItem Value="اعطال">اعطال</asp:ListItem>
                            <asp:ListItem Value="صيانة طارئة">صيانة طارئة</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">تاريخ الصيانة</label>
                        <asp:TextBox ID="txtMaintenanceDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">قراءة العداد</label>
                        <asp:TextBox ID="txtOdometerReading" runat="server" CssClass="form-control" TextMode="Number" step="1" min="0" placeholder="كم"></asp:TextBox>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label">التكلفة</label>
                        <asp:TextBox ID="txtMaintenanceCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox>
                    </div>
                    <div class="col-md-9">
                        <label class="form-label">ملاحظات</label>
                        <asp:TextBox ID="txtMaintenanceNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" placeholder="ملاحظات إضافية عن الصيانة"></asp:TextBox>
                    </div>
                </div>

                <!-- Multiple Parts Selection -->
                <div class="row mt-3">
                    <div class="col-12">
                        <label class="form-label">قطع الغيار</label>
                        <div class="parts-container">
                            <div id="vfmPartRows"></div>
                            <button type="button" class="btn btn-sm btn-add-part" onclick="vfmAddPartRow()">
                                <i class="fas fa-plus"></i> إضافة قطعة غيار
                            </button>
                        </div>
                        <asp:HiddenField ID="hfPartsData" runat="server" />
                    </div>
                </div>

                <div class="row mt-4">
                    <div class="col-md-6">
                        <asp:Button ID="btnSaveMaintenance" runat="server" Text="حفظ الصيانة" CssClass="btn btn-save" OnClick="BtnSaveMaintenance_Click" OnClientClick="return vfmCollectParts() && vfmValidateOdometer();" />
                    </div>
                    <div class="col-md-6">
                        <asp:Button ID="btnClearMaintenance" runat="server" Text="عرض سجل الصيانة الكامل" CssClass="btn btn-back" OnClick="BtnClearMaintenance_Click" CausesValidation="false" />
                    </div>
                </div>

                <!-- Statistics -->
                <asp:Panel ID="pnlStatistics" runat="server" Visible="false">
                    <div class="row mt-3">
                        <div class="col-md-6">
                            <div class="statistics-card">
                                <h5>إجمالي تكاليف الصيانة</h5>
                                <div class="statistics-value">
                                    <asp:Label ID="lblTotalCost" runat="server" Text="0"></asp:Label> ج.م
                                </div>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="statistics-card">
                                <h5>عدد مرات الصيانة</h5>
                                <div class="statistics-value" style="color: #007bff;">
                                    <asp:Label ID="lblMaintenanceCount" runat="server" Text="0"></asp:Label>
                                </div>
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <div class="mt-4">
                    <div class="section-header">
                        <i class="fas fa-history"></i> سجل الصيانة السابقة
                    </div>
                    <asp:GridView ID="gvMaintenanceHistory" runat="server"
                        CssClass="grid-view"
                        AutoGenerateColumns="false"
                        EmptyDataText="لا توجد سجلات صيانة لهذه السيارة"
                        AllowPaging="true" PageSize="5"
                        OnPageIndexChanging="GvMaintenanceHistory_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="ServiceDate" HeaderText="تاريخ الصيانة" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="False" />
                            <asp:BoundField DataField="MaintenanceType" HeaderText="نوع الصيانة" />
                            <asp:BoundField DataField="PartsNames" HeaderText="قطع الغيار" />
                            <asp:BoundField DataField="OdometerReading" HeaderText="قراءة العداد" ItemStyle-CssClass="km-column" />
                            <asp:BoundField DataField="Cost" HeaderText="التكلفة" DataFormatString="{0:N2}" ItemStyle-CssClass="cost-column" />
                        </Columns>
                        <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>

        </div><!-- /.tab-content -->
    </asp:Panel>

    <!-- ===== VIEW LICENSE MODAL ===== -->
    <div id="vfmViewLicenseModal" class="modal-custom">
        <div class="modal-content">
            <div class="modal-header">
                <h5><i class="fas fa-id-card"></i> تفاصيل الترخيص</h5>
                <button type="button" class="close" onclick="vfmCloseModal()">&times;</button>
            </div>
            <div class="modal-body" id="vfmViewLicenseModalBody"></div>
            <div class="modal-footer">
                <button type="button" class="btn-secondary" onclick="vfmCloseModal()">إغلاق</button>
            </div>
        </div>
    </div>
</div>
                    </div>

                </asp:Panel>
            </asp:View>
        </asp:MultiView>
    </div>

    <!-- Modal for details -->
    <div id="detailsModal" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background-color: rgba(0,0,0,0.5); z-index: 9999; direction: rtl;">
        <div style="position: relative; width: 85%; max-width: 900px; margin: 50px auto; background: white; border-radius: 10px; box-shadow: 0 5px 20px rgba(0,0,0,0.3);">
            <div style="background-color: #a50d25; color: white; padding: 15px 20px; border-radius: 10px 10px 0 0; display: flex; justify-content: space-between; align-items: center;">
                <h5 style="margin: 0;"><i class="fas fa-info-circle"></i> <span id="modalTitle">تفاصيل</span></h5>
                <button type="button" id="modalCloseBtn" style="background: transparent; border: none; color: white; font-size: 28px; cursor: pointer; padding: 0; line-height: 1;">&times;</button>
            </div>
            <div style="padding: 20px; max-height: 500px; overflow-y: auto;">
                <div id="detailsContainer" style="margin: 0;"></div>
            </div>
            <div style="padding: 15px 20px; border-top: 1px solid #dee2e6; text-align: left;">
                <button type="button" id="modalFooterCloseBtn" style="background-color: #6c757d; color: white; border: none; padding: 8px 20px; border-radius: 5px; cursor: pointer;">إغلاق</button>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        // id may be rendered with a ContentPlaceHolder prefix, so fall back to "ends with"
        function getEl(id) {
            return document.getElementById(id) || document.querySelector('[id$="' + id + '"]');
        }

        function moveToNext(current, nextFieldId) {
            if (current.value.length === current.maxLength) {
                var nextField = getEl(nextFieldId);
                if (nextField) nextField.focus();
            }
            current.classList.remove('error');
        }

        function moveToPrevious(current, prevFieldId) {
            if (current.value.length === 0 && prevFieldId) {
                var prevField = getEl(prevFieldId);
                if (prevField) prevField.focus();
            }
        }

        function isArabicLetter(event) {
            var charCode = event.which || event.keyCode;
            var charStr = String.fromCharCode(charCode);
            var arabicPattern = /[\u0600-\u06FF]/;
            if (charCode === 8 || charCode === 9 || charCode === 13 || charCode === 37 || charCode === 39 || charCode === 46) return true;
            return arabicPattern.test(charStr);
        }

        function isNumber(event) {
            var charCode = event.which || event.keyCode;
            if (charCode >= 48 && charCode <= 57) return true;
            if (charCode === 8 || charCode === 9 || charCode === 13 || charCode === 37 || charCode === 39 || charCode === 46) return true;
            var arabicNumberPattern = /[\u0660-\u0669]/;
            return arabicNumberPattern.test(String.fromCharCode(charCode));
        }

        function validateChassisNumber(chassisNumber) {
            if (!chassisNumber || chassisNumber.trim() === '') return { valid: false, message: 'رقم الشاسيه مطلوب' };
            chassisNumber = chassisNumber.trim().toUpperCase();
            if (chassisNumber.length !== 17) return { valid: false, message: 'رقم الشاسيه يجب أن يكون 17 رمزاً بالضبط' };
            if (chassisNumber.indexOf('I') !== -1 || chassisNumber.indexOf('O') !== -1) return { valid: false, message: 'رقم الشاسيه لا يمكن أن يحتوي على الحرفين I أو O' };
            var allowedPattern = /^[A-HJ-NPR-Z0-9]{17}$/;
            if (!allowedPattern.test(chassisNumber)) return { valid: false, message: 'رقم الشاسيه يجب أن يحتوي فقط على أرقام (0-9) وحروف أبجدية (ما عدا I, O)' };
            return { valid: true, message: '✅ رقم الشاسيه صحيح' };
        }

        function validateChassisRealTime() {
            var chassisInput = document.getElementById('<%= txtChassis.ClientID %>');
            var messageDiv = document.getElementById('chassisValidationMessage');
            if (!chassisInput || !messageDiv) return;
            if (chassisInput.value) {
                var result = validateChassisNumber(chassisInput.value);
                if (!result.valid) {
                    chassisInput.classList.remove('chassis-valid');
                    chassisInput.classList.add('chassis-invalid');
                    messageDiv.className = 'validation-message error';
                    messageDiv.innerHTML = '❌ ' + result.message;
                } else {
                    chassisInput.classList.remove('chassis-invalid');
                    chassisInput.classList.add('chassis-valid');
                    messageDiv.className = 'validation-message success';
                    messageDiv.innerHTML = '✅ ' + result.message;
                }
            } else {
                chassisInput.classList.remove('chassis-valid', 'chassis-invalid');
                messageDiv.className = 'validation-message';
                messageDiv.innerHTML = '';
            }
        }

        function validateEntryForm() {
            var letter1 = document.getElementById('<%= txtCarLetter1.ClientID %>');
            var numbers = document.getElementById('<%= txtCarNumbers.ClientID %>');
            if (!letter1.value || !numbers.value) {
                alert('❌ الرجاء إدخال رقم السيارة (حرف واحد على الأقل والأرقام)');
                return false;
            }
            var ddlCarType = document.getElementById('<%= ddlCarType.ClientID %>');
            if (ddlCarType && ddlCarType.value === '') { alert('❌ الرجاء اختيار نوع السيارة (العلامة التجارية)'); ddlCarType.focus(); return false; }
            var ddlCarModel = document.getElementById('<%= ddlCarModel.ClientID %>');
            if (ddlCarModel && ddlCarModel.value === '') { alert('❌ الرجاء اختيار الموديل'); ddlCarModel.focus(); return false; }
            var ddlCarBody = document.getElementById('<%= ddlCarBody.ClientID %>');
            if (ddlCarBody && ddlCarBody.value === '') { alert('❌ الرجاء اختيار هيكل السيارة'); ddlCarBody.focus(); return false; }
            var ddlYear = document.getElementById('<%= ddlYear.ClientID %>');
            if (ddlYear && ddlYear.value === '') { alert('❌ الرجاء اختيار سنة الصنع'); ddlYear.focus(); return false; }
            var chassisInput = document.getElementById('<%= txtChassis.ClientID %>');
            if (chassisInput && chassisInput.value) {
                var chassisResult = validateChassisNumber(chassisInput.value);
                if (!chassisResult.valid) { alert('❌ ' + chassisResult.message); chassisInput.focus(); return false; }
            } else { alert('❌ الرجاء إدخال رقم الشاسيه'); chassisInput.focus(); return false; }
            return true;
        }

        function validateEditForm() {
            var letter1 = document.getElementById('<%= txtEditLetter1.ClientID %>');
            var numbers = document.getElementById('<%= txtEditNumbers.ClientID %>');
            if (!letter1 || !numbers) return true;
            if (!letter1.value || !numbers.value) {
                alert('❌ الرجاء إدخال رقم السيارة (حرف واحد على الأقل والأرقام)');
                return false;
            }
            var ddlStatus = document.getElementById('<%= ddlEditStatus.ClientID %>');
            if (ddlStatus && ddlStatus.value === '') { alert('❌ الرجاء اختيار حالة السيارة'); ddlStatus.focus(); return false; }
            var ddlFuel = document.getElementById('<%= ddlEditFuelType.ClientID %>');
            if (ddlFuel && ddlFuel.value === '') { alert('❌ الرجاء اختيار نوع الوقود'); ddlFuel.focus(); return false; }
            var ddlGas = document.getElementById('<%= ddlEditNaturalGas.ClientID %>');
            if (ddlGas && ddlGas.value === '') { alert('❌ الرجاء اختيار هل السيارة مزودة بغاز طبيعي'); ddlGas.focus(); return false; }
            var pass = document.getElementById('<%= txtEditPassengers.ClientID %>');
            if (pass && (!pass.value || parseInt(pass.value, 10) < 1)) { alert('❌ الرجاء إدخال عدد الركاب'); pass.focus(); return false; }
            return true;
        }

        function validateSearchForm() {
            // DRIVER ONLY: the car is chosen from the dropdown (this element exists only for a driver login)
            var ddlDriverCar = document.getElementById('<%= ddlDriverCar.ClientID %>');
            if (ddlDriverCar) {
                if (!ddlDriverCar.value) { alert('❌ الرجاء اختيار السيارة'); ddlDriverCar.focus(); return false; }
                return true;
            }
            return true;
        }

        function showSection(sectionName) {
            var sections = document.getElementsByClassName('section-container');
            for (var i = 0; i < sections.length; i++) sections[i].classList.remove('active');
            var buttons = document.getElementsByClassName('btn-section');
            for (var i = 0; i < buttons.length; i++) buttons[i].classList.remove('active');
            var selectedSection = document.getElementById(sectionName + 'Section');
            if (selectedSection) selectedSection.classList.add('active');
            if (event && event.target) event.target.classList.add('active');
        }

        var modalVisible = false;

        function showDetailsModal(title, data) {
            try {
                var modalTitleSpan = document.getElementById('modalTitle');
                if (modalTitleSpan) modalTitleSpan.innerHTML = title;
                var container = document.getElementById('detailsContainer');
                if (!container) return;
                var html = '<div class="row">';
                for (var key in data) {
                    if (data.hasOwnProperty(key)) {
                        html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">' + key + ':</strong><br><span class="text-dark">' + (data[key] || '—') + '</span></div></div>';
                    }
                }
                html += '</div>';
                container.innerHTML = html || '<div class="col-12 text-center">لا توجد تفاصيل لعرضها</div>';
                var modal = document.getElementById('detailsModal');
                if (modal) {
                    modal.style.display = 'block';
                    modalVisible = true;
                }
            } catch (e) { console.error('Error showing modal:', e); alert('حدث خطأ في عرض البيانات: ' + e.message); }
        }

        function closeDetailsModal() {
            var modal = document.getElementById('detailsModal');
            if (modal) {
                modal.style.display = 'none';
                modalVisible = false;
            }
        }

        function showLicenseDetailsWithInsurance(data) {
            try {
                var modalTitleSpan = document.getElementById('modalTitle');
                if (modalTitleSpan) modalTitleSpan.innerHTML = 'تفاصيل الترخيص';
                var container = document.getElementById('detailsContainer');
                if (!container) return;
                var html = '<div class="row">';
                html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">رقم الترخيص:</strong><br><span class="text-dark">' + (data.license_number || '-') + '</span></div></div>';
                html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">نوع الترخيص:</strong><br><span class="text-dark">' + (data.license_type || '-') + '</span></div></div>';
                html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">تاريخ الإصدار:</strong><br><span class="text-dark">' + (data.issue_date || '-') + '</span></div></div>';
                html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">تاريخ الانتهاء:</strong><br><span class="text-dark">' + (data.expiry_date || '-') + '</span></div></div>';
                html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">وحدة المرور:</strong><br><span class="text-dark">' + (data.traffic_unit || '-') + '</span></div></div>';
                html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">تكلفة التجديد:</strong><br><span class="text-dark">' + (data.renewal_cost || '0') + ' ج.م</span></div></div>';
                html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">رقم التسجيل:</strong><br><span class="text-dark">' + (data.registration_number || '-') + '</span></div></div>';
                if (data.mandatory_insurance_company && data.mandatory_insurance_company !== '-') {
                    html += '<div class="col-md-12 mt-3"><hr /><h5 class="text-primary"><i class="fas fa-shield-alt"></i> التأمين الإجباري المرتبط</h5></div>';
                    html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">شركة التأمين:</strong><br><span class="text-dark">' + data.mandatory_insurance_company + '</span></div></div>';
                    html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">تكلفة التأمين:</strong><br><span class="text-dark">' + data.mandatory_insurance_cost + ' ج.م</span></div></div>';
                    if (data.mandatory_insurance_start_date && data.mandatory_insurance_start_date !== '-') {
                        html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">بداية التأمين:</strong><br><span class="text-dark">' + data.mandatory_insurance_start_date + '</span></div></div>';
                        html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">نهاية التأمين:</strong><br><span class="text-dark">' + data.mandatory_insurance_end_date + '</span></div></div>';
                    }
                }
                html += '</div>';
                container.innerHTML = html;
                var modal = document.getElementById('detailsModal');
                if (modal) {
                    modal.style.display = 'block';
                    modalVisible = true;
                }
            } catch (e) { console.error('Error showing license details:', e); alert('حدث خطأ في عرض البيانات: ' + e.message); }
        }

        document.addEventListener('DOMContentLoaded', function () {
            validateChassisRealTime();
            var closeBtn = document.getElementById('modalCloseBtn');
            if (closeBtn) closeBtn.onclick = closeDetailsModal;
            var footerCloseBtn = document.getElementById('modalFooterCloseBtn');
            if (footerCloseBtn) footerCloseBtn.onclick = closeDetailsModal;
            var modal = document.getElementById('detailsModal');
            if (modal) modal.onclick = function (e) { if (e.target === modal) closeDetailsModal(); };
            document.onkeyup = function (e) { if (e.keyCode === 27 && modalVisible) closeDetailsModal(); };
        });
    </script>
<script type="text/javascript">
    // ===== Tabs =====
    document.addEventListener('DOMContentLoaded', function () {
        var tabs = document.querySelectorAll('.vfm .nav-tabs-custom .nav-link');
        var hf = document.getElementById('<%= hfActiveTab.ClientID %>');

        function showTab(id) {
            tabs.forEach(function (t) {
                if (t.getAttribute('data-tab') === id) t.classList.add('active'); else t.classList.remove('active');
            });
            document.querySelectorAll('.vfm .tab-pane').forEach(function (p) {
                if (p.id === id) p.classList.add('active'); else p.classList.remove('active');
            });
        }

        if (tabs.length > 0) {
            showTab((hf && hf.value) ? hf.value : 'tabLicense');
            tabs.forEach(function (tab) {
                tab.addEventListener('click', function (e) {
                    e.preventDefault();
                    var id = this.getAttribute('data-tab');
                    showTab(id);
                    if (hf) hf.value = id;
                });
            });
        }

        if (document.getElementById('vfmPartRows') && document.getElementById('vfmPartRows').children.length === 0) {
            vfmAddPartRow();
        }
    });

    // ===== Modal =====
    function vfmCloseModal() {
        document.getElementById('vfmViewLicenseModal').style.display = 'none';
    }
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') vfmCloseModal(); });
    document.addEventListener('click', function (e) {
        var m = document.getElementById('vfmViewLicenseModal');
        if (m && e.target === m) vfmCloseModal();
    });

    function vfmEsc(v) {
        if (v === null || v === undefined) return '';
        return String(v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    }

    function vfmShowLicense(data) {
        var html = '';
        html += '<div class="license-details-section">';
        html += '<h5 style="color: #a50d25; border-bottom: 2px solid #a50d25; padding-bottom: 10px; margin-bottom: 15px;">📋 معلومات الترخيص</h5>';
        html += '<div class="row">';
        html += '<div class="col-md-6"><strong>رقم الترخيص:</strong> ' + vfmEsc(data.license_number) + '</div>';
        html += '<div class="col-md-6"><strong>نوع الترخيص:</strong> ' + vfmEsc(data.license_type) + '</div>';
        html += '<div class="col-md-6"><strong>تاريخ الإصدار:</strong> ' + vfmEsc(data.issue_date) + '</div>';
        html += '<div class="col-md-6"><strong>تاريخ الانتهاء:</strong> ' + vfmEsc(data.expiry_date) + '</div>';
        html += '<div class="col-md-6"><strong>وحدة المرور:</strong> ' + vfmEsc(data.traffic_unit) + '</div>';
        html += '<div class="col-md-6"><strong>تكلفة التجديد:</strong> ' + vfmEsc(data.renewal_cost) + ' ج.م</div>';
        html += '<div class="col-md-6"><strong>رقم التسجيل:</strong> ' + vfmEsc(data.registration_number) + '</div>';
        html += '</div>';
        html += '<div class="row mt-2">';
        html += '<div class="col-md-6"><strong>تاريخ الفحص الفني:</strong> ' + vfmEsc(data.tech_inspection_date || '-') + '</div>';
        html += '<div class="col-md-6"><strong>انتهاء الفحص الفني:</strong> ' + vfmEsc(data.tech_inspection_expiry || '-') + '</div>';
        html += '</div>';
        if (data.notes && data.notes !== '-') {
            html += '<div class="row mt-2"><div class="col-md-12"><strong>ملاحظات:</strong> ' + vfmEsc(data.notes) + '</div></div>';
        }
        html += '</div>';

        if (data.mandatory_insurance_company && data.mandatory_insurance_company !== '-') {
            html += '<div class="insurance-details-section mt-4" style="background: #e8f4f8; padding: 15px; border-radius: 8px; border-right: 4px solid #17a2b8;">';
            html += '<h6 style="color: #17a2b8; margin-bottom: 10px;"><i class="fas fa-shield-alt"></i> التأمين الإجباري المرتبط بالترخيص</h6>';
            html += '<div class="row">';
            html += '<div class="col-md-6"><strong>شركة التأمين:</strong> ' + vfmEsc(data.mandatory_insurance_company) + '</div>';
            html += '<div class="col-md-6"><strong>التكلفة:</strong> ' + vfmEsc(data.mandatory_insurance_cost) + ' ج.م</div>';
            if (data.mandatory_insurance_start_date && data.mandatory_insurance_start_date !== '-') {
                html += '<div class="col-md-6"><strong>تاريخ البداية:</strong> ' + vfmEsc(data.mandatory_insurance_start_date) + '</div>';
            }
            if (data.mandatory_insurance_end_date && data.mandatory_insurance_end_date !== '-') {
                html += '<div class="col-md-6"><strong>تاريخ النهاية:</strong> ' + vfmEsc(data.mandatory_insurance_end_date) + '</div>';
            }
            if (data.mandatory_insurance_notes && data.mandatory_insurance_notes !== '-') {
                html += '<div class="col-md-12"><strong>ملاحظات التأمين:</strong> ' + vfmEsc(data.mandatory_insurance_notes) + '</div>';
            }
            html += '</div></div>';
        }

        document.getElementById('vfmViewLicenseModalBody').innerHTML = html;
        document.getElementById('vfmViewLicenseModal').style.display = 'block';
    }

    // ===== Parts =====
    var vfmAvailableParts = <%= PartsJson %>;

    function vfmAddPartRow(partId) {
        var container = document.getElementById('vfmPartRows');
        if (!container) return;

        var rowDiv = document.createElement('div');
        rowDiv.className = 'part-row';

        var select = document.createElement('select');
        select.className = 'form-control';
        select.style.flex = '1';
        select.style.height = '45px';
        select.style.fontSize = '15px';

        var emptyOption = document.createElement('option');
        emptyOption.value = '';
        emptyOption.text = '-- اختر قطعة غيار --';
        select.appendChild(emptyOption);

        if (vfmAvailableParts && vfmAvailableParts.length > 0) {
            for (var i = 0; i < vfmAvailableParts.length; i++) {
                var option = document.createElement('option');
                option.value = vfmAvailableParts[i].id;
                option.text = vfmAvailableParts[i].name;
                if (partId && vfmAvailableParts[i].id == partId) option.selected = true;
                select.appendChild(option);
            }
        }

        var removeBtn = document.createElement('button');
        removeBtn.innerHTML = '<i class="fas fa-times"></i>';
        removeBtn.type = 'button';
        removeBtn.style.cssText = 'width: 45px; height: 45px; background-color: #dc3545; color: white; border: none; border-radius: 5px; cursor: pointer; padding: 6px; font-size: 16px;';
        removeBtn.onclick = function () {
            if (document.querySelectorAll('#vfmPartRows .part-row').length > 1) {
                this.parentElement.remove();
            } else {
                alert('يجب أن يكون هناك صف واحد على الأقل من قطع الغيار');
            }
        };

        rowDiv.appendChild(select);
        rowDiv.appendChild(removeBtn);
        container.appendChild(rowDiv);
    }

    function vfmResetParts() {
        var c = document.getElementById('vfmPartRows');
        if (c) { c.innerHTML = ''; vfmAddPartRow(); }
    }

    function vfmCollectParts() {
        var rows = document.querySelectorAll('#vfmPartRows .part-row');
        var ids = [];
        for (var i = 0; i < rows.length; i++) {
            var s = rows[i].querySelector('select');
            if (s && s.value) ids.push(s.value);
        }
        var hf = document.getElementById('<%= hfPartsData.ClientID %>');
        if (hf) hf.value = ids.join(',');
        return true;
    }

    // ===== Validation =====
    function vfmValidateLicense() {
        var licenseNumber = document.getElementById('<%= txtLicenseNumber.ClientID %>');
        var licenseType = document.getElementById('<%= ddlLicenseType.ClientID %>');
        var issueDate = document.getElementById('<%= txtIssueDate.ClientID %>');
        var expiryDate = document.getElementById('<%= txtExpiryDate.ClientID %>');

        if (!licenseNumber.value) { alert('❌ الرجاء إدخال رقم الترخيص'); licenseNumber.focus(); return false; }
        if (licenseType.value === '') { alert('❌ الرجاء اختيار نوع الترخيص'); licenseType.focus(); return false; }
        if (!issueDate.value) { alert('❌ الرجاء إدخال تاريخ الإصدار'); issueDate.focus(); return false; }
        if (!expiryDate.value) { alert('❌ الرجاء إدخال تاريخ الانتهاء'); expiryDate.focus(); return false; }

        if (new Date(expiryDate.value) <= new Date(issueDate.value)) {
            alert('❌ تاريخ الانتهاء يجب أن يكون بعد تاريخ الإصدار');
            expiryDate.focus();
            return false;
        }
        return true;
    }

    function vfmCurrentKm() {
        var lbl = document.getElementById('<%= lblCurrentOdometer.ClientID %>');
        if (!lbl) return null;
        var txt = lbl.innerText || lbl.textContent;
        return parseInt(txt.replace(/[^0-9]/g, ''), 10);
    }

    function vfmValidateOdometer() {
        var field = document.getElementById('<%= txtOdometerReading.ClientID %>');
        var maxKm = vfmCurrentKm();
        if (!field || maxKm === null) return true;

        var newOdo = parseInt(field.value, 10);
        if (isNaN(newOdo) || newOdo <= 0) {
            alert('الرجاء إدخال قراءة عداد صحيحة أكبر من صفر');
            field.style.backgroundColor = '#ffebee';
            field.focus();
            return false;
        }
        if (newOdo > maxKm) {
            alert('❌ خطأ: قراءة العداد المدخلة (' + newOdo.toLocaleString() + ' كم) لا يمكن أن تتجاوز آخر قراءة مسجلة (' + maxKm.toLocaleString() + ' كم)');
            field.style.backgroundColor = '#ffebee';
            field.focus();
            return false;
        }
        field.style.backgroundColor = '';
        return confirm('هل أنت متأكد من حفظ بيانات الصيانة؟\n\nقراءة العداد: ' + newOdo.toLocaleString() + ' كم');
    }

    function vfmValidateOverhaul() {
        var d = document.getElementById('<%= txtEngineOverhaulDate.ClientID %>');
        var o = document.getElementById('<%= txtEngineOverhaulOdometer.ClientID %>');
        var c = document.getElementById('<%= txtEngineOverhaulCost.ClientID %>');

        if (!d.value) { alert('الرجاء إدخال تاريخ عمرة الموتور'); d.focus(); return false; }
        if (!o.value || parseInt(o.value) <= 0) { alert('الرجاء إدخال قراءة عداد صحيحة لعمرة الموتور'); o.focus(); return false; }
        if (c && c.value && parseFloat(c.value) < 0) { alert('الرجاء إدخال تكلفة صحيحة (أكبر من أو تساوي صفر)'); c.focus(); return false; }

        var currentKM = vfmCurrentKm();
        var overhaulKM = parseInt(o.value, 10);
        if (currentKM !== null && overhaulKM > currentKM) {
            alert('❌ خطأ: قراءة العداد المدخلة للعمرة (' + overhaulKM.toLocaleString() + ' كم) لا يمكن أن تتجاوز آخر قراءة مسجلة (' + currentKM.toLocaleString() + ' كم)');
            o.style.backgroundColor = '#ffebee';
            o.focus();
            return false;
        }
        o.style.backgroundColor = '';
        return confirm('هل أنت متأكد من تسجيل عمرة الموتور؟\n\nالتاريخ: ' + d.value + '\nالعداد: ' + overhaulKM.toLocaleString() + ' كم');
    }
</script>
</asp:Content>
