using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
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
                
                LoadEmployeePositions();
                LoadEmployeeCategories();
                LoadEmployees();
                PopulateEmployeeCategoriesCheckBoxes();
                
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
                            CAST(1 AS BIT) AS is_active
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
            if (string.IsNullOrEmpty(txtModelYear.Text) || !int.TryParse(txtModelYear.Text.Trim(), out int yearValue))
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
                int yearValue = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"UPDATE car_model SET is_active = CASE WHEN EXISTS (SELECT 1 FROM car_model WHERE car_year = @Year AND is_active = 0) THEN 1 ELSE 0 END WHERE car_year = @Year";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Year", yearValue);
                    cmd.ExecuteNonQuery();
                }
                LoadYears();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvModels_RowEditing(object sender, GridViewEditEventArgs e) { gvModels.EditIndex = e.NewEditIndex; LoadYears(); }
        protected void GvModels_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvModels.EditIndex = -1; LoadYears(); }

        protected void GvModels_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int oldYear = Convert.ToInt32(gvModels.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvModels.Rows[e.RowIndex];
            TextBox txtEditYear = (TextBox)row.FindControl("txtEditYear");

            if (txtEditYear == null) { ShowMessage("حدث خطأ في تحديث البيانات", false); gvModels.EditIndex = -1; LoadYears(); return; }
            if (!int.TryParse(txtEditYear.Text.Trim(), out int newYear)) { ShowMessage("الرجاء إدخال سنة صنع صحيحة", false); gvModels.EditIndex = -1; LoadYears(); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM car_model WHERE car_year = @Year AND car_year != @OldYear";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@Year", newYear);
                    checkCmd.Parameters.AddWithValue("@OldYear", oldYear);
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0) { ShowMessage("هذه السنة موجودة بالفعل", false); gvModels.EditIndex = -1; LoadYears(); return; }

                    string query = "UPDATE car_model SET car_year = @NewYear WHERE car_year = @OldYear";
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
                    string query = "UPDATE car_body_type SET is_active = ISNULL(is_active, 1) ^ 1 WHERE body_id = @Id";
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

                    string query = "UPDATE car_body_type SET body_name = @Name WHERE body_id = @Id";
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

        protected void GvFuelLiquidPrices_RowEditing(object sender, GridViewEditEventArgs e) { gvFuelLiquidPrices.EditIndex = e.NewEditIndex; LoadFuelLiquidPrices(); }
        protected void GvFuelLiquidPrices_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvFuelLiquidPrices.EditIndex = -1; LoadFuelLiquidPrices(); }

        protected void GvFuelLiquidPrices_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            try
            {
                int fuelTypeId = Convert.ToInt32(gvFuelLiquidPrices.DataKeys[e.RowIndex].Value);
                decimal pricePerLiter = 0;
                GridViewRow row = gvFuelLiquidPrices.Rows[e.RowIndex];
                TextBox txtPricePerLiter = (TextBox)row.FindControl("txtEditPricePerLiter");

                if (txtPricePerLiter != null && !string.IsNullOrEmpty(txtPricePerLiter.Text)) decimal.TryParse(txtPricePerLiter.Text, out pricePerLiter);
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
                decimal pricePerCubic = 0;
                GridViewRow row = gvGasPrices.Rows[e.RowIndex];
                TextBox txtPricePerCubic = (TextBox)row.FindControl("txtEditPricePerCubic");

                if (txtPricePerCubic != null && !string.IsNullOrEmpty(txtPricePerCubic.Text)) decimal.TryParse(txtPricePerCubic.Text, out pricePerCubic);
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
                    string updateQuery = "UPDATE fuel_prices SET updated_date = GETDATE()";
                    if (pricePerLiter.HasValue) updateQuery += ", price_per_liter = @pricePerLiter";
                    if (pricePerCubic.HasValue) updateQuery += ", price_per_cubic_meter = @pricePerCubic";
                    updateQuery += " WHERE fuel_type_id = @fuelTypeId AND is_active = 1";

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

                    string query = "INSERT INTO insurance_companies (company_name, is_active, created_date) VALUES (@Name, 1, GETDATE())";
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
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE insurance_companies SET is_active = ISNULL(is_active, 1) ^ 1, updated_date = GETDATE() WHERE id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadInsuranceCompanies();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvInsuranceCompanies_RowEditing(object sender, GridViewEditEventArgs e) { gvInsuranceCompanies.EditIndex = e.NewEditIndex; LoadInsuranceCompanies(); }
        protected void GvInsuranceCompanies_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvInsuranceCompanies.EditIndex = -1; LoadInsuranceCompanies(); }

        protected void GvInsuranceCompanies_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvInsuranceCompanies.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvInsuranceCompanies.Rows[e.RowIndex];
            TextBox txtEditCompanyName = (TextBox)row.FindControl("txtEditCompanyName");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE insurance_companies SET company_name = @Name, updated_date = GETDATE() WHERE id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", txtEditCompanyName.Text.Trim());
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvInsuranceCompanies.EditIndex = -1;
            LoadInsuranceCompanies();
            ShowMessage("تم تحديث الشركة بنجاح", true);
        }

        protected void GvInsuranceCompanies_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvInsuranceCompanies.PageIndex = e.NewPageIndex; LoadInsuranceCompanies(); }

        #endregion

        #region Violation Types

        private void LoadViolationTypes()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"SELECT ROW_NUMBER() OVER (ORDER BY type_name) AS RowNum, id, type_name, ISNULL(is_active, 1) as is_active FROM violation_types";
                    string search = txtSearchViolationType.Text.Trim();
                    if (!string.IsNullOrEmpty(search)) query = query.Replace("FROM violation_types", "FROM violation_types WHERE type_name LIKE @Search");
                    query += " ORDER BY type_name";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    if (!string.IsNullOrEmpty(search)) da.SelectCommand.Parameters.AddWithValue("@Search", "%" + search + "%");

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvViolationTypes.DataSource = dt;
                    gvViolationTypes.DataBind();
                }
                catch (Exception ex) { }
                   // ShowMessage("خطأ في تحميل أنواع المخالفات: " + ex.Message, false); }
            }
        }

        protected void BtnAddViolationType_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtViolationTypeName.Text)) { ShowMessage("الرجاء إدخال نوع المخالفة", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "INSERT INTO violation_types (type_name, is_active) VALUES (@Name, 1)";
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
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE violation_types SET is_active = ISNULL(is_active, 1) ^ 1 WHERE id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadViolationTypes();
                ShowMessage("تم تغيير الحالة", true);
            }
        }

        protected void GvViolationTypes_RowEditing(object sender, GridViewEditEventArgs e) { gvViolationTypes.EditIndex = e.NewEditIndex; LoadViolationTypes(); }
        protected void GvViolationTypes_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e) { gvViolationTypes.EditIndex = -1; LoadViolationTypes(); }

        protected void GvViolationTypes_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvViolationTypes.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvViolationTypes.Rows[e.RowIndex];
            TextBox txtEditTypeName = (TextBox)row.FindControl("txtEditTypeName");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE violation_types SET type_name = @Name WHERE id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", txtEditTypeName.Text.Trim());
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvViolationTypes.EditIndex = -1;
            LoadViolationTypes();
            ShowMessage("تم تحديث نوع المخالفة بنجاح", true);
        }

        protected void GvViolationTypes_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvViolationTypes.PageIndex = e.NewPageIndex; LoadViolationTypes(); }

        #endregion

        #region Cards Management

        private void LoadCardsRepeater()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                // CHANGED: 'cards' -> 'fuel_cards'
                string query = "SELECT card_id, card_number FROM fuel_cards ORDER BY card_number";
                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);

                rptCards.DataSource = dt;
                rptCards.DataBind();

                if (dt.Rows.Count == 0) { pnlNoCards.Visible = true; } else { pnlNoCards.Visible = false; }
            }
        }

        protected void BtnAddCard_Click(object sender, EventArgs e)
        {
            string cardNum = txtNewCardNumber.Text.Trim();
            if (string.IsNullOrEmpty(cardNum)) { ShowMessage("الرجاء إدخال رقم الكارت", false); return; }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // CHANGED: 'cards' -> 'fuel_cards'
                string checkQuery = "SELECT COUNT(*) FROM fuel_cards WHERE card_number = @CardNum";
                SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                checkCmd.Parameters.AddWithValue("@CardNum", cardNum);
                int exists = (int)checkCmd.ExecuteScalar();

                if (exists > 0) { ShowMessage("هذا الكارت موجود بالفعل", false); return; }

                // CHANGED: 'cards' -> 'fuel_cards'
                string query = "INSERT INTO fuel_cards (card_number) VALUES (@CardNum)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@CardNum", cardNum);
                cmd.ExecuteNonQuery();

                txtNewCardNumber.Text = "";
                LoadCardsRepeater();
                ShowMessage("تم إضافة الكارت بنجاح", true);
            }
        }

        protected void RptCards_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "DeleteCard")
            {
                int cardId = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // CHANGED: 'cards' -> 'fuel_cards'
                    string query = "DELETE FROM fuel_cards WHERE card_id = @CardId";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@CardId", cardId);
                    cmd.ExecuteNonQuery();
                }
                LoadCardsRepeater();
                ShowMessage("تم حذف الكارت بنجاح", true);
            }
        }

        #endregion

        #region Employee & Category Management
        protected void BtnSearchEmp_Click(object sender, EventArgs e)
        {
            LoadEmployees();
        }

        protected void BtnResetEmp_Click(object sender, EventArgs e)
        {
            txtSearchEmployee.Text = "";
            LoadEmployees();
        }

        private void PopulateEmployeeCategoriesCheckBoxes()
        {
            cblEmpCategories.Items.Clear();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = "SELECT id, category_name FROM employee_categories WHERE is_active = 1 ORDER BY category_name";
                SqlCommand cmd = new SqlCommand(query, conn);
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        cblEmpCategories.Items.Add(new ListItem(
                            reader["category_name"].ToString(), 
                            reader["id"].ToString()));
                    }
                }
            }
        }

        private void LoadEmployees()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                        SELECT 
                            ROW_NUMBER() OVER (ORDER BY employee_name) AS RowNum,
                            employee_id, employee_name, employee_position, national_id, phone_number, email, address, is_active
                        FROM employees 
                        WHERE 1=1";

                    string search = txtSearchEmployee.Text.Trim();
                    if (!string.IsNullOrEmpty(search))
                    {
                        query += " AND (employee_name LIKE @Search OR employee_position LIKE @Search OR phone_number LIKE @Search OR national_id LIKE @Search)";
                    }
                    query += " ORDER BY employee_name";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    if (!string.IsNullOrEmpty(search))
                        cmd.Parameters.AddWithValue("@Search", "%" + search + "%");

                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    gvEmployees.DataSource = dt;
                    gvEmployees.DataBind();
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل الموظفين: " + ex.Message, false); }
            }
        }

        protected string GetEmployeeCategories(object employeeId)
        {
            if (employeeId == null || employeeId == DBNull.Value) return "-";

            var catNames = new List<string>();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT c.category_name 
                    FROM employee_categories c
                    INNER JOIN employee_category_mapping m ON c.id = m.category_id
                    WHERE m.employee_id = @EmpId";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@EmpId", employeeId);
                conn.Open();
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        catNames.Add(rd["category_name"].ToString());
                    }
                }
            }
            return catNames.Count > 0 ? string.Join("<br/>", catNames) : "-";
        }

        protected void BtnSaveQuickPosition_Click(object sender, EventArgs e)
        {
            string newPos = txtQuickPositionName.Text.Trim();
            if (string.IsNullOrEmpty(newPos))
            {
                ShowMessage("الرجاء إدخال اسم الوظيفة", false);
                // Keep modal open by re-focusing
                ScriptManager.RegisterStartupScript(this, GetType(), "keepModal", "showPositionModal();", true);
                return;
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string checkQuery = "SELECT COUNT(*) FROM employee_positions WHERE position_name = @Name";
                SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                checkCmd.Parameters.AddWithValue("@Name", newPos);
                int exists = (int)checkCmd.ExecuteScalar();

                if (exists > 0)
                {
                    ShowMessage("هذه الوظيفة موجودة بالفعل", false);
                    ScriptManager.RegisterStartupScript(this, GetType(), "keepModal2", "showPositionModal();", true);
                    return;
                }

                string query = "INSERT INTO employee_positions (position_name, is_active) VALUES (@Name, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", newPos);
                cmd.ExecuteNonQuery();
            }

            txtQuickPositionName.Text = "";

            // Hide the modal
            ScriptManager.RegisterStartupScript(this, GetType(), "hideModal", "document.getElementById('positionModal').style.display='none';", true);

            // Reload positions in dropdown & grid
            LoadEmployeePositions();

            // Select the newly added position in the dropdown
            ListItem newItem = ddlEmpPosition.Items.FindByValue(newPos);
            if (newItem != null) newItem.Selected = true;

            ShowMessage("تم إضافة الوظيفة بنجاح", true);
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
                        string query = @"
                            INSERT INTO employees 
                                (employee_name, employee_position, national_id, phone_number, email, address, is_active, created_date) 
                            VALUES 
                                (@Name, @Position, @NationalId, @Phone, @Email, @Address, 1, GETDATE());
                            SELECT SCOPE_IDENTITY();";

                        SqlCommand cmd = new SqlCommand(query, conn, tx);
                        cmd.Parameters.AddWithValue("@Name", txtEmpName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Position", ddlEmpPosition.SelectedValue);
                        cmd.Parameters.AddWithValue("@NationalId", txtEmpNationalId.Text.Trim());
                        cmd.Parameters.AddWithValue("@Phone", txtEmpPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@Email", txtEmpEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@Address", txtEmpAddress.Text.Trim());

                        int newEmployeeId = Convert.ToInt32(cmd.ExecuteScalar());

                        foreach (ListItem item in cblEmpCategories.Items)
                        {
                            if (item.Selected)
                            {
                                string catQuery = "INSERT INTO employee_category_mapping (employee_id, category_id) VALUES (@EmpId, @CatId)";
                                SqlCommand catCmd = new SqlCommand(catQuery, conn, tx);
                                catCmd.Parameters.AddWithValue("@EmpId", newEmployeeId);
                                catCmd.Parameters.AddWithValue("@CatId", Convert.ToInt32(item.Value));
                                catCmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        ShowMessage("تم إضافة الموظف بنجاح", true);

                        txtEmpName.Text = ""; txtEmpNationalId.Text = ""; txtEmpPhone.Text = "";
                        txtEmpEmail.Text = ""; txtEmpAddress.Text = ""; ddlEmpPosition.SelectedIndex = 0;
                        foreach (ListItem item in cblEmpCategories.Items) item.Selected = false;

                        LoadEmployees();
                    }
                    catch (Exception ex)
                    {
                        tx.Rollback();
                        ShowMessage("خطأ في حفظ الموظف: " + ex.Message, false);
                    }
                }
            }
        }

        protected void TxtSearchEmployee_TextChanged(object sender, EventArgs e) => LoadEmployees();

        protected void GvEmployees_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE employees SET is_active = ISNULL(is_active, 1) ^ 1 WHERE employee_id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadEmployees();
                ShowMessage("تم تغيير حالة الموظف", true);
            }
        }

        protected void GvEmployees_RowEditing(object sender, GridViewEditEventArgs e)
        {
            gvEmployees.EditIndex = e.NewEditIndex;
            LoadEmployees();
        }

        protected void GvEmployees_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvEmployees.EditIndex = -1;
            LoadEmployees();
        }

        protected void GvEmployees_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow && (e.Row.RowState & DataControlRowState.Edit) > 0)
            {
                int empId = Convert.ToInt32(gvEmployees.DataKeys[e.Row.RowIndex].Value);

                DropDownList ddlPos = (DropDownList)e.Row.FindControl("ddlEditEmpPosition");
                if (ddlPos != null)
                {
                    ddlPos.DataSource = GetPositionsDataTable();
                    ddlPos.DataTextField = "position_name";
                    ddlPos.DataValueField = "position_name";
                    ddlPos.DataBind();
                    ddlPos.Items.Insert(0, new ListItem("-- اختر --", ""));
                    
                    string currentPos = DataBinder.Eval(e.Row.DataItem, "employee_position").ToString();
                    if (ddlPos.Items.FindByValue(currentPos) != null) ddlPos.SelectedValue = currentPos;
                }

                CheckBoxList cbl = (CheckBoxList)e.Row.FindControl("cblEditEmpCategories");
                if (cbl != null)
                {
                    cbl.DataSource = GetCategoriesDataTable();
                    cbl.DataTextField = "category_name";
                    cbl.DataValueField = "id";
                    cbl.DataBind();

                    var assignedCats = GetEmployeeCategoryIds(empId);
                    foreach (ListItem item in cbl.Items)
                    {
                        if (assignedCats.Contains(Convert.ToInt32(item.Value))) item.Selected = true;
                    }
                }
            }
        }

        protected void GvEmployees_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvEmployees.DataKeys[e.RowIndex].Value);
            GridViewRow row = gvEmployees.Rows[e.RowIndex];

            TextBox txtName = (TextBox)row.FindControl("txtEditEmpName");
            DropDownList ddlPos = (DropDownList)row.FindControl("ddlEditEmpPosition");
            TextBox txtNat = (TextBox)row.FindControl("txtEditEmpNationalId");
            TextBox txtPhone = (TextBox)row.FindControl("txtEditEmpPhone");
            TextBox txtAddress = (TextBox)row.FindControl("txtEditEmpAddress");
            CheckBoxList cblCats = (CheckBoxList)row.FindControl("cblEditEmpCategories");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        string query = @"
                            UPDATE employees 
                            SET employee_name = @Name, employee_position = @Position, national_id = @NationalId, 
                                phone_number = @Phone, address = @Address
                            WHERE employee_id = @Id";

                        SqlCommand cmd = new SqlCommand(query, conn, tx);
                        cmd.Parameters.AddWithValue("@Name", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Position", ddlPos.SelectedValue);
                        cmd.Parameters.AddWithValue("@NationalId", txtNat.Text.Trim());
                        cmd.Parameters.AddWithValue("@Phone", txtPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();

                        SqlCommand delCat = new SqlCommand("DELETE FROM employee_category_mapping WHERE employee_id = @Id", conn, tx);
                        delCat.Parameters.AddWithValue("@Id", id);
                        delCat.ExecuteNonQuery();

                        if (cblCats != null)
                        {
                            foreach (ListItem item in cblCats.Items)
                            {
                                if (item.Selected)
                                {
                                    string catQuery = "INSERT INTO employee_category_mapping (employee_id, category_id) VALUES (@EmpId, @CatId)";
                                    SqlCommand catCmd = new SqlCommand(catQuery, conn, tx);
                                    catCmd.Parameters.AddWithValue("@EmpId", id);
                                    catCmd.Parameters.AddWithValue("@CatId", Convert.ToInt32(item.Value));
                                    catCmd.ExecuteNonQuery();
                                }
                            }
                        }

                        tx.Commit();
                        gvEmployees.EditIndex = -1;
                        LoadEmployees();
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

        protected void GvEmployees_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvEmployees.PageIndex = e.NewPageIndex;
            LoadEmployees();
        }

        private List<int> GetEmployeeCategoryIds(int employeeId)
        {
            List<int> ids = new List<int>();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = "SELECT category_id FROM employee_category_mapping WHERE employee_id = @EmpId";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@EmpId", employeeId);
                conn.Open();
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) ids.Add(Convert.ToInt32(rd["category_id"]));
                }
            }
            return ids;
        }

        #endregion

        #region Categories Management (CRUD)

        private void LoadEmployeeCategories()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT ROW_NUMBER() OVER (ORDER BY category_name) AS RowNum, id, category_name, is_active
                    FROM employee_categories";
                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                gvCategories.DataSource = dt;
                gvCategories.DataBind();
            }
        }

        protected void BtnAddCategory_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtCategoryName.Text.Trim())) return;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "INSERT INTO employee_categories (category_name, is_active) VALUES (@Name, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", txtCategoryName.Text.Trim());
                cmd.ExecuteNonQuery();
            }

            txtCategoryName.Text = "";
            LoadEmployeeCategories();
            PopulateEmployeeCategoriesCheckBoxes();
            ShowMessage("تم إضافة الفئة بنجاح", true);
        }

        protected void GvCategories_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE employee_categories SET is_active = ISNULL(is_active, 1) ^ 1 WHERE id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadEmployeeCategories();
                PopulateEmployeeCategoriesCheckBoxes();
                ShowMessage("تم تغيير حالة الفئة", true);
            }
        }

        protected void GvCategories_RowEditing(object sender, GridViewEditEventArgs e)
        {
            gvCategories.EditIndex = e.NewEditIndex;
            LoadEmployeeCategories();
        }

        protected void GvCategories_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvCategories.EditIndex = -1;
            LoadEmployeeCategories();
        }

        protected void GvCategories_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvCategories.DataKeys[e.RowIndex].Value);
            string name = ((TextBox)gvCategories.Rows[e.RowIndex].FindControl("txtEditCategoryName")).Text.Trim();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE employee_categories SET category_name = @Name WHERE id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", name);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvCategories.EditIndex = -1;
            LoadEmployeeCategories();
            PopulateEmployeeCategoriesCheckBoxes();
            ShowMessage("تم تحديث الفئة بنجاح", true);
        }

        protected void GvCategories_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCategories.PageIndex = e.NewPageIndex;
            LoadEmployeeCategories();
        }

        #endregion

        #region Positions Management (CRUD)

        private DataTable GetPositionsDataTable()
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = "SELECT position_name FROM employee_positions WHERE is_active = 1 ORDER BY position_name";
                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                da.Fill(dt);
            }
            return dt;
        }

        private DataTable GetCategoriesDataTable()
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = "SELECT id, category_name FROM employee_categories WHERE is_active = 1 ORDER BY category_name";
                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                da.Fill(dt);
            }
            return dt;
        }

        private void LoadEmployeePositions()
        {
            ddlEmpPosition.Items.Clear();
            ddlEmpPosition.Items.Add(new ListItem("-- اختر الوظيفة --", ""));
            ddlEmpPosition.DataSource = GetPositionsDataTable();
            ddlEmpPosition.DataTextField = "position_name";
            ddlEmpPosition.DataValueField = "position_name";
            ddlEmpPosition.DataBind();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT ROW_NUMBER() OVER (ORDER BY position_name) AS RowNum, id, position_name, is_active
                    FROM employee_positions";
                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                gvPositions.DataSource = dt;
                gvPositions.DataBind();
            }
        }

        protected void BtnAddPosition_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtPositionName.Text.Trim())) return;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "INSERT INTO employee_positions (position_name, is_active) VALUES (@Name, 1)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", txtPositionName.Text.Trim());
                cmd.ExecuteNonQuery();
            }

            txtPositionName.Text = "";
            LoadEmployeePositions();
            ShowMessage("تم إضافة الوظيفة بنجاح", true);
        }

        protected void GvPositions_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ToggleStatus")
            {
                int id = Convert.ToInt32(e.CommandArgument);
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE employee_positions SET is_active = ISNULL(is_active, 1) ^ 1 WHERE id = @Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                LoadEmployeePositions();
                ShowMessage("تم تغيير حالة الوظيفة", true);
            }
        }

        protected void GvPositions_RowEditing(object sender, GridViewEditEventArgs e)
        {
            gvPositions.EditIndex = e.NewEditIndex;
            LoadEmployeePositions();
        }

        protected void GvPositions_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvPositions.EditIndex = -1;
            LoadEmployeePositions();
        }

        protected void GvPositions_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            int id = Convert.ToInt32(gvPositions.DataKeys[e.RowIndex].Value);
            string name = ((TextBox)gvPositions.Rows[e.RowIndex].FindControl("txtEditPositionName")).Text.Trim();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE employee_positions SET position_name = @Name WHERE id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", name);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }

            gvPositions.EditIndex = -1;
            LoadEmployeePositions();
            ShowMessage("تم تحديث الوظيفة بنجاح", true);
        }

        protected void GvPositions_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvPositions.PageIndex = e.NewPageIndex;
            LoadEmployeePositions();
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
            if (!string.IsNullOrEmpty(txtLookupKM.Text.Trim())) decimal.TryParse(txtLookupKM.Text.Trim(), out km);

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
                if (txtEditKM != null && !string.IsNullOrEmpty(txtEditKM.Text.Trim())) decimal.TryParse(txtEditKM.Text.Trim(), out km);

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

        #endregion
    }
}