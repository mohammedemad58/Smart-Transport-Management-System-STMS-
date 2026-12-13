<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" 
    CodeBehind="employee_subscriber_management.aspx.cs" Inherits="car_WebApplication1.employee_subscriber_management" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        .page-title { color: #000; font-weight: bold; font-size: 28px; margin-bottom: 25px; }
        .result-box { border: 2px solid #000; border-radius: 10px; padding: 25px; margin-top: 20px; background-color: #f9f9f9; }
        .form-label { font-weight: bold; margin-bottom: 8px; color: #333; font-size: 14px; }
        .btn-search { background-color: #c8102e; color: #fff; font-weight: bold; height: 45px; font-size: 16px; border: none; border-radius: 8px; }
        .btn-search:hover { background-color: #a50d25; color: #fff; }
        .btn-save { background: #a50d25; color: white; border: none; height: 45px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-save:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(0,0,0,0.2); }
        .btn-clear { background: #6c757d; color: white; border: none; height: 45px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-clear:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(0,0,0,0.2); }
        .btn-reset { background: #6c757d; color: white; border: none; height: 45px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-reset:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(0,0,0,0.2); }
        .section-header { background: linear-gradient(90deg, #c8102e, #ffffff); padding: 10px 15px; border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #000; font-size: 18px; }
        .section-header i { margin-left: 10px; color: #c8102e; }
        .table-header { background-color: #c8102e; color: white; }
        .table-row:hover { background-color: #f5f5f5; }
        .table-alt-row { background-color: #f9f9f9; }
        .enhanced-dropdown { background: #fff; border: 2px solid #dee2e6; border-radius: 8px; transition: all 0.3s ease; height: 45px; width: 100%; padding: 0 10px; }
        .enhanced-dropdown:hover { border-color: #c8102e; }
        .enhanced-dropdown:focus { border-color: #c8102e; box-shadow: 0 0 0 3px rgba(200, 16, 46, 0.1); outline: none; }
        
        .badge-subscribed { background-color: #28a745; color: white; padding: 5px 10px; border-radius: 20px; font-size: 12px; }
        .badge-expired { background-color: #dc3545; color: white; padding: 5px 10px; border-radius: 20px; font-size: 12px; }
        .badge-secondary { background-color: #6c757d; color: white; padding: 5px 10px; border-radius: 20px; font-size: 12px; }
        .grid-pager { background: #f8f9fa; padding: 15px; text-align: center; border-radius: 0 0 10px 10px; }
        .grid-pager table { margin: 0 auto; }
        .grid-pager td { padding: 5px 10px; border: none; }
        .grid-pager a { color: #c8102e; text-decoration: none; padding: 5px 10px; border-radius: 5px; }
        .grid-pager a:hover { background: #c8102e; color: white; }
        .grid-pager span { background: #c8102e; color: white; padding: 5px 10px; border-radius: 5px; }
        .text-danger { color: #dc3545 !important; font-size: 12px; margin-top: 5px; display: block; }
        .validation-error { border-color: #dc3545 !important; border-width: 2px !important; }
        .btn-warning { background-color: #ffc107; border-color: #ffc107; color: #333; }
        .btn-warning:hover { background-color: #e0a800; border-color: #e0a800; color: #333; }
        .text-muted { font-size: 12px; margin-top: 5px; display: block; }

        .search-panel {
            background: #f8f9fa;
            border: 2px solid #dee2e6;
            border-radius: 10px;
            padding: 20px;
            margin-bottom: 20px;
        }
        .search-panel-title {
            font-weight: bold;
            color: #c8102e;
            font-size: 16px;
            margin-bottom: 15px;
            padding-bottom: 10px;
            border-bottom: 2px solid #dee2e6;
        }
        @media (max-width: 768px) {
            .stat-card h3 { font-size: 24px; }
        }
    </style>

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css"/>

    <div class="container mt-4" dir="rtl">
        <div class="text-center">
            <h2 class="page-title">
                <i class="fas fa-ticket-alt" style="color: #c8102e; margin-left: 10px;"></i>
                تسكين المشتركين - الخط
            </h2>
        </div>

        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

        <!-- ============================================================ -->
        <!-- ==================== SUBSCRIBERS SECTION =================== -->
        <!-- ============================================================ -->
        <div class="tab-pane-custom active" id="tabSubscribers">

            <%-- ===== Search panel ===== --%>
            <asp:Panel ID="pnlSearchSection" runat="server">
            <div class="search-panel">
                <div class="search-panel-title">
                    <i class="fas fa-search"></i> البحث عن مشتركين
                </div>
                <div class="row g-3">
                    <div class="col-md-3">
                        <label class="form-label">اسم المشترك</label>
                        <asp:TextBox ID="txtSearchSubscriber" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل اسم المشترك"></asp:TextBox>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label">خط السير</label>
                        <asp:DropDownList ID="ddlSearchRoute" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                    </div>
                    <div class="col-md-2">
                        <label class="form-label">حالة الاشتراك</label>
                        <asp:DropDownList ID="ddlSearchStatus" runat="server" CssClass="form-control enhanced-dropdown">
                            <asp:ListItem Text="الكل" Value=""></asp:ListItem>
                            <asp:ListItem Text="نشط" Value="active"></asp:ListItem>
                            <asp:ListItem Text="منتهي" Value="expired"></asp:ListItem>
                            <asp:ListItem Text="مخفي" Value="hidden"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-2">
                        <label class="form-label">من تاريخ</label>
                        <asp:TextBox ID="txtSubFromDate" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="col-md-2">
                        <label class="form-label">إلى تاريخ</label>
                        <asp:TextBox ID="txtSubToDate" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="col-md-12 d-flex align-items-end mt-3">
                        <asp:Button ID="btnSearchSubscribers" runat="server" Text="بحث" CssClass="btn btn-search w-100 me-2" OnClick="btnSearchSubscribers_Click" />
                        <asp:Button ID="btnResetSubscribers" runat="server" Text="إعادة تعيين" CssClass="btn btn-reset w-100" OnClick="btnResetSubscribers_Click" />
                    </div>
                </div>
            </div>

            <%-- ===== Subscribers results grid ===== --%>
            <div id="subscriberResults" runat="server" class="result-box mb-4" visible="false">
                <h5 class="fw-bold mb-3"><i class="fas fa-ticket-alt" style="color: #c8102e; margin-left: 8px;"></i> نتائج المشتركين</h5>
                <div class="table-responsive">
                    <asp:GridView ID="gvSubscribers" runat="server" 
                        CssClass="table table-striped table-bordered table-hover"
                        AutoGenerateColumns="false"
                        EmptyDataText="لا توجد نتائج للمشتركين"
                        AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="gvSubscribers_PageIndexChanging"
                        OnRowCommand="gvSubscribers_RowCommand"
                        GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="name" HeaderText="اسم المشترك" />
                            <asp:BoundField DataField="position" HeaderText="الوظيفة" />
                            <asp:BoundField DataField="phone" HeaderText="الهاتف" />
                            <asp:BoundField DataField="route_name" HeaderText="خط السير" />
                            <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                            <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
                            <asp:BoundField DataField="address" HeaderText="العنوان" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <span class='<%# GetSubStatusClass(Eval("sub_status")) %>'><%# Eval("sub_status") %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="تعديل">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEditSubscription" runat="server" 
                                        CommandName="EditSubscription" 
                                        CommandArgument='<%# Eval("subscriber_id") %>'
                                        CssClass="btn btn-warning btn-sm">
                                        <i class="fas fa-edit"></i> تعديل
                                    </asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <HeaderStyle CssClass="table-header" BackColor="#c8102e" ForeColor="White" />
                        <RowStyle CssClass="table-row" />
                        <AlternatingRowStyle CssClass="table-alt-row" />
                        <PagerStyle CssClass="grid-pager" />
                    </asp:GridView>
                </div>
            </div>
            </asp:Panel>

            <%-- ===== Add/Edit subscription form (MULTI-EMPLOYEE) ===== --%>
            <asp:Panel ID="pnlFormSection" runat="server">
            <div class="result-box mb-4">
                <div class="section-header">
                    <i class="fas fa-ticket-alt"></i>
                    <asp:Label ID="lblSubscriptionFormTitle" runat="server" Text="إضافة اشتراك جديد"></asp:Label>
                </div>

                <!-- خط السير + filter -->
                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label">خط السير <span class="text-danger">*</span></label>
                        <asp:DropDownList ID="ddlRoute" runat="server"
                            CssClass="form-control enhanced-dropdown"
                            DataTextField="route_name"
                            DataValueField="route_id">
                            <asp:ListItem Text="-- اختر خط السير --" Value="0"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">فلترة حسب الوظيفة (اختياري)</label>
                        <asp:DropDownList ID="ddlEmpPositionFilter" runat="server"
                            CssClass="form-control enhanced-dropdown"
                            AutoPostBack="true"
                            OnSelectedIndexChanged="ddlEmpPositionFilter_SelectedIndexChanged">
                            <asp:ListItem Text="كل الوظائف" Value=""></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                </div>

                <!-- MULTI-EMPLOYEE PICKER -->
                <div class="row g-3 mt-2">
                    <div class="col-md-12">
                        <label class="form-label">اختر الموظفين <span class="text-danger">*</span></label>
                        <div class="input-group mb-2">
                            <asp:TextBox ID="txtEmpPickerSearch" runat="server" CssClass="form-control enhanced-dropdown" placeholder="بحث في الموظفين..."></asp:TextBox>
                            <asp:Button ID="btnEmpPickerSearch" runat="server" Text="بحث" CssClass="btn btn-search" OnClick="btnEmpPickerSearch_Click" />
                        </div>

                        <div class="border rounded p-2" style="max-height:260px; overflow:auto; background:#fff;">
                            <asp:CheckBoxList ID="cblEmployees" runat="server"
                                CssClass="w-100"
                                RepeatLayout="UnorderedList"
                                RepeatDirection="Vertical"
                                CellPadding="4"
                                CellSpacing="4">
                            </asp:CheckBoxList>
                        </div>

                        <div class="mt-2 d-flex flex-wrap gap-2 align-items-center">
                            <asp:Button ID="btnSelectAllEmployees" runat="server" Text="تحديد الكل" CssClass="btn btn-secondary btn-sm" OnClick="btnSelectAllEmployees_Click" />
                            <asp:Button ID="btnClearSelectedEmployees" runat="server" Text="إلغاء التحديد" CssClass="btn btn-secondary btn-sm" OnClick="btnClearSelectedEmployees_Click" />
                            <asp:Label ID="lblSelectedCount" runat="server" CssClass="text-muted" Text="عدد المحددين: 0"></asp:Label>
                        </div>

                        <small class="text-muted d-block mt-2">
                            <i class="fas fa-info-circle"></i>
                            عند الوصول لعدد (4 أو 8 أو 14 أو 26) مشترك على نفس الخط سيتم تنبيهك بالانتقال لفئة سعة جديدة.
                        </small>
                    </div>
                </div>

                <!-- Dates + notes -->
                <div class="row g-3 mt-3">
                    <div class="col-md-3">
                        <label class="form-label">تاريخ البداية <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtSubStartDate" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label">تاريخ النهاية <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtSubEndDate" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">ملاحظات</label>
                        <asp:TextBox ID="txtNotes" runat="server" CssClass="form-control enhanced-dropdown" placeholder="ملاحظات إضافية"></asp:TextBox>
                    </div>
                </div>

                <div class="row g-3 mt-3">
                    <div class="col-md-3">
                        <asp:Button ID="btnSaveSubscription" runat="server" Text="حفظ الاشتراك" CssClass="btn btn-save w-100"
                            OnClick="btnSaveSubscription_Click"
                            OnClientClick="return confirmAndSave();" />
                    </div>
                    <div class="col-md-3">
                        <asp:Button ID="btnClearSubscription" runat="server" Text="مسح" CssClass="btn btn-clear w-100" OnClick="btnClearSubscription_Click" />
                    </div>
                </div>
            </div>
            </asp:Panel>
        </div>

        <asp:HiddenField ID="hdnSubscriptionId" runat="server" Value="0" />

        <!-- Threshold confirmation flags -->
        <asp:HiddenField ID="hdnCrossedThreshold" runat="server" Value="false" />
        <asp:HiddenField ID="hdnCapacityAlertMsg" runat="server" Value="" />
    </div>

    <!-- ============ Client-Side JavaScript ============ -->
    <script type="text/javascript">
// @ts-nocheck
function getInput(id) { return document.getElementById(id); }
function getSelect(id) { return document.getElementById(id); }

function showError(fieldId, message) {
    var field = document.getElementById(fieldId);
    if (!field || !field.parentNode) return;
    var errorSpan = document.getElementById(fieldId + "_error");
    if (!errorSpan) {
        errorSpan = document.createElement("span");
        errorSpan.id = fieldId + "_error";
        errorSpan.className = "text-danger";
        field.parentNode.appendChild(errorSpan);
    }
    errorSpan.innerHTML = message;
    field.classList.add("validation-error");
}
function clearError(fieldId) {
    var field = document.getElementById(fieldId);
    if (!field) return;
    var errorSpan = document.getElementById(fieldId + "_error");
    if (errorSpan) { errorSpan.innerHTML = ""; }
    field.classList.remove("validation-error");
}

function validateSubscriptionForm() {
    var isValid = true;
    var route = getSelect('<%= ddlRoute.ClientID %>');
            if (route && route.value === "0") { showError(route.id, 'الرجاء اختيار خط السير'); isValid = false; }
            else if (route) { clearError(route.id); }

            var anyChecked = false;
            var cbl = document.getElementById('<%= cblEmployees.ClientID %>');
            if (cbl) {
                var inputs = cbl.querySelectorAll('input[type="checkbox"]');
                for (var i = 0; i < inputs.length; i++) { if (inputs[i].checked) { anyChecked = true; break; } }
            }
            if (!anyChecked) { alert("الرجاء اختيار موظف واحد على الأقل من قائمة الموظفين"); isValid = false; }

            var startDate = getInput('<%= txtSubStartDate.ClientID %>');
            if (startDate && startDate.value === "") { showError(startDate.id, 'تاريخ البداية مطلوب'); isValid = false; }
            else if (startDate) { clearError(startDate.id); }
            var endDate = getInput('<%= txtSubEndDate.ClientID %>');
            if (endDate && endDate.value === "") { showError(endDate.id, 'تاريخ النهاية مطلوب'); isValid = false; }
            else if (endDate) { clearError(endDate.id); }
            if (startDate && endDate && startDate.value !== "" && endDate.value !== "") {
                var s = new Date(startDate.value);
                var e2 = new Date(endDate.value);
                if (e2 <= s) { showError(endDate.id, 'تاريخ النهاية يجب أن يكون بعد تاريخ البداية'); isValid = false; }
            }
            return isValid;
        }

        // ===== confirm/cancel wrapper for capacity-threshold alert =====
        function confirmAndSave() {
            if (!validateSubscriptionForm()) return false;

            var crossedField = document.getElementById('<%= hdnCrossedThreshold.ClientID %>');
            var msgField     = document.getElementById('<%= hdnCapacityAlertMsg.ClientID %>');

            var isCrossed = crossedField && crossedField.value === "true";
            var alertMsg  = msgField ? msgField.value : "";

            if (isCrossed) {
                if (confirm(alertMsg)) {
                    crossedField.value = "confirmed";
                    return true;
                } else {
                    crossedField.value = "false";
                    return false;
                }
            }
            return true;
        }

        function updateSelectedCount() {
            var lbl = getInput('<%= lblSelectedCount.ClientID %>');
            if (!lbl) return;
            var cbl = document.getElementById('<%= cblEmployees.ClientID %>');
            if (!cbl) return;
            var inputs = cbl.querySelectorAll('input[type="checkbox"]');
            var c = 0;
            for (var i = 0; i < inputs.length; i++) if (inputs[i].checked) c++;
            lbl.textContent = 'عدد المحددين: ' + c;
        }

        document.addEventListener('DOMContentLoaded', function () {
            // live count for checkboxes
            var cbl = document.getElementById('<%= cblEmployees.ClientID %>');
            if (cbl) {
                cbl.addEventListener('change', updateSelectedCount);
                updateSelectedCount();
            }
        });
    </script>

</asp:Content>