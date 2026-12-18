using System;
using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class Site : System.Web.UI.MasterPage
    {
        // Above this number of pages, a role's desktop menu is folded into one dropdown
        // so the top bar does not overflow.
        private const int MaxInlineDesktopLinks = 4;

        /// <summary>
        /// Runs before the content page loads: a role that opens a page the admin did not
        /// give to it is redirected before any code of that page can run.
        /// Admin is never restricted.
        /// </summary>
        protected override void OnInit(EventArgs e)
        {
            AuthHelper.EnsureLoggedIn(this.Page);

            if (!AuthHelper.IsAdmin)
            {
                string role = AuthHelper.CurrentRoleKey;
                HashSet<string> allowed = RolePermissions.GetAllowedPages(role);

                // The page that is really executing, e.g. "~/DriverTripEntry.aspx"
                string currentPage = Request.AppRelativeCurrentExecutionFilePath;

                // Loop detector: many master-page requests in a few seconds = pages bouncing the user.
                string trailText;
                if (LoopDetected(currentPage, out trailText))
                {
                    ShowStopPage("تم إيقاف تكرار التحويل بين الصفحات", "role = " + role + "\n" + trailText);
                    return;
                }

                if (!IsAllowed(allowed, currentPage))
                {
                    string home = RolePermissions.GetHomePage(role);

                    if (home == null)
                    {
                        ShowStopPage("لا توجد صفحات متاحة لهذا الحساب", "role = " + role + " | page = " + currentPage);
                        return;
                    }

                    // A page the role does have, so this can't loop.
                    Response.Redirect(home, true);
                    return;
                }

                // The page is open, but a request coming from a section the role does not have is refused.
                RolePermissions.GuardPostback(this.Page, role, currentPage);
            }

            base.OnInit(e);
        }

        /// <summary>Same page, ignoring case and a missing ".aspx".</summary>
        private static bool IsAllowed(HashSet<string> allowed, string page)
        {
            if (allowed.Contains(page)) return true;
            foreach (string a in allowed)
                if (AuthHelper.IsSamePage(a, page)) return true;
            return false;
        }

        /// <summary>True when 10 master-page requests happened within 8 seconds (a redirect loop).</summary>
        private bool LoopDetected(string currentPage, out string trailText)
        {
            List<string> trail = Session["rp_trail"] as List<string>;
            if (trail == null) trail = new List<string>();

            trail.Add(DateTime.UtcNow.Ticks + "|" + currentPage);
            if (trail.Count > 12) trail.RemoveAt(0);
            Session["rp_trail"] = trail;

            trailText = "";
            if (trail.Count < 10) return false;

            long first = long.Parse(trail[trail.Count - 10].Split('|')[0]);
            if (DateTime.UtcNow.Ticks - first > TimeSpan.TicksPerSecond * 8) return false;

            StringBuilder sb = new StringBuilder();
            foreach (string t in trail) sb.Append(t.Substring(t.IndexOf('|') + 1)).Append("  ->  ");
            trailText = sb.ToString();
            Session.Remove("rp_trail");
            return true;
        }

        private void ShowStopPage(string title, string detail)
        {
            Response.Clear();
            Response.ContentType = "text/html";
            Response.Write("<html><head><meta charset=\"utf-8\" /></head><body dir=\"rtl\" style=\"font-family:Tahoma;padding:40px\">"
                + "<h3>" + HttpUtility.HtmlEncode(title) + "</h3>"
                + "<pre style=\"color:#444;direction:ltr;text-align:left;white-space:pre-wrap\">" + HttpUtility.HtmlEncode(detail) + "</pre>"
                + "<p><a href=\"" + ResolveUrl("~/Login.aspx") + "\">تسجيل الدخول</a></p>"
                + "</body></html>");
            Response.End();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            bool isAdmin = AuthHelper.IsAdmin;
            string role = AuthHelper.CurrentRoleKey;

            if (!IsPostBack)
            {
                lblUserName.Text = AuthHelper.CurrentUserName;
                lblDropdownUserName.Text = AuthHelper.CurrentUserName;

                Label lblRole = FindControl("lblUserRole") as Label;
                if (lblRole != null && !isAdmin && role.Length > 0)
                {
                    lblRole.Text = RolePermissions.GetRoleTitle(role);
                }
            }

            // Admin sees the full menu (Site.master). The role-only pages (trip entry and the
            // three approval pages) are not part of the admin menu.
            if (isAdmin) return;

            ApplyRoleMenu(RolePermissions.GetAllowedPages(role));

            // First request: if the page opens on a tab the role does not have, open the first tab it has.
            if (!IsPostBack)
            {
                RolePermissions.ApplyDefaultTab(this.Page, role, Request.AppRelativeCurrentExecutionFilePath);
            }
        }

        /// <summary>Hides the sections (tabs, forms, grids, buttons) the admin did not give to the role.</summary>
        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);

            if (!AuthHelper.IsAdmin)
            {
                RolePermissions.ApplyHiding(this.Page, AuthHelper.CurrentRoleKey, Request.AppRelativeCurrentExecutionFilePath);
            }
        }

        // ---------------------------------------------------------------
        // Menu of a non-admin role: only the pages the admin gave to it
        // ---------------------------------------------------------------

        private void SetVisible(string controlId, bool visible)
        {
            Control c = FindControl(controlId);
            if (c != null) c.Visible = visible;
        }

        private void SetLiteral(string controlId, string html)
        {
            Literal lit = FindControl(controlId) as Literal;
            if (lit != null) lit.Text = html;
        }

        private static string Esc(string s)
        {
            return HttpUtility.HtmlEncode(s);
        }

        /// <summary>"~/fuel_entry.aspx" -> "fuel_entry.aspx" (same relative form the admin menu uses).</summary>
        private static string Rel(string appPath)
        {
            return appPath.StartsWith("~/") ? appPath.Substring(2) : appPath;
        }

        private void ApplyRoleMenu(HashSet<string> allowed)
        {
            // Hide the full (admin) menus, show the role menus.
            SetVisible("pnlAdminDesktopMenu", false);
            SetVisible("pnlAdminMobileMenu", false);
            SetVisible("pnlRoleDesktopMenu", true);
            SetVisible("pnlRoleMobileMenu", true);

            List<PageInfo> pages = new List<PageInfo>();
            foreach (PageInfo p in RolePermissions.Catalog)
            {
                if (p.ShowInMenu && allowed.Contains(p.Path)) pages.Add(p);
            }

            // ---- Desktop ----
            StringBuilder desktop = new StringBuilder();
            if (pages.Count <= MaxInlineDesktopLinks)
            {
                foreach (PageInfo p in pages)
                {
                    desktop.Append("<div class=\"nav-dropdown\">")
                           .Append("<a href=\"").Append(Esc(Rel(p.Path))).Append("\" class=\"nav-dropdown-btn\" style=\"text-decoration: none;\">")
                           .Append("<i class=\"fas ").Append(p.Icon).Append("\"></i> ").Append(Esc(p.Title))
                           .Append("</a></div>");
                }
            }
            else
            {
                desktop.Append("<div class=\"nav-dropdown\">")
                       .Append("<button class=\"nav-dropdown-btn\" type=\"button\" aria-haspopup=\"true\" aria-expanded=\"false\">")
                       .Append("<i class=\"fas fa-bars\"></i> القائمة <i class=\"fas fa-chevron-down dropdown-arrow\"></i></button>")
                       .Append("<div class=\"nav-dropdown-content\">");
                foreach (PageInfo p in pages)
                {
                    desktop.Append("<a href=\"").Append(Esc(Rel(p.Path))).Append("\">")
                           .Append("<i class=\"fas ").Append(p.Icon).Append("\"></i> ").Append(Esc(p.Title))
                           .Append("</a>");
                }
                desktop.Append("</div></div>");
            }
            SetLiteral("litRoleDesktopMenu", desktop.ToString());

            // ---- Mobile ----
            StringBuilder mobile = new StringBuilder();
            foreach (PageInfo p in pages)
            {
                mobile.Append("<a href=\"").Append(Esc(Rel(p.Path))).Append("\">")
                      .Append("<i class=\"fas ").Append(p.Icon).Append("\"></i> ").Append(Esc(p.Title))
                      .Append("</a>");
            }
            SetLiteral("litRoleMobileMenu", mobile.ToString());

            // ---- User dropdown links ----
            SetVisible("lnkProfile", allowed.Contains("~/profile.aspx"));
            SetVisible("lnkSettings", allowed.Contains("~/settings.aspx"));

            // ---- Footer quick links ----
            SetVisible("liFooterDashboard", allowed.Contains("~/dashboard.aspx"));
            SetVisible("liFooterVehicles", allowed.Contains("~/vehicle_management.aspx"));
            SetVisible("liFooterWorkOrder", allowed.Contains("~/work_order.aspx"));
        }
    }
}
