<%@ Page Language="C#"
    MasterPageFile="~/Site.master"
    AutoEventWireup="true"
    CodeBehind="dashboard.aspx.cs"
    Inherits="car_WebApplication1.dashboard" %>
<%@ Import Namespace="car_WebApplication1" %>

<asp:Content ID="TitleContent1"
    ContentPlaceHolderID="TitleContent"
    runat="server">
    لوحة التحكم - نظام إدارة الأسطول
</asp:Content>

<asp:Content ID="MainContent1"
    ContentPlaceHolderID="MainContent"
    runat="server">

    <style>
        /* ====== Dashboard (scoped under .dash so it never leaks into the master page) ====== */
        .dash { max-width: 1500px; margin: 0 auto; padding: 0 4px 30px; }
        .dash * { box-sizing: border-box; }

        .dash-header {
            background: linear-gradient(90deg, #0e2a47 0%, #ffffff 50%, #b88a3b 100%);
            border-radius: 14px; padding: 16px 20px; margin: 10px 0 18px;
            display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap;
            box-shadow: 0 3px 12px rgba(15,32,60,.08);
        }
        .dash-header h2 { margin: 0; font-size: 22px; font-weight: 800; color: #0f203c; text-shadow: 0 0 6px rgba(255,255,255,.7); }
        .dash-header .hello { font-weight: 700; color: #0f203c; background: rgba(255,255,255,.75); padding: 4px 12px; border-radius: 20px; font-size: 14px; }
        .dash-header .hdr-side { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
        .dash-header .stamp { font-size: 12px; font-weight: 600; color: #0f203c; background: rgba(255,255,255,.75); padding: 4px 12px; border-radius: 20px; }
        .hdr-btn { border: 0; cursor: pointer; font-family: inherit; font-size: 13px; font-weight: 700; color: #0f203c; background: rgba(255,255,255,.85); padding: 5px 12px; border-radius: 20px; }
        .hdr-btn:hover { background: #fff; }

        /* attention strip */
        .dash-alert {
            display: none; align-items: center; gap: 10px; border-radius: 10px; padding: 10px 14px; margin-bottom: 10px;
            background: #fffbeb; border: 1px solid #d97706; color: #b45309; font-size: 14px;
        }
        .dash-alert.danger { background: #fef2f2; border-color: #fecaca; color: #b91c1c; }
        .dash-alert.show { display: flex; }
        .dash-alert[data-open] { cursor: pointer; }
        .dash-alert[data-open]:hover { filter: brightness(.97); }
        .dash-alert .go { margin-inline-start: auto; font-weight: 700; font-size: 12px; white-space: nowrap; }

        .section-title {
            display: flex; align-items: center; gap: 10px; margin: 26px 0 14px; font-size: 18px; font-weight: 800; color: #0f203c;
        }
        .section-title::after { content: ""; flex: 1; height: 2px; background: linear-gradient(90deg, #dde4ec, transparent); }
        .section-title i { color: #0e2a47; }
        .section-hint { font-size: 12px; font-weight: 600; color: #6b7c90; margin: -6px 0 12px; }

        /* module gradients (shared by KPI cards and the summary window header) */
        .k1  { --g: linear-gradient(135deg, #0e2a47, #1a558f); }
        .k2  { --g: linear-gradient(135deg, #1d4ed8, #4b90d0); }
        .k3  { --g: linear-gradient(135deg, #059669, #10b981); }
        .k4  { --g: linear-gradient(135deg, #b88a3b, #c69b50); }
        .k5  { --g: linear-gradient(135deg, #d97706, #f59e0b); }
        .k6  { --g: linear-gradient(135deg, #0b2e57, #4b90d0); }
        .k7  { --g: linear-gradient(135deg, #4a5d73, #6b7c90); }
        .k8  { --g: linear-gradient(135deg, #b91c1c, #dc2626); }
        .k9  { --g: linear-gradient(135deg, #8c540a, #b88a3b); }
        .k10 { --g: linear-gradient(135deg, #173b60, #1a558f); }
        .k11 { --g: linear-gradient(135deg, #9a7a45, #c5a880); }
        .k12 { --g: linear-gradient(135deg, #92400e, #d97706); }

        /* KPI cards */
        .kpi-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; }
        .kpi {
            background: var(--g);
            border-radius: 16px; padding: 16px; color: #fff; position: relative; overflow: hidden; min-width: 0;
            box-shadow: 0 4px 14px rgba(15,32,60,.12); animation: dashFade .5s ease both;
            cursor: pointer; transition: transform .18s ease, box-shadow .18s ease; outline: none;
        }
        .kpi:hover { transform: translateY(-3px); box-shadow: 0 8px 20px rgba(15,32,60,.18); }
        .kpi:focus-visible { box-shadow: 0 0 0 3px #fff, 0 0 0 6px #0f203c; }
        .kpi .kpi-ico { position: absolute; left: 12px; top: 10px; font-size: 42px; opacity: .22; }
        .kpi .kpi-num { font-size: 30px; font-weight: 800; line-height: 1.1; }
        .kpi .kpi-name { font-size: 14px; margin-top: 6px; opacity: .95; }
        .kpi .kpi-sub { font-size: 12px; margin-top: 4px; opacity: .85; min-height: 16px; }
        .kpi .kpi-delta { font-size: 12px; font-weight: 700; margin-top: 4px; min-height: 16px; }
        .kpi .kpi-delta span { background: rgba(255,255,255,.22); padding: 1px 8px; border-radius: 20px; }
        .kpi .kpi-more { position: absolute; left: 14px; bottom: 10px; font-size: 11px; opacity: 0; transition: opacity .18s; }
        .kpi:hover .kpi-more, .kpi:focus-visible .kpi-more { opacity: .95; }

        /* Chart cards */
        .dash-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 16px; }
        .dash-grid.two { grid-template-columns: repeat(2, 1fr); }
        .chart-card {
            background: #fff; border-radius: 16px; padding: 16px; min-width: 0;
            box-shadow: 0 3px 12px rgba(15,32,60,.08); animation: dashFade .5s ease both;
        }
        .chart-title {
            display: flex; align-items: center; justify-content: space-between; gap: 8px; flex-wrap: wrap;
            font-size: 16px; font-weight: 800; color: #0f203c; padding-bottom: 10px; margin-bottom: 12px; border-bottom: 2px solid #f1f4f8;
        }
        .chart-title small { font-weight: 600; color: #6b7c90; font-size: 12px; }
        .chart-wrapper { position: relative; height: 270px; width: 100%; }
        .chart-wrapper.tall { height: 320px; }
        .chart-legend { display: flex; flex-wrap: wrap; justify-content: center; gap: 8px 14px; margin-top: 12px; padding-top: 10px; border-top: 1px solid #f1f4f8; }
        .legend-item { display: flex; align-items: center; gap: 6px; font-size: 12px; }
        .legend-color { width: 12px; height: 12px; border-radius: 4px; flex: 0 0 12px; }
        .stats-badge { display: inline-block; padding: 3px 10px; border-radius: 20px; font-size: 12px; font-weight: 700; }
        .badge-red { background: #0e2a47; color: #fff; }
        .badge-white { background: #f1f4f8; color: #0f203c; border: 1px solid #d9e0e8; }
        .no-data { height: 100%; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 8px; color: #94a3b8; font-size: 14px; }
        .no-data i { font-size: 34px; }

        /* expiring table */
        .exp-table { width: 100%; border-collapse: collapse; font-size: 14px; }
        .exp-table th { background: #f8f9fa; color: #4a5d73; padding: 8px 10px; text-align: right; border-bottom: 2px solid #dde4ec; }
        .exp-table td { padding: 8px 10px; border-bottom: 1px solid #eef2f7; }
        .pill { display: inline-block; padding: 2px 10px; border-radius: 20px; font-size: 12px; font-weight: 700; white-space: nowrap; }
        .pill.expired, .pill.red   { background: #fef2f2; color: #b91c1c; }
        .pill.soon,    .pill.amber { background: #fffbeb; color: #b45309; }
        .pill.green { background: #ecfdf5; color: #047857; }
        .pill.blue  { background: #dbeafe; color: #1d4ed8; }
        .pill.gray  { background: #eceff3; color: #4b5563; }

        /* ====== Summary window (opens when a KPI card is pressed) ====== */
        body.mod-lock { overflow: hidden; }
        .mod-overlay {
            position: fixed; inset: 0; z-index: 2000; background: rgba(15,32,60,.55); backdrop-filter: blur(2px);
            display: none; align-items: center; justify-content: center; padding: 18px;
        }
        .mod-overlay.open { display: flex; animation: modFade .18s ease both; }
        .mod-box {
            background: #fff; border-radius: 18px; width: 100%; max-width: 1120px; max-height: 92vh;
            display: flex; flex-direction: column; overflow: hidden; box-shadow: 0 20px 60px rgba(15,32,60,.35);
            animation: modPop .22s ease both;
        }
        .mod-head { background: var(--g); color: #fff; padding: 14px 18px; display: flex; align-items: center; justify-content: space-between; gap: 10px; }
        .mod-title { display: flex; align-items: center; gap: 10px; font-size: 19px; font-weight: 800; }
        .mod-close { border: 0; background: rgba(255,255,255,.25); color: #fff; width: 34px; height: 34px; border-radius: 50%; font-size: 20px; line-height: 1; cursor: pointer; }
        .mod-close:hover { background: rgba(255,255,255,.4); }
        .mod-stats { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 10px; padding: 14px 18px 4px; }
        .mstat { border: 1px solid #dde4ec; border-radius: 12px; padding: 10px 12px; background: #f8f9fa; border-inline-start: 4px solid #94a3b8; }
        .mstat b { display: block; font-size: 21px; font-weight: 800; color: #0f203c; line-height: 1.2; }
        .mstat b em { font-style: normal; font-size: 12px; font-weight: 600; color: #6b7c90; margin-inline-start: 4px; }
        .mstat span { font-size: 12px; color: #6b7c90; }
        .mstat.red   { border-inline-start-color: #dc2626; background: #fef2f2; }
        .mstat.amber { border-inline-start-color: #d97706; background: #fffbeb; }
        .mstat.green { border-inline-start-color: #059669; background: #ecfdf5; }
        .mstat.blue  { border-inline-start-color: #1a558f; background: #eaf6fc; }
        .mod-tools { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; padding: 12px 18px; }
        .mod-tools input[type=search] { flex: 1 1 220px; min-width: 0; padding: 8px 12px; border: 1px solid #cfd8e3; border-radius: 10px; font-family: inherit; font-size: 14px; }
        .mod-tools input[type=search]:focus { outline: 2px solid #7eb3ea; border-color: #7eb3ea; }
        .mod-btn { border: 1px solid #cfd8e3; background: #fff; color: #0f203c; padding: 8px 14px; border-radius: 10px; font-family: inherit; font-size: 13px; font-weight: 700; cursor: pointer; text-decoration: none; display: inline-flex; align-items: center; gap: 6px; }
        .mod-btn:hover { background: #f3f4f6; }
        .mod-btn.primary { background: #0f203c; color: #fff; border-color: #0f203c; }
        .mod-btn.primary:hover { background: #111827; }
        .mod-body { overflow: auto; padding: 0 18px; flex: 1 1 auto; min-height: 120px; }
        .grid { width: 100%; border-collapse: collapse; font-size: 14px; }
        .grid th {
            position: sticky; top: 0; background: #f1f5f9; color: #4a5d73; padding: 10px 10px; text-align: right; white-space: nowrap;
            border-bottom: 2px solid #dde4ec; cursor: pointer; user-select: none; z-index: 1;
        }
        .grid th:hover { background: #e8eef5; }
        .grid th .arr { font-size: 10px; margin-inline-start: 4px; color: #0e2a47; }
        .grid td { padding: 9px 10px; border-bottom: 1px solid #eef2f7; vertical-align: middle; }
        .grid tbody tr:hover { background: #f8f9fa; }
        .grid td.num { font-variant-numeric: tabular-nums; direction: ltr; text-align: right; }
        .grid td.muted { color: #94a3b8; }
        .mod-empty { padding: 36px 0; text-align: center; color: #94a3b8; font-size: 14px; }
        .mod-empty i { display: block; font-size: 32px; margin-bottom: 8px; }
        .mod-foot { display: flex; align-items: center; justify-content: space-between; gap: 10px; flex-wrap: wrap; padding: 12px 18px; border-top: 1px solid #eef2f7; font-size: 12px; color: #6b7c90; }
        .pager { display: flex; align-items: center; gap: 8px; }
        .pager select { padding: 4px 6px; border: 1px solid #cfd8e3; border-radius: 8px; font-family: inherit; }
        .pager button { border: 1px solid #cfd8e3; background: #fff; border-radius: 8px; padding: 4px 10px; cursor: pointer; font-family: inherit; }
        .pager button:disabled { opacity: .4; cursor: default; }

        @keyframes dashFade { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: none; } }
        @keyframes modFade { from { opacity: 0; } to { opacity: 1; } }
        @keyframes modPop { from { opacity: 0; transform: translateY(14px) scale(.98); } to { opacity: 1; transform: none; } }

        /* ====== Responsive ====== */
        @media (max-width: 1200px) { .kpi-grid { grid-template-columns: repeat(4, 1fr); } .dash-grid { grid-template-columns: repeat(2, 1fr); } }
        @media (max-width: 900px)  { .kpi-grid { grid-template-columns: repeat(2, 1fr); } .dash-grid, .dash-grid.two { grid-template-columns: 1fr; } }
        @media (max-width: 480px)  {
            .dash-header h2 { font-size: 18px; }
            .kpi { padding: 12px; } .kpi .kpi-num { font-size: 24px; } .kpi .kpi-name { font-size: 13px; }
            .chart-wrapper { height: 240px; } .chart-wrapper.tall { height: 280px; }
            .chart-card { padding: 12px; border-radius: 12px; }
            .mod-overlay { padding: 0; align-items: flex-end; }
            .mod-box { max-height: 96vh; border-radius: 18px 18px 0 0; }
        }
        @media (prefers-reduced-motion: reduce) { .kpi, .chart-card, .mod-overlay.open, .mod-box { animation: none; } .kpi { transition: none; } }
        @media print { .no-print, .mod-overlay { display: none !important; } .kpi, .chart-card { box-shadow: none; border: 1px solid #d9e0e8; animation: none; } }
    </style>

    <div class="dash">

        <div class="dash-header">
            <h2><i class="fas fa-chart-pie"></i> لوحة التحكم - نظام إدارة الأسطول</h2>
            <div class="hdr-side">
                <span class="stamp" id="stamp"></span>
                <button type="button" class="hdr-btn no-print" onclick="window.location.reload();"><i class="fas fa-sync-alt"></i> تحديث</button>
                <button type="button" class="hdr-btn no-print" onclick="window.print();"><i class="fas fa-print"></i> طباعة</button>
                <div class="hello">مرحباً، <%: AuthHelper.CurrentUserName %></div>
            </div>
        </div>

        <!-- Needs attention (each alert opens the related summary) -->
        <asp:PlaceHolder ID="ph_alert_docs" runat="server">
<div id="alertDocs" class="dash-alert danger" data-open="docs">
            <i class="fas fa-exclamation-triangle"></i>
            <span>يوجد <b id="alertDocsCount">0</b> وثيقة (ترخيص / فحص فني / تأمين) منتهية أو تنتهي خلال 30 يوماً</span>
            <span class="go">عرض التفاصيل ‹</span>
        </div>
</asp:PlaceHolder>
        <asp:PlaceHolder ID="ph_alert_drivers" runat="server">
<div id="alertDrivers" class="dash-alert danger" data-open="drivers">
            <i class="fas fa-id-card"></i>
            <span>يوجد <b id="alertDriversCount">0</b> رخصة قيادة منتهية أو تنتهي خلال 30 يوماً</span>
            <span class="go">عرض التفاصيل ‹</span>
        </div>
</asp:PlaceHolder>
        <asp:PlaceHolder ID="ph_alert_routes" runat="server">
<div id="expiringAlert" class="dash-alert" data-open="routes">
            <i class="fas fa-exclamation-triangle"></i>
            <span>يوجد <b id="expiringCount">0</b> خط على وشك الانتهاء خلال 30 يوماً</span>
            <span class="go">عرض التفاصيل ‹</span>
        </div>
</asp:PlaceHolder>

        <!-- KPI cards: one per application module. Press a card to open its summary grid. -->
        <div class="section-hint">اضغط على أي بطاقة لعرض ملخص تفصيلي لها في جدول</div>
        <div class="kpi-grid">
            <asp:PlaceHolder ID="ph_kpi_vehicles" runat="server">
<div class="kpi k1" data-mod="vehicles" role="button" tabindex="0"><i class="fas fa-car kpi-ico"></i><div class="kpi-num" id="kpiVehicles">0</div><div class="kpi-name">إجمالي المركبات</div><div class="kpi-sub" id="kpiVehiclesSub">المركبات المسجلة</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_routes" runat="server">
<div class="kpi k2" data-mod="routes" role="button" tabindex="0"><i class="fas fa-route kpi-ico"></i><div class="kpi-num" id="kpiRoutes">0</div><div class="kpi-name">الخطوط النشطة</div><div class="kpi-sub">سيارات وسائقون مسكّنون على الخطوط</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_drivers" runat="server">
<div class="kpi k3" data-mod="drivers" role="button" tabindex="0"><i class="fas fa-id-badge kpi-ico"></i><div class="kpi-num" id="kpiDrivers">0</div><div class="kpi-name">السائقون النشطون</div><div class="kpi-sub">&nbsp;</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_subscribers" runat="server">
<div class="kpi k4" data-mod="subscribers" role="button" tabindex="0"><i class="fas fa-users kpi-ico"></i><div class="kpi-num" id="kpiSubscribers">0</div><div class="kpi-name">المشتركون</div><div class="kpi-sub">اشتراكات سارية حالياً</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_trips" runat="server">
<div class="kpi k9" data-mod="trips" role="button" tabindex="0"><i class="fas fa-road kpi-ico"></i><div class="kpi-num" id="kpiTrips">0</div><div class="kpi-name">أوامر التشغيل (الرحلات)</div><div class="kpi-sub" id="kpiTripsSub">آخر 30 يوماً</div><div class="kpi-delta" id="dTrips"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_employees" runat="server">
<div class="kpi k10" data-mod="employees" role="button" tabindex="0"><i class="fas fa-user-tie kpi-ico"></i><div class="kpi-num" id="kpiEmployees">0</div><div class="kpi-name">المستخدمين للنظام</div><div class="kpi-sub" id="kpiEmployeesSub">&nbsp;</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_maint" runat="server">
<div class="kpi k5" data-mod="maint" role="button" tabindex="0"><i class="fas fa-wrench kpi-ico"></i><div class="kpi-num" id="kpiMaint">0</div><div class="kpi-name">عمليات الصيانة</div><div class="kpi-sub" id="kpiMaintSub">آخر 30 يوماً</div><div class="kpi-delta" id="dMaint"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_fuel" runat="server">
<div class="kpi k6" data-mod="fuel" role="button" tabindex="0"><i class="fas fa-gas-pump kpi-ico"></i><div class="kpi-num" id="kpiFuel">0</div><div class="kpi-name">استهلاك الوقود (لتر)</div><div class="kpi-sub">آخر 30 يوماً</div><div class="kpi-delta" id="dFuel"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_fuelcards" runat="server">
<div class="kpi k11" data-mod="fuelcards" role="button" tabindex="0"><i class="fas fa-credit-card kpi-ico"></i><div class="kpi-num" id="kpiFuelCards">0</div><div class="kpi-name">بطاقات الوقود</div><div class="kpi-sub" id="kpiFuelCardsSub">&nbsp;</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_viol" runat="server">
<div class="kpi k7" data-mod="viol" role="button" tabindex="0"><i class="fas fa-gavel kpi-ico"></i><div class="kpi-num" id="kpiViol">0</div><div class="kpi-name">المخالفات المرورية</div><div class="kpi-sub" id="kpiViolSub">آخر 30 يوماً</div><div class="kpi-delta" id="dViol"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_docs" runat="server">
<div class="kpi k8" data-mod="docs" role="button" tabindex="0"><i class="fas fa-exclamation-triangle kpi-ico"></i><div class="kpi-num" id="kpiDocs">0</div><div class="kpi-name">وثائق المركبات (ترخيص وتأمين) تحتاج تجديد</div><div class="kpi-sub">منتهية أو خلال 30 يوماً</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_tolls" runat="server">
<div class="kpi k12" data-mod="tolls" role="button" tabindex="0"><i class="fas fa-coins kpi-ico"></i><div class="kpi-num" id="kpiTolls">0</div><div class="kpi-name">رسوم البوابات (ج.م)</div><div class="kpi-sub" id="kpiTollsSub">آخر 30 يوماً</div><div class="kpi-delta"></div><div class="kpi-more">عرض الملخص ‹</div></div>
</asp:PlaceHolder>
        </div>

        <!-- ===== Overview (the original charts) ===== -->
        <asp:PlaceHolder ID="ph_title_overview" runat="server"><div class="section-title"><i class="fas fa-th-large"></i> نظرة عامة</div></asp:PlaceHolder>
        <div class="dash-grid">

            <asp:PlaceHolder ID="ph_chart_employees" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>توزيع المستخدمين علي المهام</span>
                    <span class="stats-badge badge-red">إجمالي: <asp:Label ID="lblTotalEmployees" runat="server" Text="0"></asp:Label></span></div>
                <div class="chart-wrapper"><canvas id="employeeChart"></canvas></div>
                <div class="chart-legend" id="employeeLegend"></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_vehicle_types" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>توزيع المركبات حسب النوع</span>
                    <span class="stats-badge badge-white">إجمالي: <asp:Label ID="lblTotalVehicles" runat="server" Text="0"></asp:Label></span></div>
                <div class="chart-wrapper"><canvas id="vehicleTypeChart"></canvas></div>
                <div class="chart-legend" id="vehicleLegend"></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_vehicle_status" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>حالة المركبات</span></div>
                <div class="chart-wrapper"><canvas id="vehicleStatusChart"></canvas></div>
                <div class="chart-legend" id="vehicleStatusLegend"></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_maintenance_types" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>أنواع الصيانة</span></div>
                <div class="chart-wrapper"><canvas id="maintenanceChart"></canvas></div>
                <div class="chart-legend" id="maintenanceLegend"></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_routes" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>أداء الخطوط</span><small>أكثر الخطوط نشاطاً حسب عدد المركبات</small></div>
                <div class="chart-wrapper"><canvas id="routesChart"></canvas></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_drivers" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>أداء السائقين</span><small>أكثر السائقين تنفيذاً للرحلات خلال 30 يوماً</small></div>
                <div class="chart-wrapper"><canvas id="driverChart"></canvas></div>
            </div>
</asp:PlaceHolder>
        </div>

        <!-- ===== Monthly analysis ===== -->
        <asp:PlaceHolder ID="ph_title_monthly" runat="server"><div class="section-title"><i class="fas fa-chart-line"></i> التحليل الشهري (آخر 12 شهراً)</div></asp:PlaceHolder>
        <div class="dash-grid two">

            <asp:PlaceHolder ID="ph_chart_maint_monthly" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>الصيانة: العدد والتكلفة</span></div>
                <div class="chart-wrapper tall"><canvas id="maintMonthlyChart"></canvas></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_fuel_monthly" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>استهلاك الوقود</span><small>باللتر وعدد العمليات</small></div>
                <div class="chart-wrapper tall"><canvas id="fuelMonthlyChart"></canvas></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_viol_monthly" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>المخالفات المرورية</span><small>العدد وقيمة المخالفات</small></div>
                <div class="chart-wrapper tall"><canvas id="violMonthlyChart"></canvas></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_subscriptions" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>اشتراكات الخطوط الجديدة</span><small>عدد الاشتراكات وعدد المركبات</small></div>
                <div class="chart-wrapper tall"><canvas id="trendsChart"></canvas></div>
            </div>
</asp:PlaceHolder>
        </div>

        <!-- ===== Documents & alerts ===== -->
        <asp:PlaceHolder ID="ph_title_docs" runat="server"><div class="section-title"><i class="fas fa-file-alt"></i> الوثائق والتنبيهات</div></asp:PlaceHolder>
        <div class="dash-grid two">

            <asp:PlaceHolder ID="ph_chart_docs" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>حالة الوثائق</span><small>عدد المركبات حسب موعد الانتهاء</small></div>
                <div class="chart-wrapper tall"><canvas id="docsChart"></canvas></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_chart_top_fuel" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>أعلى 5 مركبات استهلاكاً للوقود</span><small>آخر 90 يوماً (لتر)</small></div>
                <div class="chart-wrapper tall"><canvas id="topFuelChart"></canvas></div>
            </div>
</asp:PlaceHolder>

            <asp:PlaceHolder ID="ph_table_expiring" runat="server">
<div class="chart-card" style="grid-column: 1 / -1;">
                <div class="chart-title"><span>تراخيص منتهية أو تنتهي خلال 30 يوماً</span></div>
                <div id="expListBox"></div>
            </div>
</asp:PlaceHolder>
        </div>

    </div>

    <!-- Summary window: filled by JavaScript when a KPI card is pressed -->
    <div class="mod-overlay" id="modOverlay" aria-hidden="true">
        <div class="mod-box" role="dialog" aria-modal="true" aria-labelledby="modTitle">
            <div class="mod-head" id="modHead">
                <div class="mod-title"><i id="modIcon" class="fas"></i><span id="modTitle"></span></div>
                <button type="button" class="mod-close" id="modClose" aria-label="إغلاق">&times;</button>
            </div>
            <div class="mod-stats" id="modStats"></div>
            <div class="mod-tools">
                <input type="search" id="modSearch" placeholder="بحث داخل الجدول..." aria-label="بحث" />
                <button type="button" class="mod-btn" id="modCsv"><i class="fas fa-file-export"></i> تصدير Excel / CSV</button>
                <a class="mod-btn primary" id="modLink" href="#" style="display:none"><i class="fas fa-external-link-alt"></i> فتح الصفحة الكاملة</a>
            </div>
            <div class="mod-body">
                <table class="grid" id="modTable"><thead></thead><tbody></tbody></table>
                <div class="mod-empty" id="modEmpty" style="display:none"><i class="fas fa-inbox"></i>لا توجد بيانات مطابقة</div>
            </div>
            <div class="mod-foot">
                <span id="modInfo"></span>
                <div class="pager">
                    <label for="modPer">عدد الصفوف</label>
                    <select id="modPer"><option>10</option><option>25</option><option>50</option></select>
                    <button type="button" id="modPrev" aria-label="السابق">›</button>
                    <span id="modPage"></span>
                    <button type="button" id="modNext" aria-label="التالي">‹</button>
                </div>
            </div>
        </div>
    </div>

    <!-- Hidden fields that carry the data of the original charts -->
    <asp:HiddenField ID="hdnEmployeeData" runat="server" />
    <asp:HiddenField ID="hdnVehicleData" runat="server" />
    <asp:HiddenField ID="hdnMaintenanceData" runat="server" />
    <asp:HiddenField ID="hdnRoutePerformance" runat="server" />
    <asp:HiddenField ID="hdnDriverPerformance" runat="server" />
    <asp:HiddenField ID="hdnVehicleStatus" runat="server" />
    <asp:HiddenField ID="hdnMonthlyTrends" runat="server" />

    <!-- Chart.js is served from this site (works with no internet) -->
    <script src="vendor/chartjs/chart.umd.js"></script>

    <script>
        (function () {
            'use strict';

            var DASH = <%= DashboardJson %>;
            var HID = {
                employees: '<%= hdnEmployeeData.ClientID %>',
                vehicles: '<%= hdnVehicleData.ClientID %>',
                maintenance: '<%= hdnMaintenanceData.ClientID %>',
                routes: '<%= hdnRoutePerformance.ClientID %>',
                drivers: '<%= hdnDriverPerformance.ClientID %>',
                status: '<%= hdnVehicleStatus.ClientID %>'
            };

            // Page opened by the "open full page" button of each summary. Leave '' to hide the button.
            var MOD_CFG = {
                vehicles:    { icon: 'fa-car',                  cls: 'k1',  link: 'vehicle_management.aspx' },
                routes:      { icon: 'fa-route',                cls: 'k2',  link: 'routes_management.aspx' },
                drivers:     { icon: 'fa-id-badge',             cls: 'k3',  link: 'driver_register.aspx' },
                subscribers: { icon: 'fa-users',                cls: 'k4',  link: 'subscribers_management.aspx' },
                trips:       { icon: 'fa-road',                 cls: 'k9',  link: 'DriverTripEntry.aspx' },
                employees:   { icon: 'fa-user-tie',             cls: 'k10', link: 'lookup_management.aspx' },
                maint:       { icon: 'fa-wrench',               cls: 'k5',  link: '' },
                fuel:        { icon: 'fa-gas-pump',             cls: 'k6',  link: 'fuel_entry.aspx' },
                fuelcards:   { icon: 'fa-credit-card',          cls: 'k11', link: 'lookup_management.aspx' },
                viol:        { icon: 'fa-gavel',                cls: 'k7',  link: '' },
                docs:        { icon: 'fa-exclamation-triangle', cls: 'k8',  link: 'vehicle_management.aspx' },
                tolls:       { icon: 'fa-coins',                cls: 'k12', link: '' }
            };

            function el(id) { return document.getElementById(id); }
            function setText(id, v) { var e = el(id); if (e) e.textContent = v; }
            function num(n) { return Number(n || 0).toLocaleString('en-US', { maximumFractionDigits: 1 }); }
            function sum(a) { var s = 0; for (var i = 0; i < (a || []).length; i++) s += Number(a[i] || 0); return s; }
            function hidden(id, fallback) {
                try { var e = el(id); return (e && e.value) ? JSON.parse(e.value) : fallback; } catch (x) { return fallback; }
            }
            function noData(canvasId) {
                var c = el(canvasId); if (!c || !c.parentNode) return;
                c.parentNode.innerHTML = '<div class="no-data"><i class="fas fa-chart-pie"></i><span>لا توجد بيانات لعرضها</span></div>';
            }

            // % change versus the previous 30 days
            function delta(id, cur, prev, upIsGood) {
                var e = el(id); if (!e) return;
                cur = Number(cur || 0); prev = Number(prev || 0);
                if (!cur && !prev) return;
                var txt;
                if (!prev) txt = '▲ جديد هذا الشهر';
                else {
                    var p = (cur - prev) / prev * 100;
                    if (Math.abs(p) < 0.5) txt = '■ ثابت مقارنة بالشهر السابق';
                    else txt = (p > 0 ? '▲ ' : '▼ ') + Math.abs(p).toFixed(0) + '% عن الـ30 يوماً السابقة';
                }
                e.innerHTML = '<span></span>'; e.firstChild.textContent = txt;
            }

            // ---------- header stamp ----------
            (function () {
                var d = new Date(), p = function (n) { return (n < 10 ? '0' : '') + n; };
                setText('stamp', 'آخر تحديث: ' + d.getFullYear() + '/' + p(d.getMonth() + 1) + '/' + p(d.getDate()) + ' ' + p(d.getHours()) + ':' + p(d.getMinutes()));
            })();

            // ---------- KPI cards ----------
            var K = DASH.kpi || {};
            var MOD = DASH.modules || {};
            setText('kpiVehicles', num(K.vehicles));
            setText('kpiRoutes', num(K.routes));
            setText('kpiDrivers', num(K.drivers));
            setText('kpiSubscribers', num(K.subscribers));
            setText('kpiTrips', num(K.trips30));
            setText('kpiTripsSub', 'اليوم: ' + num(K.tripsToday) + ' • آخر 30 يوماً');
            setText('kpiEmployees', num(K.employees));
            setText('kpiEmployeesSub', 'منهم ' + num(K.empDrivers) + ' سائق');
            setText('kpiMaint', num(K.maint30));
            setText('kpiMaintSub', 'بتكلفة ' + num(K.maintCost30) + ' ج.م - آخر 30 يوماً');
            setText('kpiFuel', num(K.fuel30));
            setText('kpiFuelCards', num(K.fuelCards));
            setText('kpiFuelCardsSub', 'الرصيد: ' + num(K.cardLiters) + ' لتر • ' + num(K.cardCubic) + ' م³');
            setText('kpiViol', num(K.viol30));
            setText('kpiViolSub', 'بقيمة ' + num(K.violAmt30) + ' ج.م - آخر 30 يوماً');
            setText('kpiDocs', num(K.docsAlert));
            setText('kpiTolls', num(K.tolls30));
            setText('kpiTollsSub', num(K.tollsCount30) + ' عملية دفع - آخر 30 يوماً');
            delta('dTrips', K.trips30, K.tripsPrev, true);
            delta('dMaint', K.maint30, K.maintPrev, false);
            delta('dFuel', K.fuel30, K.fuelPrev, false);
            delta('dViol', K.viol30, K.violPrev, false);

            if (Number(K.docsAlert) > 0 && el('alertDocs')) { setText('alertDocsCount', num(K.docsAlert)); el('alertDocs').classList.add('show'); }
            if (Number(K.expiringDrivers) > 0 && el('alertDrivers')) { setText('alertDriversCount', num(K.expiringDrivers)); el('alertDrivers').classList.add('show'); }
            if (Number(K.expiringRoutes) > 0 && el('expiringAlert')) { setText('expiringCount', num(K.expiringRoutes)); el('expiringAlert').classList.add('show'); }

            // ---------- summary window ----------
            var S = null, lastFocus = null;

            function cellText(c) { return (c && typeof c === 'object') ? c.t : c; }
            function isNum(t) { return t === 'num' || t === 'money'; }
            function fmtCell(t, v) {
                if (v === null || v === undefined || v === '') return '—';
                if (t === 'money') return Number(v).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
                if (t === 'num') return Number(v).toLocaleString('en-US', { maximumFractionDigits: 2 });
                return String(v);
            }
            function sortKey(t, c) {
                var v = cellText(c);
                if (v === null || v === undefined || v === '') return null;
                return isNum(t) ? Number(v) : String(v);
            }

            function visibleRows() {
                var rows = S.m.rows.slice();
                if (S.q) {
                    var q = S.q.toLowerCase();
                    rows = rows.filter(function (r) {
                        return r.some(function (c) { var t = cellText(c); return t !== null && t !== undefined && String(t).toLowerCase().indexOf(q) > -1; });
                    });
                }
                if (S.si >= 0) {
                    var t = S.m.cols[S.si].t;
                    rows.sort(function (a, b) {
                        var x = sortKey(t, a[S.si]), y = sortKey(t, b[S.si]);
                        if (x === null && y === null) return 0;
                        if (x === null) return 1;
                        if (y === null) return -1;
                        return (x < y ? -1 : x > y ? 1 : 0) * S.dir;
                    });
                }
                return rows;
            }

            function renderHead() {
                var thead = el('modTable').tHead; thead.innerHTML = '';
                var tr = document.createElement('tr');
                S.m.cols.forEach(function (c, i) {
                    var th = document.createElement('th'); th.textContent = c.l; th.title = 'اضغط للترتيب';
                    if (i === S.si) { var a = document.createElement('span'); a.className = 'arr'; a.textContent = S.dir === 1 ? '▲' : '▼'; th.appendChild(a); }
                    th.addEventListener('click', function () {
                        if (S.si === i) S.dir = -S.dir; else { S.si = i; S.dir = 1; }
                        S.page = 1; renderHead(); renderBody();
                    });
                    tr.appendChild(th);
                });
                thead.appendChild(tr);
            }

            function renderBody() {
                var rows = visibleRows(), cols = S.m.cols;
                var pages = Math.max(1, Math.ceil(rows.length / S.per));
                if (S.page > pages) S.page = pages;
                var from = (S.page - 1) * S.per, slice = rows.slice(from, from + S.per);
                var tb = el('modTable').tBodies[0]; tb.innerHTML = '';
                slice.forEach(function (r) {
                    var tr = document.createElement('tr');
                    cols.forEach(function (c, i) {
                        var td = document.createElement('td'), v = r[i];
                        if (v && typeof v === 'object') {
                            var p = document.createElement('span'); p.className = 'pill ' + (v.c || 'gray'); p.textContent = v.t; td.appendChild(p);
                        } else {
                            td.textContent = fmtCell(c.t, v);
                            if (isNum(c.t)) td.className = 'num';
                            if (v === null || v === undefined || v === '') td.className = (td.className + ' muted').trim();
                        }
                        tr.appendChild(td);
                    });
                    tb.appendChild(tr);
                });
                el('modEmpty').style.display = rows.length ? 'none' : 'block';
                el('modTable').style.display = rows.length ? '' : 'none';
                var info = rows.length ? ('عرض ' + (from + 1) + ' - ' + (from + slice.length) + ' من ' + rows.length) : '';
                if (S.m.rows.length >= (S.m.limit || 100)) info += (info ? ' • ' : '') + 'يتم عرض أحدث ' + S.m.limit + ' سجل - افتح الصفحة الكاملة للمزيد';
                setText('modInfo', info);
                setText('modPage', S.page + ' / ' + pages);
                el('modPrev').disabled = S.page <= 1;
                el('modNext').disabled = S.page >= pages;
            }

            function openModule(id) {
                var m = MOD[id], cfg = MOD_CFG[id] || {};
                if (!m) return;
                lastFocus = document.activeElement;
                S = { id: id, m: m, q: '', si: -1, dir: 1, page: 1, per: Number(el('modPer').value) || 10 };
                el('modHead').className = 'mod-head ' + (cfg.cls || 'k1');
                el('modIcon').className = 'fas ' + (cfg.icon || 'fa-chart-pie');
                setText('modTitle', m.title);
                el('modSearch').value = '';

                var box = el('modStats'); box.innerHTML = '';
                (m.stats || []).forEach(function (s) {
                    var d = document.createElement('div'); d.className = 'mstat ' + (s.c || '');
                    var b = document.createElement('b'); b.textContent = (typeof s.v === 'number') ? num(s.v) : s.v;
                    if (s.u) { var u = document.createElement('em'); u.textContent = s.u; b.appendChild(u); }
                    var l = document.createElement('span'); l.textContent = s.l;
                    d.appendChild(b); d.appendChild(l); box.appendChild(d);
                });

                var link = el('modLink');
                if (cfg.link) { link.href = cfg.link; link.style.display = ''; } else { link.style.display = 'none'; }

                renderHead(); renderBody();
                var ov = el('modOverlay'); ov.classList.add('open'); ov.setAttribute('aria-hidden', 'false');
                document.body.classList.add('mod-lock');
                el('modClose').focus();
            }

            function closeModule() {
                var ov = el('modOverlay'); ov.classList.remove('open'); ov.setAttribute('aria-hidden', 'true');
                document.body.classList.remove('mod-lock'); S = null;
                if (lastFocus && lastFocus.focus) lastFocus.focus();
            }

            function exportCsv() {
                if (!S) return;
                var rows = visibleRows(), cols = S.m.cols;
                function q(v) {
                    v = (v === null || v === undefined) ? '' : String(v);
                    if (/^[=+\-@]/.test(v)) v = "'" + v;   // spreadsheet formula injection guard
                    return '"' + v.replace(/"/g, '""') + '"';
                }
                var lines = [cols.map(function (c) { return q(c.l); }).join(',')];
                rows.forEach(function (r) { lines.push(r.map(function (c, i) { return q(cellText(c)); }).join(',')); });
                var blob = new Blob(['﻿' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
                var a = document.createElement('a'), d = new Date();
                a.href = URL.createObjectURL(blob);
                a.download = S.id + '_' + d.getFullYear() + (d.getMonth() + 1) + d.getDate() + '.csv';
                document.body.appendChild(a); a.click(); document.body.removeChild(a);
                setTimeout(function () { URL.revokeObjectURL(a.href); }, 1000);
            }

            // wire-up
            var cards = document.querySelectorAll('.kpi[data-mod]');
            Array.prototype.forEach.call(cards, function (c) {
                var id = c.getAttribute('data-mod');
                c.addEventListener('click', function () { openModule(id); });
                c.addEventListener('keydown', function (e) { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); openModule(id); } });
            });
            Array.prototype.forEach.call(document.querySelectorAll('.dash-alert[data-open]'), function (a) {
                a.addEventListener('click', function () { openModule(a.getAttribute('data-open')); });
            });
            el('modClose').addEventListener('click', closeModule);
            el('modOverlay').addEventListener('click', function (e) { if (e.target === this) closeModule(); });
            document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && S) closeModule(); });
            el('modSearch').addEventListener('input', function () { if (!S) return; S.q = this.value; S.page = 1; renderBody(); });
            el('modPer').addEventListener('change', function () { if (!S) return; S.per = Number(this.value) || 10; S.page = 1; renderBody(); });
            el('modPrev').addEventListener('click', function () { if (S && S.page > 1) { S.page--; renderBody(); } });
            el('modNext').addEventListener('click', function () { if (S) { S.page++; renderBody(); } });
            el('modCsv').addEventListener('click', exportCsv);

            // ---------- charts ----------
            if (typeof Chart === 'undefined') {
                var boxes = document.querySelectorAll('.chart-wrapper');
                for (var b = 0; b < boxes.length; b++) boxes[b].innerHTML = '<div class="no-data"><i class="fas fa-triangle-exclamation"></i><span>تعذر تحميل مكتبة الرسوم (vendor/chartjs/chart.umd.js)</span></div>';
            } else {
                Chart.defaults.font.family = "'Segoe UI', Tahoma, sans-serif";
                Chart.defaults.font.size = 12;
                Chart.defaults.color = '#4a5d73';
                Chart.defaults.plugins.legend.rtl = true;
                Chart.defaults.plugins.legend.textDirection = 'rtl';
                Chart.defaults.plugins.legend.labels.usePointStyle = true;
                Chart.defaults.plugins.tooltip.rtl = true;
                Chart.defaults.plugins.tooltip.textDirection = 'rtl';
                Chart.defaults.plugins.tooltip.backgroundColor = 'rgba(15,32,60,.9)';
            }

            if (typeof Chart === 'undefined') return;

            // ---------- helpers ----------
            function legend(id, labels, values, colors, total) {
                var box = el(id); if (!box) return; box.innerHTML = '';
                for (var i = 0; i < labels.length; i++) {
                    var pct = total > 0 ? (values[i] / total * 100).toFixed(1) : '0.0';
                    var item = document.createElement('div'); item.className = 'legend-item';
                    var dot = document.createElement('span'); dot.className = 'legend-color'; dot.style.background = colors[i % colors.length];
                    var txt = document.createElement('span'); txt.textContent = labels[i] + ': ' + values[i] + ' (' + pct + '%)';
                    item.appendChild(dot); item.appendChild(txt); box.appendChild(item);
                }
            }

            function pie(canvasId, legendId, d, type, unit) {
                if (!el(canvasId)) return;   // card not given to this role
                if (!d || !d.labels || !d.labels.length || sum(d.values) === 0) { noData(canvasId); return; }
                var total = d.total || sum(d.values);
                var opts = {
                    responsive: true, maintainAspectRatio: false,
                    plugins: {
                        legend: { display: false },
                        tooltip: { callbacks: { label: function (c) {
                            var v = c.raw; return c.label + ': ' + v + ' ' + unit + ' (' + (total > 0 ? (v / total * 100).toFixed(1) : 0) + '%)';
                        } } }
                    }
                };
                if (type === 'doughnut') opts.cutout = '62%';
                new Chart(el(canvasId).getContext('2d'), {
                    type: type,
                    data: { labels: d.labels, datasets: [{ data: d.values, backgroundColor: d.colors, borderWidth: 0 }] },
                    options: opts
                });
                legend(legendId, d.labels, d.values, d.colors, total);
            }

            function barLine(canvasId, labels, barLabel, barData, barColor, lineLabel, lineData, lineColor, barTitle, lineTitle) {
                if (!el(canvasId)) return;   // card not given to this role
                if (sum(barData) === 0 && sum(lineData) === 0) { noData(canvasId); return; }
                new Chart(el(canvasId).getContext('2d'), {
                    type: 'bar',
                    data: { labels: labels, datasets: [
                        { type: 'bar', label: barLabel, data: barData, backgroundColor: barColor, borderRadius: 6, yAxisID: 'y', order: 2 },
                        { type: 'line', label: lineLabel, data: lineData, borderColor: lineColor, backgroundColor: lineColor, tension: 0.35, pointRadius: 3, yAxisID: 'y1', order: 1 }
                    ] },
                    options: {
                        responsive: true, maintainAspectRatio: false,
                        interaction: { mode: 'index', intersect: false },
                        scales: {
                            x: { grid: { display: false }, ticks: { maxRotation: 60, autoSkip: true } },
                            y: { beginAtZero: true, position: 'left', title: { display: true, text: barTitle } },
                            y1: { beginAtZero: true, position: 'right', grid: { drawOnChartArea: false }, title: { display: true, text: lineTitle }, ticks: { precision: 0 } }
                        },
                        plugins: { legend: { position: 'top' } }
                    }
                });
            }

            // ---------- 1) overview charts ----------
            pie('employeeChart', 'employeeLegend', hidden(HID.employees, null), 'doughnut', 'موظف');
            pie('vehicleTypeChart', 'vehicleLegend', hidden(HID.vehicles, null), 'doughnut', 'سيارة');
            pie('vehicleStatusChart', 'vehicleStatusLegend', hidden(HID.status, null), 'pie', 'سيارة');
            pie('maintenanceChart', 'maintenanceLegend', hidden(HID.maintenance, null), 'doughnut', 'طلب');

            var routesData = hidden(HID.routes, null);
            if (!el('routesChart')) { /* card not given */ } else if (routesData && routesData.labels && routesData.labels.length && sum(routesData.values) + sum(routesData.subscribers) > 0) {
                new Chart(el('routesChart').getContext('2d'), {
                    type: 'bar',
                    data: { labels: routesData.labels, datasets: [{ label: 'عدد المركبات', data: routesData.values, backgroundColor: '#0e2a47', borderRadius: 8 }] },
                    options: {
                        responsive: true, maintainAspectRatio: false,
                        scales: { x: { grid: { display: false } }, y: { beginAtZero: true, ticks: { precision: 0 } } },
                        plugins: { legend: { position: 'top' }, tooltip: { callbacks: { afterBody: function (c) {
                            return 'المشتركين: ' + ((routesData.subscribers || [])[c[0].dataIndex] || 0);
                        } } } }
                    }
                });
            } else { noData('routesChart'); }

            var driverData = hidden(HID.drivers, null);
            if (!el('driverChart')) { /* card not given */ } else if (driverData && driverData.labels && driverData.labels.length) {
                new Chart(el('driverChart').getContext('2d'), {
                    type: 'bar',
                    data: { labels: driverData.labels, datasets: [{ label: 'عدد الرحلات', data: driverData.values, backgroundColor: '#059669', borderRadius: 8 }] },
                    options: {
                        responsive: true, maintainAspectRatio: false, indexAxis: 'y',
                        scales: { y: { grid: { display: false } }, x: { beginAtZero: true, ticks: { precision: 0 } } },
                        plugins: { legend: { position: 'top' } }
                    }
                });
            } else { noData('driverChart'); }

            // ---------- 2) monthly charts ----------
            var M = DASH.months || [];
            var mt = DASH.maint || {}, fu = DASH.fuel || {}, vi = DASH.viol || {}, sb = DASH.subs || {};
            barLine('maintMonthlyChart', M, 'التكلفة (ج.م)', mt.cost || [], '#d97706', 'عدد العمليات', mt.count || [], '#0e2a47', 'التكلفة', 'العدد');
            barLine('fuelMonthlyChart', M, 'اللترات', fu.liters || [], '#1a558f', 'عدد العمليات', fu.ops || [], '#059669', 'لتر', 'العمليات');
            barLine('violMonthlyChart', M, 'قيمة المخالفات (ج.م)', vi.amount || [], '#4a5568', 'عدد المخالفات', vi.count || [], '#0e2a47', 'القيمة', 'العدد');

            if (!el('trendsChart')) { /* card not given */ }
            else if (sum(sb.count) === 0 && sum(sb.vehicles) === 0) { noData('trendsChart'); }
            else {
                new Chart(el('trendsChart').getContext('2d'), {
                    type: 'line',
                    data: { labels: M, datasets: [
                        { label: 'اشتراكات جديدة', data: sb.count || [], borderColor: '#059669', backgroundColor: 'rgba(5,150,105,.12)', tension: 0.4, fill: true },
                        { label: 'مركبات مشتركة', data: sb.vehicles || [], borderColor: '#0e2a47', backgroundColor: 'rgba(14,42,71,.10)', tension: 0.4, fill: true }
                    ] },
                    options: {
                        responsive: true, maintainAspectRatio: false, interaction: { mode: 'index', intersect: false },
                        scales: { x: { grid: { display: false }, ticks: { maxRotation: 60, autoSkip: true } }, y: { beginAtZero: true, ticks: { precision: 0 } } },
                        plugins: { legend: { position: 'top' } }
                    }
                });
            }

            // ---------- 3) documents ----------
            var DOC = DASH.docs;
            if (!el('docsChart')) { /* card not given */ }
            else if (!DOC || (sum(DOC.expired) + sum(DOC.d30) + sum(DOC.d90)) === 0) { noData('docsChart'); }
            else {
                new Chart(el('docsChart').getContext('2d'), {
                    type: 'bar',
                    data: { labels: DOC.labels, datasets: [
                        { label: 'منتهية', data: DOC.expired, backgroundColor: '#dc2626', borderRadius: 4 },
                        { label: 'تنتهي خلال 30 يوماً', data: DOC.d30, backgroundColor: '#d97706', borderRadius: 4 },
                        { label: 'تنتهي خلال 31-90 يوماً', data: DOC.d90, backgroundColor: '#b88a3b', borderRadius: 4 }
                    ] },
                    options: {
                        responsive: true, maintainAspectRatio: false,
                        scales: { x: { stacked: true, grid: { display: false } }, y: { stacked: true, beginAtZero: true, ticks: { precision: 0 } } },
                        plugins: { legend: { position: 'top' } }
                    }
                });
            }

            var TF = DASH.topFuel;
            if (!el('topFuelChart')) { /* card not given */ }
            else if (!TF || !TF.labels || !TF.labels.length) { noData('topFuelChart'); }
            else {
                new Chart(el('topFuelChart').getContext('2d'), {
                    type: 'bar',
                    data: { labels: TF.labels, datasets: [{ label: 'لتر', data: TF.values, backgroundColor: '#1a558f', borderRadius: 8 }] },
                    options: {
                        responsive: true, maintainAspectRatio: false, indexAxis: 'y',
                        scales: { y: { grid: { display: false } }, x: { beginAtZero: true } },
                        plugins: { legend: { display: false } }
                    }
                });
            }

            // ---------- 4) expiring licenses table ----------
            var box = el('expListBox'), list = DASH.expList || [];
            if (box) {
                if (!list.length) {
                    box.innerHTML = '<div class="no-data" style="height:90px"><i class="fas fa-circle-check"></i><span>لا توجد تراخيص منتهية أو قاربت على الانتهاء</span></div>';
                } else {
                    var tbl = document.createElement('table'); tbl.className = 'exp-table';
                    tbl.innerHTML = '<thead><tr><th>رقم السيارة</th><th>تاريخ انتهاء الترخيص</th><th>الحالة</th></tr></thead>';
                    var tb = document.createElement('tbody');
                    list.forEach(function (r) {
                        var tr = document.createElement('tr');
                        var c1 = document.createElement('td'); c1.textContent = r.plate;
                        var c2 = document.createElement('td'); c2.textContent = r.date;
                        var c3 = document.createElement('td'); var pill = document.createElement('span');
                        if (r.days < 0) { pill.className = 'pill expired'; pill.textContent = 'منتهي منذ ' + Math.abs(r.days) + ' يوم'; }
                        else if (r.days === 0) { pill.className = 'pill expired'; pill.textContent = 'ينتهي اليوم'; }
                        else { pill.className = 'pill soon'; pill.textContent = 'باقي ' + r.days + ' يوم'; }
                        c3.appendChild(pill);
                        tr.appendChild(c1); tr.appendChild(c2); tr.appendChild(c3); tb.appendChild(tr);
                    });
                    tbl.appendChild(tb); box.appendChild(tbl);
                }
            }
        })();
    </script>

</asp:Content>
