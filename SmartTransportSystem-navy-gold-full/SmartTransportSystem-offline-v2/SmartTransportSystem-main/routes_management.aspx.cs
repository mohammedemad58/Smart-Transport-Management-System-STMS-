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
    public partial class RoutesManagement : System.Web.UI.Page
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;
        private static readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private const string DriverPosition = "سائق";
        private const int PageSize = 6;

        // Work orders (مأموريات) table used to hide busy cars/drivers
        private const string WO_Table = "operation_command";
        private const string WO_CarCol = "v_number";
        private const string WO_DriverCol = "driver_name";

        private const string CarModelExpr = "LTRIM(RTRIM(ISNULL(ct.car_brand, '') + ' ' + ISNULL(ct.car_type_name, '')))";
        private const string CarBodyExpr = "cbt.body_name";
        private const string CarYearExpr = "v.v_year";
        private const string CarPassengersExpr = "v.passenger";

        private const string CarDisplaySql =
            "(ISNULL(cn.letter1 + ' ', '') + ISNULL(cn.letter2 + ' ', '') + ISNULL(cn.letter3 + ' ', '') + ISNULL(CAST(cn.plate_numbers AS NVARCHAR(50)), ''))";

        private static string ActiveWorkOrderCondition()
        {
            return "w.deleted = 0 AND w.hide = 0 AND w.trip_status = 0";
        }

        // placement_id of the row being edited (0 = adding new)
        private int EditId
        {
            get { return ViewState["EditId"] == null ? 0 : (int)ViewState["EditId"]; }
            set { ViewState["EditId"] = value; }
        }

        private string FilterRoute
        {
            get { return ViewState["FilterRoute"] as string ?? ""; }
            set { ViewState["FilterRoute"] = value ?? ""; }
        }
        private string FilterCar
        {
            get { return ViewState["FilterCar"] as string ?? ""; }
            set { ViewState["FilterCar"] = value ?? ""; }
        }
        private string FilterDriver
        {
            get { return ViewState["FilterDriver"] as string ?? ""; }
            set { ViewState["FilterDriver"] = value ?? ""; }
        }

        // 0 = entry, 1 = view, 2 = edit  (index of the view inside MainMultiView)
        private const string PagePath = "~/routes_management.aspx";
        private int ActiveTab
        {
            get { return ViewState["ActiveTab"] == null ? 0 : (int)ViewState["ActiveTab"]; }
            set { ViewState["ActiveTab"] = value; }
        }

        // the admin can do everything; other roles only what is ticked for them in role_permissions.aspx
        private static bool Can(string sectionKey)
        {
            return AuthHelper.IsAdmin || RolePermissions.IsSectionAllowed(AuthHelper.CurrentRoleKey, PagePath, sectionKey);
        }

        private int CurrentPage
        {
            get { return ViewState["CurrentPage"] == null ? 0 : (int)ViewState["CurrentPage"]; }
            set { ViewState["CurrentPage"] = value; }
        }

        // =====================================================================
        //  PAGE EVENTS
        // =====================================================================
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadRouteList();
                BindCarsAndDrivers();
                if (ActiveTab > 0) LoadAllPlacements();
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ApplyTabState();
            if (pnlForm.Visible) RegisterCarData();
        }

        // =====================================================================
        //  TABS
        // =====================================================================
        private void ApplyTabState()
        {
            int tab = ActiveTab;
            MainMultiView.ActiveViewIndex = tab;

            btnTabEntry.CssClass = tab == 0 ? "btn-tab active" : "btn-tab";
            btnTabView.CssClass = tab == 1 ? "btn-tab active" : "btn-tab";
            btnTabEdit.CssClass = tab == 2 ? "btn-tab active" : "btn-tab";

            // form: entry tab, or edit tab once a placement was picked
            pnlForm.Visible = tab == 0 || (tab == 2 && EditId > 0);
            pnlFilterBar.Visible = tab > 0;
            pnlListFooter.Visible = tab > 0;
        }

        private void SwitchTab(int tab, string sectionKey)
        {
            if (!Can(sectionKey)) { ShowMessage("ليس لديك صلاحية لهذا الجزء"); return; }

            ActiveTab = tab;
            MainMultiView.ActiveViewIndex = tab;
            lblMessage.Visible = false;
            lblSuccess.Visible = false;
            CurrentPage = 0;
            ResetForm();
            if (tab > 0) LoadAllPlacements();
        }

        protected void BtnTabEntry_Click(object sender, EventArgs e) { SwitchTab(0, "entry"); }
        protected void BtnTabView_Click(object sender, EventArgs e) { SwitchTab(1, "view"); }
        protected void BtnTabEdit_Click(object sender, EventArgs e) { SwitchTab(2, "edit"); }

        // =====================================================================
        //  HELPERS
        // =====================================================================
        private static string ToJs(object value)
        {
            return _json.Serialize(value).Replace("<", "\\u003c");
        }

        private static string RouteText(string name, string start, string end)
        {
            string text = name;
            if (start != "" || end != "") text += "  (" + start + " ← " + end + ")";
            return text;
        }

        private static string Str(object o)
        {
            return o == null || o == DBNull.Value ? "" : o.ToString();
        }

        private static object DbOrNull(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s.Trim();
        }

        private void ShowMessage(string message)
        {
            lblMessage.Text = message;
            lblMessage.Visible = true;
            lblSuccess.Visible = false;
        }

        private void ShowSuccess(string message)
        {
            lblSuccess.Text = message;
            lblSuccess.Visible = true;
            lblMessage.Visible = false;
        }

        // car_id / driver_id of the placement being edited (so they stay selectable while editing)
        private void GetEditCurrent(out int? carId, out int? driverId)
        {
            carId = null; driverId = null;
            if (EditId <= 0) return;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT car_id, driver_id FROM route_placements WHERE placement_id = @Id", conn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = EditId;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        if (r["car_id"] != DBNull.Value) carId = Convert.ToInt32(r["car_id"]);
                        if (r["driver_id"] != DBNull.Value) driverId = Convert.ToInt32(r["driver_id"]);
                    }
                }
            }
        }

        // =====================================================================
        //  DATA SOURCES  (routes + route_placements only)
        // =====================================================================

        // Route dropdown: one row per route name from `routes` (no duplicates)
        private DataTable GetRouteCatalogTable()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT MIN(route_id) AS route_id,
                       LTRIM(RTRIM(route_name)) AS route_name,
                       MIN(ISNULL(LTRIM(RTRIM(start_loc)), '')) AS start_location,
                       MIN(ISNULL(LTRIM(RTRIM(end_loc)), ''))   AS end_location
                FROM routes
                WHERE is_active = 1
                  AND route_name IS NOT NULL
                  AND LTRIM(RTRIM(route_name)) <> ''
                GROUP BY LTRIM(RTRIM(route_name))
                ORDER BY LTRIM(RTRIM(route_name))", conn))
            {
                DataTable dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        // Cars: not in a running work order now
        private DataTable GetAvailableCars()
        {
            int? curCar, curDriver;
            GetEditCurrent(out curCar, out curDriver);

            string sql = @"
                SELECT v.v_id,
                       " + CarDisplaySql + @" AS car_display,
                       " + CarModelExpr + @" AS car_model,
                       " + CarBodyExpr + @" AS car_body,
                       " + CarYearExpr + @" AS car_year,
                       " + CarPassengersExpr + @" AS car_passengers
                FROM main_vehicle_details v
                INNER JOIN car_numbers cn ON v.v_num = cn.car_number_id
                LEFT JOIN car_types ct ON v.v_type = ct.car_type_id
                LEFT JOIN car_body_type cbt ON v.v_model = cbt.body_id
                WHERE v.deleted = 0 AND v.hide = 0
                  AND ( v.v_id = @CurCar
                        OR NOT EXISTS (SELECT 1 FROM " + WO_Table + @" w
                                       WHERE w." + WO_CarCol + @" = v.v_num
                                         AND " + ActiveWorkOrderCondition() + @") )
                ORDER BY cn.plate_numbers";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                SqlParameter p = cmd.Parameters.Add("@CurCar", SqlDbType.Int);
                p.Value = curCar.HasValue ? (object)curCar.Value : DBNull.Value;

                DataTable dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        // Drivers: not in a running work order and not assigned to an active placement
        private DataTable GetAvailableDrivers()
        {
            int? curCar, curDriver;
            GetEditCurrent(out curCar, out curDriver);

            string sql = @"
                SELECT e.employee_id   AS driver_id,
                       e.employee_name AS driver_name,
                       e.phone_number  AS phone
                FROM employees e
                WHERE e.is_active = 1
                  AND LTRIM(RTRIM(e.employee_position)) = @Position
                  AND ( e.employee_id = @CurDriver
                        OR ( NOT EXISTS (SELECT 1 FROM " + WO_Table + @" w
                                         WHERE w." + WO_DriverCol + @" = e.employee_id
                                           AND " + ActiveWorkOrderCondition() + @")
                             AND NOT EXISTS (SELECT 1 FROM route_placements p
                                             WHERE p.driver_id = e.employee_id
                                               AND p.is_active = 1) ) )
                ORDER BY e.employee_name";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Position", SqlDbType.NVarChar, 150).Value = DriverPosition;
                SqlParameter p = cmd.Parameters.Add("@CurDriver", SqlDbType.Int);
                p.Value = curDriver.HasValue ? (object)curDriver.Value : DBNull.Value;

                DataTable dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        private static string CarText(DataRow row)
        {
            string text = Str(row["car_display"]).Trim();
            return string.IsNullOrEmpty(text) ? "سيارة رقم " + row["v_id"] : text;
        }

        private static string DriverText(DataRow row)
        {
            string text = Str(row["driver_name"]);
            string phone = Str(row["phone"]);
            if (!string.IsNullOrEmpty(phone)) text += " (" + phone + ")";
            return text;
        }

        // =====================================================================
        //  BIND DROPDOWNS (form)
        // =====================================================================
        private void LoadRouteList()
        {
            try
            {
                ddlRoute.Items.Clear();
                ddlRoute.Items.Add(new ListItem("-- اختر الخط --", ""));
                foreach (DataRow row in GetRouteCatalogTable().Rows)
                {
                    int routeId = Convert.ToInt32(row["route_id"]);
                    string name = Str(row["route_name"]);
                    string start = Str(row["start_location"]);
                    string end = Str(row["end_location"]);
                    ddlRoute.Items.Add(new ListItem(
                        RouteText(name, start, end),
                        routeId.ToString(CultureInfo.InvariantCulture)));
                }
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء تحميل الخطوط: " + ex.Message);
            }
        }

        private void BindCarsAndDrivers()
        {
            try
            {
                ddlCar.Items.Clear();
                ddlCar.Items.Add(new ListItem("-- اختر السيارة --", ""));
                foreach (DataRow row in GetAvailableCars().Rows)
                    ddlCar.Items.Add(new ListItem(CarText(row), row["v_id"].ToString()));

                ddlDriver.Items.Clear();
                ddlDriver.Items.Add(new ListItem("-- اختر السائق --", ""));
                foreach (DataRow row in GetAvailableDrivers().Rows)
                    ddlDriver.Items.Add(new ListItem(DriverText(row), row["driver_id"].ToString()));
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء تحميل السيارات/السائقين: " + ex.Message);
            }
        }

        private void RegisterCarData()
        {
            try
            {
                var cars = GetAvailableCars().AsEnumerable().Select(r => new
                {
                    id = r["v_id"].ToString(),
                    text = CarText(r),
                    model = Str(r["car_model"]),
                    body = Str(r["car_body"]),
                    year = Str(r["car_year"]),
                    passengers = Str(r["car_passengers"])
                }).ToList();

                ScriptManager.RegisterStartupScript(this, GetType(), "CarData",
                    "window.carsData = " + ToJs(cars) + ";", true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error registering car data: " + ex.Message);
            }
        }

        // =====================================================================
        //  LIST - data comes from route_placements only
        // =====================================================================
        private string FillFilter(DropDownList ddl, IEnumerable<string> values, string selected, string allText)
        {
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem(allText, ""));

            foreach (string v in values
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .OrderBy(x => x, StringComparer.CurrentCulture))
            {
                ddl.Items.Add(new ListItem(v, v));
            }

            ddl.ClearSelection();
            ListItem found = ddl.Items.FindByValue(selected ?? "");
            if (found != null) { found.Selected = true; return found.Value; }

            ddl.Items[0].Selected = true;
            return "";
        }

        private void LoadAllPlacements()
        {
            try
            {
                // Grid rows = route_placements.
                // Route name/locations come from the joined `routes` row (route_placements has only route_id).
                // Car plate + driver name come from the joined display tables.
                string sql = @"
                    SELECT p.placement_id,
                           p.route_id,
                           r.route_name,
                           ISNULL(r.start_loc, '') AS start_loc,
                           ISNULL(r.end_loc, '')   AS end_loc,
                           ISNULL(NULLIF(LTRIM(RTRIM(" + CarDisplaySql + @")), ''), N'غير محدد') AS car_display,
                           ISNULL(e.employee_name, ISNULL(p.driver_name, N'غير محدد')) AS driver_display
                    FROM route_placements p
                    INNER JOIN routes r ON r.route_id = p.route_id
                    LEFT JOIN main_vehicle_details v ON v.v_id = p.car_id
                    LEFT JOIN car_numbers cn ON v.v_num = cn.car_number_id
                    LEFT JOIN employees e ON e.employee_id = p.driver_id
                    ORDER BY r.route_name, r.start_loc, p.placement_id";

                DataTable all = new DataTable();
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    new SqlDataAdapter(cmd).Fill(all);
                }

                all.Columns.Add("route_display", typeof(string));
                foreach (DataRow r in all.Rows)
                    r["route_display"] = RouteText(Str(r["route_name"]), Str(r["start_loc"]), Str(r["end_loc"]));

                FilterRoute = FillFilter(ddlFilterRoute,
                    all.AsEnumerable().Select(r => Str(r["route_display"])), FilterRoute, "الكل");
                FilterCar = FillFilter(ddlFilterCar,
                    all.AsEnumerable().Select(r => Str(r["car_display"])), FilterCar, "الكل");
                FilterDriver = FillFilter(ddlFilterDriver,
                    all.AsEnumerable().Select(r => Str(r["driver_display"])), FilterDriver, "الكل");

                string fr = FilterRoute, fc = FilterCar, fd = FilterDriver;
                List<DataRow> filtered = all.AsEnumerable()
                    .Where(r => (fr == "" || Str(r["route_display"]) == fr)
                             && (fc == "" || Str(r["car_display"]) == fc)
                             && (fd == "" || Str(r["driver_display"]) == fd))
                    .ToList();

                int total = filtered.Count;
                int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));

                if (CurrentPage >= totalPages) CurrentPage = totalPages - 1;
                if (CurrentPage < 0) CurrentPage = 0;

                List<DataRow> pageRows = filtered.Skip(CurrentPage * PageSize).Take(PageSize).ToList();
                DataTable pageTable = pageRows.Count > 0 ? pageRows.CopyToDataTable() : all.Clone();

                // view tab = read only list, edit tab = list with edit / delete buttons
                if (ActiveTab == 2)
                {
                    rptEditRoutes.DataSource = pageTable;
                    rptEditRoutes.DataBind();
                }
                else
                {
                    rptViewRoutes.DataSource = pageTable;
                    rptViewRoutes.DataBind();
                }

                lblTotalCount.Text = total.ToString(CultureInfo.InvariantCulture);

                bool hasFilter = fr != "" || fc != "" || fd != "";
                lblNoRoutes.Visible = total == 0;
                lblNoRoutes.Text = hasFilter ? "لا توجد نتائج مطابقة للبحث" : "لا توجد تسكينات";

                BindPager(total, totalPages);
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ في تحميل التسكينات: " + ex.Message);
                lblNoRoutes.Visible = true;
                lblNoRoutes.Text = "حدث خطأ في تحميل التسكينات";
                pnlPager.Visible = false;
            }
        }

        private void BindPager(int total, int totalPages)
        {
            pnlPager.Visible = totalPages > 1;
            if (totalPages <= 1) return;

            int start = Math.Max(0, CurrentPage - 2);
            int end = Math.Min(totalPages - 1, start + 4);
            start = Math.Max(0, end - 4);

            DataTable pages = new DataTable();
            pages.Columns.Add("PageIndex", typeof(int));
            pages.Columns.Add("Label", typeof(string));
            pages.Columns.Add("Css", typeof(string));

            for (int i = start; i <= end; i++)
            {
                pages.Rows.Add(i,
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    i == CurrentPage ? "pager-active" : "");
            }

            rptPager.DataSource = pages;
            rptPager.DataBind();

            btnPrevPage.Enabled = CurrentPage > 0;
            btnNextPage.Enabled = CurrentPage < totalPages - 1;
            btnPrevPage.CssClass = btnPrevPage.Enabled ? "" : "pager-disabled";
            btnNextPage.CssClass = btnNextPage.Enabled ? "" : "pager-disabled";

            int from = CurrentPage * PageSize + 1;
            int to = Math.Min(total, (CurrentPage + 1) * PageSize);
            lblPagerInfo.Text = string.Format(CultureInfo.InvariantCulture,
                "عرض {0} - {1} من {2} | صفحة {3} من {4}", from, to, total, CurrentPage + 1, totalPages);
        }

        // =====================================================================
        //  FILTER / PAGER EVENTS
        // =====================================================================
        protected void BtnSearch_Click(object sender, EventArgs e)
        {
            FilterRoute = ddlFilterRoute.SelectedValue;
            FilterCar = ddlFilterCar.SelectedValue;
            FilterDriver = ddlFilterDriver.SelectedValue;
            CurrentPage = 0;
            LoadAllPlacements();
        }

        protected void BtnResetSearch_Click(object sender, EventArgs e)
        {
            FilterRoute = "";
            FilterCar = "";
            FilterDriver = "";
            CurrentPage = 0;
            LoadAllPlacements();
        }

        protected void BtnPrevPage_Click(object sender, EventArgs e)
        {
            if (CurrentPage > 0) CurrentPage--;
            LoadAllPlacements();
        }

        protected void BtnNextPage_Click(object sender, EventArgs e)
        {
            CurrentPage++;
            LoadAllPlacements();
        }

        protected void rptPager_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "GoPage") return;

            int page;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out page))
            {
                CurrentPage = page;
                LoadAllPlacements();
            }
        }

        // =====================================================================
        //  SAVE (add / update placement in route_placements)
        // =====================================================================
        protected void BtnSaveRoute_Click(object sender, EventArgs e)
        {
            try
            {
                if (!Can(EditId > 0 ? "edit" : "entry")) { ShowMessage("ليس لديك صلاحية لهذا الإجراء"); return; }

                if (string.IsNullOrEmpty(ddlRoute.SelectedValue)) { ShowMessage("الرجاء اختيار الخط"); return; }
                if (string.IsNullOrEmpty(ddlCar.SelectedValue)) { ShowMessage("الرجاء اختيار السيارة"); return; }
                if (string.IsNullOrEmpty(ddlDriver.SelectedValue)) { ShowMessage("الرجاء اختيار السائق"); return; }

                int routeId = int.Parse(ddlRoute.SelectedValue, CultureInfo.InvariantCulture);
                int carId = int.Parse(ddlCar.SelectedValue, CultureInfo.InvariantCulture);
                int driverId = int.Parse(ddlDriver.SelectedValue, CultureInfo.InvariantCulture);

                // Re-check availability on the server
                DataRow[] carRows = GetAvailableCars().Select("v_id = " + carId);
                if (carRows.Length == 0) { ShowMessage("هذه السيارة غير متاحة (موجودة في مأمورية حالياً)"); BindCarsAndDrivers(); return; }

                DataRow[] driverRows = GetAvailableDrivers().Select("driver_id = " + driverId);
                if (driverRows.Length == 0) { ShowMessage("هذا السائق غير متاح (موجود في مأمورية أو مسكّن على سيارة)"); BindCarsAndDrivers(); return; }

                string driverName = Str(driverRows[0]["driver_name"]);
                string driverPhone = Str(driverRows[0]["phone"]);

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string sql;
                    if (EditId > 0)
                    {
                        sql = @"
                            UPDATE route_placements
                            SET route_id     = @RouteId,
                                car_id       = @CarId,
                                driver_id    = @DriverId,
                                driver_name  = @DriverName,
                                driver_phone = @DriverPhone,
                                is_active    = 1
                            WHERE placement_id = @PlacementId";
                    }
                    else
                    {
                        sql = @"
                            INSERT INTO route_placements
                            (route_id, car_id, driver_id, driver_name, driver_phone,
                             start_date, end_date, is_active)
                            VALUES
                            (@RouteId, @CarId, @DriverId, @DriverName, @DriverPhone,
                             @StartDate, @EndDate, 1)";
                    }

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@RouteId", routeId);
                        cmd.Parameters.AddWithValue("@CarId", carId);
                        cmd.Parameters.AddWithValue("@DriverId", driverId);
                        cmd.Parameters.AddWithValue("@DriverName", DbOrNull(driverName));
                        cmd.Parameters.AddWithValue("@DriverPhone", DbOrNull(driverPhone));

                        if (EditId > 0)
                        {
                            cmd.Parameters.AddWithValue("@PlacementId", EditId);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@StartDate", DateTime.Now);
                            cmd.Parameters.AddWithValue("@EndDate", DateTime.Now.AddYears(1));
                        }
                        cmd.ExecuteNonQuery();
                    }
                }

                bool wasEdit = EditId > 0;
                ResetForm();
                if (ActiveTab > 0) LoadAllPlacements();
                ShowSuccess(wasEdit ? "تم تعديل التسكين بنجاح" : "تم حفظ التسكين بنجاح");
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء حفظ البيانات: " + ex.Message);
            }
        }

        protected void BtnClearRoute_Click(object sender, EventArgs e)
        {
            ResetForm();
        }

        private void ResetForm()
        {
            EditId = 0;
            pnlEditMode.Visible = false;
            lblFormTitle.Text = "تسكين سيارة على خط";
            btnSaveRoute.Text = "حفظ التسكين";

            ddlRoute.ClearSelection();
            ddlCar.ClearSelection();
            ddlDriver.ClearSelection();
            BindCarsAndDrivers();
        }

        // =====================================================================
        //  EDIT / DELETE (from the list, on route_placements)
        // =====================================================================
        protected void rptAllRoutes_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int placementId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out placementId)) return;

            // only the edit tab has these buttons; the permission is checked again on the server
            if (!Can("edit")) { ShowMessage("ليس لديك صلاحية التعديل أو الحذف"); return; }
            ActiveTab = 2;
            MainMultiView.ActiveViewIndex = 2;

            if (e.CommandName == "EditPlacement") StartEdit(placementId);
            else if (e.CommandName == "DeletePlacement") DeletePlacement(placementId);
        }

        private void StartEdit(int placementId)
        {
            try
            {
                int routeId = 0;
                int? carId = null, driverId = null;
                bool found = false;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT route_id, car_id, driver_id FROM route_placements WHERE placement_id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", placementId);
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            found = true;
                            if (r["route_id"] != DBNull.Value) routeId = Convert.ToInt32(r["route_id"]);
                            if (r["car_id"] != DBNull.Value) carId = Convert.ToInt32(r["car_id"]);
                            if (r["driver_id"] != DBNull.Value) driverId = Convert.ToInt32(r["driver_id"]);
                        }
                    }
                }

                if (!found) { ShowMessage("التسكين غير موجود"); return; }

                EditId = placementId;
                BindCarsAndDrivers();

                // Select the route in the dropdown by its route_id
                string key = routeId.ToString(CultureInfo.InvariantCulture);
                if (ddlRoute.Items.FindByValue(key) == null)
                {
                    // route row is not in the dropdown (e.g. another row of the same name): add it so it is selectable
                    string name = "", start = "", end = "";
                    using (SqlConnection conn = new SqlConnection(_connectionString))
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT route_name, start_loc, end_loc FROM routes WHERE route_id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", routeId);
                        conn.Open();
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                name = Str(r["route_name"]);
                                start = Str(r["start_loc"]);
                                end = Str(r["end_loc"]);
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(name))
                        ddlRoute.Items.Add(new ListItem(RouteText(name, start, end), key));
                }
                ddlRoute.ClearSelection();
                ListItem routeItem = ddlRoute.Items.FindByValue(key);
                if (routeItem != null) routeItem.Selected = true;

                ddlCar.ClearSelection();
                if (carId.HasValue && ddlCar.Items.FindByValue(carId.Value.ToString()) != null)
                    ddlCar.SelectedValue = carId.Value.ToString();

                ddlDriver.ClearSelection();
                if (driverId.HasValue && ddlDriver.Items.FindByValue(driverId.Value.ToString()) != null)
                    ddlDriver.SelectedValue = driverId.Value.ToString();

                pnlEditMode.Visible = true;
                lblFormTitle.Text = "تعديل التسكين";
                btnSaveRoute.Text = "حفظ التعديلات";
                lblMessage.Visible = false;
                lblSuccess.Visible = false;

                ScriptManager.RegisterStartupScript(this, GetType(), "scrollTop",
                    "window.scrollTo(0, 0);", true);
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء تحميل بيانات التسكين: " + ex.Message);
            }
        }

        private void DeletePlacement(int placementId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand del = new SqlCommand(
                    "DELETE FROM route_placements WHERE placement_id = @Id", conn))
                {
                    del.Parameters.AddWithValue("@Id", placementId);
                    conn.Open();
                    del.ExecuteNonQuery();
                }

                ResetForm();
                LoadAllPlacements();
                ShowSuccess("تم حذف التسكين بنجاح");
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء حذف التسكين: " + ex.Message);
            }
        }
    }
}
