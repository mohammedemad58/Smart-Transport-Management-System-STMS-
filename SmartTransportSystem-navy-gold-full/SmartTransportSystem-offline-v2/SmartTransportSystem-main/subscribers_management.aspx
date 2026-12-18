<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" 
    CodeBehind="subscribers_management.aspx.cs" Inherits="car_WebApplication1.subscribers_management" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        .page-title { color: #0f203c; font-weight: bold; font-size: 28px; margin-bottom: 25px; }
        .result-box { border: 2px solid #0f203c; border-radius: 10px; padding: 25px; margin-top: 20px; background-color: #f8f9fa; }
        .form-label { font-weight: bold; margin-bottom: 8px; color: #0f203c; font-size: 14px; }
        .btn-search { background-color: #0e2a47; color: #fff; font-weight: bold; height: 45px; font-size: 16px; border: none; border-radius: 8px; }
        .btn-search:hover { background-color: #173b60; color: #fff; }
        .btn-save { background: #0a1f35; color: white; border: none; height: 45px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-save:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }
        .btn-clear, .btn-reset { background: #4a5d73; color: white; border: none; height: 45px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-clear:hover, .btn-reset:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }
        .section-header { background: linear-gradient(90deg, #0e2a47, #ffffff); padding: 10px 15px; border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #0f203c; font-size: 18px; }
        .section-header i { margin-left: 10px; color: #0e2a47; }
        .table-header { background-color: #0e2a47; color: white; }
        .table-row:hover { background-color: #f1f4f8; }
        .table-alt-row { background-color: #f8f9fa; }
        .enhanced-dropdown { background: #fff; border: 2px solid #d9e0e8; border-radius: 8px; transition: all 0.3s ease; height: 45px; width: 100%; padding: 0 10px; }
        .enhanced-dropdown:hover { border-color: #0e2a47; }
        .enhanced-dropdown:focus { border-color: #0e2a47; box-shadow: 0 0 0 3px rgba(14,42,71,0.1); outline: none; }

        .badge-subscribed { background-color: #059669; color: white; padding: 5px 10px; border-radius: 20px; font-size: 12px; }
        .badge-expired { background-color: #dc2626; color: white; padding: 5px 10px; border-radius: 20px; font-size: 12px; }
        .badge-secondary { background-color: #4a5d73; color: white; padding: 5px 10px; border-radius: 20px; font-size: 12px; }
        .grid-pager { background: #f8f9fa; padding: 15px; text-align: center; border-radius: 0 0 10px 10px; }
        .grid-pager table { margin: 0 auto; }
        .grid-pager td { padding: 5px 10px; border: none; }
        .grid-pager a { color: #0e2a47; text-decoration: none; padding: 5px 10px; border-radius: 5px; }
        .grid-pager a:hover { background: #0e2a47; color: white; }
        .grid-pager span { background: #0e2a47; color: white; padding: 5px 10px; border-radius: 5px; }
        .text-danger { color: #dc2626 !important; font-size: 12px; margin-top: 5px; display: block; }
        .validation-error { border-color: #dc2626 !important; border-width: 2px !important; }
        .btn-warning { background-color: #d97706; border-color: #d97706; color: #0f203c; }
        .btn-warning:hover { background-color: #b45309; border-color: #b45309; color: #0f203c; }
        .text-muted { font-size: 12px; margin-top: 5px; display: block; }

        .search-panel { background: #f8f9fa; border: 2px solid #d9e0e8; border-radius: 10px; padding: 20px; margin-bottom: 20px; }
        .search-panel-title { font-weight: bold; color: #0e2a47; font-size: 16px; margin-bottom: 15px; padding-bottom: 10px; border-bottom: 2px solid #d9e0e8; }

        /* ===== Tabs (same design as vehicle_management) ===== */
        .tab-bar { text-align: center; margin-bottom: 1.5rem; border-bottom: 2px solid #d9e0e8; }
        .btn-tab { background: transparent; border: none; color: #4a5d73; font-weight: bold; padding: 10px 20px; margin: 0 2px; cursor: pointer; }
        .btn-tab.active { color: #0a1f35; border-bottom: 3px solid #0e2a47; }
        .btn-tab:hover { color: #173b60; }
    </style>

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css"/>

    <div class="container mt-4" dir="rtl">
        <div class="text-center">
            <h2 class="page-title">
                <i class="fas fa-users" style="color: #0e2a47; margin-left: 10px;"></i>
                إدارة المشتركين
            </h2>
        </div>

        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

        <div class="tab-bar">
            <asp:Button ID="btnTab0" runat="server" Text="إضافة مشترك" CssClass="btn-tab active" CausesValidation="false" OnCommand="Tab_Command" CommandArgument="0" />
            <asp:Button ID="btnTab1" runat="server" Text="تعديل مشترك" CssClass="btn-tab" CausesValidation="false" OnCommand="Tab_Command" CommandArgument="1" />
            <asp:Button ID="btnTab2" runat="server" Text="بحث المشتركين" CssClass="btn-tab" CausesValidation="false" OnCommand="Tab_Command" CommandArgument="2" />
        </div>

        <asp:MultiView ID="mvTabs" runat="server" ActiveViewIndex="0">

            <%-- ============================================================ --%>
            <%-- TAB 1: ADD SUBSCRIBER (employee -> subscriber + fees)        --%>
            <%-- ============================================================ --%>
            <asp:View ID="vAddSub" runat="server">
                <div class="result-box mb-4">
                    <div class="section-header">
                        <i class="fas fa-user-plus"></i> إضافة مشترك (تحويل موظف إلى مشترك)
                    </div>

                    <div class="row g-3">
                        <div class="col-md-4">
                            <label class="form-label">فلترة حسب الوظيفة</label>
                            <asp:DropDownList ID="ddlEmpPositionFilter" runat="server" CssClass="form-control enhanced-dropdown"
                                AutoPostBack="true" OnSelectedIndexChanged="EmpFilter_Changed">
                                <asp:ListItem Text="كل الوظائف" Value=""></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">فلترة حسب المستوى الوظيفي</label>
                            <asp:DropDownList ID="ddlJobLevelFilter" runat="server" CssClass="form-control enhanced-dropdown"
                                AutoPostBack="true" OnSelectedIndexChanged="EmpFilter_Changed">
                                <asp:ListItem Text="كل المستويات" Value=""></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">بحث بالاسم</label>
                            <div class="input-group">
                                <asp:TextBox ID="txtEmpPickerSearch" runat="server" CssClass="form-control enhanced-dropdown" placeholder="بحث في الموظفين..."></asp:TextBox>
                                <asp:Button ID="btnEmpPickerSearch" runat="server" Text="بحث" CssClass="btn btn-search" OnClick="EmpFilter_Changed" />
                            </div>
                        </div>
                    </div>

                    <div class="row g-3 mt-2">
                        <div class="col-md-12">
                            <label class="form-label">اختر الموظفين <span class="text-danger">*</span></label>
                            <div class="border rounded p-2" style="max-height:280px; overflow:auto; background:#fff;">
                                <asp:CheckBoxList ID="cblEmployees" runat="server" CssClass="w-100"
                                    RepeatLayout="UnorderedList" RepeatDirection="Vertical" CellPadding="4" CellSpacing="4">
                                </asp:CheckBoxList>
                            </div>
                            <div class="mt-2 d-flex flex-wrap gap-2 align-items-center">
                                <asp:Button ID="btnSelectAllEmployees" runat="server" Text="تحديد كل النتائج" CssClass="btn btn-secondary btn-sm" OnClick="btnSelectAllEmployees_Click" />
                                <asp:Button ID="btnClearSelectedEmployees" runat="server" Text="إلغاء كل التحديد" CssClass="btn btn-secondary btn-sm" OnClick="btnClearSelectedEmployees_Click" />
                                <asp:Label ID="lblSelectedCount" runat="server" CssClass="text-muted" Text="عدد المحددين: 0"></asp:Label>
                            </div>
                            <small class="text-muted d-block mt-2">
                                <i class="fas fa-info-circle"></i>
                                التحديد يبقى محفوظاً حتى لو غيّرت الفلتر أو البحث، فيمكنك اختيار موظفين من أكثر من نتيجة ثم الحفظ مرة واحدة.
                            </small>
                        </div>
                    </div>

                    <div class="row g-3 mt-3">
                        <div class="col-md-4">
                            <label class="form-label">تاريخ البداية <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtSubStartDate" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">تاريخ النهاية <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtSubEndDate" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">قيمة الاشتراك (لكل مشترك) <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtSubFee" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <div class="row g-3 mt-3">
                        <div class="col-md-3">
                            <asp:Button ID="btnSaveSubscriber" runat="server" Text="حفظ المشتركين" CssClass="btn btn-save w-100"
                                OnClick="btnSaveSubscriber_Click" OnClientClick="return validateAddSubscriber();" />
                        </div>
                        <div class="col-md-3">
                            <asp:Button ID="btnClearSubscriberForm" runat="server" Text="مسح" CssClass="btn btn-clear w-100" OnClick="btnClearSubscriberForm_Click" />
                        </div>
                    </div>
                </div>
            </asp:View>

            <%-- ============================================================ --%>
            <%-- TAB 2: EDIT SUBSCRIBER                                       --%>
            <%-- ============================================================ --%>
            <asp:View ID="vEditSub" runat="server">
                <div class="search-panel">
                    <div class="search-panel-title"><i class="fas fa-search"></i> اختر المشترك المراد تعديله</div>
                    <div class="row g-3">
                        <div class="col-md-4">
                            <label class="form-label">اسم المشترك</label>
                            <asp:TextBox ID="txtEsName" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل اسم المشترك"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">المستوى الوظيفي</label>
                            <asp:DropDownList ID="ddlEsJobLevel" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">حالة الاشتراك</label>
                            <asp:DropDownList ID="ddlEsStatus" runat="server" CssClass="form-control enhanced-dropdown">
                                <asp:ListItem Text="الكل" Value=""></asp:ListItem>
                                <asp:ListItem Text="نشط" Value="active"></asp:ListItem>
                                <asp:ListItem Text="منتهي" Value="expired"></asp:ListItem>
                                <asp:ListItem Text="مخفي" Value="hidden"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-12 d-flex align-items-end mt-3">
                            <asp:Button ID="btnEsSearch" runat="server" Text="بحث" CssClass="btn btn-search w-100 me-2" OnClick="btnEsSearch_Click" />
                            <asp:Button ID="btnEsReset" runat="server" Text="إعادة تعيين" CssClass="btn btn-reset w-100" OnClick="btnEsReset_Click" />
                        </div>
                    </div>
                </div>

                <asp:Panel ID="pnlEsResults" runat="server" CssClass="result-box mb-4" Visible="false">
                    <div class="table-responsive">
                        <asp:GridView ID="gvEditSub" runat="server" CssClass="table table-striped table-bordered table-hover"
                            AutoGenerateColumns="false" EmptyDataText="لا توجد نتائج" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gvEditSub_PageIndexChanging" OnRowCommand="gvEditSub_RowCommand" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" />
                                <asp:BoundField DataField="name" HeaderText="اسم المشترك" />
                                <asp:BoundField DataField="job_level" HeaderText="المستوى الوظيفي" />
                                <asp:BoundField DataField="position" HeaderText="الوظيفة" />
                                <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="cost" HeaderText="قيمة الاشتراك" DataFormatString="{0:N2}" NullDisplayText="-" />
                                <asp:TemplateField HeaderText="الحالة">
                                    <ItemTemplate><span class='<%# GetSubStatusClass(Eval("sub_status")) %>'><%# Eval("sub_status") %></span></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="تعديل">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="btnEditSub" runat="server" CommandName="EditSub" CommandArgument='<%# Eval("subscriber_id") %>' CssClass="btn btn-warning btn-sm">
                                            <i class="fas fa-edit"></i> تعديل
                                        </asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <HeaderStyle CssClass="table-header" BackColor="#0e2a47" ForeColor="White" />
                            <RowStyle CssClass="table-row" />
                            <AlternatingRowStyle CssClass="table-alt-row" />
                            <PagerStyle CssClass="grid-pager" />
                        </asp:GridView>
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlEsForm" runat="server" CssClass="result-box mb-4" Visible="false">
                    <div class="section-header"><i class="fas fa-user-edit"></i> تعديل بيانات اشتراك: <asp:Label ID="lblEsName" runat="server"></asp:Label></div>
                    <div class="row g-3">
                        <div class="col-md-4">
                            <label class="form-label">تاريخ البداية <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtEsStart" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">تاريخ النهاية <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtEsEnd" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">قيمة الاشتراك <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtEsFee" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Number" step="0.01" min="0"></asp:TextBox>
                        </div>
                    </div>
                    <div class="row g-3 mt-3">
                        <div class="col-md-3"><asp:Button ID="btnEsUpdate" runat="server" Text="تحديث الاشتراك" CssClass="btn btn-save w-100" OnClick="btnEsUpdate_Click" /></div>
                        <div class="col-md-3"><asp:Button ID="btnEsCancel" runat="server" Text="إلغاء" CssClass="btn btn-clear w-100" OnClick="btnEsCancel_Click" /></div>
                    </div>
                    <asp:HiddenField ID="hdnEsId" runat="server" Value="0" />
                </asp:Panel>
            </asp:View>

            <%-- ============================================================ --%>
            <%-- TAB 3: SEARCH SUBSCRIBERS (read only)                        --%>
            <%-- ============================================================ --%>
            <asp:View ID="vSearchSub" runat="server">
                <div class="search-panel">
                    <div class="search-panel-title"><i class="fas fa-search"></i> البحث عن المشتركين</div>
                    <div class="row g-3">
                        <div class="col-md-3">
                            <label class="form-label">اسم المشترك</label>
                            <asp:TextBox ID="txtSsName" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل اسم المشترك"></asp:TextBox>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">المستوى الوظيفي</label>
                            <asp:DropDownList ID="ddlSsJobLevel" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">الوظيفة</label>
                            <asp:DropDownList ID="ddlSsPosition" runat="server" CssClass="form-control enhanced-dropdown">
                                <asp:ListItem Text="كل الوظائف" Value=""></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">حالة الاشتراك</label>
                            <asp:DropDownList ID="ddlSsStatus" runat="server" CssClass="form-control enhanced-dropdown">
                                <asp:ListItem Text="الكل" Value=""></asp:ListItem>
                                <asp:ListItem Text="نشط" Value="active"></asp:ListItem>
                                <asp:ListItem Text="منتهي" Value="expired"></asp:ListItem>
                                <asp:ListItem Text="مخفي" Value="hidden"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">التسكين</label>
                            <asp:DropDownList ID="ddlSsAssign" runat="server" CssClass="form-control enhanced-dropdown">
                                <asp:ListItem Text="الكل" Value=""></asp:ListItem>
                                <asp:ListItem Text="مسكّن على خط" Value="assigned"></asp:ListItem>
                                <asp:ListItem Text="غير مسكّن" Value="unassigned"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">من تاريخ</label>
                            <asp:TextBox ID="txtSsFrom" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">إلى تاريخ</label>
                            <asp:TextBox ID="txtSsTo" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-12 d-flex align-items-end mt-3">
                            <asp:Button ID="btnSsSearch" runat="server" Text="بحث" CssClass="btn btn-search w-100 me-2" OnClick="btnSsSearch_Click" />
                            <asp:Button ID="btnSsReset" runat="server" Text="إعادة تعيين" CssClass="btn btn-reset w-100" OnClick="btnSsReset_Click" />
                        </div>
                    </div>
                </div>

                <asp:Panel ID="pnlSsResults" runat="server" CssClass="result-box mb-4" Visible="false">
                    <h5 class="fw-bold mb-3">
                        <i class="fas fa-users" style="color:#0e2a47; margin-left:8px;"></i> نتائج المشتركين
                        <asp:Label ID="lblSsTotal" runat="server" CssClass="badge badge-secondary" style="margin-right:10px;"></asp:Label>
                    </h5>
                    <div class="table-responsive">
                        <asp:GridView ID="gvSearchSub" runat="server" CssClass="table table-striped table-bordered table-hover"
                            AutoGenerateColumns="false" EmptyDataText="لا توجد نتائج" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gvSearchSub_PageIndexChanging" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" />
                                <asp:BoundField DataField="name" HeaderText="اسم المشترك" />
                                <asp:BoundField DataField="job_level" HeaderText="المستوى الوظيفي" />
                                <asp:BoundField DataField="position" HeaderText="الوظيفة" />
                                <asp:BoundField DataField="phone" HeaderText="الهاتف" />
                                <asp:BoundField DataField="route_name" HeaderText="خط السير" />
                                <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="cost" HeaderText="قيمة الاشتراك" DataFormatString="{0:N2}" NullDisplayText="-" />
                                <asp:TemplateField HeaderText="الحالة">
                                    <ItemTemplate><span class='<%# GetSubStatusClass(Eval("sub_status")) %>'><%# Eval("sub_status") %></span></ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <HeaderStyle CssClass="table-header" BackColor="#0e2a47" ForeColor="White" />
                            <RowStyle CssClass="table-row" />
                            <AlternatingRowStyle CssClass="table-alt-row" />
                            <PagerStyle CssClass="grid-pager" />
                        </asp:GridView>
                    </div>
                </asp:Panel>
            </asp:View>

        </asp:MultiView>
    </div>

    <!-- ============ Client-Side JavaScript ============ -->
    <script type="text/javascript">
// @ts-nocheck
function getInput(id) { return document.getElementById(id); }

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

// total selected = visible checked + selected items hidden by the current filter (data-other, set by the server)
function selectedTotal(cblId, lblId) {
    var cbl = document.getElementById(cblId);
    var lbl = document.getElementById(lblId);
    var other = lbl ? parseInt(lbl.getAttribute('data-other') || '0', 10) : 0;
    var c = 0;
    if (cbl) {
        var inputs = cbl.querySelectorAll('input[type="checkbox"]');
        for (var i = 0; i < inputs.length; i++) if (inputs[i].checked) c++;
    }
    return c + other;
}
function updateCount(cblId, lblId) {
    var lbl = document.getElementById(lblId);
    if (lbl) lbl.textContent = 'عدد المحددين: ' + selectedTotal(cblId, lblId);
}

// ===== Tab 1: add subscriber =====
function validateAddSubscriber() {
    var isValid = true;

    if (selectedTotal('<%= cblEmployees.ClientID %>', '<%= lblSelectedCount.ClientID %>') === 0) {
        alert("الرجاء اختيار موظف واحد على الأقل من قائمة الموظفين");
        isValid = false;
    }

    var startDate = getInput('<%= txtSubStartDate.ClientID %>');
    if (startDate && startDate.value === "") { showError(startDate.id, 'تاريخ البداية مطلوب'); isValid = false; }
    else if (startDate) { clearError(startDate.id); }

    var endDate = getInput('<%= txtSubEndDate.ClientID %>');
    if (endDate && endDate.value === "") { showError(endDate.id, 'تاريخ النهاية مطلوب'); isValid = false; }
    else if (endDate) { clearError(endDate.id); }

    if (startDate && endDate && startDate.value !== "" && endDate.value !== "") {
        if (new Date(endDate.value) <= new Date(startDate.value)) {
            showError(endDate.id, 'تاريخ النهاية يجب أن يكون بعد تاريخ البداية'); isValid = false;
        }
    }

    var fee = getInput('<%= txtSubFee.ClientID %>');
    if (fee && (fee.value === "" || isNaN(parseFloat(fee.value)) || parseFloat(fee.value) < 0)) {
        showError(fee.id, 'قيمة الاشتراك مطلوبة ويجب ألا تكون سالبة'); isValid = false;
    } else if (fee) { clearError(fee.id); }

    return isValid;
}

document.addEventListener('DOMContentLoaded', function () {
    var cbl = document.getElementById('<%= cblEmployees.ClientID %>');
    if (cbl) {
        var upd = function () { updateCount('<%= cblEmployees.ClientID %>', '<%= lblSelectedCount.ClientID %>'); };
        cbl.addEventListener('change', upd);
        upd();
    }
});
</script>

</asp:Content>
