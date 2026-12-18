using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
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

        private const string CarDisplaySql =
            "RTRIM(cn.letter1) + ' ' + ISNULL(RTRIM(cn.letter2), '') + " +
            "CASE WHEN cn.letter3 IS NOT NULL AND RTRIM(cn.letter3) <> '' THEN ' ' + RTRIM(cn.letter3) ELSE '' END + " +
            "' ' + RTRIM(cn.plate_numbers)";

        private const string MandatoryName = "تأمين إجباري";
        private const string ComprehensiveName = "تأمين شامل";

        // ---------------- ViewState-backed state ----------------
        private int VsInt(string key) { object o = ViewState[key]; return o == null ? 0 : Convert.ToInt32(o); }

        private int _currentVehicleId { get { return VsInt("CurrentVehicleId"); } set { ViewState["CurrentVehicleId"] = value; } }
        private int _currentCarNumberId { get { return VsInt("CurrentCarNumberId"); } set { ViewState["CurrentCarNumberId"] = value; } }

        private bool IsEditMode { get { return (ViewState["FormMode"] as string) == "edit"; } }
        private int EditVehicleId { get { return VsInt("EditVehicleId"); } set { ViewState["EditVehicleId"] = value; } }
        private int EditCarNumberId { get { return VsInt("EditCarNumberId"); } set { ViewState["EditCarNumberId"] = value; } }
        private int EditLicId { get { return VsInt("EditLicId"); } set { ViewState["EditLicId"] = value; } }
        private int EditMandId { get { return VsInt("EditMandId"); } set { ViewState["EditMandId"] = value; } }
        private int EditCompId { get { return VsInt("EditCompId"); } set { ViewState["EditCompId"] = value; } }

        // =====================================================================
        // Permissions (sections are given to a role from role_permissions.aspx)
        // =====================================================================
        private const string PagePath = "~/vehicle_management.aspx";

        private static bool CanEntry { get { return AuthHelper.HasSection(PagePath, "entry"); } }
        private static bool CanEdit { get { return AuthHelper.HasSection(PagePath, "edit"); } }

        /// <summary>A non-admin without "view_all" only sees his own cars (the driver view).</summary>
        private static bool ScopedToOwnCars
        {
            get { return AuthHelper.IsRestrictedUser && !AuthHelper.HasSection(PagePath, "view_all"); }
        }

        // =====================================================================
        // Page life cycle
        // =====================================================================
        protected void Page_Load(object sender, EventArgs e)
        {
            bool isDriver = ScopedToOwnCars;

            if (!IsPostBack)
            {
                LoadDropdowns();
                LoadAllYears();
                LoadLookups();
                FillChassisDdl(ddlSearchChassisFind);
                FillChassisDdl(ddlEditChassisFind);
                SetTab(0);
                StartEntry();

                pnlSearchGridBody.Visible = false;
                pnlEditGridBody.Visible = false;
            }

            if (isDriver)
            {
                // Tabs the role does not have are hidden by Site.master (role_permissions.aspx).
                colDriverCar.Visible = true;
                pnlSearchGrid.Visible = false;
                if (!IsPostBack) LoadDriverCars();
            }
        }

        private void SetTab(int index)
        {
            MainMultiView.ActiveViewIndex = index;
            btnTabEntry.CssClass = index == 0 ? "btn-tab active" : "btn-tab";
            btnTabSearch.CssClass = index == 1 ? "btn-tab active" : "btn-tab";
            btnTabEdit.CssClass = index == 2 ? "btn-tab active" : "btn-tab";
        }

        private void ShowMessage(string message) { lblMessage.Text = message; lblMessage.Visible = true; lblSuccess.Visible = false; }
        private void ShowSuccess(string message) { lblSuccess.Text = message; lblSuccess.Visible = true; lblMessage.Visible = false; }
        private void HideMessages() { lblMessage.Visible = false; lblSuccess.Visible = false; }

        /// <summary>Fills a chassis drop-down ("search by chassis") with every registered car.</summary>
        private void FillChassisDdl(DropDownList ddl)
        {
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem("-- كل أرقام الشاسيه --", ""));
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT DISTINCT LTRIM(RTRIM(chassis)) AS chassis
                    FROM main_vehicle_details
                    WHERE deleted = 0 AND chassis IS NOT NULL AND LTRIM(RTRIM(chassis)) <> ''
                    ORDER BY LTRIM(RTRIM(chassis))", conn))
                {
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read())
                        {
                            string ch = Convert.ToString(r["chassis"]);
                            ddl.Items.Add(new ListItem(ch, ch.ToUpperInvariant()));
                        }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }

        #region Tabs

        protected void BtnTabEntry_Click(object sender, EventArgs e)
        {
            if (!CanEntry) return;
            SetTab(0);
            HideMessages();
            resultBox.Visible = false;
            StartEntry();
        }

        protected void BtnTabSearch_Click(object sender, EventArgs e)
        {
            SetTab(1);
            HideMessages();
            pnlForm.Visible = false;
            resultBox.Visible = false;
            _currentVehicleId = 0;
            _currentCarNumberId = 0;
            ClearAllData();

            // bring the car picker back (button + drop-down + grid), collapsed
            pnlSearchGrid.Visible = !ScopedToOwnCars;
            pnlSearchGridBody.Visible = false;
            btnToggleSearchGrid.Text = "عرض قائمة السيارات";
            if (!ScopedToOwnCars)
            {
                FillChassisDdl(ddlSearchChassisFind);
                SetFilter(gvSearchChassis, "");
                BindVehicleGrid(gvSearchChassis);
            }
        }

        protected void BtnTabEdit_Click(object sender, EventArgs e)
        {
            if (!CanEdit) return;
            SetTab(2);
            HideMessages();
            resultBox.Visible = false;
            pnlForm.Visible = false;
            ResetEditIds();

            pnlEditPick.Visible = true;
            pnlEditGridBody.Visible = false;
            btnToggleEditGrid.Text = "عرض قائمة السيارات";
            FillChassisDdl(ddlEditChassisFind);
            SetFilter(gvEditChassis, "");
            BindVehicleGrid(gvEditChassis);
        }

        // collapsible toggle handlers
        protected void BtnToggleSearchGrid_Click(object sender, EventArgs e)
        {
            pnlSearchGrid.Visible = true;
            pnlSearchGridBody.Visible = !pnlSearchGridBody.Visible;
            btnToggleSearchGrid.Text = pnlSearchGridBody.Visible ? "إخفاء قائمة السيارات" : "عرض قائمة السيارات";
        }

        protected void BtnToggleEditGrid_Click(object sender, EventArgs e)
        {
            pnlEditGridBody.Visible = !pnlEditGridBody.Visible;
            btnToggleEditGrid.Text = pnlEditGridBody.Visible ? "إخفاء قائمة السيارات" : "عرض قائمة السيارات";
        }

        // chassis drop-down filters
        protected void DdlSearchChassisFind_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetFilter(gvSearchChassis, ddlSearchChassisFind.SelectedValue);
            BindVehicleGrid(gvSearchChassis);
        }

        protected void DdlEditChassisFind_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetFilter(gvEditChassis, ddlEditChassisFind.SelectedValue);
            BindVehicleGrid(gvEditChassis);
        }

        // driver role: uses dropdown, no free-text search
        protected void BtnDriverSearch_Click(object sender, EventArgs e)
        {
            try
            {
                int carId;
                if (!int.TryParse(ddlDriverCar.SelectedValue, out carId) || carId <= 0) { ShowMessage("الرجاء اختيار السيارة"); resultBox.Visible = false; return; }
                if (!AuthHelper.IsCarAllowedForCurrentDriver(carId) && !DriverHasCarOnRoute(carId)) { ShowMessage("هذه السيارة ليست من سياراتك"); resultBox.Visible = false; return; }

                int vehicleId = 0;
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 v_id FROM main_vehicle_details WHERE v_num = @C ORDER BY v_id DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@C", carId);
                    conn.Open();
                    object o = cmd.ExecuteScalar();
                    if (o != null) vehicleId = Convert.ToInt32(o);
                }
                if (vehicleId == 0) { ShowMessage("لا توجد بيانات للسيارة"); resultBox.Visible = false; return; }
                ShowVehicleResult(vehicleId);
            }
            catch (Exception ex) { ShowMessage("حدث خطأ أثناء البحث: " + ex.Message); }
        }

        #endregion

        #region Dropdowns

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

        private void LoadDropdowns()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    FillDropDown(conn, ddlCarType, "SELECT DISTINCT car_brand FROM car_types WHERE is_active = 1 ORDER BY car_brand", "car_brand", "car_brand", "-- اختر نوع السيارة --");
                    FillDropDown(conn, ddlCarBody, "SELECT body_id, body_name FROM car_body_type WHERE is_active = 1 ORDER BY body_name", "body_name", "body_id", "-- اختر هيكل السيارة --");
                    FillDropDown(conn, ddlStatus, "SELECT s_id, status FROM car_status WHERE is_active = 1 ORDER BY status", "status", "s_id", "-- اختر الحالة --");
                    FillDropDown(conn, ddlFuelType, "SELECT fuel_id, type FROM fuel_type WHERE is_active = 1 ORDER BY type", "type", "fuel_id", "-- اختر نوع الوقود --");
                    ddlCarModel.Items.Clear();
                    ddlCarModel.Items.Add(new ListItem("-- اختر الموديل --", ""));
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل البيانات: " + ex.Message); }
            }
        }

        private void LoadLookups()
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    FillDropDown(conn, ddlLicenseType, "SELECT id_LT, type FROM v_license_type WHERE is_active = 1 ORDER BY type", "type", "id_LT", "-- اختر نوع الترخيص --");
                    FillDropDown(conn, ddlTrafficUnit, "SELECT id_TF, name FROM traffic_unit WHERE is_active = 1 ORDER BY name", "name", "id_TF", "-- اختر وحدة المرور --");

                    string companies = @"SELECT company_name FROM insurance_companies WHERE is_active = 1
                                         UNION
                                         SELECT DISTINCT company_name FROM car_insurance WHERE company_name IS NOT NULL AND company_name <> ''
                                         ORDER BY company_name";
                    FillDropDown(conn, ddlMandatoryInsurance, companies, "company_name", "company_name", "-- اختر شركة التأمين --");
                    FillDropDown(conn, ddlInsuranceCompany, companies, "company_name", "company_name", "-- اختر شركة التأمين --");
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل القوائم: " + ex.Message); }
            }
        }

        private void LoadAllYears()
        {
            ddlYear.Items.Clear();
            ddlYear.Items.Add(new ListItem("-- اختر سنة الصنع --", ""));
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    SqlCommand cmd = new SqlCommand("SELECT DISTINCT car_year FROM car_model WHERE car_year IS NOT NULL AND car_year > 0 ORDER BY car_year DESC", conn);
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read()) ddlYear.Items.Add(new ListItem(r["car_year"].ToString(), r["car_year"].ToString()));
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل سنوات الصنع: " + ex.Message); }
            }
        }

        protected void DdlCarType_SelectedIndexChanged(object sender, EventArgs e) { LoadModelsByBrand(ddlCarType.SelectedValue); }

        private void LoadModelsByBrand(string brand)
        {
            ddlCarModel.Items.Clear();
            ddlCarModel.Items.Add(new ListItem("-- اختر الموديل --", ""));
            if (string.IsNullOrEmpty(brand)) return;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT car_type_id, car_type_name FROM car_types WHERE is_active = 1 AND car_brand = @Brand ORDER BY car_type_name", conn))
            {
                try
                {
                    cmd.Parameters.AddWithValue("@Brand", brand);
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read()) ddlCarModel.Items.Add(new ListItem(r["car_type_name"].ToString(), r["car_type_id"].ToString()));
                }
                catch (Exception ex) { ShowMessage("خطأ في تحميل الموديلات: " + ex.Message); }
            }
        }

        private void SelectValue(DropDownList ddl, string value, string textIfMissing = null)
        {
            ddl.ClearSelection();
            value = (value ?? "").Trim();
            if (value.Length == 0) return;
            ListItem item = ddl.Items.FindByValue(value);
            if (item == null && textIfMissing != null)
            {
                item = new ListItem(textIfMissing, value);
                ddl.Items.Add(item);
            }
            if (item != null) item.Selected = true;
        }

        #endregion

        #region Form (shared by إدخال and تعديل)

        private void StartEntry()
        {
            ViewState["FormMode"] = "entry";
            ResetEditIds();
            pnlForm.Visible = CanEntry;
            lblFormTitle.Text = "إدخال سيارة جديدة";
            btnClear.Text = "مسح الحقول";
            SetChassisLocked(false);
            boxNewLicense.Visible = false;
            boxNewInsurance.Visible = false;
            ClearForm();
        }

        private void ResetEditIds()
        {
            EditVehicleId = 0; EditCarNumberId = 0; EditLicId = 0; EditMandId = 0; EditCompId = 0;
        }

        private void SetChassisLocked(bool locked)
        {
            txtChassis.ReadOnly = locked;
            txtChassis.CssClass = locked ? "form-control chassis-key chassis-locked" : "form-control chassis-key";
            chassisLockedNote.Visible = locked;
        }

        private void ClearForm()
        {
            txtChassis.Text = ""; txtMotor.Text = "";
            txtCarLetter1.Text = ""; txtCarLetter2.Text = ""; txtCarLetter3.Text = ""; txtCarNumbers.Text = "";
            ddlCarType.ClearSelection();
            LoadModelsByBrand("");
            ddlCarBody.ClearSelection(); ddlYear.ClearSelection(); ddlStatus.ClearSelection();
            ddlFuelType.ClearSelection(); ddlNaturalGas.ClearSelection();
            txtPassengers.Text = ""; txtInitialKM.Text = "";
            ClearLicenseFields();
            ClearInsuranceFields();
            lblMessage.Visible = false; lblSuccess.Visible = false;
        }

        private void ClearLicenseFields()
        {
            txtLicenseNumber.Text = ""; ddlLicenseType.ClearSelection(); ddlTrafficUnit.ClearSelection();
            txtIssueDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            txtExpiryDate.Text = DateTime.Now.AddYears(1).ToString("yyyy-MM-dd");
            txtRenewCost.Text = ""; txtRegistrationNumber.Text = "";
            txtTechInspectionDate.Text = ""; txtTechInspectionExpiry.Text = ""; txtLicenseNotes.Text = "";
            chkNewLicense.Checked = false;
            ddlMandatoryInsurance.ClearSelection(); txtMandatoryInsuranceCost.Text = ""; txtMandatoryInsuranceNotes.Text = "";
        }

        private void ClearInsuranceFields()
        {
            ddlInsuranceCompany.ClearSelection(); txtInsuranceCost.Text = "";
            txtInsuranceStartDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            txtInsuranceEndDate.Text = DateTime.Now.AddYears(1).ToString("yyyy-MM-dd");
            txtInsuranceNotes.Text = "";
            chkNewInsurance.Checked = false;
        }

        protected void BtnClear_Click(object sender, EventArgs e)
        {
            if (IsEditMode)
            {
                // "إغلاق": close the form and bring the car picker back
                ResetEditIds();
                pnlForm.Visible = false;
                HideMessages();

                pnlEditPick.Visible = true;
                pnlEditGridBody.Visible = false;
                btnToggleEditGrid.Text = "عرض قائمة السيارات";
                FillChassisDdl(ddlEditChassisFind);
                SetFilter(gvEditChassis, "");
                BindVehicleGrid(gvEditChassis);
            }
            else ClearForm();
        }

        private static bool TryDate(string s, out DateTime d) { return DateTime.TryParse(s, out d); }

        private bool ValidateChassisNumber(string chassisNumber)
        {
            chassisNumber = (chassisNumber ?? "").Trim().ToUpper();
            if (chassisNumber.Length != 17) { ShowMessage("رقم الشاسيه يجب أن يكون 17 رمزاً بالضبط"); return false; }
            if (!Regex.IsMatch(chassisNumber, @"^[A-HJ-NPR-Z0-9]{17}$")) { ShowMessage("رقم الشاسيه يجب أن يحتوي فقط على أرقام (0-9) وحروف أبجدية (ما عدا I, O)"); return false; }
            return true;
        }

        private bool IsChassisNumberExists(string chassisNumber)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM main_vehicle_details WHERE UPPER(LTRIM(RTRIM(chassis))) = @C AND deleted = 0", conn))
                {
                    cmd.Parameters.AddWithValue("@C", chassisNumber.Trim().ToUpper());
                    conn.Open();
                    return (int)cmd.ExecuteScalar() > 0;
                }
            }
            catch { return false; }
        }

        private bool ValidateForm()
        {
            bool edit = IsEditMode;

            if (edit && EditVehicleId <= 0) { ShowMessage("الرجاء اختيار السيارة من القائمة أولاً"); return false; }

            if (!edit)
            {
                if (string.IsNullOrEmpty(txtChassis.Text)) { ShowMessage("الرجاء إدخال رقم الشاسيه"); return false; }
                if (!ValidateChassisNumber(txtChassis.Text)) return false;
                if (IsChassisNumberExists(txtChassis.Text)) { ShowMessage("رقم الشاسيه موجود بالفعل في قاعدة البيانات! لا يمكن إدخال نفس رقم الشاسيه مرتين."); return false; }
            }
            if (string.IsNullOrWhiteSpace(txtMotor.Text)) { ShowMessage("الرجاء إدخال رقم الموتور"); return false; }
            if (string.IsNullOrEmpty(txtCarLetter1.Text) || string.IsNullOrEmpty(txtCarNumbers.Text)) { ShowMessage("الرجاء إدخال رقم السيارة (حرف واحد على الأقل والأرقام)"); return false; }
            if (ddlCarType.SelectedValue == "") { ShowMessage("الرجاء اختيار نوع السيارة (العلامة التجارية)"); return false; }
            if (ddlCarModel.SelectedValue == "") { ShowMessage("الرجاء اختيار الموديل"); return false; }
            if (ddlCarBody.SelectedValue == "") { ShowMessage("الرجاء اختيار هيكل السيارة"); return false; }
            if (ddlYear.SelectedValue == "") { ShowMessage("الرجاء اختيار سنة الصنع"); return false; }
            if (ddlStatus.SelectedValue == "") { ShowMessage("الرجاء اختيار حالة السيارة"); return false; }
            if (ddlFuelType.SelectedValue == "") { ShowMessage("الرجاء اختيار نوع الوقود"); return false; }
            if (string.IsNullOrEmpty(ddlNaturalGas.SelectedValue)) { ShowMessage("الرجاء اختيار هل السيارة مزودة بغاز طبيعي"); return false; }
            int pass;
            if (!int.TryParse(txtPassengers.Text.Trim(), out pass) || pass < 1) { ShowMessage("الرجاء إدخال عدد الركاب"); return false; }

            bool hasLic = !string.IsNullOrWhiteSpace(txtLicenseNumber.Text);
            if (hasLic)
            {
                DateTime iss, exp;
                if (ddlLicenseType.SelectedValue == "") { ShowMessage("الرجاء اختيار نوع الترخيص"); return false; }
                if (!TryDate(txtIssueDate.Text, out iss) || !TryDate(txtExpiryDate.Text, out exp)) { ShowMessage("الرجاء إدخال تاريخ إصدار وانتهاء الترخيص"); return false; }
                if (exp <= iss) { ShowMessage("تاريخ الانتهاء يجب أن يكون بعد تاريخ الإصدار"); return false; }

                if (edit && chkNewLicense.Checked && HasActiveLicense(EditVehicleId))
                { ShowMessage("لا يمكن إضافة ترخيص جديد. يوجد ترخيص ساري حتى تاريخ لاحق."); return false; }
            }
            if (ddlMandatoryInsurance.SelectedValue != "" && !hasLic)
            { ShowMessage("التأمين الإجباري مرتبط بالترخيص - الرجاء إدخال بيانات الترخيص"); return false; }

            if (ddlInsuranceCompany.SelectedValue != "")
            {
                DateTime s, en;
                if (!TryDate(txtInsuranceStartDate.Text, out s) || !TryDate(txtInsuranceEndDate.Text, out en)) { ShowMessage("الرجاء إدخال تاريخ بداية ونهاية التأمين الشامل"); return false; }
                if (en <= s) { ShowMessage("تاريخ نهاية التأمين يجب أن يكون بعد تاريخ البداية"); return false; }
            }
            return true;
        }

        private bool HasActiveLicense(int vehicleId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM vehicle_licenses WHERE vehicle_id = @V AND expiry_date > GETDATE() AND (deleted = 0 OR deleted IS NULL)", conn))
            {
                cmd.Parameters.AddWithValue("@V", vehicleId);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (IsEditMode ? !CanEdit : !CanEntry) return;
            try
            {
                if (!ValidateForm()) return;
                bool edit = IsEditMode;
                int vehicleId;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            if (!edit)
                            {
                                int carNumberId = InsertCarNumber(conn, tx);
                                vehicleId = InsertVehicleDetails(conn, tx, carNumberId);
                            }
                            else
                            {
                                vehicleId = EditVehicleId;
                                UpdateCarAndDetails(conn, tx, EditCarNumberId, vehicleId);
                            }
                            SaveLicenseAndInsurance(conn, tx, vehicleId, edit);
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }

                if (!edit)
                {
                    ClearForm();
                    // a new car was added: refresh the chassis drop-downs
                    FillChassisDdl(ddlSearchChassisFind);
                    FillChassisDdl(ddlEditChassisFind);
                    ShowSuccess("تم حفظ بيانات السيارة والترخيص والتأمين بنجاح!");
                }
                else
                {
                    LoadEditForm(vehicleId);
                    BindVehicleGrid(gvEditChassis);
                    ShowSuccess("تم حفظ تعديلات السيارة بنجاح");
                }
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                ShowMessage("رقم الشاسيه موجود بالفعل في قاعدة البيانات! لا يمكن إدخال نفس رقم الشاسيه مرتين.");
            }
            catch (Exception ex) { ShowMessage("حدث خطأ أثناء حفظ البيانات: " + ex.Message); }
        }

        private int InsertCarNumber(SqlConnection conn, SqlTransaction tx)
        {
            using (SqlCommand cmd = new SqlCommand(@"INSERT INTO car_numbers (letter1, letter2, letter3, plate_numbers, created_date, is_active)
                VALUES (@L1, @L2, @L3, @N, @Cd, 1); SELECT SCOPE_IDENTITY();", conn, tx))
            {
                AddPlateParams(cmd);
                cmd.Parameters.AddWithValue("@Cd", DateTime.Now);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void AddPlateParams(SqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@L1", txtCarLetter1.Text.Trim());
            cmd.Parameters.AddWithValue("@L2", string.IsNullOrEmpty(txtCarLetter2.Text) ? DBNull.Value : (object)txtCarLetter2.Text.Trim());
            cmd.Parameters.AddWithValue("@L3", string.IsNullOrEmpty(txtCarLetter3.Text) ? DBNull.Value : (object)txtCarLetter3.Text.Trim());
            cmd.Parameters.AddWithValue("@N", txtCarNumbers.Text.Trim());
        }

        private decimal InitialKm()
        {
            decimal v = 0;
            decimal.TryParse(txtInitialKM.Text, out v);
            return v;
        }

        private int InsertVehicleDetails(SqlConnection conn, SqlTransaction tx, int carNumberId)
        {
            using (SqlCommand cmd = new SqlCommand(@"INSERT INTO main_vehicle_details
                (v_num, v_type, v_model, v_year, v_statues, gas_type, passenger, chassis, motor_num, reg_date, deleted, hide, has_natural_gas, initial_km, current_odometer)
                VALUES (@VNum, @VType, @VModel, @VYear, @VStatus, @Gas, @Pass, @Chassis, @Motor, @Reg, 0, 0, @HasGas, @Km, @Km);
                SELECT SCOPE_IDENTITY();", conn, tx))
            {
                cmd.Parameters.AddWithValue("@VNum", carNumberId);
                cmd.Parameters.AddWithValue("@VType", ddlCarModel.SelectedValue);
                cmd.Parameters.AddWithValue("@VModel", ddlCarBody.SelectedValue);
                cmd.Parameters.AddWithValue("@VYear", ddlYear.SelectedValue);
                cmd.Parameters.AddWithValue("@VStatus", ddlStatus.SelectedValue);
                cmd.Parameters.AddWithValue("@Gas", ddlFuelType.SelectedValue);
                cmd.Parameters.AddWithValue("@Pass", txtPassengers.Text.Trim());
                cmd.Parameters.AddWithValue("@Chassis", txtChassis.Text.Trim().ToUpper());
                cmd.Parameters.AddWithValue("@Motor", txtMotor.Text.Trim());
                cmd.Parameters.AddWithValue("@Reg", DateTime.Now);
                cmd.Parameters.AddWithValue("@HasGas", ddlNaturalGas.SelectedValue == "1");
                cmd.Parameters.AddWithValue("@Km", InitialKm());
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void UpdateCarAndDetails(SqlConnection conn, SqlTransaction tx, int carNumberId, int vehicleId)
        {
            using (SqlCommand cmd = new SqlCommand(@"UPDATE car_numbers SET letter1=@L1, letter2=@L2, letter3=@L3, plate_numbers=@N WHERE car_number_id=@Id", conn, tx))
            {
                AddPlateParams(cmd);
                cmd.Parameters.AddWithValue("@Id", carNumberId);
                cmd.ExecuteNonQuery();
            }
            using (SqlCommand cmd = new SqlCommand(@"UPDATE main_vehicle_details
                SET v_type=@VType, v_model=@VModel, v_year=@VYear, v_statues=@VStatus, gas_type=@Gas, passenger=@Pass,
                    motor_num=@Motor, has_natural_gas=@HasGas, initial_km=@Km
                WHERE v_id=@V", conn, tx))
            {
                cmd.Parameters.AddWithValue("@VType", ddlCarModel.SelectedValue);
                cmd.Parameters.AddWithValue("@VModel", ddlCarBody.SelectedValue);
                cmd.Parameters.AddWithValue("@VYear", ddlYear.SelectedValue);
                cmd.Parameters.AddWithValue("@VStatus", ddlStatus.SelectedValue);
                cmd.Parameters.AddWithValue("@Gas", ddlFuelType.SelectedValue);
                cmd.Parameters.AddWithValue("@Pass", txtPassengers.Text.Trim());
                cmd.Parameters.AddWithValue("@Motor", txtMotor.Text.Trim());
                cmd.Parameters.AddWithValue("@HasGas", ddlNaturalGas.SelectedValue == "1");
                cmd.Parameters.AddWithValue("@Km", InitialKm());
                cmd.Parameters.AddWithValue("@V", vehicleId);
                cmd.ExecuteNonQuery();
            }
        }

        private static object DbNullIfEmpty(string s) { return string.IsNullOrWhiteSpace(s) ? DBNull.Value : (object)s.Trim(); }
        private static object DbDate(string s) { DateTime d; return DateTime.TryParse(s, out d) ? (object)d : DBNull.Value; }

        private void SaveLicenseAndInsurance(SqlConnection conn, SqlTransaction tx, int vehicleId, bool edit)
        {
            bool hasLic = !string.IsNullOrWhiteSpace(txtLicenseNumber.Text);
            DateTime issue = DateTime.Now, expiry = DateTime.Now;
            bool newLicense = false;

            if (hasLic)
            {
                issue = DateTime.Parse(txtIssueDate.Text);
                expiry = DateTime.Parse(txtExpiryDate.Text);
                newLicense = !edit || EditLicId == 0 || chkNewLicense.Checked;

                string sql = newLicense
                    ? @"INSERT INTO vehicle_licenses (vehicle_id, license_number, license_type_id, issue_date, expiry_date, traffic_unit_id, renewal_cost,
                            registration_number, technical_inspection_date, technical_inspection_expiry, notes, is_active)
                        VALUES (@V, @No, @Type, @Iss, @Exp, @Tu, @Cost, @Reg, @Td, @Te, @Notes, 1)"
                    : @"UPDATE vehicle_licenses SET license_number=@No, license_type_id=@Type, issue_date=@Iss, expiry_date=@Exp, traffic_unit_id=@Tu,
                            renewal_cost=@Cost, registration_number=@Reg, technical_inspection_date=@Td, technical_inspection_expiry=@Te, notes=@Notes
                        WHERE license_id=@Id";

                using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@No", txtLicenseNumber.Text.Trim());
                    cmd.Parameters.AddWithValue("@Type", Convert.ToInt32(ddlLicenseType.SelectedValue));
                    cmd.Parameters.AddWithValue("@Iss", issue);
                    cmd.Parameters.AddWithValue("@Exp", expiry);
                    cmd.Parameters.AddWithValue("@Tu", string.IsNullOrEmpty(ddlTrafficUnit.SelectedValue) ? DBNull.Value : (object)Convert.ToInt32(ddlTrafficUnit.SelectedValue));
                    cmd.Parameters.AddWithValue("@Cost", string.IsNullOrEmpty(txtRenewCost.Text) ? DBNull.Value : (object)Convert.ToDecimal(txtRenewCost.Text));
                    cmd.Parameters.AddWithValue("@Reg", DbNullIfEmpty(txtRegistrationNumber.Text));
                    cmd.Parameters.AddWithValue("@Td", DbDate(txtTechInspectionDate.Text));
                    cmd.Parameters.AddWithValue("@Te", DbDate(txtTechInspectionExpiry.Text));
                    cmd.Parameters.AddWithValue("@Notes", DbNullIfEmpty(txtLicenseNotes.Text));
                    if (newLicense) cmd.Parameters.AddWithValue("@V", vehicleId);
                    else cmd.Parameters.AddWithValue("@Id", EditLicId);
                    cmd.ExecuteNonQuery();
                }
            }

            if (ddlMandatoryInsurance.SelectedValue != "" && hasLic)
            {
                bool updateMand = edit && EditMandId > 0 && !newLicense;
                decimal cost = string.IsNullOrEmpty(txtMandatoryInsuranceCost.Text) ? 0 : Convert.ToDecimal(txtMandatoryInsuranceCost.Text);
                UpsertInsurance(conn, tx, vehicleId, updateMand ? EditMandId : 0, ddlMandatoryInsurance.SelectedValue, MandatoryName,
                                issue, expiry, cost, txtMandatoryInsuranceNotes.Text);
            }

            if (ddlInsuranceCompany.SelectedValue != "")
            {
                bool updateComp = edit && EditCompId > 0 && !chkNewInsurance.Checked;
                decimal cost = string.IsNullOrEmpty(txtInsuranceCost.Text) ? 0 : Convert.ToDecimal(txtInsuranceCost.Text);
                UpsertInsurance(conn, tx, vehicleId, updateComp ? EditCompId : 0, ddlInsuranceCompany.SelectedValue, ComprehensiveName,
                                DateTime.Parse(txtInsuranceStartDate.Text), DateTime.Parse(txtInsuranceEndDate.Text), cost, txtInsuranceNotes.Text);
            }
        }

        private void UpsertInsurance(SqlConnection conn, SqlTransaction tx, int vehicleId, int existingId, string company, string name,
                                     DateTime start, DateTime end, decimal cost, string notes)
        {
            if (existingId > 0)
            {
                using (SqlCommand cmd = new SqlCommand(@"UPDATE car_insurance SET company_name=@Co, start_date=@S, end_date=@E, cost=@C, notes=@N WHERE insurance_id=@Id", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Co", company);
                    cmd.Parameters.AddWithValue("@S", start);
                    cmd.Parameters.AddWithValue("@E", end);
                    cmd.Parameters.AddWithValue("@C", cost);
                    cmd.Parameters.AddWithValue("@N", DbNullIfEmpty(notes));
                    cmd.Parameters.AddWithValue("@Id", existingId);
                    cmd.ExecuteNonQuery();
                }
                return;
            }

            int insuranceId;
            using (SqlCommand cmd = new SqlCommand(@"INSERT INTO car_insurance (company_name, insurance_name, start_date, end_date, cost, notes, reg_date, deleted, hide)
                VALUES (@Co, @Name, @S, @E, @C, @N, GETDATE(), 0, 0); SELECT SCOPE_IDENTITY();", conn, tx))
            {
                cmd.Parameters.AddWithValue("@Co", company);
                cmd.Parameters.AddWithValue("@Name", name);
                cmd.Parameters.AddWithValue("@S", start);
                cmd.Parameters.AddWithValue("@E", end);
                cmd.Parameters.AddWithValue("@C", cost);
                cmd.Parameters.AddWithValue("@N", DbNullIfEmpty(notes));
                insuranceId = Convert.ToInt32(cmd.ExecuteScalar());
            }
            using (SqlCommand cmd = new SqlCommand("INSERT INTO vehicle_insurance (vehicle_id, insurance_id) VALUES (@V, @I)", conn, tx))
            {
                cmd.Parameters.AddWithValue("@V", vehicleId);
                cmd.Parameters.AddWithValue("@I", insuranceId);
                cmd.ExecuteNonQuery();
            }
        }

        #endregion

        #region Vehicle grids (search + edit)

        private string GetFilter(GridView gv) { return (ViewState["Filter_" + gv.ID] as string) ?? ""; }
        private void SetFilter(GridView gv, string f) { ViewState["Filter_" + gv.ID] = f ?? ""; gv.PageIndex = 0; }

        private void BindVehicleGrid(GridView gv)
        {
            try
            {
                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT mvd.v_id, mvd.chassis, " + CarDisplaySql + @" AS car_display, ct.car_brand, ct.car_type_name, mvd.v_year, cs.status
                    FROM main_vehicle_details mvd
                    LEFT JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                    LEFT JOIN car_types ct ON mvd.v_type = ct.car_type_id
                    LEFT JOIN car_status cs ON mvd.v_statues = cs.s_id
                    WHERE mvd.deleted = 0 AND mvd.chassis IS NOT NULL
                      AND (@F = '' OR UPPER(LTRIM(RTRIM(mvd.chassis))) = @F)
                    ORDER BY mvd.chassis", conn))
                {
                    cmd.Parameters.Add("@F", SqlDbType.NVarChar, 50).Value = GetFilter(gv);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                gv.DataSource = dt;
                gv.DataBind();
            }
            catch (Exception ex) { ShowMessage("خطأ في تحميل السيارات: " + ex.Message); }
        }

        private int FindVehicleIdByChassis(string chassis)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 v_id FROM main_vehicle_details WHERE deleted = 0 AND UPPER(LTRIM(RTRIM(chassis))) = @C ORDER BY v_id DESC", conn))
            {
                cmd.Parameters.Add("@C", SqlDbType.NVarChar, 50).Value = chassis;
                conn.Open();
                object o = cmd.ExecuteScalar();
                return o == null ? 0 : Convert.ToInt32(o);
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

        protected void GvSearchChassis_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvSearchChassis.PageIndex = e.NewPageIndex; BindVehicleGrid(gvSearchChassis); }
        protected void GvEditChassis_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvEditChassis.PageIndex = e.NewPageIndex; BindVehicleGrid(gvEditChassis); }

        protected void GvSearchChassis_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectCar" || ScopedToOwnCars) return;
            int id;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out id) && id > 0)
            {
                ShowVehicleResult(id);
                // car chosen: hide the header, the button, the drop-down and the grid
                if (resultBox.Visible) pnlSearchGrid.Visible = false;
            }
        }

        protected void GvEditChassis_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectCar" || !CanEdit) return;
            int id;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out id) && id > 0)
            {
                OpenEditFor(id);
                // car chosen: hide the header, the button, the drop-down and the grid
                if (pnlForm.Visible) pnlEditPick.Visible = false;
            }
        }

        #endregion

        #region View section

        private void ShowVehicleResult(int vehicleId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    object carNumberObj;
                    using (SqlCommand cmd = new SqlCommand("SELECT v_num FROM main_vehicle_details WHERE v_id = @V", conn))
                    {
                        cmd.Parameters.AddWithValue("@V", vehicleId);
                        carNumberObj = cmd.ExecuteScalar();
                    }
                    if (carNumberObj == null || carNumberObj == DBNull.Value) { ShowMessage("لا توجد بيانات للسيارة"); resultBox.Visible = false; return; }

                    _currentCarNumberId = Convert.ToInt32(carNumberObj);
                    _currentVehicleId = vehicleId;
                    hdnCarNumberId.Value = _currentCarNumberId.ToString();
                    hdnVehicleID.Value = _currentVehicleId.ToString();

                    gvInsurance.PageIndex = 0; gvMaintenance.PageIndex = 0; gvLicense.PageIndex = 0;

                    LoadVehicleData(conn);
                    resultBox.Visible = true;
                    ShowSuccess("تم العثور على السيارة");
                    upInsurance.Update(); upMaintenance.Update(); upLicense.Update();
                }
                catch (Exception ex) { ShowMessage("خطأ: " + ex.Message); }
            }
        }

        private bool DriverHasCarOnRoute(int carNumberId)
        {
            int? empId = AuthHelper.CurrentEmployeeId;
            if (!empId.HasValue) return false;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(@"SELECT COUNT(*) FROM routes r INNER JOIN main_vehicle_details mvd ON r.car_id = mvd.v_id
                    WHERE r.driver_id = @E AND mvd.v_num = @C", conn))
                {
                    cmd.Parameters.Add("@E", SqlDbType.Int).Value = empId.Value;
                    cmd.Parameters.Add("@C", SqlDbType.Int).Value = carNumberId;
                    conn.Open();
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
            catch { return false; }
        }

        private void LoadDriverCars()
        {
            ddlDriverCar.Items.Clear();
            int? empId = AuthHelper.CurrentEmployeeId;
            if (!empId.HasValue) { ddlDriverCar.Items.Add(new ListItem("-- لا توجد سيارات --", "")); return; }
            try
            {
                string query = @"
                    SELECT DISTINCT x.car_number_id, x.car_display FROM (
                        SELECT cn.car_number_id, " + CarDisplaySql + @" AS car_display
                        FROM routes r INNER JOIN main_vehicle_details mvd ON r.car_id = mvd.v_id
                        INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                        WHERE r.driver_id = @E AND r.car_id IS NOT NULL AND cn.is_active = 1
                        UNION ALL
                        SELECT cn.car_number_id, " + CarDisplaySql + @" AS car_display
                        FROM operation_command oc INNER JOIN car_numbers cn ON oc.v_number = cn.car_number_id
                        WHERE oc.driver_name = @E AND oc.deleted = 0 AND ISNULL(oc.trip_status, 0) <> 2
                    ) x ORDER BY x.car_display";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@E", SqlDbType.Int).Value = empId.Value;
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                if (dt.Rows.Count == 0) { ddlDriverCar.Items.Add(new ListItem("-- لا توجد سيارات لك --", "")); return; }
                if (dt.Rows.Count > 1) ddlDriverCar.Items.Add(new ListItem("-- اختر السيارة --", ""));
                foreach (DataRow row in dt.Rows)
                    ddlDriverCar.Items.Add(new ListItem(row["car_display"].ToString().Trim(), row["car_number_id"].ToString()));
            }
            catch
            {
                ddlDriverCar.Items.Clear();
                ddlDriverCar.Items.Add(new ListItem("-- لا توجد سيارات --", ""));
            }
        }

        private int GetLastWorkOrderKilometer(int carNumberId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(@"SELECT TOP 1 ISNULL(kilometer_end, 0) FROM operation_command
                    WHERE v_number = @C AND kilometer_end IS NOT NULL AND kilometer_end > 0
                    ORDER BY mission_ending_time DESC, mission_id DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@C", carNumberId);
                    conn.Open();
                    object o = cmd.ExecuteScalar();
                    return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
                }
            }
            catch { return 0; }
        }

        private void LoadVehicleData(SqlConnection conn)
        {
            string query = @"SELECT mvd.chassis, mvd.motor_num, mvd.v_year, mvd.passenger, mvd.note, mvd.has_natural_gas, mvd.initial_km,
                            ct.car_brand, ct.car_type_name AS model_name, cbt.body_name, cs.status AS status_name, ft.type AS fuel_type_name,
                            " + CarDisplaySql + @" AS car_display
                    FROM main_vehicle_details mvd
                    LEFT JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                    LEFT JOIN car_types ct ON mvd.v_type = ct.car_type_id
                    LEFT JOIN car_body_type cbt ON mvd.v_model = cbt.body_id
                    LEFT JOIN car_status cs ON mvd.v_statues = cs.s_id
                    LEFT JOIN fuel_type ft ON mvd.gas_type = ft.fuel_id
                    WHERE mvd.v_id = @V";

            decimal lastOdometer = 0;
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@V", _currentVehicleId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        lblCarNumber.Text = r["car_display"] != DBNull.Value ? r["car_display"].ToString().Trim() : "";
                        txtType.Text = r["car_brand"]?.ToString() ?? "";
                        txtModel.Text = r["model_name"]?.ToString() ?? "";
                        txtCarBody.Text = r["body_name"]?.ToString() ?? "";
                        txtYear.Text = r["v_year"]?.ToString() ?? "";
                        txtStatus.Text = r["status_name"]?.ToString() ?? "";
                        txtChassisView.Text = r["chassis"]?.ToString() ?? "";
                        txtMotorView.Text = r["motor_num"]?.ToString() ?? "";
                        txtGasView.Text = r["fuel_type_name"]?.ToString() ?? "";
                        txtPassengersView.Text = r["passenger"]?.ToString() ?? "";
                        txtNoteView.Text = r["note"]?.ToString() ?? "";
                        object g = r["has_natural_gas"];
                        txtNaturalGasView.Text = (g != DBNull.Value && Convert.ToBoolean(g)) ? "نعم" : "لا";
                        lblInitialKM.Text = (r["initial_km"] != DBNull.Value ? Convert.ToDecimal(r["initial_km"]) : 0).ToString("N0");
                        lastOdometer = GetLastWorkOrderKilometer(_currentCarNumberId);
                        lblCurrentKM.Text = lastOdometer.ToString("N0");
                    }
                }
            }

            LoadCurrentLicense(conn);
            LoadMandatoryInsuranceForCurrentLicense(conn);
            LoadEngineOverhaulInfo(conn, _currentVehicleId);
            CheckMaintenanceAlerts(conn, _currentVehicleId, (int)lastOdometer);
            LoadInsuranceData(conn);
            LoadMaintenanceData(conn);
            LoadLicenseHistoryData(conn);
        }

        private void LoadEngineOverhaulInfo(SqlConnection conn, int vehicleId)
        {
            engineOverhaulRow.Visible = false;
            try
            {
                using (SqlCommand cmd = new SqlCommand("SELECT EngineOverhaulDate, EngineOverhaulOdometer, EngineOverhaulCost, EngineOverhaulNotes FROM main_vehicle_details WHERE v_id = @V", conn))
                {
                    cmd.Parameters.AddWithValue("@V", vehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read() || r["EngineOverhaulDate"] == DBNull.Value) return;
                        DateTime d = Convert.ToDateTime(r["EngineOverhaulDate"]);
                        int odo = r["EngineOverhaulOdometer"] != DBNull.Value ? Convert.ToInt32(r["EngineOverhaulOdometer"]) : 0;
                        decimal cost = r["EngineOverhaulCost"] != DBNull.Value ? Convert.ToDecimal(r["EngineOverhaulCost"]) : 0;
                        string notes = r["EngineOverhaulNotes"] != DBNull.Value ? r["EngineOverhaulNotes"].ToString() : "";

                        int since = Math.Max(0, GetLastWorkOrderKilometer(_currentCarNumberId) - odo);
                        lblEngineOverhaulDate.Text = d.ToString("yyyy-MM-dd");
                        lblEngineOverhaulOdometer.Text = odo.ToString("N0");
                        lblEngineOverhaulDistance.Text = since.ToString("N0");
                        lblEngineOverhaulCost.Text = cost.ToString("N2");
                        lblEngineOverhaulNotes.Text = string.IsNullOrEmpty(notes) ? "—" : notes;

                        string msg, cls;
                        if (since <= 50000) { msg = $"🟢 حالة الموتور جيدة - تم قطع {since:N0} كم منذ العمرة"; cls = "alert-success"; }
                        else if (since <= 100000) { msg = $"🟡 يحتاج إلى متابعة - تم قطع {since:N0} كم منذ العمرة"; cls = "alert-warning"; }
                        else { msg = $"🔴 يحتاج إلى عمرة جديدة - تم قطع {since:N0} كم منذ العمرة"; cls = "alert-danger"; }
                        lblOverhaulStatus.Text = msg;
                        overhaulStatusDiv.Attributes["class"] = "alert mt-2 " + cls;
                        engineOverhaulRow.Visible = true;
                    }
                }
            }
            catch { engineOverhaulRow.Visible = false; }
        }

        private void LoadCurrentLicense(SqlConnection conn)
        {
            SetDefaultLicenseValues();
            licenseWarning.Visible = false;
            try
            {
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT TOP 1 vl.license_number, CONVERT(DATE, vl.issue_date) AS issue_date, CONVERT(DATE, vl.expiry_date) AS expiry_date,
                           tu.name AS traffic_unit, lt.type AS license_type
                    FROM vehicle_licenses vl
                    LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
                    WHERE vl.vehicle_id = @V AND (vl.deleted = 0 OR vl.deleted IS NULL)
                    ORDER BY vl.issue_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", _currentVehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            txtCurrentLicenseNumber.Text = r["license_number"]?.ToString() ?? "غير محدد";
                            txtLicenseStartView.Text = r["issue_date"] != DBNull.Value ? Convert.ToDateTime(r["issue_date"]).ToString("dd/MM/yyyy") : "غير محدد";
                            txtLicenseEndView.Text = r["expiry_date"] != DBNull.Value ? Convert.ToDateTime(r["expiry_date"]).ToString("dd/MM/yyyy") : "غير محدد";
                            txtTrafficUnitView.Text = r["traffic_unit"]?.ToString() ?? "غير محدد";
                            txtLicenseTypeView.Text = r["license_type"]?.ToString() ?? "غير محدد";
                            if (r["expiry_date"] != DBNull.Value) CheckLicenseExpiration(r["expiry_date"]);
                        }
                        else
                        {
                            licenseWarning.Visible = true;
                            lblLicenseWarning.Text = "لا توجد بيانات ترخيص مسجلة لهذه السيارة.";
                        }
                    }
                }
            }
            catch { SetDefaultLicenseValues(); }
        }

        private void SetDefaultLicenseValues()
        {
            txtCurrentLicenseNumber.Text = "غير محدد"; txtLicenseStartView.Text = "غير محدد"; txtLicenseEndView.Text = "غير محدد";
            txtTrafficUnitView.Text = "غير محدد"; txtLicenseTypeView.Text = "غير محدد";
        }

        private void CheckLicenseExpiration(object expiryDateObj)
        {
            DateTime expiry = Convert.ToDateTime(expiryDateObj);
            int days = (expiry - DateTime.Now).Days;
            if (days < 0) { licenseWarning.Visible = true; lblLicenseWarning.Text = "انتهت صلاحية الترخيص! يرجى تجديد الترخيص فوراً."; }
            else if (days <= 30) { licenseWarning.Visible = true; lblLicenseWarning.Text = $"تنبيه: ينتهي الترخيص بعد {days} يوم (تاريخ الانتهاء: {expiry:dd/MM/yyyy})."; }
            else if (days <= 60) { licenseWarning.Visible = true; lblLicenseWarning.Text = $"ملاحظة: ينتهي الترخيص بعد {days} يوم (تاريخ الانتهاء: {expiry:dd/MM/yyyy})."; }
        }

        private void LoadMandatoryInsuranceForCurrentLicense(SqlConnection conn)
        {
            string hide = "$('#mandatoryInsuranceContainer').hide();";
            try
            {
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT TOP 1 ci.company_name, ci.cost, ci.notes, ci.start_date, ci.end_date
                    FROM car_insurance ci INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @V AND ci.insurance_name = N'تأمين إجباري' AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.reg_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", _currentVehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) { ScriptManager.RegisterStartupScript(this, GetType(), "hideMand", hide, true); return; }

                        string company = r["company_name"]?.ToString() ?? "-";
                        decimal cost = r["cost"] != DBNull.Value ? Convert.ToDecimal(r["cost"]) : 0;
                        string notes = r["notes"]?.ToString() ?? "";
                        DateTime s = r["start_date"] != DBNull.Value ? Convert.ToDateTime(r["start_date"]) : DateTime.MinValue;
                        DateTime en = r["end_date"] != DBNull.Value ? Convert.ToDateTime(r["end_date"]) : DateTime.MinValue;

                        string html = "<div class='alert alert-info mt-3' style='background:#eaf6fc; border-right:4px solid #1d4ed8; border-radius:8px; padding:15px;'>" +
                            "<strong><i class='fas fa-shield-alt'></i> التأمين الإجباري المرتبط بالترخيص:</strong><div class='row mt-2'>" +
                            "<div class='col-md-4'><strong>شركة التأمين:</strong> " + System.Web.HttpUtility.HtmlEncode(company) + "</div>" +
                            "<div class='col-md-4'><strong>التكلفة:</strong> " + cost.ToString("N2") + " ج.م</div>" +
                            "<div class='col-md-4'><strong>المدة:</strong> " + s.ToString("yyyy-MM-dd") + " إلى " + en.ToString("yyyy-MM-dd") + "</div>" +
                            (string.IsNullOrEmpty(notes) ? "" : "<div class='col-md-12 mt-2'><strong>ملاحظات:</strong> " + System.Web.HttpUtility.HtmlEncode(notes) + "</div>") +
                            "</div></div>";
                        string script = "$('#mandatoryInsuranceContainer').html('" + html.Replace("\\", "\\\\").Replace("'", "\\'") + "').show();";
                        ScriptManager.RegisterStartupScript(this, GetType(), "showMand", script, true);
                    }
                }
            }
            catch { ScriptManager.RegisterStartupScript(this, GetType(), "hideMand", hide, true); }
        }

        private void SetCount(string id, int count)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "cnt_" + id,
                "var e=document.getElementById('" + id + "'); if(e) e.textContent='" + count + "';", true);
        }

        private void LoadLicenseHistoryData(SqlConnection conn)
        {
            try
            {
                DataTable dt = new DataTable();
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT vl.license_id, vl.license_number, lt.type AS license_type, CONVERT(DATE, vl.issue_date) AS issue_date,
                           CONVERT(DATE, vl.expiry_date) AS expiry_date, tu.name AS traffic_unit, vl.renewal_cost
                    FROM vehicle_licenses vl
                    LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF
                    WHERE vl.vehicle_id = @V AND (vl.deleted = 0 OR vl.deleted IS NULL)
                    ORDER BY vl.issue_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", _currentVehicleId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                gvLicense.DataSource = dt; gvLicense.DataBind();
                SetCount("licenseCount", dt.Rows.Count);
            }
            catch { gvLicense.DataSource = null; gvLicense.DataBind(); SetCount("licenseCount", 0); }
        }

        private void LoadInsuranceData(SqlConnection conn)
        {
            try
            {
                DataTable dt = new DataTable();
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT ci.insurance_id, ci.company_name, ci.insurance_name, ci.start_date, ci.end_date, ci.cost, ci.notes
                    FROM car_insurance ci INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @V AND (ci.deleted IS NULL OR ci.deleted = 0)
                    ORDER BY ci.end_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", _currentVehicleId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                gvInsurance.DataSource = dt; gvInsurance.DataBind();
                SetCount("insuranceCount", dt.Rows.Count);
            }
            catch { gvInsurance.DataSource = null; gvInsurance.DataBind(); SetCount("insuranceCount", 0); }
        }

        private void LoadMaintenanceData(SqlConnection conn)
        {
            try
            {
                DataTable dt = new DataTable();
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT mh.ServiceDate, vm.MaintenanceType,
                           ISNULL(mh.OdometerReading, 0) AS OdometerReading, ISNULL(mh.Cost, 0) AS Cost, ISNULL(mh.Notes, N'') AS Notes,
                           ISNULL((SELECT STRING_AGG(mp.PartName, N', ') FROM MaintenanceHistoryParts mhp
                                   INNER JOIN MaintenanceParts mp ON mhp.PartID = mp.PartID WHERE mhp.HistoryID = mh.HistoryID), N'—') AS PartsNames
                    FROM MaintenanceHistory mh INNER JOIN VehicleMaintenance vm ON mh.HistoryID = vm.history
                    WHERE mh.VehicleID = @V
                    ORDER BY mh.ServiceDate DESC, mh.HistoryID DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", _currentVehicleId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                gvMaintenance.DataSource = dt; gvMaintenance.DataBind();
                SetCount("maintenanceCount", dt.Rows.Count);
            }
            catch { gvMaintenance.DataSource = null; gvMaintenance.DataBind(); SetCount("maintenanceCount", 0); }
        }

        protected void GvInsurance_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvInsurance.PageIndex = e.NewPageIndex;
            using (SqlConnection conn = new SqlConnection(_connectionString)) { conn.Open(); LoadInsuranceData(conn); }
        }

        protected void GvMaintenance_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvMaintenance.PageIndex = e.NewPageIndex;
            if (_currentVehicleId > 0) using (SqlConnection conn = new SqlConnection(_connectionString)) { conn.Open(); LoadMaintenanceData(conn); }
        }

        protected void GvLicense_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvLicense.PageIndex = e.NewPageIndex;
            if (_currentVehicleId > 0) using (SqlConnection conn = new SqlConnection(_connectionString)) { conn.Open(); LoadLicenseHistoryData(conn); }
        }

        protected void ViewInsurance_Click(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(((LinkButton)sender).CommandArgument);
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT ci.company_name, ci.insurance_name, CONVERT(DATE, ci.start_date) AS start_date, CONVERT(DATE, ci.end_date) AS end_date, ci.cost, ci.notes,
                           CASE WHEN GETDATE() BETWEEN ci.start_date AND ci.end_date THEN N'ساري' WHEN GETDATE() > ci.end_date THEN N'منتهي' ELSE N'لم يبدأ' END AS status
                    FROM car_insurance ci WHERE ci.insurance_id = @I", conn))
                {
                    cmd.Parameters.AddWithValue("@I", id);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return;
                        var d = new Dictionary<string, object>();
                        d["شركة التأمين"] = r["company_name"]?.ToString() ?? "-";
                        d["نوع التأمين"] = r["insurance_name"]?.ToString() ?? ComprehensiveName;
                        d["تاريخ البداية"] = r["start_date"] != DBNull.Value ? Convert.ToDateTime(r["start_date"]).ToString("yyyy-MM-dd") : "-";
                        d["تاريخ النهاية"] = r["end_date"] != DBNull.Value ? Convert.ToDateTime(r["end_date"]).ToString("yyyy-MM-dd") : "-";
                        d["التكلفة"] = r["cost"] != DBNull.Value ? string.Format("{0:N2}", r["cost"]) + " ج.م" : "0 ج.م";
                        d["الحالة"] = r["status"]?.ToString() ?? "-";
                        d["ملاحظات"] = r["notes"]?.ToString() ?? "لا توجد ملاحظات";
                        ScriptManager.RegisterStartupScript(this, GetType(), "showModal", "showDetailsModal('تفاصيل التأمين', " + new JavaScriptSerializer().Serialize(d) + ");", true);
                    }
                }
            }
        }

        protected void ViewLicenseDetails_Click(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(((LinkButton)sender).CommandArgument);
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string no = "", type = "", iss = "", exp = "", unit = "", cost = "0", reg = "";
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT vl.license_number, lt.type AS license_type, CONVERT(DATE, vl.issue_date) AS issue_date, CONVERT(DATE, vl.expiry_date) AS expiry_date,
                           tu.name AS traffic_unit, vl.renewal_cost, vl.registration_number
                    FROM vehicle_licenses vl LEFT JOIN v_license_type lt ON vl.license_type_id = lt.id_LT
                    LEFT JOIN traffic_unit tu ON vl.traffic_unit_id = tu.id_TF WHERE vl.license_id = @L", conn))
                {
                    cmd.Parameters.AddWithValue("@L", id);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            no = r["license_number"]?.ToString() ?? "-"; type = r["license_type"]?.ToString() ?? "-";
                            iss = r["issue_date"] != DBNull.Value ? Convert.ToDateTime(r["issue_date"]).ToString("yyyy-MM-dd") : "-";
                            exp = r["expiry_date"] != DBNull.Value ? Convert.ToDateTime(r["expiry_date"]).ToString("yyyy-MM-dd") : "-";
                            unit = r["traffic_unit"]?.ToString() ?? "-";
                            cost = r["renewal_cost"] != DBNull.Value ? Convert.ToDecimal(r["renewal_cost"]).ToString("N2") : "0";
                            reg = r["registration_number"]?.ToString() ?? "-";
                        }
                    }
                }

                string ic = "-", icost = "0", is_ = "-", ie = "-";
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT TOP 1 ci.company_name, ci.cost, CONVERT(DATE, ci.start_date) AS s, CONVERT(DATE, ci.end_date) AS e
                    FROM car_insurance ci INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @V AND ci.insurance_name = N'تأمين إجباري' AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.reg_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", _currentVehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            ic = r["company_name"]?.ToString() ?? "-";
                            icost = r["cost"] != DBNull.Value ? Convert.ToDecimal(r["cost"]).ToString("N2") : "0";
                            is_ = r["s"] != DBNull.Value ? Convert.ToDateTime(r["s"]).ToString("yyyy-MM-dd") : "-";
                            ie = r["e"] != DBNull.Value ? Convert.ToDateTime(r["e"]).ToString("yyyy-MM-dd") : "-";
                        }
                    }
                }

                var data = new
                {
                    license_number = no,
                    license_type = type,
                    issue_date = iss,
                    expiry_date = exp,
                    traffic_unit = unit,
                    renewal_cost = cost,
                    registration_number = reg,
                    mandatory_insurance_company = ic,
                    mandatory_insurance_cost = icost,
                    mandatory_insurance_start_date = is_,
                    mandatory_insurance_end_date = ie
                };
                ScriptManager.RegisterStartupScript(this, GetType(), "showModal", "showLicenseDetailsWithInsurance(" + new JavaScriptSerializer().Serialize(data) + ");", true);
            }
        }

        private void ClearAllData()
        {
            lblCarNumber.Text = "";
            txtType.Text = ""; txtModel.Text = ""; txtYear.Text = ""; txtStatus.Text = ""; txtChassisView.Text = ""; txtMotorView.Text = "";
            txtGasView.Text = ""; txtPassengersView.Text = ""; txtLicenseTypeView.Text = ""; txtLicenseStartView.Text = "";
            txtLicenseEndView.Text = ""; txtTrafficUnitView.Text = ""; txtCurrentLicenseNumber.Text = ""; txtNoteView.Text = "";
            txtNaturalGasView.Text = ""; txtCarBody.Text = ""; lblInitialKM.Text = "0"; lblCurrentKM.Text = "0";
            gvInsurance.DataSource = null; gvInsurance.DataBind();
            gvMaintenance.DataSource = null; gvMaintenance.DataBind();
            gvLicense.DataSource = null; gvLicense.DataBind();
            licenseWarning.Visible = false; engineOverhaulRow.Visible = false; pnlAlerts.Visible = false;
            rptAlerts.DataSource = null; rptAlerts.DataBind();
            SetCount("insuranceCount", 0); SetCount("maintenanceCount", 0); SetCount("licenseCount", 0);
        }

        #endregion

        #region Edit tab

        private void OpenEditFor(int vehicleId)
        {
            if (!CanEdit) return;
            HideMessages();

            ViewState["FormMode"] = "edit";
            lblFormTitle.Text = "تعديل بيانات السيارة";
            btnClear.Text = "إغلاق";
            EditVehicleId = vehicleId;
            LoadEditForm(vehicleId);
            pnlForm.Visible = true;
        }

        private void LoadEditForm(int vehicleId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                int carNumberId; string chassis;
                using (SqlCommand cmd = new SqlCommand(@"SELECT mvd.v_num, mvd.chassis FROM main_vehicle_details mvd WHERE mvd.v_id = @V", conn))
                {
                    cmd.Parameters.AddWithValue("@V", vehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) { ShowMessage("لا توجد بيانات للسيارة"); return; }
                        carNumberId = Convert.ToInt32(r["v_num"]);
                        chassis = r["chassis"]?.ToString() ?? "";
                    }
                }
                EditCarNumberId = carNumberId;
                SetChassisLocked(true);
                txtChassis.Text = chassis;

                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT mvd.motor_num, mvd.v_year, mvd.passenger, mvd.has_natural_gas, mvd.initial_km, mvd.v_statues, mvd.gas_type,
                           ct.car_brand, ct.car_type_id, cbt.body_id,
                           " + CarDisplaySql + @" AS car_display
                    FROM main_vehicle_details mvd
                    INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                    LEFT JOIN car_types ct ON mvd.v_type = ct.car_type_id
                    LEFT JOIN car_body_type cbt ON mvd.v_model = cbt.body_id
                    WHERE mvd.v_id = @V", conn))
                {
                    cmd.Parameters.AddWithValue("@V", vehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            var parts = (r["car_display"]?.ToString() ?? "").Split(' ');
                            txtCarLetter1.Text = parts.Length > 0 ? parts[0] : "";
                            txtCarLetter2.Text = parts.Length > 1 ? parts[1] : "";
                            txtCarLetter3.Text = parts.Length > 2 ? parts[2] : "";
                            txtCarNumbers.Text = parts.Length > 3 ? parts[3] : "";
                            txtMotor.Text = r["motor_num"]?.ToString() ?? "";
                            txtPassengers.Text = r["passenger"]?.ToString() ?? "";
                            txtInitialKM.Text = r["initial_km"] != DBNull.Value ? Convert.ToDecimal(r["initial_km"]).ToString("0.##") : "";
                            SelectValue(ddlYear, r["v_year"]?.ToString() ?? "");
                            SelectValue(ddlStatus, r["v_statues"]?.ToString() ?? "");
                            SelectValue(ddlFuelType, r["gas_type"]?.ToString() ?? "");
                            SelectValue(ddlNaturalGas, (r["has_natural_gas"] != DBNull.Value && Convert.ToBoolean(r["has_natural_gas"])) ? "1" : "0");
                            SelectValue(ddlCarBody, r["body_id"]?.ToString() ?? "");
                            SelectValue(ddlCarType, r["car_brand"]?.ToString() ?? "", r["car_brand"]?.ToString());
                            LoadModelsByBrand(ddlCarType.SelectedValue);
                            SelectValue(ddlCarModel, r["car_type_id"]?.ToString() ?? "");
                        }
                    }
                }

                ClearLicenseFields();
                ClearInsuranceFields();
                EditLicId = 0; EditMandId = 0; EditCompId = 0;
                boxNewLicense.Visible = true;
                boxNewInsurance.Visible = true;

                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT TOP 1 license_id, license_number, license_type_id, issue_date, expiry_date, traffic_unit_id,
                           renewal_cost, registration_number, technical_inspection_date, technical_inspection_expiry, notes
                    FROM vehicle_licenses
                    WHERE vehicle_id = @V AND (deleted = 0 OR deleted IS NULL)
                    ORDER BY issue_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", vehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            EditLicId = Convert.ToInt32(r["license_id"]);
                            txtLicenseNumber.Text = r["license_number"]?.ToString() ?? "";
                            SelectValue(ddlLicenseType, r["license_type_id"]?.ToString() ?? "");
                            txtIssueDate.Text = r["issue_date"] != DBNull.Value ? Convert.ToDateTime(r["issue_date"]).ToString("yyyy-MM-dd") : "";
                            txtExpiryDate.Text = r["expiry_date"] != DBNull.Value ? Convert.ToDateTime(r["expiry_date"]).ToString("yyyy-MM-dd") : "";
                            SelectValue(ddlTrafficUnit, r["traffic_unit_id"]?.ToString() ?? "");
                            txtRenewCost.Text = r["renewal_cost"] != DBNull.Value ? Convert.ToDecimal(r["renewal_cost"]).ToString("0.00") : "";
                            txtRegistrationNumber.Text = r["registration_number"]?.ToString() ?? "";
                            txtTechInspectionDate.Text = r["technical_inspection_date"] != DBNull.Value ? Convert.ToDateTime(r["technical_inspection_date"]).ToString("yyyy-MM-dd") : "";
                            txtTechInspectionExpiry.Text = r["technical_inspection_expiry"] != DBNull.Value ? Convert.ToDateTime(r["technical_inspection_expiry"]).ToString("yyyy-MM-dd") : "";
                            txtLicenseNotes.Text = r["notes"]?.ToString() ?? "";
                        }
                    }
                }

                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT TOP 1 ci.insurance_id, ci.company_name, ci.cost, ci.notes
                    FROM car_insurance ci INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @V AND ci.insurance_name = N'تأمين إجباري' AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.reg_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", vehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            EditMandId = Convert.ToInt32(r["insurance_id"]);
                            SelectValue(ddlMandatoryInsurance, r["company_name"]?.ToString() ?? "");
                            txtMandatoryInsuranceCost.Text = r["cost"] != DBNull.Value ? Convert.ToDecimal(r["cost"]).ToString("0.00") : "";
                            txtMandatoryInsuranceNotes.Text = r["notes"]?.ToString() ?? "";
                        }
                    }
                }

                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT TOP 1 ci.insurance_id, ci.company_name, CONVERT(DATE, ci.start_date) AS s, CONVERT(DATE, ci.end_date) AS e, ci.cost, ci.notes
                    FROM car_insurance ci INNER JOIN vehicle_insurance vi ON ci.insurance_id = vi.insurance_id
                    WHERE vi.vehicle_id = @V AND ci.insurance_name = N'تأمين شامل' AND (ci.deleted = 0 OR ci.deleted IS NULL)
                    ORDER BY ci.reg_date DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@V", vehicleId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            EditCompId = Convert.ToInt32(r["insurance_id"]);
                            SelectValue(ddlInsuranceCompany, r["company_name"]?.ToString() ?? "");
                            txtInsuranceStartDate.Text = r["s"] != DBNull.Value ? Convert.ToDateTime(r["s"]).ToString("yyyy-MM-dd") : "";
                            txtInsuranceEndDate.Text = r["e"] != DBNull.Value ? Convert.ToDateTime(r["e"]).ToString("yyyy-MM-dd") : "";
                            txtInsuranceCost.Text = r["cost"] != DBNull.Value ? Convert.ToDecimal(r["cost"]).ToString("0.00") : "";
                            txtInsuranceNotes.Text = r["notes"]?.ToString() ?? "";
                        }
                    }
                }
            }

            pnlForm.Visible = true;
        }

        #endregion

        #region Alerts

        private void CheckMaintenanceAlerts(SqlConnection conn, int vehicleId, int currentKm)
        {
            pnlAlerts.Visible = false;
            try
            {
                var services = new[] {
                    new { ServiceName = "صيانة دورية", MaintenanceType = "دورية", KMInterval = 10000, MonthInterval = 6 },
                    new { ServiceName = "اعطال", MaintenanceType = "طارئة", KMInterval = 5000, MonthInterval = 3 }
                };

                DateTime regDate = DateTime.Now;
                using (SqlCommand cmd2 = new SqlCommand("SELECT reg_date FROM main_vehicle_details WHERE v_id = @V", conn))
                {
                    cmd2.Parameters.AddWithValue("@V", vehicleId);
                    using (SqlDataReader r = cmd2.ExecuteReader())
                        if (r.Read() && r["reg_date"] != DBNull.Value) regDate = Convert.ToDateTime(r["reg_date"]);
                }

                DataTable dt = new DataTable();
                dt.Columns.Add("ServiceName");
                dt.Columns.Add("MaintenanceType");
                dt.Columns.Add("KMInterval", typeof(int));
                dt.Columns.Add("MonthInterval", typeof(int));
                dt.Columns.Add("LastServiceDate", typeof(DateTime));
                dt.Columns.Add("AlertMessage");
                dt.Columns.Add("AlertLevel");
                dt.Columns.Add("MessageText");
                dt.Columns.Add("RemainingKM", typeof(int));
                dt.Columns.Add("RemainingDays", typeof(int));
                dt.Columns.Add("NextDue");

                foreach (var s in services)
                {
                    DateTime lastDate = regDate;
                    int lastKm = 0;
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT TOP 1 mh.ServiceDate, ISNULL(mh.OdometerReading,0) AS KM
                        FROM MaintenanceHistory mh
                        INNER JOIN VehicleMaintenance vm ON vm.history = mh.HistoryID
                        WHERE mh.VehicleID = @V AND vm.MaintenanceType LIKE '%' + @T + '%'
                        ORDER BY mh.ServiceDate DESC, mh.HistoryID DESC", conn))
                    {
                        cmd.Parameters.AddWithValue("@V", vehicleId);
                        cmd.Parameters.AddWithValue("@T", s.MaintenanceType);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                lastDate = r["ServiceDate"] != DBNull.Value ? Convert.ToDateTime(r["ServiceDate"]) : regDate;
                                lastKm = r["KM"] != DBNull.Value ? Convert.ToInt32(r["KM"]) : 0;
                            }
                        }
                    }

                    int usedKm = Math.Max(0, currentKm - lastKm);
                    int remainKm = s.KMInterval - usedKm;
                    int remainDays = (int)(lastDate.AddMonths(s.MonthInterval) - DateTime.Now).TotalDays;

                    if (remainKm > 0 && remainDays > 0) continue;

                    string level = (remainKm <= 0 && remainDays <= 0) ? "danger"
                                 : (remainKm <= 0 || remainDays <= 0) ? "warning" : "success";
                    string text = remainKm <= 0
                        ? "تجاوزت المسافة " + (-remainKm).ToString("N0") + " كم منذ آخر صيانة"
                        : (remainDays <= 0
                            ? "تجاوزت الفترة " + (-remainDays).ToString("N0") + " يوم منذ آخر صيانة"
                            : "الصيانة مستحقة قريباً");

                    var row = dt.NewRow();
                    row["ServiceName"] = s.ServiceName;
                    row["MaintenanceType"] = s.MaintenanceType;
                    row["KMInterval"] = s.KMInterval;
                    row["MonthInterval"] = s.MonthInterval;
                    row["LastServiceDate"] = lastDate;
                    row["AlertMessage"] = (level == "danger") ? "متأخرة" : "قريبة";
                    row["AlertLevel"] = level;
                    row["MessageText"] = text;
                    row["RemainingKM"] = remainKm;
                    row["RemainingDays"] = remainDays;
                    row["NextDue"] = lastDate.AddMonths(s.MonthInterval).ToString("yyyy-MM-dd");
                    dt.Rows.Add(row);
                }

                pnlAlerts.Visible = true;
                if (dt.Rows.Count == 0) { rptAlerts.DataSource = null; rptAlerts.DataBind(); lblNoAlerts.Visible = true; }
                else { lblNoAlerts.Visible = false; rptAlerts.DataSource = dt; rptAlerts.DataBind(); }
            }
            catch { pnlAlerts.Visible = false; }
        }

        protected void RptAlerts_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;
            var row = e.Item.DataItem as DataRowView;
            if (row == null) return;

            string level = Convert.ToString(row["AlertLevel"]);
            string css = level == "danger" ? "alert-item alert-item-danger"
                       : level == "warning" ? "alert-item alert-item-warning"
                       : "alert-item alert-item-success";

            var alertItem = e.Item.FindControl("alertItem") as HtmlGenericControl;
            if (alertItem != null) alertItem.Attributes["class"] = css + " mb-3";
            var badge = e.Item.FindControl("badgeSpan") as HtmlGenericControl;
            if (badge != null) badge.Attributes["class"] = "badge badge-" + level;

            SetLabel(e.Item, "lblServiceName", Convert.ToString(row["ServiceName"]));
            SetLabel(e.Item, "lblMaintenanceType", Convert.ToString(row["MaintenanceType"]));
            SetLabel(e.Item, "lblAlertMessage", Convert.ToString(row["AlertMessage"]));
            SetLabel(e.Item, "lblAlertMessageText", Convert.ToString(row["MessageText"]));
            SetLabel(e.Item, "lblKMInterval", Convert.ToString(row["KMInterval"]) + " كم");
            SetLabel(e.Item, "lblTimeInterval", Convert.ToString(row["MonthInterval"]) + " شهر");
            SetLabel(e.Item, "lblLastServiceDate", Convert.ToDateTime(row["LastServiceDate"]).ToString("yyyy-MM-dd"));
            SetLabel(e.Item, "lblRemainingDays", Convert.ToString(row["RemainingDays"]) + " يوم");
            SetLabel(e.Item, "lblRemainingKM", Convert.ToString(row["RemainingKM"]) + " كم");
            SetLabel(e.Item, "lblNextDue", Convert.ToString(row["NextDue"]));
        }

        private static void SetLabel(RepeaterItem item, string id, string text)
        {
            var lbl = item.FindControl(id) as Label;
            if (lbl != null) lbl.Text = text;
        }

        #endregion
    }
}