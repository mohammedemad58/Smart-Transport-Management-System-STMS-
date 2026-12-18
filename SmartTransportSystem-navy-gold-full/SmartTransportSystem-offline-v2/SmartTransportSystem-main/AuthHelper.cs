using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace car_WebApplication1
{
    public static class AuthHelper
    {
        public const string RoleAdmin = "admin";
        public const string RoleDriver = "driver";

        /// <summary>
        /// OBSOLETE: kept only so old code that references it still compiles.
        /// The real page permissions now come from dbo.role_pages (RolePermissions class).
        /// </summary>
        public static readonly string[] DriverAllowedPages = new string[]
        {
            "fuel_entry.aspx",
            "vehicle_management.aspx",
            "DriverTripEntry.aspx"
        };

        public const int DriverCarHistoryDays = 2;

        /// <summary>
        /// SQL returning the car_numbers.car_number_id values the current driver may use. Needs @EmpId.
        /// </summary>
        public static string DriverCarNumberIdsSql
        {
            get
            {
                return @"SELECT DISTINCT oc.v_number
                         FROM operation_command oc
                         WHERE oc.driver_name = @EmpId
                           AND oc.deleted = 0
                           AND ISNULL(oc.hide, 0) = 0
                           AND (ISNULL(oc.trip_status, 0) <> 2
                                OR oc.date >= DATEADD(DAY, -" + DriverCarHistoryDays + @", CAST(GETDATE() AS DATE)))";
            }
        }

        public static bool IsLoggedIn
        {
            get { return System.Web.HttpContext.Current.Session["UserName"] != null; }
        }

        public static string CurrentUserName
        {
            get
            {
                object v = System.Web.HttpContext.Current.Session["UserName"];
                return v == null ? null : v.ToString();
            }
        }

        public static string CurrentRole
        {
            get
            {
                object v = System.Web.HttpContext.Current.Session["role"];
                return v == null ? null : v.ToString();
            }
        }

        /// <summary>
        /// Normalized role key of the logged-in user: "admin", "driver", "garagewriter",
        /// "vehicleobserver", "operationmanager" or a custom role. "" when nobody is logged in.
        /// </summary>
        public static string CurrentRoleKey
        {
            get
            {
                if (!IsLoggedIn) return "";
                if (IsAdmin) return RolePermissions.RoleAdmin;

                // If your login page stores the role under another session key, add it here.
                string[] sessionKeys = new string[] { "role", "Role", "UserRole", "user_role", "RoleName" };
                foreach (string key in sessionKeys)
                {
                    object v = System.Web.HttpContext.Current.Session[key];
                    if (v != null)
                    {
                        string role = RolePermissions.NormalizeRole(v.ToString());
                        if (role.Length > 0) return role;
                    }
                }

                // Logged in but no readable role: no role = no pages (nothing is given by default).
                return "";
            }
        }

        public static int? CurrentEmployeeId
        {
            get
            {
                object v = System.Web.HttpContext.Current.Session["employee_id"];
                if (v == null || v == DBNull.Value) return null;
                int result;
                return int.TryParse(v.ToString(), out result) ? (int?)result : null;
            }
        }

        public static bool IsAdmin
        {
            get { return string.Equals(CurrentRole, RoleAdmin, StringComparison.OrdinalIgnoreCase); }
        }

        public static bool IsDriver
        {
            get { return string.Equals(CurrentRoleKey, RoleDriver, StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>True for every logged-in account that is NOT an admin.</summary>
        public static bool IsRestrictedUser
        {
            get { return IsLoggedIn && !IsAdmin; }
        }

        public static void EnsureLoggedIn(Page page)
        {
            if (!IsLoggedIn)
            {
                page.Response.Redirect("~/Login.aspx", true);
            }
        }

        /// <summary>Admin: any car. Driver: only the cars of his own work orders.</summary>
        public static bool IsCarAllowedForCurrentDriver(int carNumberId)
        {
            if (IsAdmin) return true;

            int? empId = CurrentEmployeeId;
            if (!empId.HasValue) return false;

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string sql = "SELECT COUNT(*) FROM (" + DriverCarNumberIdsSql + ") d WHERE d.v_number = @CarNumberId";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.Add("@EmpId", SqlDbType.Int).Value = empId.Value;
                        cmd.Parameters.Add("@CarNumberId", SqlDbType.Int).Value = carNumberId;
                        conn.Open();
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Page to open right after login (works with the raw text stored in login.role).
        /// Admin keeps the dashboard. A role with no page at all goes back to the login page.
        /// </summary>
        public static string GetHomePageForRole(string role)
        {
            string key = RolePermissions.NormalizeRole(role);

            if (key == RolePermissions.RoleAdmin)
                return "~/dashboard.aspx";

            // No default page: only a page the admin gave to this role can be its home page.
            string home = key.Length == 0 ? null : RolePermissions.GetHomePage(key);
            if (home != null) return home;

            // The role has no page at all: sign out first, otherwise the login page would
            // see a logged-in user and send him back here (redirect loop).
            System.Web.HttpContext.Current.Session.Clear();
            return "~/Login.aspx";
        }

        /// <summary>"~/DriverTripEntry.aspx", "/DriverTripEntry" and "DriverTripEntry.aspx" all become "drivertripentry".</summary>
        private static string NormalizePage(string path)
        {
            string file = System.IO.Path.GetFileName((path ?? "").TrimEnd('/'));
            if (file.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase))
                file = file.Substring(0, file.Length - 5);
            return file.ToLowerInvariant();
        }

        /// <summary>True when both paths point to the same page.</summary>
        public static bool IsSamePage(string currentPath, string targetPath)
        {
            return NormalizePage(currentPath) == NormalizePage(targetPath);
        }

        /// <summary>Admin-only pages. A non-admin is sent to his own home page (never to the page he is already on).</summary>
        public static void RequireAdmin(Page page)
        {
            EnsureLoggedIn(page);
            if (!IsAdmin)
            {
                string current = page.Request.AppRelativeCurrentExecutionFilePath;
                string home = GetHomePageForRole(CurrentRole);
                if (!IsSamePage(current, home))
                    page.Response.Redirect(home, true);
            }
        }

        /// <summary>
        /// Admin: always true. Other roles: true only when the admin ticked this section of this page
        /// for their role (e.g. HasSection("~/vehicle_management.aspx", "edit")).
        /// </summary>
        public static bool HasSection(string pagePath, string sectionKey)
        {
            if (IsAdmin) return true;
            return RolePermissions.IsSectionAllowed(CurrentRoleKey, pagePath, sectionKey);
        }

        /// <summary>Admin: every page. Other roles: only the pages the admin gave to their role.</summary>
        public static bool IsPageAllowedForCurrentUser(string requestPath)
        {
            if (IsAdmin) return true;

            string current = NormalizePage(requestPath);
            foreach (string allowed in RolePermissions.GetAllowedPages(CurrentRoleKey))
            {
                if (current == NormalizePage(allowed))
                    return true;
            }
            return false;
        }
    }
}
