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
    public partial class subscribers_management : System.Web.UI.Page
    {
        private const string NullLevel = "__NULL__";   // dropdown value that means job_level IS NULL
        private const string SelEmpKey = "selEmp";     // ViewState key: employees ticked in tab 1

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
                LoadPositionFilters();
                SwitchTab(0);
            }
            else
            {
                // keep the ticked items even when they are hidden by the current filter
                SyncSelection(cblEmployees, SelEmpKey);
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ApplySelection(cblEmployees, SelEmpKey, lblSelectedCount);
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
                case 0: LoadEmployeesForPicker(); break;
                case 1: BindEditSub(false); break;
                case 2: BindSearchSub(false); break;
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

        private static void AddMoney(SqlCommand cmd, string name, decimal value)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.Decimal);
            p.Precision = 18;
            p.Scale = 2;
            p.Value = value;
        }

        #endregion

        #region Dropdown loaders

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

            DropDownList[] all = { ddlJobLevelFilter, ddlEsJobLevel, ddlSsJobLevel };
            foreach (var ddl in all)
            {
                ddl.Items.Clear();
                ddl.Items.Add(new ListItem("كل المستويات", ""));
                ddl.Items.Add(new ListItem("بدون مستوى (NULL)", NullLevel));
                foreach (var l in levels) ddl.Items.Add(new ListItem(l, l));
            }
        }

        private void LoadPositionFilters()
        {
            DropDownList[] targets = { ddlEmpPositionFilter, ddlSsPosition };
            foreach (var ddl in targets)
            {
                ddl.Items.Clear();
                ddl.Items.Add(new ListItem("كل الوظائف", ""));
            }
            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand("SELECT position_name FROM employee_positions WHERE is_active = 1 ORDER BY position_name", conn))
                {
                    conn.Open();
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string p = rd["position_name"].ToString();
                            foreach (var ddl in targets) ddl.Items.Add(new ListItem(p, p));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading positions: " + ex.Message);
            }
        }

        #endregion

        // =====================================================================
        // TAB 1 : ADD SUBSCRIBER (employee -> subscriber + fee)
        // =====================================================================
        #region Tab 1 - Add subscriber

        private void LoadEmployeesForPicker()
        {
            try
            {
                string position = ddlEmpPositionFilter.SelectedValue;
                string jobLevel = ddlJobLevelFilter.SelectedValue;
                string search = (txtEmpPickerSearch.Text ?? "").Trim();

                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand())
                {
                    cmd.Connection = conn;
                    var sql = new StringBuilder(@"
                        SELECT employee_id,
                               employee_name,
                               employee_position,
                               job_level,
                               ISNULL(phone_number,'') AS phone_number
                        FROM employees
                        WHERE is_active = 1");

                    if (!string.IsNullOrEmpty(position))
                    {
                        sql.Append(" AND employee_position = @position");
                        cmd.Parameters.AddWithValue("@position", position);
                    }
                    if (jobLevel == NullLevel)
                    {
                        sql.Append(" AND job_level IS NULL");
                    }
                    else if (!string.IsNullOrEmpty(jobLevel))
                    {
                        sql.Append(" AND job_level = @jobLevel");
                        cmd.Parameters.AddWithValue("@jobLevel", jobLevel);
                    }
                    if (!string.IsNullOrEmpty(search))
                    {
                        sql.Append(" AND employee_name LIKE @search");
                        cmd.Parameters.AddWithValue("@search", "%" + search + "%");
                    }
                    sql.Append(" ORDER BY employee_name");
                    cmd.CommandText = sql.ToString();

                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    cblEmployees.Items.Clear();
                    foreach (DataRow row in dt.Rows)
                    {
                        string name = row["employee_name"].ToString();
                        string pos = row["employee_position"] == DBNull.Value ? "" : row["employee_position"].ToString();
                        string level = row["job_level"] == DBNull.Value ? "" : row["job_level"].ToString();
                        string phone = row["phone_number"].ToString();

                        string text = name;
                        if (pos != "") text += " - " + pos;
                        if (level != "") text += " - " + level;
                        if (phone != "") text += " - " + phone;

                        cblEmployees.Items.Add(new ListItem(text, row["employee_id"].ToString()));
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading employees picker: " + ex.Message);
            }
        }

        protected void EmpFilter_Changed(object sender, EventArgs e)
        {
            LoadEmployeesForPicker();
        }

        protected void btnSelectAllEmployees_Click(object sender, EventArgs e)
        {
            var set = GetSet(SelEmpKey);
            foreach (ListItem i in cblEmployees.Items) set.Add(i.Value);
            SetSet(SelEmpKey, set);
        }

        protected void btnClearSelectedEmployees_Click(object sender, EventArgs e)
        {
            SetSet(SelEmpKey, new HashSet<string>());
        }

        protected void btnClearSubscriberForm_Click(object sender, EventArgs e)
        {
            ClearAddSubscriberForm();
        }

        private void ClearAddSubscriberForm()
        {
            SetSet(SelEmpKey, new HashSet<string>());
            txtSubStartDate.Text = "";
            txtSubEndDate.Text = "";
            txtSubFee.Text = "";
        }

        // validates start/end dates and fee; appends messages to err
        private bool ReadDatesAndFee(TextBox txtStart, TextBox txtEnd, TextBox txtFee, StringBuilder err,
            out DateTime start, out DateTime end, out decimal fee)
        {
            start = DateTime.MinValue;
            end = DateTime.MinValue;
            fee = 0;
            bool ok = true;

            string s = txtStart.Text.Trim(), en = txtEnd.Text.Trim(), f = txtFee.Text.Trim();

            if (s == "") { err.AppendLine("• الرجاء إدخال تاريخ البداية"); ok = false; }
            else if (!DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out start)) { err.AppendLine("• تاريخ البداية غير صحيح"); ok = false; }

            if (en == "") { err.AppendLine("• الرجاء إدخال تاريخ النهاية"); ok = false; }
            else if (!DateTime.TryParse(en, CultureInfo.InvariantCulture, DateTimeStyles.None, out end)) { err.AppendLine("• تاريخ النهاية غير صحيح"); ok = false; }

            if (ok && end <= start) { err.AppendLine("• تاريخ النهاية يجب أن يكون بعد تاريخ البداية"); ok = false; }

            if (f == "") { err.AppendLine("• الرجاء إدخال قيمة الاشتراك"); ok = false; }
            else if (!decimal.TryParse(f, NumberStyles.Number, CultureInfo.InvariantCulture, out fee) || fee < 0)
            {
                err.AppendLine("• قيمة الاشتراك غير صحيحة"); ok = false;
            }
            return ok;
        }

        protected void btnSaveSubscriber_Click(object sender, EventArgs e)
        {
            try
            {
                var ids = GetSet(SelEmpKey).Select(int.Parse).ToList();

                var err = new StringBuilder();
                if (ids.Count == 0) err.AppendLine("• الرجاء اختيار موظف واحد على الأقل");

                DateTime start, end;
                decimal fee;
                bool fieldsOk = ReadDatesAndFee(txtSubStartDate, txtSubEndDate, txtSubFee, err, out start, out end, out fee);

                if (!fieldsOk || ids.Count == 0)
                {
                    ShowError(err.ToString().TrimEnd());
                    return;
                }

                int inserted = 0;
                using (var conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (int empId in ids)
                            {
                                string insErr;
                                if (!InsertSubscriber(conn, tx, empId, start, end, fee, out insErr))
                                {
                                    tx.Rollback();
                                    ShowError(insErr);
                                    return;
                                }
                                inserted++;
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

                ClearAddSubscriberForm();
                ShowSuccess("تم حفظ " + inserted + " مشترك بنجاح");
            }
            catch (Exception ex)
            {
                ShowError("خطأ في حفظ المشترك: " + ex.Message);
            }
        }

        // true = the employee already has a live subscription overlapping [start,end]
        private bool HasOverlap(SqlConnection conn, SqlTransaction tx, int employeeId, int excludeId,
            DateTime start, DateTime end, out string error)
        {
            error = null;
            const string sql = @"
                SELECT TOP 1 sd.name, sd.start_date, sd.end_date, r.route_name
                FROM subscription_details sd
                LEFT JOIN routes r ON sd.route_id = r.route_id
                WHERE sd.employee_id = @empId
                  AND sd.n_id <> @excludeId
                  AND sd.start_date <= @endDate
                  AND sd.end_date >= @startDate
                  AND sd.end_date >= CAST(GETDATE() AS DATE)";

            using (var chk = new SqlCommand(sql, conn, tx))
            {
                chk.Parameters.AddWithValue("@empId", employeeId);
                chk.Parameters.AddWithValue("@excludeId", excludeId);
                chk.Parameters.AddWithValue("@startDate", start);
                chk.Parameters.AddWithValue("@endDate", end);

                using (var rd = chk.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        string empName = rd["name"].ToString();
                        string route = rd["route_name"] != DBNull.Value ? rd["route_name"].ToString() : "غير مسكّن";
                        DateTime exStart = Convert.ToDateTime(rd["start_date"]);
                        DateTime exEnd = Convert.ToDateTime(rd["end_date"]);

                        error = "لا يمكن الحفظ: الموظف (" + empName + ") لديه اشتراك ساري في هذه الفترة.\n" +
                                "• الخط: " + route + "\n" +
                                "• من: " + exStart.ToString("yyyy-MM-dd") + " إلى: " + exEnd.ToString("yyyy-MM-dd");
                        return true;
                    }
                }
            }
            return false;
        }

        private bool InsertSubscriber(SqlConnection conn, SqlTransaction tx, int employeeId,
            DateTime start, DateTime end, decimal fee, out string error)
        {
            if (HasOverlap(conn, tx, employeeId, 0, start, end, out error)) return false;

            string name = "", phone = "", position = "", address = "";
            using (var getEmp = new SqlCommand(@"
                    SELECT employee_name, ISNULL(phone_number,'') AS phone,
                           ISNULL(employee_position,'') AS position,
                           ISNULL(address,'') AS address
                    FROM employees WHERE employee_id = @empId", conn, tx))
            {
                getEmp.Parameters.AddWithValue("@empId", employeeId);
                using (var rd = getEmp.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        name = rd["employee_name"].ToString();
                        phone = rd["phone"].ToString();
                        position = rd["position"].ToString();
                        address = rd["address"].ToString();
                    }
                    else
                    {
                        error = "لم يتم العثور على الموظف صاحب المعرّف " + employeeId;
                        return false;
                    }
                }
            }

            // route_id stays NULL: the subscriber is assigned to a route later (tab 4)
            using (var ins = new SqlCommand(@"
                INSERT INTO subscription_details
                    (name, phone, address, department, position, start_date, end_date, route_id,
                     reg_date, sub_count, cost, employee_id)
                VALUES
                    (@name, @phone, @address, NULL, @position, @startDate, @endDate, NULL,
                     GETDATE(), 1, @cost, @employeeId)", conn, tx))
            {
                ins.Parameters.AddWithValue("@name", name);
                ins.Parameters.AddWithValue("@phone", phone);
                ins.Parameters.AddWithValue("@address", string.IsNullOrEmpty(address) ? (object)DBNull.Value : address);
                ins.Parameters.AddWithValue("@position", string.IsNullOrEmpty(position) ? (object)DBNull.Value : position);
                ins.Parameters.AddWithValue("@startDate", start);
                ins.Parameters.AddWithValue("@endDate", end);
                AddMoney(ins, "@cost", fee);
                ins.Parameters.AddWithValue("@employeeId", employeeId);
                ins.ExecuteNonQuery();
            }
            return true;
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
        // TAB 2 : EDIT SUBSCRIBER
        // =====================================================================
        #region Tab 2 - Edit subscriber

        private void BindEditSub(bool alertIfEmpty)
        {
            try
            {
                var dt = QuerySubscriptions(txtEsName.Text.Trim(), "0", ddlEsStatus.SelectedValue,
                    ddlEsJobLevel.SelectedValue, "", "", "", "");
                gvEditSub.DataSource = dt;
                gvEditSub.DataBind();
                pnlEsResults.Visible = dt.Rows.Count > 0;
                if (alertIfEmpty && dt.Rows.Count == 0) NoResultsAlert();
            }
            catch (Exception ex) { ShowError("خطأ في البحث: " + ex.Message); }
        }

        protected void btnEsSearch_Click(object sender, EventArgs e)
        {
            gvEditSub.PageIndex = 0;
            BindEditSub(true);
        }

        protected void btnEsReset_Click(object sender, EventArgs e)
        {
            txtEsName.Text = "";
            ddlEsJobLevel.SelectedIndex = 0;
            ddlEsStatus.SelectedIndex = 0;
            gvEditSub.PageIndex = 0;
            pnlEsForm.Visible = false;
            BindEditSub(false);
        }

        protected void gvEditSub_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvEditSub.PageIndex = e.NewPageIndex;
            BindEditSub(false);
        }

        protected void gvEditSub_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditSub") return;
            int id = Convert.ToInt32(e.CommandArgument);
            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand("SELECT name, cost, start_date, end_date FROM subscription_details WHERE n_id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    conn.Open();
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) { ShowError("لم يتم العثور على الاشتراك المطلوب"); return; }

                        lblEsName.Text = HttpUtility.HtmlEncode(rd["name"].ToString());
                        txtEsFee.Text = rd["cost"] == DBNull.Value ? "" : Convert.ToDecimal(rd["cost"]).ToString("0.##", CultureInfo.InvariantCulture);
                        txtEsStart.Text = Fmt(rd["start_date"]);
                        txtEsEnd.Text = Fmt(rd["end_date"]);
                        hdnEsId.Value = id.ToString();
                    }
                }
                pnlEsForm.Visible = true;
                lblMessage.Visible = false;
                lblSuccess.Visible = false;
            }
            catch (Exception ex) { ShowError("خطأ في تحميل الاشتراك: " + ex.Message); }
        }

        protected void btnEsCancel_Click(object sender, EventArgs e)
        {
            pnlEsForm.Visible = false;
        }

        protected void btnEsUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                int id = int.Parse(hdnEsId.Value);
                if (id <= 0) { ShowError("لم يتم تحديد اشتراك للتعديل"); return; }

                var err = new StringBuilder();
                DateTime start, end;
                decimal fee;
                if (!ReadDatesAndFee(txtEsStart, txtEsEnd, txtEsFee, err, out start, out end, out fee))
                {
                    ShowError(err.ToString().TrimEnd());
                    return;
                }

                using (var conn = new SqlConnection(ConnString))
                {
                    conn.Open();

                    int empId = 0;
                    using (var c = new SqlCommand("SELECT employee_id FROM subscription_details WHERE n_id = @id", conn))
                    {
                        c.Parameters.AddWithValue("@id", id);
                        object o = c.ExecuteScalar();
                        if (o != null && o != DBNull.Value) empId = Convert.ToInt32(o);
                    }

                    string overlapMsg;
                    if (empId > 0 && HasOverlap(conn, null, empId, id, start, end, out overlapMsg))
                    {
                        ShowError(overlapMsg);
                        return;
                    }

                    using (var upd = new SqlCommand(@"
                        UPDATE subscription_details
                        SET start_date = @startDate, end_date = @endDate, cost = @cost
                        WHERE n_id = @id", conn))
                    {
                        upd.Parameters.AddWithValue("@startDate", start);
                        upd.Parameters.AddWithValue("@endDate", end);
                        AddMoney(upd, "@cost", fee);
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }
                }

                pnlEsForm.Visible = false;
                BindEditSub(false);
                ShowSuccess("تم تحديث الاشتراك بنجاح");
            }
            catch (Exception ex) { ShowError("خطأ في تحديث الاشتراك: " + ex.Message); }
        }

        #endregion

        // =====================================================================
        // TAB 3 : SEARCH SUBSCRIBERS
        // =====================================================================
        #region Tab 3 - Search subscribers

        private void BindSearchSub(bool alertIfEmpty)
        {
            try
            {
                var dt = QuerySubscriptions(txtSsName.Text.Trim(), "0", ddlSsStatus.SelectedValue,
                    ddlSsJobLevel.SelectedValue, ddlSsPosition.SelectedValue, txtSsFrom.Text, txtSsTo.Text,
                    ddlSsAssign.SelectedValue);

                decimal total = 0;
                foreach (DataRow r in dt.Rows)
                    if (r["cost"] != DBNull.Value) total += Convert.ToDecimal(r["cost"]);

                gvSearchSub.DataSource = dt;
                gvSearchSub.DataBind();
                pnlSsResults.Visible = dt.Rows.Count > 0;
                lblSsTotal.Text = "العدد: " + dt.Rows.Count + " | إجمالي الاشتراكات: " + total.ToString("N2");
                if (alertIfEmpty && dt.Rows.Count == 0) NoResultsAlert();
            }
            catch (Exception ex) { ShowError("خطأ في البحث: " + ex.Message); }
        }

        protected void btnSsSearch_Click(object sender, EventArgs e)
        {
            gvSearchSub.PageIndex = 0;
            BindSearchSub(true);
        }

        protected void btnSsReset_Click(object sender, EventArgs e)
        {
            txtSsName.Text = "";
            ddlSsJobLevel.SelectedIndex = 0;
            ddlSsPosition.SelectedIndex = 0;
            ddlSsStatus.SelectedIndex = 0;
            ddlSsAssign.SelectedIndex = 0;
            txtSsFrom.Text = "";
            txtSsTo.Text = "";
            gvSearchSub.PageIndex = 0;
            BindSearchSub(false);
        }

        protected void gvSearchSub_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSearchSub.PageIndex = e.NewPageIndex;
            BindSearchSub(false);
        }

        #endregion

    }
}