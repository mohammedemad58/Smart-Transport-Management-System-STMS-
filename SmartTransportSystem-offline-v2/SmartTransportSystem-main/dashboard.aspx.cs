using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class dashboard : System.Web.UI.Page
    {
        // JSON for the new charts / KPI cards. Written into the page by dashboard.aspx.
        protected string DashboardJson = "{}";

        // ------------------------------------------------------------------
        // Every card of the dashboard is a section in role_permissions.aspx.
        // Site.master decides who may open the page; here each card is shown (and its data is
        // loaded) only when the role has that card. Admin sees everything.
        // The key of a card is also the ID of its <asp:PlaceHolder> in dashboard.aspx: "ph_" + key.
        // ------------------------------------------------------------------
        private const string PagePath = "~/dashboard.aspx";

        private static readonly string[] CardKeys = new string[]
        {
            "kpi_vehicles",
            "kpi_routes",
            "kpi_drivers",
            "kpi_subscribers",
            "kpi_maint",
            "kpi_fuel",
            "kpi_viol",
            "kpi_docs",
            "alert_docs",
            "alert_routes",
            "chart_employees",
            "chart_vehicle_types",
            "chart_vehicle_status",
            "chart_maintenance_types",
            "chart_routes",
            "chart_drivers",
            "chart_maint_monthly",
            "chart_fuel_monthly",
            "chart_viol_monthly",
            "chart_subscriptions",
            "chart_docs",
            "chart_top_fuel",
            "table_expiring"
        };

        // section title placeholder -> cards under it (the title is hidden when none of them is shown)
        private static readonly string[][] TitleGroups = new string[][]
        {
            new string[] { "overview", "chart_employees", "chart_vehicle_types", "chart_vehicle_status", "chart_maintenance_types", "chart_routes", "chart_drivers" },
            new string[] { "monthly",  "chart_maint_monthly", "chart_fuel_monthly", "chart_viol_monthly", "chart_subscriptions" },
            new string[] { "docs",     "chart_docs", "chart_top_fuel", "table_expiring" }
        };

        private bool Can(string cardKey)
        {
            return AuthHelper.IsAdmin || RolePermissions.IsSectionAllowed(AuthHelper.CurrentRoleKey, PagePath, cardKey);
        }

        private static Control FindDeep(Control root, string id)
        {
            foreach (Control c in root.Controls)
            {
                if (c.ID == id) return c;
                Control inner = FindDeep(c, id);
                if (inner != null) return inner;
            }
            return null;
        }

        private void ApplyCardPermissions()
        {
            foreach (string key in CardKeys)
            {
                Control ph = FindDeep(this.Page, "ph_" + key);
                if (ph != null) ph.Visible = Can(key);
            }

            foreach (string[] group in TitleGroups)
            {
                bool any = false;
                for (int i = 1; i < group.Length; i++) if (Can(group[i])) { any = true; break; }

                Control ph = FindDeep(this.Page, "ph_title_" + group[0]);
                if (ph != null) ph.Visible = any;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Who may open this page is enforced by Site.master (role_permissions.aspx).
            ApplyCardPermissions();

            if (!IsPostBack)
            {
                if (Can("chart_employees")) LoadEmployeeData();
                if (Can("chart_vehicle_types")) LoadVehicleData();
                if (Can("chart_maintenance_types")) LoadMaintenanceData();
                if (Can("chart_routes")) LoadRoutePerformanceData();
                if (Can("chart_drivers")) LoadDriverPerformanceData();
                if (Can("chart_vehicle_status")) LoadVehicleStatusData();
            }
            LoadDashboardExtras();
        }

        // ---------- null-safe helpers (a control missing from the .aspx will not crash the page) ----------
        private static void SetLabel(Label lbl, string text)
        {
            if (lbl != null) lbl.Text = text;
        }

        private static void SetHidden(HiddenField hdn, object data)
        {
            if (hdn != null)
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                hdn.Value = serializer.Serialize(data);
            }
        }

        private void LoadEmployeeData()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"
                        SELECT 
                            employee_position,
                            COUNT(*) as employee_count
                        FROM employees
                        WHERE is_active = 1
                        GROUP BY employee_position
                        ORDER BY employee_count DESC";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    conn.Open();

                    SqlDataReader reader = cmd.ExecuteReader();

                    List<string> labels = new List<string>();
                    List<int> values = new List<int>();
                    List<string> colors = new List<string>();

                    string[] colorPalette = { "#ce1126", "#ff6b6b", "#333333", "#95a5a6", "#28a745", "#17a2b8" };
                    int colorIndex = 0;
                    int totalEmployees = 0;

                    while (reader.Read())
                    {
                        string position = reader["employee_position"].ToString();
                        int count = Convert.ToInt32(reader["employee_count"]);

                        labels.Add(position);
                        values.Add(count);
                        colors.Add(colorPalette[colorIndex % colorPalette.Length]);
                        totalEmployees += count;
                        colorIndex++;
                    }

                    reader.Close();

                    var data = new
                    {
                        labels = labels,
                        values = values,
                        colors = colors,
                        total = totalEmployees
                    };

                    SetHidden(hdnEmployeeData, data);
                    SetLabel(lblTotalEmployees, totalEmployees.ToString());
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading employee data: {ex.Message}");
                var defaultData = new
                {
                    labels = new string[] { "مدير تشغيل", "ملاحظ مركبات", "سائق", "كاتب جراج" },
                    values = new int[] { 3, 3, 2, 2 },
                    colors = new string[] { "#ce1126", "#ff6b6b", "#333333", "#95a5a6" },
                    total = 10
                };
                SetHidden(hdnEmployeeData, defaultData);
                SetLabel(lblTotalEmployees, "10");
            }
        }

        private void LoadVehicleData()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"
                        SELECT 
                            ct.car_type_name,
                            COUNT(*) as vehicle_count
                        FROM main_vehicle_details mvd
                        INNER JOIN car_types ct ON mvd.v_type = ct.car_type_id
                        WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                        GROUP BY ct.car_type_name
                        ORDER BY vehicle_count DESC";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    conn.Open();

                    SqlDataReader reader = cmd.ExecuteReader();

                    List<string> labels = new List<string>();
                    List<int> values = new List<int>();
                    List<string> colors = new List<string>();

                    string[] colorPalette = { "#ce1126", "#ff6b6b", "#28a745", "#17a2b8", "#333333", "#95a5a6" };
                    int colorIndex = 0;
                    int totalVehicles = 0;

                    while (reader.Read())
                    {
                        string typeName = reader["car_type_name"].ToString();
                        int count = Convert.ToInt32(reader["vehicle_count"]);

                        labels.Add(typeName);
                        values.Add(count);
                        colors.Add(colorPalette[colorIndex % colorPalette.Length]);
                        totalVehicles += count;
                        colorIndex++;
                    }

                    reader.Close();

                    var data = new
                    {
                        labels = labels,
                        values = values,
                        colors = colors,
                        total = totalVehicles
                    };

                    SetHidden(hdnVehicleData, data);
                    SetLabel(lblTotalVehicles, totalVehicles.ToString());
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading vehicle data: {ex.Message}");
                var defaultData = new
                {
                    labels = new string[] { "ملاكي", "دفع رباعي", "ميكروباص", "أتوبيس" },
                    values = new int[] { 4, 1, 2, 1 },
                    colors = new string[] { "#ce1126", "#ff6b6b", "#28a745", "#17a2b8" },
                    total = 8
                };
                SetHidden(hdnVehicleData, defaultData);
                SetLabel(lblTotalVehicles, "8");
            }
        }

        private void LoadMaintenanceData()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"
                        SELECT 
                            ISNULL(st.type, 'صيانة دورية') as maintenance_type,
                            COUNT(*) as maintenance_count
                        FROM VehicleMaintenance vm
                        LEFT JOIN services_type st ON vm.service_type = st.s_id
                        WHERE (vm.deleted IS NULL OR vm.deleted = 0)
                        GROUP BY ISNULL(st.type, 'صيانة دورية')
                        ORDER BY maintenance_count DESC";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    conn.Open();

                    SqlDataReader reader = cmd.ExecuteReader();

                    List<string> labels = new List<string>();
                    List<int> values = new List<int>();
                    List<string> colors = new List<string>();

                    string[] colorPalette = { "#ce1126", "#ff6b6b", "#333333", "#95a5a6", "#28a745", "#17a2b8", "#fd7e14", "#6f42c1" };
                    int colorIndex = 0;
                    int totalMaintenance = 0;

                    while (reader.Read())
                    {
                        string type = reader["maintenance_type"].ToString();
                        int count = Convert.ToInt32(reader["maintenance_count"]);

                        labels.Add(type);
                        values.Add(count);
                        colors.Add(colorPalette[colorIndex % colorPalette.Length]);
                        totalMaintenance += count;
                        colorIndex++;
                    }

                    reader.Close();

                    if (totalMaintenance == 0)
                    {
                        labels = new List<string> { "صيانة دورية", "إصلاح عاجل", "فحص دوري", "قطع غيار" };
                        values = new List<int> { 45, 30, 15, 10 };
                        colors = new List<string> { "#ce1126", "#ff6b6b", "#333333", "#95a5a6" };
                        totalMaintenance = 100;
                    }

                    var data = new
                    {
                        labels = labels,
                        values = values,
                        colors = colors,
                        total = totalMaintenance
                    };

                    SetHidden(hdnMaintenanceData, data);

                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading maintenance data: {ex.Message}");
                var defaultData = new
                {
                    labels = new string[] { "صيانة دورية", "إصلاح عاجل", "فحص دوري", "قطع غيار" },
                    values = new int[] { 45, 30, 15, 10 },
                    colors = new string[] { "#ce1126", "#ff6b6b", "#333333", "#95a5a6" },
                    total = 100
                };
                SetHidden(hdnMaintenanceData, defaultData);

            }
        }

        private void LoadRoutePerformanceData()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"
                        SELECT TOP 5 
                            r.route_name,
                            COUNT(DISTINCT vs.vehicle_id) as vehicle_count,
                            ISNULL(SUM(r.subscription_count), 0) as total_subscribers
                        FROM routes r
                        LEFT JOIN subscription_details sd ON r.route_id = sd.route_id
                        LEFT JOIN vehicle_subscription vs ON sd.n_id = vs.subscription_id
                        WHERE r.is_active = 1
                        GROUP BY r.route_id, r.route_name
                        ORDER BY vehicle_count DESC, total_subscribers DESC";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    var data = new
                    {
                        labels = dt.AsEnumerable().Select(r => r["route_name"].ToString()).ToArray(),
                        values = dt.AsEnumerable().Select(r => Convert.ToInt32(r["vehicle_count"])).ToArray(),
                        subscribers = dt.AsEnumerable().Select(r => Convert.ToInt32(r["total_subscribers"])).ToArray()
                    };

                    SetHidden(hdnRoutePerformance, data);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading route data: {ex.Message}");
                var defaultData = new
                {
                    labels = new string[] { "القاهرة - الإسكندرية", "القاهرة - الغردقة", "القاهرة - شرم الشيخ", "الإسكندرية - مرسى مطروح", "القاهرة - الأقصر" },
                    values = new int[] { 12, 8, 6, 5, 4 },
                    subscribers = new int[] { 450, 320, 280, 210, 180 }
                };
                SetHidden(hdnRoutePerformance, defaultData);
            }
        }

        private void LoadDriverPerformanceData()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"
                        SELECT TOP 5 
                            r.driver_name,
                            COUNT(DISTINCT vs.vehicle_id) as trips_count
                        FROM routes r
                        INNER JOIN subscription_details sd ON r.route_id = sd.route_id
                        INNER JOIN vehicle_subscription vs ON sd.n_id = vs.subscription_id
                        WHERE r.driver_name IS NOT NULL 
                            AND r.driver_name != ''
                            AND vs.created_date >= DATEADD(MONTH, -1, GETDATE())
                        GROUP BY r.driver_name
                        ORDER BY trips_count DESC";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    var data = new
                    {
                        labels = dt.AsEnumerable().Select(r => r["driver_name"].ToString()).ToArray(),
                        values = dt.AsEnumerable().Select(r => Convert.ToInt32(r["trips_count"])).ToArray()
                    };

                    SetHidden(hdnDriverPerformance, data);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading driver data: {ex.Message}");
                var defaultData = new
                {
                    labels = new string[] { "أحمد محمد", "محمود علي", "كريم حسن", "يوسف إبراهيم", "عمر خالد" },
                    values = new int[] { 45, 38, 32, 28, 25 }
                };
                SetHidden(hdnDriverPerformance, defaultData);
            }
        }

        private void LoadVehicleStatusData()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    List<string> labels = new List<string>();
                    List<int> values = new List<int>();
                    List<string> colors = new List<string>();

                    // Active vehicles
                    string activeQuery = @"
                        SELECT COUNT(DISTINCT mvd.v_id) as count
                        FROM main_vehicle_details mvd
                        WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                            AND EXISTS (SELECT 1 FROM vehicle_subscription vs WHERE vs.vehicle_id = mvd.v_id)";
                    SqlCommand cmd = new SqlCommand(activeQuery, conn);
                    conn.Open();
                    int activeCount = Convert.ToInt32(cmd.ExecuteScalar());

                    // Inactive vehicles
                    string inactiveQuery = @"
                        SELECT COUNT(DISTINCT mvd.v_id) as count
                        FROM main_vehicle_details mvd
                        WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                            AND NOT EXISTS (SELECT 1 FROM vehicle_subscription vs WHERE vs.vehicle_id = mvd.v_id)";
                    cmd = new SqlCommand(inactiveQuery, conn);
                    int inactiveCount = Convert.ToInt32(cmd.ExecuteScalar());

                    // Under maintenance
                    string maintenanceQuery = @"
                        SELECT COUNT(DISTINCT mvd.v_id) as count
                        FROM main_vehicle_details mvd
                        INNER JOIN VehicleMaintenance vm ON mvd.v_id = vm.VehicleID
                        WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                            AND vm.MaintenanceDate >= DATEADD(MONTH, -1, GETDATE())";
                    cmd = new SqlCommand(maintenanceQuery, conn);
                    int maintenanceCount = Convert.ToInt32(cmd.ExecuteScalar());

                    labels.AddRange(new[] { "نشطة", "غير نشطة", "تحت الصيانة" });
                    values.AddRange(new[] { activeCount, inactiveCount, maintenanceCount });
                    colors.AddRange(new[] { "#28a745", "#dc3545", "#ffc107" });
                    int total = activeCount + inactiveCount + maintenanceCount;

                    var data = new
                    {
                        labels = labels,
                        values = values,
                        colors = colors,
                        total = total
                    };

                    SetHidden(hdnVehicleStatus, data);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading vehicle status: {ex.Message}");
                var defaultData = new
                {
                    labels = new string[] { "نشطة", "غير نشطة", "تحت الصيانة" },
                    values = new int[] { 65, 25, 10 },
                    colors = new string[] { "#28a745", "#dc3545", "#ffc107" },
                    total = 100
                };
                SetHidden(hdnVehicleStatus, defaultData);
            }
        }

        // =====================================================================
        //  New dashboard data (KPI cards + monthly charts). Every block is isolated:
        //  if one query fails, only that card/chart is empty and the rest still load.
        // =====================================================================

        private static readonly string[] ArabicMonths = { "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر" };

        private static List<DateTime> LastMonths(int count)
        {
            DateTime first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(count - 1));
            List<DateTime> list = new List<DateTime>();
            for (int i = 0; i < count; i++) list.Add(first.AddMonths(i));
            return list;
        }

        private static decimal ToDec(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal d;
            return decimal.TryParse(Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture),
                System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : 0m;
        }

        private static decimal Scalar(SqlConnection conn, string sql)
        {
            try
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    return ToDec(cmd.ExecuteScalar());
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard scalar failed: " + ex.Message);
                return 0m;
            }
        }

        /// <summary>
        /// Runs a query that returns (year, month, value1, value2) rows and spreads them over the month buckets.
        /// The query must declare the parameter @From.
        /// </summary>
        private static void FillMonthly(SqlConnection conn, string sql, List<DateTime> months, decimal[] v1, decimal[] v2)
        {
            try
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@From", SqlDbType.DateTime).Value = months[0];
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int y = Convert.ToInt32(r[0]);
                            int m = Convert.ToInt32(r[1]);
                            for (int i = 0; i < months.Count; i++)
                            {
                                if (months[i].Year == y && months[i].Month == m)
                                {
                                    v1[i] = ToDec(r[2]);
                                    if (v2 != null) v2[i] = ToDec(r[3]);
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard monthly query failed: " + ex.Message);
            }
        }

        /// <summary>Expired / expiring in 30 days / expiring in 31-90 days. Returns 3 numbers.</summary>
        private static decimal[] DocStats(SqlConnection conn, string fromAndWhere, string dateColumn, string countColumn)
        {
            string today = "CAST(GETDATE() AS DATE)";
            string sql = "SELECT " +
                "COUNT(DISTINCT CASE WHEN " + dateColumn + " < " + today + " THEN " + countColumn + " END), " +
                "COUNT(DISTINCT CASE WHEN " + dateColumn + " >= " + today + " AND " + dateColumn + " <= DATEADD(DAY, 30, " + today + ") THEN " + countColumn + " END), " +
                "COUNT(DISTINCT CASE WHEN " + dateColumn + " > DATEADD(DAY, 30, " + today + ") AND " + dateColumn + " <= DATEADD(DAY, 90, " + today + ") THEN " + countColumn + " END) " +
                fromAndWhere;
            decimal[] res = new decimal[3];
            try
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        res[0] = ToDec(r[0]);
                        res[1] = ToDec(r[1]);
                        res[2] = ToDec(r[2]);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard document stats failed: " + ex.Message);
            }
            return res;
        }

        private static string InsuranceFrom(string insuranceName)
        {
            // latest policy of each vehicle for the given insurance type
            return @"FROM vehicle_insurance vi
                     INNER JOIN car_insurance ci ON ci.insurance_id = vi.insurance_id
                     WHERE (ci.deleted = 0 OR ci.deleted IS NULL)
                       AND ci.end_date IS NOT NULL
                       AND ci.insurance_name = N'" + insuranceName + @"'
                       AND ci.end_date = (SELECT MAX(c2.end_date)
                                          FROM car_insurance c2
                                          INNER JOIN vehicle_insurance v2 ON c2.insurance_id = v2.insurance_id
                                          WHERE v2.vehicle_id = vi.vehicle_id
                                            AND c2.insurance_name = ci.insurance_name
                                            AND (c2.deleted = 0 OR c2.deleted IS NULL))";
        }

        private void LoadDashboardExtras()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            try
            {
                List<DateTime> months = LastMonths(12);
                d["months"] = months.Select(m => ArabicMonths[m.Month - 1] + " " + m.ToString("yy")).ToArray();

                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    // ---------- KPI cards (only the ones this role has) ----------
                    Dictionary<string, object> kpi = new Dictionary<string, object>();
                    if (Can("kpi_vehicles"))
                        kpi["vehicles"] = Scalar(conn, "SELECT COUNT(*) FROM main_vehicle_details WHERE deleted = 0 AND (hide = 0 OR hide IS NULL)");
                    if (Can("kpi_routes"))
                        kpi["routes"] = Scalar(conn, "SELECT COUNT(*) FROM routes WHERE is_active = 1 AND (start_date <= GETDATE() OR start_date IS NULL) AND (end_date >= GETDATE() OR end_date IS NULL)");
                    if (Can("kpi_drivers"))
                        kpi["drivers"] = Scalar(conn, "SELECT COUNT(*) FROM drivers WHERE is_active = 1");
                    if (Can("kpi_subscribers"))
                        kpi["subscribers"] = Scalar(conn, "SELECT ISNULL(SUM(subscription_count), 0) FROM routes WHERE is_active = 1");
                    if (Can("kpi_maint"))
                        kpi["maint30"] = Scalar(conn, "SELECT COUNT(*) FROM VehicleMaintenance WHERE MaintenanceDate >= DATEADD(DAY, -30, GETDATE()) AND (deleted IS NULL OR deleted = 0)");
                    if (Can("kpi_fuel"))
                        kpi["fuel30"] = Scalar(conn, "SELECT ISNULL(SUM(liter_num), 0) FROM fuel_consumption WHERE reg_date >= DATEADD(DAY, -30, GETDATE()) AND (deleted = 0 OR deleted IS NULL) AND (hide = 0 OR hide IS NULL)");
                    if (Can("kpi_viol"))
                    {
                        kpi["viol30"] = Scalar(conn, "SELECT COUNT(*) FROM traffic_violations WHERE violation_date >= DATEADD(DAY, -30, GETDATE())");
                        kpi["violAmt30"] = Scalar(conn, "SELECT ISNULL(SUM(violation_amount), 0) FROM traffic_violations WHERE violation_date >= DATEADD(DAY, -30, GETDATE())");
                    }
                    if (Can("alert_routes"))
                        kpi["expiringRoutes"] = Scalar(conn, "SELECT COUNT(*) FROM routes WHERE end_date IS NOT NULL AND end_date BETWEEN GETDATE() AND DATEADD(DAY, 30, GETDATE())");

                    // ---------- maintenance per month (count + cost) ----------
                    if (Can("chart_maint_monthly"))
                    {
                        decimal[] mCount = new decimal[12], mCost = new decimal[12];
                        FillMonthly(conn,
                            @"SELECT YEAR(MaintenanceDate), MONTH(MaintenanceDate), COUNT(*), ISNULL(SUM(TotalCost), 0)
                              FROM VehicleMaintenance
                              WHERE MaintenanceDate >= @From AND (deleted IS NULL OR deleted = 0)
                              GROUP BY YEAR(MaintenanceDate), MONTH(MaintenanceDate)", months, mCount, mCost);
                        d["maint"] = new { count = mCount, cost = mCost };
                    }

                    // ---------- fuel per month ----------
                    if (Can("chart_fuel_monthly"))
                    {
                        decimal[] fLiters = new decimal[12], fOps = new decimal[12];
                        FillMonthly(conn,
                            @"SELECT YEAR(reg_date), MONTH(reg_date), ISNULL(SUM(liter_num), 0), COUNT(*)
                              FROM fuel_consumption
                              WHERE reg_date >= @From AND (deleted = 0 OR deleted IS NULL) AND (hide = 0 OR hide IS NULL)
                              GROUP BY YEAR(reg_date), MONTH(reg_date)", months, fLiters, fOps);
                        d["fuel"] = new { liters = fLiters, ops = fOps };
                    }

                    // ---------- traffic violations per month ----------
                    if (Can("chart_viol_monthly"))
                    {
                        decimal[] vCount = new decimal[12], vAmount = new decimal[12];
                        FillMonthly(conn,
                            @"SELECT YEAR(violation_date), MONTH(violation_date), COUNT(*), ISNULL(SUM(violation_amount), 0)
                              FROM traffic_violations
                              WHERE violation_date >= @From
                              GROUP BY YEAR(violation_date), MONTH(violation_date)", months, vCount, vAmount);
                        d["viol"] = new { count = vCount, amount = vAmount };
                    }

                    // ---------- new line subscriptions per month ----------
                    if (Can("chart_subscriptions"))
                    {
                        decimal[] sCount = new decimal[12], sVehicles = new decimal[12];
                        FillMonthly(conn,
                            @"SELECT YEAR(created_date), MONTH(created_date), COUNT(*), COUNT(DISTINCT vehicle_id)
                              FROM vehicle_subscription
                              WHERE created_date >= @From
                              GROUP BY YEAR(created_date), MONTH(created_date)", months, sCount, sVehicles);
                        d["subs"] = new { count = sCount, vehicles = sVehicles };
                    }

                    // ---------- documents: expired / 30 days / 90 days ----------
                    bool docsCard = Can("kpi_docs"), docsAlert = Can("alert_docs"), docsChart = Can("chart_docs");
                    if (docsCard || docsAlert || docsChart)
                    {
                        string licFrom = @"FROM vehicle_licenses vl
                                           WHERE (vl.deleted = 0 OR vl.deleted IS NULL)
                                             AND vl.license_id = (SELECT TOP 1 v2.license_id FROM vehicle_licenses v2
                                                                  WHERE v2.vehicle_id = vl.vehicle_id AND (v2.deleted = 0 OR v2.deleted IS NULL)
                                                                  ORDER BY v2.issue_date DESC, v2.license_id DESC)";
                        decimal[] lic = DocStats(conn, licFrom + " AND vl.expiry_date IS NOT NULL", "vl.expiry_date", "vl.vehicle_id");
                        decimal[] insp = DocStats(conn, licFrom + " AND vl.technical_inspection_expiry IS NOT NULL", "vl.technical_inspection_expiry", "vl.vehicle_id");
                        decimal[] mand = DocStats(conn, InsuranceFrom("تأمين إجباري"), "ci.end_date", "vi.vehicle_id");
                        decimal[] comp = DocStats(conn, InsuranceFrom("تأمين شامل"), "ci.end_date", "vi.vehicle_id");

                        if (docsChart)
                        {
                            d["docs"] = new
                            {
                                labels = new[] { "الترخيص", "الفحص الفني", "التأمين الإجباري", "التأمين الشامل" },
                                expired = new[] { lic[0], insp[0], mand[0], comp[0] },
                                d30 = new[] { lic[1], insp[1], mand[1], comp[1] },
                                d90 = new[] { lic[2], insp[2], mand[2], comp[2] }
                            };
                        }

                        if (docsCard || docsAlert)
                            kpi["docsAlert"] = lic[0] + lic[1] + insp[0] + insp[1] + mand[0] + mand[1] + comp[0] + comp[1];
                    }

                    // ---------- top 5 fuel consumers (last 90 days) ----------
                    if (Can("chart_top_fuel"))
                    {
                        List<string> tfLabels = new List<string>();
                        List<decimal> tfValues = new List<decimal>();
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(
                                @"SELECT TOP 5 cn.letter1 + ' ' + cn.letter2 + ISNULL(' ' + cn.letter3, '') + ' ' + cn.plate_numbers AS plate,
                                         ISNULL(SUM(fc.liter_num), 0) AS liters
                                  FROM fuel_consumption fc
                                  INNER JOIN main_vehicle_details mvd ON fc.car_details = mvd.v_id
                                  INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                                  WHERE fc.reg_date >= DATEADD(DAY, -90, GETDATE())
                                    AND (fc.deleted = 0 OR fc.deleted IS NULL) AND (fc.hide = 0 OR fc.hide IS NULL)
                                  GROUP BY cn.letter1, cn.letter2, cn.letter3, cn.plate_numbers
                                  ORDER BY liters DESC", conn))
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    tfLabels.Add(Convert.ToString(r["plate"]));
                                    tfValues.Add(ToDec(r["liters"]));
                                }
                            }
                        }
                        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Dashboard top fuel failed: " + ex.Message); }
                        d["topFuel"] = new { labels = tfLabels, values = tfValues };
                    }

                    // ---------- licenses that are expired or expire within 30 days ----------
                    if (Can("table_expiring"))
                    {
                        List<object> expList = new List<object>();
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(
                                @"SELECT TOP 8 cn.letter1 + ' ' + cn.letter2 + ISNULL(' ' + cn.letter3, '') + ' ' + cn.plate_numbers AS plate,
                                         vl.expiry_date,
                                         DATEDIFF(DAY, CAST(GETDATE() AS DATE), vl.expiry_date) AS days_left
                                  FROM vehicle_licenses vl
                                  INNER JOIN main_vehicle_details mvd ON vl.vehicle_id = mvd.v_id
                                  INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                                  WHERE (vl.deleted = 0 OR vl.deleted IS NULL)
                                    AND mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                                    AND vl.expiry_date IS NOT NULL
                                    AND vl.expiry_date <= DATEADD(DAY, 30, CAST(GETDATE() AS DATE))
                                    AND vl.license_id = (SELECT TOP 1 v2.license_id FROM vehicle_licenses v2
                                                         WHERE v2.vehicle_id = vl.vehicle_id AND (v2.deleted = 0 OR v2.deleted IS NULL)
                                                         ORDER BY v2.issue_date DESC, v2.license_id DESC)
                                  ORDER BY vl.expiry_date ASC", conn))
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    expList.Add(new
                                    {
                                        plate = Convert.ToString(r["plate"]),
                                        date = Convert.ToDateTime(r["expiry_date"]).ToString("yyyy/MM/dd"),
                                        days = Convert.ToInt32(r["days_left"])
                                    });
                                }
                            }
                        }
                        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Dashboard license list failed: " + ex.Message); }
                        d["expList"] = expList;
                    }

                    d["kpi"] = kpi;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard extras failed: " + ex.Message);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            // "<" is escaped so the JSON can never close the surrounding <script> block
            DashboardJson = serializer.Serialize(d).Replace("<", "\\u003c");
        }
    }
}
