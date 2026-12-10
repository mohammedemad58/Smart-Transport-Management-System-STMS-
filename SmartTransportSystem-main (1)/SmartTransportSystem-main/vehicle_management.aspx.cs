using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class vehicle_management : System.Web.UI.Page
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

        // ViewState-backed (plain fields are reset on every postback)
        private int _currentVehicleId
        {
            get { object o = ViewState["CurrentVehicleId"]; return o == null ? 0 : Convert.ToInt32(o); }
            set { ViewState["CurrentVehicleId"] = value; }
        }

        private int _currentCarNumberId
        {
            get { object o = ViewState["CurrentCarNumberId"]; return o == null ? 0 : Convert.ToInt32(o); }
            set { ViewState["CurrentCarNumberId"] = value; }
        }

        // Workspace (edit section) state
        private int _wsVehicleId
        {
            get { object o = ViewState["VehicleId"]; return o == null ? 0 : Convert.ToInt32(o); }
            set { ViewState["VehicleId"] = value; }
        }

        private int _wsCarNumberId
        {
            get { object o = ViewState["CarNumberId"]; return o == null ? 0 : Convert.ToInt32(o); }
            set { ViewState["CarNumberId"] = value; }
        }

        // Used by the <script> block in the .aspx
        protected string PartsJson
        {
            get
            {
                string s = ViewState["PartsData"] as string;
                if (s == null) { LoadPartsToViewState(); s = ViewState["PartsData"] as string; }
                return string.IsNullOrEmpty(s) ? "[]" : s;
            }
        }

        // Edit section state
        private int EditVehicleId
        {
            get { object o = ViewState["EditVehicleId"]; return o == null ? 0 : Convert.ToInt32(o); }
            set { ViewState["EditVehicleId"] = value; }
        }

        private int EditCarNumberId
        {
            get { object o = ViewState["EditCarNumberId"]; return o == null ? 0 : Convert.ToInt32(o); }
            set { ViewState["EditCarNumberId"] = value; }
        }

        // SQL expression: the plate shown in the driver's car dropdown
        private const string CarDisplaySql =
            "RTRIM(cn.letter1) + ' ' + ISNULL(RTRIM(cn.letter2), '') + " +
            "CASE WHEN cn.letter3 IS NOT NULL AND RTRIM(cn.letter3) <> '' THEN ' ' + RTRIM(cn.letter3) ELSE '' END + " +
            "' ' + RTRIM(cn.plate_numbers)";

        protected void Page_Load(object sender, EventArgs e)
        {
            bool isDriver = AuthHelper.IsRestrictedUser;

            WsEnsureInit();

            if (!IsPostBack)
            {
                LoadDropdowns();
                LoadAllYears();
                LoadEditDropdowns();
                SetTab(0);
            }
            else if (_wsVehicleId > 0)
            {
                ShowVehiclePanels(true);
            }

            // DRIVER: search only - no adding new cars, no editing
            if (isDriver)
            {
                btnTabEntry.Visible = false;
                btnTabEdit.Visible = false;
                SetTab(1);

                // DRIVER ONLY: choose the car from a dropdown (admin searches by chassis)
                colPlateSearch.Visible = false;
                colDriverCar.Visible = true;
                pnlSearchGrid.Visible = false;
                if (!IsPostBack)
                {
                    LoadDriverCars();
                }
            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (_wsVehicleId > 0 && pnlTabs.Visible) RefreshCounts();
        }

        private void SetTab(int index)
        {
            MainMultiView.ActiveViewIndex = index;
            btnTabEntry.CssClass = index == 0 ? "btn-tab active" : "btn-tab";
            btnTabSearch.CssClass = index == 1 ? "btn-tab active" : "btn-tab";
            btnTabEdit.CssClass = index == 2 ? "btn-tab active" : "btn-tab";
        }

        #region Driver cars (dropdown for a driver login only)

        /// <summary>
        /// Fills the dropdown with ONLY the cars of the logged-in driver:
        ///  - cars linked to him on the lines (routes.driver_id -> routes.car_id)
        ///  - cars on his own unfinished work orders
        /// Several cars: "-- اختر السيارة --" + the cars. One car: only that car.
        /// </summary>
        private void LoadDriverCars()
        {
            ddlDriverCar.Items.Clear();

            int? empId = AuthHelper.CurrentEmployeeId;
            if (!empId.HasValue)
            {
                ddlDriverCar.Items.Add(new ListItem("-- لا توجد سيارات --", ""));
                return;
            }

            try
            {
                string query = @"
                    SELECT DISTINCT x.car_number_id, x.car_display
                    FROM (
                        SELECT cn.car_number_id, " + CarDisplaySql + @" AS car_display
                        FROM routes r
                        INNER JOIN main_vehicle_details mvd ON r.car_id = mvd.v_id
                        INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                        WHERE r.driver_id = @EmpId
                          AND r.car_id IS NOT NULL
                          AND cn.is_active = 1

                        UNION ALL

                        SELECT cn.car_number_id, " + CarDisplaySql + @" AS car_display
                        FROM operation_command oc
                        INNER JOIN car_numbers cn ON oc.v_number = cn.car_number_id
                        WHERE oc.driver_name = @EmpId
                          AND oc.deleted = 0
                          AND ISNULL(oc.trip_status, 0) <> 2
                    ) x
                    ORDER BY x.car_display";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@EmpId", SqlDbType.Int).Value = empId.Value;
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }

                if (dt.Rows.Count == 0)
                {
                    ddlDriverCar.Items.Add(new ListItem("-- لا توجد سيارات لك --", ""));
                    return;
                }

                if (dt.Rows.Count > 1)
                    ddlDriverCar.Items.Add(new ListItem("-- اختر السيارة --", ""));

                foreach (DataRow row in dt.Rows)
                {
                    ddlDriverCar.Items.Add(new ListItem(row["car_display"].ToString().Trim(), row["car_number_id"].ToString()));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading driver cars: {ex.Message}");
                ddlDriverCar.Items.Clear();
                ddlDriverCar.Items.Add(new ListItem("-- لا توجد سيارات --", ""));
            }
        }

        // True when the car is linked to the logged-in driver on a line (routes)
        private bool DriverHasCarOnRoute(int carNumberId)
        {
            int? empId = AuthHelper.CurrentEmployeeId;
            if (!empId.HasValue) return false;

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT COUNT(*)
                    FROM routes r
                    INNER JOIN main_vehicle_details mvd ON r.car_id = mvd.v_id
                    WHERE r.driver_id = @EmpId AND mvd.v_num = @CarId", conn))
                {
                    cmd.Parameters.Add("@EmpId", SqlDbType.Int).Value = empId.Value;
                    cmd.Parameters.Add("@CarId", SqlDbType.Int).Value = carNumberId;
                    conn.Open();
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Dropdown Loading Methods

        private void LoadDropdowns()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();

                    string carBrandsQuery = "SELECT DISTINCT car_type_id, car_brand FROM car_types WHERE is_active = 1 ORDER BY car_brand";
                    SqlDataAdapter da = new SqlDataAdapter(carBrandsQuery, conn);
                    DataTable dtBrands = new DataTable();
                    da.Fill(dtBrands);
                    ddlCarType.DataSource = dtBrands;
                    ddlCarType.DataTextField = "car_brand";
                    ddlCarType.DataValueField = "car_brand";
                    ddlCarType.DataBind();
                    ddlCarType.Items.Insert(0, new ListItem("-- اختر نوع السيارة --", ""));

                    string carModelQuery = "SELECT car_type_id, car_type_name FROM car_types WHERE is_active = 1 ORDER BY car_type_name";
                    da = new SqlDataAdapter(carModelQuery, conn);
                    DataTable dtModels = new DataTable();
                    da.Fill(dtModels);
                    ddlCarModel.DataSource = dtModels;
                    ddlCarModel.DataTextField = "car_type_name";
                    ddlCarModel.DataValueField = "car_type_id";
                    ddlCarModel.DataBind();
                    ddlCarModel.Items.Insert(0, new ListItem("-- اختر الموديل --", ""));

                    string carBodyQuery = "SELECT body_id, body_name FROM car_body_type WHERE is_active = 1 ORDER BY body_name";
                    da = new SqlDataAdapter(carBodyQuery, conn);
                    DataTable dtBody = new DataTable();
                    da.Fill(dtBody);
                    ddlCarBody.DataSource = dtBody;
                    ddlCarBody.DataTextField = "body_name";
                    ddlCarBody.DataValueField = "body_id";
                    ddlCarBody.DataBind();
                    ddlCarBody.Items.Insert(0, new ListItem("-- اختر هيكل السيارة --", ""));

                    string statusQuery = "SELECT s_id, status FROM car_status WHERE is_active = 1 ORDER BY status";
                    da = new SqlDataAdapter(statusQuery, conn);
                    DataTable dtStatus = new DataTable();
                    da.Fill(dtStatus);
                    ddlStatus.DataSource = dtStatus;
                    ddlStatus.DataTextField = "status";
                    ddlStatus.DataValueField = "s_id";
                    ddlStatus.DataBind();
                    ddlStatus.Items.Insert(0, new ListItem("-- اختر الحالة --", ""));

                    string fuelQuery = "SELECT fuel_id, type FROM fuel_type WHERE is_active = 1 ORDER BY type";
                    da = new SqlDataAdapter(fuelQuery, conn);
                    DataTable dtFuel = new DataTable();
                    da.Fill(dtFuel);
                    ddlFuelType.DataSource = dtFuel;
                    ddlFuelType.DataTextField = "type";
                    ddlFuelType.DataValueField = "fuel_id";
                    ddlFuelType.DataBind();
                    ddlFuelType.Items.Insert(0, new ListItem("-- اختر نوع الوقود --", ""));
                }
                catch (Exception ex)
                {
                    ShowMessage("خطأ في تحميل البيانات: " + ex.Message);
                }
            }
        }

        // Dropdowns of the "تعديل بيانات السيارة" section
        private void LoadEditDropdowns()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();

                    FillDropDown(conn, ddlEditStatus, "SELECT s_id, status FROM car_status WHERE is_active = 1 ORDER BY status", "status", "s_id", "-- اختر الحالة --");
                    FillDropDown(conn, ddlEditFuelType, "SELECT fuel_id, type FROM fuel_type WHERE is_active = 1 ORDER BY type", "type", "fuel_id", "-- اختر نوع الوقود --");
                    FillDropDown(conn, ddlEditLicenseType, "SELECT id_LT, type FROM v_license_type WHERE is_active = 1 ORDER BY type", "type", "id_LT", "-- اختر نوع الترخيص --");
                }
                catch (Exception ex)
                {
                    ShowMessage("خطأ في تحميل بيانات التعديل: " + ex.Message);
                }
            }
        }

        private void FillDropDown(SqlConnection conn, DropDownList ddl, string query, string textField, string valueField, string placeholder)
        {
            DataTable dt = new DataTable();
            using (SqlDataAdapter da = new SqlDataAdapter(query, conn)) { da.Fill(dt); }
            ddl.DataSource = dt;
            ddl.DataTextField = textField;
            ddl.DataValueField = valueField;
            ddl.DataBind();
            ddl.Items.Insert(0, new ListItem(placeholder, ""));
        }

        private void LoadAllYears()
        {
            ddlYear.Items.Clear();
            ddlYear.Items.Insert(0, new ListItem("-- اختر سنة الصنع --", ""));

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"SELECT DISTINCT car_year 
                                    FROM car_model 
                                    WHERE car_year IS NOT NULL 
                                    AND car_year > 0
                                    ORDER BY car_year DESC";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["car_year"] != DBNull.Value)
                            {
                                int year = Convert.ToInt32(reader["car_year"]);
                                ddlYear.Items.Add(new ListItem(year.ToString(), year.ToString()));
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    ShowMessage("خطأ في تحميل سنوات الصنع: " + ex.Message);
                }
            }
        }

        protected void DdlCarType_SelectedIndexChanged(object sender, EventArgs e)
        {
            string selectedBrand = ddlCarType.SelectedValue;
            LoadModelsByBrand(selectedBrand);
        }

        private void LoadModelsByBrand(string brand)
        {
            ddlCarModel.Items.Clear();
            ddlCarModel.Items.Insert(0, new ListItem("-- اختر الموديل --", ""));

            if (string.IsNullOrEmpty(brand))
                return;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"SELECT car_type_id, car_type_name 
                                    FROM car_types 
                                    WHERE is_active = 1 
                                    AND car_brand = @Brand 
                                    ORDER BY car_type_name";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Brand", brand);
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ddlCarModel.Items.Add(new ListItem(
                                    reader["car_type_name"].ToString(),
                                    reader["car_type_id"].ToString()));
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    ShowMessage("خطأ في تحميل الموديلات: " + ex.Message);
                }
            }
        }

        protected void DdlCarBody_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Years remain independent
        }

        #endregion

        #region Validation Methods

        private bool ValidateChassisNumber(string chassisNumber)
        {
            if (string.IsNullOrEmpty(chassisNumber))
            {
                ShowMessage("رقم الشاسيه مطلوب");
                return false;
            }
            chassisNumber = chassisNumber.Trim().ToUpper();
            if (chassisNumber.Length != 17)
            {
                ShowMessage("رقم الشاسيه يجب أن يكون 17 رمزاً بالضبط");
                return false;
            }
            if (chassisNumber.Contains("I") || chassisNumber.Contains("O"))
            {
                ShowMessage("رقم الشاسيه لا يمكن أن يحتوي على الحرفين I أو O");
                return false;
            }
            if (!Regex.IsMatch(chassisNumber, @"^[A-HJ-NPR-Z0-9]{17}$"))
            {
                ShowMessage("رقم الشاسيه يجب أن يحتوي فقط على أرقام (0-9) وحروف أبجدية (ما عدا I, O)");
                return false;
            }
            return true;
        }

        private bool IsChassisNumberExists(string chassisNumber)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = "SELECT COUNT(*) FROM main_vehicle_details WHERE UPPER(LTRIM(RTRIM(chassis))) = @ChassisNumber AND deleted = 0";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ChassisNumber", chassisNumber.Trim().ToUpper());
                        conn.Open();
                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrEmpty(txtCarLetter1.Text) || string.IsNullOrEmpty(txtCarNumbers.Text))
            {
                ShowMessage("الرجاء إدخال رقم السيارة (حرف واحد على الأقل والأرقام)");
                return false;
            }
            if (ddlCarType.SelectedValue == "") { ShowMessage("الرجاء اختيار نوع السيارة (العلامة التجارية)"); return false; }
            if (ddlCarModel.SelectedValue == "") { ShowMessage("الرجاء اختيار الموديل"); return false; }
            if (ddlCarBody.SelectedValue == "") { ShowMessage("الرجاء اختيار هيكل السيارة"); return false; }
            if (ddlYear.SelectedValue == "") { ShowMessage("الرجاء اختيار سنة الصنع"); return false; }
            if (ddlStatus.SelectedValue == "") { ShowMessage("الرجاء اختيار حالة السيارة"); return false; }
            if (ddlFuelType.SelectedValue == "") { ShowMessage("الرجاء اختيار نوع الوقود"); return false; }
            if (string.IsNullOrEmpty(ddlNaturalGas.SelectedValue)) { ShowMessage("الرجاء اختيار هل السيارة مزودة بغاز طبيعي"); return false; }
            if (string.IsNullOrEmpty(txtPassengers.Text)) { ShowMessage("الرجاء إدخال عدد الركاب"); return false; }
            if (string.IsNullOrEmpty(txtChassis.Text)) { ShowMessage("الرجاء إدخال رقم الشاسيه"); return false; }
            if (!ValidateChassisNumber(txtChassis.Text)) return false;
            if (string.IsNullOrEmpty(txtMotor.Text)) { ShowMessage("الرجاء إدخال رقم الموتور"); return false; }

            // رقم الشاسيه هو الفريد (المفتاح) - رقم السيارة يمكن أن يتكرر
            if (IsChassisNumberExists(txtChassis.Text))
            {
                ShowMessage("رقم الشاسيه موجود بالفعل في قاعدة البيانات! لا يمكن إدخال نفس رقم الشاسيه مرتين.");
                return false;
            }

            return true;
        }

        #endregion

        #region Save Methods

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            // DRIVER: cannot add cars
            if (AuthHelper.IsRestrictedUser) return;

            try
            {
                if (!ValidateInputs()) return;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    SqlTransaction transaction = conn.BeginTransaction();
                    try
                    {
                        int carNumberId = InsertCarNumber(conn, transaction);
                        InsertVehicleDetails(conn, transaction, carNumberId);
                        transaction.Commit();
                        ShowSuccess("تم حفظ بيانات السيارة بنجاح!");
                        ClearForm();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                // unique index on chassis caught a duplicate (e.g. two users saving at the same moment)
                ShowMessage("رقم الشاسيه موجود بالفعل في قاعدة البيانات! لا يمكن إدخال نفس رقم الشاسيه مرتين.");
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء حفظ البيانات: " + ex.Message);
            }
        }

        private int InsertCarNumber(SqlConnection conn, SqlTransaction transaction)
        {
            string query = @"INSERT INTO car_numbers (letter1, letter2, letter3, plate_numbers, created_date, is_active)
                            VALUES (@Letter1, @Letter2, @Letter3, @Numbers, @CreatedDate, 1);
                            SELECT SCOPE_IDENTITY();";
            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@Letter1", txtCarLetter1.Text.Trim());
                cmd.Parameters.AddWithValue("@Letter2", string.IsNullOrEmpty(txtCarLetter2.Text) ? DBNull.Value : (object)txtCarLetter2.Text.Trim());
                cmd.Parameters.AddWithValue("@Letter3", string.IsNullOrEmpty(txtCarLetter3.Text) ? DBNull.Value : (object)txtCarLetter3.Text.Trim());
                cmd.Parameters.AddWithValue("@Numbers", txtCarNumbers.Text.Trim());
                cmd.Parameters.AddWithValue("@CreatedDate", DateTime.Now);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void InsertVehicleDetails(SqlConnection conn, SqlTransaction transaction, int carNumberId)
        {
            string query = @"INSERT INTO main_vehicle_details 
        (v_num, v_type, v_model, v_year, v_statues, gas_type, passenger, chassis, motor_num, 
         reg_date, deleted, hide, has_natural_gas, initial_km, current_odometer)
        VALUES 
        (@VNum, @VType, @VModel, @VYear, @VStatus, @GasType, @Passenger, @Chassis, @Motor, 
         @RegDate, @Deleted, @Hide, @HasNaturalGas, @InitialKM, @InitialKM)";

            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@VNum", carNumberId);
                cmd.Parameters.AddWithValue("@VType", ddlCarModel.SelectedValue);
                cmd.Parameters.AddWithValue("@VModel", ddlCarBody.SelectedValue);
                cmd.Parameters.AddWithValue("@VYear", ddlYear.SelectedValue);
                cmd.Parameters.AddWithValue("@VStatus", ddlStatus.SelectedValue);
                cmd.Parameters.AddWithValue("@GasType", ddlFuelType.SelectedValue);
                cmd.Parameters.AddWithValue("@Passenger", txtPassengers.Text.Trim());
                cmd.Parameters.AddWithValue("@Chassis", txtChassis.Text.Trim().ToUpper());
                cmd.Parameters.AddWithValue("@Motor", txtMotor.Text.Trim());
                cmd.Parameters.AddWithValue("@RegDate", DateTime.Now);
                cmd.Parameters.AddWithValue("@Deleted", 0);
                cmd.Parameters.AddWithValue("@Hide", 0);

                bool hasNaturalGas = ddlNaturalGas.SelectedValue == "1";
                cmd.Parameters.AddWithValue("@HasNaturalGas", hasNaturalGas);

                decimal initialKMValue = 0;
                if (!string.IsNullOrEmpty(txtInitialKM.Text))
                {
                    decimal.TryParse(txtInitialKM.Text, out initialKMValue);
                }
                cmd.Parameters.AddWithValue("@InitialKM", initialKMValue);

                cmd.ExecuteNonQuery();
            }
        }

        protected void BtnClear_Click(object sender, EventArgs e) { ClearForm(); }

        private void ClearForm()
        {
            txtChassis.Text = "";
            txtCarLetter1.Text = ""; txtCarLetter2.Text = ""; txtCarLetter3.Text = ""; txtCarNumbers.Text = "";
            ddlCarType.SelectedValue = "";
            ddlCarModel.Items.Clear();
            ddlCarModel.Items.Insert(0, new ListItem("-- اختر الموديل --", ""));
            ddlCarBody.SelectedValue = "";
            ddlYear.Items.Clear();
            LoadAllYears();
            ddlStatus.SelectedValue = ""; ddlFuelType.SelectedValue = "";
            ddlNaturalGas.SelectedValue = "";
            txtPassengers.Text = ""; txtMotor.Text = "";
            txtInitialKM.Text = "";
            lblMessage.Visible = false; lblSuccess.Visible = false;
        }

        #endregion

        #region Search Methods (by chassis)

        private static string NormalizeChassis(string raw)
        {
            return Regex.Replace((raw ?? "").ToUpperInvariant(), "[^A-Z0-9]", "");
        }

        private int FindVehicleIdByChassis(string chassis)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP 1 v_id FROM main_vehicle_details
                  WHERE deleted = 0 AND UPPER(LTRIM(RTRIM(chassis))) = @Chassis
                  ORDER BY v_id DESC", conn))
            {
                cmd.Parameters.Add("@Chassis", SqlDbType.NVarChar, 50).Value = chassis;
                conn.Open();
                object o = cmd.ExecuteScalar();
                return o == null ? 0 : Convert.ToInt32(o);
            }
        }

        // Grid of ALL chassis numbers (shown before the user types one)
        private string GetChassisFilter(GridView gv)
        {
            return (ViewState["ChassisFilter_" + gv.ID] as string) ?? "";
        }

        private void SetChassisFilter(GridView gv, string filter)
        {
            ViewState["ChassisFilter_" + gv.ID] = filter ?? "";
            gv.PageIndex = 0;
        }

        // Grid of chassis numbers (all of them, or the ones containing what the user typed)
        private void BindChassisGrid(GridView gv)
        {
            try
            {
                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT v_id, chassis FROM main_vehicle_details
                      WHERE deleted = 0 AND chassis IS NOT NULL
                        AND (@Filter = '' OR chassis LIKE '%' + @Filter + '%')
                      ORDER BY chassis", conn))
                {
                    cmd.Parameters.Add("@Filter", SqlDbType.NVarChar, 50).Value = GetChassisFilter(gv);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                gv.DataSource = dt;
                gv.DataBind();
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ في تحميل أرقام الشاسيه: " + ex.Message);
            }
        }

        protected void GvSearchChassis_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSearchChassis.PageIndex = e.NewPageIndex;
            BindChassisGrid(gvSearchChassis);
        }

        protected void GvSearchChassis_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectCar" || AuthHelper.IsRestrictedUser) return;
            int vehicleId;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out vehicleId) && vehicleId > 0)
            {
                // show the chosen chassis in the box, like the user typed it
                ShowVehicleResult(vehicleId);
                txtSearchChassis.Text = GetChassisOfVehicle(vehicleId);
            }
        }

        private string GetChassisOfVehicle(int vehicleId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT chassis FROM main_vehicle_details WHERE v_id = @V", conn))
            {
                cmd.Parameters.AddWithValue("@V", vehicleId);
                conn.Open();
                object o = cmd.ExecuteScalar();
                return o == null || o == DBNull.Value ? "" : o.ToString().Trim();
            }
        }

        protected void BtnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                int vehicleId = 0;

                if (AuthHelper.IsRestrictedUser)
                {
                    // DRIVER ONLY: the car comes from the dropdown
                    int carId;
                    if (!int.TryParse(ddlDriverCar.SelectedValue, out carId) || carId <= 0)
                    { ShowMessage("الرجاء اختيار السيارة"); resultBox.Visible = false; return; }

                    // DRIVER: only his own cars (his work orders, or the cars linked to him on the lines)
                    if (!AuthHelper.IsCarAllowedForCurrentDriver(carId) && !DriverHasCarOnRoute(carId))
                    {
                        ShowMessage("هذه السيارة ليست من سياراتك");
                        resultBox.Visible = false;
                        return;
                    }

                    using (SqlConnection conn = new SqlConnection(_connectionString))
                    using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 v_id FROM main_vehicle_details WHERE v_num = @CarNumberId ORDER BY v_id DESC", conn))
                    {
                        cmd.Parameters.AddWithValue("@CarNumberId", carId);
                        conn.Open();
                        object o = cmd.ExecuteScalar();
                        if (o != null) vehicleId = Convert.ToInt32(o);
                    }

                    if (vehicleId == 0) { ShowMessage("لا توجد بيانات للسيارة"); resultBox.Visible = false; return; }
                }
                else
                {
                    // ADMIN: by رقم الشاسيه - exact number opens the car, anything else filters the grid
                    string chassis = NormalizeChassis(txtSearchChassis.Text);
                    txtSearchChassis.Text = chassis;
                    resultBox.Visible = false;

                    if (chassis.Length == 0)
                    {
                        SetChassisFilter(gvSearchChassis, "");
                        BindChassisGrid(gvSearchChassis);
                        return;
                    }

                    vehicleId = FindVehicleIdByChassis(chassis);
                    if (vehicleId == 0)
                    {
                        SetChassisFilter(gvSearchChassis, chassis);
                        BindChassisGrid(gvSearchChassis);
                        ShowMessage(gvSearchChassis.Rows.Count == 0
                            ? "رقم الشاسيه غير موجود"
                            : "لا يوجد شاسيه مطابق تماماً - اختر السيارة من القائمة");
                        return;
                    }
                    SetChassisFilter(gvSearchChassis, "");
                    BindChassisGrid(gvSearchChassis);
                }

                ShowVehicleResult(vehicleId);
            }
            catch (Exception ex) { ShowMessage("حدث خطأ أثناء البحث: " + ex.Message); }
        }

        private void ShowVehicleResult(int vehicleId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();

                    object carNumberObj;
                    using (SqlCommand cmd = new SqlCommand("SELECT v_num FROM main_vehicle_details WHERE v_id = @VehicleId", conn))
                    {
                        cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                        carNumberObj = cmd.ExecuteScalar();
                    }
                    if (carNumberObj == null || carNumberObj == DBNull.Value)
                    { ShowMessage("لا توجد بيانات للسيارة"); resultBox.Visible = false; return; }

                    _currentCarNumberId = Convert.ToInt32(carNumberObj);
                    _currentVehicleId = vehicleId;
                    hdnCarNumberId.Value = _currentCarNumberId.ToString();
                    hdnVehicleID.Value = _currentVehicleId.ToString();

                    gvInsurance.PageIndex = 0;
                    gvMaintenance.PageIndex = 0;
                    gvLicense.PageIndex = 0;

                    LoadVehicleData(conn);
                    resultBox.Visible = true;
                    ShowSuccess("تم العثور على السيارة");
                    upInsurance.Update(); upMaintenance.Update(); upLicense.Update();
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message); }
            }
        }

        // DRIVER ONLY helper kept from the old page (see DriverHasCarOnRoute above)

        #endregion

        #region Odometer Methods

        private decimal GetLastOdometerFromWorkOrders(int carNumberId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string checkQuery = @"SELECT COUNT(1) FROM operation_command 
                                 WHERE v_number = @CarNumberId";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@CarNumberId", carNumberId);
                        conn.Open();
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count == 0)
                            return 0;
                    }

                    string query = @"
                SELECT TOP 1 oc.kilometer_end
                FROM operation_command oc
                WHERE oc.v_number = @CarNumberId
                  AND oc.kilometer_end IS NOT NULL
                  AND oc.kilometer_end > 0
                ORDER BY oc.mission_ending_time DESC, oc.mission_id DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CarNumberId", carNumberId);
                        object result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            return Convert.ToDecimal(result);
                        }
                    }
                }
            }
            catch
            {
                return 0;
            }
            return 0;
        }

        private int GetLastWorkOrderKilometer(int carNumberId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                SELECT TOP 1 ISNULL(kilometer_end, 0) as kilometer_end
                FROM operation_command
                WHERE v_number = @CarNumberId
                  AND kilometer_end IS NOT NULL
                  AND kilometer_end > 0
                ORDER BY mission_ending_time DESC, mission_id DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CarNumberId", carNumberId);
                        conn.Open();
                        object result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            return Convert.ToInt32(result);
                        }
                    }
                }
            }
            catch
            {
                return 0;
            }
            return 0;
        }

        #endregion

        #region Vehicle Data Loading

        private void LoadVehicleData(SqlConnection conn)
        {
            string query = @"SELECT mvd.v_type, mvd.v_model, mvd.v_year, mvd.v_statues, mvd.chassis, 
                            mvd.motor_num, mvd.passenger, mvd.gas_type, mvd.note, mvd.has_natural_gas,
                            mvd.initial_km,
                            ct.car_brand,
                            ct.car_type_name AS model_name,
                            cbt.body_name AS body_name,
                            cs.status AS status_name, ft.type AS fuel_type_name,
                            " + CarDisplaySql + @" AS car_display
                    FROM main_vehicle_details mvd
                    LEFT JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                    LEFT JOIN car_types ct ON mvd.v_type = ct.car_type_id
                    LEFT JOIN car_body_type cbt ON mvd.v_model = cbt.body_id
                    LEFT JOIN car_status cs ON mvd.v_statues = cs.s_id
                    LEFT JOIN fuel_type ft ON mvd.gas_type = ft.fuel_id
                    WHERE mvd.v_id = @VehicleId";

            decimal lastOdometer = 0;
            string displayNumber = "";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@VehicleId", _currentVehicleId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string carBrand = reader["car_brand"]?.ToString() ?? "";
                        string modelName = reader["model_name"]?.ToString() ?? "";
                        string bodyName = reader["body_name"] != DBNull.Value ? reader["body_name"].ToString() : "";

                        displayNumber = reader["car_display"] != DBNull.Value ? reader["car_display"].ToString().Trim() : "";

                        txtType.Text = carBrand;
                        txtModel.Text = modelName;
                        txtCarBody.Text = bodyName;
                        txtYear.Text = reader["v_year"]?.ToString() ?? "";
                        txtStatus.Text = reader["status_name"]?.ToString() ?? "";
                        txtChassisView.Text = reader["chassis"]?.ToString() ?? "";
                        txtMotorView.Text = reader["motor_num"]?.ToString() ?? "";
                        txtGasView.Text = reader["fuel_type_name"]?.ToString() ?? "";
                        txtPassengersView.Text = reader["passenger"]?.ToString() ?? "";
                        txtNoteView.Text = reader["note"]?.ToString() ?? "";

                        object hasNaturalGas = reader["has_natural_gas"];
                        txtNaturalGasView.Text = (hasNaturalGas != DBNull.Value && Convert.ToBoolean(hasNaturalGas)) ? "نعم" : "لا";

                        decimal initialKM = reader["initial_km"] != DBNull.Value ? Convert.ToDecimal(reader["initial_km"]) : 0;
                        lblInitialKM.Text = initialKM.ToString("N0");

                        lastOdometer = GetLastOdometerFromWorkOrders(_currentCarNumberId);
                        lblCurrentKM.Text = lastOdometer.ToString("N0");
                    }
                }
            }

            LoadCurrentLicense(conn);
            LoadMandatoryInsuranceForCurrentLicense(conn);
            LoadEngineOverhaulInfo(conn, _currentVehicleId);
            CheckMaintenanceAlerts(conn, _currentVehicleId, (int)lastOdometer);

            lblCarNumber.Text = displayNumber;

            LoadInsuranceData(conn);
            LoadMaintenanceData(conn);
            LoadLicenseHistoryData(conn);
        }

        #endregion

        #region Engine Overhaul

        private void LoadEngineOverhaulInfo(SqlConnection conn, int vehicleId)
        {
            try
            {
                string query = @"
            SELECT 
                EngineOverhaulDate,
                EngineOverhaulOdometer,
                EngineOverhaulCost,
                EngineOverhaulNotes
            FROM main_vehicle_details
            WHERE v_id = @VehicleID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleID", vehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            object overhaulDateObj = reader["EngineOverhaulDate"];

                            if (overhaulDateObj != DBNull.Value && overhaulDateObj != null)
                            {
                                DateTime overhaulDate = Convert.ToDateTime(overhaulDateObj);
                                int overhaulOdometer = reader["EngineOverhaulOdometer"] != DBNull.Value ? Convert.ToInt32(reader["EngineOverhaulOdometer"]) : 0;
                                decimal overhaulCost = reader["EngineOverhaulCost"] != DBNull.Value ? Convert.ToDecimal(reader["EngineOverhaulCost"]) : 0;
                                string overhaulNotes = reader["EngineOverhaulNotes"] != DBNull.Value ? reader["EngineOverhaulNotes"].ToString() : "";

                                int currentOdometer = GetLastWorkOrderKilometer(_currentCarNumberId);
                                int kmSinceOverhaul = currentOdometer - overhaulOdometer;
                                if (kmSinceOverhaul < 0) kmSinceOverhaul = 0;

                                lblEngineOverhaulDate.Text = overhaulDate.ToString("yyyy-MM-dd");
                                lblEngineOverhaulOdometer.Text = overhaulOdometer.ToString("N0");
                                lblEngineOverhaulDistance.Text = kmSinceOverhaul.ToString("N0");
                                lblEngineOverhaulCost.Text = overhaulCost.ToString("N2");
                                lblEngineOverhaulNotes.Text = string.IsNullOrEmpty(overhaulNotes) ? "—" : overhaulNotes;

                                string statusMessage = "";
                                string statusClass = "";

                                if (kmSinceOverhaul <= 50000)
                                {
                                    statusMessage = $"🟢 حالة الموتور جيدة - تم قطع {kmSinceOverhaul:N0} كم منذ العمرة";
                                    statusClass = "alert-success";
                                }
                                else if (kmSinceOverhaul <= 100000)
                                {
                                    statusMessage = $"🟡 يحتاج إلى متابعة - تم قطع {kmSinceOverhaul:N0} كم منذ العمرة";
                                    statusClass = "alert-warning";
                                }
                                else
                                {
                                    statusMessage = $"🔴 يحتاج إلى عمرة جديدة - تم قطع {kmSinceOverhaul:N0} كم منذ العمرة";
                                    statusClass = "alert-danger";
                                }

                                lblOverhaulStatus.Text = statusMessage;
                                overhaulStatusDiv.Attributes["class"] = $"alert {statusClass}";
                                engineOverhaulRow.Visible = true;
                            }
                            else
                            {
                                engineOverhaulRow.Visible = false;
                            }
                        }
                        else
                        {
                            engineOverhaulRow.Visible = false;
                        }
                    }
                }
            }
            catch
            {
                engineOverhaulRow.Visible = false;
            }
        }

        #endregion

        #region License Methods

        private void LoadCurrentLicense(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT TOP 1 
                        vl.license_number,
                        CONVERT(DATE, vl.issue_date) AS issue_date,
                        CONVERT(DATE, vl.expiry_date) AS expiry_date,
                        tu.name AS traffic_unit,
                        lt.type AS license_type
                    FROM vehicle_licenses vl
                    LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
                    WHERE vl.vehicle_id = @VehicleId 
                      AND (vl.deleted = 0 OR vl.deleted IS NULL)
                      AND vl.is_active = 1
                    ORDER BY vl.issue_date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _currentVehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtCurrentLicenseNumber.Text = reader["license_number"]?.ToString() ?? "غير محدد";
                            txtLicenseStartView.Text = reader["issue_date"] != DBNull.Value ?
                                Convert.ToDateTime(reader["issue_date"]).ToString("dd/MM/yyyy") : "غير محدد";
                            txtLicenseEndView.Text = reader["expiry_date"] != DBNull.Value ?
                                Convert.ToDateTime(reader["expiry_date"]).ToString("dd/MM/yyyy") : "غير محدد";
                            txtTrafficUnitView.Text = reader["traffic_unit"]?.ToString() ?? "غير محدد";
                            txtLicenseTypeView.Text = reader["license_type"]?.ToString() ?? "غير محدد";

                            if (reader["expiry_date"] != DBNull.Value)
                            {
                                CheckLicenseExpiration(reader["expiry_date"]);
                            }
                        }
                        else
                        {
                            SetDefaultLicenseValues();
                            licenseWarning.Visible = true;
                            lblLicenseWarning.Text = "لا توجد بيانات ترخيص مسجلة لهذه السيارة.";
                        }
                    }
                }
            }
            catch
            {
                SetDefaultLicenseValues();
            }
        }

        private void SetDefaultLicenseValues()
        {
            txtCurrentLicenseNumber.Text = "غير محدد";
            txtLicenseStartView.Text = "غير محدد";
            txtLicenseEndView.Text = "غير محدد";
            txtTrafficUnitView.Text = "غير محدد";
            txtLicenseTypeView.Text = "غير محدد";
        }

        private void CheckLicenseExpiration(object expiryDateObj)
        {
            if (expiryDateObj != DBNull.Value && expiryDateObj != null)
            {
                DateTime expiryDate = Convert.ToDateTime(expiryDateObj);
                int daysRemaining = (expiryDate - DateTime.Now).Days;

                if (daysRemaining < 0)
                {
                    licenseWarning.Visible = true;
                    lblLicenseWarning.Text = "انتهت صلاحية الترخيص! يرجى تجديد الترخيص فوراً.";
                }
                else if (daysRemaining <= 30)
                {
                    licenseWarning.Visible = true;
                    lblLicenseWarning.Text = $"تنبيه: ينتهي الترخيص بعد {daysRemaining} يوم (تاريخ الانتهاء: {expiryDate:dd/MM/yyyy}).";
                }
                else if (daysRemaining <= 60)
                {
                    licenseWarning.Visible = true;
                    lblLicenseWarning.Text = $"ملاحظة: ينتهي الترخيص بعد {daysRemaining} يوم (تاريخ الانتهاء: {expiryDate:dd/MM/yyyy}).";
                }
                else
                {
                    licenseWarning.Visible = false;
                }
            }
        }

        private void LoadMandatoryInsuranceForCurrentLicense(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT TOP 1 ci.company_name, ci.cost, ci.notes, ci.start_date, ci.end_date
                    FROM car_insurance ci
                    INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @VehicleId 
                      AND ci.insurance_name = N'تأمين إجباري'
                      AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.reg_date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _currentVehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string companyName = reader["company_name"]?.ToString() ?? "-";
                            decimal cost = reader["cost"] != DBNull.Value ? Convert.ToDecimal(reader["cost"]) : 0;
                            string insuranceNotes = reader["notes"]?.ToString() ?? "-";
                            DateTime startDate = reader["start_date"] != DBNull.Value ? Convert.ToDateTime(reader["start_date"]) : DateTime.MinValue;
                            DateTime endDate = reader["end_date"] != DBNull.Value ? Convert.ToDateTime(reader["end_date"]) : DateTime.MinValue;

                            string insuranceHtml = "<div class='alert alert-info mt-3' style='background-color: #e8f4f8; border-right: 4px solid #17a2b8; border-radius: 8px; padding: 15px;'>" +
                                "<strong><i class='fas fa-shield-alt'></i> التأمين الإجباري المرتبط بالترخيص:</strong><br/>" +
                                "<div class='row mt-2'>" +
                                "<div class='col-md-4'><strong>شركة التأمين:</strong> " + System.Web.HttpUtility.HtmlEncode(companyName) + "</div>" +
                                "<div class='col-md-4'><strong>التكلفة:</strong> " + cost.ToString("N2") + " ج.م</div>" +
                                "<div class='col-md-4'><strong>المدة:</strong> " + startDate.ToString("yyyy-MM-dd") + " إلى " + endDate.ToString("yyyy-MM-dd") + "</div>" +
                                (string.IsNullOrEmpty(insuranceNotes) ? "" : "<div class='col-md-12 mt-2'><strong>ملاحظات:</strong> " + System.Web.HttpUtility.HtmlEncode(insuranceNotes) + "</div>") +
                                "</div></div>";

                            string script = "$('#mandatoryInsuranceContainer').html('" + insuranceHtml.Replace("'", "\\'") + "').show();";
                            ScriptManager.RegisterStartupScript(this, GetType(), "showMandatoryInsurance", script, true);
                        }
                        else
                        {
                            ScriptManager.RegisterStartupScript(this, GetType(), "hideMandatoryInsurance", "$('#mandatoryInsuranceContainer').hide();", true);
                        }
                    }
                }
            }
            catch
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "hideMandatoryInsurance", "$('#mandatoryInsuranceContainer').hide();", true);
            }
        }

        private void LoadLicenseHistoryData(SqlConnection conn)
        {
            try
            {
                string query = @"
            SELECT 
                vl.license_id, 
                vl.license_number, 
                lt.type AS license_type,
                CONVERT(DATE, vl.issue_date) AS issue_date,
                CONVERT(DATE, vl.expiry_date) AS expiry_date,
                tu.name AS traffic_unit,
                vl.renewal_cost,
                vl.registration_number
            FROM vehicle_licenses vl
            LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
            LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
            WHERE vl.vehicle_id = @VehicleId 
              AND (vl.deleted = 0 OR vl.deleted IS NULL)
            ORDER BY vl.issue_date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _currentVehicleId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvLicense.DataSource = dt;
                    gvLicense.DataBind();
                    int count = dt.Rows.Count;
                    string script = "document.getElementById('licenseCount').textContent = '" + count + "';";
                    ScriptManager.RegisterStartupScript(this, GetType(), "updateLicenseCount", script, true);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading license history: {ex.Message}");
                gvLicense.DataSource = null;
                gvLicense.DataBind();
                ScriptManager.RegisterStartupScript(this, GetType(), "updateLicenseCount", "document.getElementById('licenseCount').textContent = '0';", true);
            }
        }

        #endregion

        #region Data Loading Methods (Insurance, Maintenance)

        private void LoadInsuranceData(SqlConnection conn)
        {
            try
            {
                string query = @"SELECT ci.insurance_id, ci.company_name, ci.insurance_name, ci.start_date, ci.end_date, ci.cost, ci.notes 
                                FROM car_insurance ci 
                                INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id 
                                WHERE vi.vehicle_id = @VehicleId AND (ci.deleted IS NULL OR ci.deleted = 0) 
                                ORDER BY ci.end_date DESC";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _currentVehicleId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvInsurance.DataSource = dt;
                    gvInsurance.DataBind();
                    int count = dt.Rows.Count;
                    string script = "document.getElementById('insuranceCount').textContent = '" + count + "';";
                    ScriptManager.RegisterStartupScript(this, GetType(), "updateInsuranceCount", script, true);
                }
            }
            catch
            {
                gvInsurance.DataSource = null;
                gvInsurance.DataBind();
                ScriptManager.RegisterStartupScript(this, GetType(), "updateInsuranceCount", "document.getElementById('insuranceCount').textContent = '0';", true);
            }
        }

        private void LoadMaintenanceData(SqlConnection conn)
        {
            try
            {
                DataTable dt = new DataTable();

                // same query as vehicle_maintenance_history.aspx
                string query = @"
                    SELECT 
                        mh.ServiceDate,
                        vm.MaintenanceType,
                        ISNULL(mh.OdometerReading, 0) AS OdometerReading,
                        ISNULL(mh.Cost, 0) AS Cost,
                        ISNULL(mh.NextDueKM, 0) AS NextDueKM,
                        mh.NextDueDate,
                        ISNULL(mh.Notes, N'') AS Notes,
                        mh.HistoryID
                    FROM MaintenanceHistory mh
                    INNER JOIN VehicleMaintenance vm ON mh.HistoryID = vm.history
                    WHERE mh.VehicleID = @VehicleId
                    ORDER BY mh.ServiceDate DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _currentVehicleId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }

                gvMaintenance.DataSource = dt;
                gvMaintenance.DataBind();
                int count = dt.Rows.Count;
                string script = "document.getElementById('maintenanceCount').textContent = '" + count + "';";
                ScriptManager.RegisterStartupScript(this, GetType(), "updateMaintenanceCount", script, true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading maintenance: {ex.Message}");
                gvMaintenance.DataSource = null;
                gvMaintenance.DataBind();
                ScriptManager.RegisterStartupScript(this, GetType(), "updateMaintenanceCount", "document.getElementById('maintenanceCount').textContent = '0';", true);
            }
        }

        // قطع الغيار as a list (same as vehicle_maintenance_history.aspx)
        protected string GetMaintenancePartsHtml(object historyId)
        {
            if (historyId == null || historyId == DBNull.Value)
                return "—";

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT mp.PartName
                    FROM MaintenanceHistoryParts mhp
                    INNER JOIN MaintenanceParts mp ON mhp.PartID = mp.PartID
                    WHERE mhp.HistoryID = @HistoryID", conn))
                {
                    cmd.Parameters.AddWithValue("@HistoryID", Convert.ToInt32(historyId));
                    conn.Open();
                    StringBuilder html = new StringBuilder();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                            html.AppendFormat("<li style='margin:2px 0;'>{0}</li>", System.Web.HttpUtility.HtmlEncode(Convert.ToString(r["PartName"])));
                    }
                    if (html.Length == 0) return "—";
                    return "<ul style='margin:0; padding-right:20px; text-align:right;'>" + html + "</ul>";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting parts: {ex.Message}");
                return "خطأ";
            }
        }

        private string GetMaintenanceParts(int historyId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                SELECT STRING_AGG(mp.PartName, N', ') AS PartsNames
                FROM MaintenanceHistoryParts mhp
                INNER JOIN MaintenanceParts mp ON mhp.PartID = mp.PartID
                WHERE mhp.HistoryID = @HistoryID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@HistoryID", historyId);
                        conn.Open();
                        object result = cmd.ExecuteScalar();
                        return result != null && result != DBNull.Value ? result.ToString() : "لا توجد قطع غيار";
                    }
                }
            }
            catch
            {
                return "لا توجد قطع غيار";
            }
        }

        #endregion

        #region View Detail Methods

        protected void ViewInsurance_Click(object sender, EventArgs e)
        {
            LinkButton btn = (LinkButton)sender;
            int insuranceId = Convert.ToInt32(btn.CommandArgument);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
            SELECT 
                ci.insurance_id,
                ci.company_name, 
                ci.insurance_name, 
                CONVERT(DATE, ci.start_date) as start_date, 
                CONVERT(DATE, ci.end_date) as end_date, 
                ci.cost, 
                ci.notes,
                ci.reg_date,
                CASE 
                    WHEN GETDATE() BETWEEN ci.start_date AND ci.end_date THEN N'ساري'
                    WHEN GETDATE() > ci.end_date THEN N'منتهي'
                    ELSE N'لم يبدأ'
                END as status,
                DATEDIFF(DAY, GETDATE(), ci.end_date) as days_remaining
            FROM car_insurance ci 
            WHERE ci.insurance_id = @InsuranceId";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@InsuranceId", insuranceId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var insuranceData = new Dictionary<string, object>();

                            insuranceData["شركة التأمين"] = reader["company_name"]?.ToString() ?? "-";
                            insuranceData["نوع التأمين"] = reader["insurance_name"]?.ToString() ?? "تأمين شامل";
                            insuranceData["تاريخ البداية"] = reader["start_date"] != DBNull.Value ?
                                Convert.ToDateTime(reader["start_date"]).ToString("yyyy-MM-dd") : "-";
                            insuranceData["تاريخ النهاية"] = reader["end_date"] != DBNull.Value ?
                                Convert.ToDateTime(reader["end_date"]).ToString("yyyy-MM-dd") : "-";
                            insuranceData["التكلفة"] = reader["cost"] != DBNull.Value ?
                                string.Format("{0:N2}", reader["cost"]) + " ج.م" : "0 ج.م";
                            insuranceData["الحالة"] = reader["status"]?.ToString() ?? "-";
                            insuranceData["ملاحظات"] = reader["notes"]?.ToString() ?? "لا توجد ملاحظات";

                            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
                            string json = serializer.Serialize(insuranceData);
                            string script = "showDetailsModal('تفاصيل التأمين', " + json + ");";
                            ScriptManager.RegisterStartupScript(this, GetType(), "showModal", script, true);
                        }
                    }
                }
            }
        }

        protected void ViewMaintenanceDetails_Click(object sender, EventArgs e)
        {
            LinkButton btn = (LinkButton)sender;
            int maintenanceId = Convert.ToInt32(btn.CommandArgument);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
            SELECT 
                vm.MaintenanceID,
                CONVERT(DATE, vm.MaintenanceDate) as MaintenanceDate,
                vm.MaintenanceType,
                ISNULL(mh.OdometerReading, 0) as OdometerReading,
                ISNULL(vm.TotalCost, 0) as TotalCost,
                ISNULL(mh.Notes, 'لا توجد ملاحظات') as Notes,
                CONVERT(DATE, vm.CreatedDate) as CreatedDate,
                mh.HistoryID
            FROM VehicleMaintenance vm
            LEFT JOIN MaintenanceHistory mh ON vm.history = mh.HistoryID
            WHERE vm.MaintenanceID = @MaintenanceId";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@MaintenanceId", maintenanceId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int historyId = reader["HistoryID"] != DBNull.Value ? Convert.ToInt32(reader["HistoryID"]) : 0;
                            string partsNames = "";

                            if (historyId > 0)
                            {
                                partsNames = GetMaintenanceParts(historyId);
                            }

                            var data = new Dictionary<string, object>();

                            data["تاريخ الصيانة"] = reader["MaintenanceDate"] != DBNull.Value ?
                                Convert.ToDateTime(reader["MaintenanceDate"]).ToString("yyyy-MM-dd") : "غير محدد";

                            data["نوع الصيانة"] = reader["MaintenanceType"]?.ToString() ?? "غير محدد";

                            data["قراءة العداد (كم)"] = reader["OdometerReading"] != DBNull.Value ?
                                string.Format("{0:N0}", reader["OdometerReading"]) : "0";

                            data["التكلفة الإجمالية (ج.م)"] = reader["TotalCost"] != DBNull.Value ?
                                string.Format("{0:N2}", reader["TotalCost"]) : "0";

                            data["قطع الغيار المستخدمة"] = string.IsNullOrEmpty(partsNames) ? "لا توجد قطع غيار" : partsNames;

                            data["ملاحظات"] = reader["Notes"]?.ToString() ?? "لا توجد ملاحظات";

                            data["تاريخ التسجيل"] = reader["CreatedDate"] != DBNull.Value ?
                                Convert.ToDateTime(reader["CreatedDate"]).ToString("yyyy-MM-dd") : "غير محدد";

                            int currentOdometer = GetLastWorkOrderKilometer(_currentCarNumberId);
                            int maintenanceOdometer = reader["OdometerReading"] != DBNull.Value ? Convert.ToInt32(reader["OdometerReading"]) : 0;
                            int kmSinceMaintenance = currentOdometer - maintenanceOdometer;

                            if (kmSinceMaintenance < 0) kmSinceMaintenance = 0;

                            data["المسافة منذ آخر صيانة (كم)"] = string.Format("{0:N0}", kmSinceMaintenance);

                            if (kmSinceMaintenance <= 5000)
                                data["حالة الصيانة"] = "🟢 ممتازة";
                            else if (kmSinceMaintenance <= 10000)
                                data["حالة الصيانة"] = "🟡 جيدة - تحتاج متابعة";
                            else if (kmSinceMaintenance <= 15000)
                                data["حالة الصيانة"] = "🟠 تحتاج صيانة قريباً";
                            else
                                data["حالة الصيانة"] = "🔴 تحتاج صيانة فورية";

                            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
                            string json = serializer.Serialize(data);
                            string script = "showDetailsModal('تفاصيل الصيانة', " + json + ");";
                            ScriptManager.RegisterStartupScript(this, GetType(), "showModal", script, true);
                        }
                    }
                }
            }
        }

        protected void ViewLicenseDetails_Click(object sender, EventArgs e)
        {
            LinkButton btn = (LinkButton)sender;
            int licenseId = Convert.ToInt32(btn.CommandArgument);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string licenseQuery = @"
                    SELECT 
                        vl.license_number, 
                        lt.type AS license_type,
                        CONVERT(DATE, vl.issue_date) as issue_date,
                        CONVERT(DATE, vl.expiry_date) as expiry_date,
                        tu.name AS traffic_unit, 
                        vl.renewal_cost, 
                        vl.registration_number,
                        vl.notes
                    FROM vehicle_licenses vl
                    LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
                    WHERE vl.license_id = @LicenseId";

                string licenseNumber = "", licenseType = "", issueDate = "", expiryDate = "", trafficUnit = "", renewalCost = "0", registrationNumber = "", notes = "";

                using (SqlCommand cmd = new SqlCommand(licenseQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@LicenseId", licenseId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            licenseNumber = reader["license_number"]?.ToString() ?? "-";
                            licenseType = reader["license_type"]?.ToString() ?? "-";
                            issueDate = reader["issue_date"] != DBNull.Value ? Convert.ToDateTime(reader["issue_date"]).ToString("yyyy-MM-dd") : "-";
                            expiryDate = reader["expiry_date"] != DBNull.Value ? Convert.ToDateTime(reader["expiry_date"]).ToString("yyyy-MM-dd") : "-";
                            trafficUnit = reader["traffic_unit"]?.ToString() ?? "-";
                            renewalCost = reader["renewal_cost"] != DBNull.Value ? Convert.ToDecimal(reader["renewal_cost"]).ToString("N2") : "0";
                            registrationNumber = reader["registration_number"]?.ToString() ?? "-";
                            notes = reader["notes"]?.ToString() ?? "-";
                        }
                    }
                }

                string insuranceQuery = @"
                    SELECT TOP 1 
                        ci.company_name, 
                        ci.cost, 
                        ci.notes, 
                        CONVERT(DATE, ci.start_date) as start_date, 
                        CONVERT(DATE, ci.end_date) as end_date
                    FROM car_insurance ci
                    INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @VehicleId 
                      AND ci.insurance_name = N'تأمين إجباري'
                      AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.reg_date DESC";

                var mandatoryInsurance = new { company = "", cost = "0", notes = "", start_date = "", end_date = "" };

                using (SqlCommand cmd = new SqlCommand(insuranceQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _currentVehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            mandatoryInsurance = new
                            {
                                company = reader["company_name"]?.ToString() ?? "-",
                                cost = reader["cost"] != DBNull.Value ? Convert.ToDecimal(reader["cost"]).ToString("N2") : "0",
                                notes = reader["notes"]?.ToString() ?? "-",
                                start_date = reader["start_date"] != DBNull.Value ? Convert.ToDateTime(reader["start_date"]).ToString("yyyy-MM-dd") : "-",
                                end_date = reader["end_date"] != DBNull.Value ? Convert.ToDateTime(reader["end_date"]).ToString("yyyy-MM-dd") : "-"
                            };
                        }
                    }
                }

                var data = new
                {
                    license_number = licenseNumber,
                    license_type = licenseType,
                    issue_date = issueDate,
                    expiry_date = expiryDate,
                    traffic_unit = trafficUnit,
                    renewal_cost = renewalCost,
                    registration_number = registrationNumber,
                    notes = notes,
                    mandatory_insurance_company = mandatoryInsurance.company,
                    mandatory_insurance_cost = mandatoryInsurance.cost,
                    mandatory_insurance_start_date = mandatoryInsurance.start_date,
                    mandatory_insurance_end_date = mandatoryInsurance.end_date
                };

                string json = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(data);
                string script = "showLicenseDetailsWithInsurance(" + json + ");";
                ScriptManager.RegisterStartupScript(this, GetType(), "showModal", script, true);
            }
        }

        #endregion

        #region Page Index Changing Events

        protected void GvInsurance_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvInsurance.PageIndex = e.NewPageIndex;
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                LoadInsuranceData(conn);
            }
        }

        protected void GvMaintenance_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvMaintenance.PageIndex = e.NewPageIndex;
            if (_currentVehicleId > 0)
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    LoadMaintenanceData(conn);
                }
            }
        }

        protected void GvLicense_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvLicense.PageIndex = e.NewPageIndex;
            if (_currentVehicleId > 0)
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    LoadLicenseHistoryData(conn);
                }
            }
        }

        #endregion

        #region Tab Methods

        protected void BtnTabEntry_Click(object sender, EventArgs e)
        {
            // DRIVER: the "new car" tab is not available
            if (AuthHelper.IsRestrictedUser) return;

            SetTab(0);
            lblMessage.Visible = false;
            lblSuccess.Visible = false;
            resultBox.Visible = false;
        }

        protected void BtnTabSearch_Click(object sender, EventArgs e)
        {
            SetTab(1);
            lblMessage.Visible = false;
            lblSuccess.Visible = false;
            resultBox.Visible = false;
            _currentVehicleId = 0;
            _currentCarNumberId = 0;
            txtSearchChassis.Text = "";
            ClearAllData();
            if (!AuthHelper.IsRestrictedUser)
            {
                SetChassisFilter(gvSearchChassis, "");
                BindChassisGrid(gvSearchChassis);
            }
        }

        protected void BtnTabEdit_Click(object sender, EventArgs e)
        {
            // DRIVER: no editing
            if (AuthHelper.IsRestrictedUser) return;

            SetTab(2);
            lblMessage.Visible = false;
            lblSuccess.Visible = false;
            resultBox.Visible = false;
            CloseEditForm();
            txtEditFind.Text = "";
            SetChassisFilter(gvEditChassis, "");
            BindChassisGrid(gvEditChassis);
        }

        #endregion

        #region Edit Section (تعديل بيانات السيارة)

        protected void GvEditChassis_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvEditChassis.PageIndex = e.NewPageIndex;
            BindChassisGrid(gvEditChassis);
        }

        protected void GvEditChassis_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectCar") return;
            int vehicleId;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out vehicleId) && vehicleId > 0)
            {
                txtEditFind.Text = GetChassisOfVehicle(vehicleId);
                OpenEditFor(vehicleId);
            }
        }

        // user typed a chassis number
        protected void BtnEditFind_Click(object sender, EventArgs e)
        {
            if (AuthHelper.IsRestrictedUser) return;

            string chassis = NormalizeChassis(txtEditFind.Text);
            txtEditFind.Text = chassis;

            if (chassis.Length == 0)
            {
                SetChassisFilter(gvEditChassis, "");
                BindChassisGrid(gvEditChassis);
                return;
            }

            int vehicleId = FindVehicleIdByChassis(chassis);
            if (vehicleId == 0)
            {
                CloseEditForm();
                SetChassisFilter(gvEditChassis, chassis);
                BindChassisGrid(gvEditChassis);
                ShowMessage(gvEditChassis.Rows.Count == 0
                    ? "رقم الشاسيه غير موجود"
                    : "لا يوجد شاسيه مطابق تماماً - اختر السيارة من القائمة");
                return;
            }

            SetChassisFilter(gvEditChassis, "");
            BindChassisGrid(gvEditChassis);
            OpenEditFor(vehicleId);
        }

        private void OpenEditFor(int vehicleId)
        {
            if (AuthHelper.IsRestrictedUser) return;

            lblMessage.Visible = false;
            lblSuccess.Visible = false;

            if (!LoadEditForm(vehicleId)) return;

            pnlEditForm.Visible = true;
            WsLoadVehicle(vehicleId);
        }

        private bool LoadEditForm(int vehicleId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT mvd.v_num, mvd.chassis, mvd.v_statues, mvd.gas_type, mvd.passenger, mvd.has_natural_gas,
                               cn.letter1, cn.letter2, cn.letter3, cn.plate_numbers
                        FROM main_vehicle_details mvd
                        INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                        WHERE mvd.v_id = @VehicleId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                ShowMessage("لا توجد بيانات للسيارة المحددة");
                                return false;
                            }

                            EditVehicleId = vehicleId;
                            EditCarNumberId = Convert.ToInt32(reader["v_num"]);

                            txtEditChassis.Text = Convert.ToString(reader["chassis"]).Trim();
                            txtEditLetter1.Text = reader["letter1"] == DBNull.Value ? "" : reader["letter1"].ToString().Trim();
                            txtEditLetter2.Text = reader["letter2"] == DBNull.Value ? "" : reader["letter2"].ToString().Trim();
                            txtEditLetter3.Text = reader["letter3"] == DBNull.Value ? "" : reader["letter3"].ToString().Trim();
                            txtEditNumbers.Text = reader["plate_numbers"] == DBNull.Value ? "" : reader["plate_numbers"].ToString().Trim();

                            SelectValue(ddlEditStatus, reader["v_statues"] == DBNull.Value ? "" : reader["v_statues"].ToString());
                            SelectValue(ddlEditFuelType, reader["gas_type"] == DBNull.Value ? "" : reader["gas_type"].ToString());

                            bool hasGas = reader["has_natural_gas"] != DBNull.Value && Convert.ToBoolean(reader["has_natural_gas"]);
                            SelectValue(ddlEditNaturalGas, hasGas ? "1" : "0");

                            txtEditPassengers.Text = reader["passenger"] == DBNull.Value ? "" : reader["passenger"].ToString().Trim();
                        }
                    }

                    // نوع الترخيص = نوع الترخيص الحالي (نفس شرط شاشة الاستعلام)
                    string licQuery = @"
                        SELECT TOP 1 vl.license_type_id, vl.license_number
                        FROM vehicle_licenses vl
                        WHERE vl.vehicle_id = @VehicleId
                          AND (vl.deleted = 0 OR vl.deleted IS NULL)
                          AND vl.is_active = 1
                        ORDER BY vl.issue_date DESC";

                    bool hasLicense = false;
                    using (SqlCommand cmd = new SqlCommand(licQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                hasLicense = true;
                                SelectValue(ddlEditLicenseType, reader["license_type_id"] == DBNull.Value ? "" : reader["license_type_id"].ToString());
                                lblEditLicenseHint.Text = "يتم تعديل نوع الترخيص الحالي رقم " + Convert.ToString(reader["license_number"]).Trim();
                            }
                        }
                    }

                    ddlEditLicenseType.Enabled = hasLicense;
                    if (!hasLicense)
                    {
                        ddlEditLicenseType.ClearSelection();
                        lblEditLicenseHint.Text = "لا يوجد ترخيص حالي لهذه السيارة - أضفه من تبويب «الترخيص» بالأسفل";
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء تحميل بيانات السيارة: " + ex.Message);
                return false;
            }
        }

        private void SelectValue(DropDownList ddl, string value)
        {
            ddl.ClearSelection();
            ListItem item = ddl.Items.FindByValue((value ?? "").Trim());
            if (item != null) item.Selected = true;
        }

        protected void BtnSaveEdit_Click(object sender, EventArgs e)
        {
            // DRIVER: cannot edit cars
            if (AuthHelper.IsRestrictedUser) return;

            int vehicleId = EditVehicleId;
            int carNumberId = EditCarNumberId;
            if (vehicleId <= 0 || carNumberId <= 0)
            {
                ShowMessage("الرجاء اختيار السيارة من قائمة أرقام الشاسيه أولاً");
                return;
            }

            // validation
            string letter1 = txtEditLetter1.Text.Trim();
            string letter2 = txtEditLetter2.Text.Trim();
            string letter3 = txtEditLetter3.Text.Trim();
            string numbers = txtEditNumbers.Text.Trim();

            if (string.IsNullOrEmpty(letter1) || string.IsNullOrEmpty(numbers))
            { ShowMessage("الرجاء إدخال رقم السيارة (حرف واحد على الأقل والأرقام)"); return; }
            if (ddlEditStatus.SelectedValue == "") { ShowMessage("الرجاء اختيار حالة السيارة"); return; }
            if (ddlEditFuelType.SelectedValue == "") { ShowMessage("الرجاء اختيار نوع الوقود"); return; }
            if (string.IsNullOrEmpty(ddlEditNaturalGas.SelectedValue)) { ShowMessage("الرجاء اختيار هل السيارة مزودة بغاز طبيعي"); return; }

            int passengers;
            if (!int.TryParse(txtEditPassengers.Text.Trim(), out passengers) || passengers < 1)
            { ShowMessage("الرجاء إدخال عدد الركاب"); return; }

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1) رقم السيارة
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE car_numbers
                                SET letter1 = @Letter1, letter2 = @Letter2, letter3 = @Letter3, plate_numbers = @Numbers
                                WHERE car_number_id = @CarNumberId", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Letter1", letter1);
                                cmd.Parameters.AddWithValue("@Letter2", string.IsNullOrEmpty(letter2) ? DBNull.Value : (object)letter2);
                                cmd.Parameters.AddWithValue("@Letter3", string.IsNullOrEmpty(letter3) ? DBNull.Value : (object)letter3);
                                cmd.Parameters.AddWithValue("@Numbers", numbers);
                                cmd.Parameters.AddWithValue("@CarNumberId", carNumberId);
                                cmd.ExecuteNonQuery();
                            }

                            // 2) الحالة / الوقود / الغاز الطبيعي / الركاب  (رقم الشاسيه لا يتغير)
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE main_vehicle_details
                                SET v_statues = @Status, gas_type = @GasType, passenger = @Passenger, has_natural_gas = @HasNaturalGas
                                WHERE v_id = @VehicleId", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Status", ddlEditStatus.SelectedValue);
                                cmd.Parameters.AddWithValue("@GasType", ddlEditFuelType.SelectedValue);
                                cmd.Parameters.AddWithValue("@Passenger", txtEditPassengers.Text.Trim());
                                cmd.Parameters.AddWithValue("@HasNaturalGas", ddlEditNaturalGas.SelectedValue == "1");
                                cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                                cmd.ExecuteNonQuery();
                            }

                            // 3) نوع الترخيص (الترخيص الحالي فقط)
                            if (ddlEditLicenseType.Enabled && !string.IsNullOrEmpty(ddlEditLicenseType.SelectedValue))
                            {
                                using (SqlCommand cmd = new SqlCommand(@"
                                    UPDATE vehicle_licenses
                                    SET license_type_id = @LicenseTypeId
                                    WHERE license_id = (
                                        SELECT TOP 1 license_id
                                        FROM vehicle_licenses
                                        WHERE vehicle_id = @VehicleId
                                          AND (deleted = 0 OR deleted IS NULL)
                                          AND is_active = 1
                                        ORDER BY issue_date DESC)", conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@LicenseTypeId", Convert.ToInt32(ddlEditLicenseType.SelectedValue));
                                    cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                LoadEditForm(vehicleId);
                WsLoadVehicle(vehicleId);
                BindChassisGrid(gvEditChassis);
                ShowSuccess("تم حفظ تعديلات السيارة بنجاح");
            }
            catch (Exception ex)
            {
                ShowMessage("حدث خطأ أثناء حفظ التعديلات: " + ex.Message);
            }
        }

        protected void BtnCancelEdit_Click(object sender, EventArgs e)
        {
            CloseEditForm();
            lblMessage.Visible = false;
            lblSuccess.Visible = false;
        }

        private void CloseEditForm()
        {
            EditVehicleId = 0;
            EditCarNumberId = 0;
            pnlEditForm.Visible = false;
            WsClear();
        }

        #endregion

        #region Helper Methods

        private void ClearAllData()
        {
            lblCarNumber.Text = "";
            txtType.Text = ""; txtModel.Text = ""; txtYear.Text = ""; txtStatus.Text = "";
            txtChassisView.Text = ""; txtMotorView.Text = ""; txtGasView.Text = "";
            txtPassengersView.Text = ""; txtLicenseTypeView.Text = ""; txtLicenseStartView.Text = "";
            txtLicenseEndView.Text = ""; txtTrafficUnitView.Text = ""; txtCurrentLicenseNumber.Text = "";
            txtNoteView.Text = ""; txtNaturalGasView.Text = ""; txtCarBody.Text = "";
            lblInitialKM.Text = "0";
            lblCurrentKM.Text = "0";
            gvInsurance.DataSource = null; gvInsurance.DataBind();
            gvMaintenance.DataSource = null; gvMaintenance.DataBind();
            gvLicense.DataSource = null; gvLicense.DataBind();
            licenseWarning.Visible = false;
            engineOverhaulRow.Visible = false;
            pnlAlerts.Visible = false;
            rptAlerts.DataSource = null;
            rptAlerts.DataBind();

            ScriptManager.RegisterStartupScript(this, GetType(), "resetCounts",
                "document.getElementById('insuranceCount').textContent = '0'; " +
                "document.getElementById('maintenanceCount').textContent = '0'; " +
                "document.getElementById('licenseCount').textContent = '0';", true);
        }

        private void ShowMessage(string message)
        {
            lblMessage.Text = message;
            lblMessage.Visible = true;
            lblSuccess.Visible = false;
        }

        private void ShowSuccess(string message)
        {
            lblSuccess.Text = message;
            lblSuccess.Visible = true;
            lblMessage.Visible = false;
        }

        #endregion

        #region Maintenance Alerts

        private void CheckMaintenanceAlerts(SqlConnection conn, int vehicleId, int currentOdometer)
        {
            try
            {
                DateTime currentDate = DateTime.Now;

                DataTable alertsDt = new DataTable();
                alertsDt.Columns.Add("ScheduleID", typeof(int));
                alertsDt.Columns.Add("PartName", typeof(string));
                alertsDt.Columns.Add("PartType", typeof(string));
                alertsDt.Columns.Add("MaintenanceType", typeof(string));
                alertsDt.Columns.Add("AlertLevel", typeof(string));
                alertsDt.Columns.Add("AlertMessage", typeof(string));
                alertsDt.Columns.Add("LastServiceDate", typeof(DateTime));
                alertsDt.Columns.Add("LastServiceKM", typeof(int));
                alertsDt.Columns.Add("KMInterval", typeof(int));
                alertsDt.Columns.Add("TimeIntervalMonths", typeof(int));
                alertsDt.Columns.Add("NextDueKM", typeof(int));
                alertsDt.Columns.Add("NextDueDate", typeof(DateTime));
                alertsDt.Columns.Add("RemainingKM", typeof(int));
                alertsDt.Columns.Add("RemainingDays", typeof(int));
                alertsDt.Columns.Add("SortOrder", typeof(int));
                alertsDt.Columns.Add("PrimaryAlert", typeof(string));
                alertsDt.Columns.Add("DueBasedOn", typeof(string));

                var maintenanceSchedules = new Dictionary<string, (int kmInterval, int timeMonths, string partType)>
                {
                    { "بطاريات عدم تكييف", (0, 18, "كهرباء") },
                    { "بطاريات بالتكييف", (0, 12, "كهرباء") },
                    { "الكاوتش", (35000, 0, "إطارات") },
                    { "فلتر الزيت", (5000, 0, "فلاتر") },
                    { "فلتر الوقود", (10000, 0, "فلاتر") },
                    { "فلتر الهواء", (15000, 9, "فلاتر") },
                    { "طقم السيور", (15000, 9, "سيور") },
                    { "طقم كهرباء كامل", (10000, 0, "كهرباء") },
                    { "طرمبة حقن الوقود والرشاشات", (30000, 0, "حقن") },
                    { "طقم ديرباج كامل", (5000, 12, "قير") },
                    { "تيل فرامل أمامي", (2000, 0, "فرامل") },
                    { "تيل فرامل خلفي", (40000, 0, "فرامل") },
                    { "ماستر فرامل عمومى", (50000, 0, "فرامل") },
                    { "عفشة", (50000, 12, "عفشة") }
                };

                foreach (var schedule in maintenanceSchedules)
                {
                    string partName = schedule.Key;
                    int kmInterval = schedule.Value.kmInterval;
                    int timeMonths = schedule.Value.timeMonths;
                    string partType = schedule.Value.partType;

                    int lastServiceKM = 0;
                    DateTime? lastServiceDate = null;

                    string lastServiceQuery = @"
                        SELECT TOP 1 
                            ISNULL(mh.OdometerReading, 0) AS LastKM,
                            mh.ServiceDate AS LastDate
                        FROM MaintenanceHistory mh
                        INNER JOIN VehicleMaintenance vm ON mh.HistoryID = vm.history
                        LEFT JOIN MaintenanceHistoryParts mhp ON mh.HistoryID = mhp.HistoryID
                        LEFT JOIN MaintenanceParts mp ON mhp.PartID = mp.PartID
                        WHERE mh.VehicleID = @VehicleID
                          AND (
                              mp.PartName = @PartName
                              OR vm.MaintenanceType LIKE @PartNameSearch
                          )
                        ORDER BY mh.ServiceDate DESC";

                    using (SqlCommand cmd = new SqlCommand(lastServiceQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@VehicleID", vehicleId);
                        cmd.Parameters.AddWithValue("@PartName", partName);
                        cmd.Parameters.AddWithValue("@PartNameSearch", "%" + partName + "%");

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                lastServiceKM = reader["LastKM"] != DBNull.Value ? Convert.ToInt32(reader["LastKM"]) : 0;
                                lastServiceDate = reader["LastDate"] != DBNull.Value ? Convert.ToDateTime(reader["LastDate"]) : (DateTime?)null;
                            }
                        }
                    }

                    int nextDueKM = 0;
                    DateTime? nextDueDate = null;
                    int remainingKM = 0;
                    int remainingDays = 0;
                    string alertLevel = "success";
                    string alertMessage = "✓ في الموعد المحدد";
                    int sortOrder = 3;
                    string primaryAlert = "ok";
                    string dueBasedOn = "none";

                    bool hasPreviousService = (lastServiceKM > 0 || lastServiceDate.HasValue);

                    if (!hasPreviousService)
                    {
                        alertLevel = "warning";
                        sortOrder = 2;
                        primaryAlert = "no_history";
                        dueBasedOn = "no_history";

                        System.Text.StringBuilder messageBuilder = new System.Text.StringBuilder();
                        messageBuilder.Append("⚠️ لم يتم تسجيل صيانة سابقة - ");

                        bool hasKM = false;

                        if (kmInterval > 0)
                        {
                            nextDueKM = currentOdometer + kmInterval;
                            remainingKM = kmInterval;
                            messageBuilder.Append(string.Format("الصيانة القادمة عند {0:N0} كم (بعد {1:N0} كم)", nextDueKM, kmInterval));
                            hasKM = true;
                        }

                        if (timeMonths > 0)
                        {
                            nextDueDate = currentDate.AddMonths(timeMonths);
                            remainingDays = timeMonths * 30;

                            if (hasKM)
                            {
                                messageBuilder.Append(string.Format(" أو بعد {0} يوم", remainingDays));
                            }
                            else
                            {
                                messageBuilder.Append(string.Format("الصيانة القادمة بعد {0} شهر ({1} يوم)", timeMonths, remainingDays));
                            }
                        }

                        if (!hasKM && timeMonths == 0)
                        {
                            messageBuilder.Append("لا توجد فترات صيانة محددة لهذا الجزء");
                        }

                        alertMessage = messageBuilder.ToString();
                    }
                    else
                    {
                        if (kmInterval > 0 && lastServiceKM > 0)
                        {
                            nextDueKM = lastServiceKM + kmInterval;
                            remainingKM = nextDueKM - currentOdometer;
                        }

                        if (timeMonths > 0 && lastServiceDate.HasValue)
                        {
                            nextDueDate = lastServiceDate.Value.AddMonths(timeMonths);
                            remainingDays = (int)(nextDueDate.Value - currentDate).TotalDays;
                        }

                        if (kmInterval > 0 && lastServiceKM > 0)
                        {
                            if (remainingKM <= 0)
                            {
                                alertLevel = "danger";
                                alertMessage = string.Format("⚠️ تجاوزت المسافة المحددة للصيانة بـ {0:N0} كم - صيانة فورية مطلوبة!", Math.Abs(remainingKM));
                                sortOrder = 1;
                                primaryAlert = "km_overdue";
                                dueBasedOn = "km_overdue";
                            }
                            else if (remainingKM <= 500)
                            {
                                alertLevel = "danger";
                                alertMessage = string.Format("⚠️ صيانة عاجلة! متبقي {0:N0} كم فقط (المسافة الكلية: {1:N0} كم)", remainingKM, kmInterval);
                                sortOrder = 1;
                                primaryAlert = "km_urgent";
                                dueBasedOn = "km_urgent";
                            }
                            else if (remainingKM <= 1000)
                            {
                                alertLevel = "warning";
                                alertMessage = string.Format("⚡ موعد الصيانة يقترب - متبقي {0:N0} كم فقط من أصل {1:N0} كم", remainingKM, kmInterval);
                                sortOrder = 2;
                                primaryAlert = "km_warning";
                                dueBasedOn = "km_warning";
                            }
                            else if (remainingKM <= 2000)
                            {
                                alertLevel = "warning";
                                alertMessage = string.Format("⚡ سيحتاج صيانة قريباً - متبقي {0:N0} كم (المسافة المتبقية {1}%)", remainingKM, (remainingKM * 100 / kmInterval));
                                sortOrder = 2;
                                primaryAlert = "km_notice";
                                dueBasedOn = "km_notice";
                            }
                        }

                        if (timeMonths > 0 && lastServiceDate.HasValue && (primaryAlert == "ok" || primaryAlert == "km_notice"))
                        {
                            if (remainingDays <= 0)
                            {
                                alertLevel = "danger";
                                alertMessage = string.Format("⚠️ تجاوز الموعد الزمني للصيانة بـ {0} يوم - صيانة فورية مطلوبة!", Math.Abs(remainingDays));
                                sortOrder = 1;
                                primaryAlert = "time_overdue";
                                dueBasedOn = "time_overdue";
                            }
                            else if (remainingDays <= 7)
                            {
                                if (primaryAlert != "danger" && primaryAlert != "km_urgent")
                                {
                                    alertLevel = "danger";
                                    alertMessage = string.Format("⚠️ الموعد الزمني يقترب جداً! متبقي {0} يوم فقط", remainingDays);
                                    sortOrder = 1;
                                    primaryAlert = "time_urgent";
                                    dueBasedOn = "time_urgent";
                                }
                            }
                            else if (remainingDays <= 30 && alertLevel != "danger" && alertLevel != "warning")
                            {
                                alertLevel = "warning";
                                alertMessage = string.Format("⚡ الموعد الزمني يقترب - متبقي {0} يوم", remainingDays);
                                sortOrder = 2;
                                primaryAlert = "time_warning";
                                dueBasedOn = "time_warning";
                            }
                        }

                        if (primaryAlert == "ok")
                        {
                            if (kmInterval > 0 && remainingKM > 2000)
                            {
                                alertLevel = "success";
                                alertMessage = string.Format("✓ في الموعد المحدد - متبقي {0:N0} كم حتى الصيانة القادمة عند {1:N0} كم", remainingKM, nextDueKM);
                                primaryAlert = "ok_km";
                                dueBasedOn = "ok_km";
                            }
                            else if (timeMonths > 0 && remainingDays > 30)
                            {
                                alertLevel = "success";
                                alertMessage = string.Format("✓ في الموعد المحدد - متبقي {0} يوم حتى الصيانة القادمة في {1:yyyy-MM-dd}", remainingDays, nextDueDate);
                                primaryAlert = "ok_time";
                                dueBasedOn = "ok_time";
                            }
                        }
                    }

                    DataRow alertRow = alertsDt.NewRow();
                    alertRow["ScheduleID"] = 0;
                    alertRow["PartName"] = partName;
                    alertRow["PartType"] = partType;
                    alertRow["MaintenanceType"] = partName;
                    alertRow["AlertLevel"] = alertLevel;
                    alertRow["AlertMessage"] = alertMessage;
                    alertRow["LastServiceDate"] = lastServiceDate.HasValue ? lastServiceDate.Value : (object)DBNull.Value;
                    alertRow["LastServiceKM"] = lastServiceKM;
                    alertRow["KMInterval"] = kmInterval;
                    alertRow["TimeIntervalMonths"] = timeMonths;
                    alertRow["NextDueKM"] = nextDueKM > 0 ? nextDueKM : 0;
                    alertRow["NextDueDate"] = nextDueDate.HasValue ? nextDueDate.Value : (object)DBNull.Value;
                    alertRow["RemainingKM"] = remainingKM > 0 ? remainingKM : (remainingKM < 0 ? 0 : remainingKM);
                    alertRow["RemainingDays"] = remainingDays > 0 ? remainingDays : 0;
                    alertRow["SortOrder"] = sortOrder;
                    alertRow["PrimaryAlert"] = primaryAlert;
                    alertRow["DueBasedOn"] = dueBasedOn;
                    alertsDt.Rows.Add(alertRow);
                }

                if (alertsDt.Rows.Count == 0)
                {
                    lblNoAlerts.Text = "✓ لا توجد تنبيهات - جميع قطع الغيار في الموعد المحدد";
                    pnlAlerts.Visible = true;
                    lblNoAlerts.Visible = true;
                    rptAlerts.Visible = false;
                }
                else
                {
                    DataView sortedView = alertsDt.DefaultView;
                    sortedView.Sort = "SortOrder ASC, RemainingKM ASC";
                    DataTable sortedAlerts = sortedView.ToTable();

                    rptAlerts.DataSource = sortedAlerts;
                    rptAlerts.DataBind();
                    pnlAlerts.Visible = true;
                    rptAlerts.Visible = true;
                    lblNoAlerts.Visible = false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"خطأ في فحص التنبيهات: {ex.Message}");
                pnlAlerts.Visible = true;
                lblNoAlerts.Visible = true;
                rptAlerts.Visible = false;
                lblNoAlerts.Text = "حدث خطأ في فحص التنبيهات";
            }
        }

        protected void RptAlerts_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
                return;

            DataRowView rowView = (DataRowView)e.Item.DataItem;
            string alertLevel = rowView["AlertLevel"]?.ToString() ?? "success";

            HtmlGenericControl alertItem = (HtmlGenericControl)e.Item.FindControl("alertItem");
            HtmlGenericControl badgeSpan = (HtmlGenericControl)e.Item.FindControl("badgeSpan");
            Label lblLastServiceDate = (Label)e.Item.FindControl("lblLastServiceDate");
            Label lblAlertMessage = (Label)e.Item.FindControl("lblAlertMessage");
            Label lblAlertMessageText = (Label)e.Item.FindControl("lblAlertMessageText");
            Label lblServiceName = (Label)e.Item.FindControl("lblServiceName");
            Label lblKMInterval = (Label)e.Item.FindControl("lblKMInterval");
            Label lblTimeInterval = (Label)e.Item.FindControl("lblTimeInterval");
            Label lblRemainingKM = (Label)e.Item.FindControl("lblRemainingKM");
            Label lblRemainingDays = (Label)e.Item.FindControl("lblRemainingDays");
            Label lblNextDue = (Label)e.Item.FindControl("lblNextDue");
            Label lblMaintenanceType = (Label)e.Item.FindControl("lblMaintenanceType");

            if (lblServiceName != null && rowView["PartName"] != null)
                lblServiceName.Text = rowView["PartName"].ToString();

            if (lblMaintenanceType != null)
            {
                lblMaintenanceType.Visible = true;
                lblMaintenanceType.Text = rowView["PartType"]?.ToString() ?? "";
            }

            if (lblAlertMessageText != null && rowView["AlertMessage"] != null)
            {
                lblAlertMessageText.Text = rowView["AlertMessage"].ToString();
            }

            if (lblLastServiceDate != null)
            {
                if (rowView["LastServiceDate"] is DateTime lastDate && lastDate <= DateTime.Now && lastDate.Year > 2000 && lastDate.Year <= DateTime.Now.Year)
                {
                    lblLastServiceDate.Text = lastDate.ToString("yyyy-MM-dd");
                }
                else
                {
                    lblLastServiceDate.Text = "لم يسبق";
                }
            }

            if (lblKMInterval != null && rowView["KMInterval"] is int kmInterval)
            {
                lblKMInterval.Text = kmInterval > 0 ? $"{kmInterval:N0} كم" : "غير محدد";
            }

            if (lblTimeInterval != null && rowView["TimeIntervalMonths"] is int timeInterval)
            {
                lblTimeInterval.Text = timeInterval > 0 ? $"{timeInterval} شهر" : "غير محدد";
            }

            if (lblRemainingKM != null && rowView["RemainingKM"] is int remainingKM && rowView["KMInterval"] is int kmIntervalVal)
            {
                if (kmIntervalVal > 0)
                {
                    if (remainingKM > 0)
                    {
                        double percentageRemaining = ((double)remainingKM / kmIntervalVal) * 100;
                        lblRemainingKM.Text = $"{remainingKM:N0} كم ({percentageRemaining:F0}%)";

                        if (percentageRemaining <= 10)
                            lblRemainingKM.ForeColor = System.Drawing.Color.Red;
                        else if (percentageRemaining <= 25)
                            lblRemainingKM.ForeColor = System.Drawing.Color.Orange;
                        else
                            lblRemainingKM.ForeColor = System.Drawing.Color.Green;
                    }
                    else if (remainingKM < 0)
                    {
                        lblRemainingKM.Text = $"متجاوز بـ {Math.Abs(remainingKM):N0} كم";
                        lblRemainingKM.ForeColor = System.Drawing.Color.Red;
                        lblRemainingKM.Font.Bold = true;
                    }
                    else
                    {
                        lblRemainingKM.Text = "يحتاج صيانة فورية";
                        lblRemainingKM.ForeColor = System.Drawing.Color.Red;
                        lblRemainingKM.Font.Bold = true;
                    }
                }
                else
                {
                    lblRemainingKM.Text = "غير محدد بالمسافة";
                }
            }

            if (lblRemainingDays != null && rowView["RemainingDays"] is int remainingDays && rowView["TimeIntervalMonths"] is int timeIntervalVal)
            {
                if (timeIntervalVal > 0)
                {
                    if (remainingDays > 0)
                    {
                        double percentageRemaining = ((double)remainingDays / (timeIntervalVal * 30)) * 100;
                        lblRemainingDays.Text = $"{remainingDays} يوم ({percentageRemaining:F0}%)";

                        if (remainingDays <= 7)
                            lblRemainingDays.ForeColor = System.Drawing.Color.Red;
                        else if (remainingDays <= 30)
                            lblRemainingDays.ForeColor = System.Drawing.Color.Orange;
                        else
                            lblRemainingDays.ForeColor = System.Drawing.Color.Green;
                    }
                    else if (remainingDays < 0)
                    {
                        lblRemainingDays.Text = $"متجاوز بـ {Math.Abs(remainingDays)} يوم";
                        lblRemainingDays.ForeColor = System.Drawing.Color.Red;
                        lblRemainingDays.Font.Bold = true;
                    }
                    else
                    {
                        lblRemainingDays.Text = "يحتاج صيانة فورية";
                        lblRemainingDays.ForeColor = System.Drawing.Color.Red;
                        lblRemainingDays.Font.Bold = true;
                    }
                }
                else
                {
                    lblRemainingDays.Text = "غير محدد بالزمن";
                }
            }

            if (lblNextDue != null)
            {
                string nextDueInfo = "";
                int kmIntervalVal2 = rowView["KMInterval"] as int? ?? 0;
                int nextDueKMVal = rowView["NextDueKM"] as int? ?? 0;

                if (kmIntervalVal2 > 0 && nextDueKMVal > 0)
                {
                    nextDueInfo = $"{nextDueKMVal:N0} كم";
                }

                if (rowView["NextDueDate"] is DateTime nextDate && nextDate > DateTime.Now && nextDate.Year > 2000)
                {
                    if (!string.IsNullOrEmpty(nextDueInfo))
                        nextDueInfo += " أو ";

                    nextDueInfo += $"{nextDate:yyyy-MM-dd}";

                    int daysUntil = (int)(nextDate - DateTime.Now).TotalDays;
                    if (daysUntil > 0 && daysUntil <= 30)
                    {
                        nextDueInfo += $" (بعد {daysUntil} يوم)";
                    }
                }

                lblNextDue.Text = !string.IsNullOrEmpty(nextDueInfo) ? nextDueInfo : "غير محدد";
            }

            if (alertItem != null)
            {
                switch (alertLevel)
                {
                    case "danger":
                        alertItem.Attributes["class"] = "alert-item mb-3";
                        alertItem.Style.Add("border-right-color", "#dc3545");
                        alertItem.Style.Add("background-color", "#fff5f5");
                        break;
                    case "warning":
                        alertItem.Attributes["class"] = "alert-item alert-item-warning mb-3";
                        alertItem.Style.Add("border-right-color", "#ffc107");
                        alertItem.Style.Add("background-color", "#fffbf0");
                        break;
                    default:
                        alertItem.Attributes["class"] = "alert-item alert-item-success mb-3";
                        alertItem.Style.Add("border-right-color", "#28a745");
                        alertItem.Style.Add("background-color", "#f0fff4");
                        break;
                }
            }

            if (badgeSpan != null)
            {
                switch (alertLevel)
                {
                    case "danger":
                        badgeSpan.Attributes["class"] = "badge badge-danger";
                        break;
                    case "warning":
                        badgeSpan.Attributes["class"] = "badge badge-warning";
                        break;
                    default:
                        badgeSpan.Attributes["class"] = "badge badge-success";
                        break;
                }
            }
        }

        protected string GetMaintenanceStatus(object nextDateObj, object nextOdometerObj)
        {
            if (nextDateObj != DBNull.Value && nextDateObj != null)
            {
                DateTime nextDate = Convert.ToDateTime(nextDateObj);
                int daysUntil = (nextDate - DateTime.Now).Days;

                if (daysUntil < 0)
                    return "status-expired";
                else if (daysUntil <= 7)
                    return "status-warning";
                else
                    return "status-active";
            }
            return "status-active";
        }

        protected string GetMaintenanceStatusText(object nextDateObj, object nextOdometerObj)
        {
            if (nextDateObj != DBNull.Value && nextDateObj != null)
            {
                DateTime nextDate = Convert.ToDateTime(nextDateObj);
                int daysUntil = (nextDate - DateTime.Now).Days;

                if (daysUntil < 0)
                    return "منتهية";
                else if (daysUntil <= 7)
                    return "قريبة";
                else
                    return "جيدة";
            }
            return "غير محدد";
        }

        #endregion

        #region Workspace for the edit section (التراخيص / التأمين / الصيانة)

        private void WsEnsureInit()
        {
            if (ViewState["WsInit"] != null) return;
            ViewState["WsInit"] = true;
            LoadWsDropDowns();
            LoadPartsToViewState();
            SetDefaultDates();
        }

        public void WsLoadVehicle(int vehicleId)
        {
            WsEnsureInit();
            WsHideMessages();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    int carNumberId = 0;
                    string display = "";
                    string chassis = "";
                    string q = @"SELECT mvd.v_num, mvd.chassis, " + CarDisplaySql + @" AS car_display
                                 FROM main_vehicle_details mvd
                                 INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                                 WHERE mvd.v_id = @V";
                    using (SqlCommand cmd = new SqlCommand(q, conn))
                    {
                        cmd.Parameters.Add("@V", SqlDbType.Int).Value = vehicleId;
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                carNumberId = Convert.ToInt32(r["v_num"]);
                                display = Convert.ToString(r["car_display"]).Trim();
                                chassis = Convert.ToString(r["chassis"]).Trim();
                            }
                        }
                    }

                    if (carNumberId == 0)
                    {
                        WsClear();
                        WsShowMessage("لا توجد بيانات للسيارة المحددة");
                        return;
                    }

                    _wsVehicleId = vehicleId;
                    _wsCarNumberId = carNumberId;

                    ResetForms();
                    ShowVehiclePanels(true);
                    lblWsCarNumber.Text = display;
                    lblChassisInfo.Text = chassis;
                    SetActiveTab("tabLicense");

                    int workOrderKM = GetLastWorkOrderKilometer(carNumberId);
                    lblCurrentOdometer.Text = workOrderKM.ToString("N0");
                    ViewState["LastWorkOrderKM"] = workOrderKM;

                    WsLoadEngineOverhaulInfo(conn);
                    LoadStatistics(conn);
                    WsLoadCurrentLicense(conn);
                    LoadLicenseHistory(conn);
                    WsLoadMandatoryInsurance(conn);
                    LoadInsuranceHistory(conn);
                    LoadMaintenanceHistory(conn);

                    WsShowSuccess("تم العثور على السيارة");
                }
            }
            catch (Exception ex)
            {
                WsShowMessage("حدث خطأ: " + ex.Message);
            }
        }

        public void WsClear()
        {
            _wsVehicleId = 0;
            _wsCarNumberId = 0;
            ShowVehiclePanels(false);
            WsHideMessages();
        }

        private void ShowVehiclePanels(bool visible)
        {
            pnlVehicleInfo.Visible = visible;
            pnlCurrentOdometer.Visible = visible;
            pnlEngineOverhaul.Visible = visible;
            pnlStatistics.Visible = visible;
            pnlTabs.Visible = visible;
        }

        private void ResetForms()
        {
            ClearLicenseForm();
            pnlLicenseForm.Visible = false;
            pnlActiveLicenseWarning.Visible = false;
            pnlCurrentLicense.Visible = false;
            pnlMandatoryInsuranceInfo.Visible = false;
            ClearInsuranceForm();
            ClearMaintenanceForm();
            txtEngineOverhaulDate.Text = "";
            txtEngineOverhaulOdometer.Text = "";
            txtEngineOverhaulCost.Text = "";
            txtEngineOverhaulNotes.Text = "";
            gvLicenseHistory.PageIndex = 0;
            gvInsuranceHistory.PageIndex = 0;
            gvMaintenanceHistory.PageIndex = 0;
            SetDefaultDates();
        }

        private void SetActiveTab(string tabId)
        {
            ViewState["ActiveTab"] = tabId;
            hfActiveTab.Value = tabId;
        }

        private void SetDefaultDates()
        {
            txtIssueDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            txtExpiryDate.Text = DateTime.Now.AddYears(1).ToString("yyyy-MM-dd");
            txtInsuranceStartDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            txtInsuranceEndDate.Text = DateTime.Now.AddYears(1).ToString("yyyy-MM-dd");
            txtMaintenanceDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
        }

        private void RefreshCounts()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT
                      (SELECT COUNT(*) FROM vehicle_licenses WHERE vehicle_id = @V AND (deleted = 0 OR deleted IS NULL)),
                      (SELECT COUNT(*) FROM car_insurance ci INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                         WHERE vi.vehicle_id = @V
                           AND (ci.insurance_name = N'تأمين شامل' OR ci.insurance_name = N'تأمين تاملي' OR ci.insurance_name IS NULL)
                           AND (ci.deleted = 0 OR ci.deleted IS NULL)),
                      (SELECT COUNT(*) FROM MaintenanceHistory WHERE VehicleID = @V)", conn))
                {
                    cmd.Parameters.Add("@V", SqlDbType.Int).Value = _wsVehicleId;
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            lblLicenseCount.Text = Convert.ToString(r[0]);
                            lblInsuranceCount.Text = Convert.ToString(r[1]);
                            lblMaintenanceTabCount.Text = Convert.ToString(r[2]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error refreshing counts: {ex.Message}");
            }
        }

        #endregion

        #region Lookups

        private void LoadPartsToViewState()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    SqlDataAdapter da = new SqlDataAdapter("SELECT PartID, PartName FROM MaintenanceParts ORDER BY PartName", conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    var partsList = new List<object>();
                    foreach (DataRow row in dt.Rows)
                        partsList.Add(new { id = row["PartID"].ToString(), name = row["PartName"].ToString() });

                    ViewState["PartsData"] = new JavaScriptSerializer().Serialize(partsList);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading parts: {ex.Message}");
                ViewState["PartsData"] = "[]";
            }
        }

        private void LoadWsDropDowns()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                SqlDataAdapter da = new SqlDataAdapter("SELECT id_LT, type FROM v_license_type WHERE is_active = 1 ORDER BY type", conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                ddlLicenseType.DataSource = dt;
                ddlLicenseType.DataTextField = "type";
                ddlLicenseType.DataValueField = "id_LT";
                ddlLicenseType.DataBind();
                ddlLicenseType.Items.Insert(0, new ListItem("-- اختر نوع الترخيص --", ""));

                da = new SqlDataAdapter("SELECT id_TF, name FROM traffic_unit WHERE is_active = 1 ORDER BY name", conn);
                dt = new DataTable();
                da.Fill(dt);
                ddlTrafficUnit.DataSource = dt;
                ddlTrafficUnit.DataTextField = "name";
                ddlTrafficUnit.DataValueField = "id_TF";
                ddlTrafficUnit.DataBind();
                ddlTrafficUnit.Items.Insert(0, new ListItem("-- اختر وحدة المرور --", ""));

                string companiesQuery = "SELECT DISTINCT company_name FROM car_insurance WHERE company_name IS NOT NULL AND company_name != '' ORDER BY company_name";

                da = new SqlDataAdapter(companiesQuery, conn);
                dt = new DataTable();
                da.Fill(dt);
                ddlInsuranceCompany.DataSource = dt;
                ddlInsuranceCompany.DataTextField = "company_name";
                ddlInsuranceCompany.DataValueField = "company_name";
                ddlInsuranceCompany.DataBind();
                ddlInsuranceCompany.Items.Insert(0, new ListItem("-- اختر شركة التأمين --", ""));

                // شركة التأمين الإجباري: from the insurance_companies table (active companies only)
                da = new SqlDataAdapter("SELECT company_name FROM insurance_companies WHERE is_active = 1 ORDER BY company_name", conn);
                dt = new DataTable();
                da.Fill(dt);
                ddlMandatoryInsurance.DataSource = dt;
                ddlMandatoryInsurance.DataTextField = "company_name";
                ddlMandatoryInsurance.DataValueField = "company_name";
                ddlMandatoryInsurance.DataBind();
                ddlMandatoryInsurance.Items.Insert(0, new ListItem("-- اختر شركة التأمين --", ""));
            }
        }

        #endregion

        #region Engine overhaul

        private void WsLoadEngineOverhaulInfo(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT EngineOverhaulDate, EngineOverhaulOdometer, EngineOverhaulCost, EngineOverhaulNotes
                    FROM main_vehicle_details
                    WHERE v_id = @VehicleID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleID", _wsVehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read() && reader["EngineOverhaulDate"] != DBNull.Value)
                        {
                            DateTime overhaulDate = Convert.ToDateTime(reader["EngineOverhaulDate"]);
                            txtEngineOverhaulDate.Text = overhaulDate.ToString("yyyy-MM-dd");

                            if (reader["EngineOverhaulOdometer"] != DBNull.Value)
                                txtEngineOverhaulOdometer.Text = Convert.ToInt32(reader["EngineOverhaulOdometer"]).ToString();

                            if (reader["EngineOverhaulCost"] != DBNull.Value)
                                txtEngineOverhaulCost.Text = Convert.ToDecimal(reader["EngineOverhaulCost"]).ToString("N2");

                            if (reader["EngineOverhaulNotes"] != DBNull.Value)
                                txtEngineOverhaulNotes.Text = reader["EngineOverhaulNotes"].ToString();

                            int currentOdometer = ViewState["LastWorkOrderKM"] != null ? Convert.ToInt32(ViewState["LastWorkOrderKM"]) : 0;

                            int odometerAtOverhaul = 0;
                            if (!string.IsNullOrEmpty(txtEngineOverhaulOdometer.Text))
                                int.TryParse(txtEngineOverhaulOdometer.Text, out odometerAtOverhaul);

                            int kmSinceOverhaul = currentOdometer - odometerAtOverhaul;

                            string statusMessage;
                            string statusColor;
                            string statusClass;

                            if (kmSinceOverhaul <= 0)
                            {
                                statusMessage = "✅ تم إجراء عمرة الموتور مؤخراً";
                                statusColor = "#4caf50";
                                statusClass = "overhaul-good";
                            }
                            else if (kmSinceOverhaul <= 50000)
                            {
                                statusMessage = $"🟢 حالة الموتور جيدة - تم قطع {kmSinceOverhaul:N0} كم منذ العمرة";
                                statusColor = "#4caf50";
                                statusClass = "overhaul-good";
                            }
                            else if (kmSinceOverhaul <= 100000)
                            {
                                statusMessage = $"🟡 يحتاج إلى متابعة - تم قطع {kmSinceOverhaul:N0} كم منذ العمرة";
                                statusColor = "#ff9800";
                                statusClass = "overhaul-info-text";
                            }
                            else
                            {
                                statusMessage = $"🔴 يحتاج إلى عمرة جديدة - تم قطع {kmSinceOverhaul:N0} كم منذ العمرة";
                                statusColor = "#f44336";
                                statusClass = "overhaul-warning-text";
                            }

                            lblWsOverhaulStatus.Text = statusMessage;
                            lblWsOverhaulStatus.Style["color"] = statusColor;
                            divOverhaulStatus.Attributes["class"] = $"overhaul-status {statusClass}";
                        }
                        else
                        {
                            lblWsOverhaulStatus.Text = "⚠️ لم يتم تسجيل عمرة موتور لهذه السيارة";
                            lblWsOverhaulStatus.Style["color"] = "#ff9800";
                            divOverhaulStatus.Attributes["class"] = "overhaul-status overhaul-info-text";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading overhaul info: {ex.Message}");
            }
        }

        protected void BtnSaveEngineOverhaul_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabMaintenance");
            try
            {
                if (_wsVehicleId == 0) { WsShowMessage("الرجاء اختيار السيارة أولاً"); return; }

                if (string.IsNullOrEmpty(txtEngineOverhaulDate.Text) || string.IsNullOrEmpty(txtEngineOverhaulOdometer.Text))
                {
                    WsShowMessage("الرجاء إدخال تاريخ وقراءة عداد العمرة");
                    return;
                }

                DateTime overhaulDate = Convert.ToDateTime(txtEngineOverhaulDate.Text);
                int engineOverhaulOdometer = Convert.ToInt32(txtEngineOverhaulOdometer.Text);
                decimal overhaulCost = string.IsNullOrEmpty(txtEngineOverhaulCost.Text) ? 0 : Convert.ToDecimal(txtEngineOverhaulCost.Text);
                string overhaulNotes = txtEngineOverhaulNotes.Text.Trim();

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string updateQuery = @"
                        UPDATE main_vehicle_details 
                        SET EngineOverhaulDate = @OverhaulDate,
                            EngineOverhaulOdometer = @OverhaulOdometer,
                            EngineOverhaulCost = @OverhaulCost,
                            EngineOverhaulNotes = @OverhaulNotes
                        WHERE v_id = @VehicleID";

                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@OverhaulDate", overhaulDate);
                        cmd.Parameters.AddWithValue("@OverhaulOdometer", engineOverhaulOdometer);
                        cmd.Parameters.AddWithValue("@OverhaulCost", overhaulCost);
                        cmd.Parameters.AddWithValue("@OverhaulNotes", string.IsNullOrEmpty(overhaulNotes) ? DBNull.Value : (object)overhaulNotes);
                        cmd.Parameters.AddWithValue("@VehicleID", _wsVehicleId);

                        if (cmd.ExecuteNonQuery() > 0)
                        {
                            WsShowSuccess("تم تسجيل بيانات عمرة الموتور بنجاح");
                            WsLoadEngineOverhaulInfo(conn);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                WsShowMessage("حدث خطأ: " + ex.Message);
            }
        }

        protected void BtnClearEngineOverhaul_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabMaintenance");
            try
            {
                if (_wsVehicleId == 0) { WsShowMessage("الرجاء اختيار السيارة أولاً"); return; }

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string updateQuery = @"
                        UPDATE main_vehicle_details 
                        SET EngineOverhaulDate = NULL,
                            EngineOverhaulOdometer = NULL,
                            EngineOverhaulCost = NULL,
                            EngineOverhaulNotes = NULL
                        WHERE v_id = @VehicleID";

                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@VehicleID", _wsVehicleId);
                        cmd.ExecuteNonQuery();
                    }
                }

                txtEngineOverhaulDate.Text = "";
                txtEngineOverhaulOdometer.Text = "";
                txtEngineOverhaulCost.Text = "";
                txtEngineOverhaulNotes.Text = "";
                lblWsOverhaulStatus.Text = "⚠️ لم يتم تسجيل عمرة موتور لهذه السيارة";
                lblWsOverhaulStatus.Style["color"] = "#ff9800";
                divOverhaulStatus.Attributes["class"] = "overhaul-status overhaul-info-text";
                WsShowSuccess("تم مسح بيانات عمرة الموتور");
            }
            catch (Exception ex)
            {
                WsShowMessage("حدث خطأ: " + ex.Message);
            }
        }

        #endregion

        #region Statistics

        private void LoadStatistics(SqlConnection conn)
        {
            try
            {
                string statsQuery = @"
                    SELECT ISNULL(SUM(mh.Cost), 0) AS TotalCost, COUNT(mh.HistoryID) AS MaintenanceCount
                    FROM MaintenanceHistory mh WHERE mh.VehicleID = @VehicleID";

                using (SqlCommand cmd = new SqlCommand(statsQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleID", _wsVehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            decimal totalCost = reader["TotalCost"] != DBNull.Value ? Convert.ToDecimal(reader["TotalCost"]) : 0;
                            lblTotalCost.Text = totalCost.ToString("N2");
                            lblMaintenanceCount.Text = Convert.ToInt32(reader["MaintenanceCount"]).ToString();
                        }
                        else
                        {
                            lblTotalCost.Text = "0";
                            lblMaintenanceCount.Text = "0";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading statistics: {ex.Message}");
                lblTotalCost.Text = "0";
                lblMaintenanceCount.Text = "0";
            }
        }

        #endregion

        #region License

        private void WsLoadCurrentLicense(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT TOP 1 
                        vl.license_id, vl.license_number, lt.type AS license_type,
                        vl.issue_date, vl.expiry_date,
                        tu.name AS traffic_unit,
                        vl.renewal_cost, vl.registration_number, vl.notes
                    FROM vehicle_licenses vl
                    LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
                    WHERE vl.vehicle_id = @VehicleId AND (vl.deleted = 0 OR vl.deleted IS NULL)
                    ORDER BY vl.issue_date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _wsVehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int licenseId = Convert.ToInt32(reader["license_id"]);
                            ViewState["CurrentLicenseId"] = licenseId;

                            lblCurrentLicenseNumber.Text = reader["license_number"]?.ToString() ?? "-";
                            lblCurrentLicenseType.Text = reader["license_type"]?.ToString() ?? "-";
                            lblCurrentIssueDate.Text = reader["issue_date"] != DBNull.Value ?
                                Convert.ToDateTime(reader["issue_date"]).ToString("yyyy-MM-dd") : "-";

                            DateTime expiryDate = Convert.ToDateTime(reader["expiry_date"]);
                            lblCurrentExpiryDate.Text = expiryDate.ToString("yyyy-MM-dd");

                            lblCurrentTrafficUnit.Text = reader["traffic_unit"]?.ToString() ?? "-";
                            lblCurrentRenewCost.Text = reader["renewal_cost"] != DBNull.Value ?
                                Convert.ToDecimal(reader["renewal_cost"]).ToString("N2") + " ج.م" : "-";
                            lblCurrentRegistrationNumber.Text = reader["registration_number"]?.ToString() ?? "-";
                            lblCurrentNotes.Text = reader["notes"]?.ToString() ?? "-";

                            pnlCurrentLicense.Visible = true;

                            if (expiryDate > DateTime.Now)
                            {
                                pnlActiveLicenseWarning.Visible = true;
                                lblActiveLicenseWarning.Text = "⚠️ يوجد ترخيص ساري حتى " + expiryDate.ToString("yyyy-MM-dd") +
                                    ". لا يمكن إضافة ترخيص جديد إلا بعد انتهاء الترخيص الحالي.";
                                btnNewLicense.Visible = false;
                            }
                            else
                            {
                                pnlActiveLicenseWarning.Visible = false;
                                btnNewLicense.Visible = true;
                            }
                        }
                        else
                        {
                            pnlCurrentLicense.Visible = false;
                            pnlMandatoryInsuranceInfo.Visible = false;
                            pnlActiveLicenseWarning.Visible = false;
                            btnNewLicense.Visible = true;
                            ViewState["CurrentLicenseId"] = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading current license: {ex.Message}");
                pnlCurrentLicense.Visible = false;
            }
        }

        private void WsLoadMandatoryInsurance(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT TOP 1 ci.company_name, ci.cost, ci.notes
                    FROM car_insurance ci
                    INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @VehicleId 
                      AND ci.insurance_name = N'تأمين إجباري'
                      AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.reg_date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _wsVehicleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            pnlMandatoryInsuranceInfo.Visible = true;
                            lblMandatoryInsuranceCompany.Text = reader["company_name"]?.ToString() ?? "-";
                            lblMandatoryInsuranceCost.Text = reader["cost"] != DBNull.Value ?
                                Convert.ToDecimal(reader["cost"]).ToString("N2") + " ج.م" : "-";
                            lblMandatoryInsuranceNotes.Text = reader["notes"]?.ToString() ?? "-";
                        }
                        else
                        {
                            pnlMandatoryInsuranceInfo.Visible = false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading mandatory insurance: {ex.Message}");
                pnlMandatoryInsuranceInfo.Visible = false;
            }
        }

        private void LoadLicenseHistory(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT 
                        vl.license_id, vl.license_number, lt.type AS license_type,
                        vl.issue_date, vl.expiry_date,
                        tu.name AS traffic_unit, vl.renewal_cost, vl.registration_number,
                        vl.notes,
                        (SELECT TOP 1 ci.company_name 
                         FROM car_insurance ci
                         INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                         WHERE vi.vehicle_id = vl.vehicle_id AND ci.insurance_name = N'تأمين إجباري'
                         ORDER BY ci.reg_date DESC) AS mandatory_insurance
                    FROM vehicle_licenses vl
                    LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
                    WHERE vl.vehicle_id = @VehicleId AND (vl.deleted = 0 OR vl.deleted IS NULL)
                    ORDER BY vl.issue_date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _wsVehicleId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvLicenseHistory.DataSource = dt;
                    gvLicenseHistory.DataBind();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading license history: {ex.Message}");
            }
        }

        protected void BtnNewLicense_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabLicense");
            if (!CanAddNewLicense())
            {
                WsShowMessage("❌ لا يمكن إضافة ترخيص جديد. يوجد ترخيص ساري حتى تاريخ لاحق.");
                return;
            }
            pnlLicenseForm.Visible = true;
            btnNewLicense.Visible = false;
            lblFormTitle.Text = "إضافة ترخيص جديد";
            ClearLicenseForm();
        }

        private bool CanAddNewLicense()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT COUNT(*) FROM vehicle_licenses 
                    WHERE vehicle_id = @VehicleId AND expiry_date > GETDATE() AND (deleted = 0 OR deleted IS NULL)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _wsVehicleId);
                    conn.Open();
                    return Convert.ToInt32(cmd.ExecuteScalar()) == 0;
                }
            }
        }

        protected void BtnSaveLicense_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabLicense");
            try
            {
                if (_wsVehicleId == 0) { WsShowMessage("الرجاء اختيار السيارة أولاً"); return; }

                if (!CanAddNewLicense())
                {
                    WsShowMessage("❌ لا يمكن إضافة ترخيص جديد. يوجد ترخيص ساري حتى تاريخ لاحق.");
                    return;
                }

                if (!ValidateLicenseForm()) return;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            DateTime issueDate = DateTime.Parse(txtIssueDate.Text);
                            DateTime expiryDate = DateTime.Parse(txtExpiryDate.Text);

                            string insertLicenseQuery = @"
                                INSERT INTO vehicle_licenses (
                                    vehicle_id, license_number, license_type_id, issue_date, expiry_date,
                                    traffic_unit_id, renewal_cost, registration_number,
                                    technical_inspection_date, technical_inspection_expiry,
                                    notes, is_active)
                                VALUES (
                                    @VehicleId, @LicenseNumber, @LicenseTypeId, @IssueDate, @ExpiryDate,
                                    @TrafficUnitId, @RenewalCost, @RegistrationNumber,
                                    @TechInspectionDate, @TechInspectionExpiry,
                                    @Notes, 1);
                                SELECT SCOPE_IDENTITY();";

                            using (SqlCommand cmd = new SqlCommand(insertLicenseQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@VehicleId", _wsVehicleId);
                                cmd.Parameters.AddWithValue("@LicenseNumber", txtLicenseNumber.Text.Trim());
                                cmd.Parameters.AddWithValue("@LicenseTypeId", string.IsNullOrEmpty(ddlLicenseType.SelectedValue) ? DBNull.Value : (object)Convert.ToInt32(ddlLicenseType.SelectedValue));
                                cmd.Parameters.AddWithValue("@IssueDate", issueDate);
                                cmd.Parameters.AddWithValue("@ExpiryDate", expiryDate);
                                cmd.Parameters.AddWithValue("@TrafficUnitId", string.IsNullOrEmpty(ddlTrafficUnit.SelectedValue) ? DBNull.Value : (object)Convert.ToInt32(ddlTrafficUnit.SelectedValue));
                                cmd.Parameters.AddWithValue("@RenewalCost", string.IsNullOrEmpty(txtRenewCost.Text) ? DBNull.Value : (object)Convert.ToDecimal(txtRenewCost.Text));
                                cmd.Parameters.AddWithValue("@RegistrationNumber", string.IsNullOrEmpty(txtRegistrationNumber.Text) ? DBNull.Value : (object)txtRegistrationNumber.Text.Trim());
                                cmd.Parameters.AddWithValue("@TechInspectionDate", string.IsNullOrEmpty(txtTechInspectionDate.Text) ? DBNull.Value : (object)DateTime.Parse(txtTechInspectionDate.Text));
                                cmd.Parameters.AddWithValue("@TechInspectionExpiry", string.IsNullOrEmpty(txtTechInspectionExpiry.Text) ? DBNull.Value : (object)DateTime.Parse(txtTechInspectionExpiry.Text));
                                cmd.Parameters.AddWithValue("@Notes", string.IsNullOrEmpty(txtLicenseNotes.Text) ? DBNull.Value : (object)txtLicenseNotes.Text.Trim());
                                cmd.ExecuteScalar();
                            }

                            bool withInsurance = !string.IsNullOrEmpty(ddlMandatoryInsurance.SelectedValue);
                            if (withInsurance)
                                SaveMandatoryInsurance(conn, transaction, _wsVehicleId, issueDate, expiryDate);

                            transaction.Commit();

                            WsShowSuccess("✅ تم حفظ الترخيص" + (withInsurance ? " والتأمين الإجباري" : "") + " بنجاح");
                            ClearLicenseForm();
                            WsLoadCurrentLicense(conn);
                            LoadLicenseHistory(conn);
                            WsLoadMandatoryInsurance(conn);
                            pnlLicenseForm.Visible = false;
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                WsShowMessage("❌ حدث خطأ أثناء حفظ البيانات: " + ex.Message);
            }
        }

        private void SaveMandatoryInsurance(SqlConnection conn, SqlTransaction transaction, int vehicleId, DateTime issueDate, DateTime expiryDate)
        {
            string insertInsurance = @"
                INSERT INTO car_insurance (
                    company_name, insurance_name, start_date, end_date, cost, notes, reg_date, deleted, hide
                ) VALUES (
                    @CompanyName, N'تأمين إجباري', @StartDate, @EndDate, @Cost, @Notes, GETDATE(), 0, 0
                );
                SELECT SCOPE_IDENTITY();";

            int insuranceId;
            using (SqlCommand cmd = new SqlCommand(insertInsurance, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@CompanyName", ddlMandatoryInsurance.SelectedValue);
                cmd.Parameters.AddWithValue("@StartDate", issueDate);
                cmd.Parameters.AddWithValue("@EndDate", expiryDate);
                cmd.Parameters.AddWithValue("@Cost", string.IsNullOrEmpty(txtMandatoryInsuranceCost.Text) ? 0 : Convert.ToDecimal(txtMandatoryInsuranceCost.Text));
                cmd.Parameters.AddWithValue("@Notes", string.IsNullOrEmpty(txtMandatoryInsuranceNotes.Text) ? DBNull.Value : (object)txtMandatoryInsuranceNotes.Text.Trim());
                insuranceId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            using (SqlCommand cmd = new SqlCommand("INSERT INTO vehicle_insurance (vehicle_id, insurance_id) VALUES (@VehicleId, @InsuranceId)", conn, transaction))
            {
                cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                cmd.Parameters.AddWithValue("@InsuranceId", insuranceId);
                cmd.ExecuteNonQuery();
            }
        }

        private bool ValidateLicenseForm()
        {
            if (string.IsNullOrEmpty(txtLicenseNumber.Text)) { WsShowMessage("❌ الرجاء إدخال رقم الترخيص"); return false; }
            if (ddlLicenseType.SelectedValue == "") { WsShowMessage("❌ الرجاء اختيار نوع الترخيص"); return false; }
            if (string.IsNullOrEmpty(txtIssueDate.Text)) { WsShowMessage("❌ الرجاء إدخال تاريخ الإصدار"); return false; }
            if (string.IsNullOrEmpty(txtExpiryDate.Text)) { WsShowMessage("❌ الرجاء إدخال تاريخ الانتهاء"); return false; }

            if (DateTime.Parse(txtExpiryDate.Text) <= DateTime.Parse(txtIssueDate.Text))
            {
                WsShowMessage("❌ تاريخ الانتهاء يجب أن يكون بعد تاريخ الإصدار");
                return false;
            }
            return true;
        }

        protected void BtnCancelForm_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabLicense");
            pnlLicenseForm.Visible = false;
            btnNewLicense.Visible = true;
            ClearLicenseForm();
        }

        private void ClearLicenseForm()
        {
            txtLicenseNumber.Text = "";
            ddlLicenseType.ClearSelection();
            txtIssueDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            txtExpiryDate.Text = DateTime.Now.AddYears(1).ToString("yyyy-MM-dd");
            ddlTrafficUnit.ClearSelection();
            txtRenewCost.Text = "";
            txtRegistrationNumber.Text = "";
            txtTechInspectionDate.Text = "";
            txtTechInspectionExpiry.Text = "";
            txtLicenseNotes.Text = "";
            ddlMandatoryInsurance.ClearSelection();
            txtMandatoryInsuranceCost.Text = "";
            txtMandatoryInsuranceNotes.Text = "";
        }

        protected void ViewLicense_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabLicense");
            LinkButton btn = (LinkButton)sender;
            int licenseId = Convert.ToInt32(btn.CommandArgument);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string licenseQuery = @"
                    SELECT vl.license_number, lt.type AS license_type,
                           vl.issue_date, vl.expiry_date,
                           tu.name AS traffic_unit, vl.renewal_cost, vl.registration_number,
                           vl.technical_inspection_date, vl.technical_inspection_expiry,
                           vl.notes
                    FROM vehicle_licenses vl
                    LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
                    WHERE vl.license_id = @LicenseId";

                string licenseNumber = "", licenseType = "", issueDate = "", expiryDate = "", trafficUnit = "", renewalCost = "0";
                string registrationNumber = "", techInspectionDate = "", techInspectionExpiry = "", notes = "";

                using (SqlCommand cmd = new SqlCommand(licenseQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@LicenseId", licenseId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            licenseNumber = reader["license_number"]?.ToString() ?? "-";
                            licenseType = reader["license_type"]?.ToString() ?? "-";
                            issueDate = reader["issue_date"] != DBNull.Value ? Convert.ToDateTime(reader["issue_date"]).ToString("yyyy-MM-dd") : "-";
                            expiryDate = reader["expiry_date"] != DBNull.Value ? Convert.ToDateTime(reader["expiry_date"]).ToString("yyyy-MM-dd") : "-";
                            trafficUnit = reader["traffic_unit"]?.ToString() ?? "-";
                            renewalCost = reader["renewal_cost"] != DBNull.Value ? Convert.ToDecimal(reader["renewal_cost"]).ToString("N2") : "0";
                            registrationNumber = reader["registration_number"]?.ToString() ?? "-";
                            techInspectionDate = reader["technical_inspection_date"] != DBNull.Value ? Convert.ToDateTime(reader["technical_inspection_date"]).ToString("yyyy-MM-dd") : "-";
                            techInspectionExpiry = reader["technical_inspection_expiry"] != DBNull.Value ? Convert.ToDateTime(reader["technical_inspection_expiry"]).ToString("yyyy-MM-dd") : "-";
                            notes = reader["notes"]?.ToString() ?? "-";
                        }
                    }
                }

                string insuranceCompany = "", insuranceCost = "0", insuranceNotes = "", insuranceStartDate = "", insuranceEndDate = "";

                string insuranceQuery = @"
                    SELECT TOP 1 ci.company_name, ci.cost, ci.notes, ci.start_date, ci.end_date
                    FROM car_insurance ci
                    INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = (SELECT vehicle_id FROM vehicle_licenses WHERE license_id = @LicenseId)
                      AND ci.insurance_name = N'تأمين إجباري'
                    ORDER BY ci.reg_date DESC";

                using (SqlCommand insuranceCmd = new SqlCommand(insuranceQuery, conn))
                {
                    insuranceCmd.Parameters.AddWithValue("@LicenseId", licenseId);
                    using (SqlDataReader r = insuranceCmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            insuranceCompany = r["company_name"]?.ToString() ?? "-";
                            insuranceCost = r["cost"] != DBNull.Value ? Convert.ToDecimal(r["cost"]).ToString("N2") : "0";
                            insuranceNotes = r["notes"]?.ToString() ?? "-";
                            insuranceStartDate = r["start_date"] != DBNull.Value ? Convert.ToDateTime(r["start_date"]).ToString("yyyy-MM-dd") : "-";
                            insuranceEndDate = r["end_date"] != DBNull.Value ? Convert.ToDateTime(r["end_date"]).ToString("yyyy-MM-dd") : "-";
                        }
                    }
                }

                var data = new
                {
                    license_number = licenseNumber,
                    license_type = licenseType,
                    issue_date = issueDate,
                    expiry_date = expiryDate,
                    traffic_unit = trafficUnit,
                    renewal_cost = renewalCost,
                    registration_number = registrationNumber,
                    tech_inspection_date = techInspectionDate,
                    tech_inspection_expiry = techInspectionExpiry,
                    notes = notes,
                    mandatory_insurance_company = insuranceCompany,
                    mandatory_insurance_cost = insuranceCost,
                    mandatory_insurance_notes = insuranceNotes,
                    mandatory_insurance_start_date = insuranceStartDate,
                    mandatory_insurance_end_date = insuranceEndDate
                };

                string json = new JavaScriptSerializer().Serialize(data);
                ScriptManager.RegisterStartupScript(this, GetType(), "vfmShowModal", "vfmShowLicense(" + json + ");", true);
            }
        }

        protected void DeleteLicense_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabLicense");
            LinkButton btn = (LinkButton)sender;
            int licenseId = Convert.ToInt32(btn.CommandArgument);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        int vehicleId = 0;
                        using (SqlCommand getCmd = new SqlCommand("SELECT vehicle_id FROM vehicle_licenses WHERE license_id = @LicenseId", conn, transaction))
                        {
                            getCmd.Parameters.AddWithValue("@LicenseId", licenseId);
                            object result = getCmd.ExecuteScalar();
                            if (result != null) vehicleId = Convert.ToInt32(result);
                        }

                        using (SqlCommand cmd = new SqlCommand("UPDATE vehicle_licenses SET deleted = 1 WHERE license_id = @LicenseId", conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@LicenseId", licenseId);
                            cmd.ExecuteNonQuery();
                        }

                        if (vehicleId > 0)
                        {
                            string getInsuranceIds = @"
                                SELECT ci.insurance_id 
                                FROM car_insurance ci
                                INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                                WHERE vi.vehicle_id = @VehicleId 
                                  AND ci.insurance_name = N'تأمين إجباري'
                                  AND (ci.deleted = 0 OR ci.deleted IS NULL)";

                            List<int> insuranceIds = new List<int>();
                            using (SqlCommand cmd = new SqlCommand(getInsuranceIds, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                                using (SqlDataReader reader = cmd.ExecuteReader())
                                {
                                    while (reader.Read()) insuranceIds.Add(Convert.ToInt32(reader["insurance_id"]));
                                }
                            }

                            foreach (int insId in insuranceIds)
                            {
                                using (SqlCommand cmd = new SqlCommand("UPDATE car_insurance SET deleted = 1 WHERE insurance_id = @InsuranceId", conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@InsuranceId", insId);
                                    cmd.ExecuteNonQuery();
                                }

                                using (SqlCommand cmd = new SqlCommand("DELETE FROM vehicle_insurance WHERE insurance_id = @InsuranceId AND vehicle_id = @VehicleId", conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@InsuranceId", insId);
                                    cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }

                        transaction.Commit();

                        WsShowSuccess("✅ تم حذف الترخيص والتأمين الإجباري المرتبط به بنجاح");

                        // Reload everything that depends on the license
                        WsLoadCurrentLicense(conn);
                        WsLoadMandatoryInsurance(conn);
                        LoadLicenseHistory(conn);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        WsShowMessage("❌ حدث خطأ أثناء الحذف: " + ex.Message);
                    }
                }
            }
        }

        protected void GvLicenseHistory_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            SetActiveTab("tabLicense");
            gvLicenseHistory.PageIndex = e.NewPageIndex;
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                LoadLicenseHistory(conn);
            }
        }

        protected void GvLicenseHistory_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                DataRowView row = (DataRowView)e.Row.DataItem;
                DateTime expiryDate = Convert.ToDateTime(row["expiry_date"]);
                Label lblStatus = (Label)e.Row.FindControl("lblStatus");
                if (lblStatus != null)
                {
                    int daysRemaining = (expiryDate - DateTime.Now).Days;
                    if (daysRemaining < 0)
                    {
                        lblStatus.Text = "منتهي";
                        lblStatus.CssClass = "status-expired";
                    }
                    else if (daysRemaining <= 30)
                    {
                        lblStatus.Text = $"ينتهي بعد {daysRemaining} يوم";
                        lblStatus.CssClass = "status-warning";
                    }
                    else
                    {
                        lblStatus.Text = "ساري";
                        lblStatus.CssClass = "status-active";
                    }
                }
            }
        }

        #endregion

        #region Insurance

        private void LoadInsuranceHistory(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT ci.insurance_id, ci.company_name, ci.start_date, ci.end_date, ci.cost, ci.notes
                    FROM car_insurance ci
                    INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @VehicleId
                      AND (ci.insurance_name = N'تأمين شامل' OR ci.insurance_name = N'تأمين تاملي' OR ci.insurance_name IS NULL)
                      AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.end_date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleId", _wsVehicleId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvInsuranceHistory.DataSource = dt;
                    gvInsuranceHistory.DataBind();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading insurance history: {ex.Message}");
            }
        }

        protected void BtnSaveInsurance_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabInsurance");
            try
            {
                if (_wsVehicleId == 0) { WsShowMessage("الرجاء اختيار السيارة أولاً"); return; }

                if (string.IsNullOrEmpty(ddlInsuranceCompany.SelectedValue) ||
                    string.IsNullOrEmpty(txtInsuranceStartDate.Text) ||
                    string.IsNullOrEmpty(txtInsuranceEndDate.Text))
                {
                    WsShowMessage("الرجاء إدخال جميع الحقول المطلوبة (شركة التأمين، تاريخ البداية، تاريخ النهاية)");
                    return;
                }

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            string insertInsurance = @"
                                INSERT INTO car_insurance (
                                    company_name, insurance_name, start_date, end_date, cost, 
                                    notes, reg_date, deleted, hide
                                ) VALUES (
                                    @CompanyName, N'تأمين شامل', @StartDate, @EndDate, @Cost,
                                    @Notes, GETDATE(), 0, 0
                                );
                                SELECT SCOPE_IDENTITY();";

                            int insuranceId;
                            using (SqlCommand cmd = new SqlCommand(insertInsurance, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@CompanyName", ddlInsuranceCompany.SelectedValue);
                                cmd.Parameters.AddWithValue("@StartDate", DateTime.Parse(txtInsuranceStartDate.Text));
                                cmd.Parameters.AddWithValue("@EndDate", DateTime.Parse(txtInsuranceEndDate.Text));
                                cmd.Parameters.AddWithValue("@Cost", string.IsNullOrEmpty(txtInsuranceCost.Text) ? 0 : Convert.ToDecimal(txtInsuranceCost.Text));
                                cmd.Parameters.AddWithValue("@Notes", string.IsNullOrEmpty(txtInsuranceNotes.Text) ? DBNull.Value : (object)txtInsuranceNotes.Text.Trim());
                                insuranceId = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            using (SqlCommand cmd = new SqlCommand(
                                "INSERT INTO vehicle_insurance (vehicle_id, insurance_id, created_date) VALUES (@VehicleId, @InsuranceId, GETDATE())", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@VehicleId", _wsVehicleId);
                                cmd.Parameters.AddWithValue("@InsuranceId", insuranceId);
                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                            WsShowSuccess("تم حفظ التأمين الشامل بنجاح");
                            LoadInsuranceHistory(conn);
                            ClearInsuranceForm();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                WsShowMessage("حدث خطأ أثناء حفظ البيانات: " + ex.Message);
            }
        }

        protected void BtnClearInsurance_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabInsurance");
            ClearInsuranceForm();
        }

        private void ClearInsuranceForm()
        {
            ddlInsuranceCompany.ClearSelection();
            txtInsuranceCost.Text = "";
            txtInsuranceStartDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            txtInsuranceEndDate.Text = DateTime.Now.AddYears(1).ToString("yyyy-MM-dd");
            txtInsuranceNotes.Text = "";
        }

        protected void GvInsuranceHistory_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            SetActiveTab("tabInsurance");
            gvInsuranceHistory.PageIndex = e.NewPageIndex;
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                LoadInsuranceHistory(conn);
            }
        }

        #endregion

        #region Maintenance

        private void LoadMaintenanceHistory(SqlConnection conn)
        {
            try
            {
                string query = @"
                    SELECT 
                        mh.ServiceDate,
                        vm.MaintenanceType,
                        mh.OdometerReading,
                        ISNULL(mh.Cost, 0) AS Cost,
                        mh.HistoryID
                    FROM MaintenanceHistory mh
                    INNER JOIN VehicleMaintenance vm ON mh.HistoryID = vm.history
                    WHERE mh.VehicleID = @VehicleID
                    ORDER BY mh.ServiceDate DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@VehicleID", _wsVehicleId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    dt.Columns.Add("PartsNames", typeof(string));
                    foreach (DataRow row in dt.Rows)
                        row["PartsNames"] = GetMaintenanceParts(Convert.ToInt32(row["HistoryID"]));
                    dt.Columns.Remove("HistoryID");

                    gvMaintenanceHistory.DataSource = dt;
                    gvMaintenanceHistory.DataBind();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading maintenance history: {ex.Message}");
                gvMaintenanceHistory.EmptyDataText = "حدث خطأ في تحميل البيانات";
                gvMaintenanceHistory.DataSource = null;
                gvMaintenanceHistory.DataBind();
            }
        }

        protected void BtnSaveMaintenance_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabMaintenance");
            try
            {
                if (_wsVehicleId == 0) { WsShowMessage("الرجاء اختيار السيارة أولاً"); return; }

                if (string.IsNullOrEmpty(ddlMaintenanceType.SelectedValue))
                {
                    WsShowMessage("الرجاء اختيار نوع الصيانة");
                    return;
                }

                int newOdometer = 0;
                if (string.IsNullOrEmpty(txtOdometerReading.Text))
                {
                    WsShowMessage("الرجاء إدخال قراءة العداد");
                    return;
                }
                if (!int.TryParse(txtOdometerReading.Text, out newOdometer) || newOdometer < 0)
                {
                    WsShowMessage("الرجاء إدخال قراءة عداد صحيحة");
                    return;
                }

                int lastWorkOrderKM = ViewState["LastWorkOrderKM"] != null ? Convert.ToInt32(ViewState["LastWorkOrderKM"]) : 0;
                if (lastWorkOrderKM == 0) lastWorkOrderKM = GetLastWorkOrderKilometer(_wsCarNumberId);

                if (lastWorkOrderKM > 0 && newOdometer > lastWorkOrderKM)
                {
                    WsShowMessage($"خطأ: قراءة العداد المدخلة ({newOdometer:N0} كم) لا يمكن أن تتجاوز آخر قراءة مسجلة في أوامر الشغل ({lastWorkOrderKM:N0} كم)");
                    return;
                }

                string[] partIds = hfPartsData.Value.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            string insertHistory = @"
                                INSERT INTO MaintenanceHistory (VehicleID, ServiceDate, OdometerReading, Cost, Notes, CreatedDate)
                                VALUES (@VehicleID, @ServiceDate, @OdometerReading, @Cost, @Notes, @CreatedDate);
                                SELECT SCOPE_IDENTITY();";

                            int historyId;
                            using (SqlCommand cmd = new SqlCommand(insertHistory, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@VehicleID", _wsVehicleId);
                                cmd.Parameters.AddWithValue("@ServiceDate", DateTime.Parse(txtMaintenanceDate.Text));
                                cmd.Parameters.AddWithValue("@OdometerReading", newOdometer);
                                cmd.Parameters.AddWithValue("@Cost", string.IsNullOrEmpty(txtMaintenanceCost.Text) ? 0 : Convert.ToDecimal(txtMaintenanceCost.Text));
                                cmd.Parameters.AddWithValue("@Notes", string.IsNullOrEmpty(txtMaintenanceNotes.Text) ? "صيانة دورية" : txtMaintenanceNotes.Text.Trim());
                                cmd.Parameters.AddWithValue("@CreatedDate", DateTime.Now);
                                historyId = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            foreach (string partId in partIds)
                            {
                                if (string.IsNullOrEmpty(partId)) continue;
                                using (SqlCommand partCmd = new SqlCommand(@"
                                    INSERT INTO MaintenanceHistoryParts (HistoryID, PartID, CreatedDate)
                                    VALUES (@HistoryID, @PartID, @CreatedDate)", conn, transaction))
                                {
                                    partCmd.Parameters.AddWithValue("@HistoryID", historyId);
                                    partCmd.Parameters.AddWithValue("@PartID", Convert.ToInt32(partId));
                                    partCmd.Parameters.AddWithValue("@CreatedDate", DateTime.Now);
                                    partCmd.ExecuteNonQuery();
                                }
                            }

                            string serviceType = ddlMaintenanceType.SelectedValue == "صيانة دورية" ? "1" :
                                                 ddlMaintenanceType.SelectedValue == "اعطال" ? "2" : "3";

                            string insertMaintenance = @"
                                INSERT INTO VehicleMaintenance
                                    (VehicleID, MaintenanceDate, MaintenanceType, TotalCost, Notes, service_type, history, CreatedDate, OdometerReading)
                                VALUES
                                    (@VehicleID, @MaintenanceDate, @MaintenanceType, @TotalCost, @Notes, @ServiceType, @HistoryID, @CreatedDate, @Odometer)";

                            using (SqlCommand cmd = new SqlCommand(insertMaintenance, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@VehicleID", _wsVehicleId);
                                cmd.Parameters.AddWithValue("@MaintenanceDate", DateTime.Parse(txtMaintenanceDate.Text));
                                cmd.Parameters.AddWithValue("@MaintenanceType", ddlMaintenanceType.SelectedValue);
                                cmd.Parameters.AddWithValue("@TotalCost", string.IsNullOrEmpty(txtMaintenanceCost.Text) ? 0 : Convert.ToDecimal(txtMaintenanceCost.Text));
                                cmd.Parameters.AddWithValue("@Notes", string.IsNullOrEmpty(txtMaintenanceNotes.Text) ? "صيانة دورية" : txtMaintenanceNotes.Text.Trim());
                                cmd.Parameters.AddWithValue("@ServiceType", serviceType);
                                cmd.Parameters.AddWithValue("@HistoryID", historyId);
                                cmd.Parameters.AddWithValue("@CreatedDate", DateTime.Now);
                                cmd.Parameters.AddWithValue("@Odometer", newOdometer);
                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit();

                            WsShowSuccess($"تم حفظ بيانات الصيانة بنجاح مع {partIds.Length} قطعة غيار");
                            ClearMaintenanceForm();
                            LoadMaintenanceHistory(conn);
                            LoadStatistics(conn);
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                WsShowMessage("حدث خطأ أثناء حفظ البيانات: " + ex.Message);
            }
        }

        protected void BtnClearMaintenance_Click(object sender, EventArgs e)
        {
            SetActiveTab("tabMaintenance");
            ClearMaintenanceForm();
        }

        private void ClearMaintenanceForm()
        {
            ddlMaintenanceType.ClearSelection();
            txtOdometerReading.Text = "";
            txtMaintenanceCost.Text = "";
            txtMaintenanceNotes.Text = "";
            hfPartsData.Value = "";

            ScriptManager.RegisterStartupScript(this, GetType(), "vfmClearParts",
                "if (typeof vfmResetParts === 'function') { vfmResetParts(); }", true);
        }

        protected void GvMaintenanceHistory_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            SetActiveTab("tabMaintenance");
            gvMaintenanceHistory.PageIndex = e.NewPageIndex;
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                LoadMaintenanceHistory(conn);
            }
        }

        #endregion

        #region Helpers

        private void WsHideMessages()
        {
            lblWsMessage.Visible = false;
            lblWsSuccess.Visible = false;
        }

        private void WsShowMessage(string message)
        {
            lblWsMessage.Text = message;
            lblWsMessage.Visible = true;
            lblWsSuccess.Visible = false;
        }

        private void WsShowSuccess(string message)
        {
            lblWsSuccess.Text = message;
            lblWsSuccess.Visible = true;
            lblWsMessage.Visible = false;
        }

        protected string GetStatusCss(DateTime expiryDate)
        {
            int daysRemaining = (expiryDate - DateTime.Now).Days;
            if (daysRemaining < 0) return "status-expired";
            if (daysRemaining <= 30) return "status-warning";
            return "status-active";
        }

        protected string GetStatusText(DateTime expiryDate)
        {
            int daysRemaining = (expiryDate - DateTime.Now).Days;
            if (daysRemaining < 0) return "منتهي";
            if (daysRemaining <= 30) return $"ينتهي بعد {daysRemaining} يوم";
            return "ساري";
        }

        #endregion
    }
}
