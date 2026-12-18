using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class lookup_management : System.Web.UI.Page
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadCarTypes();
                LoadYears();
                LoadCarBodyTypes();
                LoadStatuses();
                LoadTrafficUnits();
                LoadFuelTypes();
                LoadLicenseTypes();
                LoadInsuranceCompanies();
                LoadViolationTypes();
                LoadCardsRepeater();
                LoadFuelLiquidPrices();
                LoadGasPrices();
                LoadRoutes();
                LoadSystemJobs();

                // Employees tab (new add / edit design)
                LoadEmployeeLookups();
                SetEmployeeMode(false);

                string tab = Request.QueryString["tab"];
                if (!string.IsNullOrEmpty(tab)) hdnCurrentTab.Value = tab;
                else hdnCurrentTab.Value = "carTypes";
            }
        }

        private void ShowMessage(string message, bool isSuccess)
        {
            lblMessage.Text = message;
            lblMessage.CssClass = isSuccess ? "alert alert-success" : "alert alert-danger";
            lblMessage.Visible = true;
        }

        #region Years Management

        // FIX: the grid's DataKey / CommandArgument is year_id (= MAX(m_id)), NOT the year value.
        // The old code used it as if it were the year, so Toggle and Edit updated the wrong rows (or nothing).
        // Now the real car_year is looked up from m_id first.
        // FIX: is_active was always shown as 1; now it is read from the table.

        private void LoadYears()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                        SELECT 
                            ROW_NUMBER() OVER (ORDER BY car_year DESC) AS RowNum,
                            car_year AS year_value,
                            MAX(m_id) AS year_id,
                            CAST(MIN(CAST(is_active AS INT)) AS BIT) AS is_active
                        FROM car_model
                        WHERE car_year IS NOT NULL
                        GROUP BY car_year";

                    string search = txtSearchModel.Text.Trim();
                    if (!string.IsNullOrEmpty(search))
                    {
                        if (int.TryParse(search, out int searchYear))
                            query = "SELECT * FROM (" + query + ") AS Years WHERE year_value = @Search";
                        else
                            query = "SELECT * FROM (" + query + ") AS Years WHERE CAST(year_value AS NVARCHAR) LIKE @Search";
                    }

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    if (!string.IsNullOrEmpty(search))
                    {
                        if (int.TryParse(search, out _))
                            da.SelectCommand.Parameters.AddWithValue("@Search", search);
                        else
                            da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");
                    }

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvModels.DataSource = dt;
                    gvModels.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل سنوات الصنع: " + ex.Message, false); }
            }
        }

        protected void BtnAddModel_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtModelYear.Text) || !int.TryParse(txtModelYear.Text.Trim(), out int yearValue) || yearValue < 1950 || yearValue > 2100)
            {
                ShowMessage("الرجاء إدخال سنة صنع صحيحة", false);
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM car_model WHERE car_year = @Year";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@Year", yearValue);
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0)
                    {
                        ShowMessage("هذه السنة موجودة بالفعل", false);
                        return;
                    }

                    string query = @"INSERT INTO car_model (model, brand, car_year, is_active) VALUES (@Model, @Brand, @Year, 1)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Model", "سنة " + yearValue);
                    cmd.Parameters.AddWithValue("@Brand", "عام");
                    cmd.Parameters.AddWithValue("@Year", yearValue);
                    cmd.ExecuteNonQuery();

                    txtModelYear.Text = "";
                    LoadYears();
                    ShowMessage("تم إضافة سنة الصنع بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void TxtSearchModel_TextChanged(object sender, EventArgs e) => LoadYears();

        protected void GvModels_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                try
                {
                    int yearId = Convert.ToInt32(e.CommandArgument); // m_id, not the year
                    using (SqlConnection conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        string query = @"
                            DECLARE @Y INT = (SELECT car_year FROM car_model WHERE m_id = @Id);
                            IF @Y IS NOT NULL
                            BEGIN
                                DECLARE @New BIT = CASE WHEN EXISTS (SELECT 1 FROM car_model WHERE car_year = @Y AND is_active = 0) THEN 1 ELSE 0 END;
                                UPDATE car_model SET is_active = @New WHERE car_year = @Y;
                            END";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@Id", yearId);
                        cmd.ExecuteNonQuery();
                    }
                    LoadYears();
                    ShowMessage("تم تغيير الحالة", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void GvModels_RowEditing(object sender, GridViewEditEventArgs e) { gvModels.EditIndex = e.NewEditIndex; LoadYears(); }
        protected void GvModels_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvModels.EditIndex = -1; LoadYears(); }

        protected void GvModels_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int yearId = Convert.ToInt32(gvModels.DataKeys[e.RowIndex].Value); // m_id
            GridViewRow row = gvModels.Rows[e.RowIndex];
            TextBox txtEditYear = (TextBox)row.FindControl("txtEditYear");

            if (txtEditYear == null) { ShowMessage("حدث خطأ في تحديث البيانات", false); gvModels.EditIndex = -1; LoadYears(); return; }
            if (!int.TryParse(txtEditYear.Text.Trim(), out int newYear) || newYear < 1950 || newYear > 2100)
            { ShowMessage("الرجاء إدخال سنة صنع صحيحة", false); gvModels.EditIndex = -1; LoadYears(); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();

                    SqlCommand getCmd = new SqlCommand("SELECT car_year FROM car_model WHERE m_id = @Id", conn);
                    getCmd.Parameters.AddWithValue("@Id", yearId);
                    object o = getCmd.ExecuteScalar();
                    if (o == null || o == DBNull.Value) { ShowMessage("لم يتم العثور على السنة", false); gvModels.EditIndex = -1; LoadYears(); return; }
                    int oldYear = Convert.ToInt32(o);

                    SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM car_model WHERE car_year = @Year AND car_year <> @OldYear", conn);
                    checkCmd.Parameters.AddWithValue("@Year", newYear);
                    checkCmd.Parameters.AddWithValue("@OldYear", oldYear);
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0) { ShowMessage("هذه السنة موجودة بالفعل", false); gvModels.EditIndex = -1; LoadYears(); return; }

                    string query = @"UPDATE car_model 
                                     SET car_year = @NewYear,
                                         model = CASE WHEN model LIKE N'سنة %' THEN N'سنة ' + CAST(@NewYear AS NVARCHAR(10)) ELSE model END
                                     WHERE car_year = @OldYear";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@NewYear", newYear);
                    cmd.Parameters.AddWithValue("@OldYear", oldYear);
                    cmd.ExecuteNonQuery();

                    gvModels.EditIndex = -1;
                    LoadYears();
                    ShowMessage("تم تحديث سنة الصنع بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void GvModels_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvModels.PageIndex = e.NewPageIndex; LoadYears(); }

        #endregion

        #region Car Body Types

        private void LoadCarBodyTypes()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"SELECT ROW_NUMBER() OVER (ORDER BY body_name) AS RowNum, body_id, body_name, ISNULL(is_active, 1) as is_active FROM car_body_type";
                    string search = txtSearchCarBodyType.Text.Trim();
                    if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM car_body_type", "FROM car_body_type WHERE body_name LIKE @Search");
                    query += " ORDER BY body_name";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    if (dt.Columns.Contains("body_name")) dt.Columns["body_name"].ColumnName = "body_type_name";

                    gvCarBodyTypes.DataSource = dt;
                    gvCarBodyTypes.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل هياكل السيارات: " + ex.Message, false); }
            }
        }

        protected void BtnAddCarBodyType_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtCarBodyTypeName.Text)) { ShowMessage("الرجاء إدخال اسم هيكل السيارة", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM car_body_type WHERE body_name = @Name";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtCarBodyTypeName.Text.Trim());
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0) { ShowMessage("هذا الهيكل موجود بالفعل", false); return; }

                    string query = "INSERT INTO car_body_type (body_name, is_active) VALUES (@Name, 1)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtCarBodyTypeName.Text.Trim());
                    cmd.ExecuteNonQuery();

                    txtCarBodyTypeName.Text = "";
                    LoadCarBodyTypes();
                    ShowMessage("تم إضافة هيكل السيارة بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void TxtSearchCarBodyType_TextChanged(object sender, EventArgs e) => LoadCarBodyTypes();

        protected void GvCarBodyTypes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE car_body_type SET is_active = ISNULL(is_active, 1) ^ 1, updated_date = GETDATE() WHERE body_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadCarBodyTypes();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvCarBodyTypes_RowEditing(object sender, GridViewEditEventArgs e) { gvCarBodyTypes.EditIndex = e.NewEditIndex; LoadCarBodyTypes(); }
        protected void GvCarBodyTypes_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvCarBodyTypes.EditIndex = -1; LoadCarBodyTypes(); }

        protected void GvCarBodyTypes_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvCarBodyTypes.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvCarBodyTypes.Rows[e.RowIndex];
            TextBox txtEditCarBodyType = (TextBox)row.FindControl("txtEditCarBodyType");

            if (txtEditCarBodyType == null) { ShowMessage("حدث خطأ في تحديث البيانات", false); gvCarBodyTypes.EditIndex = -1; LoadCarBodyTypes(); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM car_body_type WHERE body_name = @Name AND body_id != @Id";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtEditCarBodyType.Text.Trim());
                    checkCmd.Parameters.AddWithValue("@Id", id);
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0) { ShowMessage("هذا الهيكل موجود بالفعل", false); gvCarBodyTypes.EditIndex = -1; LoadCarBodyTypes(); return; }

                    string query = "UPDATE car_body_type SET body_name = @Name, updated_date = GETDATE() WHERE body_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtEditCarBodyType.Text.Trim());
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();

                    gvCarBodyTypes.EditIndex = -1;
                    LoadCarBodyTypes();
                    ShowMessage("تم تحديث هيكل السيارة بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void GvCarBodyTypes_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvCarBodyTypes.PageIndex = e.NewPageIndex; LoadCarBodyTypes(); }

        #endregion

        #region Car Types

        private void LoadCarTypes()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT ROW_NUMBER() OVER (ORDER BY car_brand, car_type_name) AS RowNum, car_type_id, car_brand, car_type_name, CONCAT(car_brand, ' - ', car_type_name) as full_name, ISNULL(is_active, 1) as is_active 
                    FROM car_types";
                string search = txtSearchCarType.Text.Trim();
                if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM car_types", "FROM car_types WHERE car_brand LIKE @Search OR car_type_name LIKE @Search");
                query += " ORDER BY car_brand, car_type_name";

                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                DataTable dt = new DataTable();
                da.Fill(dt);
                gvCarTypes.DataSource = dt;
                gvCarTypes.DataBind();
            }
        }

        protected void BtnAddCarType_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtCarBrand.Text) || string.IsNullOrEmpty(txtCarTypeName.Text)) { ShowMessage("الرجاء إدخال جميع البيانات", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "INSERT INTO car_types (car_brand, car_type_name, is_active) VALUES (@Brand, @Name, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Brand", txtCarBrand.Text.Trim());
                cmd.Parameters.AddWithValue("@Name", txtCarTypeName.Text.Trim());
                cmd.ExecuteNonQuery();

                txtCarBrand.Text = "";
                txtCarTypeName.Text = "";
                LoadCarTypes();
                ShowMessage("تم الإضافة بنجاح", true);
            }
        }

        protected void TxtSearchCarType_TextChanged(object sender, EventArgs e) => LoadCarTypes();

        protected void GvCarTypes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE car_types SET is_active = ISNULL(is_active, 1) ^ 1 WHERE car_type_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadCarTypes();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvCarTypes_RowEditing(object sender, GridViewEditEventArgs e) { gvCarTypes.EditIndex = e.NewEditIndex; LoadCarTypes(); }
        protected void GvCarTypes_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvCarTypes.EditIndex = -1; LoadCarTypes(); }

        protected void GvCarTypes_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvCarTypes.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvCarTypes.Rows[e.RowIndex];
            TextBox txtEditBrand = (TextBox)row.FindControl("txtEditBrand");
            TextBox txtEditName = (TextBox)row.FindControl("txtEditName");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE car_types SET car_brand = @Brand, car_type_name = @Name WHERE car_type_id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Brand", txtEditBrand.Text.Trim());
                cmd.Parameters.AddWithValue("@Name", txtEditName.Text.Trim());
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvCarTypes.EditIndex = -1;
            LoadCarTypes();
            ShowMessage("تم التحديث بنجاح", true);
        }

        protected void GvCarTypes_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvCarTypes.PageIndex = e.NewPageIndex; LoadCarTypes(); }

        #endregion

        #region Status

        private void LoadStatuses()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"SELECT ROW_NUMBER() OVER (ORDER BY status) AS RowNum, s_id, status, ISNULL(is_active, 1) as is_active FROM car_status";
                string search = txtSearchStatus.Text.Trim();
                if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM car_status", "FROM car_status WHERE status LIKE @Search");
                query += " ORDER BY status";

                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                DataTable dt = new DataTable();
                da.Fill(dt);
                gvStatus.DataSource = dt;
                gvStatus.DataBind();
            }
        }

        protected void BtnAddStatus_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtStatusName.Text)) { ShowMessage("الرجاء إدخال حالة السيارة", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "INSERT INTO car_status (status, is_active) VALUES (@Status, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Status", txtStatusName.Text.Trim());
                cmd.ExecuteNonQuery();

                txtStatusName.Text = "";
                LoadStatuses();
                ShowMessage("تم الإضافة بنجاح", true);
            }
        }

        protected void TxtSearchStatus_TextChanged(object sender, EventArgs e) => LoadStatuses();

        protected void GvStatus_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE car_status SET is_active = ISNULL(is_active, 1) ^ 1 WHERE s_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadStatuses();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvStatus_RowEditing(object sender, GridViewEditEventArgs e) { gvStatus.EditIndex = e.NewEditIndex; LoadStatuses(); }
        protected void GvStatus_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvStatus.EditIndex = -1; LoadStatuses(); }

        protected void GvStatus_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvStatus.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvStatus.Rows[e.RowIndex];
            TextBox txtEditStatus = (TextBox)row.FindControl("txtEditStatus");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE car_status SET status = @Status WHERE s_id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Status", txtEditStatus.Text.Trim());
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvStatus.EditIndex = -1;
            LoadStatuses();
            ShowMessage("تم التحديث بنجاح", true);
        }

        protected void GvStatus_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvStatus.PageIndex = e.NewPageIndex; LoadStatuses(); }

        #endregion

        #region Traffic Units

        private void LoadTrafficUnits()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"SELECT ROW_NUMBER() OVER (ORDER BY name) AS RowNum, id_TF, name, ISNULL(is_active, 1) as is_active FROM traffic_unit";
                string search = txtSearchTrafficUnit.Text.Trim();
                if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM traffic_unit", "FROM traffic_unit WHERE name LIKE @Search");
                query += " ORDER BY name";

                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                DataTable dt = new DataTable();
                da.Fill(dt);
                gvTrafficUnits.DataSource = dt;
                gvTrafficUnits.DataBind();
            }
        }

        protected void BtnAddTrafficUnit_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtTrafficUnitName.Text)) { ShowMessage("الرجاء إدخال اسم وحدة المرور", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "INSERT INTO traffic_unit (name, is_active) VALUES (@Name, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", txtTrafficUnitName.Text.Trim());
                cmd.ExecuteNonQuery();

                txtTrafficUnitName.Text = "";
                LoadTrafficUnits();
                ShowMessage("تم الإضافة بنجاح", true);
            }
        }

        protected void TxtSearchTrafficUnit_TextChanged(object sender, EventArgs e) => LoadTrafficUnits();

        protected void GvTrafficUnits_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE traffic_unit SET is_active = ISNULL(is_active, 1) ^ 1 WHERE id_TF = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadTrafficUnits();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvTrafficUnits_RowEditing(object sender, GridViewEditEventArgs e) { gvTrafficUnits.EditIndex = e.NewEditIndex; LoadTrafficUnits(); }
        protected void GvTrafficUnits_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvTrafficUnits.EditIndex = -1; LoadTrafficUnits(); }

        protected void GvTrafficUnits_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvTrafficUnits.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvTrafficUnits.Rows[e.RowIndex];
            TextBox txtEditTrafficUnit = (TextBox)row.FindControl("txtEditTrafficUnit");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE traffic_unit SET name = @Name WHERE id_TF = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", txtEditTrafficUnit.Text.Trim());
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvTrafficUnits.EditIndex = -1;
            LoadTrafficUnits();
            ShowMessage("تم التحديث بنجاح", true);
        }

        protected void GvTrafficUnits_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvTrafficUnits.PageIndex = e.NewPageIndex; LoadTrafficUnits(); }

        #endregion

        #region Fuel Types

        private void LoadFuelTypes()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"SELECT ROW_NUMBER() OVER (ORDER BY type) AS RowNum, fuel_id, type, ISNULL(is_active, 1) as is_active FROM fuel_type";
                string search = txtSearchFuelType.Text.Trim();
                if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM fuel_type", "FROM fuel_type WHERE type LIKE @Search");
                query += " ORDER BY type";

                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                DataTable dt = new DataTable();
                da.Fill(dt);
                gvFuelTypes.DataSource = dt;
                gvFuelTypes.DataBind();
            }
        }

        protected void BtnAddFuelType_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtFuelTypeName.Text)) { ShowMessage("الرجاء إدخال نوع الوقود", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "INSERT INTO fuel_type (type, is_active) VALUES (@Type, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Type", txtFuelTypeName.Text.Trim());
                cmd.ExecuteNonQuery();

                txtFuelTypeName.Text = "";
                LoadFuelTypes();
                LoadFuelLiquidPrices();
                LoadGasPrices();
                ShowMessage("تم الإضافة بنجاح", true);
            }
        }

        protected void TxtSearchFuelType_TextChanged(object sender, EventArgs e) => LoadFuelTypes();

        protected void GvFuelTypes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE fuel_type SET is_active = ISNULL(is_active, 1) ^ 1 WHERE fuel_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadFuelTypes();
                LoadFuelLiquidPrices();
                LoadGasPrices();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvFuelTypes_RowEditing(object sender, GridViewEditEventArgs e) { gvFuelTypes.EditIndex = e.NewEditIndex; LoadFuelTypes(); }
        protected void GvFuelTypes_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvFuelTypes.EditIndex = -1; LoadFuelTypes(); }

        protected void GvFuelTypes_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvFuelTypes.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvFuelTypes.Rows[e.RowIndex];
            TextBox txtEditFuelType = (TextBox)row.FindControl("txtEditFuelType");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE fuel_type SET type = @Type WHERE fuel_id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Type", txtEditFuelType.Text.Trim());
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvFuelTypes.EditIndex = -1;
            LoadFuelTypes();
            LoadFuelLiquidPrices();
            LoadGasPrices();
            ShowMessage("تم التحديث بنجاح", true);
        }

        protected void GvFuelTypes_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvFuelTypes.PageIndex = e.NewPageIndex; LoadFuelTypes(); }

        #endregion

        #region Fuel Prices Management

        private void LoadFuelLiquidPrices()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                        SELECT ROW_NUMBER() OVER (ORDER BY ft.type) AS RowNum, ft.fuel_id as fuel_type_id, ft.type as fuel_type_name, ISNULL(fp.price_per_liter, 0) as price_per_liter,
                        CASE WHEN fp.price_id IS NOT NULL THEN 1 ELSE 0 END as has_price
                        FROM fuel_type ft LEFT JOIN fuel_prices fp ON ft.fuel_id = fp.fuel_type_id AND fp.is_active = 1
                        WHERE ft.is_active = 1 AND ft.type NOT LIKE N'%غاز%' ORDER BY ft.type";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvFuelLiquidPrices.DataSource = dt;
                    gvFuelLiquidPrices.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل أسعار الوقود السائل: " + ex.Message, false); }
            }
        }

        private void LoadGasPrices()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                        SELECT ROW_NUMBER() OVER (ORDER BY ft.type) AS RowNum, ft.fuel_id as fuel_type_id, ft.type as fuel_type_name, ISNULL(fp.price_per_cubic_meter, 0) as price_per_cubic_meter,
                        CASE WHEN fp.price_id IS NOT NULL THEN 1 ELSE 0 END as has_price
                        FROM fuel_type ft LEFT JOIN fuel_prices fp ON ft.fuel_id = fp.fuel_type_id AND fp.is_active = 1
                        WHERE ft.is_active = 1 AND ft.type LIKE N'%غاز%' ORDER BY ft.type";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvGasPrices.DataSource = dt;
                    gvGasPrices.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل أسعار الغاز الطبيعي: " + ex.Message, false); }
            }
        }

        private static bool TryParsePrice(string text, out decimal value)
        {
            // TextMode=Number always posts "." as the decimal separator, so parse with the invariant culture
            // (the server culture may use "," and silently turn 21.25 into 2125 or 0).
            return decimal.TryParse((text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        protected void GvFuelLiquidPrices_RowEditing(object sender, GridViewEditEventArgs e) { gvFuelLiquidPrices.EditIndex = e.NewEditIndex; LoadFuelLiquidPrices(); }
        protected void GvFuelLiquidPrices_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvFuelLiquidPrices.EditIndex = -1; LoadFuelLiquidPrices(); }

        protected void GvFuelLiquidPrices_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            try
            {
                int fuelTypeId = Convert.ToInt32(gvFuelLiquidPrices.DataKeys[e.RowIndex].Value);
                GridViewRow row = gvFuelLiquidPrices.Rows[e.RowIndex];
                TextBox txtPricePerLiter = (TextBox)row.FindControl("txtEditPricePerLiter");

                if (txtPricePerLiter == null || !TryParsePrice(txtPricePerLiter.Text, out decimal pricePerLiter) || pricePerLiter < 0)
                {
                    ShowMessage("الرجاء إدخال سعر صحيح", false);
                    return;
                }

                UpdateFuelPrice(fuelTypeId, pricePerLiter, null);

                gvFuelLiquidPrices.EditIndex = -1;
                LoadFuelLiquidPrices();
                ShowMessage("تم تحديث سعر الوقود السائل بنجاح", true);
            }
            catch (Exception ex) { ShowMessage("خطأ في تحديث السعر: " + ex.Message, false); }
        }

        protected void GvFuelLiquidPrices_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvFuelLiquidPrices.PageIndex = e.NewPageIndex; LoadFuelLiquidPrices(); }
        protected void GvFuelLiquidPrices_RowCommand(object sender, GridViewCommandEventArgs e) { }

        protected void GvGasPrices_RowEditing(object sender, GridViewEditEventArgs e) { gvGasPrices.EditIndex = e.NewEditIndex; LoadGasPrices(); }
        protected void GvGasPrices_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvGasPrices.EditIndex = -1; LoadGasPrices(); }

        protected void GvGasPrices_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            try
            {
                int fuelTypeId = Convert.ToInt32(gvGasPrices.DataKeys[e.RowIndex].Value);
                GridViewRow row = gvGasPrices.Rows[e.RowIndex];
                TextBox txtPricePerCubic = (TextBox)row.FindControl("txtEditPricePerCubic");

                if (txtPricePerCubic == null || !TryParsePrice(txtPricePerCubic.Text, out decimal pricePerCubic) || pricePerCubic < 0)
                {
                    ShowMessage("الرجاء إدخال سعر صحيح", false);
                    return;
                }

                UpdateFuelPrice(fuelTypeId, null, pricePerCubic);

                gvGasPrices.EditIndex = -1;
                LoadGasPrices();
                ShowMessage("تم تحديث سعر الغاز الطبيعي بنجاح", true);
            }
            catch (Exception ex) { ShowMessage("خطأ في تحديث السعر: " + ex.Message, false); }
        }

        protected void GvGasPrices_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvGasPrices.PageIndex = e.NewPageIndex; LoadGasPrices(); }
        protected void GvGasPrices_RowCommand(object sender, GridViewCommandEventArgs e) { }

        private void UpdateFuelPrice(int fuelTypeId, decimal? pricePerLiter, decimal? pricePerCubic)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string checkQuery = "SELECT COUNT(*) FROM fuel_prices WHERE fuel_type_id = @fuelTypeId AND is_active = 1";
                SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                checkCmd.Parameters.AddWithValue("@fuelTypeId", fuelTypeId);
                int exists = (int)checkCmd.ExecuteScalar();

                if (exists > 0)
                {
                    // FIX: fuel_prices has NO updated_date column, the old query failed with "Invalid column name"
                    var sets = new List<string>();
                    if (pricePerLiter.HasValue) sets.Add("price_per_liter = @pricePerLiter");
                    if (pricePerCubic.HasValue) sets.Add("price_per_cubic_meter = @pricePerCubic");
                    if (sets.Count == 0) return;

                    string updateQuery = "UPDATE fuel_prices SET " + string.Join(", ", sets) + " WHERE fuel_type_id = @fuelTypeId AND is_active = 1";

                    SqlCommand updateCmd = new SqlCommand(updateQuery, conn);
                    if (pricePerLiter.HasValue) updateCmd.Parameters.AddWithValue("@pricePerLiter", pricePerLiter.Value);
                    if (pricePerCubic.HasValue) updateCmd.Parameters.AddWithValue("@pricePerCubic", pricePerCubic.Value);
                    updateCmd.Parameters.AddWithValue("@fuelTypeId", fuelTypeId);
                    updateCmd.ExecuteNonQuery();
                }
                else
                {
                    string insertQuery = @"INSERT INTO fuel_prices (fuel_type_id, price_per_liter, price_per_cubic_meter, is_active, created_date) VALUES (@fuelTypeId, @pricePerLiter, @pricePerCubic, 1, GETDATE())";
                    SqlCommand insertCmd = new SqlCommand(insertQuery, conn);
                    insertCmd.Parameters.AddWithValue("@fuelTypeId", fuelTypeId);
                    insertCmd.Parameters.AddWithValue("@pricePerLiter", pricePerLiter ?? 0);
                    insertCmd.Parameters.AddWithValue("@pricePerCubic", pricePerCubic ?? 0);
                    insertCmd.ExecuteNonQuery();
                }
            }
        }

        #endregion

        #region License Types

        private void LoadLicenseTypes()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"SELECT ROW_NUMBER() OVER (ORDER BY type) AS RowNum, id_LT, type, ISNULL(is_active, 1) as is_active FROM v_license_type";
                string search = txtSearchLicenseType.Text.Trim();
                if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM v_license_type", "FROM v_license_type WHERE type LIKE @Search");
                query += " ORDER BY type";

                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                DataTable dt = new DataTable();
                da.Fill(dt);
                gvLicenseTypes.DataSource = dt;
                gvLicenseTypes.DataBind();
            }
        }

        protected void BtnAddLicenseType_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtLicenseTypeName.Text)) { ShowMessage("الرجاء إدخال نوع الترخيص", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "INSERT INTO v_license_type (type, is_active) VALUES (@Type, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Type", txtLicenseTypeName.Text.Trim());
                cmd.ExecuteNonQuery();

                txtLicenseTypeName.Text = "";
                LoadLicenseTypes();
                ShowMessage("تم الإضافة بنجاح", true);
            }
        }

        protected void TxtSearchLicenseType_TextChanged(object sender, EventArgs e) => LoadLicenseTypes();

        protected void GvLicenseTypes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE v_license_type SET is_active = ISNULL(is_active, 1) ^ 1 WHERE id_LT = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadLicenseTypes();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvLicenseTypes_RowEditing(object sender, GridViewEditEventArgs e) { gvLicenseTypes.EditIndex = e.NewEditIndex; LoadLicenseTypes(); }
        protected void GvLicenseTypes_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvLicenseTypes.EditIndex = -1; LoadLicenseTypes(); }

        protected void GvLicenseTypes_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvLicenseTypes.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvLicenseTypes.Rows[e.RowIndex];
            TextBox txtEditLicenseType = (TextBox)row.FindControl("txtEditLicenseType");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE v_license_type SET type = @Type WHERE id_LT = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Type", txtEditLicenseType.Text.Trim());
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvLicenseTypes.EditIndex = -1;
            LoadLicenseTypes();
            ShowMessage("تم التحديث بنجاح", true);
        }

        protected void GvLicenseTypes_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvLicenseTypes.PageIndex = e.NewPageIndex; LoadLicenseTypes(); }

        #endregion

        #region Insurance Companies

        // FIX: table insurance_companies has only (id, company_name, is_active).
        // The old code wrote created_date / updated_date which do not exist, so Add / Toggle / Edit all failed.

        private void LoadInsuranceCompanies()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"SELECT ROW_NUMBER() OVER (ORDER BY company_name) AS RowNum, id, company_name, ISNULL(is_active, 1) as is_active FROM insurance_companies";
                    string search = txtSearchInsuranceCompany.Text.Trim();
                    if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM insurance_companies", "FROM insurance_companies WHERE company_name LIKE @Search");
                    query += " ORDER BY company_name";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvInsuranceCompanies.DataSource = dt;
                    gvInsuranceCompanies.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل البيانات: " + ex.Message, false); }
            }
        }

        protected void BtnAddInsuranceCompany_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtInsuranceCompanyName.Text)) { ShowMessage("الرجاء إدخال اسم شركة التأمين", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM insurance_companies WHERE company_name = @Name";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtInsuranceCompanyName.Text.Trim());
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0) { ShowMessage("اسم الشركة موجود بالفعل", false); return; }

                    string query = "INSERT INTO insurance_companies (company_name, is_active) VALUES (@Name, 1)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtInsuranceCompanyName.Text.Trim());
                    cmd.ExecuteNonQuery();

                    txtInsuranceCompanyName.Text = "";
                    LoadInsuranceCompanies();
                    ShowMessage("تم إضافة شركة التأمين بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void TxtSearchInsuranceCompany_TextChanged(object sender, EventArgs e) => LoadInsuranceCompanies();

        protected void GvInsuranceCompanies_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                try
                {
                    int id = Convert.ToInt32(e.CommandArgument);
                    using (SqlConnection conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        string query = "UPDATE insurance_companies SET is_active = ISNULL(is_active, 1) ^ 1 WHERE id = @Id";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    LoadInsuranceCompanies();
                    ShowMessage("تم تغيير الحالة", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void GvInsuranceCompanies_RowEditing(object sender, GridViewEditEventArgs e) { gvInsuranceCompanies.EditIndex = e.NewEditIndex; LoadInsuranceCompanies(); }
        protected void GvInsuranceCompanies_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvInsuranceCompanies.EditIndex = -1; LoadInsuranceCompanies(); }

        protected void GvInsuranceCompanies_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvInsuranceCompanies.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvInsuranceCompanies.Rows[e.RowIndex];
            TextBox txtEditCompanyName = (TextBox)row.FindControl("txtEditCompanyName");

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM insurance_companies WHERE company_name = @Name AND id <> @Id", conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtEditCompanyName.Text.Trim());
                    checkCmd.Parameters.AddWithValue("@Id", id);
                    if ((int)checkCmd.ExecuteScalar() > 0)
                    {
                        ShowMessage("اسم الشركة موجود بالفعل", false);
                        gvInsuranceCompanies.EditIndex = -1;
                        LoadInsuranceCompanies();
                        return;
                    }

                    string query = "UPDATE insurance_companies SET company_name = @Name WHERE id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtEditCompanyName.Text.Trim());
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }

                gvInsuranceCompanies.EditIndex = -1;
                LoadInsuranceCompanies();
                ShowMessage("تم تحديث الشركة بنجاح", true);
            }
            catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
        }

        protected void GvInsuranceCompanies_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvInsuranceCompanies.PageIndex = e.NewPageIndex; LoadInsuranceCompanies(); }

        #endregion

        #region Violation Types

        // FIX: real columns are violation_type_id / violation_type_name (not id / type_name).
        // The list silently stayed empty (empty catch) and Add / Toggle / Edit all failed.
        // We alias them to id / type_name so the .aspx markup does not need to change.

        private void LoadViolationTypes()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"SELECT ROW_NUMBER() OVER (ORDER BY violation_type_name) AS RowNum, 
                                            violation_type_id AS id, 
                                            violation_type_name AS type_name, 
                                            ISNULL(is_active, 1) AS is_active 
                                     FROM violation_types";
                    string search = txtSearchViolationType.Text.Trim();
                    if (!string.IsNullOrEmpty(search)) query += " WHERE violation_type_name LIKE @Search";
                    query += " ORDER BY violation_type_name";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvViolationTypes.DataSource = dt;
                    gvViolationTypes.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل أنواع المخالفات: " + ex.Message, false); }
            }
        }

        protected void BtnAddViolationType_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtViolationTypeName.Text.Trim())) { ShowMessage("الرجاء إدخال نوع المخالفة", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();

                    SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM violation_types WHERE violation_type_name = @Name", conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtViolationTypeName.Text.Trim());
                    if ((int)checkCmd.ExecuteScalar() > 0) { ShowMessage("نوع المخالفة موجود بالفعل", false); return; }

                    string query = "INSERT INTO violation_types (violation_type_name, is_active) VALUES (@Name, 1)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtViolationTypeName.Text.Trim());
                    cmd.ExecuteNonQuery();

                    txtViolationTypeName.Text = "";
                    LoadViolationTypes();
                    ShowMessage("تم إضافة نوع المخالفة بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void TxtSearchViolationType_TextChanged(object sender, EventArgs e) => LoadViolationTypes();

        protected void GvViolationTypes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                try
                {
                    int id = Convert.ToInt32(e.CommandArgument);
                    using (SqlConnection conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        string query = "UPDATE violation_types SET is_active = ISNULL(is_active, 1) ^ 1 WHERE violation_type_id = @Id";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    LoadViolationTypes();
                    ShowMessage("تم تغيير الحالة", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void GvViolationTypes_RowEditing(object sender, GridViewEditEventArgs e) { gvViolationTypes.EditIndex = e.NewEditIndex; LoadViolationTypes(); }
        protected void GvViolationTypes_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvViolationTypes.EditIndex = -1; LoadViolationTypes(); }

        protected void GvViolationTypes_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvViolationTypes.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvViolationTypes.Rows[e.RowIndex];
            TextBox txtEditTypeName = (TextBox)row.FindControl("txtEditTypeName");

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM violation_types WHERE violation_type_name = @Name AND violation_type_id <> @Id", conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtEditTypeName.Text.Trim());
                    checkCmd.Parameters.AddWithValue("@Id", id);
                    if ((int)checkCmd.ExecuteScalar() > 0)
                    {
                        ShowMessage("نوع المخالفة موجود بالفعل", false);
                        gvViolationTypes.EditIndex = -1;
                        LoadViolationTypes();
                        return;
                    }

                    string query = "UPDATE violation_types SET violation_type_name = @Name WHERE violation_type_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtEditTypeName.Text.Trim());
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }

                gvViolationTypes.EditIndex = -1;
                LoadViolationTypes();
                ShowMessage("تم تحديث نوع المخالفة بنجاح", true);
            }
            catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
        }

        protected void GvViolationTypes_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvViolationTypes.PageIndex = e.NewPageIndex; LoadViolationTypes(); }

        #endregion

        #region Cards Management

        // FIX: deleting a card that already has fuel_card_transactions / fuel_consumption rows threw an
        // unhandled FK error (547) and crashed the page. Now: try real delete, if the card is in use it is
        // deactivated instead (is_active = 0) and hidden from the list. Re-adding the same number re-activates it.

        private void LoadCardsRepeater()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = "SELECT card_id, card_number FROM fuel_cards WHERE is_active = 1 ORDER BY card_number";
                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    rptCards.DataSource = dt;
                    rptCards.DataBind();

                    pnlNoCards.Visible = dt.Rows.Count == 0;
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل الكروت: " + ex.Message, false); }
            }
        }

        protected void BtnAddCard_Click(object sender, EventArgs e)
        {
            string cardNum = txtNewCardNumber.Text.Trim();
            if (string.IsNullOrEmpty(cardNum)) { ShowMessage("الرجاء إدخال رقم الكارت", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();

                    SqlCommand checkCmd = new SqlCommand("SELECT TOP 1 card_id, is_active FROM fuel_cards WHERE card_number = @CardNum", conn);
                    checkCmd.Parameters.AddWithValue("@CardNum", cardNum);
                    int existingId = 0; bool existingActive = false;
                    using (SqlDataReader rd = checkCmd.ExecuteReader())
                    {
                        if (rd.Read()) { existingId = Convert.ToInt32(rd["card_id"]); existingActive = Convert.ToBoolean(rd["is_active"]); }
                    }

                    if (existingId > 0)
                    {
                        if (existingActive) { ShowMessage("هذا الكارت موجود بالفعل", false); return; }

                        SqlCommand reCmd = new SqlCommand("UPDATE fuel_cards SET is_active = 1 WHERE card_id = @Id", conn);
                        reCmd.Parameters.AddWithValue("@Id", existingId);
                        reCmd.ExecuteNonQuery();
                    }
                    else
                    {
                        SqlCommand cmd = new SqlCommand("INSERT INTO fuel_cards (card_number, liter_balance, cubic_balance, is_active) VALUES (@CardNum, 0, 0, 1)", conn);
                        cmd.Parameters.AddWithValue("@CardNum", cardNum);
                        cmd.ExecuteNonQuery();
                    }

                    txtNewCardNumber.Text = "";
                    LoadCardsRepeater();
                    ShowMessage("تم إضافة الكارت بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void RptCards_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "DeleteCard")
            {
                int cardId = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    try
                    {
                        conn.Open();
                        try
                        {
                            SqlCommand cmd = new SqlCommand("DELETE FROM fuel_cards WHERE card_id = @CardId", conn);
                            cmd.Parameters.AddWithValue("@CardId", cardId);
                            cmd.ExecuteNonQuery();
                            ShowMessage("تم حذف الكارت بنجاح", true);
                        }
                        catch (SqlException ex) when (ex.Number == 547)
                        {
                            SqlCommand soft = new SqlCommand("UPDATE fuel_cards SET is_active = 0 WHERE card_id = @CardId", conn);
                            soft.Parameters.AddWithValue("@CardId", cardId);
                            soft.ExecuteNonQuery();
                            ShowMessage("الكارت عليه عمليات سابقة فتم إيقافه وإخفاؤه بدل الحذف", true);
                        }
                    }
                    catch (Exception ex2) { ShowMessage("خطأ: " + ex2.Message, false); }
                }
                LoadCardsRepeater();
            }
        }

        #endregion

        #region Employee Management

        private bool IsEditMode { get { return (ViewState["EmpMode"] as string) == "edit"; } }

        private int EditingEmployeeId
        {
            get { return ViewState["EditEmpId"] == null ? 0 : (int)ViewState["EditEmpId"]; }
            set { ViewState["EditEmpId"] = value; }
        }

        // Switches the page between the "add" tab and the "edit" tab
        private void SetEmployeeMode(bool edit)
        {
            ViewState["EmpMode"] = edit ? "edit" : "add";

            btnTabAddEmp.CssClass = "emp-subtab-btn" + (edit ? "" : " active");
            btnTabEditEmp.CssClass = "emp-subtab-btn" + (edit ? " active" : "");

            pnlEditSearch.Visible = edit;

            bool loaded = edit && EditingEmployeeId > 0;
            pnlEmpForm.Visible = !edit || loaded;          // edit tab: form appears only after clicking تعديل
            btnAddEmployee.Visible = !edit;
            btnUpdateEmployee.Visible = loaded;
            btnCancelEmpEdit.Visible = loaded;
            lblEmpFormTitle.Text = edit ? "تعديل بيانات الموظف" : "إضافة موظف جديد";
        }

        protected void BtnTabAddEmp_Click(object sender, EventArgs e)
        {
            EditingEmployeeId = 0;
            ClearEmployeeForm();
            SetEmployeeMode(false);
        }

        protected void BtnTabEditEmp_Click(object sender, EventArgs e)
        {
            EditingEmployeeId = 0;
            ClearEmployeeForm();
            LoadEmployees();
            SetEmployeeMode(true);
        }

        // Shows ONLY the person found by national id (nothing is shown before a search)
        private void LoadEmployees()
        {
            string nid = ViewState["EmpSearchNid"] as string;
            if (string.IsNullOrEmpty(nid))
            {
                gvEmployees.Visible = false;
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                        SELECT employee_id, employee_name, national_id, email, is_active,
                            ISNULL(sector, '') AS sector,
                            ISNULL(central_admin, '') AS central_admin,
                            ISNULL(general_admin, '') AS general_admin,
                            ISNULL(job_status, '') AS job_status,
                            ISNULL(job_group, '') AS job_group,
                            ISNULL(job_level, '') AS job_level,
                            ISNULL(job_title, '') AS job_title
                        FROM employees
                        WHERE national_id = @nid";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@nid", nid);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    gvEmployees.Visible = true;
                    gvEmployees.DataSource = dt;
                    gvEmployees.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل الموظف: " + ex.Message, false); }
            }
        }

        protected void BtnSearchEmp_Click(object sender, EventArgs e)
        {
            string nid = txtSearchEmployee.Text.Trim();
            if (nid == "")
            {
                ShowMessage("الرجاء إدخال الرقم القومي للبحث", false);
                return;
            }
            ViewState["EmpSearchNid"] = nid;
            EditingEmployeeId = 0;
            ClearEmployeeForm();
            LoadEmployees();
            SetEmployeeMode(true);
        }

        protected void BtnResetEmp_Click(object sender, EventArgs e)
        {
            txtSearchEmployee.Text = "";
            ViewState["EmpSearchNid"] = null;
            EditingEmployeeId = 0;
            ClearEmployeeForm();
            LoadEmployees();
            SetEmployeeMode(true);
        }

        protected void GvEmployees_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;

            if (e.CommandName == "EditEmp")
            {
                LoadEmployeeIntoForm(id);
            }
            else if (e.CommandName == "ToggleStatus")
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand(
                        "UPDATE employees SET is_active = ISNULL(is_active, 1) ^ 1 WHERE employee_id = @Id", conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadEmployees();
                ShowMessage("تم تغيير حالة الموظف", true);
            }
        }

        // Loads the employee's saved data into the same fields used by the entry form
        private void LoadEmployeeIntoForm(int id)
        {
            try
            {
                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    SqlDataAdapter da = new SqlDataAdapter(@"
                        SELECT employee_name, national_id, ISNULL(phone_number,'') AS phone_number, ISNULL(email,'') AS email,
                               ISNULL(sector,'') AS sector, ISNULL(central_admin,'') AS central_admin, ISNULL(general_admin,'') AS general_admin,
                               ISNULL(job_status,'') AS job_status, ISNULL(job_group,'') AS job_group,
                               ISNULL(job_level,'') AS job_level, ISNULL(job_title,'') AS job_title
                        FROM employees WHERE employee_id = @Id", conn);
                    da.SelectCommand.Parameters.AddWithValue("@Id", id);
                    da.Fill(dt);
                }
                if (dt.Rows.Count == 0) { ShowMessage("الموظف غير موجود", false); return; }

                DataRow r = dt.Rows[0];
                string sector = Convert.ToString(r["sector"]);
                string central = Convert.ToString(r["central_admin"]);
                string general = Convert.ToString(r["general_admin"]);

                EditingEmployeeId = id;
                SetEmployeeMode(true);   // makes the form visible

                txtEmpName.Text = Convert.ToString(r["employee_name"]);
                txtEmpNationalId.Text = Convert.ToString(r["national_id"]);
                txtEmpPhone.Text = Convert.ToString(r["phone_number"]);
                txtEmpEmail.Text = Convert.ToString(r["email"]);

                FillEditDropDown(ddlSector,
                    "SELECT name FROM employee_lookups WHERE type = 'sector' AND ISNULL(is_active,1) = 1 ORDER BY id",
                    "name", sector);
                BindCentralAdmins(ddlCentralAdmin, sector, central);
                BindGeneralAdmins(ddlGeneralAdmin, central, sector, general);

                FillLookupDropDown(ddlJobGroup, "job_group", "job_group", Convert.ToString(r["job_group"]));
                FillLookupDropDown(ddlJobLevel, "job_level", "job_level", Convert.ToString(r["job_level"]));
                FillLookupDropDown(ddlJobTitle, "job_title", "job_title", Convert.ToString(r["job_title"]));
                FillJobStatus(Convert.ToString(r["job_status"]));
            }
            catch (Exception ex) { ShowMessage("خطأ في تحميل بيانات الموظف: " + ex.Message, false); }
        }

        protected void BtnAddEmployee_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtEmpName.Text.Trim()) || string.IsNullOrEmpty(txtEmpNationalId.Text.Trim()))
            {
                ShowMessage("الرجاء إدخال اسم الموظف والرقم القومي على الأقل.", false);
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand chk = new SqlCommand(
                            "SELECT COUNT(*) FROM employees WHERE national_id = @nid", conn, tx))
                        {
                            chk.Parameters.AddWithValue("@nid", txtEmpNationalId.Text.Trim());
                            if ((int)chk.ExecuteScalar() > 0)
                            {
                                tx.Rollback();
                                ShowMessage("الرقم القومي موجود بالفعل لموظف آخر", false);
                                return;
                            }
                        }

                        string query = @"
                            INSERT INTO employees 
                                (employee_name, national_id, phone_number, email, 
                                 sector, central_admin, general_admin, 
                                 job_status, job_group, job_level, job_title,
                                 is_active, created_date) 
                            VALUES 
                                (@Name, @NationalId, @Phone, @Email, 
                                 @Sector, @CentralAdmin, @GeneralAdmin, 
                                 @JobStatus, @JobGroup, @JobLevel, @JobTitle,
                                 1, GETDATE());";

                        using (SqlCommand cmd = new SqlCommand(query, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@Name", txtEmpName.Text.Trim());
                            cmd.Parameters.AddWithValue("@NationalId", txtEmpNationalId.Text.Trim());
                            cmd.Parameters.AddWithValue("@Phone", txtEmpPhone.Text.Trim());
                            cmd.Parameters.AddWithValue("@Email", txtEmpEmail.Text.Trim());
                            cmd.Parameters.AddWithValue("@Sector", NullIfEmpty(ddlSector.SelectedValue));
                            cmd.Parameters.AddWithValue("@CentralAdmin", NullIfEmpty(ddlCentralAdmin.SelectedValue));
                            cmd.Parameters.AddWithValue("@GeneralAdmin", NullIfEmpty(ddlGeneralAdmin.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobStatus", NullIfEmpty(ddlJobStatus.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobGroup", NullIfEmpty(ddlJobGroup.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobLevel", NullIfEmpty(ddlJobLevel.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobTitle", NullIfEmpty(ddlJobTitle.SelectedValue));
                            cmd.ExecuteNonQuery();
                        }

                        SyncOrg(conn, tx, ddlSector.SelectedValue, ddlCentralAdmin.SelectedValue, ddlGeneralAdmin.SelectedValue);
                        tx.Commit();
                        ShowMessage("تم إضافة الموظف بنجاح", true);
                        ClearEmployeeForm();
                    }
                    catch (Exception ex)
                    {
                        tx.Rollback();
                        ShowMessage("خطأ في حفظ الموظف: " + ex.Message, false);
                    }
                }
            }
        }

        protected void BtnUpdateEmployee_Click(object sender, EventArgs e)
        {
            int id = EditingEmployeeId;
            if (id <= 0) return;

            string name = txtEmpName.Text.Trim();
            string nationalId = txtEmpNationalId.Text.Trim();
            if (name == "" || nationalId == "")
            {
                ShowMessage("الرجاء إدخال اسم الموظف والرقم القومي على الأقل.", false);
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand chk = new SqlCommand(
                            "SELECT COUNT(*) FROM employees WHERE national_id = @nid AND employee_id <> @Id", conn, tx))
                        {
                            chk.Parameters.AddWithValue("@nid", nationalId);
                            chk.Parameters.AddWithValue("@Id", id);
                            if ((int)chk.ExecuteScalar() > 0)
                            {
                                tx.Rollback();
                                ShowMessage("الرقم القومي موجود بالفعل لموظف آخر", false);
                                return;
                            }
                        }

                        string query = @"
                            UPDATE employees SET
                                employee_name = @Name, national_id = @NationalId, phone_number = @Phone, email = @Email,
                                sector = @Sector, central_admin = @CentralAdmin, general_admin = @GeneralAdmin,
                                job_status = @JobStatus, job_group = @JobGroup, job_level = @JobLevel, job_title = @JobTitle
                            WHERE employee_id = @Id";

                        using (SqlCommand cmd = new SqlCommand(query, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@Name", name);
                            cmd.Parameters.AddWithValue("@NationalId", nationalId);
                            cmd.Parameters.AddWithValue("@Phone", txtEmpPhone.Text.Trim());
                            cmd.Parameters.AddWithValue("@Email", txtEmpEmail.Text.Trim());
                            cmd.Parameters.AddWithValue("@Sector", NullIfEmpty(ddlSector.SelectedValue));
                            cmd.Parameters.AddWithValue("@CentralAdmin", NullIfEmpty(ddlCentralAdmin.SelectedValue));
                            cmd.Parameters.AddWithValue("@GeneralAdmin", NullIfEmpty(ddlGeneralAdmin.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobStatus", NullIfEmpty(ddlJobStatus.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobGroup", NullIfEmpty(ddlJobGroup.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobLevel", NullIfEmpty(ddlJobLevel.SelectedValue));
                            cmd.Parameters.AddWithValue("@JobTitle", NullIfEmpty(ddlJobTitle.SelectedValue));
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }

                        SyncOrg(conn, tx, ddlSector.SelectedValue, ddlCentralAdmin.SelectedValue, ddlGeneralAdmin.SelectedValue);
                        tx.Commit();

                        // keep showing this person (national id may have changed)
                        ViewState["EmpSearchNid"] = nationalId;
                        txtSearchEmployee.Text = nationalId;
                        EditingEmployeeId = 0;
                        ClearEmployeeForm();
                        LoadEmployees();
                        SetEmployeeMode(true);
                        ShowMessage("تم تحديث بيانات الموظف بنجاح", true);
                    }
                    catch (Exception ex)
                    {
                        tx.Rollback();
                        ShowMessage("خطأ في التحديث: " + ex.Message, false);
                    }
                }
            }
        }

        protected void BtnCancelEmpEdit_Click(object sender, EventArgs e)
        {
            EditingEmployeeId = 0;
            ClearEmployeeForm();
            SetEmployeeMode(true);
        }

        private void ClearEmployeeForm()
        {
            txtEmpName.Text = ""; txtEmpNationalId.Text = ""; txtEmpPhone.Text = ""; txtEmpEmail.Text = "";
            LoadEmployeeLookups();   // resets every dropdown to its first item
        }

        private void LoadEmployeeLookups()
        {
            FillEditDropDown(ddlSector,
                "SELECT name FROM employee_lookups WHERE type = 'sector' AND ISNULL(is_active,1) = 1 ORDER BY id",
                "name", null);
            BindCentralAdmins(ddlCentralAdmin, null, null);
            BindGeneralAdmins(ddlGeneralAdmin, null, null, null);
            FillLookupDropDown(ddlJobGroup, "job_group", "job_group", null);
            FillLookupDropDown(ddlJobLevel, "job_level", "job_level", null);
            FillLookupDropDown(ddlJobTitle, "job_title", "job_title", null);
            FillJobStatus(null);
        }

        // الحالة الوظيفية: only two choices
        private void FillJobStatus(string current)
        {
            ddlJobStatus.Items.Clear();
            ddlJobStatus.Items.Add(new ListItem("------------", ""));
            ddlJobStatus.Items.Add(new ListItem("قائم", "قائم"));
            ddlJobStatus.Items.Add(new ListItem("غير قائم", "غير قائم"));

            current = (current ?? "").Trim();
            if (current != "" && ddlJobStatus.Items.FindByValue(current) != null)
                ddlJobStatus.SelectedValue = current;
        }

        private object NullIfEmpty(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "------------")
                return DBNull.Value;
            return value.Trim();
        }

        #endregion

        #region Excel Upload


        private string GetCellValue(DataRow row, int columnIndex)
        {
            if (columnIndex >= row.Table.Columns.Count) return "";
            object val = row[columnIndex];
            if (val == null || val == DBNull.Value) return "";
            return val.ToString().Trim();
        }

        private void EnsureLookup(SqlConnection conn, string sql, string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "------------") return;
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@v", value.Trim());
                cmd.ExecuteNonQuery();
            }
        }

        #endregion

        #region Employee Dropdown Helpers

        // Central admins: filtered by sector, or all when no sector is chosen
        private void BindCentralAdmins(DropDownList ddl, string sector, string current)
        {
            sector = (sector ?? "").Trim();
            if (sector == "")
                FillEditDropDown(ddl, @"
            SELECT name AS val FROM employee_lookups WHERE type = 'central_admin' AND ISNULL(is_active,1) = 1
            UNION
            SELECT central_admin FROM org_structure WHERE ISNULL(central_admin,'') <> ''
            ORDER BY val", "val", current);
            else
                FillEditDropDown(ddl, @"
            SELECT DISTINCT central_admin AS val FROM org_structure
            WHERE sector = @p AND ISNULL(central_admin,'') <> '' ORDER BY val", "val", current, sector);
        }

        // General admins: by central admin, else by sector, else all
        private void BindGeneralAdmins(DropDownList ddl, string centralAdmin, string sector, string current)
        {
            centralAdmin = (centralAdmin ?? "").Trim();
            sector = (sector ?? "").Trim();

            if (centralAdmin != "")
                FillEditDropDown(ddl, @"SELECT DISTINCT general_admin AS val FROM org_structure
            WHERE central_admin = @p AND ISNULL(general_admin,'') <> '' ORDER BY val", "val", current, centralAdmin);
            else if (sector != "")
                FillEditDropDown(ddl, @"SELECT DISTINCT general_admin AS val FROM org_structure
            WHERE sector = @p AND ISNULL(general_admin,'') <> '' ORDER BY val", "val", current, sector);
            else
                FillEditDropDown(ddl, @"SELECT DISTINCT general_admin AS val FROM org_structure
            WHERE ISNULL(general_admin,'') <> '' ORDER BY val", "val", current);
        }

        // Form events (cascading dropdowns)
        protected void ddlSector_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindCentralAdmins(ddlCentralAdmin, ddlSector.SelectedValue, null);
            BindGeneralAdmins(ddlGeneralAdmin, ddlCentralAdmin.SelectedValue, ddlSector.SelectedValue, null);
        }

        protected void ddlCentralAdmin_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindGeneralAdmins(ddlGeneralAdmin, ddlCentralAdmin.SelectedValue, ddlSector.SelectedValue, null);
        }

        // Keeps org_structure up to date when an employee is added, edited or imported
        private void SyncOrg(SqlConnection conn, SqlTransaction tx, string sector, string ca, string ga)
        {
            Func<string, string> clean = v => (string.IsNullOrWhiteSpace(v) || v.Trim() == "------------") ? null : v.Trim();
            sector = clean(sector); ca = clean(ca); ga = clean(ga);
            if (ca == null && ga == null) return;

            using (SqlCommand cmd = new SqlCommand(@"
        IF NOT EXISTS (SELECT 1 FROM org_structure
                       WHERE ISNULL(sector,'') = ISNULL(@s,'')
                         AND ISNULL(central_admin,'') = ISNULL(@c,'')
                         AND ISNULL(general_admin,'') = ISNULL(@g,''))
            INSERT INTO org_structure (sector, central_admin, general_admin) VALUES (@s, @c, @g)", conn, tx))
            {
                cmd.Parameters.AddWithValue("@s", (object)sector ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@c", (object)ca ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@g", (object)ga ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        // Fills a dropdown from a query and keeps the current value selected, even if it is not in the list
        private void FillEditDropDown(DropDownList ddl, string sql, string column, string current, string param = null)
        {
            if (ddl == null) return;
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem("------------", ""));

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    DataTable dt = new DataTable();
                    SqlDataAdapter da = new SqlDataAdapter(sql, conn);
                    if (param != null) da.SelectCommand.Parameters.AddWithValue("@p", param);
                    da.Fill(dt);
                    foreach (DataRow r in dt.Rows)
                    {
                        string v = Convert.ToString(r[column]).Trim();
                        if (v != "" && v != "------------" && ddl.Items.FindByValue(v) == null)
                            ddl.Items.Add(new ListItem(v, v));
                    }
                }
            }
            catch (Exception ex) { ShowMessage("خطأ في تحميل القائمة: " + ex.Message, false); }

            current = (current ?? "").Trim();
            if (current != "" && current != "------------")
            {
                if (ddl.Items.FindByValue(current) == null) ddl.Items.Add(new ListItem(current, current));
                ddl.SelectedValue = current;
            }
        }

        // Lookup list + any values already used in employees
        private void FillLookupDropDown(DropDownList ddl, string type, string empColumn, string current)
        {
            string sql = $@"
        SELECT name AS val FROM employee_lookups WHERE type = '{type}' AND ISNULL(is_active,1) = 1
        UNION
        SELECT {empColumn} FROM employees WHERE ISNULL({empColumn},'') <> ''
        ORDER BY val";
            FillEditDropDown(ddl, sql, "val", current);
        }

        #endregion

        #region Routes Management

        private void LoadRoutes()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                        SELECT ROW_NUMBER() OVER (ORDER BY route_name) AS RowNum, route_id, route_name, start_loc, end_loc, description, ISNULL(KM, 0) AS KM, ISNULL(is_active, 1) AS is_active
                        FROM routes";

                    string search = txtSearchLookupRoute.Text.Trim();
                    if (!string.IsNullOrEmpty(search))
                    {
                        query = query.Replace("FROM routes", "FROM routes WHERE route_name LIKE @Search OR start_loc LIKE @Search OR end_loc LIKE @Search OR description LIKE @Search");
                    }
                    query += " ORDER BY route_name";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    if (!string.IsNullOrEmpty(search))
                        da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    gvLookupRoutes.DataSource = dt;
                    gvLookupRoutes.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل الخطوط: " + ex.Message, false); }
            }
        }

        protected void BtnAddLookupRoute_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtLookupRouteName.Text.Trim()) || string.IsNullOrEmpty(txtLookupStartLoc.Text.Trim()) || string.IsNullOrEmpty(txtLookupEndLoc.Text.Trim()))
            {
                ShowMessage("الرجاء إدخال اسم الخط ونقطة البداية والنهاية", false);
                return;
            }

            decimal km = 0;
            if (!string.IsNullOrEmpty(txtLookupKM.Text.Trim())) TryParsePrice(txtLookupKM.Text, out km);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM routes WHERE route_name = @Name";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtLookupRouteName.Text.Trim());
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0) { ShowMessage("اسم الخط موجود بالفعل", false); return; }

                    string query = @"INSERT INTO routes (route_name, description, start_loc, end_loc, KM, is_active, created_by_page) VALUES (@Name, @Description, @StartLoc, @EndLoc, @KM, 1, @CreatedByPage)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtLookupRouteName.Text.Trim());
                    cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(txtLookupDescription.Text.Trim()) ? (object)DBNull.Value : txtLookupDescription.Text.Trim());
                    cmd.Parameters.AddWithValue("@StartLoc", txtLookupStartLoc.Text.Trim());
                    cmd.Parameters.AddWithValue("@EndLoc", txtLookupEndLoc.Text.Trim());
                    cmd.Parameters.AddWithValue("@KM", km);
                    cmd.Parameters.AddWithValue("@CreatedByPage", "lookup_management");
                    cmd.ExecuteNonQuery();

                    txtLookupRouteName.Text = ""; txtLookupStartLoc.Text = ""; txtLookupEndLoc.Text = ""; txtLookupDescription.Text = ""; txtLookupKM.Text = "";
                    LoadRoutes();
                    ShowMessage("تم إضافة الخط بنجاح", true);
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
            }
        }

        protected void TxtSearchLookupRoute_TextChanged(object sender, EventArgs e) => LoadRoutes();

        protected void GvLookupRoutes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    try
                    {
                        conn.Open();
                        string query = "UPDATE routes SET is_active = ISNULL(is_active, 1) ^ 1 WHERE route_id = @Id";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                        LoadRoutes();
                        ShowMessage("تم تغيير الحالة", true);
                    }
                    catch (Exception ex) { ShowMessage("خطأ: " + ex.Message, false); }
                }
            }
        }

        protected void GvLookupRoutes_RowEditing(object sender, GridViewEditEventArgs e)
        {
            gvLookupRoutes.EditIndex = e.NewEditIndex;
            LoadRoutes();
        }

        protected void GvLookupRoutes_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvLookupRoutes.EditIndex = -1;
            LoadRoutes();
        }

        protected void GvLookupRoutes_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            try
            {
                int id = Convert.ToInt32(gvLookupRoutes.DataKeys[e.RowIndex].Value);
                GridViewRow row = gvLookupRoutes.Rows[e.RowIndex];

                TextBox txtEditRouteName = (TextBox)row.FindControl("txtEditRouteName");
                TextBox txtEditStartLoc = (TextBox)row.FindControl("txtEditStartLoc");
                TextBox txtEditEndLoc = (TextBox)row.FindControl("txtEditEndLoc");
                TextBox txtEditDescription = (TextBox)row.FindControl("txtEditDescription");
                TextBox txtEditKM = (TextBox)row.FindControl("txtEditKM");

                if (txtEditRouteName == null || string.IsNullOrEmpty(txtEditRouteName.Text.Trim()))
                {
                    ShowMessage("اسم الخط مطلوب", false); gvLookupRoutes.EditIndex = -1; LoadRoutes(); return;
                }

                decimal km = 0;
                if (txtEditKM != null && !string.IsNullOrEmpty(txtEditKM.Text.Trim())) TryParsePrice(txtEditKM.Text, out km);

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM routes WHERE route_name = @Name AND route_id != @Id";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@Name", txtEditRouteName.Text.Trim());
                    checkCmd.Parameters.AddWithValue("@Id", id);
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0) { ShowMessage("اسم الخط موجود بالفعل", false); gvLookupRoutes.EditIndex = -1; LoadRoutes(); return; }

                    string query = @"UPDATE routes SET route_name = @Name, description = @Description, start_loc = @StartLoc, end_loc = @EndLoc, KM = @KM WHERE route_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", txtEditRouteName.Text.Trim());
                    cmd.Parameters.AddWithValue("@Description", (txtEditDescription == null || string.IsNullOrEmpty(txtEditDescription.Text.Trim())) ? (object)DBNull.Value : txtEditDescription.Text.Trim());
                    cmd.Parameters.AddWithValue("@StartLoc", txtEditStartLoc == null ? (object)DBNull.Value : txtEditStartLoc.Text.Trim());
                    cmd.Parameters.AddWithValue("@EndLoc", txtEditEndLoc == null ? (object)DBNull.Value : txtEditEndLoc.Text.Trim());
                    cmd.Parameters.AddWithValue("@KM", km);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }

                gvLookupRoutes.EditIndex = -1;
                LoadRoutes();
                ShowMessage("تم تحديث الخط بنجاح", true);
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ في تحديث الخط: " + ex.Message, false);
                gvLookupRoutes.EditIndex = -1;
                LoadRoutes();
            }
        }

        protected void GvLookupRoutes_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvLookupRoutes.PageIndex = e.NewPageIndex;
            LoadRoutes();
        }
        #region System Jobs (employee_positions) Management

        private void LoadSystemJobs()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                        SELECT ROW_NUMBER() OVER (ORDER BY position_name) AS RowNum,
                               id,
                               position_name,
                               ISNULL(is_active, 1) AS is_active
                        FROM employee_positions";

                    string search = (txtSearchSystemJob.Text ?? "").Trim();
                    if (!string.IsNullOrEmpty(search))
                        query += " WHERE position_name LIKE @Search";

                    query += " ORDER BY position_name";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    if (!string.IsNullOrEmpty(search))
                        da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    gvSystemJobs.DataSource = dt;
                    gvSystemJobs.DataBind();
                }
                catch (Exception ex)
                {
                    ShowMessage("خطأ في تحميل المهن: " + ex.Message, false);
                }
            }
        }

        protected void BtnAddSystemJob_Click(object sender, EventArgs e)
        {
            string name = (txtSystemJobName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                ShowMessage("الرجاء إدخال اسم المهنة", false);
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM employee_positions WHERE position_name = @Name";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Name", name);
                        if ((int)checkCmd.ExecuteScalar() > 0)
                        {
                            ShowMessage("هذه المهنة موجودة بالفعل", false);
                            return;
                        }
                    }

                    string query = "INSERT INTO employee_positions (position_name, is_active) VALUES (@Name, 1)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", name);
                        cmd.ExecuteNonQuery();
                    }

                    txtSystemJobName.Text = "";
                    LoadSystemJobs();
                    ShowMessage("تم إضافة المهنة بنجاح", true);
                }
                catch (Exception ex)
                {
                    ShowMessage("خطأ: " + ex.Message, false);
                }
            }
        }

        protected void TxtSearchSystemJob_TextChanged(object sender, EventArgs e) => LoadSystemJobs();

        protected void GvSystemJobs_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                try
                {
                    int id = Convert.ToInt32(e.CommandArgument);
                    using (SqlConnection conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        string query = "UPDATE employee_positions SET is_active = ISNULL(is_active, 1) ^ 1 WHERE id = @Id";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadSystemJobs();
                    ShowMessage("تم تغيير الحالة", true);
                }
                catch (Exception ex)
                {
                    ShowMessage("خطأ: " + ex.Message, false);
                }
            }
        }

        protected void GvSystemJobs_RowEditing(object sender, GridViewEditEventArgs e)
        {
            gvSystemJobs.EditIndex = e.NewEditIndex;
            LoadSystemJobs();
        }

        protected void GvSystemJobs_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvSystemJobs.EditIndex = -1;
            LoadSystemJobs();
        }

        protected void GvSystemJobs_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            try
            {
                int id = Convert.ToInt32(gvSystemJobs.DataKeys[e.RowIndex].Value);
                GridViewRow row = gvSystemJobs.Rows[e.RowIndex];
                TextBox txtEditSystemJob = (TextBox)row.FindControl("txtEditSystemJob");

                if (txtEditSystemJob == null)
                {
                    ShowMessage("حدث خطأ في تحديث البيانات", false);
                    gvSystemJobs.EditIndex = -1;
                    LoadSystemJobs();
                    return;
                }

                string newName = (txtEditSystemJob.Text ?? "").Trim();
                if (string.IsNullOrEmpty(newName))
                {
                    ShowMessage("الرجاء إدخال اسم المهنة", false);
                    gvSystemJobs.EditIndex = -1;
                    LoadSystemJobs();
                    return;
                }

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM employee_positions WHERE position_name = @Name AND id != @Id";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Name", newName);
                        checkCmd.Parameters.AddWithValue("@Id", id);
                        if ((int)checkCmd.ExecuteScalar() > 0)
                        {
                            ShowMessage("هذه المهنة موجودة بالفعل", false);
                            gvSystemJobs.EditIndex = -1;
                            LoadSystemJobs();
                            return;
                        }
                    }

                    string query = "UPDATE employee_positions SET position_name = @Name WHERE id = @Id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", newName);
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                }

                gvSystemJobs.EditIndex = -1;
                LoadSystemJobs();
                ShowMessage("تم تحديث المهنة بنجاح", true);
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ: " + ex.Message, false);
            }
        }

        protected void GvSystemJobs_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSystemJobs.PageIndex = e.NewPageIndex;
            LoadSystemJobs();
        }

        // Sub-tab switchers for the "مهن النظام" tab
        protected void BtnTabAddJob_Click(object sender, EventArgs e)
        {
            pnlJobAdd.Visible = true;
            pnlJobEdit.Visible = false;
            btnTabAddJob.CssClass = "emp-subtab-btn active";
            btnTabEditJob.CssClass = "emp-subtab-btn";
        }

        protected void BtnTabEditJob_Click(object sender, EventArgs e)
        {
            pnlJobAdd.Visible = false;
            pnlJobEdit.Visible = true;
            btnTabAddJob.CssClass = "emp-subtab-btn";
            btnTabEditJob.CssClass = "emp-subtab-btn active";
            LoadSystemJobs();
        }

        #endregion

        #endregion
    }
}