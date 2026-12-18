using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    public partial class car_maintenance : System.Web.UI.Page
    {
        private readonly string _cs = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

        private const string CarDisplaySql =
            "RTRIM(cn.letter1) + ' ' + ISNULL(RTRIM(cn.letter2), '') + " +
            "CASE WHEN cn.letter3 IS NOT NULL AND RTRIM(cn.letter3) <> '' THEN ' ' + RTRIM(cn.letter3) ELSE '' END + " +
            "' ' + RTRIM(cn.plate_numbers)";

        // ---------- ViewState-backed state ----------
        private int Vs(string key) { object o = ViewState[key]; return o == null ? 0 : Convert.ToInt32(o); }
        private int EntryVehicleId { get { return Vs("EV"); } set { ViewState["EV"] = value; } }
        private int EntryCarNumberId { get { return Vs("EC"); } set { ViewState["EC"] = value; } }
        private int ViewVehicleId { get { return Vs("VV"); } set { ViewState["VV"] = value; } }
        private int ViewCarNumberId { get { return Vs("VC"); } set { ViewState["VC"] = value; } }
        private int EditVehicleId { get { return Vs("EdV"); } set { ViewState["EdV"] = value; } }
        private int EditCarNumberId { get { return Vs("EdC"); } set { ViewState["EdC"] = value; } }
        private int EditHistoryId { get { return Vs("EH"); } set { ViewState["EH"] = value; } }
        private string Filter(string key) { return (ViewState[key] as string) ?? ""; }
        private void SetFilter(string key, string v) { ViewState[key] = v ?? ""; }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            LoadParts(cblParts);
            LoadParts(cblEditParts);
            txtDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            txtOhDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            SetTab(0);

            // grids start collapsed
            pnlEntryCarList.Visible = false;
            pnlViewCarList.Visible = false;
            pnlEditCarList.Visible = false;

            FillChassisDdl(ddlEntryChassisFind);
            FillChassisDdl(ddlViewChassisFind);
            FillChassisDdl(ddlEditChassisFind);

            BindEntryGrid();
            BindViewGrid_CarList();
            BindEditGrid_CarList();
        }

        // ================= common =================
        private void SetTab(int i)
        {
            MainMultiView.ActiveViewIndex = i;
            btnTabEntry.CssClass = i == 0 ? "btn-tab active" : "btn-tab";
            btnTabView.CssClass = i == 1 ? "btn-tab active" : "btn-tab";
            btnTabEdit.CssClass = i == 2 ? "btn-tab active" : "btn-tab";
        }

        private static string NormalizeChassis(string raw)
        {
            return Regex.Replace((raw ?? "").ToUpperInvariant(), "[^A-Z0-9]", "");
        }

        private void Msg(string m) { lblMessage.Text = m; lblMessage.Visible = true; lblSuccess.Visible = false; }
        private void Ok(string m) { lblSuccess.Text = m; lblSuccess.Visible = true; lblMessage.Visible = false; }
        private void HideMsgs() { lblMessage.Visible = false; lblSuccess.Visible = false; }

        /// <summary>Fills a chassis drop-down ("search by chassis") with every registered car.</summary>
        private void FillChassisDdl(DropDownList ddl)
        {
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem("-- كل أرقام الشاسيه --", ""));
            try
            {
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT DISTINCT LTRIM(RTRIM(chassis)) AS chassis
                    FROM [dbo].[main_vehicle_details]
                    WHERE deleted = 0 AND chassis IS NOT NULL AND LTRIM(RTRIM(chassis)) <> ''
                    ORDER BY LTRIM(RTRIM(chassis))", c))
                {
                    c.Open();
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

        private void LoadParts(CheckBoxList cbl)
        {
            cbl.Items.Clear();
            try
            {
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT PartID, PartName FROM [dbo].[MaintenanceParts] ORDER BY PartName", c))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    cbl.DataSource = dt;
                    cbl.DataTextField = "PartName";
                    cbl.DataValueField = "PartID";
                    cbl.DataBind();
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }

        private int FindVehicle(string chassis, out int carNumberId)
        {
            carNumberId = 0;
            using (SqlConnection c = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT TOP 1 v_id, v_num
                FROM [dbo].[main_vehicle_details]
                WHERE deleted = 0
                  AND UPPER(LTRIM(RTRIM(chassis))) = @C
                ORDER BY v_id DESC", c))
            {
                cmd.Parameters.Add("@C", SqlDbType.NVarChar, 50).Value = chassis;
                c.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return 0;
                    carNumberId = Convert.ToInt32(r["v_num"]);
                    return Convert.ToInt32(r["v_id"]);
                }
            }
        }

        private bool LoadVehicleInfo(int vehicleId, out int carNumberId, out string display, out string chassis)
        {
            carNumberId = 0; display = ""; chassis = "";
            using (SqlConnection c = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT mvd.v_num, mvd.chassis, " + CarDisplaySql + @" AS car_display
                FROM [dbo].[main_vehicle_details] mvd
                INNER JOIN [dbo].[car_numbers] cn ON mvd.v_num = cn.car_number_id
                WHERE mvd.v_id = @V", c))
            {
                cmd.Parameters.Add("@V", SqlDbType.Int).Value = vehicleId;
                c.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return false;
                    carNumberId = Convert.ToInt32(r["v_num"]);
                    display = Convert.ToString(r["car_display"]).Trim();
                    chassis = Convert.ToString(r["chassis"]).Trim();
                    return true;
                }
            }
        }

        private int GetLastWorkOrderKm(int carNumberId)
        {
            try
            {
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT TOP 1 ISNULL(kilometer_end, 0)
                    FROM [dbo].[operation_command]
                    WHERE v_number = @C AND kilometer_end IS NOT NULL AND kilometer_end > 0
                    ORDER BY mission_ending_time DESC, mission_id DESC", c))
                {
                    cmd.Parameters.Add("@C", SqlDbType.Int).Value = carNumberId;
                    c.Open();
                    object o = cmd.ExecuteScalar();
                    return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
                }
            }
            catch { return 0; }
        }

        private static int ServiceTypeId(string type)
        {
            if (type == "صيانة دورية") return 1;
            if (type == "اعطال") return 2;
            if (type == "صيانة طارئة") return 3;
            return 1;
        }

        // ================= tabs =================
        protected void BtnTabEntry_Click(object sender, EventArgs e)
        {
            SetTab(0); HideMsgs();
            SetFilter("F_E", "");
            FillChassisDdl(ddlEntryChassisFind);
            pnlEntryCarPick.Visible = true;
            pnlEntryCarList.Visible = false;
            btnToggleCarList.Text = "عرض قائمة السيارات";
            pnlEntryForm.Visible = false;
            gvEntryChassis.PageIndex = 0;
            BindEntryGrid();
        }

        protected void BtnTabView_Click(object sender, EventArgs e)
        {
            SetTab(1); HideMsgs();
            pnlViewData.Visible = false;
            pnlViewCarPick.Visible = true;
            pnlViewCarList.Visible = false;
            btnToggleViewCarList.Text = "عرض قائمة السيارات";
            FillChassisDdl(ddlViewChassisFind);
            SetFilter("F_V", "");
            gvViewChassis.PageIndex = 0;
            BindViewGrid_CarList();
        }

        protected void BtnTabEdit_Click(object sender, EventArgs e)
        {
            SetTab(2); HideMsgs();

            EditVehicleId = 0; EditCarNumberId = 0; EditHistoryId = 0;
            pnlEditRec.Visible = false;
            pnlEditCarData.Visible = false;
            pnlEditCarPick.Visible = true;
            pnlEditCarList.Visible = false;
            btnToggleEditCarList.Text = "عرض قائمة السيارات";
            FillChassisDdl(ddlEditChassisFind);
            SetFilter("F_Ed", "");
            SetFilter("F_EdRec", "");
            gvEditChassis.PageIndex = 0;
            BindEditGrid_CarList();
        }

        // ================= SHARED chassis grid =================
        private DataTable LoadChassisData(string filterKey)
        {
            DataTable dt = new DataTable();
            using (SqlConnection c = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT mvd.v_id, mvd.chassis, " + CarDisplaySql + @" AS car_display
                FROM [dbo].[main_vehicle_details] mvd
                LEFT JOIN [dbo].[car_numbers] cn ON mvd.v_num = cn.car_number_id
                WHERE mvd.deleted = 0 AND mvd.chassis IS NOT NULL
                  AND (@F = '' OR UPPER(LTRIM(RTRIM(mvd.chassis))) = @F)
                ORDER BY mvd.chassis", c))
            {
                cmd.Parameters.Add("@F", SqlDbType.NVarChar, 50).Value = Filter(filterKey);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
            }
            return dt;
        }

        // ---------- ENTRY grid ----------
        private void BindEntryGrid()
        {
            try { gvEntryChassis.DataSource = LoadChassisData("F_E"); gvEntryChassis.DataBind(); }
            catch (Exception ex) { Msg("خطأ في تحميل أرقام الشاسيه: " + ex.Message); }
        }
        protected void GvEntryChassis_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvEntryChassis.PageIndex = e.NewPageIndex; BindEntryGrid(); }
        protected void DdlEntryChassisFind_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetFilter("F_E", ddlEntryChassisFind.SelectedValue);
            gvEntryChassis.PageIndex = 0;
            BindEntryGrid();
        }
        protected void GvEntryChassis_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectCar") return;
            int vid;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out vid) && vid > 0) OpenEntryFor(vid);
        }
        protected void BtnToggleCarList_Click(object sender, EventArgs e)
        {
            pnlEntryCarList.Visible = !pnlEntryCarList.Visible;
            btnToggleCarList.Text = pnlEntryCarList.Visible ? "إخفاء قائمة السيارات" : "عرض قائمة السيارات";
        }

        // ---------- VIEW grid ----------
        private void BindViewGrid_CarList()
        {
            try { gvViewChassis.DataSource = LoadChassisData("F_V"); gvViewChassis.DataBind(); }
            catch (Exception ex) { Msg("خطأ في تحميل أرقام الشاسيه: " + ex.Message); }
        }
        protected void GvViewChassis_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvViewChassis.PageIndex = e.NewPageIndex; BindViewGrid_CarList(); }
        protected void DdlViewChassisFind_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetFilter("F_V", ddlViewChassisFind.SelectedValue);
            gvViewChassis.PageIndex = 0;
            BindViewGrid_CarList();
        }
        protected void GvViewChassis_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectCar") return;
            int vid;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out vid) && vid > 0) OpenViewFor(vid);
        }
        protected void BtnToggleViewCarList_Click(object sender, EventArgs e)
        {
            pnlViewCarList.Visible = !pnlViewCarList.Visible;
            btnToggleViewCarList.Text = pnlViewCarList.Visible ? "إخفاء قائمة السيارات" : "عرض قائمة السيارات";
        }

        // ---------- EDIT grid ----------
        private void BindEditGrid_CarList()
        {
            try { gvEditChassis.DataSource = LoadChassisData("F_Ed"); gvEditChassis.DataBind(); }
            catch (Exception ex) { Msg("خطأ في تحميل أرقام الشاسيه: " + ex.Message); }
        }
        protected void GvEditChassis_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvEditChassis.PageIndex = e.NewPageIndex; BindEditGrid_CarList(); }
        protected void DdlEditChassisFind_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetFilter("F_Ed", ddlEditChassisFind.SelectedValue);
            gvEditChassis.PageIndex = 0;
            BindEditGrid_CarList();
        }
        protected void GvEditChassis_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectCar") return;
            int vid;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out vid) && vid > 0) OpenEditCar(vid);
        }
        protected void BtnToggleEditCarList_Click(object sender, EventArgs e)
        {
            pnlEditCarList.Visible = !pnlEditCarList.Visible;
            btnToggleEditCarList.Text = pnlEditCarList.Visible ? "إخفاء قائمة السيارات" : "عرض قائمة السيارات";
        }

        // ================= ENTRY =================
        private void OpenEntryFor(int vehicleId)
        {
            int carNo; string disp, chassis;
            if (!LoadVehicleInfo(vehicleId, out carNo, out disp, out chassis)) { Msg("لا توجد بيانات للسيارة"); return; }

            EntryVehicleId = vehicleId;
            EntryCarNumberId = carNo;
            lblEntryCar.Text = disp;
            lblEntryChassis.Text = chassis;
            int km = GetLastWorkOrderKm(carNo);
            lblEntryOdo.Text = km.ToString("N0");
            ViewState["EntryKm"] = km;

            ClearEntryForm();
            LoadOverhaulInto(vehicleId, km, txtOhDate, txtOhOdo, txtOhCost, txtOhNotes, lblOverhaulStatus, divOverhaulStatus);

            // engine overhaul starts hidden; the button shows it
            pnlOverhaul.Visible = false;
            btnToggleOverhaul.Text = "عرض عمرة الموتور";

            pnlEntryForm.Visible = true;

            // car chosen: hide the button, the drop-down and the grid
            pnlEntryCarPick.Visible = false;
            Ok("تم العثور على السيارة");
        }

        protected void BtnToggleOverhaul_Click(object sender, EventArgs e)
        {
            pnlOverhaul.Visible = !pnlOverhaul.Visible;
            btnToggleOverhaul.Text = pnlOverhaul.Visible ? "إخفاء عمرة الموتور" : "عرض عمرة الموتور";
        }

        protected void BtnEntryClose_Click(object sender, EventArgs e)
        {
            pnlEntryForm.Visible = false;
            pnlOverhaul.Visible = false;
            EntryVehicleId = 0;
            HideMsgs();

            // bring the car picker back
            SetFilter("F_E", "");
            FillChassisDdl(ddlEntryChassisFind);
            pnlEntryCarPick.Visible = true;
            pnlEntryCarList.Visible = false;
            btnToggleCarList.Text = "عرض قائمة السيارات";
            gvEntryChassis.PageIndex = 0;
            BindEntryGrid();
        }

        private void ClearEntryForm()
        {
            ddlType.ClearSelection();
            txtOdo.Text = ""; txtCost.Text = ""; txtNotes.Text = "";
            txtDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            foreach (ListItem i in cblParts.Items) i.Selected = false;
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (EntryVehicleId == 0) { Msg("الرجاء اختيار السيارة أولاً"); return; }
                if (string.IsNullOrEmpty(ddlType.SelectedValue)) { Msg("الرجاء اختيار نوع الصيانة"); return; }

                DateTime date;
                if (!DateTime.TryParse(txtDate.Text, out date)) { Msg("الرجاء إدخال تاريخ الصيانة"); return; }

                int odo;
                if (!int.TryParse(txtOdo.Text, out odo) || odo <= 0) { Msg("الرجاء إدخال قراءة عداد صحيحة أكبر من صفر"); return; }

                int lastKm = GetLastWorkOrderKm(EntryCarNumberId);
                if (lastKm > 0 && odo > lastKm)
                { Msg("خطأ: قراءة العداد المدخلة (" + odo.ToString("N0") + " كم) لا يمكن أن تتجاوز آخر قراءة مسجلة في أوامر الشغل (" + lastKm.ToString("N0") + " كم)"); return; }

                decimal cost = 0;
                if (!string.IsNullOrEmpty(txtCost.Text) && !decimal.TryParse(txtCost.Text, out cost)) { Msg("التكلفة غير صحيحة"); return; }

                string notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? "صيانة دورية" : txtNotes.Text.Trim();
                int partsCount = 0;

                using (SqlConnection c = new SqlConnection(_cs))
                {
                    c.Open();
                    using (SqlTransaction tx = c.BeginTransaction())
                    {
                        try
                        {
                            int historyId;
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO [dbo].[MaintenanceHistory]
                                    (VehicleID, ServiceDate, OdometerReading, Cost, Notes, CreatedDate)
                                VALUES (@V, @D, @O, @C, @N, @Cr);
                                SELECT CAST(SCOPE_IDENTITY() AS int);", c, tx))
                            {
                                cmd.Parameters.AddWithValue("@V", EntryVehicleId);
                                cmd.Parameters.AddWithValue("@D", date);
                                cmd.Parameters.AddWithValue("@O", odo);
                                cmd.Parameters.AddWithValue("@C", cost);
                                cmd.Parameters.AddWithValue("@N", notes);
                                cmd.Parameters.AddWithValue("@Cr", DateTime.Now);
                                historyId = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            partsCount = InsertParts(c, tx, historyId, cblParts);

                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO [dbo].[VehicleMaintenance]
                                    (VehicleID, MaintenanceDate, MaintenanceType, TotalCost, Notes,
                                     service_type, history, CreatedDate, OdometerReading)
                                VALUES (@V, @D, @T, @C, @N, @S, @H, @Cr, @O);", c, tx))
                            {
                                cmd.Parameters.AddWithValue("@V", EntryVehicleId);
                                cmd.Parameters.AddWithValue("@D", date);
                                cmd.Parameters.AddWithValue("@T", ddlType.SelectedValue);
                                cmd.Parameters.AddWithValue("@C", cost);
                                cmd.Parameters.AddWithValue("@N", notes);
                                cmd.Parameters.AddWithValue("@S", ServiceTypeId(ddlType.SelectedValue));
                                cmd.Parameters.AddWithValue("@H", historyId);
                                cmd.Parameters.AddWithValue("@Cr", DateTime.Now);
                                cmd.Parameters.AddWithValue("@O", odo);
                                cmd.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }

                ClearEntryForm();
                Ok("تم حفظ بيانات الصيانة بنجاح مع " + partsCount + " قطعة غيار");
            }
            catch (Exception ex) { Msg("حدث خطأ أثناء حفظ البيانات: " + ex.Message); }
        }

        private int InsertParts(SqlConnection c, SqlTransaction tx, int historyId, CheckBoxList cbl)
        {
            int n = 0;
            foreach (ListItem it in cbl.Items)
            {
                if (!it.Selected) continue;
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT INTO [dbo].[MaintenanceHistoryParts] (HistoryID, PartID, CreatedDate) VALUES (@H, @P, @Cr)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@H", historyId);
                    cmd.Parameters.AddWithValue("@P", Convert.ToInt32(it.Value));
                    cmd.Parameters.AddWithValue("@Cr", DateTime.Now);
                    cmd.ExecuteNonQuery();
                    n++;
                }
            }
            return n;
        }

        // ================= OVERHAUL =================
        private void LoadOverhaulInto(int vehicleId, int currentKm, TextBox d, TextBox o, TextBox cst, TextBox nt, Label status, System.Web.UI.HtmlControls.HtmlGenericControl box)
        {
            d.Text = ""; o.Text = ""; cst.Text = ""; nt.Text = "";
            if (status != null) { status.Text = "⚠️ لم يتم تسجيل عمرة موتور لهذه السيارة"; status.Style["color"] = "#d97706"; }
            if (box != null) box.Attributes["class"] = "overhaul-status";
            try
            {
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT EngineOverhaulDate, EngineOverhaulOdometer, EngineOverhaulCost, EngineOverhaulNotes
                    FROM [dbo].[main_vehicle_details] WHERE v_id = @V", c))
                {
                    cmd.Parameters.Add("@V", SqlDbType.Int).Value = vehicleId;
                    c.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read() || r["EngineOverhaulDate"] == DBNull.Value) return;
                        d.Text = Convert.ToDateTime(r["EngineOverhaulDate"]).ToString("yyyy-MM-dd");
                        int oh = r["EngineOverhaulOdometer"] != DBNull.Value ? Convert.ToInt32(r["EngineOverhaulOdometer"]) : 0;
                        o.Text = oh.ToString();
                        if (r["EngineOverhaulCost"] != DBNull.Value) cst.Text = Convert.ToDecimal(r["EngineOverhaulCost"]).ToString("0.00");
                        if (r["EngineOverhaulNotes"] != DBNull.Value) nt.Text = r["EngineOverhaulNotes"].ToString();

                        if (status == null) return;
                        int since = currentKm - oh;
                        string msg, color;
                        if (since <= 0) { msg = "✅ تم إجراء عمرة الموتور مؤخراً"; color = "#059669"; }
                        else if (since <= 50000) { msg = "🟢 حالة الموتور جيدة - تم قطع " + since.ToString("N0") + " كم منذ العمرة"; color = "#059669"; }
                        else if (since <= 100000) { msg = "🟡 يحتاج إلى متابعة - تم قطع " + since.ToString("N0") + " كم منذ العمرة"; color = "#d97706"; }
                        else { msg = "🔴 يحتاج إلى عمرة جديدة - تم قطع " + since.ToString("N0") + " كم منذ العمرة"; color = "#dc2626"; }
                        status.Text = msg; status.Style["color"] = color;
                    }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }

        private bool SaveOverhaul(int vehicleId, int carNumberId, TextBox d, TextBox o, TextBox cst, TextBox nt)
        {
            DateTime date; int odo; decimal cost = 0;
            if (!DateTime.TryParse(d.Text, out date)) { Msg("الرجاء إدخال تاريخ عمرة الموتور"); return false; }
            if (!int.TryParse(o.Text, out odo) || odo <= 0) { Msg("الرجاء إدخال قراءة عداد صحيحة لعمرة الموتور"); return false; }
            if (!string.IsNullOrEmpty(cst.Text) && (!decimal.TryParse(cst.Text, out cost) || cost < 0)) { Msg("الرجاء إدخال تكلفة صحيحة"); return false; }
            int km = GetLastWorkOrderKm(carNumberId);
            if (km > 0 && odo > km) { Msg("خطأ: قراءة العداد للعمرة (" + odo.ToString("N0") + " كم) لا يمكن أن تتجاوز آخر قراءة مسجلة (" + km.ToString("N0") + " كم)"); return false; }

            using (SqlConnection c = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE [dbo].[main_vehicle_details]
                SET EngineOverhaulDate=@D, EngineOverhaulOdometer=@O,
                    EngineOverhaulCost=@C, EngineOverhaulNotes=@N
                WHERE v_id=@V", c))
            {
                cmd.Parameters.AddWithValue("@D", date);
                cmd.Parameters.AddWithValue("@O", odo);
                cmd.Parameters.AddWithValue("@C", cost);
                cmd.Parameters.AddWithValue("@N", string.IsNullOrWhiteSpace(nt.Text) ? (object)DBNull.Value : nt.Text.Trim());
                cmd.Parameters.AddWithValue("@V", vehicleId);
                c.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        private void ClearOverhaul(int vehicleId)
        {
            using (SqlConnection c = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE [dbo].[main_vehicle_details]
                SET EngineOverhaulDate=NULL, EngineOverhaulOdometer=NULL,
                    EngineOverhaulCost=NULL, EngineOverhaulNotes=NULL
                WHERE v_id=@V", c))
            {
                cmd.Parameters.AddWithValue("@V", vehicleId);
                c.Open();
                cmd.ExecuteNonQuery();
            }
        }

        protected void BtnSaveOverhaul_Click(object sender, EventArgs e)
        {
            try
            {
                if (EntryVehicleId == 0) { Msg("الرجاء اختيار السيارة أولاً"); return; }
                if (!SaveOverhaul(EntryVehicleId, EntryCarNumberId, txtOhDate, txtOhOdo, txtOhCost, txtOhNotes)) return;
                LoadOverhaulInto(EntryVehicleId, Convert.ToInt32(ViewState["EntryKm"] ?? 0), txtOhDate, txtOhOdo, txtOhCost, txtOhNotes, lblOverhaulStatus, divOverhaulStatus);
                Ok("تم تسجيل بيانات عمرة الموتور بنجاح");
            }
            catch (Exception ex) { Msg("حدث خطأ: " + ex.Message); }
        }

        protected void BtnClearOverhaul_Click(object sender, EventArgs e)
        {
            try
            {
                if (EntryVehicleId == 0) { Msg("الرجاء اختيار السيارة أولاً"); return; }
                ClearOverhaul(EntryVehicleId);
                txtOhDate.Text = DateTime.Now.ToString("yyyy-MM-dd"); txtOhOdo.Text = ""; txtOhCost.Text = ""; txtOhNotes.Text = "";
                lblOverhaulStatus.Text = "⚠️ لم يتم تسجيل عمرة موتور لهذه السيارة";
                Ok("تم مسح بيانات عمرة الموتور");
            }
            catch (Exception ex) { Msg("حدث خطأ: " + ex.Message); }
        }

        // ================= VIEW =================
        private void OpenViewFor(int vehicleId)
        {
            HideMsgs();
            int carNo; string disp, chassis;
            if (!LoadVehicleInfo(vehicleId, out carNo, out disp, out chassis)) { Msg("لا توجد بيانات للسيارة"); return; }

            ViewVehicleId = vehicleId;
            ViewCarNumberId = carNo;
            lblViewCar.Text = disp;
            lblViewChassis.Text = chassis;
            lblViewOdo.Text = GetLastWorkOrderKm(carNo).ToString("N0");

            pnlViewOverhaul.Visible = false;
            pnlViewOverhaulBody.Visible = false;
            btnToggleViewOverhaul.Text = "عرض عمرة الموتور";
            try
            {
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT EngineOverhaulDate, EngineOverhaulOdometer, EngineOverhaulCost, EngineOverhaulNotes
                    FROM [dbo].[main_vehicle_details] WHERE v_id = @V", c))
                {
                    cmd.Parameters.Add("@V", SqlDbType.Int).Value = vehicleId;
                    c.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read() && r["EngineOverhaulDate"] != DBNull.Value)
                        {
                            pnlViewOverhaul.Visible = true;
                            DateTime ohDate = Convert.ToDateTime(r["EngineOverhaulDate"]);
                            int ohOdo = r["EngineOverhaulOdometer"] != DBNull.Value ? Convert.ToInt32(r["EngineOverhaulOdometer"]) : 0;
                            decimal ohCost = r["EngineOverhaulCost"] != DBNull.Value ? Convert.ToDecimal(r["EngineOverhaulCost"]) : 0m;
                            lblViewOhDate.Text = ohDate.ToString("yyyy-MM-dd");
                            lblViewOhOdo.Text = ohOdo.ToString("N0") + " كم";
                            lblViewOhCost.Text = ohCost.ToString("N2") + " ج.م";
                            lblViewOhNotes.Text = r["EngineOverhaulNotes"] != DBNull.Value ? Convert.ToString(r["EngineOverhaulNotes"]) : "—";

                            int lastKm = GetLastWorkOrderKm(carNo);
                            int since = lastKm - ohOdo;
                            string status, color;
                            if (since <= 0) { status = "✅ تم إجراء عمرة الموتور مؤخراً"; color = "#059669"; }
                            else if (since <= 50000) { status = "🟢 حالة الموتور جيدة - تم قطع " + since.ToString("N0") + " كم منذ العمرة"; color = "#059669"; }
                            else if (since <= 100000) { status = "🟡 يحتاج إلى متابعة - تم قطع " + since.ToString("N0") + " كم منذ العمرة"; color = "#d97706"; }
                            else { status = "🔴 يحتاج إلى عمرة جديدة - تم قطع " + since.ToString("N0") + " كم منذ العمرة"; color = "#dc2626"; }
                            lblViewOhStatus.Text = status;
                            lblViewOhStatus.Style["color"] = color;
                        }
                    }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }

            try
            {
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT ISNULL(SUM(Cost),0), COUNT(HistoryID)
                    FROM [dbo].[MaintenanceHistory] WHERE VehicleID = @V", c))
                {
                    cmd.Parameters.Add("@V", SqlDbType.Int).Value = vehicleId;
                    c.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            lblViewTotalCost.Text = Convert.ToDecimal(r[0]).ToString("N2");
                            lblViewCount.Text = Convert.ToString(r[1]);
                        }
                    }
                }
            }
            catch { lblViewTotalCost.Text = "0"; lblViewCount.Text = "0"; }

            CheckMaintenanceAlerts(vehicleId, GetLastWorkOrderKm(carNo));

            gvView.PageIndex = 0;
            SetFilter("F_View", "");
            BindViewGrid_Records();
            pnlViewData.Visible = true;

            // car chosen: hide the button, the drop-down and the grid
            pnlViewCarPick.Visible = false;
        }

        protected void BtnToggleViewOverhaul_Click(object sender, EventArgs e)
        {
            pnlViewOverhaulBody.Visible = !pnlViewOverhaulBody.Visible;
            btnToggleViewOverhaul.Text = pnlViewOverhaulBody.Visible ? "إخفاء عمرة الموتور" : "عرض عمرة الموتور";
        }

        private void BindViewGrid_Records()
        {
            try
            {
                DataTable dt = new DataTable();
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT mh.HistoryID, mh.ServiceDate, vm.MaintenanceType,
                           ISNULL(mh.OdometerReading, 0) AS OdometerReading,
                           ISNULL(mh.Cost, 0) AS Cost,
                           ISNULL(mh.Notes, N'') AS Notes,
                           ISNULL((SELECT STRING_AGG(mp.PartName, N', ')
                                   FROM [dbo].[MaintenanceHistoryParts] mhp
                                   INNER JOIN [dbo].[MaintenanceParts] mp ON mhp.PartID = mp.PartID
                                   WHERE mhp.HistoryID = mh.HistoryID), N'—') AS PartsNames
                    FROM [dbo].[MaintenanceHistory] mh
                    INNER JOIN [dbo].[VehicleMaintenance] vm ON mh.HistoryID = vm.history
                    WHERE mh.VehicleID = @V
                      AND (@F = ''
                           OR vm.MaintenanceType LIKE '%' + @F + '%'
                           OR ISNULL(mh.Notes, N'') LIKE '%' + @F + '%'
                           OR EXISTS (SELECT 1 FROM [dbo].[MaintenanceHistoryParts] mhp2
                                      INNER JOIN [dbo].[MaintenanceParts] mp2 ON mhp2.PartID = mp2.PartID
                                      WHERE mhp2.HistoryID = mh.HistoryID AND mp2.PartName LIKE '%' + @F + '%'))
                    ORDER BY mh.ServiceDate DESC, mh.HistoryID DESC", c))
                {
                    cmd.Parameters.Add("@V", SqlDbType.Int).Value = ViewVehicleId;
                    cmd.Parameters.Add("@F", SqlDbType.NVarChar, 100).Value = Filter("F_View");
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                gvView.DataSource = dt;
                gvView.DataBind();
            }
            catch (Exception ex) { Msg("خطأ في تحميل سجل الصيانة: " + ex.Message); }
        }

        protected void GvView_PageIndexChanging(object sender, GridViewPageEventArgs e) { gvView.PageIndex = e.NewPageIndex; BindViewGrid_Records(); }
        protected void BtnViewGridSearch_Click(object sender, EventArgs e)
        {
            SetFilter("F_View", (txtViewGridFind.Text ?? "").Trim());
            gvView.PageIndex = 0;
            BindViewGrid_Records();
        }
        protected void GvView_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditRec") return;
            if (!AuthHelper.HasSection("~/car_maintenance.aspx", "edit")) return;
            int hid;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out hid)) return;

            EditHistoryId = hid;
            LoadEditRecord(hid);
            SetTab(2);
            pnlEditRec.Visible = true;
            pnlEditCarData.Visible = false;
            pnlEditCarPick.Visible = false;   // a record is already chosen, no need for the car list
        }

        // ================= alerts =================
        private void CheckMaintenanceAlerts(int vehicleId, int currentKm)
        {
            pnlAlerts.Visible = false;
            try
            {
                string chassis = null; DateTime regDate = DateTime.MinValue;
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT chassis, reg_date FROM main_vehicle_details WHERE v_id = @V", c))
                {
                    cmd.Parameters.AddWithValue("@V", vehicleId);
                    c.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            chassis = r["chassis"] != DBNull.Value ? Convert.ToString(r["chassis"]) : "";
                            regDate = r["reg_date"] != DBNull.Value ? Convert.ToDateTime(r["reg_date"]) : DateTime.Now;
                        }
                    }
                }
                if (string.IsNullOrEmpty(chassis)) return;

                var services = new[] {
                    new { ServiceName = "صيانة دورية", MaintenanceType = "دورية", KMInterval = 10000, MonthInterval = 6 },
                    new { ServiceName = "اعطال",       MaintenanceType = "طارئة", KMInterval = 5000,  MonthInterval = 3 }
                };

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
                    using (SqlConnection c = new SqlConnection(_cs))
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT TOP 1 mh.ServiceDate, ISNULL(mh.OdometerReading,0) AS KM
                        FROM [dbo].[MaintenanceHistory] mh
                        INNER JOIN [dbo].[VehicleMaintenance] vm ON vm.history = mh.HistoryID
                        WHERE mh.VehicleID = @V AND vm.MaintenanceType LIKE '%' + @T + '%'
                        ORDER BY mh.ServiceDate DESC, mh.HistoryID DESC", c))
                    {
                        cmd.Parameters.AddWithValue("@V", vehicleId);
                        cmd.Parameters.AddWithValue("@T", s.MaintenanceType);
                        c.Open();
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
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("alerts: " + ex.Message);
                pnlAlerts.Visible = false;
            }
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
            var alertItem = e.Item.FindControl("alertItem") as System.Web.UI.HtmlControls.HtmlGenericControl;
            if (alertItem != null) alertItem.Attributes["class"] = css + " mb-3";
            var badge = e.Item.FindControl("badgeSpan") as System.Web.UI.HtmlControls.HtmlGenericControl;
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

        // ================= EDIT =================
        private void OpenEditCar(int vehicleId)
        {
            int carNo; string disp, chassis;
            if (!LoadVehicleInfo(vehicleId, out carNo, out disp, out chassis)) { Msg("لا توجد بيانات للسيارة"); return; }

            EditVehicleId = vehicleId;
            EditCarNumberId = carNo;
            lblEditCarHeader.Text = disp + " — " + chassis;
            pnlEditCarData.Visible = true;
            pnlEditRec.Visible = false;
            gvEditCarRecords.PageIndex = 0;
            SetFilter("F_EdRec", "");
            BindEditCarRecords();

            // car chosen: hide the button, the drop-down and the grid
            pnlEditCarPick.Visible = false;
        }

        private void BindEditCarRecords()
        {
            if (EditVehicleId <= 0) { gvEditCarRecords.DataSource = null; gvEditCarRecords.DataBind(); return; }
            try
            {
                DataTable dt = new DataTable();
                using (SqlConnection c = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT mh.HistoryID, mh.ServiceDate, vm.MaintenanceType,
                           ISNULL(mh.OdometerReading, 0) AS OdometerReading,
                           ISNULL(mh.Cost, 0) AS Cost,
                           ISNULL(mh.Notes, N'') AS Notes,
                           ISNULL((SELECT STRING_AGG(mp.PartName, N', ')
                                   FROM [dbo].[MaintenanceHistoryParts] mhp
                                   INNER JOIN [dbo].[MaintenanceParts] mp ON mhp.PartID = mp.PartID
                                   WHERE mhp.HistoryID = mh.HistoryID), N'—') AS PartsNames
                    FROM [dbo].[MaintenanceHistory] mh
                    INNER JOIN [dbo].[VehicleMaintenance] vm ON mh.HistoryID = vm.history
                    WHERE mh.VehicleID = @V
                      AND (@F = '' OR vm.MaintenanceType LIKE '%' + @F + '%'
                           OR ISNULL(mh.Notes, N'') LIKE '%' + @F + '%'
                           OR EXISTS (SELECT 1 FROM [dbo].[MaintenanceHistoryParts] mhp2
                                      INNER JOIN [dbo].[MaintenanceParts] mp2 ON mhp2.PartID = mp2.PartID
                                      WHERE mhp2.HistoryID = mh.HistoryID AND mp2.PartName LIKE '%' + @F + '%'))
                    ORDER BY mh.ServiceDate DESC, mh.HistoryID DESC", c))
                {
                    cmd.Parameters.Add("@V", SqlDbType.Int).Value = EditVehicleId;
                    cmd.Parameters.Add("@F", SqlDbType.NVarChar, 100).Value = Filter("F_EdRec");
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
                gvEditCarRecords.DataSource = dt;
                gvEditCarRecords.DataBind();
            }
            catch (Exception ex) { Msg("خطأ في تحميل سجلات الصيانة: " + ex.Message); }
        }

        protected void BtnEditCarRecordsSearch_Click(object sender, EventArgs e)
        {
            SetFilter("F_EdRec", (txtEditCarRecordsFind.Text ?? "").Trim());
            gvEditCarRecords.PageIndex = 0;
            BindEditCarRecords();
        }
        protected void GvEditCarRecords_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvEditCarRecords.PageIndex = e.NewPageIndex;
            BindEditCarRecords();
        }
        protected void GvEditCarRecords_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditRec") return;
            int hid;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out hid)) return;
            LoadEditRecord(hid);
            pnlEditRec.Visible = true;

        }

        private void LoadEditRecord(int historyId)
        {
            HideMsgs();
            try
            {
                using (SqlConnection c = new SqlConnection(_cs))
                {
                    c.Open();
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT mh.VehicleID, mvd.v_num, mvd.chassis, " + CarDisplaySql + @" AS car_display,
                               mh.ServiceDate, vm.MaintenanceType,
                               ISNULL(mh.OdometerReading,0) AS Odo,
                               ISNULL(mh.Cost,0) AS Cost,
                               ISNULL(mh.Notes,N'') AS Notes
                        FROM [dbo].[MaintenanceHistory] mh
                        INNER JOIN [dbo].[VehicleMaintenance] vm ON mh.HistoryID = vm.history
                        INNER JOIN [dbo].[main_vehicle_details] mvd ON mh.VehicleID = mvd.v_id
                        LEFT JOIN [dbo].[car_numbers] cn ON mvd.v_num = cn.car_number_id
                        WHERE mh.HistoryID = @H", c))
                    {
                        cmd.Parameters.AddWithValue("@H", historyId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) { Msg("السجل غير موجود"); return; }
                            EditHistoryId = historyId;
                            EditVehicleId = Convert.ToInt32(r["VehicleID"]);
                            EditCarNumberId = Convert.ToInt32(r["v_num"]);
                            txtEditChassis.Text = Convert.ToString(r["chassis"]).Trim();
                            txtEditCar.Text = Convert.ToString(r["car_display"]).Trim();
                            txtEditDate.Text = Convert.ToDateTime(r["ServiceDate"]).ToString("yyyy-MM-dd");
                            txtEditOdo.Text = Convert.ToInt32(r["Odo"]).ToString();
                            txtEditCost.Text = Convert.ToDecimal(r["Cost"]).ToString("0.00");
                            txtEditNotes.Text = Convert.ToString(r["Notes"]);
                            string t = Convert.ToString(r["MaintenanceType"]);
                            ddlEditType.ClearSelection();
                            ListItem li = ddlEditType.Items.FindByValue(t);
                            if (li != null) li.Selected = true;
                        }
                    }

                    foreach (ListItem i in cblEditParts.Items) i.Selected = false;
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT PartID FROM [dbo].[MaintenanceHistoryParts] WHERE HistoryID = @H", c))
                    {
                        cmd.Parameters.AddWithValue("@H", historyId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                ListItem li = cblEditParts.Items.FindByValue(Convert.ToString(r[0]));
                                if (li != null) li.Selected = true;
                            }
                        }
                    }
                }
                int km = GetLastWorkOrderKm(EditCarNumberId);
                lblEditMaxOdo.Text = km > 0 ? km.ToString("N0") : "غير محدد";
            }
            catch (Exception ex) { Msg("حدث خطأ أثناء تحميل السجل: " + ex.Message); }
        }

        protected void BtnSaveEdit_Click(object sender, EventArgs e)
        {
            try
            {
                if (EditHistoryId == 0) { Msg("الرجاء اختيار سجل للتعديل"); return; }
                if (string.IsNullOrEmpty(ddlEditType.SelectedValue)) { Msg("الرجاء اختيار نوع الصيانة"); return; }
                DateTime date;
                if (!DateTime.TryParse(txtEditDate.Text, out date)) { Msg("الرجاء إدخال تاريخ الصيانة"); return; }
                int odo;
                if (!int.TryParse(txtEditOdo.Text, out odo) || odo <= 0) { Msg("الرجاء إدخال قراءة عداد صحيحة أكبر من صفر"); return; }
                int km = GetLastWorkOrderKm(EditCarNumberId);
                if (km > 0 && odo > km) { Msg("خطأ: قراءة العداد (" + odo.ToString("N0") + " كم) لا يمكن أن تتجاوز آخر قراءة مسجلة (" + km.ToString("N0") + " كم)"); return; }
                decimal cost = 0;
                if (!string.IsNullOrEmpty(txtEditCost.Text) && !decimal.TryParse(txtEditCost.Text, out cost)) { Msg("التكلفة غير صحيحة"); return; }
                string notes = string.IsNullOrWhiteSpace(txtEditNotes.Text) ? "صيانة دورية" : txtEditNotes.Text.Trim();

                using (SqlConnection c = new SqlConnection(_cs))
                {
                    c.Open();
                    using (SqlTransaction tx = c.BeginTransaction())
                    {
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE [dbo].[MaintenanceHistory]
                                SET ServiceDate=@D, OdometerReading=@O, Cost=@C, Notes=@N
                                WHERE HistoryID=@H", c, tx))
                            {
                                cmd.Parameters.AddWithValue("@D", date);
                                cmd.Parameters.AddWithValue("@O", odo);
                                cmd.Parameters.AddWithValue("@C", cost);
                                cmd.Parameters.AddWithValue("@N", notes);
                                cmd.Parameters.AddWithValue("@H", EditHistoryId);
                                cmd.ExecuteNonQuery();
                            }
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE [dbo].[VehicleMaintenance]
                                SET MaintenanceDate=@D, MaintenanceType=@T, TotalCost=@C,
                                    Notes=@N, service_type=@S, OdometerReading=@O
                                WHERE history=@H", c, tx))
                            {
                                cmd.Parameters.AddWithValue("@D", date);
                                cmd.Parameters.AddWithValue("@T", ddlEditType.SelectedValue);
                                cmd.Parameters.AddWithValue("@C", cost);
                                cmd.Parameters.AddWithValue("@N", notes);
                                cmd.Parameters.AddWithValue("@S", ServiceTypeId(ddlEditType.SelectedValue));
                                cmd.Parameters.AddWithValue("@O", odo);
                                cmd.Parameters.AddWithValue("@H", EditHistoryId);
                                cmd.ExecuteNonQuery();
                            }
                            using (SqlCommand cmd = new SqlCommand(
                                "DELETE FROM [dbo].[MaintenanceHistoryParts] WHERE HistoryID=@H", c, tx))
                            {
                                cmd.Parameters.AddWithValue("@H", EditHistoryId);
                                cmd.ExecuteNonQuery();
                            }
                            InsertParts(c, tx, EditHistoryId, cblEditParts);
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }

                if (ViewVehicleId > 0) { gvView.PageIndex = 0; BindViewGrid_Records(); }
                if (EditVehicleId > 0) { gvEditCarRecords.PageIndex = 0; BindEditCarRecords(); }

                CancelEdit();
                SetTab(2);
                Ok("تم حفظ التعديلات بنجاح");
            }
            catch (Exception ex) { Msg("حدث خطأ أثناء حفظ التعديلات: " + ex.Message); }
        }

        protected void BtnDeleteEdit_Click(object sender, EventArgs e)
        {
            try
            {
                if (EditHistoryId == 0) { Msg("الرجاء اختيار سجل للحذف"); return; }
                int hid = EditHistoryId;

                using (SqlConnection c = new SqlConnection(_cs))
                {
                    c.Open();
                    using (SqlTransaction tx = c.BeginTransaction())
                    {
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(
                                "DELETE FROM [dbo].[MaintenanceHistoryParts] WHERE HistoryID=@H", c, tx))
                            { cmd.Parameters.AddWithValue("@H", hid); cmd.ExecuteNonQuery(); }
                            using (SqlCommand cmd = new SqlCommand(
                                "DELETE FROM [dbo].[VehicleMaintenance] WHERE history=@H", c, tx))
                            { cmd.Parameters.AddWithValue("@H", hid); cmd.ExecuteNonQuery(); }
                            using (SqlCommand cmd = new SqlCommand(
                                "DELETE FROM [dbo].[MaintenanceHistory] WHERE HistoryID=@H", c, tx))
                            { cmd.Parameters.AddWithValue("@H", hid); cmd.ExecuteNonQuery(); }
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }

                if (ViewVehicleId > 0) { gvView.PageIndex = 0; BindViewGrid_Records(); }
                if (EditVehicleId > 0) { gvEditCarRecords.PageIndex = 0; BindEditCarRecords(); }

                CancelEdit();
                SetTab(2);
                Ok("تم حذف سجل الصيانة");
            }
            catch (Exception ex) { Msg("حدث خطأ أثناء الحذف: " + ex.Message); }
        }

        protected void BtnCancelEdit_Click(object sender, EventArgs e)
        {
            CancelEdit();
            HideMsgs();
            SetTab(2);
        }

        private void CancelEdit()
        {
            EditHistoryId = 0;
            pnlEditRec.Visible = false;

            // if no car is open (record was opened straight from the view tab), bring the car picker back
            if (!pnlEditCarData.Visible)
            {
                SetFilter("F_Ed", "");
                FillChassisDdl(ddlEditChassisFind);
                pnlEditCarPick.Visible = true;
                pnlEditCarList.Visible = false;
                btnToggleEditCarList.Text = "عرض قائمة السيارات";
                gvEditChassis.PageIndex = 0;
                BindEditGrid_CarList();
            }
        }
    }
}