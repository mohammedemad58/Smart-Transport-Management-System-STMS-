using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Data.SqlClient;
using System.Text;
using System.Web;
using System.Web.Caching;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    /// <summary>
    /// One part of a page that the admin can give to a role separately
    /// (e.g. "entry", "view", "edit", "delete" of the same page).
    /// </summary>
    public class SectionInfo
    {
        public string Key;          // stored in dbo.role_page_sections.section_key
        public string Title;        // Arabic title shown on the admin page

        // Server control IDs that belong to this section (tab buttons, action buttons, grids, panels).
        // Hidden + their postbacks refused when the role does not have the section.
        public string[] Controls = new string[0];

        // <asp:View> IDs of the page's MultiView that belong to this section.
        public string[] Views = new string[0];

        // Client-side tab panes (the id of the pane, e.g. "tabGates") that belong to this section.
        public string[] ClientTabs = new string[0];
    }

    public class PageInfo
    {
        public string Path;        // "~/fuel_entry.aspx"
        public string Title;       // Arabic title shown in the menu / admin page
        public string Icon;        // Font Awesome class, e.g. "fa-gas-pump"
        public bool ShowInMenu;    // false = not a menu link (profile / settings live in the user dropdown)
        public string MultiViewId; // ID of the page's server-side tab MultiView (null if the page has none)
        public List<SectionInfo> Sections = new List<SectionInfo>();

        public PageInfo(string path, string title, string icon, bool showInMenu)
        {
            Path = path; Title = title; Icon = icon; ShowInMenu = showInMenu;
        }

        public PageInfo Add(string key, string title)
        {
            return Add(key, title, "", "", "");
        }

        /// <summary>controls / views / clientTabs are comma separated lists (may be empty).</summary>
        public PageInfo Add(string key, string title, string controls, string views, string clientTabs)
        {
            SectionInfo s = new SectionInfo();
            s.Key = key;
            s.Title = title;
            s.Controls = Split(controls);
            s.Views = Split(views);
            s.ClientTabs = Split(clientTabs);
            Sections.Add(s);
            return this;
        }

        public PageInfo WithMultiView(string id)
        {
            MultiViewId = id;
            return this;
        }

        private static string[] Split(string list)
        {
            if (string.IsNullOrEmpty(list)) return new string[0];
            string[] parts = list.Split(',');
            List<string> result = new List<string>();
            foreach (string p in parts)
            {
                string t = p.Trim();
                if (t.Length > 0) result.Add(t);
            }
            return result.ToArray();
        }
    }

    public class RoleInfo
    {
        public string Key;
        public string Title;
        public bool BuiltIn;
    }

    /// <summary>
    /// Role -> allowed pages AND allowed sections of each page.
    /// The data lives in dbo.role_page_sections and is edited by the admin from role_permissions.aspx.
    /// Nothing is given by default: a role has exactly what the admin ticked, nothing more.
    /// A page is open for a role when at least one of its sections is ticked.
    /// Admin is never restricted and is not stored here.
    /// </summary>
    public static class RolePermissions
    {
        public const string RoleAdmin = "admin";
        public const string RoleDriver = "driver";
        public const string RoleGarageWriter = "garagewriter";
        public const string RoleVehicleObserver = "vehicleobserver";
        public const string RoleOperationManager = "operationmanager";

        private const string CachePrefix = "role_sections_";

        // ------------------------------------------------------------------
        // Every page (and every section of it) the admin can give to a role.
        // To make a NEW page assignable, add one entry here.
        // To split a page into more sections, add .Add(...) lines to its entry.
        // Every page the admin can give to a role is listed here, including the former admin-only ones
        // (lookup_management, driver_register, role_permissions).
        //
        // Add(key, title, controls, views, clientTabs):
        //   controls   = server control IDs hidden / refused when the section is not given
        //   views      = <asp:View> IDs of the page MultiView
        //   clientTabs = ids of client-side tab panes
        // A control / view / tab listed in several sections stays available when ANY of them is given.
        // ------------------------------------------------------------------
        public static readonly List<PageInfo> Catalog = new List<PageInfo>
        {
            new PageInfo("~/DriverTripEntry.aspx", "ادخال بيان للسائق", "fa-user-friends", true)
                .Add("view",      "عرض أوامر الشغل والبحث",   "btnSearch,gvWorkOrders,workOrdersPanel", "", "")
                .Add("start",     "بدء الرحلة",                "btnStartTrip", "", "")
                .Add("breakdown", "الإبلاغ عن عطل",            "btnBreakdown", "", "")
                .Add("end",       "إنهاء الرحلة",              "btnEndTrip", "", "")
                .Add("cancel",    "إلغاء الرحلة",              "btnCancel", "", ""),

            new PageInfo("~/fuel_entry.aspx", "إدارة الوقود والكروت", "fa-gas-pump", true)
                .WithMultiView("MainMultiView")
                .Add("entry",           "إدخال بيانات الوقود",              "btnGroupFuel,btnTabFuel,btnSaveFuel,btnResetFuel", "viewFuel", "")
                .Add("tx_view",         "عرض معاملات الكروت",               "btnGroupCards,btnTabTransactions,gvTransactions", "viewTransactions", "")
                .Add("tx_add",          "إضافة معاملة كارت (شحن / تحويل)",  "btnGroupCards,btnTabTransactions,btnAddTransaction", "viewTransactions", "")
                .Add("tx_delete",       "حذف معاملة كارت",                  "btnGroupCards,btnTabTransactions,gvTransactions,btnDeleteTransaction", "viewTransactions", "")
                .Add("report_fuel",     "تقرير استهلاك الوقود",             "btnGroupFuel,btnTabReport,pnlReportFilter,btnRptSearch,gvFuel", "viewReport", "")
                .Add("report_card",     "تقرير معاملات الكروت",             "btnGroupCards,btnTabCardReport,pnlReportFilter,btnRptSearch,gvCardTransactions", "viewCardReport", "")
                .Add("report_analysis", "تحليل الاستهلاك",                  "btnGroupFuel,btnTabAnalysis,pnlReportFilter,btnRptSearch", "viewAnalysis", "")
                .Add("report_export",   "تصدير تقرير الوقود إلى Excel",     "btnExportExcel", "", ""),

            new PageInfo("~/GarageWriterApproval.aspx", "موافقة كاتب الجراج", "fa-pen-fancy", true)
                .Add("access", "فتح صفحة الموافقة"),

            new PageInfo("~/VehicleObserverApproval.aspx", "موافقة ملاحظ المركبات", "fa-binoculars", true)
                .Add("access", "فتح صفحة الموافقة"),

            new PageInfo("~/OperationManagerApproval.aspx", "موافقة مدير التشغيل", "fa-user-tie", true)
                .Add("access", "فتح صفحة الموافقة"),

            // every card / alert / chart of the dashboard is its own section (keys are read by dashboard.aspx.cs)
            new PageInfo("~/dashboard.aspx", "لوحة التحكم", "fa-home", true)
                .Add("kpi_vehicles", "بطاقة المركبات + جدول الملخص")
                .Add("kpi_routes", "بطاقة الخطوط + جدول الملخص")
                .Add("kpi_drivers", "بطاقة السائقين + جدول الملخص")
                .Add("kpi_subscribers", "بطاقة المشتركين + جدول الملخص")
                .Add("kpi_trips", "بطاقة أوامر التشغيل (الرحلات) + جدول الملخص")
                .Add("kpi_employees", "بطاقة الموظفين + جدول الملخص")
                .Add("kpi_maint", "بطاقة الصيانة + جدول الملخص")
                .Add("kpi_fuel", "بطاقة استهلاك الوقود + جدول الملخص")
                .Add("kpi_fuelcards", "بطاقة كروت الوقود + جدول الملخص")
                .Add("kpi_viol", "بطاقة المخالفات + جدول الملخص")
                .Add("kpi_docs", "بطاقة وثائق المركبات (ترخيص وتأمين) المنتهية + جدول الملخص")
                .Add("kpi_tolls", "بطاقة رسوم البوابات + جدول الملخص")
                .Add("alert_docs", "تنبيه الوثائق المنتهية")
                .Add("alert_drivers", "تنبيه رخص السائقين")
                .Add("alert_routes", "تنبيه الخطوط المنتهية")
                .Add("chart_employees", "رسم لتوزيع الصلاحيات علي الموظفين")
                .Add("chart_vehicle_types", "رسم المركبات حسب النوع")
                .Add("chart_vehicle_status", "رسم حالة المركبات")
                .Add("chart_maintenance_types", "رسم أنواع الصيانة")
                .Add("chart_routes", "رسم أداء الخطوط")
                .Add("chart_drivers", "رسم أداء السائقين")
                .Add("chart_maint_monthly", "رسم الصيانة الشهري")
                .Add("chart_fuel_monthly", "رسم الوقود الشهري")
                .Add("chart_viol_monthly", "رسم المخالفات الشهري")
                .Add("chart_subscriptions", "رسم الاشتراكات الشهري")
                .Add("chart_docs", "رسم حالة الوثائق")
                .Add("chart_top_fuel", "رسم أعلى المركبات استهلاكاً للوقود")
                .Add("table_expiring", "جدول التراخيص المنتهية / القريبة الانتهاء"),

            new PageInfo("~/vehicle_management.aspx", "إدارة المركبات", "fa-car", true)
                .WithMultiView("MainMultiView")
                .Add("entry",    "إدخال سيارة جديدة",                       "btnTabEntry", "viewEntry", "")
                .Add("view",     "استعلام عن بيانات سيارة (سياراته فقط)",   "btnTabSearch", "viewSearch", "")
                .Add("view_all", "عرض قائمة كل السيارات",                   "gvSearchChassis,btnToggleSearchGrid,pnlSearchGrid", "", "")
                .Add("edit",     "تعديل بيانات السيارة",                    "btnTabEdit,gvEditChassis,btnToggleEditGrid,pnlEditGridBody", "viewEdit", ""),

            new PageInfo("~/DriverInquiry.aspx", "إدارة السائقين", "fa-id-badge", true)
                .Add("add",  "إضافة سائق",              "btnAddDriver,btnCancelDriver", "", "tabAddDriver")
                .Add("view", "عرض / بحث السائقين",      "btnSearch,gvDriversList,gvDriverTasks,resultBox", "", "tabDriverList")
                .Add("edit", "تعديل بيانات سائق",       "btnEdit,btnUpdateDriver,btnCancelDriver,btnSearch,gvDriversList", "", "tabAddDriver,tabDriverList"),

            new PageInfo("~/routes_management.aspx", "تسكين السيارة/الخط", "fa-th-large", true)
                .WithMultiView("MainMultiView")
                .Add("entry", "إدخال تسكين جديد",      "btnTabEntry", "viewEntry", "")
                .Add("view",  "عرض التسكينات",         "btnTabView,rptViewRoutes", "viewView", "")
                .Add("edit",  "تعديل وحذف التسكينات",  "btnTabEdit,rptEditRoutes", "viewEdit", ""),

            new PageInfo("~/employee_subscriber_management.aspx", "تسكين المشتركين - الخط", "fa-id-card", true)
                .Add("entry", "إضافة اشتراك جديد",     "pnlFormSection,btnSaveSubscription,btnClearSubscription", "", "")
                .Add("view",  "عرض / بحث المشتركين",   "pnlSearchSection,gvSubscribers,btnSearchSubscribers,btnResetSubscribers", "", "")
                .Add("edit",  "تعديل اشتراك",          "pnlFormSection,pnlSearchSection,gvSubscribers,btnSearchSubscribers,btnResetSubscribers,btnEditSubscription,btnSaveSubscription,btnClearSubscription", "", ""),

            new PageInfo("~/car_maintenance.aspx", "إدارة بيانات الصيانة", "fa-wrench", true)
                .WithMultiView("MainMultiView")
                .Add("entry",    "إدخال صيانة",              "btnTabEntry", "viewEntry", "")
                .Add("overhaul", "إدخال عمرة الموتور",       "btnSaveOverhaul,btnClearOverhaul", "", "")
                .Add("view",     "عرض الصيانة",              "btnTabView", "viewView", "")
                .Add("edit",     "تعديل الصيانة",            "btnTabEdit,btnSaveEdit,btnCancelEdit,btnEditRecView", "viewEdit", "")
                .Add("delete",   "حذف سجل صيانة",            "btnDeleteEdit", "", ""),

            new PageInfo("~/toll_management.aspx", "إدارة تحصيل الرسوم", "fa-hand-holding-usd", true)
                .Add("tx_view",      "عرض / بحث معاملات الرسوم", "btnSearch,btnReset,gvTransactions,searchResults", "", "tabSearchResults")
                .Add("subscription", "إدخال اشتراك",             "btnSaveSubscription,btnClearSubscription", "", "tabSubscription")
                .Add("gates_view",   "عرض البوابات",             "gvGates", "", "tabGates")
                .Add("gates_add",    "إضافة بوابة",              "btnSaveGate,btnClearGate", "", "tabGates")
                .Add("gates_edit",   "تعديل / تفعيل / إيقاف بوابة", "gvGates,btnEditGate,btnToggleStatus,btnSaveGate,btnClearGate", "", "tabGates"),

            new PageInfo("~/traffic_violations.aspx", "إدارة المخالفات المرورية", "fa-gavel", true)
                .Add("view", "عرض / بحث المخالفات", "btnSearch,btnReset,gvViolations,searchResults", "", "tabSearchResults")
                .Add("add",  "إضافة مخالفة",        "btnSave,btnClear", "", "tabAddViolation"),

            new PageInfo("~/work_order.aspx", "بيان أمر شغل", "fa-clipboard-list", true)
                .Add("view",  "عرض / بحث أوامر الشغل",   "btnSearchOperations,gvSearchResults,searchResults", "", "tabSearch")
                .Add("entry", "إدخال أمر شغل",           "btnSave,btnClear", "", "tabForm")
                .Add("edit",  "تعديل أمر شغل",           "btnSelect,btnSave,btnClear,btnSearchOperations,gvSearchResults,searchResults", "", "tabForm,tabSearch")
                .Add("print", "طباعة أمر الشغل",         "btnPrint", "", ""),

            // ---- pages that used to be admin-only: now ordinary pages, every part is a section ----

            new PageInfo("~/lookup_management.aspx", "إدارة القوائم الرئيسية", "fa-database", true)
                .Add("car_types",     "أنواع السيارات",            "btnAddCarType,gvCarTypes,txtSearchCarType", "", "carTypes,carTypesSection")
                .Add("car_models",    "سنة الصنع",                 "btnAddModel,gvModels,txtSearchModel", "", "carModels,carModelsSection")
                .Add("body_types",    "هياكل السيارات",            "btnAddCarBodyType,gvCarBodyTypes,txtSearchCarBodyType", "", "carBodyTypes,carBodyTypesSection")
                .Add("car_status",    "حالات السيارة",             "btnAddStatus,gvStatus,txtSearchStatus", "", "carStatus,carStatusSection")
                .Add("traffic_units", "وحدات المرور",              "btnAddTrafficUnit,gvTrafficUnits,txtSearchTrafficUnit", "", "trafficUnits,trafficUnitsSection")
                .Add("fuel_types",    "أنواع الوقود",              "btnAddFuelType,gvFuelTypes,txtSearchFuelType", "", "fuelTypes,fuelTypesSection")
                .Add("fuel_prices",   "أسعار الوقود والغاز",       "gvFuelLiquidPrices,gvGasPrices", "", "fuelPrices,fuelPricesSection")
                .Add("license_types", "أنواع الترخيص",             "btnAddLicenseType,gvLicenseTypes,txtSearchLicenseType", "", "licenseTypes,licenseTypesSection")
                .Add("insurance",     "شركات التأمين",             "btnAddInsuranceCompany,gvInsuranceCompanies,txtSearchInsuranceCompany", "", "insuranceCompanies,insuranceCompaniesSection")
                .Add("violations",    "أنواع المخالفات",           "btnAddViolationType,gvViolationTypes,txtSearchViolationType", "", "violationTypes,violationTypesSection")
                .Add("cards",         "إدارة الكروت",              "btnAddCard,rptCards", "", "cardsManagement,cardsManagementSection")
                .Add("employees",     "الموظفين والفئات والوظائف", "btnAddEmployee,gvEmployees,btnSearchEmp,btnResetEmp,btnAddCategory,gvCategories,btnAddPosition,gvPositions,btnSaveQuickPosition", "", "employees,employeesSection")
                .Add("routes",        "إدارة المسارات",            "btnAddLookupRoute,gvLookupRoutes,txtSearchLookupRoute", "", "routesManagement,routesManagementSection"),

            new PageInfo("~/driver_register.aspx", "تسجيل الحسابات", "fa-user-plus", true)
                .Add("entry", "إدخال حساب جديد",                          "btnSave,btnClear", "", "tabEntry")
                .Add("view",  "عرض الحسابات الحالية",                      "gvDriverLogins", "", "tabView")
                .Add("edit",  "تعديل حساب / إعادة تعيين كلمة المرور",    "gvEditLogins,pnlEditForm,btnUpdateAccount,btnCancelEdit", "", "tabEdit"),

            new PageInfo("~/role_permissions.aspx", "صلاحيات الصفحات", "fa-user-shield", true)
                .Add("entry", "إدخال وتعديل الصلاحيات", "ddlRole,rptPages,btnSave,btnSelectAll,btnClearAll", "", "tabEntry")
                .Add("view",  "عرض ملخص الصلاحيات",     "gvSummary", "", "tabView")
        };

        // Built-in roles: only the Arabic title (nothing is given to them by default).
        private static readonly string[][] BuiltInRoles = new string[][]
        {
            new string[] { RoleDriver,           "سائق" },
            new string[] { RoleGarageWriter,     "كاتب جراج" },
            new string[] { RoleVehicleObserver,  "ملاحظ المركبات" },
            new string[] { RoleOperationManager, "مدير تشغيل" }
        };

        private static string ConnString
        {
            get { return ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString; }
        }

        // ------------------------------------------------------------------
        // Role names
        // ------------------------------------------------------------------

        /// <summary>
        /// Turns the text stored in login.role into a role key.
        /// Known names/aliases become the built-in keys; any other text becomes its own
        /// (lower-cased) key, so every position from employee_positions can be a role.
        /// </summary>
        public static string NormalizeRole(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";

            string value = raw.Trim().ToLowerInvariant();
            while (value.Contains("  ")) value = value.Replace("  ", " ");
            if (value.Length == 0) return "";

            switch (value)
            {
                case "admin":
                    return RoleAdmin;

                case "driver":
                case "سائق":
                    return RoleDriver;

                case "كاتب جراج":
                case "كاتب الجراج":
                    return RoleGarageWriter;

                case "ملاحظ المركبات":
                case "ملاحظ مركبات":
                case "observer":
                case "مراقب":
                    return RoleVehicleObserver;

                case "مدير تشغيل":
                case "مدير التشغيل":
                    return RoleOperationManager;

                default:
                    return value;
            }
        }

        public static string GetRoleTitle(string roleKey)
        {
            foreach (string[] r in BuiltInRoles)
                if (r[0] == roleKey) return r[1];
            return roleKey;
        }

        /// <summary>All roles the admin can configure: the 4 built-in ones + every other position / role in use.</summary>
        public static List<RoleInfo> GetRoles()
        {
            List<RoleInfo> list = new List<RoleInfo>();
            HashSet<string> seen = new HashSet<string>();

            foreach (string[] r in BuiltInRoles)
            {
                list.Add(new RoleInfo { Key = r[0], Title = r[1], BuiltIn = true });
                seen.Add(r[0]);
            }

            try
            {
                using (SqlConnection con = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT position_name AS n FROM dbo.employee_positions WHERE is_active = 1
                      UNION
                      SELECT role AS n FROM dbo.login WHERE role IS NOT NULL", con))
                {
                    con.Open();
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string raw = rd["n"].ToString();
                            string key = NormalizeRole(raw);
                            if (key.Length == 0 || key == RoleAdmin || seen.Contains(key)) continue;
                            seen.Add(key);
                            list.Add(new RoleInfo { Key = key, Title = raw.Trim(), BuiltIn = false });
                        }
                    }
                }
            }
            catch
            {
                // Only the built-in roles are listed if the DB can't be read.
            }

            return list;
        }

        // ------------------------------------------------------------------
        // Pages and sections
        // ------------------------------------------------------------------

        public static PageInfo FindPage(string path)
        {
            foreach (PageInfo p in Catalog)
                if (string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        /// <summary>The key used inside the allowed-sections set, e.g. "~/fuel_entry.aspx|entry".</summary>
        public static string SectionKey(string pagePath, string sectionKey)
        {
            return (pagePath ?? "").Trim().ToLowerInvariant() + "|" + (sectionKey ?? "").Trim().ToLowerInvariant();
        }

        private class RoleData
        {
            public HashSet<string> Sections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public HashSet<string> Pages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Loads what the admin gave to the role. Cached for 10 minutes, cleared on every save.</summary>
        private static RoleData LoadRole(string roleKey)
        {
            if (string.IsNullOrEmpty(roleKey)) return new RoleData();

            RoleData cached = HttpRuntime.Cache[CachePrefix + roleKey] as RoleData;
            if (cached != null) return cached;

            RoleData data = new RoleData();
            bool loaded = false;

            try
            {
                using (SqlConnection con = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT page_path, section_key FROM dbo.role_page_sections WHERE role_key = @r", con))
                {
                    cmd.Parameters.AddWithValue("@r", roleKey);
                    con.Open();
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            PageInfo page = FindPage(rd["page_path"].ToString());
                            if (page == null) continue;

                            string sec = rd["section_key"].ToString();
                            bool known = false;
                            foreach (SectionInfo s in page.Sections)
                                if (string.Equals(s.Key, sec, StringComparison.OrdinalIgnoreCase)) { known = true; break; }
                            if (!known) continue;

                            data.Sections.Add(SectionKey(page.Path, sec));
                            data.Pages.Add(page.Path);
                        }
                    }
                }
                loaded = true;
            }
            catch
            {
                // table missing / DB problem -> nothing is given (not cached, so it recovers by itself)
            }

            if (loaded)
            {
                HttpRuntime.Cache.Insert(CachePrefix + roleKey, data, null,
                    DateTime.UtcNow.AddMinutes(10), Cache.NoSlidingExpiration);
            }
            return data;
        }

        /// <summary>Allowed pages ("~/x.aspx") of a role: every page with at least one ticked section.</summary>
        public static HashSet<string> GetAllowedPages(string roleKey)
        {
            return LoadRole(roleKey).Pages;
        }

        /// <summary>Allowed sections of a role as "~/page.aspx|section" keys (see SectionKey).</summary>
        public static HashSet<string> GetAllowedSections(string roleKey)
        {
            return LoadRole(roleKey).Sections;
        }

        public static bool IsSectionAllowed(string roleKey, string pagePath, string sectionKey)
        {
            return LoadRole(roleKey).Sections.Contains(SectionKey(pagePath, sectionKey));
        }

        /// <summary>
        /// First page to open for a role (null = the role has no page at all).
        /// Nothing is forced: it is the first page of the catalog the admin gave to the role.
        /// </summary>
        public static string GetHomePage(string roleKey)
        {
            HashSet<string> allowed = GetAllowedPages(roleKey);

            foreach (PageInfo p in Catalog)
                if (p.ShowInMenu && allowed.Contains(p.Path)) return p.Path;

            foreach (PageInfo p in Catalog)
                if (allowed.Contains(p.Path)) return p.Path;

            return null;
        }

        /// <summary>
        /// Replaces everything the role has. Each item is a key built with SectionKey(page, section);
        /// unknown pages / sections are ignored. An empty list = the role gets nothing.
        /// </summary>
        public static void SaveRoleSections(string roleKey, IEnumerable<string> sectionKeys)
        {
            if (string.IsNullOrEmpty(roleKey) || roleKey == RoleAdmin)
                throw new ArgumentException("Invalid role");

            HashSet<string> wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string k in sectionKeys) wanted.Add(k);

            List<string[]> rows = new List<string[]>();   // { page_path, section_key }
            foreach (PageInfo p in Catalog)
            {
                foreach (SectionInfo s in p.Sections)
                {
                    if (wanted.Contains(SectionKey(p.Path, s.Key)))
                        rows.Add(new string[] { p.Path, s.Key });
                }
            }

            using (SqlConnection con = new SqlConnection(ConnString))
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction())
                {
                    using (SqlCommand del = new SqlCommand(
                        "DELETE FROM dbo.role_page_sections WHERE role_key = @r", con, tx))
                    {
                        del.Parameters.AddWithValue("@r", roleKey);
                        del.ExecuteNonQuery();
                    }

                    foreach (string[] row in rows)
                    {
                        using (SqlCommand ins = new SqlCommand(
                            "INSERT INTO dbo.role_page_sections (role_key, page_path, section_key) VALUES (@r, @p, @s)", con, tx))
                        {
                            ins.Parameters.AddWithValue("@r", roleKey);
                            ins.Parameters.AddWithValue("@p", row[0]);
                            ins.Parameters.AddWithValue("@s", row[1]);
                            ins.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                }
            }

            HttpRuntime.Cache.Remove(CachePrefix + roleKey);
        }

        // ------------------------------------------------------------------
        // Enforcement inside a page (called from Site.master for every non-admin request)
        // ------------------------------------------------------------------

        private class Resolved
        {
            public HashSet<string> DeniedControls = new HashSet<string>();
            public HashSet<string> DeniedViews = new HashSet<string>();
            public HashSet<string> DeniedTabs = new HashSet<string>();
            public List<string> AllowedTabs = new List<string>();   // in catalog order
        }

        private static Resolved Resolve(PageInfo page, string roleKey)
        {
            Resolved r = new Resolved();
            HashSet<string> allowedSections = GetAllowedSections(roleKey);

            HashSet<string> okControls = new HashSet<string>();
            HashSet<string> okViews = new HashSet<string>();
            HashSet<string> okTabs = new HashSet<string>();
            HashSet<string> allControls = new HashSet<string>();
            HashSet<string> allViews = new HashSet<string>();
            HashSet<string> allTabs = new HashSet<string>();

            foreach (SectionInfo s in page.Sections)
            {
                bool ok = allowedSections.Contains(SectionKey(page.Path, s.Key));

                foreach (string c in s.Controls) { allControls.Add(c); if (ok) okControls.Add(c); }
                foreach (string v in s.Views) { allViews.Add(v); if (ok) okViews.Add(v); }
                foreach (string t in s.ClientTabs)
                {
                    allTabs.Add(t);
                    if (ok) { okTabs.Add(t); if (!r.AllowedTabs.Contains(t)) r.AllowedTabs.Add(t); }
                }
            }

            foreach (string c in allControls) if (!okControls.Contains(c)) r.DeniedControls.Add(c);
            foreach (string v in allViews) if (!okViews.Contains(v)) r.DeniedViews.Add(v);
            foreach (string t in allTabs) if (!okTabs.Contains(t)) r.DeniedTabs.Add(t);
            return r;
        }

        private static bool NameMatches(string name, string id)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name == id
                || name.EndsWith("$" + id, StringComparison.Ordinal)
                || name.Contains("$" + id + "$");
        }

        /// <summary>
        /// Refuses a postback that comes from a control of a section the role does not have
        /// (hiding a button is not enough: a request can be forged).
        /// </summary>
        public static void GuardPostback(Page page, string roleKey, string pagePath)
        {
            PageInfo info = FindPage(pagePath);
            if (info == null || !string.Equals(page.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase)) return;

            Resolved r = Resolve(info, roleKey);
            if (r.DeniedControls.Count == 0) return;

            NameValueCollection form = page.Request.Form;
            string target = form["__EVENTTARGET"];

            foreach (string id in r.DeniedControls)
            {
                bool hit = NameMatches(target, id);
                if (!hit)
                {
                    foreach (string key in form.AllKeys)
                    {
                        if (NameMatches(key, id)) { hit = true; break; }
                    }
                }

                if (hit)
                {
                    // Back to the same page with a plain GET (no form data, so no loop).
                    page.Response.Redirect(page.Request.RawUrl, true);
                    return;
                }
            }
        }

        /// <summary>
        /// First request only: if the page opens on a tab (MultiView view) the role does not have,
        /// open the first tab it does have, using the page's own tab-button handler.
        /// </summary>
        public static void ApplyDefaultTab(Page page, string roleKey, string pagePath)
        {
            PageInfo info = FindPage(pagePath);
            if (info == null || string.IsNullOrEmpty(info.MultiViewId)) return;

            MultiView mv = FindControlDeep(page, info.MultiViewId) as MultiView;
            if (mv == null || mv.ActiveViewIndex < 0) return;

            Resolved r = Resolve(info, roleKey);
            View active = mv.GetActiveView();
            if (active == null || !r.DeniedViews.Contains(active.ID)) return;

            HashSet<string> allowedSections = GetAllowedSections(roleKey);
            foreach (SectionInfo s in info.Sections)
            {
                if (s.Views.Length == 0 || !allowedSections.Contains(SectionKey(info.Path, s.Key))) continue;

                // the tab button of this section (named btnTab...)
                foreach (string cid in s.Controls)
                {
                    if (!cid.StartsWith("btnTab", StringComparison.Ordinal)) continue;
                    IPostBackEventHandler btn = FindControlDeep(page, cid) as IPostBackEventHandler;
                    if (btn != null)
                    {
                        btn.RaisePostBackEvent("");
                        return;
                    }
                }

                // no tab button: just switch the view
                foreach (View v in mv.Views)
                {
                    if (v.ID == s.Views[0]) { mv.SetActiveView(v); return; }
                }
            }
        }

        /// <summary>
        /// Just before the page is drawn: grids / repeaters of a missing section are removed from the page
        /// (their data never reaches the browser); buttons, panels and tabs are hidden with CSS;
        /// client-side tab panes of a missing section are hidden and the first allowed tab is opened.
        /// </summary>
        public static void ApplyHiding(Page page, string roleKey, string pagePath)
        {
            PageInfo info = FindPage(pagePath);
            if (info == null) return;

            Resolved r = Resolve(info, roleKey);
            if (r.DeniedControls.Count == 0 && r.DeniedTabs.Count == 0) return;

            List<string> cssIds = new List<string>();
            foreach (string id in r.DeniedControls)
            {
                bool dataControl = false;
                foreach (Control c in FindAllDeep(page, id))
                {
                    if (c is GridView || c is Repeater || c is DataList)
                    {
                        c.Visible = false;
                        dataControl = true;
                    }
                }
                if (!dataControl) cssIds.Add(id);
            }

            if (cssIds.Count == 0 && r.DeniedTabs.Count == 0) return;

            StringBuilder css = new StringBuilder();
            foreach (string id in cssIds)
            {
                // top-level control: MainContent_btnSave ; inside a grid / repeater: ..._btnEdit_0
                css.Append("[id$=\"_").Append(id).Append("\"],[id*=\"_").Append(id).Append("_\"],");
            }
            foreach (string t in r.DeniedTabs)
            {
                css.Append("[data-tab=\"").Append(t).Append("\"],[data-bs-target=\"#").Append(t).Append("\"],#").Append(t).Append(",");
            }
            string selector = css.ToString().TrimEnd(',');

            StringBuilder js = new StringBuilder();
            js.Append("(function(){");
            js.Append("var st=document.createElement('style');");
            js.Append("st.appendChild(document.createTextNode('").Append(selector.Replace("\\", "\\\\").Replace("'", "\\'"))
              .Append("{display:none !important}'));");
            js.Append("document.head.appendChild(st);");

            if (r.DeniedTabs.Count > 0)
            {
                js.Append("var denied=[").Append(JoinQuoted(r.DeniedTabs)).Append("];");
                js.Append("var allowed=[").Append(JoinQuoted(r.AllowedTabs)).Append("];");
                js.Append("function fix(){");
                js.Append("if(!allowed.length)return;");
                js.Append("var act=document.querySelector('.tab-pane-custom.active,.tab-pane.active,.lookup-section.active');");
                js.Append("if(act&&denied.indexOf(act.id)<0)return;");
                js.Append("var first=allowed[0];");
                js.Append("var b=document.querySelector('[data-tab=\"'+first+'\"],[data-bs-target=\"#'+first+'\"]');");
                js.Append("if(b)b.click();}");
                js.Append("if(document.readyState==='complete'){setTimeout(fix,0);}");
                js.Append("else{window.addEventListener('load',function(){setTimeout(fix,0);});}");
            }
            js.Append("})();");

            page.ClientScript.RegisterStartupScript(page.GetType(), "rp_section_guard", js.ToString(), true);
        }

        private static string JoinQuoted(IEnumerable<string> items)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string i in items)
            {
                if (sb.Length > 0) sb.Append(",");
                sb.Append("'").Append(i.Replace("'", "")).Append("'");
            }
            return sb.ToString();
        }

        private static Control FindControlDeep(Control root, string id)
        {
            foreach (Control c in root.Controls)
            {
                if (c.ID == id) return c;
                Control inner = FindControlDeep(c, id);
                if (inner != null) return inner;
            }
            return null;
        }

        private static List<Control> FindAllDeep(Control root, string id)
        {
            List<Control> found = new List<Control>();
            CollectDeep(root, id, found);
            return found;
        }

        private static void CollectDeep(Control root, string id, List<Control> found)
        {
            foreach (Control c in root.Controls)
            {
                if (c.ID == id) found.Add(c);
                CollectDeep(c, id, found);
            }
        }
    }
}