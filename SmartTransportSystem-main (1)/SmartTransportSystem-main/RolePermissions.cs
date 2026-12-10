using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using System.Web.Caching;

namespace car_WebApplication1
{
    public class PageInfo
    {
        public string Path;        // "~/fuel_entry.aspx"
        public string Title;       // Arabic title shown in the menu / admin page
        public string Icon;        // Font Awesome class, e.g. "fa-gas-pump"
        public bool ShowInMenu;    // false = not a menu link (profile / settings live in the user dropdown)

        public PageInfo(string path, string title, string icon, bool showInMenu)
        {
            Path = path; Title = title; Icon = icon; ShowInMenu = showInMenu;
        }
    }

    public class RoleInfo
    {
        public string Key;
        public string Title;
        public bool BuiltIn;
    }

    /// <summary>
    /// Role -> allowed pages. The data lives in dbo.role_pages and is edited by the admin
    /// from role_permissions.aspx. Admin is never restricted and is not stored here.
    /// </summary>
    public static class RolePermissions
    {
        public const string RoleAdmin = "admin";
        public const string RoleDriver = "driver";
        public const string RoleGarageWriter = "garagewriter";
        public const string RoleVehicleObserver = "vehicleobserver";
        public const string RoleOperationManager = "operationmanager";

        private const string CachePrefix = "role_pages_";

        // ------------------------------------------------------------------
        // Every page the admin can give to a role.
        // To make a NEW page assignable, add one line here.
        // Admin-only pages (driver_register, lookup_management, role_permissions)
        // are intentionally NOT in this list, so no role can ever open them.
        // ------------------------------------------------------------------
        public static readonly List<PageInfo> Catalog = new List<PageInfo>
        {
            new PageInfo("~/DriverTripEntry.aspx",           "ادخال بيان للسائق",          "fa-user-friends",   true),
            new PageInfo("~/fuel_entry.aspx",                "إدارة الوقود والكروت",       "fa-gas-pump",       true),
            new PageInfo("~/GarageWriterApproval.aspx",      "موافقة كاتب الجراج",         "fa-pen-fancy",      true),
            new PageInfo("~/VehicleObserverApproval.aspx",   "موافقة ملاحظ المركبات",      "fa-binoculars",     true),
            new PageInfo("~/OperationManagerApproval.aspx",  "موافقة مدير التشغيل",        "fa-user-tie",       true),
            new PageInfo("~/dashboard.aspx",                 "لوحة التحكم",                "fa-home",           true),
            new PageInfo("~/vehicle_management.aspx",        "إدارة المركبات",             "fa-car",            true),
            new PageInfo("~/vehicle_full_management.aspx",   "إدارة السيارات بالكامل",     "fa-cogs",           true),
            new PageInfo("~/DriverInquiry.aspx",             "إدارة السائقين",             "fa-id-badge",       true),
            new PageInfo("~/routes_management.aspx",         "تسكين السيارة/الخط",         "fa-th-large",       true),
            new PageInfo("~/employee_subscriber_management.aspx", "تسكين المشتركين - الخط", "fa-id-card",       true),
            new PageInfo("~/car_maintenance.aspx",           "إدارة بيانات الصيانة",       "fa-wrench",         true),
            new PageInfo("~/vehicle_maintenance_history.aspx","سجل صيانة السيارة",         "fa-history",        true),
            new PageInfo("~/fuel_report.aspx",               "تقرير استهلاك الوقود",       "fa-chart-line",     true),
            new PageInfo("~/toll_management.aspx",           "إدارة تحصيل الرسوم",         "fa-hand-holding-usd", true),
            new PageInfo("~/traffic_violations.aspx",        "إدارة المخالفات المرورية",   "fa-gavel",          true),
            new PageInfo("~/work_order.aspx",                "بيان أمر شغل",               "fa-clipboard-list", true),
            new PageInfo("~/profile.aspx",                   "الملف الشخصي",               "fa-user",           false),
            new PageInfo("~/settings.aspx",                  "الإعدادات",                  "fa-cog",            false)
        };

        // Built-in roles: title + the page that is ALWAYS allowed (the role's home page).
        // The home page can't be unchecked, so a role can never end up in a redirect loop.
        private static readonly string[][] BuiltInRoles = new string[][]
        {
            new string[] { RoleDriver,           "سائق",           "~/DriverTripEntry.aspx" },
            new string[] { RoleGarageWriter,     "كاتب جراج",      "~/GarageWriterApproval.aspx" },
            new string[] { RoleVehicleObserver,  "ملاحظ المركبات", "~/VehicleObserverApproval.aspx" },
            new string[] { RoleOperationManager, "مدير تشغيل",     "~/OperationManagerApproval.aspx" }
        };

        // Used only if dbo.role_pages can't be read (e.g. the SQL script was not run yet).
        private static readonly Dictionary<string, string[]> DefaultPages = new Dictionary<string, string[]>
        {
            { RoleDriver,           new string[] { "~/DriverTripEntry.aspx", "~/fuel_entry.aspx" } },
            { RoleGarageWriter,     new string[] { "~/GarageWriterApproval.aspx" } },
            { RoleVehicleObserver,  new string[] { "~/VehicleObserverApproval.aspx" } },
            { RoleOperationManager, new string[] { "~/OperationManagerApproval.aspx" } }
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

        /// <summary>The page the role is always allowed to open (null for custom roles).</summary>
        public static string GetForcedHome(string roleKey)
        {
            foreach (string[] r in BuiltInRoles)
                if (r[0] == roleKey) return r[2];
            return null;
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
        // Pages
        // ------------------------------------------------------------------

        public static PageInfo FindPage(string path)
        {
            foreach (PageInfo p in Catalog)
                if (string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        /// <summary>Allowed pages ("~/x.aspx") of a role. Cached for 10 minutes, cleared on every save.</summary>
        public static HashSet<string> GetAllowedPages(string roleKey)
        {
            HashSet<string> cached = HttpRuntime.Cache[CachePrefix + roleKey] as HashSet<string>;
            if (cached != null) return cached;

            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool loaded = false;
            int rowCount = 0;

            try
            {
                using (SqlConnection con = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT page_path FROM dbo.role_pages WHERE role_key = @r", con))
                {
                    cmd.Parameters.AddWithValue("@r", roleKey);
                    con.Open();
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            rowCount++;
                            PageInfo info = FindPage(rd["page_path"].ToString());
                            if (info != null) set.Add(info.Path);
                        }
                    }
                }
                loaded = true;
            }
            catch
            {
                // table missing / DB problem -> built-in defaults (not cached, so it recovers by itself)
            }

            if (!loaded)
            {
                string[] defaults;
                if (DefaultPages.TryGetValue(roleKey, out defaults))
                    foreach (string p in defaults) set.Add(p);
                return set;
            }

            string forced = GetForcedHome(roleKey);
            if (forced != null) set.Add(forced);

            // A custom role (any login.role text that is not one of the 4 built-in roles) that the
            // admin never configured behaves like a driver, as before. Once the admin saves it,
            // its own list is used (saving "no pages" is stored as a marker row, see SaveRolePages).
            if (forced == null && rowCount == 0)
            {
                foreach (string p in DefaultPages[RoleDriver]) set.Add(p);
            }

            HttpRuntime.Cache.Insert(CachePrefix + roleKey, set, null,
                DateTime.UtcNow.AddMinutes(10), Cache.NoSlidingExpiration);
            return set;
        }

        /// <summary>First page to open for a role (null = the role has no page at all).</summary>
        public static string GetHomePage(string roleKey)
        {
            string forced = GetForcedHome(roleKey);
            if (forced != null) return forced;

            HashSet<string> allowed = GetAllowedPages(roleKey);
            foreach (PageInfo p in Catalog)
                if (allowed.Contains(p.Path)) return p.Path;
            return null;
        }

        /// <summary>Replaces the page list of one role.</summary>
        public static void SaveRolePages(string roleKey, IEnumerable<string> pages)
        {
            if (string.IsNullOrEmpty(roleKey) || roleKey == RoleAdmin)
                throw new ArgumentException("Invalid role");

            HashSet<string> valid = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string p in pages)
            {
                PageInfo info = FindPage(p);
                if (info != null) valid.Add(info.Path);
            }

            string forced = GetForcedHome(roleKey);
            if (forced != null) valid.Add(forced);

            // Marker row: "this role was configured and has no pages" (otherwise it would look unconfigured).
            if (valid.Count == 0) valid.Add("-");

            using (SqlConnection con = new SqlConnection(ConnString))
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction())
                {
                    using (SqlCommand del = new SqlCommand(
                        "DELETE FROM dbo.role_pages WHERE role_key = @r", con, tx))
                    {
                        del.Parameters.AddWithValue("@r", roleKey);
                        del.ExecuteNonQuery();
                    }

                    foreach (string path in valid)
                    {
                        using (SqlCommand ins = new SqlCommand(
                            "INSERT INTO dbo.role_pages (role_key, page_path) VALUES (@r, @p)", con, tx))
                        {
                            ins.Parameters.AddWithValue("@r", roleKey);
                            ins.Parameters.AddWithValue("@p", path);
                            ins.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                }
            }

            HttpRuntime.Cache.Remove(CachePrefix + roleKey);
        }
    }
}
