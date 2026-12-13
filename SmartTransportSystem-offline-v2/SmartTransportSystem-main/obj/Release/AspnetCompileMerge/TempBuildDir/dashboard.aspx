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
            background: linear-gradient(90deg, #ce1126 0%, #ffffff 50%, #000000 100%);
            border-radius: 14px; padding: 16px 20px; margin: 10px 0 18px;
            display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap;
            box-shadow: 0 3px 12px rgba(0,0,0,.08);
        }
        .dash-header h2 { margin: 0; font-size: 22px; font-weight: 800; color: #111; text-shadow: 0 0 6px rgba(255,255,255,.7); }
        .dash-header .hello { font-weight: 700; color: #111; background: rgba(255,255,255,.75); padding: 4px 12px; border-radius: 20px; font-size: 14px; }

        .dash-alert {
            display: none; align-items: center; gap: 10px; border-radius: 10px; padding: 10px 14px; margin-bottom: 10px;
            background: #fff3cd; border: 1px solid #ffc107; color: #7a5b00; font-size: 14px;
        }
        .dash-alert.danger { background: #fde8ea; border-color: #f1aeb5; color: #842029; }
        .dash-alert.show { display: flex; }

        .section-title {
            display: flex; align-items: center; gap: 10px; margin: 26px 0 14px; font-size: 18px; font-weight: 800; color: #1e2a3a;
        }
        .section-title::after { content: ""; flex: 1; height: 2px; background: linear-gradient(90deg, #e5e7eb, transparent); }
        .section-title i { color: #ce1126; }

        /* KPI cards */
        .kpi-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; }
        .kpi {
            border-radius: 16px; padding: 16px; color: #fff; position: relative; overflow: hidden; min-width: 0;
            box-shadow: 0 4px 14px rgba(0,0,0,.12); animation: dashFade .5s ease both;
        }
        .kpi .kpi-ico { position: absolute; left: 12px; top: 10px; font-size: 42px; opacity: .22; }
        .kpi .kpi-num { font-size: 30px; font-weight: 800; line-height: 1.1; }
        .kpi .kpi-name { font-size: 14px; margin-top: 6px; opacity: .95; }
        .kpi .kpi-sub { font-size: 12px; margin-top: 4px; opacity: .85; min-height: 16px; }
        .kpi.k1 { background: linear-gradient(135deg, #ce1126, #ff6b6b); }
        .kpi.k2 { background: linear-gradient(135deg, #17a2b8, #4ecdc4); }
        .kpi.k3 { background: linear-gradient(135deg, #28a745, #20c997); }
        .kpi.k4 { background: linear-gradient(135deg, #6f42c1, #a855f7); }
        .kpi.k5 { background: linear-gradient(135deg, #fd7e14, #ffc107); }
        .kpi.k6 { background: linear-gradient(135deg, #0d6efd, #5aa2ff); }
        .kpi.k7 { background: linear-gradient(135deg, #4a5568, #718096); }
        .kpi.k8 { background: linear-gradient(135deg, #b02a37, #dc3545); }

        /* Chart cards */
        .dash-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 16px; }
        .dash-grid.two { grid-template-columns: repeat(2, 1fr); }
        .chart-card {
            background: #fff; border-radius: 16px; padding: 16px; min-width: 0;
            box-shadow: 0 3px 12px rgba(0,0,0,.08); animation: dashFade .5s ease both;
        }
        .chart-title {
            display: flex; align-items: center; justify-content: space-between; gap: 8px; flex-wrap: wrap;
            font-size: 16px; font-weight: 800; color: #333; padding-bottom: 10px; margin-bottom: 12px; border-bottom: 2px solid #f0f0f0;
        }
        .chart-title small { font-weight: 600; color: #6b7280; font-size: 12px; }
        .chart-wrapper { position: relative; height: 270px; width: 100%; }
        .chart-wrapper.tall { height: 320px; }
        .chart-legend { display: flex; flex-wrap: wrap; justify-content: center; gap: 8px 14px; margin-top: 12px; padding-top: 10px; border-top: 1px solid #f0f0f0; }
        .legend-item { display: flex; align-items: center; gap: 6px; font-size: 12px; }
        .legend-color { width: 12px; height: 12px; border-radius: 4px; flex: 0 0 12px; }
        .stats-badge { display: inline-block; padding: 3px 10px; border-radius: 20px; font-size: 12px; font-weight: 700; }
        .badge-red { background: #ce1126; color: #fff; }
        .badge-white { background: #f0f0f0; color: #333; border: 1px solid #ddd; }
        .no-data { height: 100%; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 8px; color: #9ca3af; font-size: 14px; }
        .no-data i { font-size: 34px; }

        /* expiring table */
        .exp-table { width: 100%; border-collapse: collapse; font-size: 14px; }
        .exp-table th { background: #f8fafc; color: #475569; padding: 8px 10px; text-align: right; border-bottom: 2px solid #e5e7eb; }
        .exp-table td { padding: 8px 10px; border-bottom: 1px solid #eef0f3; }
        .pill { display: inline-block; padding: 2px 10px; border-radius: 20px; font-size: 12px; font-weight: 700; }
        .pill.expired { background: #fde8ea; color: #b02a37; }
        .pill.soon { background: #fff3cd; color: #8a6100; }

        @keyframes dashFade { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: none; } }

        /* ====== Responsive ====== */
        @media (max-width: 1200px) { .kpi-grid { grid-template-columns: repeat(4, 1fr); } .dash-grid { grid-template-columns: repeat(2, 1fr); } }
        @media (max-width: 900px)  { .kpi-grid { grid-template-columns: repeat(2, 1fr); } .dash-grid, .dash-grid.two { grid-template-columns: 1fr; } }
        @media (max-width: 480px)  {
            .dash-header h2 { font-size: 18px; }
            .kpi { padding: 12px; } .kpi .kpi-num { font-size: 24px; } .kpi .kpi-name { font-size: 13px; }
            .chart-wrapper { height: 240px; } .chart-wrapper.tall { height: 280px; }
            .chart-card { padding: 12px; border-radius: 12px; }
        }
        @media (prefers-reduced-motion: reduce) { .kpi, .chart-card { animation: none; } }
    </style>

    <div class="dash">

        <div class="dash-header">
            <h2><i class="fas fa-chart-pie"></i> لوحة التحكم - نظام إدارة الأسطول</h2>
            <div class="hello">مرحباً، <%: AuthHelper.CurrentUserName %></div>
        </div>

        <!-- Alerts -->
        <asp:PlaceHolder ID="ph_alert_docs" runat="server">
<div id="alertDocs" class="dash-alert danger">
            <i class="fas fa-exclamation-triangle"></i>
            <span>يوجد <b id="alertDocsCount">0</b> وثيقة (ترخيص / فحص فني / تأمين) منتهية أو تنتهي خلال 30 يوماً</span>
        </div>
</asp:PlaceHolder>
        <asp:PlaceHolder ID="ph_alert_routes" runat="server">
<div id="expiringAlert" class="dash-alert">
            <i class="fas fa-exclamation-triangle"></i>
            <span>يوجد <b id="expiringCount">0</b> خط على وشك الانتهاء خلال 30 يوماً</span>
        </div>
</asp:PlaceHolder>

        <!-- KPI cards -->
        <div class="kpi-grid">
            <asp:PlaceHolder ID="ph_kpi_vehicles" runat="server">
<div class="kpi k1"><i class="fas fa-car kpi-ico"></i><div class="kpi-num" id="kpiVehicles">0</div><div class="kpi-name">إجمالي المركبات</div><div class="kpi-sub">المركبات المسجلة</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_routes" runat="server">
<div class="kpi k2"><i class="fas fa-route kpi-ico"></i><div class="kpi-num" id="kpiRoutes">0</div><div class="kpi-name">الخطوط النشطة</div><div class="kpi-sub">خطوط سارية حالياً</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_drivers" runat="server">
<div class="kpi k3"><i class="fas fa-id-badge kpi-ico"></i><div class="kpi-num" id="kpiDrivers">0</div><div class="kpi-name">السائقون النشطون</div><div class="kpi-sub">&nbsp;</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_subscribers" runat="server">
<div class="kpi k4"><i class="fas fa-users kpi-ico"></i><div class="kpi-num" id="kpiSubscribers">0</div><div class="kpi-name">إجمالي المشتركين</div><div class="kpi-sub">على الخطوط النشطة</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_maint" runat="server">
<div class="kpi k5"><i class="fas fa-wrench kpi-ico"></i><div class="kpi-num" id="kpiMaint">0</div><div class="kpi-name">عمليات الصيانة</div><div class="kpi-sub">آخر 30 يوماً</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_fuel" runat="server">
<div class="kpi k6"><i class="fas fa-gas-pump kpi-ico"></i><div class="kpi-num" id="kpiFuel">0</div><div class="kpi-name">استهلاك الوقود (لتر)</div><div class="kpi-sub">آخر 30 يوماً</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_viol" runat="server">
<div class="kpi k7"><i class="fas fa-gavel kpi-ico"></i><div class="kpi-num" id="kpiViol">0</div><div class="kpi-name">المخالفات المرورية</div><div class="kpi-sub" id="kpiViolSub">آخر 30 يوماً</div></div>
</asp:PlaceHolder>
            <asp:PlaceHolder ID="ph_kpi_docs" runat="server">
<div class="kpi k8"><i class="fas fa-exclamation-triangle kpi-ico"></i><div class="kpi-num" id="kpiDocs">0</div><div class="kpi-name">وثائق تحتاج تجديد</div><div class="kpi-sub">منتهية أو خلال 30 يوماً</div></div>
</asp:PlaceHolder>
        </div>

        <!-- ===== Overview (the original charts) ===== -->
        <asp:PlaceHolder ID="ph_title_overview" runat="server"><div class="section-title"><i class="fas fa-th-large"></i> نظرة عامة</div></asp:PlaceHolder>
        <div class="dash-grid">

            <asp:PlaceHolder ID="ph_chart_employees" runat="server">
<div class="chart-card">
                <div class="chart-title"><span>توزيع الموظفين حسب الوظيفة</span>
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
                <div class="chart-title"><span>أداء السائقين</span><small>أكثر السائقين نشاطاً خلال الشهر</small></div>
                <div class="chart-wrapper"><canvas id="driverChart"></canvas></div>
            </div>
</asp:PlaceHolder>
        </div>

        <!-- ===== Monthly analysis (new, real data) ===== -->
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

            if (typeof Chart === 'undefined') {
                var boxes = document.querySelectorAll('.chart-wrapper');
                for (var b = 0; b < boxes.length; b++) boxes[b].innerHTML = '<div class="no-data"><i class="fas fa-triangle-exclamation"></i><span>تعذر تحميل مكتبة الرسوم (vendor/chartjs/chart.umd.js)</span></div>';
            } else {
                Chart.defaults.font.family = "'Segoe UI', Tahoma, sans-serif";
                Chart.defaults.font.size = 12;
                Chart.defaults.color = '#475569';
                Chart.defaults.plugins.legend.rtl = true;
                Chart.defaults.plugins.legend.textDirection = 'rtl';
                Chart.defaults.plugins.legend.labels.usePointStyle = true;
                Chart.defaults.plugins.tooltip.rtl = true;
                Chart.defaults.plugins.tooltip.textDirection = 'rtl';
                Chart.defaults.plugins.tooltip.backgroundColor = 'rgba(15,23,42,.9)';
            }

            // ---------- KPI cards ----------
            var K = DASH.kpi || {};
            setText('kpiVehicles', num(K.vehicles));
            setText('kpiRoutes', num(K.routes));
            setText('kpiDrivers', num(K.drivers));
            setText('kpiSubscribers', num(K.subscribers));
            setText('kpiMaint', num(K.maint30));
            setText('kpiFuel', num(K.fuel30));
            setText('kpiViol', num(K.viol30));
            setText('kpiViolSub', 'بقيمة ' + num(K.violAmt30) + ' ج.م - آخر 30 يوماً');
            setText('kpiDocs', num(K.docsAlert));
            if (Number(K.docsAlert) > 0 && el('alertDocs')) { setText('alertDocsCount', num(K.docsAlert)); el('alertDocs').classList.add('show'); }
            if (Number(K.expiringRoutes) > 0 && el('expiringAlert')) { setText('expiringCount', num(K.expiringRoutes)); el('expiringAlert').classList.add('show'); }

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

            // ---------- 1) original charts ----------
            pie('employeeChart', 'employeeLegend', hidden(HID.employees, null), 'doughnut', 'موظف');
            pie('vehicleTypeChart', 'vehicleLegend', hidden(HID.vehicles, null), 'doughnut', 'سيارة');
            pie('vehicleStatusChart', 'vehicleStatusLegend', hidden(HID.status, null), 'pie', 'سيارة');
            pie('maintenanceChart', 'maintenanceLegend', hidden(HID.maintenance, null), 'doughnut', 'طلب');

            var routesData = hidden(HID.routes, null);
            if (!el('routesChart')) { /* card not given */ } else if (routesData && routesData.labels && routesData.labels.length) {
                new Chart(el('routesChart').getContext('2d'), {
                    type: 'bar',
                    data: { labels: routesData.labels, datasets: [{ label: 'عدد المركبات', data: routesData.values, backgroundColor: '#ce1126', borderRadius: 8 }] },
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
                    data: { labels: driverData.labels, datasets: [{ label: 'عدد الرحلات', data: driverData.values, backgroundColor: '#28a745', borderRadius: 8 }] },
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
            barLine('maintMonthlyChart', M, 'التكلفة (ج.م)', mt.cost || [], '#fd7e14', 'عدد العمليات', mt.count || [], '#ce1126', 'التكلفة', 'العدد');
            barLine('fuelMonthlyChart', M, 'اللترات', fu.liters || [], '#0d6efd', 'عدد العمليات', fu.ops || [], '#28a745', 'لتر', 'العمليات');
            barLine('violMonthlyChart', M, 'قيمة المخالفات (ج.م)', vi.amount || [], '#4a5568', 'عدد المخالفات', vi.count || [], '#ce1126', 'القيمة', 'العدد');

            if (!el('trendsChart')) { /* card not given */ }
            else if (sum(sb.count) === 0 && sum(sb.vehicles) === 0) { noData('trendsChart'); }
            else {
                new Chart(el('trendsChart').getContext('2d'), {
                    type: 'line',
                    data: { labels: M, datasets: [
                        { label: 'اشتراكات جديدة', data: sb.count || [], borderColor: '#28a745', backgroundColor: 'rgba(40,167,69,.12)', tension: 0.4, fill: true },
                        { label: 'مركبات مشتركة', data: sb.vehicles || [], borderColor: '#ce1126', backgroundColor: 'rgba(206,17,38,.10)', tension: 0.4, fill: true }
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
                        { label: 'منتهية', data: DOC.expired, backgroundColor: '#dc3545', borderRadius: 4 },
                        { label: 'تنتهي خلال 30 يوماً', data: DOC.d30, backgroundColor: '#fd7e14', borderRadius: 4 },
                        { label: 'تنتهي خلال 31-90 يوماً', data: DOC.d90, backgroundColor: '#ffc107', borderRadius: 4 }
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
                    data: { labels: TF.labels, datasets: [{ label: 'لتر', data: TF.values, backgroundColor: '#0d6efd', borderRadius: 8 }] },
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
