using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace car_WebApplication1
{
    /// <summary>
    /// Shared approve / reject screen used by the three approver pages.
    /// Step 1 = كاتب الجراج, 2 = ملاحظ المركبات, 3 = مدير التشغيل
    /// (set with the Step attribute in each hosting page).
    /// </summary>
    public partial class WorkOrderApprovalControl : System.Web.UI.UserControl
    {
        // Set from the markup of the hosting page: <uc:Approval Step="1" ... />
        public int Step { get; set; }

        private static string ConnString
        {
            get { return ConfigurationManager.ConnectionStrings["LoginDB"].ConnectionString; }
        }

        #region Step info

        private string StepName
        {
            get
            {
                switch (Step)
                {
                    case 1: return "كاتب الجراج";
                    case 2: return "ملاحظ المركبات";
                    case 3: return "مدير التشغيل";
                    default: return "";
                }
            }
        }

        // Same position rules the old dropdowns used on work_order
        private string PositionPattern
        {
            get
            {
                switch (Step)
                {
                    case 1: return "%كاتب%";
                    case 2: return "%ملاحظ%";
                    case 3: return "%مدير%";
                    default: return "%";
                }
            }
        }

        // The legacy column on operation_command that holds the approver's name
        private string LegacyColumn
        {
            get
            {
                switch (Step)
                {
                    case 1: return "grage_writer_name";
                    case 2: return "vehicle_observar";
                    case 3: return "opration_manager_name";
                    default: return null;
                }
            }
        }

        private int? CurrentMissionId
        {
            get { return ViewState["ApprMissionId"] as int?; }
            set { ViewState["ApprMissionId"] = value; }
        }

        #endregion

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Step < 1 || Step > 3)
            {
                ShowError("إعداد الصفحة غير صحيح: يجب أن تكون قيمة Step من 1 إلى 3");
                pnlList.Visible = false;
                return;
            }

            if (!IsPostBack)
            {
                lblTitle.Text = "موافقة " + StepName + " على أوامر الشغل";
                LoadList();
            }
        }

        #region Status helpers

        private static int ToInt(object v, int fallback)
        {
            if (v == null || v == DBNull.Value) return fallback;
            return Convert.ToInt32(v);
        }

        protected string GetMyStatusText(object myStatus, object approvalStatus)
        {
            int my = ToInt(myStatus, 0);
            int overall = ToInt(approvalStatus, 1);

            if (my == 1) return "تمت الموافقة";
            if (my == 2) return "تم الرفض";
            if (overall == 2) return "ملغى (رُفض من جهة أخرى)";
            return "بانتظار قراري";
        }

        protected string GetMyStatusClass(object myStatus, object approvalStatus)
        {
            int my = ToInt(myStatus, 0);
            int overall = ToInt(approvalStatus, 1);

            if (my == 1) return "appr-badge appr-b-ok";
            if (my == 2) return "appr-badge appr-b-no";
            if (overall == 2) return "appr-badge appr-b-grey";
            return "appr-badge appr-b-wait";
        }

        private static string Badge(string text, string cls)
        {
            return "<span class='appr-badge " + cls + "'>" + text + "</span>";
        }

        #endregion

        #region List

        private void LoadList()
        {
            try
            {
                string filter = ddlFilter.SelectedValue;
                string search = (txtSearch.Text ?? "").Trim();

                string query = @"
                    SELECT
                        oc.mission_id,
                        oc.date AS order_date,
                        RTRIM(ISNULL(cn.letter1, '') + ' ' + ISNULL(cn.letter2 + ' ', '') +
                              ISNULL(cn.letter3 + ' ', '') + ISNULL(cn.plate_numbers, '')) AS car_number,
                        ISNULL(e.employee_name, N'غير معروف') AS driver_name,
                        CASE WHEN oc.mission_type = 1 THEN N'مأمورية'
                             WHEN oc.mission_type = 2 THEN N'خط'
                             ELSE N'غير معروف' END AS mission_type,
                        CASE WHEN oc.mission_type = 1 THEN oc.mission_description
                             WHEN oc.mission_type = 2 THEN r.route_name + ISNULL(' - ' + r.start_loc, '') + ISNULL(' - ' + r.end_loc, '')
                             ELSE NULL END AS mission_details,
                        ISNULL(oc.approval_status, 1) AS approval_status,
                        a.status AS my_status
                    FROM operation_command_approvals a
                    INNER JOIN operation_command oc ON oc.mission_id = a.mission_id
                    INNER JOIN car_numbers cn ON oc.v_number = cn.car_number_id
                    LEFT JOIN employees e ON oc.driver_name = e.employee_id
                    LEFT JOIN routes r ON oc.location_point = r.route_id AND oc.mission_type = 2
                    WHERE a.step = @step
                      AND oc.deleted = 0
                      AND ISNULL(oc.hide, 0) = 0";

                if (filter == "waiting")
                    query += " AND a.status = 0 AND ISNULL(oc.approval_status, 1) = 0";
                else if (filter == "approved")
                    query += " AND a.status = 1";
                else if (filter == "rejected")
                    query += " AND a.status = 2";

                int searchId = 0;
                bool hasSearch = !string.IsNullOrEmpty(search);
                bool searchIsNumber = hasSearch && int.TryParse(search, out searchId);

                if (hasSearch)
                {
                    query += @"
                      AND ( " + (searchIsNumber ? "oc.mission_id = @searchId OR " : "") + @"
                            e.employee_name LIKE @searchLike
                         OR REPLACE(ISNULL(cn.letter1, '') + ISNULL(cn.letter2, '') + ISNULL(cn.letter3, '') + ISNULL(cn.plate_numbers, ''), ' ', '') LIKE @plateLike )";
                }

                query += " ORDER BY oc.mission_id DESC";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@step", SqlDbType.TinyInt).Value = (byte)Step;

                    if (hasSearch)
                    {
                        if (searchIsNumber)
                            cmd.Parameters.Add("@searchId", SqlDbType.Int).Value = searchId;
                        cmd.Parameters.Add("@searchLike", SqlDbType.NVarChar, 200).Value = "%" + EscapeLike(search) + "%";
                        cmd.Parameters.Add("@plateLike", SqlDbType.NVarChar, 200).Value = "%" + EscapeLike(search.Replace(" ", "")) + "%";
                    }

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }

                gvOrders.DataSource = dt;
                gvOrders.DataBind();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Approval LoadList error: " + ex.Message);
                ShowError("خطأ في تحميل أوامر الشغل: " + ex.Message);
            }
        }

        private static string EscapeLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        protected void ddlFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            HideMessages();
            LoadList();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            HideMessages();
            LoadList();
        }

        protected void gvOrders_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "OpenOrder") return;

            HideMessages();
            int missionId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out missionId)) return;

            LoadDetails(missionId);
        }

        #endregion

        #region Details

        private void LoadDetails(int missionId)
        {
            try
            {
                DataRow order = null;

                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();

                    string query = @"
                        SELECT
                            oc.mission_id,
                            oc.date AS order_date,
                            RTRIM(ISNULL(cn.letter1, '') + ' ' + ISNULL(cn.letter2 + ' ', '') +
                                  ISNULL(cn.letter3 + ' ', '') + ISNULL(cn.plate_numbers, '')) AS car_number,
                            ISNULL(e.employee_name, N'غير معروف') AS driver_name,
                            oc.mission_type,
                            CASE WHEN oc.mission_type = 1 THEN oc.mission_description
                                 WHEN oc.mission_type = 2 THEN r.route_name + ISNULL(' - ' + r.start_loc, '') + ISNULL(' - ' + r.end_loc, '')
                                 ELSE NULL END AS mission_details,
                            oc.employees_text,
                            oc.kilometer_start,
                            ISNULL(oc.approval_status, 1) AS approval_status,
                            a.status AS my_status
                        FROM operation_command oc
                        INNER JOIN operation_command_approvals a ON a.mission_id = oc.mission_id AND a.step = @step
                        INNER JOIN car_numbers cn ON oc.v_number = cn.car_number_id
                        LEFT JOIN employees e ON oc.driver_name = e.employee_id
                        LEFT JOIN routes r ON oc.location_point = r.route_id AND oc.mission_type = 2
                        WHERE oc.mission_id = @m AND oc.deleted = 0";

                    DataTable dt = new DataTable();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@step", SqlDbType.TinyInt).Value = (byte)Step;
                        cmd.Parameters.Add("@m", SqlDbType.Int).Value = missionId;
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }

                    if (dt.Rows.Count == 0)
                    {
                        ShowError("لم يتم العثور على أمر الشغل رقم " + missionId);
                        return;
                    }

                    order = dt.Rows[0];

                    // ---- build the page ----
                    int overall = ToInt(order["approval_status"], 1);
                    int my = ToInt(order["my_status"], 0);
                    bool isRoute = ToInt(order["mission_type"], 0) == 2;

                    StringBuilder sb = new StringBuilder();
                    sb.Append("<div class='appr-info'>");
                    sb.Append("<div><strong>رقم الأمر:</strong> " + missionId + "</div>");
                    sb.Append("<div><strong>التاريخ:</strong> " + Convert.ToDateTime(order["order_date"]).ToString("yyyy-MM-dd") + "</div>");
                    sb.Append("<div><strong>رقم السيارة:</strong> " + Server.HtmlEncode(order["car_number"].ToString()) + "</div>");
                    sb.Append("<div><strong>السائق:</strong> " + Server.HtmlEncode(order["driver_name"].ToString()) + "</div>");
                    sb.Append("<div><strong>نوع المأمورية:</strong> " + (isRoute ? "خط" : "مأمورية") + "</div>");
                    sb.Append("<div><strong>التفاصيل:</strong> " + Server.HtmlEncode(order["mission_details"] == DBNull.Value ? "" : order["mission_details"].ToString()) + "</div>");

                    if (order["kilometer_start"] != DBNull.Value && Convert.ToDecimal(order["kilometer_start"]) > 0)
                        sb.Append("<div><strong>عداد البداية (كم):</strong> " + Convert.ToDecimal(order["kilometer_start"]).ToString("0.##") + "</div>");

                    if (!isRoute)
                    {
                        string emps = order["employees_text"] == DBNull.Value ? "" : order["employees_text"].ToString();
                        if (!string.IsNullOrWhiteSpace(emps))
                            sb.Append("<div><strong>الموظفين:</strong> " + Server.HtmlEncode(emps) + "</div>");
                    }
                    else
                    {
                        string subs = GetSubscribersText(conn, missionId);
                        if (!string.IsNullOrWhiteSpace(subs))
                            sb.Append("<div><strong>المشتركين:</strong> " + Server.HtmlEncode(subs) + "</div>");
                    }

                    sb.Append("</div>");

                    sb.Append("<div class='appr-section'><i class='fas fa-user-check'></i> حالة الموافقات</div>");
                    sb.Append(BuildApprovalsTable(conn, missionId, overall));

                    litDetails.Text = sb.ToString();

                    // ---- who can decide now ----
                    bool canDecide = (my == 0 && overall == 0);
                    pnlDecision.Visible = canDecide;
                    pnlBackOnly.Visible = !canDecide;
                    txtReason.Text = "";

                    if (!canDecide)
                    {
                        if (my != 0)
                            ShowError("تم اتخاذ قرار بشأن هذا الأمر من " + StepName + " مسبقاً");
                        else if (overall == 2)
                            ShowError("هذا الأمر تم رفضه من جهة أخرى ولم يعد بحاجة إلى قرار");
                    }
                }

                CurrentMissionId = missionId;
                pnlList.Visible = false;
                pnlDetail.Visible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Approval LoadDetails error: " + ex.Message);
                ShowError("خطأ في تحميل بيانات الأمر: " + ex.Message);
            }
        }

        private string GetSubscribersText(SqlConnection conn, int missionId)
        {
            try
            {
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT s.name
                    FROM operation_command_subscribers os
                    INNER JOIN subscription_details s ON s.n_id = os.subscriber_id
                    WHERE os.operation_command_id = @m
                    ORDER BY s.name", conn))
                {
                    cmd.Parameters.Add("@m", SqlDbType.Int).Value = missionId;
                    StringBuilder sb = new StringBuilder();
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            if (sb.Length > 0) sb.Append("، ");
                            sb.Append(rd["name"].ToString());
                        }
                    }
                    return sb.ToString();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetSubscribersText error: " + ex.Message);
                return "";
            }
        }

        private string BuildApprovalsTable(SqlConnection conn, int missionId, int overall)
        {
            DataTable dt = new DataTable();
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT a.step, a.status, a.decision_date, a.reject_reason, e.employee_name AS approver_name
                FROM operation_command_approvals a
                LEFT JOIN employees e ON a.approver_employee_id = e.employee_id
                WHERE a.mission_id = @m
                ORDER BY a.step", conn))
            {
                cmd.Parameters.Add("@m", SqlDbType.Int).Value = missionId;
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            string[] names = { "", "كاتب الجراج", "ملاحظ المركبات", "مدير التشغيل", "السائق (بدء الرحلة)" };

            StringBuilder sb = new StringBuilder();
            sb.Append("<div class='table-responsive'><table class='table table-bordered table-striped'>");
            sb.Append("<thead><tr class='appr-header' style='background:#0e2a47;color:#fff'><th>الجهة</th><th>القرار</th><th>بواسطة</th><th>التاريخ</th><th>سبب الرفض</th></tr></thead><tbody>");

            for (int step = 1; step <= 4; step++)
            {
                DataRow[] rows = dt.Select("step = " + step);
                string badge, by = "", date = "", reason = "";

                if (rows.Length == 0)
                {
                    badge = Badge(step == 4 ? "لم تبدأ الرحلة بعد" : "بانتظار القرار", "appr-b-wait");
                }
                else
                {
                    int st = ToInt(rows[0]["status"], 0);
                    if (st == 1)
                        badge = Badge(step == 4 ? "بدأ الرحلة" : "تمت الموافقة", "appr-b-ok");
                    else if (st == 2)
                        badge = Badge("تم الرفض", "appr-b-no");
                    else
                        badge = Badge("بانتظار القرار", "appr-b-wait");

                    by = rows[0]["approver_name"] == DBNull.Value ? "" : Server.HtmlEncode(rows[0]["approver_name"].ToString());
                    date = rows[0]["decision_date"] == DBNull.Value ? "" : Convert.ToDateTime(rows[0]["decision_date"]).ToString("yyyy-MM-dd HH:mm");
                    reason = rows[0]["reject_reason"] == DBNull.Value ? "" : Server.HtmlEncode(rows[0]["reject_reason"].ToString());
                }

                sb.Append("<tr><td>" + names[step] + "</td><td>" + badge + "</td><td>" + by + "</td><td>" + date + "</td><td>" + reason + "</td></tr>");
            }

            sb.Append("</tbody></table></div>");

            if (overall == 2)
                sb.Append("<div class='alert alert-danger'>الأمر مرفوض.</div>");
            else if (overall == 1)
                sb.Append("<div class='alert alert-success'>تمت موافقة الجهات الثلاث، والأمر متاح للسائق.</div>");
            else
                sb.Append("<div class='alert alert-warning'>الأمر بانتظار موافقة الجهات الثلاث.</div>");

            return sb.ToString();
        }

        #endregion

        #region Decision

        protected void btnApprove_Click(object sender, EventArgs e)
        {
            Decide(true);
        }

        protected void btnReject_Click(object sender, EventArgs e)
        {
            Decide(false);
        }

        protected void btnBack_Click(object sender, EventArgs e)
        {
            HideMessages();
            CurrentMissionId = null;
            pnlDetail.Visible = false;
            pnlList.Visible = true;
            LoadList();
        }

        // Admin (non-restricted) may decide on any step; any other user must be an employee
        // whose position matches this page's role.
        private bool CanDecide(out int? approverId, out string error)
        {
            error = "";
            approverId = AuthHelper.CurrentEmployeeId;

            if (!AuthHelper.IsRestrictedUser)
                return true;

            if (!approverId.HasValue)
            {
                error = "حسابك غير مرتبط بموظف. الرجاء التواصل مع مدير النظام";
                return false;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT COUNT(*) FROM employees
                    WHERE employee_id = @id AND is_active = 1 AND employee_position LIKE @pos", conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = approverId.Value;
                    cmd.Parameters.Add("@pos", SqlDbType.NVarChar, 100).Value = PositionPattern;
                    conn.Open();
                    int count = Convert.ToInt32(cmd.ExecuteScalar());
                    if (count == 0)
                    {
                        error = "هذه الصفحة مخصصة لـ " + StepName + " فقط";
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("CanDecide error: " + ex.Message);
                error = "تعذر التحقق من صلاحيتك: " + ex.Message;
                return false;
            }

            return true;
        }

        private void Decide(bool approve)
        {
            HideMessages();

            if (!CurrentMissionId.HasValue)
            {
                ShowError("الرجاء اختيار أمر الشغل أولاً");
                return;
            }

            int missionId = CurrentMissionId.Value;
            string reason = (txtReason.Text ?? "").Trim();

            if (!approve && reason.Length < 3)
            {
                ShowError("الرجاء كتابة سبب الرفض");
                return;
            }

            int? approverId;
            string error;
            if (!CanDecide(out approverId, out error))
            {
                ShowError(error);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1) record my decision - only if I have not decided and the order is still waiting
                            int rows;
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE a
                                SET a.status = @status,
                                    a.approver_employee_id = @emp,
                                    a.decision_date = GETDATE(),
                                    a.reject_reason = @reason
                                FROM operation_command_approvals a
                                INNER JOIN operation_command oc ON oc.mission_id = a.mission_id
                                WHERE a.mission_id = @m
                                  AND a.step = @step
                                  AND a.status = 0
                                  AND oc.deleted = 0
                                  AND ISNULL(oc.approval_status, 1) = 0", conn, tx))
                            {
                                cmd.Parameters.Add("@status", SqlDbType.TinyInt).Value = (byte)(approve ? 1 : 2);
                                cmd.Parameters.Add("@emp", SqlDbType.Int).Value = approverId.HasValue ? (object)approverId.Value : DBNull.Value;
                                cmd.Parameters.Add("@reason", SqlDbType.NVarChar, 500).Value = approve ? (object)DBNull.Value : reason;
                                cmd.Parameters.Add("@m", SqlDbType.Int).Value = missionId;
                                cmd.Parameters.Add("@step", SqlDbType.TinyInt).Value = (byte)Step;
                                rows = cmd.ExecuteNonQuery();
                            }

                            if (rows == 0)
                            {
                                tx.Rollback();
                                ShowError("تم اتخاذ قرار بشأن هذا الأمر مسبقاً أو لم يعد بانتظار الموافقة");
                                LoadDetails(missionId);
                                return;
                            }

                            if (!approve)
                            {
                                // any rejection rejects the whole order (and frees the car)
                                using (SqlCommand cmd = new SqlCommand(
                                    "UPDATE operation_command SET approval_status = 2 WHERE mission_id = @m AND ISNULL(approval_status, 1) = 0", conn, tx))
                                {
                                    cmd.Parameters.Add("@m", SqlDbType.Int).Value = missionId;
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                // keep the legacy name column filled (print / old reports)
                                if (approverId.HasValue && LegacyColumn != null)
                                {
                                    using (SqlCommand cmd = new SqlCommand(
                                        "UPDATE operation_command SET " + LegacyColumn + " = @emp WHERE mission_id = @m", conn, tx))
                                    {
                                        cmd.Parameters.Add("@emp", SqlDbType.Int).Value = approverId.Value;
                                        cmd.Parameters.Add("@m", SqlDbType.Int).Value = missionId;
                                        cmd.ExecuteNonQuery();
                                    }
                                }

                                // all three approved -> the order becomes visible to the driver
                                using (SqlCommand cmd = new SqlCommand(@"
                                    UPDATE operation_command
                                    SET approval_status = 1
                                    WHERE mission_id = @m
                                      AND ISNULL(approval_status, 1) = 0
                                      AND (SELECT COUNT(*) FROM operation_command_approvals
                                           WHERE mission_id = @m AND step IN (1, 2, 3) AND status = 1) = 3", conn, tx))
                                {
                                    cmd.Parameters.Add("@m", SqlDbType.Int).Value = missionId;
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            try { tx.Rollback(); } catch { }
                            throw;
                        }
                    }
                }

                CurrentMissionId = null;
                pnlDetail.Visible = false;
                pnlList.Visible = true;
                LoadList();

                lblSuccess.Text = approve
                    ? "تمت الموافقة على أمر الشغل رقم " + missionId
                    : "تم رفض أمر الشغل رقم " + missionId;
                lblSuccess.Visible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Approval Decide error: " + ex.Message);
                ShowError("خطأ أثناء حفظ القرار: " + ex.Message);
            }
        }

        #endregion

        #region Messages

        private void HideMessages()
        {
            lblMessage.Visible = false;
            lblSuccess.Visible = false;
        }

        private void ShowError(string message)
        {
            lblMessage.Text = message;
            lblMessage.Visible = true;
            lblSuccess.Visible = false;
        }

        #endregion
    }
}
