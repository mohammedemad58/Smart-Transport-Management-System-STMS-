using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class employee_subscriber_management : System.Web.UI.Page
    {
        // ===== Capacity thresholds for subscriber-count alerts =====
        private static readonly int[] CapacityThresholds = new int[] { 4, 8, 14, 26 };
        private const int MaxCapacity = 26;
        private const string NullLevel = "__NULL__";   // dropdown value that means job_level IS NULL
        private const string SelSubKey = "selSub";     // ViewState key: subscribers ticked in tab 4

        private string ConnString
        {
            get { return ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString; }
        }

        #region Page life cycle / tabs

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadJobLevels();
                FillRoutes(ddlAsRoute, "-- اختر خط السير --");
                FillRoutes(ddlEaRoute, "الكل");
                FillRoutes(ddlEaNewRoute, "-- بدون خط (إلغاء التسكين) --");
                FillRoutes(ddlSaRoute, "الكل");
                SwitchTab(0);
            }
            else
            {
                // keep the ticked items even when they are hidden by the current filter
                SyncSelection(cblSubscribers, SelSubKey);
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ApplySelection(cblSubscribers, SelSubKey, lblAsSelectedCount);
        }

        protected void Tab_Command(object sender, CommandEventArgs e)
        {
            SwitchTab(int.Parse((string)e.CommandArgument));
        }

        private void SwitchTab(int index)
        {
            mvTabs.ActiveViewIndex = index;

            Button[] tabs = { btnTab0, btnTab1, btnTab2 };
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].CssClass = "btn-tab" + (i == index ? " active" : "");

            lblMessage.Visible = false;
            lblSuccess.Visible = false;

            switch (index)
            {
                case 0: LoadSubscribersForAssign(); break;
                case 1: BindEditAsg(false); break;
                case 2: BindSearchAsg(false); break;
            }
        }

        #endregion

        #region Helpers (messages, status class, selection)

        protected string GetSubStatusClass(object status)
        {
            switch (Convert.ToString(status))
            {
                case "نشط": return "badge-subscribed";
                case "منتهي": return "badge-expired";
                default: return "badge-secondary";
            }
        }

        private void ShowError(string msg)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(msg).Replace("\n", "<br/>");
            lblMessage.Visible = true;
            lblSuccess.Visible = false;
        }

        private void ShowSuccess(string msg)
        {
            lblSuccess.Text = HttpUtility.HtmlEncode(msg);
            lblSuccess.Visible = true;
            lblMessage.Visible = false;
        }

        private void NoResultsAlert()
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "noResults", "alert('لا توجد نتائج للبحث');", true);
        }

        private HashSet<string> GetSet(string key)
        {
            string s = ViewState[key] as string ?? "";
            return new HashSet<string>(s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private void SetSet(string key, HashSet<string> set)
        {
            ViewState[key] = string.Join(",", set);
        }

        // merge the visible check-boxes into the persistent set
        private void SyncSelection(CheckBoxList cbl, string key)
        {
            var set = GetSet(key);
            foreach (ListItem i in cbl.Items)
            {
                if (i.Selected) set.Add(i.Value); else set.Remove(i.Value);
            }
            SetSet(key, set);
        }

        // re-tick the visible check-boxes from the persistent set and refresh the counter
        private void ApplySelection(CheckBoxList cbl, string key, Label lbl)
        {
            var set = GetSet(key);
            int visibleSelected = 0;
            foreach (ListItem i in cbl.Items)
            {
                i.Selected = set.Contains(i.Value);
                if (i.Selected) visibleSelected++;
            }
            lbl.Text = "عدد المحددين: " + set.Count;
            lbl.Attributes["data-other"] = (set.Count - visibleSelected).ToString();
        }

        private static string Fmt(object d)
        {
            return d == null || d == DBNull.Value ? "" : Convert.ToDateTime(d).ToString("yyyy-MM-dd");
        }

        #endregion

        #region Dropdown loaders

        private void FillRoutes(DropDownList ddl, string firstText)
        {
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem(firstText, "0"));
            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(@"
                    SELECT route_id,
                           route_name + ' - ' + start_loc + ' - ' + end_loc AS route_name
                    FROM routes
                    WHERE is_active = 1
                    ORDER BY route_name", conn))
                {
                    conn.Open();
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                            ddl.Items.Add(new ListItem(rd["route_name"].ToString(), rd["route_id"].ToString()));
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading routes: " + ex.Message);
            }
        }

        // job_level values are read from the employees table itself (plus a NULL option)
        private void LoadJobLevels()
        {
            var levels = new List<string>();
            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(@"
                    SELECT DISTINCT job_level
                    FROM employees
                    WHERE job_level IS NOT NULL AND LTRIM(RTRIM(job_level)) <> ''
                    ORDER BY job_level", conn))
                {
                    conn.Open();
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read()) levels.Add(rd["job_level"].ToString());
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading job levels: " + ex.Message);
            }

            DropDownList[] all = { ddlAsJobLevel, ddlEaJobLevel, ddlSaJobLevel };
            foreach (var ddl in all)
            {
                ddl.Items.Clear();
                ddl.Items.Add(new ListItem("كل المستويات", ""));
                ddl.Items.Add(new ListItem("بدون مستوى (NULL)", NullLevel));
                foreach (var l in levels) ddl.Items.Add(new ListItem(l, l));
            }
        }

        #endregion

        // =====================================================================
        // Shared subscription query (used by tabs 2, 3, 5, 6)
        // =====================================================================
        #region Shared query

        private DataTable QuerySubscriptions(string name, string routeId, string status, string jobLevel,
            string position, string from, string to, string assign)
        {
            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand())
            {
                cmd.Connection = conn;
                var sql = new StringBuilder(@"
                    SELECT
                        ROW_NUMBER() OVER (ORDER BY sd.start_date DESC) AS RowNum,
                        sd.n_id AS subscriber_id,
                        sd.name,
                        ISNULL(sd.position, '') AS position,
                        ISNULL(e.job_level, N'') AS job_level,
                        ISNULL(sd.phone, '') AS phone,
                        ISNULL(r.route_name, N'غير مسكّن') AS route_name,
                        sd.route_id,
                        sd.start_date,
                        sd.end_date,
                        sd.cost,
                        CASE
                            WHEN ISNULL(sd.hide, 0) = 1                    THEN N'مخفي'
                            WHEN sd.end_date IS NULL                       THEN N'غير محدد'
                            WHEN sd.end_date >= CAST(GETDATE() AS date)    THEN N'نشط'
                            ELSE N'منتهي'
                        END AS sub_status
                    FROM subscription_details sd
                    LEFT JOIN routes r ON sd.route_id = r.route_id
                    LEFT JOIN employees e ON sd.employee_id = e.employee_id
                    WHERE 1=1");

                if (!string.IsNullOrEmpty(name))
                {
                    sql.Append(" AND sd.name LIKE @name");
                    cmd.Parameters.AddWithValue("@name", "%" + name + "%");
                }
                if (jobLevel == NullLevel)
                {
                    sql.Append(" AND e.job_level IS NULL");
                }
                else if (!string.IsNullOrEmpty(jobLevel))
                {
                    sql.Append(" AND e.job_level = @jobLevel");
                    cmd.Parameters.AddWithValue("@jobLevel", jobLevel);
                }
                if (!string.IsNullOrEmpty(position))
                {
                    sql.Append(" AND sd.position = @position");
                    cmd.Parameters.AddWithValue("@position", position);
                }
                if (!string.IsNullOrEmpty(from))
                {
                    sql.Append(" AND sd.start_date >= @fromDate");
                    cmd.Parameters.AddWithValue("@fromDate", DateTime.Parse(from, CultureInfo.InvariantCulture));
                }
                if (!string.IsNullOrEmpty(to))
                {
                    sql.Append(" AND sd.end_date <= @toDate");
                    cmd.Parameters.AddWithValue("@toDate", DateTime.Parse(to, CultureInfo.InvariantCulture));
                }
                if (!string.IsNullOrEmpty(routeId) && routeId != "0")
                {
                    sql.Append(" AND sd.route_id = @routeId");
                    cmd.Parameters.AddWithValue("@routeId", Convert.ToInt32(routeId));
                }

                if (status == "active")
                    sql.Append(" AND ISNULL(sd.hide, 0) = 0 AND sd.end_date >= CAST(GETDATE() AS date)");
                else if (status == "expired")
                    sql.Append(" AND ISNULL(sd.hide, 0) = 0 AND sd.end_date < CAST(GETDATE() AS date)");
                else if (status == "hidden")
                    sql.Append(" AND sd.hide = 1");

                if (assign == "assigned") sql.Append(" AND sd.route_id IS NOT NULL");
                else if (assign == "unassigned") sql.Append(" AND sd.route_id IS NULL");

                sql.Append(" ORDER BY sd.start_date DESC");
                cmd.CommandText = sql.ToString();

                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        #endregion

        // =====================================================================
        // TAB 4 : ASSIGN SUBSCRIBERS TO A ROUTE
        // =====================================================================
        #region Tab 4 - Assign to route

        private void LoadSubscribersForAssign()
        {
            try
            {
                string jobLevel = ddlAsJobLevel.SelectedValue;
                string search = (txtAsName.Text ?? "").Trim();

                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand())
                {
                    cmd.Connection = conn;
                    var sql = new StringBuilder(@"
                        SELECT sd.n_id, sd.name,
                               ISNULL(sd.position, '') AS position,
                               ISNULL(e.job_level, N'') AS job_level,
                               sd.start_date, sd.end_date, sd.cost
                        FROM subscription_details sd
                        LEFT JOIN employees e ON sd.employee_id = e.employee_id
                        WHERE sd.route_id IS NULL
                          AND ISNULL(sd.hide, 0) = 0
                          AND (sd.end_date IS NULL OR sd.end_date >= CAST(GETDATE() AS DATE))");

                    if (jobLevel == NullLevel)
                    {
                        sql.Append(" AND e.job_level IS NULL");
                    }
                    else if (!string.IsNullOrEmpty(jobLevel))
                    {
                        sql.Append(" AND e.job_level = @jobLevel");
                        cmd.Parameters.AddWithValue("@jobLevel", jobLevel);
                    }
                    if (!string.IsNullOrEmpty(search))
                    {
                        sql.Append(" AND sd.name LIKE @search");
                        cmd.Parameters.AddWithValue("@search", "%" + search + "%");
                    }
                    sql.Append(" ORDER BY sd.name");
                    cmd.CommandText = sql.ToString();

                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    cblSubscribers.Items.Clear();
                    foreach (DataRow row in dt.Rows)
                    {
                        string text = row["name"].ToString();
                        string pos = row["position"].ToString();
                        string level = row["job_level"].ToString();
                        if (pos != "") text += " - " + pos;
                        if (level != "") text += " - " + level;
                        text += " - " + Fmt(row["start_date"]) + " → " + Fmt(row["end_date"]);

                        cblSubscribers.Items.Add(new ListItem(text, row["n_id"].ToString()));
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading subscribers for assign: " + ex.Message);
            }
        }

        protected void AsFilter_Changed(object sender, EventArgs e)
        {
            LoadSubscribersForAssign();
        }

        protected void btnAsSelectAll_Click(object sender, EventArgs e)
        {
            var set = GetSet(SelSubKey);
            foreach (ListItem i in cblSubscribers.Items) set.Add(i.Value);
            SetSet(SelSubKey, set);
        }

        protected void btnAsClear_Click(object sender, EventArgs e)
        {
            SetSet(SelSubKey, new HashSet<string>());
        }

        private int GetCapacityCategory(int count)
        {
            if (count <= 3) return 3;
            if (count == 4) return 4;
            if (count <= 8) return 8;
            if (count <= 14) return 14;
            if (count <= 26) return 26;
            return -1;
        }

        private string GetCapacityCategoryLabel(int count)
        {
            switch (GetCapacityCategory(count))
            {
                case 3: return "1 إلى 3";
                case 4: return "4 فقط";
                case 8: return "5 إلى 8";
                case 14: return "9 إلى 14";
                case 26: return "15 إلى 26";
                default: return "تجاوز الحد الأقصى";
            }
        }

        private int GetRouteSubscriberCount(int routeId)
        {
            try
            {
                using (var conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(
                        "SELECT COUNT(*) FROM subscription_details WHERE route_id = @rid AND ISNULL(hide,0) = 0 AND (end_date IS NULL OR end_date >= CAST(GETDATE() AS DATE))", conn))
                    {
                        cmd.Parameters.AddWithValue("@rid", routeId);
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch { return 0; }
        }

        // returns -1 = blocked (over 26), 1 = crosses a capacity category (needs confirmation), 0 = fine
        private int CheckCapacity(int routeId, int addCount, string routeName, out string msg)
        {
            msg = null;
            int current = GetRouteSubscriberCount(routeId);
            int total = current + addCount;

            if (total > MaxCapacity)
            {
                msg = "لا يمكن الحفظ: الخط (" + routeName + ") وصل إلى السعة القصوى. " +
                      "العدد الحالي: " + current + "، والمطلوب إضافته: " + addCount + ". " +
                      "الحد الأقصى المسموح به هو " + MaxCapacity + " مشترك.";
                return -1;
            }

            if (GetCapacityCategory(total) > GetCapacityCategory(current))
            {
                msg = "تنبيه: عدد المشتركين على الخط (" + routeName + ") سينتقل إلى فئة سعة جديدة.\n\n" +
                      "كان العدد: " + current + " مشترك (فئة: " + GetCapacityCategoryLabel(current) + ").\n" +
                      "سيصبح العدد: " + total + " مشترك (فئة: " + GetCapacityCategoryLabel(total) + ").\n\n" +
                      "هل أنت متأكد من رغبتك في المتابعة والحفظ؟";
                return 1;
            }
            return 0;
        }

        // shows the confirm box; on OK it flags "confirmed" and clicks the same button again
        private void AskConfirm(string msg, Button btn)
        {
            string js = "if (confirm('" + HttpUtility.JavaScriptStringEncode(msg) + "')) { " +
                        "document.getElementById('" + hdnCrossedThreshold.ClientID + "').value = 'confirmed'; " +
                        "document.getElementById('" + btn.ClientID + "').click(); }";
            ScriptManager.RegisterStartupScript(this, GetType(), "capConfirm", js, true);
        }

        protected void btnAssign_Click(object sender, EventArgs e)
        {
            bool confirmed = hdnCrossedThreshold.Value == "confirmed";
            hdnCrossedThreshold.Value = "false";

            try
            {
                var ids = GetSet(SelSubKey).Select(int.Parse).ToList();
                int routeId = int.Parse(ddlAsRoute.SelectedValue);

                var err = new StringBuilder();
                if (routeId == 0) err.AppendLine("• الرجاء اختيار خط السير");
                if (ids.Count == 0) err.AppendLine("• الرجاء اختيار مشترك واحد على الأقل");
                if (err.Length > 0) { ShowError(err.ToString().TrimEnd()); return; }

                string msg;
                int cap = CheckCapacity(routeId, ids.Count, ddlAsRoute.SelectedItem.Text, out msg);
                if (cap == -1) { ShowError(msg); return; }
                if (cap == 1 && !confirmed) { AskConfirm(msg, btnAssign); return; }

                using (var conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (int id in ids)
                            {
                                using (var upd = new SqlCommand(
                                    "UPDATE subscription_details SET route_id = @rid WHERE n_id = @id AND route_id IS NULL", conn, tx))
                                {
                                    upd.Parameters.AddWithValue("@rid", routeId);
                                    upd.Parameters.AddWithValue("@id", id);
                                    if (upd.ExecuteNonQuery() == 0)
                                    {
                                        tx.Rollback();
                                        ShowError("أحد المشتركين المحددين تم تسكينه بالفعل على خط آخر. أعد تحميل القائمة وحاول مرة أخرى.");
                                        LoadSubscribersForAssign();
                                        return;
                                    }
                                }
                            }
                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }

                SetSet(SelSubKey, new HashSet<string>());
                ddlAsRoute.SelectedIndex = 0;
                LoadSubscribersForAssign();
                ShowSuccess("تم تسكين " + ids.Count + " مشترك على الخط بنجاح");
            }
            catch (Exception ex)
            {
                ShowError("خطأ في التسكين: " + ex.Message);
            }
        }

        #endregion

        // =====================================================================
        // TAB 5 : EDIT ASSIGNMENT
        // =====================================================================
        #region Tab 5 - Edit assignment

        private void BindEditAsg(bool alertIfEmpty)
        {
            try
            {
                var dt = QuerySubscriptions(txtEaName.Text.Trim(), ddlEaRoute.SelectedValue, ddlEaStatus.SelectedValue,
                    ddlEaJobLevel.SelectedValue, "", "", "", "assigned");
                gvEditAsg.DataSource = dt;
                gvEditAsg.DataBind();
                pnlEaResults.Visible = dt.Rows.Count > 0;
                if (alertIfEmpty && dt.Rows.Count == 0) NoResultsAlert();
            }
            catch (Exception ex) { ShowError("خطأ في البحث: " + ex.Message); }
        }

        protected void btnEaSearch_Click(object sender, EventArgs e)
        {
            gvEditAsg.PageIndex = 0;
            BindEditAsg(true);
        }

        protected void btnEaReset_Click(object sender, EventArgs e)
        {
            txtEaName.Text = "";
            ddlEaRoute.SelectedIndex = 0;
            ddlEaJobLevel.SelectedIndex = 0;
            ddlEaStatus.SelectedIndex = 0;
            gvEditAsg.PageIndex = 0;
            pnlEaForm.Visible = false;
            BindEditAsg(false);
        }

        protected void gvEditAsg_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvEditAsg.PageIndex = e.NewPageIndex;
            BindEditAsg(false);
        }

        protected void gvEditAsg_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditAsg") return;
            int id = Convert.ToInt32(e.CommandArgument);
            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(@"
                    SELECT sd.name, sd.route_id, r.route_name, sd.hide, sd.end_date
                    FROM subscription_details sd
                    LEFT JOIN routes r ON sd.route_id = r.route_id
                    WHERE sd.n_id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    conn.Open();
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) { ShowError("لم يتم العثور على الاشتراك المطلوب"); return; }

                        int oldRoute = rd["route_id"] == DBNull.Value ? 0 : Convert.ToInt32(rd["route_id"]);
                        bool hidden = rd["hide"] != DBNull.Value && Convert.ToBoolean(rd["hide"]);
                        bool live = !hidden && (rd["end_date"] == DBNull.Value || Convert.ToDateTime(rd["end_date"]).Date >= DateTime.Today);

                        lblEaName.Text = HttpUtility.HtmlEncode(rd["name"].ToString());
                        lblEaCurrentRoute.Text = HttpUtility.HtmlEncode(rd["route_name"] == DBNull.Value ? "غير مسكّن" : rd["route_name"].ToString());
                        hdnEaId.Value = id.ToString();
                        hdnEaOldRoute.Value = oldRoute.ToString();
                        hdnEaActive.Value = live ? "1" : "0";

                        ddlEaNewRoute.SelectedIndex = 0;
                        ListItem it = ddlEaNewRoute.Items.FindByValue(oldRoute.ToString());
                        if (it != null) ddlEaNewRoute.SelectedValue = it.Value;
                    }
                }
                pnlEaForm.Visible = true;
                lblMessage.Visible = false;
                lblSuccess.Visible = false;
            }
            catch (Exception ex) { ShowError("خطأ في تحميل التسكين: " + ex.Message); }
        }

        protected void btnEaCancel_Click(object sender, EventArgs e)
        {
            pnlEaForm.Visible = false;
        }

        protected void btnEaUpdate_Click(object sender, EventArgs e)
        {
            bool confirmed = hdnCrossedThreshold.Value == "confirmed";
            hdnCrossedThreshold.Value = "false";

            try
            {
                int id = int.Parse(hdnEaId.Value);
                int oldRoute = int.Parse(hdnEaOldRoute.Value);
                int newRoute = int.Parse(ddlEaNewRoute.SelectedValue);
                bool live = hdnEaActive.Value == "1";

                if (id <= 0) { ShowError("لم يتم تحديد تسكين للتعديل"); return; }
                if (newRoute == oldRoute) { ShowError("لم يتم تغيير الخط"); return; }

                // capacity rules apply only when moving a live subscription onto a route
                if (newRoute != 0 && live)
                {
                    string msg;
                    int cap = CheckCapacity(newRoute, 1, ddlEaNewRoute.SelectedItem.Text, out msg);
                    if (cap == -1) { ShowError(msg); return; }
                    if (cap == 1 && !confirmed) { AskConfirm(msg, btnEaUpdate); return; }
                }

                using (var conn = new SqlConnection(ConnString))
                using (var upd = new SqlCommand("UPDATE subscription_details SET route_id = @rid WHERE n_id = @id", conn))
                {
                    upd.Parameters.AddWithValue("@rid", newRoute == 0 ? (object)DBNull.Value : newRoute);
                    upd.Parameters.AddWithValue("@id", id);
                    conn.Open();
                    upd.ExecuteNonQuery();
                }

                pnlEaForm.Visible = false;
                BindEditAsg(false);
                ShowSuccess(newRoute == 0 ? "تم إلغاء تسكين المشترك" : "تم تحديث التسكين بنجاح");
            }
            catch (Exception ex) { ShowError("خطأ في تحديث التسكين: " + ex.Message); }
        }

        #endregion

        // =====================================================================
        // TAB 6 : SEARCH ASSIGNMENTS
        // =====================================================================
        #region Tab 6 - Search assignments

        private void BindSearchAsg(bool alertIfEmpty)
        {
            try
            {
                var dt = QuerySubscriptions(txtSaName.Text.Trim(), ddlSaRoute.SelectedValue, ddlSaStatus.SelectedValue,
                    ddlSaJobLevel.SelectedValue, "", "", "", ddlSaState.SelectedValue);
                gvSearchAsg.DataSource = dt;
                gvSearchAsg.DataBind();
                pnlSaResults.Visible = dt.Rows.Count > 0;
                if (alertIfEmpty && dt.Rows.Count == 0) NoResultsAlert();
            }
            catch (Exception ex) { ShowError("خطأ في البحث: " + ex.Message); }
        }

        protected void btnSaSearch_Click(object sender, EventArgs e)
        {
            gvSearchAsg.PageIndex = 0;
            BindSearchAsg(true);
        }

        protected void btnSaReset_Click(object sender, EventArgs e)
        {
            txtSaName.Text = "";
            ddlSaRoute.SelectedIndex = 0;
            ddlSaJobLevel.SelectedIndex = 0;
            ddlSaStatus.SelectedIndex = 0;
            ddlSaState.SelectedIndex = 0;
            gvSearchAsg.PageIndex = 0;
            BindSearchAsg(false);
        }

        protected void gvSearchAsg_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSearchAsg.PageIndex = e.NewPageIndex;
            BindSearchAsg(false);
        }

        #endregion
    }
}