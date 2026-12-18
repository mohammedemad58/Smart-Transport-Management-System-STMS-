using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class dashboard : System.Web.UI.Page
    {
        // JSON for the KPI cards, summary grids and charts. Written into the page by dashboard.aspx.
        protected string DashboardJson = "{}";

        // ------------------------------------------------------------------
        // Every card of the dashboard is a section in role_permissions.aspx.
        // Site.master decides who may open the page; here each card is shown (and its data is
        // loaded) only when the role has that card. Admin sees everything.
        // The key of a card is also the ID of its <asp:PlaceHolder> in dashboard.aspx: "ph_" + key.
        // A "kpi_*" card also controls the summary grid that opens when the card is pressed.
        // ------------------------------------------------------------------
        private const string PagePath = "~/dashboard.aspx";

        private static readonly string[] CardKeys = new string[]
        {
            "kpi_vehicles",
            "kpi_routes",
            "kpi_drivers",
            "kpi_subscribers",
            "kpi_trips",
            "kpi_employees",
            "kpi_maint",
            "kpi_fuel",
            "kpi_fuelcards",
            "kpi_viol",
            "kpi_docs",
            "kpi_tolls",
            "alert_docs",
            "alert_drivers",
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

        private const int GridLimit = 100;                       // rows sent to each summary grid
        private const string TODAY = "CAST(GETDATE() AS DATE)";
        // license plate text of a row joined to car_numbers as "cn"
        private const string PLATE = "LTRIM(ISNULL(cn.letter1, N'') + N' ' + ISNULL(cn.letter2, N'') + N' ' + ISNULL(cn.letter3, N'') + N' ' + ISNULL(cn.plate_numbers, N''))";

        private static string ConnStr
        {
            get { return ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString; }
        }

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

        // =====================================================================
        //  Original charts. If a query fails the chart is simply empty
        //  (no made-up demo numbers are shown any more).
        // =====================================================================

        private static readonly string[] Palette = { "#0e2a47", "#b88a3b", "#1a558f", "#4b90d0", "#059669", "#d97706", "#6b7c90", "#8c540a" };

        /// <summary>Runs a "label, count" query and stores it as pie / doughnut data.</summary>
        private static void LoadPie(string sql, HiddenField hdn, Label lbl)
        {
            List<string> labels = new List<string>();
            List<int> values = new List<int>();
            List<string> colors = new List<string>();
            int total = 0;
            try
            {
                using (SqlConnection conn = new SqlConnection(ConnStr))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string name = Convert.ToString(r[0]);
                            if (string.IsNullOrWhiteSpace(name)) name = "غير محدد";
                            int c = Convert.ToInt32(r[1]);
                            labels.Add(name);
                            values.Add(c);
                            colors.Add(Palette[colors.Count % Palette.Length]);
                            total += c;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard pie failed: " + ex.Message);
            }
            SetHidden(hdn, new { labels = labels, values = values, colors = colors, total = total });
            SetLabel(lbl, total.ToString());
        }

        private void LoadEmployeeData()
        {
            LoadPie(@"SELECT employee_position, COUNT(*) AS employee_count
              FROM employees
              WHERE is_active = 1
                AND general_admin IN (N'الإدارة العامة للشئون الإدارية',
                                      N'الإدارة العامة للشئون الهندسية')
              GROUP BY employee_position
              ORDER BY employee_count DESC", hdnEmployeeData, lblTotalEmployees);
        }

        private void LoadVehicleData()
        {
            LoadPie(@"SELECT ct.car_type_name, COUNT(*) AS vehicle_count
                      FROM main_vehicle_details mvd
                      INNER JOIN car_types ct ON mvd.v_type = ct.car_type_id
                      WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                      GROUP BY ct.car_type_name
                      ORDER BY vehicle_count DESC", hdnVehicleData, lblTotalVehicles);
        }

        private void LoadMaintenanceData()
        {
            // NOTE: VehicleMaintenance has no "deleted" column, so no such filter is used here.
            LoadPie(@"SELECT ISNULL(st.type, N'أخرى') AS maintenance_type, COUNT(*) AS maintenance_count
                      FROM VehicleMaintenance vm
                      LEFT JOIN services_type st ON vm.service_type = st.s_id
                      GROUP BY ISNULL(st.type, N'أخرى')
                      ORDER BY maintenance_count DESC", hdnMaintenanceData, null);
        }

        private void LoadVehicleStatusData()
        {
            // Straight from car_status (سليمة / تحت الصيانة / خارج الخدمة ...), not from guesses.
            List<string> labels = new List<string>();
            List<int> values = new List<int>();
            List<string> colors = new List<string>();
            int total = 0;
            try
            {
                using (SqlConnection conn = new SqlConnection(ConnStr))
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT ISNULL(cs.status, N'غير محدد'), COUNT(*), ISNULL(cs.s_id, 0)
                      FROM main_vehicle_details mvd
                      LEFT JOIN car_status cs ON mvd.v_statues = cs.s_id
                      WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                      GROUP BY ISNULL(cs.status, N'غير محدد'), ISNULL(cs.s_id, 0)
                      ORDER BY ISNULL(cs.s_id, 0)", conn))
                {
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int c = Convert.ToInt32(r[1]);
                            int sid = Convert.ToInt32(r[2]);
                            labels.Add(Convert.ToString(r[0]));
                            values.Add(c);
                            colors.Add(sid == 1 ? "#059669" : sid == 2 ? "#d97706" : sid == 3 ? "#dc2626" : "#95a5a6");
                            total += c;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard vehicle status failed: " + ex.Message);
            }
            SetHidden(hdnVehicleStatus, new { labels = labels, values = values, colors = colors, total = total });
        }

        private void LoadRoutePerformanceData()
        {
            List<string> labels = new List<string>();
            List<int> values = new List<int>();
            List<int> subs = new List<int>();
            try
            {
                // Vehicles come from vehicle_subscriptions (the table the app writes to); duplicate route names are merged.
                using (SqlConnection conn = new SqlConnection(ConnStr))
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT TOP 5 r.route_name,
                             COUNT(DISTINCT vs.vehicle_id) AS vehicle_count,
                             COUNT(DISTINCT sd.n_id) AS subscriber_count
                      FROM routes r
                      LEFT JOIN vehicle_subscriptions vs ON vs.route_id = r.route_id AND vs.is_active = 1
                      LEFT JOIN subscription_details sd ON sd.route_id = r.route_id AND sd.hide = 0
                      WHERE r.is_active = 1
                      GROUP BY r.route_name
                      ORDER BY vehicle_count DESC, subscriber_count DESC", conn))
                {
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            labels.Add(Convert.ToString(r[0]));
                            values.Add(Convert.ToInt32(r[1]));
                            subs.Add(Convert.ToInt32(r[2]));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard routes chart failed: " + ex.Message);
            }
            SetHidden(hdnRoutePerformance, new { labels = labels, values = values, subscribers = subs });
        }

        private void LoadDriverPerformanceData()
        {
            List<string> labels = new List<string>();
            List<int> values = new List<int>();
            try
            {
                // Trips (operation orders) per driver in the last 30 days.
                using (SqlConnection conn = new SqlConnection(ConnStr))
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT TOP 5 e.employee_name, COUNT(*) AS trips_count
                      FROM operation_command oc
                      INNER JOIN employees e ON oc.driver_name = e.employee_id
                      WHERE oc.deleted = 0 AND oc.[date] >= DATEADD(DAY, -30, GETDATE())
                      GROUP BY e.employee_id, e.employee_name
                      ORDER BY trips_count DESC", conn))
                {
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            labels.Add(Convert.ToString(r[0]));
                            values.Add(Convert.ToInt32(r[1]));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard drivers chart failed: " + ex.Message);
            }
            SetHidden(hdnDriverPerformance, new { labels = labels, values = values });
        }

        // =====================================================================
        //  KPI cards, summary grids and monthly charts. Every block is isolated:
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
            return decimal.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture),
                NumberStyles.Any, CultureInfo.InvariantCulture, out d) ? d : 0m;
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

        /// <summary>Runs one query that returns a single row of n numbers (NULL becomes 0).</summary>
        private static decimal[] Row(SqlConnection conn, string sql, int n)
        {
            decimal[] res = new decimal[n];
            try
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                        for (int i = 0; i < n; i++) res[i] = ToDec(r[i]);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard stats row failed: " + ex.Message);
            }
            return res;
        }

        /// <summary>Runs a query and maps every row to the cells of the summary grid.</summary>
        private static List<object[]> Grid(SqlConnection conn, string sql, Func<SqlDataReader, object[]> map)
        {
            List<object[]> rows = new List<object[]>();
            try
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) rows.Add(map(r));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard grid failed: " + ex.Message);
            }
            return rows;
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
            string sql = "SELECT " +
                "COUNT(DISTINCT CASE WHEN " + dateColumn + " < " + TODAY + " THEN " + countColumn + " END), " +
                "COUNT(DISTINCT CASE WHEN " + dateColumn + " >= " + TODAY + " AND " + dateColumn + " <= DATEADD(DAY, 30, " + TODAY + ") THEN " + countColumn + " END), " +
                "COUNT(DISTINCT CASE WHEN " + dateColumn + " > DATEADD(DAY, 30, " + TODAY + ") AND " + dateColumn + " <= DATEADD(DAY, 90, " + TODAY + ") THEN " + countColumn + " END) " +
                fromAndWhere;
            return Row(conn, sql, 3);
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

        // ---------- summary-grid building blocks (these shapes are read by dashboard.aspx) ----------
        private static object Col(string label, string type) { return new { l = label, t = type }; }               // type: text | num | money | date | pill
        private static object Stat(string label, object value, string tone) { return new { l = label, v = value, c = tone }; }
        private static object Stat(string label, object value, string tone, string unit) { return new { l = label, v = value, c = tone, u = unit }; }
        private static object Pill(string text, string tone) { return new { t = text, c = tone }; }               // tone: red | amber | green | blue | gray

        private static bool IsNull(object o) { return o == null || o == DBNull.Value; }
        private static string S(object o) { return IsNull(o) ? "" : Convert.ToString(o); }
        private static object N(object o) { return IsNull(o) ? null : (object)ToDec(o); }
        private static string D(object o) { return IsNull(o) ? "" : Convert.ToDateTime(o).ToString("yyyy/MM/dd", CultureInfo.InvariantCulture); }
        private static string T(object o) { return IsNull(o) ? "" : Convert.ToDateTime(o).ToString("HH:mm", CultureInfo.InvariantCulture); }
        private static string Or(string a, string fallback) { return string.IsNullOrWhiteSpace(a) ? fallback : a; }

        /// <summary>Pill for "days left until a date" (red = expired / today, amber = within 30 days, blue = within 90).</summary>
        private static object DayPill(object daysLeft)
        {
            if (IsNull(daysLeft)) return Pill("غير محدد", "gray");
            int d = Convert.ToInt32(daysLeft);
            if (d < 0) return Pill("منتهي منذ " + (-d) + " يوم", "red");
            if (d == 0) return Pill("ينتهي اليوم", "red");
            if (d <= 30) return Pill("باقي " + d + " يوم", "amber");
            if (d <= 90) return Pill("باقي " + d + " يوم", "blue");
            return Pill("باقي " + d + " يوم", "green");
        }

        private static Dictionary<string, object> Mod(string title, List<object> stats, object[] cols, List<object[]> rows)
        {
            Dictionary<string, object> m = new Dictionary<string, object>();
            m["title"] = title;
            m["stats"] = stats;
            m["cols"] = cols;
            m["rows"] = rows;
            m["limit"] = GridLimit;
            return m;
        }

        private void AddModule(Dictionary<string, object> mods, string id, string cardKey, Func<Dictionary<string, object>> build)
        {
            if (!Can(cardKey)) return;
            try { mods[id] = build(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Dashboard module " + id + " failed: " + ex.Message); }
        }

        private static string Top(string select) { return "SELECT TOP " + GridLimit + " " + select; }

        // =====================================================================
        //  Summary of every module. Each also fills the KPI numbers of its card,
        //  so the card and its grid always agree.
        // =====================================================================

        private Dictionary<string, object> ModVehicles(SqlConnection conn, Dictionary<string, object> kpi)
        {
            decimal[] s = Row(conn,
                @"SELECT COUNT(*),
                         SUM(CASE WHEN v_statues = 1 THEN 1 ELSE 0 END),
                         SUM(CASE WHEN v_statues = 2 THEN 1 ELSE 0 END),
                         SUM(CASE WHEN v_statues = 3 THEN 1 ELSE 0 END),
                         SUM(CASE WHEN has_natural_gas = 1 THEN 1 ELSE 0 END)
                  FROM main_vehicle_details
                  WHERE deleted = 0 AND (hide = 0 OR hide IS NULL)", 5);
            kpi["vehicles"] = s[0];

            var rows = Grid(conn,
                Top(PLATE + @" AS plate, ISNULL(ct.car_brand, N'') + N' ' + ISNULL(ct.car_type_name, N'') AS typ, mvd.v_year,
                           ISNULL(cs.status, N'غير محدد') AS status_name, ISNULL(cs.s_id, 0) AS sid,
                           ISNULL(mvd.current_odometer, mvd.initial_km) AS odo, mvd.passenger, mvd.has_natural_gas
                    FROM main_vehicle_details mvd
                    INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                    LEFT JOIN car_types ct ON mvd.v_type = ct.car_type_id
                    LEFT JOIN car_status cs ON mvd.v_statues = cs.s_id
                    WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                    ORDER BY mvd.v_id DESC"),
                r =>
                {
                    int sid = Convert.ToInt32(r["sid"]);
                    return new object[] {
                        S(r["plate"]), S(r["typ"]).Trim(), N(r["v_year"]),
                        Pill(S(r["status_name"]), sid == 1 ? "green" : sid == 2 ? "amber" : sid == 3 ? "red" : "gray"),
                        N(r["odo"]), N(r["passenger"]),
                        Pill(!IsNull(r["has_natural_gas"]) && Convert.ToBoolean(r["has_natural_gas"]) ? "غاز طبيعي" : "وقود فقط", "gray")
                    };
                });

            return Mod("المركبات",
                new List<object> {
                    Stat("إجمالي المركبات", s[0], "blue"), Stat("سليمة", s[1], "green"),
                    Stat("تحت الصيانة", s[2], "amber"), Stat("خارج الخدمة", s[3], "red"), Stat("تعمل بالغاز الطبيعي", s[4], "")
                },
                new object[] { Col("رقم السيارة", "text"), Col("النوع", "text"), Col("سنة الصنع", "num"), Col("الحالة", "pill"), Col("العداد (كم)", "num"), Col("عدد الركاب", "num"), Col("الوقود", "pill") },
                rows);
        }

        private Dictionary<string, object> ModRoutes(SqlConnection conn, Dictionary<string, object> kpi)
        {
            // Same data as routes_management.aspx: one row of route_placements = one car + one driver placed on a route.
            decimal[] s = Row(conn,
                @"SELECT COUNT(*),
                         COUNT(DISTINCT route_id),
                         COUNT(DISTINCT car_id),
                         COUNT(DISTINCT driver_id),
                         SUM(CASE WHEN end_date >= " + TODAY + @" AND end_date <= DATEADD(DAY, 30, " + TODAY + @") THEN 1 ELSE 0 END),
                         SUM(CASE WHEN end_date < " + TODAY + @" THEN 1 ELSE 0 END)
                  FROM route_placements
                  WHERE is_active = 1", 6);
            kpi["routes"] = s[0];
            kpi["routesDistinct"] = s[1];

            var rows = Grid(conn,
                Top(@"r.route_name, ISNULL(r.start_loc, N'') AS start_loc, ISNULL(r.end_loc, N'') AS end_loc, " + PLATE + @" AS plate,
                           ISNULL(e.employee_name, p.driver_name) AS driver, ISNULL(p.driver_phone, e.phone_number) AS phone,
                           p.start_date, p.end_date, DATEDIFF(DAY, " + TODAY + @", p.end_date) AS days_left
                    FROM route_placements p
                    INNER JOIN routes r ON r.route_id = p.route_id
                    LEFT JOIN main_vehicle_details v ON v.v_id = p.car_id
                    LEFT JOIN car_numbers cn ON v.v_num = cn.car_number_id
                    LEFT JOIN employees e ON e.employee_id = p.driver_id
                    WHERE p.is_active = 1
                    ORDER BY r.route_name, p.placement_id"),
                r => new object[] {
                    S(r["route_name"]),
                    (S(r["start_loc"]) + (S(r["end_loc"]) != "" ? " ← " + S(r["end_loc"]) : "")).Trim(),
                    Or(S(r["plate"]), "—"), Or(S(r["driver"]), "—"), S(r["phone"]),
                    D(r["start_date"]), D(r["end_date"]), DayPill(r["days_left"]) });

            return Mod("تسكين السيارات على الخطوط",
                new List<object> {
                    Stat("تسكينات نشطة", s[0], "green"), Stat("خطوط مغطاة", s[1], "blue"),
                    Stat("سيارات مسكّنة", s[2], ""), Stat("سائقون مسكّنون", s[3], ""),
                    Stat("تنتهي خلال 30 يوماً", s[4], "amber"), Stat("منتهية", s[5], "red")
                },
                new object[] { Col("الخط", "text"), Col("من ← إلى", "text"), Col("السيارة", "text"), Col("السائق", "text"), Col("الهاتف", "text")},
                rows);
        }

        private Dictionary<string, object> ModDrivers(SqlConnection conn, Dictionary<string, object> kpi)
        {
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN is_active = 1 THEN 1 ELSE 0 END),
                         SUM(CASE WHEN is_active = 1 AND license_end_date < " + TODAY + @" THEN 1 ELSE 0 END),
                         SUM(CASE WHEN is_active = 1 AND license_end_date >= " + TODAY + @" AND license_end_date <= DATEADD(DAY, 30, " + TODAY + @") THEN 1 ELSE 0 END),
                         SUM(CASE WHEN is_active = 1 AND license_end_date IS NULL THEN 1 ELSE 0 END)
                  FROM drivers", 4);
            kpi["drivers"] = s[0];

            var rows = Grid(conn,
                Top(@"ISNULL(NULLIF(d.driver_name, N''), e.employee_name) AS name, ISNULL(NULLIF(d.phone, N''), e.phone_number) AS phone,
                           d.license_number, d.license_type, d.license_end_date, tu.name AS unit_name,
                           DATEDIFF(DAY, " + TODAY + @", d.license_end_date) AS days_left
                    FROM drivers d
                    LEFT JOIN employees e ON d.employee_id = e.employee_id
                    LEFT JOIN traffic_unit tu ON d.traffic_unit_id = tu.id_TF
                    WHERE d.is_active = 1
                    ORDER BY CASE WHEN d.license_end_date IS NULL THEN 1 ELSE 0 END, d.license_end_date ASC, d.driver_id DESC"),
                r => new object[] { Or(S(r["name"]), "—"), S(r["phone"]), S(r["license_number"]), S(r["license_type"]), S(r["unit_name"]), D(r["license_end_date"]), DayPill(r["days_left"]) });

            return Mod("السائقون",
                new List<object> {
                    Stat("سائقون نشطون", s[0], "green"), Stat("رخصة منتهية", s[1], "red"),
                    Stat("تنتهي خلال 30 يوماً", s[2], "amber"), Stat("بدون بيانات رخصة", s[3], "")
                },
                new object[] { Col("السائق", "text"), Col("الهاتف", "text"), Col("رقم الرخصة", "text"), Col("نوع الرخصة", "text"), Col("وحدة المرور", "text"), Col("انتهاء الرخصة", "date"), Col("الحالة", "pill") },
                rows);
        }

        private Dictionary<string, object> ModSubscribers(SqlConnection conn, Dictionary<string, object> kpi)
        {
            string active = "(start_date IS NULL OR start_date <= " + TODAY + ") AND (end_date IS NULL OR end_date >= " + TODAY + ")";
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN " + active + @" THEN 1 ELSE 0 END),
                         SUM(CASE WHEN end_date BETWEEN " + TODAY + @" AND DATEADD(DAY, 30, " + TODAY + @") THEN 1 ELSE 0 END),
                         SUM(CASE WHEN end_date < " + TODAY + @" THEN 1 ELSE 0 END),
                         COUNT(DISTINCT employee_id)
                  FROM subscription_details
                  WHERE hide = 0", 4);
            kpi["subscribers"] = s[0];

            var rows = Grid(conn,
                Top(@"sd.name, sd.position, ISNULL(r.route_name, N'') AS route_name, sd.phone, sd.start_date, sd.end_date,
                           DATEDIFF(DAY, " + TODAY + @", sd.end_date) AS days_left,
                           CASE WHEN sd.start_date > " + TODAY + @" THEN 1 ELSE 0 END AS upcoming
                    FROM subscription_details sd
                    LEFT JOIN routes r ON sd.route_id = r.route_id
                    WHERE sd.hide = 0
                    ORDER BY sd.n_id DESC"),
                r =>
                {
                    bool upcoming = Convert.ToInt32(r["upcoming"]) == 1;
                    return new object[] { S(r["name"]), S(r["position"]), S(r["route_name"]), S(r["phone"]), D(r["start_date"]), D(r["end_date"]),
                                          upcoming ? Pill("لم يبدأ بعد", "gray") : DayPill(r["days_left"]) };
                });

            return Mod("المشتركون",
                new List<object> {
                    Stat("اشتراكات سارية", s[0], "green"), Stat("تنتهي خلال 30 يوماً", s[1], "amber"),
                    Stat("منتهية", s[2], "red"), Stat("عدد الأشخاص", s[3], "")
                },
                new object[] { Col("الاسم", "text"), Col("الوظيفة", "text"), Col("الخط", "text"), Col("الهاتف", "text"), Col("البداية", "date"), Col("النهاية", "date"), Col("الحالة", "pill") },
                rows);
        }

        private Dictionary<string, object> ModTrips(SqlConnection conn, Dictionary<string, object> kpi)
        {
            // trip_status: 0 = not started, 1 = in progress, 2 = completed. deleted = 1 means cancelled.
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN deleted = 0 AND [date] >= DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(CASE WHEN deleted = 0 AND trip_status = 2 AND [date] >= DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(CASE WHEN deleted = 0 AND trip_status = 1 THEN 1 ELSE 0 END),
                         SUM(CASE WHEN deleted = 1 AND [date] >= DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(CASE WHEN deleted = 0 AND CAST([date] AS DATE) = " + TODAY + @" THEN 1 ELSE 0 END),
                         SUM(CASE WHEN deleted = 0 AND [date] >= DATEADD(DAY, -60, GETDATE()) AND [date] < DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END)
                  FROM operation_command", 6);
            kpi["trips30"] = s[0];
            kpi["tripsToday"] = s[4];
            kpi["tripsPrev"] = s[5];

            var rows = Grid(conn,
                Top(@"oc.mission_id, oc.[date], " + PLATE + @" AS plate, e.employee_name AS driver,
                           oc.mission_starting_time, oc.mission_ending_time, oc.kilometer_start, oc.kilometer_end,
                           oc.trip_status, oc.deleted
                    FROM operation_command oc
                    LEFT JOIN car_numbers cn ON oc.v_number = cn.car_number_id
                    LEFT JOIN employees e ON oc.driver_name = e.employee_id
                    ORDER BY oc.[date] DESC, oc.mission_id DESC"),
                r =>
                {
                    bool del = !IsNull(r["deleted"]) && Convert.ToBoolean(r["deleted"]);
                    int ts = IsNull(r["trip_status"]) ? 0 : Convert.ToInt32(r["trip_status"]);
                    decimal ks = ToDec(r["kilometer_start"]), ke = ToDec(r["kilometer_end"]);
                    object dist = (ke > ks && ks > 0) ? (object)(ke - ks) : null;
                    return new object[] {
                        N(r["mission_id"]), D(r["date"]), Or(S(r["plate"]), "—"), Or(S(r["driver"]), "—"),
                        T(r["mission_starting_time"]), T(r["mission_ending_time"]), dist,
                        del ? Pill("ملغاة", "gray") : ts == 2 ? Pill("مكتملة", "green") : ts == 1 ? Pill("جارية", "blue") : Pill("لم تبدأ", "amber")
                    };
                });

            return Mod("أوامر التشغيل (الرحلات)",
                new List<object> {
                    Stat("رحلات آخر 30 يوماً", s[0], "blue"), Stat("مكتملة", s[1], "green"),
                    Stat("جارية الآن", s[2], "amber"), Stat("ملغاة", s[3], "red"), Stat("رحلات اليوم", s[4], "")
                },
                new object[] { Col("رقم الأمر", "num"), Col("التاريخ", "date"), Col("السيارة", "text"), Col("السائق", "text"), Col("بداية", "text"), Col("نهاية", "text"), Col("المسافة (كم)", "num"), Col("الحالة", "pill") },
                rows);
        }

        private Dictionary<string, object> ModEmployees(SqlConnection conn, Dictionary<string, object> kpi)
        {
            // Only the two administrations:
            //   الإدارة العامة للشئون الإدارية  +  الإدارة العامة للشئون الهندسية
            const string adminFilter = @"general_admin IN (N'الإدارة العامة للشئون الإدارية',
                                                    N'الإدارة العامة للشئون الهندسية')";

            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN is_active = 1 THEN 1 ELSE 0 END),
                 SUM(CASE WHEN is_active = 0 THEN 1 ELSE 0 END),
                 SUM(CASE WHEN is_active = 1 AND employee_position = N'سائق' THEN 1 ELSE 0 END)
          FROM employees
          WHERE " + adminFilter, 3);
            kpi["employees"] = s[0];
            kpi["empDrivers"] = s[2];

            var rows = Grid(conn,
                Top(@"employee_name, employee_position, phone_number, email, created_date, is_active
            FROM employees
            WHERE " + adminFilter + @"
            ORDER BY employee_id DESC"),
                r => new object[] { S(r["employee_name"]), S(r["employee_position"]), S(r["phone_number"]), S(r["email"]), D(r["created_date"]),
                            Convert.ToBoolean(r["is_active"]) ? Pill("نشط", "green") : Pill("غير نشط", "gray") });

            return Mod("المستخدمون للنظام",
                new List<object> { Stat("موظفون نشطون", s[0], "green"), Stat("منهم سائقون", s[2], "blue"), Stat("غير نشطين", s[1], "") },
                new object[] { Col("الاسم", "text"), Col("الوظيفة", "text"), Col("الهاتف", "text"), Col("البريد الإلكتروني", "text"), Col("تاريخ التسجيل", "date"), Col("الحالة", "pill") },
                rows);
        }

        private Dictionary<string, object> ModMaintenance(SqlConnection conn, Dictionary<string, object> kpi)
        {
            // NOTE: VehicleMaintenance has no "deleted" column.
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN MaintenanceDate >= DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(CASE WHEN MaintenanceDate >= DATEADD(DAY, -30, GETDATE()) THEN ISNULL(TotalCost, 0) ELSE 0 END),
                         SUM(CASE WHEN MaintenanceDate >= DATEADD(DAY, -60, GETDATE()) AND MaintenanceDate < DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(CASE WHEN MaintenanceDate >= DATEADD(MONTH, -12, GETDATE()) THEN ISNULL(TotalCost, 0) ELSE 0 END),
                         (SELECT COUNT(*) FROM main_vehicle_details WHERE deleted = 0 AND (hide = 0 OR hide IS NULL) AND v_statues = 2)
                  FROM VehicleMaintenance", 5);
            kpi["maint30"] = s[0];
            kpi["maintCost30"] = s[1];
            kpi["maintPrev"] = s[2];

            var rows = Grid(conn,
                Top(@"vm.MaintenanceDate, " + PLATE + @" AS plate, ISNULL(st.type, vm.MaintenanceType) AS service,
                           vm.TotalCost, vm.OdometerReading, vm.Notes
                    FROM VehicleMaintenance vm
                    INNER JOIN main_vehicle_details mvd ON vm.VehicleID = mvd.v_id
                    INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                    LEFT JOIN services_type st ON vm.service_type = st.s_id
                    ORDER BY vm.MaintenanceDate DESC, vm.MaintenanceID DESC"),
                r => new object[] { D(r["MaintenanceDate"]), S(r["plate"]), S(r["service"]), N(r["TotalCost"]), N(r["OdometerReading"]), S(r["Notes"]) });

            return Mod("الصيانة",
                new List<object> {
                    Stat("عمليات آخر 30 يوماً", s[0], "blue"), Stat("تكلفة آخر 30 يوماً", s[1], "amber", "ج.م"),
                    Stat("تكلفة آخر 12 شهراً", s[3], "", "ج.م"), Stat("مركبات تحت الصيانة الآن", s[4], "red")
                },
                new object[] { Col("التاريخ", "date"), Col("السيارة", "text"), Col("نوع الخدمة", "text"), Col("التكلفة (ج.م)", "money"), Col("العداد (كم)", "num"), Col("ملاحظات", "text") },
                rows);
        }

        private Dictionary<string, object> ModFuel(SqlConnection conn, Dictionary<string, object> kpi)
        {
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN reg_date >= DATEADD(DAY, -30, GETDATE()) THEN ISNULL(liter_num, 0) ELSE 0 END),
                         SUM(CASE WHEN reg_date >= DATEADD(DAY, -30, GETDATE()) THEN ISNULL(cubic_meters, 0) ELSE 0 END),
                         SUM(CASE WHEN reg_date >= DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(CASE WHEN reg_date >= DATEADD(DAY, -60, GETDATE()) AND reg_date < DATEADD(DAY, -30, GETDATE()) THEN ISNULL(liter_num, 0) ELSE 0 END)
                  FROM fuel_consumption
                  WHERE (deleted = 0 OR deleted IS NULL) AND (hide = 0 OR hide IS NULL)", 4);
            kpi["fuel30"] = s[0];
            kpi["fuelPrev"] = s[3];
            decimal avg = s[2] > 0 ? Math.Round(s[0] / s[2], 1) : 0m;

            var rows = Grid(conn,
                Top(@"fc.reg_date, " + PLATE + @" AS plate, ft.type AS fuel_name, fc.liter_num, fc.cubic_meters,
                           fc.petrol_station_location, fcd.card_number
                    FROM fuel_consumption fc
                    LEFT JOIN main_vehicle_details mvd ON fc.car_details = mvd.v_id
                    LEFT JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                    LEFT JOIN fuel_type ft ON fc.fuel_type = ft.fuel_id
                    LEFT JOIN fuel_cards fcd ON fc.card_id = fcd.card_id
                    WHERE (fc.deleted = 0 OR fc.deleted IS NULL) AND (fc.hide = 0 OR fc.hide IS NULL)
                    ORDER BY fc.reg_date DESC, fc.fuel_id DESC"),
                r => new object[] { D(r["reg_date"]), Or(S(r["plate"]), "—"), S(r["fuel_name"]), N(r["liter_num"]), N(r["cubic_meters"]), S(r["petrol_station_location"]), S(r["card_number"]) });

            return Mod("استهلاك الوقود",
                new List<object> {
                    Stat("لترات آخر 30 يوماً", s[0], "blue", "لتر"), Stat("غاز طبيعي آخر 30 يوماً", s[1], "green", "م³"),
                    Stat("عدد العمليات", s[2], ""), Stat("متوسط اللترات للعملية", avg, "", "لتر")
                },
                new object[] { Col("التاريخ", "date"), Col("السيارة", "text"), Col("نوع الوقود", "text"), Col("اللترات", "num"), Col("الغاز (م³)", "num"), Col("محطة التموين", "text"), Col("رقم البطاقة", "text") },
                rows);
        }

        private Dictionary<string, object> ModFuelCards(SqlConnection conn, Dictionary<string, object> kpi)
        {
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN is_active = 1 THEN 1 ELSE 0 END),
                         SUM(CASE WHEN is_active = 1 THEN liter_balance ELSE 0 END),
                         SUM(CASE WHEN is_active = 1 THEN cubic_balance ELSE 0 END),
                         (SELECT COUNT(*) FROM fuel_card_transactions WHERE transaction_date >= DATEADD(DAY, -30, GETDATE()))
                  FROM fuel_cards", 4);
            kpi["fuelCards"] = s[0];
            kpi["cardLiters"] = s[1];
            kpi["cardCubic"] = s[2];

            var rows = Grid(conn,
                Top(@"c.card_number, c.liter_balance, c.cubic_balance, c.is_active,
                           (SELECT MAX(t.transaction_date) FROM fuel_card_transactions t WHERE t.card_id = c.card_id) AS last_tx
                    FROM fuel_cards c
                    ORDER BY c.is_active DESC, c.card_id"),
                r => new object[] { S(r["card_number"]), N(r["liter_balance"]), N(r["cubic_balance"]), D(r["last_tx"]),
                                    Convert.ToBoolean(r["is_active"]) ? Pill("نشطة", "green") : Pill("موقوفة", "gray") });

            return Mod("بطاقات الوقود",
                new List<object> {
                    Stat("بطاقات نشطة", s[0], "green"), Stat("إجمالي رصيد اللترات", s[1], "blue", "لتر"),
                    Stat("إجمالي رصيد الغاز", s[2], "", "م³"), Stat("حركات آخر 30 يوماً", s[3], "")
                },
                new object[] { Col("رقم البطاقة", "text"), Col("رصيد اللترات", "num"), Col("رصيد الغاز (م³)", "num"), Col("آخر حركة", "date"), Col("الحالة", "pill") },
                rows);
        }

        private Dictionary<string, object> ModViolations(SqlConnection conn, Dictionary<string, object> kpi)
        {
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN violation_date >= DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(CASE WHEN violation_date >= DATEADD(DAY, -30, GETDATE()) THEN ISNULL(violation_amount, 0) ELSE 0 END),
                         SUM(CASE WHEN violation_date >= DATEADD(DAY, -60, GETDATE()) AND violation_date < DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         SUM(ISNULL(violation_amount, 0)),
                         SUM(CASE WHEN violation_date >= DATEADD(MONTH, -12, GETDATE()) THEN 1 ELSE 0 END)
                  FROM traffic_violations", 5);
            kpi["viol30"] = s[0];
            kpi["violAmt30"] = s[1];
            kpi["violPrev"] = s[2];

            // In this schema traffic_violations.vehicle_id points to the MISSION (operation_command) and
            // traffic_violations.operation_command_id points to the DRIVER (employees) - see the foreign keys.
            var rows = Grid(conn,
                Top(@"tv.violation_date, " + PLATE + @" AS plate, e.employee_name AS driver, tv.violation_type, tv.violation_amount, tv.location
                    FROM traffic_violations tv
                    LEFT JOIN operation_command oc ON tv.vehicle_id = oc.mission_id
                    LEFT JOIN car_numbers cn ON oc.v_number = cn.car_number_id
                    LEFT JOIN employees e ON tv.operation_command_id = e.employee_id
                    ORDER BY tv.violation_date DESC, tv.violation_id DESC"),
                r => new object[] { D(r["violation_date"]), Or(S(r["plate"]), "—"), Or(S(r["driver"]), "—"), S(r["violation_type"]), N(r["violation_amount"]), S(r["location"]) });

            return Mod("المخالفات المرورية",
                new List<object> {
                    Stat("مخالفات آخر 30 يوماً", s[0], "amber"), Stat("قيمتها", s[1], "red", "ج.م"),
                    Stat("مخالفات آخر 12 شهراً", s[4], ""), Stat("إجمالي القيمة", s[3], "", "ج.م")
                },
                new object[] { Col("التاريخ", "date"), Col("السيارة", "text"), Col("السائق", "text"), Col("نوع المخالفة", "text"), Col("القيمة (ج.م)", "money"), Col("المكان", "text") },
                rows);
        }

        private Dictionary<string, object> ModTolls(SqlConnection conn, Dictionary<string, object> kpi)
        {
            decimal[] s = Row(conn,
                @"SELECT SUM(CASE WHEN payment_date >= DATEADD(DAY, -30, GETDATE()) THEN amount_paid ELSE 0 END),
                         SUM(CASE WHEN payment_date >= DATEADD(DAY, -30, GETDATE()) THEN 1 ELSE 0 END),
                         (SELECT COUNT(*) FROM toll_gates WHERE is_active = 1),
                         (SELECT COUNT(*) FROM vehicle_toll_subscriptions WHERE is_active = 1 AND (subscription_end_date IS NULL OR subscription_end_date >= " + TODAY + @"))
                  FROM toll_payments", 4);
            kpi["tolls30"] = s[0];
            kpi["tollsCount30"] = s[1];

            var rows = Grid(conn,
                Top(@"tp.payment_date, g.gate_name, " + PLATE + @" AS plate, tp.amount_paid, tp.payment_type, tp.notes
                    FROM toll_payments tp
                    INNER JOIN toll_gates g ON tp.gate_id = g.gate_id
                    LEFT JOIN operation_command oc ON tp.operation_command_id = oc.mission_id
                    LEFT JOIN car_numbers cn ON oc.v_number = cn.car_number_id
                    ORDER BY tp.payment_date DESC, tp.payment_id DESC"),
                r => new object[] { D(r["payment_date"]), S(r["gate_name"]), Or(S(r["plate"]), "—"), N(r["amount_paid"]), S(r["payment_type"]), S(r["notes"]) });

            return Mod("رسوم البوابات",
                new List<object> {
                    Stat("المدفوع آخر 30 يوماً", s[0], "amber", "ج.م"), Stat("عمليات الدفع", s[1], "blue"),
                    Stat("بوابات نشطة", s[2], ""), Stat("اشتراكات بوابات سارية", s[3], "green")
                },
                new object[] { Col("التاريخ", "date"), Col("البوابة", "text"), Col("السيارة", "text"), Col("المبلغ (ج.م)", "money"), Col("طريقة الدفع", "text"), Col("ملاحظات", "text") },
                rows);
        }

        /// <summary>One list of every license / inspection / insurance that is expired or ends within 90 days.</summary>
        private Dictionary<string, object> ModDocs(SqlConnection conn, decimal[] lic, decimal[] insp, decimal[] mand, decimal[] comp)
        {
            string latestLicense = @"vl.license_id = (SELECT TOP 1 v2.license_id FROM vehicle_licenses v2
                                                       WHERE v2.vehicle_id = vl.vehicle_id AND (v2.deleted = 0 OR v2.deleted IS NULL)
                                                       ORDER BY v2.issue_date DESC, v2.license_id DESC)";
            Func<string, string, string> licSelect = (col, label) =>
                "SELECT " + PLATE + " AS plate, N'" + label + "' AS doc, vl." + col + " AS expiry " +
                "FROM vehicle_licenses vl " +
                "INNER JOIN main_vehicle_details mvd ON vl.vehicle_id = mvd.v_id AND mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL) " +
                "INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id " +
                "WHERE (vl.deleted = 0 OR vl.deleted IS NULL) AND vl." + col + " IS NOT NULL AND " + latestLicense;
            Func<string, string, string> insSelect = (name, label) =>
                "SELECT " + PLATE + " AS plate, N'" + label + "' AS doc, ci.end_date AS expiry " +
                "FROM vehicle_insurance vi " +
                "INNER JOIN car_insurance ci ON ci.insurance_id = vi.insurance_id " +
                "INNER JOIN main_vehicle_details mvd ON vi.vehicle_id = mvd.v_id AND mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL) " +
                "INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id " +
                "WHERE (ci.deleted = 0 OR ci.deleted IS NULL) AND ci.end_date IS NOT NULL AND ci.insurance_name = N'" + name + "' " +
                "AND ci.end_date = (SELECT MAX(c2.end_date) FROM car_insurance c2 " +
                "INNER JOIN vehicle_insurance v2 ON c2.insurance_id = v2.insurance_id " +
                "WHERE v2.vehicle_id = vi.vehicle_id AND c2.insurance_name = ci.insurance_name AND (c2.deleted = 0 OR c2.deleted IS NULL))";

            string sql = "SELECT TOP " + GridLimit + " plate, doc, expiry, DATEDIFF(DAY, " + TODAY + ", expiry) AS days_left FROM (" +
                licSelect("expiry_date", "الترخيص") + " UNION ALL " +
                licSelect("technical_inspection_expiry", "الفحص الفني") + " UNION ALL " +
                insSelect("تأمين إجباري", "التأمين الإجباري") + " UNION ALL " +
                insSelect("تأمين شامل", "التأمين الشامل") +
                ") x WHERE expiry <= DATEADD(DAY, 90, " + TODAY + ") ORDER BY expiry ASC, plate";

            var rows = Grid(conn, sql, r => new object[] { S(r["plate"]), S(r["doc"]), D(r["expiry"]), DayPill(r["days_left"]) });

            decimal expired = lic[0] + insp[0] + mand[0] + comp[0];
            decimal d30 = lic[1] + insp[1] + mand[1] + comp[1];
            decimal d90 = lic[2] + insp[2] + mand[2] + comp[2];

            return Mod("وثائق المركبات (ترخيص وتأمين)",
                new List<object> {
                    Stat("وثائق منتهية", expired, "red"), Stat("تنتهي خلال 30 يوماً", d30, "amber"), Stat("تنتهي خلال 31-90 يوماً", d90, "blue"),
                    Stat("تراخيص منتهية", lic[0], ""), Stat("تأمين منتهي", mand[0] + comp[0], "")
                },
                new object[] { Col("السيارة", "text"), Col("الوثيقة", "text"), Col("تاريخ الانتهاء", "date"), Col("الحالة", "pill") },
                rows);
        }

        private void LoadDashboardExtras()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            try
            {
                List<DateTime> months = LastMonths(12);
                d["months"] = months.Select(m => ArabicMonths[m.Month - 1] + " " + m.ToString("yy", CultureInfo.InvariantCulture)).ToArray();

                using (SqlConnection conn = new SqlConnection(ConnStr))
                {
                    conn.Open();

                    Dictionary<string, object> kpi = new Dictionary<string, object>();
                    Dictionary<string, object> mods = new Dictionary<string, object>();

                    // ---------- KPI cards + summary grids (only the ones this role has) ----------
                    AddModule(mods, "vehicles", "kpi_vehicles", () => ModVehicles(conn, kpi));
                    AddModule(mods, "routes", "kpi_routes", () => ModRoutes(conn, kpi));
                    AddModule(mods, "drivers", "kpi_drivers", () => ModDrivers(conn, kpi));
                    AddModule(mods, "subscribers", "kpi_subscribers", () => ModSubscribers(conn, kpi));
                    AddModule(mods, "trips", "kpi_trips", () => ModTrips(conn, kpi));
                    AddModule(mods, "employees", "kpi_employees", () => ModEmployees(conn, kpi));
                    AddModule(mods, "maint", "kpi_maint", () => ModMaintenance(conn, kpi));
                    AddModule(mods, "fuel", "kpi_fuel", () => ModFuel(conn, kpi));
                    AddModule(mods, "fuelcards", "kpi_fuelcards", () => ModFuelCards(conn, kpi));
                    AddModule(mods, "viol", "kpi_viol", () => ModViolations(conn, kpi));
                    AddModule(mods, "tolls", "kpi_tolls", () => ModTolls(conn, kpi));

                    // ---------- alerts ----------
                    if (Can("alert_routes"))
                        kpi["expiringRoutes"] = Scalar(conn, "SELECT COUNT(*) FROM route_placements WHERE is_active = 1 AND end_date IS NOT NULL AND end_date BETWEEN " + TODAY + " AND DATEADD(DAY, 30, " + TODAY + ")");
                    if (Can("alert_drivers"))
                        kpi["expiringDrivers"] = Scalar(conn, "SELECT COUNT(*) FROM drivers WHERE is_active = 1 AND license_end_date IS NOT NULL AND license_end_date <= DATEADD(DAY, 30, " + TODAY + ")");

                    // ---------- maintenance per month (count + cost) ----------
                    if (Can("chart_maint_monthly"))
                    {
                        decimal[] mCount = new decimal[12], mCost = new decimal[12];
                        FillMonthly(conn,
                            @"SELECT YEAR(MaintenanceDate), MONTH(MaintenanceDate), COUNT(*), ISNULL(SUM(TotalCost), 0)
                              FROM VehicleMaintenance
                              WHERE MaintenanceDate >= @From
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
                              FROM vehicle_subscriptions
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

                        if (docsCard)
                            AddModule(mods, "docs", "kpi_docs", () => ModDocs(conn, lic, insp, mand, comp));
                    }

                    // ---------- top 5 fuel consumers (last 90 days) ----------
                    if (Can("chart_top_fuel"))
                    {
                        List<string> tfLabels = new List<string>();
                        List<decimal> tfValues = new List<decimal>();
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(
                                @"SELECT TOP 5 " + PLATE + @" AS plate, ISNULL(SUM(fc.liter_num), 0) AS liters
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
                                @"SELECT TOP 8 " + PLATE + @" AS plate,
                                         vl.expiry_date,
                                         DATEDIFF(DAY, " + TODAY + @", vl.expiry_date) AS days_left
                                  FROM vehicle_licenses vl
                                  INNER JOIN main_vehicle_details mvd ON vl.vehicle_id = mvd.v_id
                                  INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                                  WHERE (vl.deleted = 0 OR vl.deleted IS NULL)
                                    AND mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                                    AND vl.expiry_date IS NOT NULL
                                    AND vl.expiry_date <= DATEADD(DAY, 30, " + TODAY + @")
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
                                        date = D(r["expiry_date"]),
                                        days = Convert.ToInt32(r["days_left"])
                                    });
                                }
                            }
                        }
                        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Dashboard license list failed: " + ex.Message); }
                        d["expList"] = expList;
                    }

                    d["kpi"] = kpi;
                    d["modules"] = mods;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Dashboard extras failed: " + ex.Message);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            // "<" is escaped so the JSON can never close the surrounding <script> block
            DashboardJson = serializer.Serialize(d).Replace("<", "\\u003c");
        }
    }
}