using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class driver_register : System.Web.UI.Page
    {
        private const string TabEntry = "tabEntry";
        private const string TabView = "tabView";
        private const string TabEdit = "tabEdit";

        private string ConnString
        {
            get { return ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Who may open this page (and which tab of it) is decided in role_permissions.aspx; Site.master enforces it.

            if (!IsPostBack)
            {
                LoadDriverEmployeesDropdown();
                LoadPositionsDropdown(ddlPosition, "-- اختر المهنة --");
                LoadPositionsDropdown(ddlEditPosition, "-- بدون تغيير --");
                LoadDriverLogins();
                LoadEditLogins();
            }
        }

        // ------------------------------------------------------------------
        // Safety: only an admin may touch an admin account or hand out the admin role.
        // (login.role = NULL is treated as admin by the login page, so it counts as admin here.)
        // ------------------------------------------------------------------
        private static bool IsAdminRole(object role)
        {
            if (role == null || role == DBNull.Value) return true;
            return RolePermissions.NormalizeRole(role.ToString()) == RolePermissions.RoleAdmin;
        }

        private void SetActiveTab(string tabId)
        {
            hdnActiveTab.Value = tabId;
        }

        // ------------------------------------------------------------------
        // Dropdowns
        // ------------------------------------------------------------------

        /// <summary>
        /// All active employees who do NOT yet have a login account,
        /// so the same employee can't be registered twice.
        /// </summary>
        private void LoadDriverEmployeesDropdown()
        {
            ddlDriverEmployee.Items.Clear();
            ddlDriverEmployee.Items.Add(new ListItem("-- اختر الموظف --", ""));

            using (SqlConnection con = new SqlConnection(ConnString))
            {
                // Only employees in "الإدارة العامة للشئون الإدارية" OR "الإدارة العامة للشئون الهندسية"
                // (the column is general_admin). Still excludes employees who already have a login.
                string query = @"SELECT e.employee_id, e.employee_name
                          FROM dbo.employees e
                          WHERE e.is_active = 1
                            AND e.general_admin IN (N'الإدارة العامة للشئون الإدارية',
                                                    N'الإدارة العامة للشئون الهندسية')
                            AND NOT EXISTS (SELECT 1 FROM dbo.login l WHERE l.employee_id = e.employee_id)
                          ORDER BY e.employee_name";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ddlDriverEmployee.Items.Add(new ListItem(
                                reader["employee_name"].ToString(),
                                reader["employee_id"].ToString()));
                        }
                    }
                }
            }
        }

        /// <summary>Positions (المهنه) from dbo.employee_positions.</summary>
        private void LoadPositionsDropdown(DropDownList ddl, string firstText)
        {
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem(firstText, ""));

            using (SqlConnection con = new SqlConnection(ConnString))
            {
                string query = @"SELECT position_name
                                  FROM dbo.employee_positions
                                  WHERE is_active = 1
                                  ORDER BY position_name";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader["position_name"].ToString();
                            ddl.Items.Add(new ListItem(name, name));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Converts the selected position (المهنه) to the role value stored in dbo.login.role.
        /// Add more mappings here if other positions need a specific role name.
        /// Any position without a mapping is stored with its own name as the role.
        /// </summary>
        private string MapPositionToRole(string positionName)
        {
            switch (positionName.Trim())
            {
                case "سائق":
                    return "driver";
                case "مراقب":
                    return "observer";
                default:
                    return positionName.Trim();
            }
        }

        // ------------------------------------------------------------------
        // Grids
        // ------------------------------------------------------------------

        private const string LoginsSql = @"SELECT l.user_id, l.user_name, l.role, l.created_at,
                                 e.employee_name,
                                 CASE l.role
                                     WHEN N'driver'   THEN N'سائق'
                                     WHEN N'observer' THEN N'مراقب'
                                     WHEN N'admin'    THEN N'مدير النظام'
                                     ELSE l.role
                                 END AS role_display
                          FROM dbo.login l
                          INNER JOIN dbo.employees e ON e.employee_id = l.employee_id ";

        /// <summary>View tab (read only).</summary>
        private void LoadDriverLogins()
        {
            using (SqlConnection con = new SqlConnection(ConnString))
            using (SqlCommand cmd = new SqlCommand(LoginsSql + "ORDER BY l.created_at DESC", con))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                gvDriverLogins.DataSource = dt;
                gvDriverLogins.DataBind();
            }
        }

        /// <summary>Edit tab. A non-admin never sees admin accounts here (so he can't change their password).</summary>
        private void LoadEditLogins()
        {
            string where = AuthHelper.IsAdmin
                ? ""
                : "WHERE l.role IS NOT NULL AND l.role <> N'admin' ";

            using (SqlConnection con = new SqlConnection(ConnString))
            using (SqlCommand cmd = new SqlCommand(LoginsSql + where + "ORDER BY l.created_at DESC", con))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                gvEditLogins.DataSource = dt;
                gvEditLogins.DataBind();
            }
        }

        private void ReloadAll()
        {
            LoadDriverEmployeesDropdown();
            LoadDriverLogins();
            LoadEditLogins();
        }

        // ------------------------------------------------------------------
        // Tab 1: entry
        // ------------------------------------------------------------------

        protected void btnSave_Click(object sender, EventArgs e)
        {
            SetActiveTab(TabEntry);

            if (!Page.IsValid) return;

            string employeeIdText = ddlDriverEmployee.SelectedValue;
            string positionName = ddlPosition.SelectedValue;
            string userName = txtUserName.Text.Trim();
            string password = txtPassword.Text.Trim();
            string confirmPassword = txtConfirmPassword.Text.Trim();

            if (string.IsNullOrEmpty(employeeIdText))
            {
                ShowMessage("الرجاء اختيار الموظف", false);
                return;
            }

            if (string.IsNullOrEmpty(positionName))
            {
                ShowMessage("الرجاء اختيار المهنة", false);
                return;
            }

            if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
            {
                ShowMessage("الرجاء إدخال اسم المستخدم وكلمة المرور", false);
                return;
            }

            if (password != confirmPassword)
            {
                ShowMessage("كلمة المرور وتأكيدها غير متطابقين", false);
                return;
            }

            int employeeId = Convert.ToInt32(employeeIdText);
            string role = MapPositionToRole(positionName);

            if (!AuthHelper.IsAdmin && IsAdminRole(role))
            {
                ShowMessage("لا يمكنك إنشاء حساب بصلاحية مدير النظام", false);
                return;
            }

            using (SqlConnection con = new SqlConnection(ConnString))
            {
                con.Open();

                // 1) Username must be unique.
                using (SqlCommand chk = new SqlCommand(
                    "SELECT COUNT(*) FROM dbo.login WHERE user_name = @UserName", con))
                {
                    chk.Parameters.AddWithValue("@UserName", userName);
                    int existing = Convert.ToInt32(chk.ExecuteScalar());
                    if (existing > 0)
                    {
                        ShowMessage("اسم المستخدم مستخدم بالفعل، الرجاء اختيار اسم آخر", false);
                        return;
                    }
                }

                // 2) This employee should not already have a login.
                using (SqlCommand chk2 = new SqlCommand(
                    "SELECT COUNT(*) FROM dbo.login WHERE employee_id = @EmployeeId", con))
                {
                    chk2.Parameters.AddWithValue("@EmployeeId", employeeId);
                    int existing = Convert.ToInt32(chk2.ExecuteScalar());
                    if (existing > 0)
                    {
                        ShowMessage("هذا الموظف لديه حساب مسجل بالفعل", false);
                        return;
                    }
                }

                // 3) Insert the new login with the role based on the selected position.
                string insertQuery = @"INSERT INTO dbo.login (user_name, user_password, role, employee_id, created_at)
                                        VALUES (@UserName, @Password, @Role, @EmployeeId, GETDATE())";

                using (SqlCommand cmd = new SqlCommand(insertQuery, con))
                {
                    cmd.Parameters.AddWithValue("@UserName", userName);
                    cmd.Parameters.AddWithValue("@Password", password);
                    cmd.Parameters.AddWithValue("@Role", role);
                    cmd.Parameters.AddWithValue("@EmployeeId", employeeId);
                    cmd.ExecuteNonQuery();
                }
            }

            ShowMessage("تم إنشاء الحساب بنجاح", true);
            ClearForm();
            ReloadAll();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            SetActiveTab(TabEntry);
            ClearForm();
        }

        private void ClearForm()
        {
            ddlDriverEmployee.SelectedIndex = 0;
            ddlPosition.SelectedIndex = 0;
            txtUserName.Text = "";
            txtPassword.Text = "";
            txtConfirmPassword.Text = "";
        }

        // ------------------------------------------------------------------
        // Tab 3: edit
        // ------------------------------------------------------------------

        /// <summary>One account (null when it does not exist).</summary>
        private DataRow GetAccount(int userId)
        {
            using (SqlConnection con = new SqlConnection(ConnString))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT l.user_id, l.user_name, l.role, e.employee_name
                  FROM dbo.login l
                  LEFT JOIN dbo.employees e ON e.employee_id = l.employee_id
                  WHERE l.user_id = @UserId", con))
            {
                cmd.Parameters.AddWithValue("@UserId", userId);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt.Rows.Count == 0 ? null : dt.Rows[0];
                }
            }
        }

        protected void gvEditLogins_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            SetActiveTab(TabEdit);

            if (e.CommandName != "EditAccount" && e.CommandName != "ResetPassword") return;

            int userId = Convert.ToInt32(e.CommandArgument);
            DataRow acc = GetAccount(userId);

            if (acc == null)
            {
                ShowMessage("الحساب غير موجود", false);
                return;
            }

            // Server-side check (the button is also absent from the grid of a non-admin).
            if (!AuthHelper.IsAdmin && IsAdminRole(acc["role"]))
            {
                ShowMessage("لا يمكنك تعديل حساب مدير النظام", false);
                return;
            }

            if (e.CommandName == "EditAccount")
            {
                ShowEditForm(acc);
            }
            else // ResetPassword
            {
                // Simple, predictable reset password (admin should tell the user
                // to change it after logging in).
                string newPassword = "Driver@" + DateTime.Now.Year;

                using (SqlConnection con = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(
                    "UPDATE dbo.login SET user_password = @Password WHERE user_id = @UserId", con))
                {
                    cmd.Parameters.AddWithValue("@Password", newPassword);
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                ShowMessage("تم تعيين كلمة مرور جديدة: " + newPassword, true);
            }
        }

        private void ShowEditForm(DataRow acc)
        {
            hdnEditUserId.Value = acc["user_id"].ToString();
            lblEditEmployee.Text = acc["employee_name"] == DBNull.Value ? "" : acc["employee_name"].ToString();
            txtEditUserName.Text = acc["user_name"].ToString();

            // pre-select the position that maps to the stored role ("" = keep the current role)
            ddlEditPosition.SelectedIndex = 0;
            string currentKey = acc["role"] == DBNull.Value ? "" : RolePermissions.NormalizeRole(acc["role"].ToString());
            foreach (ListItem item in ddlEditPosition.Items)
            {
                if (item.Value.Length == 0) continue;
                if (currentKey.Length > 0 && RolePermissions.NormalizeRole(MapPositionToRole(item.Value)) == currentKey)
                {
                    ddlEditPosition.ClearSelection();
                    item.Selected = true;
                    break;
                }
            }

            txtEditPassword.Text = "";
            txtEditConfirmPassword.Text = "";
            pnlEditForm.Visible = true;
        }

        protected void btnUpdateAccount_Click(object sender, EventArgs e)
        {
            SetActiveTab(TabEdit);

            int userId;
            if (!int.TryParse(hdnEditUserId.Value, out userId))
            {
                ShowMessage("الرجاء اختيار الحساب أولاً", false);
                return;
            }

            DataRow acc = GetAccount(userId);
            if (acc == null)
            {
                ShowMessage("الحساب غير موجود", false);
                return;
            }

            if (!AuthHelper.IsAdmin && IsAdminRole(acc["role"]))
            {
                ShowMessage("لا يمكنك تعديل حساب مدير النظام", false);
                return;
            }

            string userName = txtEditUserName.Text.Trim();
            string password = txtEditPassword.Text.Trim();
            string confirm = txtEditConfirmPassword.Text.Trim();
            string positionName = ddlEditPosition.SelectedValue;

            if (string.IsNullOrEmpty(userName))
            {
                ShowMessage("الرجاء إدخال اسم المستخدم", false);
                return;
            }

            if (password.Length > 0 && password != confirm)
            {
                ShowMessage("كلمة المرور وتأكيدها غير متطابقين", false);
                return;
            }

            // role: the selected position, or the current role when nothing is selected
            object newRole = acc["role"];
            if (!string.IsNullOrEmpty(positionName))
            {
                string mapped = MapPositionToRole(positionName);
                if (!AuthHelper.IsAdmin && IsAdminRole(mapped))
                {
                    ShowMessage("لا يمكنك إعطاء صلاحية مدير النظام", false);
                    return;
                }
                newRole = mapped;
            }

            using (SqlConnection con = new SqlConnection(ConnString))
            {
                con.Open();

                using (SqlCommand chk = new SqlCommand(
                    "SELECT COUNT(*) FROM dbo.login WHERE user_name = @UserName AND user_id <> @UserId", con))
                {
                    chk.Parameters.AddWithValue("@UserName", userName);
                    chk.Parameters.AddWithValue("@UserId", userId);
                    if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                    {
                        ShowMessage("اسم المستخدم مستخدم بالفعل، الرجاء اختيار اسم آخر", false);
                        return;
                    }
                }

                string sql = "UPDATE dbo.login SET user_name = @UserName, role = @Role"
                           + (password.Length > 0 ? ", user_password = @Password" : "")
                           + " WHERE user_id = @UserId";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@UserName", userName);
                    cmd.Parameters.AddWithValue("@Role", newRole == null ? (object)DBNull.Value : newRole);
                    if (password.Length > 0) cmd.Parameters.AddWithValue("@Password", password);
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.ExecuteNonQuery();
                }
            }

            pnlEditForm.Visible = false;
            ShowMessage("تم تعديل الحساب بنجاح", true);
            ReloadAll();
        }

        protected void btnCancelEdit_Click(object sender, EventArgs e)
        {
            SetActiveTab(TabEdit);
            pnlEditForm.Visible = false;
        }

        // ------------------------------------------------------------------

        private void ShowMessage(string message, bool success)
        {
            pnlMessage.Visible = true;
            pnlMessage.CssClass = "alert " + (success ? "alert-success" : "alert-danger");
            litMessage.Text = System.Web.HttpUtility.HtmlEncode(message);
        }
    }
}
