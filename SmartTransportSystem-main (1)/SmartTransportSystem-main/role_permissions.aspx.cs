using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class role_permissions : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Admin-only page (a role can never open it: it is not in RolePermissions.Catalog).
            AuthHelper.RequireAdmin(this.Page);

            if (!IsPostBack)
            {
                LoadRoles();
                LoadPages();
                LoadSummary();
            }
        }

        private void LoadRoles()
        {
            ddlRole.Items.Clear();
            foreach (RoleInfo r in RolePermissions.GetRoles())
            {
                ddlRole.Items.Add(new ListItem(r.Title, r.Key));
            }
        }

        /// <summary>Fills the check-box list with every assignable page, ticked for the selected role.</summary>
        private void LoadPages()
        {
            cblPages.Items.Clear();
            if (ddlRole.SelectedItem == null) return;

            string role = ddlRole.SelectedValue;
            HashSet<string> allowed = RolePermissions.GetAllowedPages(role);
            string forced = RolePermissions.GetForcedHome(role);

            foreach (PageInfo p in RolePermissions.Catalog)
            {
                string file = p.Path.Substring(2);
                ListItem item = new ListItem(p.Title + "  (" + file + ")", p.Path);
                item.Selected = allowed.Contains(p.Path);

                if (forced != null && string.Equals(forced, p.Path, StringComparison.OrdinalIgnoreCase))
                {
                    item.Selected = true;
                    item.Enabled = false;   // home page of the role: always on
                }

                cblPages.Items.Add(item);
            }
        }

        private void LoadSummary()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("role_title", typeof(string));
            dt.Columns.Add("pages_count", typeof(int));
            dt.Columns.Add("pages_text", typeof(string));

            foreach (RoleInfo r in RolePermissions.GetRoles())
            {
                HashSet<string> allowed = RolePermissions.GetAllowedPages(r.Key);
                List<string> titles = new List<string>();
                foreach (PageInfo p in RolePermissions.Catalog)
                {
                    if (allowed.Contains(p.Path)) titles.Add(p.Title);
                }

                dt.Rows.Add(r.Title, titles.Count,
                    titles.Count == 0 ? "— لا توجد صفحات —" : string.Join(" ، ", titles.ToArray()));
            }

            gvSummary.DataSource = dt;
            gvSummary.DataBind();
        }

        protected void ddlRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlMessage.Visible = false;
            LoadPages();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (ddlRole.SelectedItem == null)
            {
                ShowMessage("الرجاء اختيار الصلاحية", false);
                return;
            }

            string role = ddlRole.SelectedValue;
            List<string> selected = new List<string>();
            foreach (ListItem item in cblPages.Items)
            {
                if (item.Selected) selected.Add(item.Value);
            }

            try
            {
                // The role's home page is added again inside SaveRolePages (disabled boxes are not posted).
                RolePermissions.SaveRolePages(role, selected);
            }
            catch (Exception ex)
            {
                ShowMessage("تعذر الحفظ: " + ex.Message + " — تأكد من تنفيذ سكريبت role_permissions.sql", false);
                return;
            }

            LoadPages();
            LoadSummary();
            ShowMessage("تم حفظ صلاحيات: " + ddlRole.SelectedItem.Text, true);
        }

        protected void btnSelectAll_Click(object sender, EventArgs e)
        {
            foreach (ListItem item in cblPages.Items) item.Selected = true;
        }

        protected void btnClearAll_Click(object sender, EventArgs e)
        {
            // The disabled home page stays ticked.
            foreach (ListItem item in cblPages.Items) item.Selected = !item.Enabled;
        }

        private void ShowMessage(string message, bool success)
        {
            pnlMessage.Visible = true;
            pnlMessage.CssClass = "alert " + (success ? "alert-success" : "alert-danger");
            litMessage.Text = System.Web.HttpUtility.HtmlEncode(message);
        }
    }
}
