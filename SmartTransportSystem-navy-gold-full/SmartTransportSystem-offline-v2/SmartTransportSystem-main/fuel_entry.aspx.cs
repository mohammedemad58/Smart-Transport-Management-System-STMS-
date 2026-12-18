using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    /// <summary>
    /// Fuel page. Tabs (each one is a section of ~/fuel_entry.aspx in RolePermissions.Catalog):
    /// 0 fuel entry (entry), 1 fuel report (report_fuel), 2 consumption analysis (report_analysis).
    /// Card transactions and the card report moved to ~/card_management.aspx.
    /// </summary>
    public partial class fuel_entry : System.Web.UI.Page
    {
        private readonly string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;
        private const decimal GasEnergyEquivalent = 1.25m;
        private const string Inv = "0.##";

        private const int TabFuel = 0, TabReport = 1, TabAnalysis = 2;

        // ---------- small per-request caches (a postback used to hit the DB 3-4 times for the same row) ----------
        private sealed class VehicleInfo { public bool HasGas; public int? CarNumberId; public decimal? Odometer; }
        private sealed class CardBalance { public decimal Liters; public decimal Cubic; }
        private sealed class BalanceException : Exception { public BalanceException(string m) : base(m) { } }

        private readonly Dictionary<int, VehicleInfo> _vehicleCache = new Dictionary<int, VehicleInfo>();
        private readonly Dictionary<int, DataRow> _lastFuelCache = new Dictionary<int, DataRow>();

        // ===================== number helpers (inputs are type=number: always "12.5", never culture text) =====================

        private static bool TryDec(string s, out decimal d)
        {
            return decimal.TryParse((s ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d);
        }

        private static decimal Dec(string s)
        {
            decimal d;
            return TryDec(s, out d) ? d : 0m;
        }

        private static string Num(decimal d)
        {
            return d.ToString(Inv, CultureInfo.InvariantCulture);
        }

        // ===================== life cycle =====================
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            // old links to the card tabs of this page now go to the cards page
            string tabParam = (Request.QueryString["tab"] ?? "").ToLowerInvariant();
            if (tabParam == "transactions" || tabParam == "cardreport")
            {
                Response.Redirect("~/card_management.aspx?tab=" + tabParam, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            LoadVehicles();
            LoadFuelTypes();
            LoadCards();
            SetDefaultDates();

            // ?tab=report|analysis. A tab the role does not have is replaced by its first allowed tab in Site.master.
            switch (tabParam)
            {
                case "report": OpenTab(TabReport); break;
                case "analysis": OpenTab(TabAnalysis); break;
                default: OpenTab(TabFuel); break;
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            // the shared filter is only shown on the two report tabs
            pnlReportFilter.Visible = MainMultiView.ActiveViewIndex >= TabReport;
        }

        private void SetDefaultDates()
        {
            txtRegDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
        }

        // ===================== tabs =====================

        private void OpenTab(int index)
        {
            // a message belongs to the tab it was shown in: leaving the tab clears it
            pnlMessage.Visible = false;

            MainMultiView.ActiveViewIndex = index;
            btnTabFuel.CssClass = index == TabFuel ? "btn-tab active" : "btn-tab";
            btnTabReport.CssClass = index == TabReport ? "btn-tab active" : "btn-tab";
            btnTabAnalysis.CssClass = index == TabAnalysis ? "btn-tab active" : "btn-tab";

            if (index >= TabReport)
                EnsureReportFilter();
        }

        protected void btnTabFuel_Click(object sender, EventArgs e)
        {
            OpenTab(TabFuel);
            if (ddlVehicle.SelectedValue != "0")
                RefreshVehicleData(Convert.ToInt32(ddlVehicle.SelectedValue));
        }

        protected void btnTabReport_Click(object sender, EventArgs e) { OpenTab(TabReport); }
        protected void btnTabAnalysis_Click(object sender, EventArgs e) { OpenTab(TabAnalysis); }

        // ===================== lookups =====================

        private void LoadVehicles()
        {
            string query = @"
                SELECT mvd.v_id,
                       cn.letter1 + ' ' + cn.letter2 + ISNULL(' ' + cn.letter3, '') + ' ' + cn.plate_numbers AS display_number
                FROM main_vehicle_details mvd
                INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                WHERE mvd.deleted = 0 AND (mvd.hide = 0 OR mvd.hide IS NULL)
                ORDER BY display_number";

            BindList(ddlVehicle, query, "display_number", "v_id", "-- اختر السيارة --");
        }

        private void LoadFuelTypes()
        {
            BindList(ddlFuelType, "SELECT fuel_id, type FROM fuel_type WHERE ISNULL(is_active, 1) = 1 ORDER BY type",
                "type", "fuel_id", "-- اختر النوع --");
        }

        /// <summary>The cards list of the fuel entry form.</summary>
        private void LoadCards()
        {
            BindList(ddlCardNumber, "SELECT card_id, card_number FROM fuel_cards WHERE is_active = 1 ORDER BY card_number",
                "card_number", "card_id", "-- اختر الكارت --");
        }

        /// <summary>The report list also keeps cars that are hidden from the entry list (their history is still reportable).</summary>
        private void EnsureReportFilter()
        {
            if (ddlRptVehicle.Items.Count > 1) return;

            string query = @"
                SELECT DISTINCT mvd.v_id,
                       cn.letter1 + ' ' + cn.letter2 + ISNULL(' ' + cn.letter3, '') + ' ' + cn.plate_numbers AS display_number
                FROM main_vehicle_details mvd
                INNER JOIN car_numbers cn ON mvd.v_num = cn.car_number_id
                WHERE (cn.is_active = 1 OR cn.is_active IS NULL) AND mvd.deleted = 0
                ORDER BY display_number";

            BindList(ddlRptVehicle, query, "display_number", "v_id", "-- اختر السيارة --");

            if (string.IsNullOrEmpty(txtRptFrom.Text)) txtRptFrom.Text = DateTime.Now.AddDays(-30).ToString("yyyy-MM-dd");
            if (string.IsNullOrEmpty(txtRptTo.Text)) txtRptTo.Text = DateTime.Now.ToString("yyyy-MM-dd");

            // coming from the entry tab with a car selected: preselect the same car
            if (ddlVehicle.SelectedValue != "0" && ddlRptVehicle.Items.FindByValue(ddlVehicle.SelectedValue) != null)
                ddlRptVehicle.SelectedValue = ddlVehicle.SelectedValue;
        }

        private void BindList(DropDownList ddl, string query, string textField, string valueField, string placeholder)
        {
            ddl.DataSource = Fill(query);
            ddl.DataTextField = textField;
            ddl.DataValueField = valueField;
            ddl.DataBind();
            ddl.Items.Insert(0, new ListItem(placeholder, "0"));
        }

        private DataTable Fill(string query)
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
            {
                da.Fill(dt);
            }
            return dt;
        }

        // ===================== vehicle helpers (one query, cached for the request) =====================

        private VehicleInfo GetVehicle(int vehicleId)
        {
            VehicleInfo info;
            if (_vehicleCache.TryGetValue(vehicleId, out info)) return info;

            info = new VehicleInfo();
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT ISNULL(has_natural_gas, 0), v_num, current_odometer FROM main_vehicle_details WHERE v_id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", vehicleId);
                conn.Open();
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        info.HasGas = Convert.ToBoolean(rd[0]);
                        info.CarNumberId = rd[1] == DBNull.Value ? (int?)null : Convert.ToInt32(rd[1]);
                        info.Odometer = rd[2] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd[2]);
                    }
                }
            }
            _vehicleCache[vehicleId] = info;
            return info;
        }

        /// <summary>The LAST fuel entry of the car (highest fuel_id). Cached for the request.</summary>
        private DataRow GetLastFuelEntry(int vehicleId)
        {
            DataRow row;
            if (_lastFuelCache.TryGetValue(vehicleId, out row)) return row;

            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT TOP 1 fc.fuel_id, fc.reg_date,
                       ISNULL(fc.liter_num, 0) AS liter_num,
                       ISNULL(fc.cubic_meters, 0) AS cubic_meters,
                       RTRIM(LTRIM(ISNULL(fc.fule_range, ''))) AS odometer_reading
                FROM fuel_consumption fc
                WHERE fc.car_details = @vehicleId AND (fc.deleted = 0 OR fc.deleted IS NULL)
                ORDER BY fc.fuel_id DESC", conn))
            {
                cmd.Parameters.AddWithValue("@vehicleId", vehicleId);
                new SqlDataAdapter(cmd).Fill(dt);
            }

            row = dt.Rows.Count > 0 ? dt.Rows[0] : null;
            _lastFuelCache[vehicleId] = row;
            return row;
        }

        private static decimal? OdometerOf(DataRow lastFuel)
        {
            if (lastFuel == null) return null;
            decimal d;
            return TryDec(lastFuel["odometer_reading"].ToString(), out d) ? d : (decimal?)null;
        }

        private static decimal Distance(decimal current, decimal? last)
        {
            return last.HasValue && current > last.Value ? current - last.Value : 0m;
        }

        private void UpdateUIBasedOnFuelType(bool hasNaturalGas)
        {
            if (hasNaturalGas)
            {
                txtHasNaturalGas.Text = "نعم - غاز طبيعي";
                naturalGasFields.Visible = true;
                lblConsumptionUnit.Text = "كم/م³ مكافئ";
            }
            else
            {
                txtHasNaturalGas.Text = "لا - بنزين/سولار";
                naturalGasFields.Visible = false;
                lblConsumptionUnit.Text = "كم/لتر";
                txtCubicMeters.Text = "";
            }
            divLiters.Visible = true;
        }

        // Pre-selects the card this vehicle used on its last fuel entry (user can still change it)
        private void SelectLastCardForVehicle(int vehicleId)
        {
            ddlCardNumber.SelectedIndex = 0;

            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT TOP 1 card_id FROM fuel_consumption
                WHERE car_details = @vehicleId AND (deleted = 0 OR deleted IS NULL) AND card_id IS NOT NULL
                ORDER BY fuel_id DESC", conn))
            {
                cmd.Parameters.AddWithValue("@vehicleId", vehicleId);
                conn.Open();
                object result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    ListItem item = ddlCardNumber.Items.FindByValue(result.ToString());
                    if (item != null) ddlCardNumber.SelectedValue = item.Value;
                }
            }
        }

        // ===================== card balance (all writes run inside the caller's SQL transaction) =====================

        private CardBalance GetCardBalance(int cardId)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT ISNULL(liter_balance,0), ISNULL(cubic_balance,0) FROM fuel_cards WHERE card_id = @cardId", conn))
            {
                cmd.Parameters.AddWithValue("@cardId", cardId);
                conn.Open();
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                        return new CardBalance { Liters = Convert.ToDecimal(rd[0]), Cubic = Convert.ToDecimal(rd[1]) };
                }
            }
            return new CardBalance();
        }

        /// <summary>
        /// Changes the balance atomically. A change that would leave a balance below zero is refused by the
        /// UPDATE itself (so two users can't both spend the same balance).
        /// </summary>
        private static void AdjustCardBalance(SqlConnection conn, SqlTransaction tx, int cardId, decimal literDelta, decimal cubicDelta)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE fuel_cards
                SET liter_balance = ISNULL(liter_balance, 0) + @l,
                    cubic_balance = ISNULL(cubic_balance, 0) + @c
                WHERE card_id = @id
                  AND ISNULL(liter_balance, 0) + @l >= 0
                  AND ISNULL(cubic_balance, 0) + @c >= 0", conn, tx))
            {
                cmd.Parameters.AddWithValue("@l", literDelta);
                cmd.Parameters.AddWithValue("@c", cubicDelta);
                cmd.Parameters.AddWithValue("@id", cardId);
                if (cmd.ExecuteNonQuery() == 0)
                    throw new BalanceException("رصيد الكارت غير كافٍ لإتمام العملية");
            }
        }

        // carNumberId = car_numbers.car_number_id (saved into fuel_card_transactions.v_id). NULL for charge/transfer rows.
        private static void AddCardTransaction(SqlConnection conn, SqlTransaction tx, int cardId, int? toCardId, int? carNumberId,
            string type, string unitType, decimal quantity, DateTime date)
        {
            string number = NextNumber(conn, tx, "fuel_card_transactions", "transaction_date", "CARD", date);

            using (SqlCommand cmd = new SqlCommand(@"
                INSERT INTO fuel_card_transactions (card_id, to_card_id, v_id, amount, unit_type, transaction_type, transaction_date, transaction_number)
                VALUES (@cardId, @toCardId, @carNumberId, @quantity, @unitType, @type, @date, @number)", conn, tx))
            {
                cmd.Parameters.AddWithValue("@cardId", cardId);
                cmd.Parameters.AddWithValue("@toCardId", (object)toCardId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@carNumberId", (object)carNumberId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@quantity", quantity);
                cmd.Parameters.AddWithValue("@unitType", unitType);
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@date", date);
                cmd.Parameters.AddWithValue("@number", number);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>PREFIX-YEAR-0001. The count is read with UPDLOCK/HOLDLOCK inside the transaction so two saves can't get the same number.</summary>
        private static string NextNumber(SqlConnection conn, SqlTransaction tx, string table, string dateColumn, string prefix, DateTime date)
        {
            // table / dateColumn are constants of this file (never user input)
            string sql = "SELECT COUNT(*) FROM " + table + " WITH (UPDLOCK, HOLDLOCK) " +
                         "WHERE transaction_number LIKE @prefix + '%' AND YEAR(" + dateColumn + ") = @year";
            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@prefix", prefix);
                cmd.Parameters.AddWithValue("@year", date.Year);
                int count = (int)cmd.ExecuteScalar();
                return prefix + "-" + date.Year + "-" + (count + 1).ToString("D4");
            }
        }

        private void ShowCardBalance()
        {
            if (ddlCardNumber.SelectedValue != "0")
            {
                CardBalance b = GetCardBalance(Convert.ToInt32(ddlCardNumber.SelectedValue));
                lblCardBalance.Text = string.Format("الرصيد الحالي: {0:N2} لتر / {1:N2} م³", b.Liters, b.Cubic);
            }
            else
            {
                lblCardBalance.Text = "";
            }
        }

        protected void ddlCardNumber_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowCardBalance();
        }
        // ===================== fuel entry tab =====================

        protected void ddlVehicle_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlVehicle.SelectedValue != "0")
            {
                int vehicleId = Convert.ToInt32(ddlVehicle.SelectedValue);
                UpdateUIBasedOnFuelType(GetVehicle(vehicleId).HasGas);
                RefreshVehicleData(vehicleId);

                // Bring up the card this car used last time (user may change it)
                SelectLastCardForVehicle(vehicleId);
                ShowCardBalance();
            }
            else
            {
                ClearAllVehicleData();
            }
        }

        // Shows the LAST fuel entry of the car and the distance since it
        private void RefreshVehicleData(int vehicleId)
        {
            try
            {
                VehicleInfo vehicle = GetVehicle(vehicleId);
                txtCurrentOdometer.Text = vehicle.Odometer.HasValue ? Num(vehicle.Odometer.Value) : "";   // number input: no thousands separator

                DataRow lastFuel = GetLastFuelEntry(vehicleId);
                if (lastFuel == null)
                {
                    lblLastFuelInfo.Text = "لا توجد تعبئة سابقة - هذه أول تعبئة للسيارة";
                    consumptionAlert.Visible = false;
                    txtDistance.Text = "0.00";
                    return;
                }

                DateTime lastDate = Convert.ToDateTime(lastFuel["reg_date"]);
                decimal lastLiters = Convert.ToDecimal(lastFuel["liter_num"]);
                decimal lastCubic = Convert.ToDecimal(lastFuel["cubic_meters"]);
                decimal lastOdometer = OdometerOf(lastFuel) ?? 0;

                string fuelInfo = "";
                if (lastLiters > 0) fuelInfo += string.Format("{0:N2} لتر", lastLiters);
                if (lastCubic > 0)
                {
                    if (fuelInfo.Length > 0) fuelInfo += " + ";
                    fuelInfo += string.Format("{0:N2} م³", lastCubic);
                }
                if (fuelInfo.Length == 0) fuelInfo = "0";

                lblLastFuelInfo.Text = string.Format("{0:yyyy-MM-dd} - {1} - العداد: {2:N0} كم", lastDate, fuelInfo, lastOdometer);

                decimal current;
                if (vehicle.Odometer.HasValue && lastOdometer > 0)
                {
                    current = vehicle.Odometer.Value;
                    ShowDistanceAndConsumption(current, lastOdometer, lastLiters, lastCubic, vehicle.HasGas);
                }
                else
                {
                    txtDistance.Text = "0.00";
                    consumptionAlert.Visible = false;
                }
            }
            catch (Exception ex)
            {
                lblLastFuelInfo.Text = "خطأ في تحميل البيانات";
                System.Diagnostics.Debug.WriteLine("RefreshVehicleData: " + ex.Message);
            }
        }

        private void ShowDistanceAndConsumption(decimal currentOdometer, decimal lastOdometer, decimal lastLiters, decimal lastCubic, bool hasGas)
        {
            decimal distance = Distance(currentOdometer, lastOdometer);
            txtDistance.Text = distance.ToString("N2");

            // the distance since the last fill was driven with the fuel of the last fill
            decimal totalFuel = lastLiters + (lastCubic * GasEnergyEquivalent);
            if (distance > 0 && totalFuel > 0)
            {
                lblPreviousConsumption.Text = (distance / totalFuel).ToString("N2");
                lblConsumptionUnit.Text = hasGas ? "كم/م³ مكافئ" : "كم/لتر";
                consumptionAlert.Visible = true;
            }
            else
            {
                consumptionAlert.Visible = false;
            }
        }

        private void ClearAllVehicleData()
        {
            txtCurrentOdometer.Text = "";
            txtDistance.Text = "";
            lblLastFuelInfo.Text = "لا توجد تعبئة سابقة";
            consumptionAlert.Visible = false;
            txtLiters.Text = "";
            txtCubicMeters.Text = "";
            ddlCardNumber.SelectedIndex = 0;
            lblCardBalance.Text = "";
        }

        protected void txtCurrentOdometer_TextChanged(object sender, EventArgs e)
        {
            decimal currentOdometer;
            if (ddlVehicle.SelectedValue == "0" || !TryDec(txtCurrentOdometer.Text, out currentOdometer)) return;

            int vehicleId = Convert.ToInt32(ddlVehicle.SelectedValue);
            DataRow lastFuel = GetLastFuelEntry(vehicleId);
            if (lastFuel == null) return;

            decimal lastOdometer = OdometerOf(lastFuel) ?? 0;
            ShowDistanceAndConsumption(currentOdometer, lastOdometer,
                Convert.ToDecimal(lastFuel["liter_num"]), Convert.ToDecimal(lastFuel["cubic_meters"]), GetVehicle(vehicleId).HasGas);
        }

        private bool ValidateFuelEntry(int vehicleId, out decimal currentOdometer, out decimal liters, out decimal cubicMeters)
        {
            currentOdometer = 0; liters = 0; cubicMeters = 0;
            VehicleInfo vehicle = GetVehicle(vehicleId);

            if (!vehicle.CarNumberId.HasValue)
            {
                ShowMessage("تعذر تحديد رقم لوحة السيارة المختارة", "danger");
                return false;
            }
            if (ddlFuelType.SelectedValue == "0")
            {
                ShowMessage("الرجاء اختيار نوع الوقود", "danger");
                return false;
            }
            if (ddlCardNumber.SelectedValue == "0")
            {
                ShowMessage("الرجاء اختيار رقم الكارت (إجباري)", "danger");
                return false;
            }
            if (!TryDec(txtCurrentOdometer.Text, out currentOdometer))
            {
                ShowMessage("الرجاء إدخال قراءة العداد الحالية", "danger");
                return false;
            }
            if (currentOdometer < 0)
            {
                ShowMessage("قراءة العداد لا يمكن أن تكون سالبة", "danger");
                return false;
            }

            liters = Dec(txtLiters.Text);
            cubicMeters = vehicle.HasGas ? Dec(txtCubicMeters.Text) : 0m;
            if (liters < 0 || cubicMeters < 0)
            {
                ShowMessage("الكمية لا يمكن أن تكون سالبة", "danger");
                return false;
            }
            if (liters == 0 && cubicMeters == 0)
            {
                ShowMessage("الرجاء إدخال كمية الوقود السائل أو كمية الغاز الطبيعي", "danger");
                return false;
            }

            decimal? lastOdometer = OdometerOf(GetLastFuelEntry(vehicleId));
            if (lastOdometer.HasValue && currentOdometer < lastOdometer.Value)
            {
                ShowMessage(string.Format("قراءة العداد الحالية ({0} كم) أقل من آخر قراءة مسجلة ({1} كم). يرجى التأكد من القراءة.",
                    Num(currentOdometer), Num(lastOdometer.Value)), "danger");
                return false;
            }
            return true;
        }

        protected void btnSaveFuel_Click(object sender, EventArgs e)
        {
            try
            {
                if (ddlVehicle.SelectedValue == "0")
                {
                    ShowMessage("الرجاء اختيار السيارة", "danger");
                    return;
                }

                int vehicleId = Convert.ToInt32(ddlVehicle.SelectedValue);
                decimal currentOdometer, liters, cubicMeters;
                if (!ValidateFuelEntry(vehicleId, out currentOdometer, out liters, out cubicMeters)) return;

                DateTime regDate;
                if (!DateTime.TryParse(txtRegDate.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out regDate))
                {
                    ShowMessage("الرجاء إدخال تاريخ صحيح", "danger");
                    return;
                }

                int cardId = Convert.ToInt32(ddlCardNumber.SelectedValue);
                int? carNumberId = GetVehicle(vehicleId).CarNumberId;
                decimal? lastOdometer = OdometerOf(GetLastFuelEntry(vehicleId));

                string notes = txtNotes.Text;
                if (liters > 0) notes = string.Format("[وقود: {0:N2} لتر] ", liters) + notes;
                if (cubicMeters > 0) notes = string.Format("[غاز: {0:N2} م³] ", cubicMeters) + notes;

                decimal distance = Distance(currentOdometer, lastOdometer);
                decimal totalQuantity = liters + cubicMeters;
                string transactionNumber;

                // fuel row + odometer + card balance + card transactions: all or nothing
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            transactionNumber = NextNumber(conn, tx, "fuel_consumption", "reg_date", "FUEL", regDate);

                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO fuel_consumption
                                (liter_num, fuel_type, petrol_station_location, fule_range, reg_date, deleted, hide, note, car_details, card_id, liter_price, transaction_number, cubic_meters, cubic_price)
                                VALUES
                                (@liters, @fuelType, @station, @fuleRange, @regDate, 0, 0, @notes, @carId, @cardId, 0, @transactionNumber, @cubicMeters, 0)", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@liters", liters);
                                cmd.Parameters.AddWithValue("@fuelType", ddlFuelType.SelectedValue);
                                cmd.Parameters.AddWithValue("@station", string.IsNullOrWhiteSpace(txtStation.Text) ? "غير محدد" : txtStation.Text.Trim());
                                cmd.Parameters.AddWithValue("@fuleRange", Num(currentOdometer));
                                cmd.Parameters.AddWithValue("@regDate", regDate);
                                cmd.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(notes) ? "لا يوجد" : notes);
                                cmd.Parameters.AddWithValue("@carId", vehicleId);
                                cmd.Parameters.AddWithValue("@cardId", cardId);
                                cmd.Parameters.AddWithValue("@transactionNumber", transactionNumber);
                                cmd.Parameters.AddWithValue("@cubicMeters", cubicMeters);
                                cmd.ExecuteNonQuery();
                            }

                            using (SqlCommand cmd = new SqlCommand(
                                "UPDATE main_vehicle_details SET current_odometer = @odo, last_updated = GETDATE() WHERE v_id = @id", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@odo", currentOdometer);
                                cmd.Parameters.AddWithValue("@id", vehicleId);
                                cmd.ExecuteNonQuery();
                            }

                            // Deduct the consumed quantity from the card (refused if the balance is not enough) and log it WITH the car number
                            if (liters > 0)
                            {
                                AdjustCardBalance(conn, tx, cardId, -liters, 0);
                                AddCardTransaction(conn, tx, cardId, null, carNumberId, "خصم", "liter", liters, regDate);
                            }
                            if (cubicMeters > 0)
                            {
                                AdjustCardBalance(conn, tx, cardId, 0, -cubicMeters);
                                AddCardTransaction(conn, tx, cardId, null, carNumberId, "خصم", "cubic", cubicMeters, regDate);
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

                // the saved data changed what the caches hold
                _vehicleCache.Remove(vehicleId);
                _lastFuelCache.Remove(vehicleId);

                ClearFuelFormFields();

                StringBuilder message = new StringBuilder("تم حفظ بيانات التعبئة بنجاح\n");
                message.Append("رقم المعاملة: ").Append(transactionNumber).Append("\n");
                if (liters > 0) message.AppendFormat("عدد اللترات: {0:N2}\n", liters);
                if (cubicMeters > 0) message.AppendFormat("الغاز الطبيعي: {0:N2} م³\n", cubicMeters);
                if (distance > 0 && totalQuantity > 0)
                {
                    message.AppendFormat("\nالمسافة المقطوعة: {0:N2} كم\n", distance);
                    message.AppendFormat("معدل الاستهلاك الكلي: {0:N2} كم/وحدة", Math.Round(distance / totalQuantity, 2));
                }
                ShowMessage(message.ToString(), "success");

                RefreshVehicleData(vehicleId);
                ShowCardBalance();
            }
            catch (BalanceException)
            {
                ShowMessage("رصيد الكارت غير كافٍ لهذه التعبئة. لم يتم حفظ أي شيء.", "danger");
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ في حفظ البيانات: " + ex.Message, "danger");
            }
        }

        private void ClearFuelFormFields()
        {
            txtLiters.Text = "";
            txtCubicMeters.Text = "";
            txtStation.Text = "";
            txtNotes.Text = "";
            txtRegDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
        }

        protected void btnResetFuel_Click(object sender, EventArgs e)
        {
            ClearFuelFormFields();

            if (ddlVehicle.SelectedValue != "0")
            {
                int vehicleId = Convert.ToInt32(ddlVehicle.SelectedValue);
                RefreshVehicleData(vehicleId);
                SelectLastCardForVehicle(vehicleId);
                ShowCardBalance();
            }

            ShowMessage("تم إعادة تعيين النموذج", "info");
        }

        // ===================== reports (tabs 1-2, one search fills both) =====================

        protected void btnRptSearch_Click(object sender, EventArgs e)
        {
            try
            {
                if (ddlRptVehicle.SelectedValue == "0")
                {
                    ShowMessage("الرجاء اختيار سيارة", "warning");
                    return;
                }

                int vehicleId = Convert.ToInt32(ddlRptVehicle.SelectedValue);

                DateTime? fromDate = null, toDate = null;
                DateTime d;
                if (!string.IsNullOrEmpty(txtRptFrom.Text) && DateTime.TryParse(txtRptFrom.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                    fromDate = d.Date;
                if (!string.IsNullOrEmpty(txtRptTo.Text) && DateTime.TryParse(txtRptTo.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                    toDate = d.Date.AddDays(1).AddSeconds(-1);

                decimal totalLiters = LoadFuelReport(vehicleId, fromDate, toDate);
                ShowCardWithdrawn(vehicleId, fromDate, toDate, totalLiters);

                btnExportExcel.Visible = gvFuel.Rows.Count > 0;
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ: " + ex.Message, "danger");
            }
        }

        private void ResetReportTotals()
        {
            lblTotalLiters.Text = "0.00";
            lblTotalCost.Text = "0.00";
            lblCardAmount.Text = "0.00";
            lblDifference.Text = "0.00";
            lblAvgConsumption.Text = "0.00";
            lblBestConsumption.Text = "0.00";
            lblWorstConsumption.Text = "0.00";
            lblTotalCubicMeters.Text = "0.00";
            lblTotalGasCost.Text = "0.00";
        }

        private static decimal FuelUnits(decimal liters, decimal cubic, bool hasGas)
        {
            return hasGas ? liters + cubic * GasEnergyEquivalent : liters + cubic;
        }

        /// <summary>
        /// Fills the fuel report + analysis labels from ONE query (the natural-gas totals are summed from the same rows;
        /// they used a second query before). Returns the total liters of the period.
        /// Consumption of a fill = distance since the PREVIOUS fill / fuel of the PREVIOUS fill (same rule as the entry tab);
        /// for the first fill of the period the previous fill is read from before the period.
        /// </summary>
        private decimal LoadFuelReport(int vehicleId, DateTime? fromDate, DateTime? toDate)
        {
            VehicleInfo vehicle = GetVehicle(vehicleId);
            DataTable dt = new DataTable();
            decimal prevOdo = 0, prevUnits = 0;

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                string filter = @" fc.car_details = @vehicleId AND (fc.deleted = 0 OR fc.deleted IS NULL) AND (fc.hide = 0 OR fc.hide IS NULL)";
                string cols = @"
                    fc.fuel_id, fc.transaction_number,
                    CONVERT(VARCHAR, fc.reg_date, 23) AS reg_date_formatted,
                    RTRIM(LTRIM(ISNULL(fc.fule_range, ''))) AS fule_range,
                    ISNULL(fc.liter_num, 0) AS liter_num, ISNULL(fc.liter_price, 0) AS liter_price,
                    ISNULL(fc.cubic_meters, 0) AS cubic_meters, ISNULL(fc.cubic_price, 0) AS cubic_price,
                    ISNULL(ft.type, N'غير محدد') AS fuel_type,
                    ISNULL(fc.petrol_station_location, '') AS petrol_station_location,
                    ISNULL(cd.card_number, N'—') AS card_number,
                    ISNULL(fc.note, '') AS note";

                string query = "SELECT " + cols + @"
                    FROM fuel_consumption fc
                    LEFT JOIN fuel_type ft ON fc.fuel_type = ft.fuel_id
                    LEFT JOIN fuel_cards cd ON fc.card_id = cd.card_id
                    WHERE" + filter;
                if (fromDate.HasValue) query += " AND fc.reg_date >= @fromDate";
                if (toDate.HasValue) query += " AND fc.reg_date <= @toDate";
                query += " ORDER BY fc.reg_date ASC, fc.fuel_id ASC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@vehicleId", vehicleId);
                    if (fromDate.HasValue) cmd.Parameters.AddWithValue("@fromDate", fromDate.Value);
                    if (toDate.HasValue) cmd.Parameters.AddWithValue("@toDate", toDate.Value);
                    new SqlDataAdapter(cmd).Fill(dt);
                }

                // the fill just before the period: needed to measure the first fill of the period
                if (fromDate.HasValue && dt.Rows.Count > 0)
                {
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT TOP 1 RTRIM(LTRIM(ISNULL(fc.fule_range, ''))), ISNULL(fc.liter_num, 0), ISNULL(fc.cubic_meters, 0)
                        FROM fuel_consumption fc
                        WHERE" + filter + @" AND fc.reg_date < @fromDate
                        ORDER BY fc.reg_date DESC, fc.fuel_id DESC", conn))
                    {
                        cmd.Parameters.AddWithValue("@vehicleId", vehicleId);
                        cmd.Parameters.AddWithValue("@fromDate", fromDate.Value);
                        using (SqlDataReader rd = cmd.ExecuteReader())
                        {
                            decimal o;
                            if (rd.Read() && TryDec(rd[0].ToString(), out o))
                            {
                                prevOdo = o;
                                prevUnits = FuelUnits(Convert.ToDecimal(rd[1]), Convert.ToDecimal(rd[2]), vehicle.HasGas);
                            }
                        }
                    }
                }
            }

            ResetReportTotals();

            if (dt.Rows.Count == 0)
            {
                gvFuel.DataSource = null;
                gvFuel.DataBind();
                ShowMessage("لا توجد بيانات للسيارة في الفترة المحددة", "warning");
                return 0;
            }

            DataTable view = new DataTable();
            view.Columns.Add("رقم_المعاملة");
            view.Columns.Add("التاريخ");
            view.Columns.Add("نوع_الوقود");
            view.Columns.Add("اللترات", typeof(decimal));
            view.Columns.Add("سعر_اللتر", typeof(decimal));
            view.Columns.Add("عدد_الأمتار_المكعبة", typeof(decimal));
            view.Columns.Add("سعر_المتر_المكعب", typeof(decimal));
            view.Columns.Add("التكلفة", typeof(decimal));
            view.Columns.Add("المسافة", typeof(decimal));
            view.Columns.Add("معدل_الاستهلاك", typeof(decimal));
            view.Columns.Add("المحطة");
            view.Columns.Add("رقم_الكارت");
            view.Columns.Add("ملاحظات");

            decimal totalLiters = 0, totalCost = 0, totalCubic = 0, totalGasCost = 0;
            decimal sumRates = 0, best = 0, worst = 0;
            int rateCount = 0;

            foreach (DataRow row in dt.Rows)   // oldest first
            {
                decimal liters = Convert.ToDecimal(row["liter_num"]);
                decimal cubic = Convert.ToDecimal(row["cubic_meters"]);
                decimal literPrice = Convert.ToDecimal(row["liter_price"]);
                decimal cubicPrice = Convert.ToDecimal(row["cubic_price"]);

                decimal odo;
                if (!TryDec(row["fule_range"].ToString(), out odo)) odo = 0;

                decimal distance = (odo > 0 && prevOdo > 0 && odo > prevOdo) ? odo - prevOdo : 0;
                decimal rate = (distance > 0 && prevUnits > 0) ? Math.Round(distance / prevUnits, 2) : 0;

                if (rate > 0)
                {
                    sumRates += rate;
                    rateCount++;
                    if (best == 0 || rate > best) best = rate;
                    if (worst == 0 || rate < worst) worst = rate;
                }

                decimal rowCost = liters * literPrice + cubic * cubicPrice;
                totalLiters += liters;
                totalCost += rowCost;
                totalCubic += cubic;
                totalGasCost += cubic * cubicPrice;

                view.Rows.Add(row["transaction_number"].ToString(), row["reg_date_formatted"].ToString(), row["fuel_type"].ToString(),
                    liters, literPrice, cubic, cubicPrice, rowCost, distance, rate,
                    row["petrol_station_location"].ToString(), row["card_number"].ToString(), row["note"].ToString());

                if (odo > 0)
                {
                    prevOdo = odo;
                    prevUnits = FuelUnits(liters, cubic, vehicle.HasGas);
                }
            }

            // newest first
            DataTable newestFirst = view.Clone();
            for (int i = view.Rows.Count - 1; i >= 0; i--) newestFirst.ImportRow(view.Rows[i]);

            gvFuel.DataSource = newestFirst;
            gvFuel.DataBind();

            lblTotalLiters.Text = totalLiters.ToString("N2");
            lblTotalCost.Text = totalCost.ToString("N2");
            lblTotalCubicMeters.Text = totalCubic.ToString("N2");
            lblTotalGasCost.Text = totalGasCost.ToString("N2");

            if (rateCount > 0)
            {
                lblAvgConsumption.Text = (sumRates / rateCount).ToString("N2");
                lblBestConsumption.Text = best.ToString("N2");
                lblWorstConsumption.Text = worst.ToString("N2");
            }
            lblRptConsumptionUnit.Text = vehicle.HasGas ? "كم/لتر مكافئ" : "كم/لتر";

            return totalLiters;
        }
        /// <summary>
        /// Liters deducted from cards ("خصم") for the selected car in the period.
        /// fuel_card_transactions.v_id = car_numbers.car_number_id, so we filter by the car's v_num (NOT main_vehicle_details.v_id).
        /// </summary>
        private void ShowCardWithdrawn(int vehicleId, DateTime? fromDate, DateTime? toDate, decimal totalFuelLiters)
        {
            int? carNumberId = GetVehicle(vehicleId).CarNumberId;
            decimal withdrawnLiters = 0;

            if (carNumberId.HasValue)
            {
                string query = @"
                    SELECT ISNULL(SUM(t.amount), 0)
                    FROM fuel_card_transactions t
                    WHERE t.v_id = @carNumberId AND t.transaction_type = N'خصم' AND t.unit_type = 'liter'";
                if (fromDate.HasValue) query += " AND t.transaction_date >= @fromDate";
                if (toDate.HasValue) query += " AND t.transaction_date <= @toDate";

                using (SqlConnection conn = new SqlConnection(connString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@carNumberId", carNumberId.Value);
                    if (fromDate.HasValue) cmd.Parameters.AddWithValue("@fromDate", fromDate.Value);
                    if (toDate.HasValue) cmd.Parameters.AddWithValue("@toDate", toDate.Value);
                    conn.Open();
                    withdrawnLiters = Convert.ToDecimal(cmd.ExecuteScalar());
                }
            }

            lblCardAmount.Text = withdrawnLiters.ToString("N2");
            lblDifference.Text = (totalFuelLiters - withdrawnLiters).ToString("N2");   // liters fueled that were NOT deducted from a card
        }

        protected void gvFuel_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            // read the real numbers (not the formatted cell text, which depends on the server culture)
            DataRowView item = e.Row.DataItem as DataRowView;
            if (item == null) return;

            decimal rate = Convert.ToDecimal(item["معدل_الاستهلاك"]);
            decimal cubic = Convert.ToDecimal(item["عدد_الأمتار_المكعبة"]);

            if (rate >= 10) e.Row.CssClass = "table-success";
            else if (rate > 0 && rate <= 5) e.Row.CssClass = "table-warning";

            if (cubic > 0) e.Row.CssClass = "table-info";
        }

        protected void btnExportExcel_Click(object sender, EventArgs e)
        {
            if (gvFuel.Rows.Count == 0)
            {
                ShowMessage("لا توجد بيانات للتصدير", "warning");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("<html><head><meta charset=\"utf-8\" /></head><body>");
            sb.Append("<table border='1' dir='rtl'>");
            sb.Append("<tr><th colspan='13' style='font-size:20px;text-align:center;background:#0e2a47;color:white'>تقرير استهلاك الوقود</th></tr>");
            sb.Append("<tr><td colspan='13' style='text-align:center'>السيارة: ").Append(HttpUtility.HtmlEncode(ddlRptVehicle.SelectedItem.Text)).Append("</td></tr>");
            sb.Append("<tr><td colspan='13' style='text-align:center'>الفترة: ").Append(HttpUtility.HtmlEncode(txtRptFrom.Text)).Append(" إلى ").Append(HttpUtility.HtmlEncode(txtRptTo.Text)).Append("</td></tr>");
            sb.Append("<tr><th>رقم المعاملة</th><th>التاريخ</th><th>نوع الوقود</th><th>اللترات</th><th>سعر اللتر</th>");
            sb.Append("<th>م³</th><th>سعر المتر</th><th>التكلفة</th><th>المسافة (كم)</th><th>معدل الاستهلاك</th><th>المحطة</th><th>رقم الكارت</th><th>ملاحظات</th></tr>");

            foreach (GridViewRow row in gvFuel.Rows)
            {
                sb.Append("<tr>");
                for (int i = 0; i < row.Cells.Count; i++)
                    sb.Append("<td>").Append(row.Cells[i].Text).Append("&nbsp;</td>");   // BoundField text is already HTML-encoded
                sb.Append("</tr>");
            }

            AppendSummaryRow(sb, "إجمالي اللترات:", lblTotalLiters.Text);
            AppendSummaryRow(sb, "إجمالي التكلفة:", lblTotalCost.Text + " ج");
            AppendSummaryRow(sb, "مسحوب الكارت (لتر):", lblCardAmount.Text + " لتر");
            AppendSummaryRow(sb, "متوسط الاستهلاك:", lblAvgConsumption.Text + " " + lblRptConsumptionUnit.Text);
            AppendSummaryRow(sb, "أعلى معدل استهلاك:", lblBestConsumption.Text);
            AppendSummaryRow(sb, "أدنى معدل استهلاك:", lblWorstConsumption.Text);
            sb.Append("</table></body></html>");

            Response.Clear();
            Response.Buffer = true;
            Response.ContentEncoding = Encoding.UTF8;
            Response.Charset = "utf-8";
            Response.ContentType = "application/vnd.ms-excel";
            Response.AddHeader("content-disposition", "attachment;filename=FuelReport.xls");
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.BinaryWrite(Encoding.UTF8.GetBytes(sb.ToString()));
            Response.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();   // no Response.End(): it throws ThreadAbortException
        }

        private static void AppendSummaryRow(StringBuilder sb, string label, string value)
        {
            sb.Append("<tr><td colspan='6'><b>").Append(HttpUtility.HtmlEncode(label)).Append("</b></td><td colspan='7'><b>")
              .Append(HttpUtility.HtmlEncode(value)).Append("</b></td></tr>");
        }

        // ===================== message =====================

        private void ShowMessage(string message, string type)
        {
            pnlMessage.CssClass = "alert alert-" + type;
            // encoded (exception texts can contain markup) with line breaks kept
            lblMessage.Text = HttpUtility.HtmlEncode(message).Replace("\r\n", "\n").Replace("\n", "<br />");
            pnlMessage.Visible = true;

            string script = "setTimeout(function(){var p=document.getElementById('" + pnlMessage.ClientID + "');if(p)p.style.display='none';},6000);";
            ScriptManager.RegisterStartupScript(this, GetType(), "HideMessage", script, true);
        }
    }
}
