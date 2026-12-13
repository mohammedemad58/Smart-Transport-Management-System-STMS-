using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class role_permissions : System.Web.UI.Page
    {
        // What the selected role has now (filled once per LoadPages, used while the repeater binds).
        private HashSet<string> _roleSections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        protected void Page_Load(object sender, EventArgs e)
        {
            // Who may open this page (and which parts of it) is decided in role_permissions.aspx; Site.master enforces it.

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

        /// <summary>Shows EVERY page of the catalog with ALL its sections, ticked only for what the selected role has.</summary>
        private void LoadPages()
        {
            rptPages.DataSource = null;
            rptPages.DataBind();
            if (ddlRole.SelectedItem == null) return;

            _roleSections = RolePermissions.GetAllowedSections(ddlRole.SelectedValue);

            DataTable dt = new DataTable();
            dt.Columns.Add("Path", typeof(string));
            dt.Columns.Add("Title", typeof(string));
            dt.Columns.Add("Icon", typeof(string));
            dt.Columns.Add("FileName", typeof(string));

            foreach (PageInfo p in RolePermissions.Catalog)
            {
                dt.Rows.Add(p.Path, p.Title, p.Icon, p.Path.Substring(2));
            }

            rptPages.DataSource = dt;
            rptPages.DataBind();
        }

        protected void rptPages_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;

            HiddenField hf = (HiddenField)e.Item.FindControl("hfPath");
            CheckBoxList cbl = (CheckBoxList)e.Item.FindControl("cblSections");

            PageInfo page = RolePermissions.FindPage(hf.Value);
            if (page == null) return;

            foreach (SectionInfo s in page.Sections)
            {
                ListItem item = new ListItem(s.Title, s.Key);
                item.Selected = _roleSections.Contains(RolePermissions.SectionKey(page.Path, s.Key));
                cbl.Items.Add(item);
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
                HashSet<string> allowed = RolePermissions.GetAllowedSections(r.Key);
                List<string> parts = new List<string>();

                foreach (PageInfo p in RolePermissions.Catalog)
                {
                    List<string> secs = new List<string>();
                    foreach (SectionInfo s in p.Sections)
                    {
                        if (allowed.Contains(RolePermissions.SectionKey(p.Path, s.Key))) secs.Add(s.Title);
                    }
                    if (secs.Count == 0) continue;

                    // a page with a single "open the page" section needs no details
                    bool simple = p.Sections.Count == 1;
                    parts.Add(simple ? p.Title : p.Title + " (" + string.Join("، ", secs.ToArray()) + ")");
                }

                dt.Rows.Add(r.Title, parts.Count,
                    parts.Count == 0 ? "— لا توجد صفحات —" : string.Join(" ، ", parts.ToArray()));
            }

            gvSummary.DataSource = dt;
            gvSummary.DataBind();
        }

        protected void ddlRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            hdnActiveTab.Value = "tabEntry";
            pnlMessage.Visible = false;
            LoadPages();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            hdnActiveTab.Value = "tabEntry";
            if (ddlRole.SelectedItem == null)
            {
                ShowMessage("الرجاء اختيار الصلاحية", false);
                return;
            }

            string role = ddlRole.SelectedValue;
            List<string> selected = new List<string>();

            foreach (RepeaterItem row in rptPages.Items)
            {
                HiddenField hf = row.FindControl("hfPath") as HiddenField;
                CheckBoxList cbl = row.FindControl("cblSections") as CheckBoxList;
                if (hf == null || cbl == null) continue;

                foreach (ListItem item in cbl.Items)
                {
                    if (item.Selected) selected.Add(RolePermissions.SectionKey(hf.Value, item.Value));
                }
            }

            try
            {
                RolePermissions.SaveRoleSections(role, selected);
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
            hdnActiveTab.Value = "tabEntry";
            SetAll(true);
        }

        protected void btnClearAll_Click(object sender, EventArgs e)
        {
            hdnActiveTab.Value = "tabEntry";
            SetAll(false);
        }

        private void SetAll(bool value)
        {
            foreach (RepeaterItem row in rptPages.Items)
            {
                CheckBoxList cbl = row.FindControl("cblSections") as CheckBoxList;
                if (cbl == null) continue;
                foreach (ListItem item in cbl.Items) item.Selected = value;
            }
        }

        private void ShowMessage(string message, bool success)
        {
            pnlMessage.Visible = true;
            pnlMessage.CssClass = "alert " + (success ? "alert-success" : "alert-danger");
            litMessage.Text = System.Web.HttpUtility.HtmlEncode(message);
        }
    }
}
