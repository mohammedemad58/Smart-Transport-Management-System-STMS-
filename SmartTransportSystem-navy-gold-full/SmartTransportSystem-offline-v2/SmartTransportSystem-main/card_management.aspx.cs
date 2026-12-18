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
    /// Cards page. Tabs (each one is a section of ~/card_management.aspx in RolePermissions.Catalog):
    /// 0 card transactions (tx_view, tx_add, tx_delete), 1 card transactions report (report_card).
    /// </summary>
    public partial class card_management : System.Web.UI.Page
    {
        private readonly string connString = ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString;

        private const int TabTransactions = 0, TabCardReport = 1;

        private sealed class CardBalance { public decimal Liters; public decimal Cubic; }
        private sealed class BalanceException : Exception { public BalanceException(string m) : base(m) { } }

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
        // ===================== life cycle =====================

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            // old links to the fuel tabs of the former single page now go to the fuel page
            string tabParam = (Request.QueryString["tab"] ?? "").ToLowerInvariant();
            if (tabParam == "report" || tabParam == "analysis")
            {
                Response.Redirect("~/fuel_entry.aspx?tab=" + tabParam, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            LoadCards();
            txtTransactionDate.Text = DateTime.Now.ToString("yyyy-MM-dd");

            // ?tab=transactions|cardreport. A tab the role does not have is replaced by its first allowed tab in Site.master.
            OpenTab(tabParam == "cardreport" ? TabCardReport : TabTransactions);
        }

        // ===================== tabs =====================

        private void OpenTab(int index)
        {
            // a message belongs to the tab it was shown in: leaving the tab clears it
            pnlMessage.Visible = false;

            MainMultiView.ActiveViewIndex = index;
            btnTabTransactions.CssClass = index == TabTransactions ? "btn-tab active" : "btn-tab";
            btnTabCardReport.CssClass = index == TabCardReport ? "btn-tab active" : "btn-tab";

            if (index == TabTransactions)
                LoadTransactionsGrid();          // only when its tab is opened
            else
                EnsureReportFilter();
        }

        protected void btnTabTransactions_Click(object sender, EventArgs e) { OpenTab(TabTransactions); }
        protected void btnTabCardReport_Click(object sender, EventArgs e) { OpenTab(TabCardReport); }

        // ===================== lookups =====================

        /// <summary>One query for the cards, bound to the two card lists of the page.</summary>
        private void LoadCards()
        {
            DataTable dt = Fill("SELECT card_id, card_number FROM fuel_cards WHERE is_active = 1 ORDER BY card_number");
            foreach (DropDownList ddl in new DropDownList[] { ddlTransactionCard, ddlTransferToCard })
            {
                ddl.DataSource = dt;
                ddl.DataTextField = "card_number";
                ddl.DataValueField = "card_id";
                ddl.DataBind();
                ddl.Items.Insert(0, new ListItem("-- اختر الكارت --", "0"));
            }
        }

        /// <summary>The report list also keeps cars that are hidden from the fuel entry list (their history is still reportable).</summary>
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

            ddlRptVehicle.DataSource = Fill(query);
            ddlRptVehicle.DataTextField = "display_number";
            ddlRptVehicle.DataValueField = "v_id";
            ddlRptVehicle.DataBind();
            ddlRptVehicle.Items.Insert(0, new ListItem("-- اختر السيارة --", "0"));

            if (string.IsNullOrEmpty(txtRptFrom.Text)) txtRptFrom.Text = DateTime.Now.AddDays(-30).ToString("yyyy-MM-dd");
            if (string.IsNullOrEmpty(txtRptTo.Text)) txtRptTo.Text = DateTime.Now.ToString("yyyy-MM-dd");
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
        /// <summary>car_numbers.car_number_id of the car (this is what fuel_card_transactions.v_id holds).</summary>
        private int? GetCarNumberId(int vehicleId)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand("SELECT v_num FROM main_vehicle_details WHERE v_id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", vehicleId);
                conn.Open();
                object o = cmd.ExecuteScalar();
                return (o == null || o == DBNull.Value) ? (int?)null : Convert.ToInt32(o);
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
        protected void ddlTransactionCard_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlTransactionCard.SelectedValue != "0")
            {
                CardBalance b = GetCardBalance(Convert.ToInt32(ddlTransactionCard.SelectedValue));
                lblTransactionCardBalance.Text = string.Format("الرصيد: {0:N2} لتر / {1:N2} م³", b.Liters, b.Cubic);
            }
            else
            {
                lblTransactionCardBalance.Text = "";
            }
        }

        protected void ddlTransactionType_SelectedIndexChanged(object sender, EventArgs e)
        {
            divToCard.Visible = (ddlTransactionType.SelectedValue == "تحويل");
        }

        // ===================== card transactions tab =====================

        protected void gvTransactions_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvTransactions.PageIndex = e.NewPageIndex;
            LoadTransactionsGrid();
        }

        private void LoadTransactionsGrid()
        {
            try
            {
                // vehicle_number = the car the card was used for (NULL for charge/transfer rows -> shown as "—")
                DataTable dt = Fill(@"
                    SELECT TOP 200
                        t.transaction_id,
                        t.transaction_number,
                        CONVERT(VARCHAR, t.transaction_date, 23) AS transaction_date,
                        c.card_number,
                        ISNULL(cn.letter1 + ' ' + cn.letter2 + ISNULL(' ' + cn.letter3, '') + ' ' + cn.plate_numbers, N'—') AS vehicle_number,
                        t.transaction_type,
                        ISNULL(t.amount, 0) AS quantity,
                        CASE t.unit_type WHEN 'liter' THEN N'لتر' WHEN 'cubic' THEN N'م³' ELSE '' END AS unit_display,
                        tc.card_number AS to_card_number
                    FROM fuel_card_transactions t
                    INNER JOIN fuel_cards c ON t.card_id = c.card_id
                    LEFT JOIN fuel_cards tc ON t.to_card_id = tc.card_id
                    LEFT JOIN car_numbers cn ON t.v_id = cn.car_number_id
                    ORDER BY t.transaction_date DESC, t.transaction_id DESC");

                gvTransactions.DataSource = dt;
                gvTransactions.DataBind();

                CalculateTotals();
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ في تحميل المعاملات: " + ex.Message, "danger");
            }
        }

        /// <summary>The three totals in ONE query (was three).</summary>
        private void CalculateTotals()
        {
            DataTable dt = Fill(@"
                SELECT
                    ISNULL(SUM(CASE WHEN transaction_type = N'شحن' AND unit_type = 'liter' THEN amount END), 0) AS charge_liters,
                    ISNULL(SUM(CASE WHEN transaction_type = N'شحن' AND unit_type = 'cubic' THEN amount END), 0) AS charge_cubic,
                    ISNULL(SUM(CASE WHEN transaction_type = N'خصم' THEN amount END), 0) AS deduction
                FROM fuel_card_transactions");

            DataRow r = dt.Rows[0];
            lblTotalChargeLiters.Text = Convert.ToDecimal(r["charge_liters"]).ToString("N2");
            lblTotalChargeCubic.Text = Convert.ToDecimal(r["charge_cubic"]).ToString("N2");
            lblTotalDeduction.Text = Convert.ToDecimal(r["deduction"]).ToString("N2");
        }

        protected void btnAddTransaction_Click(object sender, EventArgs e)
        {
            try
            {
                if (ddlTransactionCard.SelectedValue == "0")
                {
                    ShowMessage("الرجاء اختيار الكارت", "danger");
                    return;
                }

                decimal quantity;
                if (!TryDec(txtTransactionAmount.Text, out quantity) || quantity <= 0)
                {
                    ShowMessage("الرجاء إدخال كمية صحيحة", "danger");
                    return;
                }

                DateTime transactionDate;
                if (!DateTime.TryParse(txtTransactionDate.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out transactionDate))
                {
                    ShowMessage("الرجاء إدخال تاريخ صحيح", "danger");
                    return;
                }

                int cardId = Convert.ToInt32(ddlTransactionCard.SelectedValue);
                string unitType = ddlTransactionUnit.SelectedValue;   // "liter" or "cubic"
                string type = ddlTransactionType.SelectedValue;
                decimal liters = unitType == "liter" ? quantity : 0;
                decimal cubic = unitType == "cubic" ? quantity : 0;

                int toCardId = 0;
                if (type == "تحويل")
                {
                    if (ddlTransferToCard.SelectedValue == "0")
                    {
                        ShowMessage("الرجاء اختيار الكارت المحول إليه", "danger");
                        return;
                    }
                    toCardId = Convert.ToInt32(ddlTransferToCard.SelectedValue);
                    if (toCardId == cardId)
                    {
                        ShowMessage("لا يمكن التحويل لنفس الكارت", "danger");
                        return;
                    }
                }

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            if (type == "شحن")
                            {
                                AdjustCardBalance(conn, tx, cardId, liters, cubic);
                                AddCardTransaction(conn, tx, cardId, null, null, "شحن", unitType, quantity, transactionDate);
                            }
                            else if (type == "تحويل")
                            {
                                AdjustCardBalance(conn, tx, cardId, -liters, -cubic);      // refused when the balance is not enough
                                AdjustCardBalance(conn, tx, toCardId, liters, cubic);
                                AddCardTransaction(conn, tx, cardId, toCardId, null, "تحويل", unitType, quantity, transactionDate);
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

                ShowMessage(type == "شحن" ? "تم شحن الكارت بنجاح" : "تم التحويل بنجاح", "success");

                ddlTransactionCard.SelectedIndex = 0;
                ddlTransferToCard.SelectedIndex = 0;
                ddlTransactionType.SelectedIndex = 0;
                divToCard.Visible = false;
                txtTransactionAmount.Text = "";
                txtTransactionDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
                lblTransactionCardBalance.Text = "";

                LoadTransactionsGrid();
            }
            catch (BalanceException ex)
            {
                ShowMessage(ex.Message, "danger");
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ في تنفيذ العملية: " + ex.Message, "danger");
            }
        }

        protected void gvTransactions_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "DeleteTransaction") return;

            try
            {
                int transId = Convert.ToInt32(e.CommandArgument);

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            int cardId = 0;
                            int? toCardId = null;
                            decimal amount = 0;
                            string unitType = "";
                            string type = "";

                            using (SqlCommand sel = new SqlCommand(
                                "SELECT card_id, to_card_id, amount, unit_type, transaction_type FROM fuel_card_transactions WITH (UPDLOCK) WHERE transaction_id = @id", conn, tx))
                            {
                                sel.Parameters.AddWithValue("@id", transId);
                                using (SqlDataReader rd = sel.ExecuteReader())
                                {
                                    if (rd.Read())
                                    {
                                        cardId = Convert.ToInt32(rd["card_id"]);
                                        toCardId = rd["to_card_id"] != DBNull.Value ? Convert.ToInt32(rd["to_card_id"]) : (int?)null;
                                        amount = rd["amount"] != DBNull.Value ? Convert.ToDecimal(rd["amount"]) : 0;
                                        unitType = rd["unit_type"] != DBNull.Value ? rd["unit_type"].ToString() : "";
                                        type = rd["transaction_type"].ToString();
                                    }
                                }
                            }

                            if (cardId == 0)
                            {
                                tx.Rollback();
                                ShowMessage("المعاملة غير موجودة (ربما تم حذفها)", "warning");
                                LoadTransactionsGrid();
                                return;
                            }

                            decimal l = unitType == "liter" ? amount : 0;
                            decimal c = unitType == "cubic" ? amount : 0;

                            // Reverse the balance effect of this transaction before deleting it
                            if (type == "شحن")
                            {
                                AdjustCardBalance(conn, tx, cardId, -l, -c);
                            }
                            else if (type == "خصم")
                            {
                                AdjustCardBalance(conn, tx, cardId, l, c);
                            }
                            else if (type == "تحويل" && toCardId.HasValue)
                            {
                                AdjustCardBalance(conn, tx, toCardId.Value, -l, -c);
                                AdjustCardBalance(conn, tx, cardId, l, c);
                            }

                            using (SqlCommand del = new SqlCommand("DELETE FROM fuel_card_transactions WHERE transaction_id = @id", conn, tx))
                            {
                                del.Parameters.AddWithValue("@id", transId);
                                del.ExecuteNonQuery();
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

                ShowMessage("تم حذف المعاملة وإعادة الرصيد بنجاح", "success");
                LoadTransactionsGrid();
            }
            catch (BalanceException)
            {
                ShowMessage("لا يمكن حذف المعاملة: رصيد الكارت الحالي لا يسمح بعكس أثرها (تم صرف جزء منه)", "danger");
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ في حذف المعاملة: " + ex.Message, "danger");
            }
        }
        // ===================== card transactions report =====================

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

                LoadCardReport(vehicleId, fromDate, toDate);
            }
            catch (Exception ex)
            {
                ShowMessage("خطأ: " + ex.Message, "danger");
            }
        }

        /// <summary>
        /// Card transactions of the selected car. fuel_card_transactions.v_id = car_numbers.car_number_id,
        /// so we filter by the car's v_num (NOT main_vehicle_details.v_id).
        /// </summary>
        private void LoadCardReport(int vehicleId, DateTime? fromDate, DateTime? toDate)
        {
            int? carNumberId = GetCarNumberId(vehicleId);
            DataTable dt = new DataTable();
            decimal literBalance = 0, cubicBalance = 0;

            if (carNumberId.HasValue)
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    string query = @"
                        SELECT
                            ISNULL(t.transaction_number, 'N/A') AS [رقم_المعاملة],
                            CONVERT(VARCHAR, t.transaction_date, 23) AS [التاريخ],
                            ISNULL(c.card_number, 'N/A') AS [رقم_الكارت],
                            ISNULL(t.transaction_type, '') AS [نوع_المعاملة],
                            t.amount AS [الكمية],
                            CASE t.unit_type WHEN 'liter' THEN N'لتر' WHEN 'cubic' THEN N'م³' ELSE '' END AS [الوحدة],
                            ISNULL(t.unit_type, '') AS unit_type,
                            ISNULL(cn.letter1 + ' ' + cn.letter2 + ISNULL(' ' + cn.letter3, '') + ' ' + cn.plate_numbers, N'بدون سيارة') AS [السيارة]
                        FROM fuel_card_transactions t
                        INNER JOIN fuel_cards c ON t.card_id = c.card_id
                        LEFT JOIN car_numbers cn ON t.v_id = cn.car_number_id
                        WHERE t.v_id = @carNumberId";
                    if (fromDate.HasValue) query += " AND t.transaction_date >= @fromDate";
                    if (toDate.HasValue) query += " AND t.transaction_date <= @toDate";
                    query += " ORDER BY t.transaction_date DESC, t.transaction_id DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@carNumberId", carNumberId.Value);
                        if (fromDate.HasValue) cmd.Parameters.AddWithValue("@fromDate", fromDate.Value);
                        if (toDate.HasValue) cmd.Parameters.AddWithValue("@toDate", toDate.Value);
                        new SqlDataAdapter(cmd).Fill(dt);
                    }

                    // current balance of the cards this car has used
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT ISNULL(SUM(liter_balance), 0), ISNULL(SUM(cubic_balance), 0)
                        FROM fuel_cards
                        WHERE card_id IN (SELECT DISTINCT card_id FROM fuel_card_transactions WHERE v_id = @carNumberId)", conn))
                    {
                        cmd.Parameters.AddWithValue("@carNumberId", carNumberId.Value);
                        using (SqlDataReader rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                literBalance = Convert.ToDecimal(rd[0]);
                                cubicBalance = Convert.ToDecimal(rd[1]);
                            }
                        }
                    }
                }
            }

            gvCardTransactions.DataSource = dt.Rows.Count > 0 ? dt : null;
            gvCardTransactions.DataBind();

            // "خصم" = quantity deducted automatically when fuel was entered for this car
            decimal withdrawnLiters = 0, withdrawnCubic = 0;
            foreach (DataRow row in dt.Rows)
            {
                if (row["نوع_المعاملة"].ToString() != "خصم") continue;
                decimal amount = row["الكمية"] != DBNull.Value ? Convert.ToDecimal(row["الكمية"]) : 0;
                string unit = row["unit_type"].ToString();
                if (unit == "liter") withdrawnLiters += amount;
                else if (unit == "cubic") withdrawnCubic += amount;
            }

            lblCardWithdrawnLiters.Text = withdrawnLiters.ToString("N2");
            lblCardWithdrawnCubic.Text = withdrawnCubic.ToString("N2");
            lblRptCardBalance.Text = string.Format("{0:N2} لتر / {1:N2} م³", literBalance, cubicBalance);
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