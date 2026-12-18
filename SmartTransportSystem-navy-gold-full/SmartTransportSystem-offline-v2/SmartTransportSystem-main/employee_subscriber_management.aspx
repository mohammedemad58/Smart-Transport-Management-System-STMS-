<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" 
    CodeBehind="employee_subscriber_management.aspx.cs" Inherits="car_WebApplication1.employee_subscriber_management" %>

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
                <i class="fas fa-route" style="color: #0e2a47; margin-left: 10px;"></i>
                التسكين على الخطوط
            </h2>
        </div>

        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

        <div class="tab-bar">
            <asp:Button ID="btnTab0" runat="server" Text="تسكين على خط" CssClass="btn-tab active" CausesValidation="false" OnCommand="Tab_Command" CommandArgument="0" />
            <asp:Button ID="btnTab1" runat="server" Text="تعديل التسكين" CssClass="btn-tab" CausesValidation="false" OnCommand="Tab_Command" CommandArgument="1" />
            <asp:Button ID="btnTab2" runat="server" Text="بحث التسكين" CssClass="btn-tab" CausesValidation="false" OnCommand="Tab_Command" CommandArgument="2" />
        </div>

        <asp:MultiView ID="mvTabs" runat="server" ActiveViewIndex="0">

            <%-- ============================================================ --%>
            <%-- TAB 4: ASSIGN SUBSCRIBERS TO ROUTE                           --%>
            <%-- ============================================================ --%>
            <asp:View ID="vAssign" runat="server">
                <div class="result-box mb-4">
                    <div class="section-header"><i class="fas fa-plus-circle"></i> تسكين المشتركين على خط سير</div>

                    <div class="row g-3">
                        <div class="col-md-4">
                            <label class="form-label">خط السير <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlAsRoute" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">فلترة حسب المستوى الوظيفي</label>
                            <asp:DropDownList ID="ddlAsJobLevel" runat="server" CssClass="form-control enhanced-dropdown"
                                AutoPostBack="true" OnSelectedIndexChanged="AsFilter_Changed"></asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">بحث بالاسم</label>
                            <div class="input-group">
                                <asp:TextBox ID="txtAsName" runat="server" CssClass="form-control enhanced-dropdown" placeholder="بحث في المشتركين..."></asp:TextBox>
                                <asp:Button ID="btnAsSearch" runat="server" Text="بحث" CssClass="btn btn-search" OnClick="AsFilter_Changed" />
                            </div>
                        </div>
                    </div>

                    <div class="row g-3 mt-2">
                        <div class="col-md-12">
                            <label class="form-label">اختر المشتركين (غير المسكّنين وساري اشتراكهم) <span class="text-danger">*</span></label>
                            <div class="border rounded p-2" style="max-height:280px; overflow:auto; background:#fff;">
                                <asp:CheckBoxList ID="cblSubscribers" runat="server" CssClass="w-100"
                                    RepeatLayout="UnorderedList" RepeatDirection="Vertical" CellPadding="4" CellSpacing="4">
                                </asp:CheckBoxList>
                            </div>
                            <div class="mt-2 d-flex flex-wrap gap-2 align-items-center">
                                <asp:Button ID="btnAsSelectAll" runat="server" Text="تحديد كل النتائج" CssClass="btn btn-secondary btn-sm" OnClick="btnAsSelectAll_Click" />
                                <asp:Button ID="btnAsClear" runat="server" Text="إلغاء كل التحديد" CssClass="btn btn-secondary btn-sm" OnClick="btnAsClear_Click" />
                                <asp:Label ID="lblAsSelectedCount" runat="server" CssClass="text-muted" Text="عدد المحددين: 0"></asp:Label>
                            </div>
                            <small class="text-muted d-block mt-2">
                                <i class="fas fa-info-circle"></i>
                                عند الوصول لعدد (4 أو 8 أو 14 أو 26) مشترك على نفس الخط سيتم تنبيهك بالانتقال لفئة سعة جديدة، والحد الأقصى للخط 26 مشترك.
                            </small>
                        </div>
                    </div>

                    <div class="row g-3 mt-3">
                        <div class="col-md-3">
                            <asp:Button ID="btnAssign" runat="server" Text="تسكين على الخط" CssClass="btn btn-save w-100"
                                OnClick="btnAssign_Click" OnClientClick="return validateAssign();" />
                        </div>
                    </div>
                </div>
            </asp:View>

            <%-- ============================================================ --%>
            <%-- TAB 5: EDIT ASSIGNMENT                                       --%>
            <%-- ============================================================ --%>
            <asp:View ID="vEditAssign" runat="server">
                <div class="search-panel">
                    <div class="search-panel-title"><i class="fas fa-search"></i> اختر التسكين المراد تعديله</div>
                    <div class="row g-3">
                        <div class="col-md-3">
                            <label class="form-label">اسم المشترك</label>
                            <asp:TextBox ID="txtEaName" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل اسم المشترك"></asp:TextBox>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">خط السير</label>
                            <asp:DropDownList ID="ddlEaRoute" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">المستوى الوظيفي</label>
                            <asp:DropDownList ID="ddlEaJobLevel" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">حالة الاشتراك</label>
                            <asp:DropDownList ID="ddlEaStatus" runat="server" CssClass="form-control enhanced-dropdown">
                                <asp:ListItem Text="الكل" Value=""></asp:ListItem>
                                <asp:ListItem Text="نشط" Value="active"></asp:ListItem>
                                <asp:ListItem Text="منتهي" Value="expired"></asp:ListItem>
                                <asp:ListItem Text="مخفي" Value="hidden"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-12 d-flex align-items-end mt-3">
                            <asp:Button ID="btnEaSearch" runat="server" Text="بحث" CssClass="btn btn-search w-100 me-2" OnClick="btnEaSearch_Click" />
                            <asp:Button ID="btnEaReset" runat="server" Text="إعادة تعيين" CssClass="btn btn-reset w-100" OnClick="btnEaReset_Click" />
                        </div>
                    </div>
                </div>

                <asp:Panel ID="pnlEaResults" runat="server" CssClass="result-box mb-4" Visible="false">
                    <div class="table-responsive">
                        <asp:GridView ID="gvEditAsg" runat="server" CssClass="table table-striped table-bordered table-hover"
                            AutoGenerateColumns="false" EmptyDataText="لا توجد نتائج" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gvEditAsg_PageIndexChanging" OnRowCommand="gvEditAsg_RowCommand" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" />
                                <asp:BoundField DataField="name" HeaderText="اسم المشترك" />
                                <asp:BoundField DataField="job_level" HeaderText="المستوى الوظيفي" />
                                <asp:BoundField DataField="route_name" HeaderText="خط السير الحالي" />
                                <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:TemplateField HeaderText="الحالة">
                                    <ItemTemplate><span class='<%# GetSubStatusClass(Eval("sub_status")) %>'><%# Eval("sub_status") %></span></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="تعديل">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="btnEditAsg" runat="server" CommandName="EditAsg" CommandArgument='<%# Eval("subscriber_id") %>' CssClass="btn btn-warning btn-sm">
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

                <asp:Panel ID="pnlEaForm" runat="server" CssClass="result-box mb-4" Visible="false">
                    <div class="section-header"><i class="fas fa-edit"></i> تعديل تسكين: <asp:Label ID="lblEaName" runat="server"></asp:Label></div>
                    <div class="row g-3">
                        <div class="col-md-6">
                            <label class="form-label">الخط الحالي</label>
                            <div><asp:Label ID="lblEaCurrentRoute" runat="server" CssClass="fw-bold"></asp:Label></div>
                        </div>
                        <div class="col-md-6">
                            <label class="form-label">الخط الجديد</label>
                            <asp:DropDownList ID="ddlEaNewRoute" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                    </div>
                    <div class="row g-3 mt-3">
                        <div class="col-md-3"><asp:Button ID="btnEaUpdate" runat="server" Text="تحديث التسكين" CssClass="btn btn-save w-100" OnClick="btnEaUpdate_Click" /></div>
                        <div class="col-md-3"><asp:Button ID="btnEaCancel" runat="server" Text="إلغاء" CssClass="btn btn-clear w-100" OnClick="btnEaCancel_Click" /></div>
                    </div>
                    <asp:HiddenField ID="hdnEaId" runat="server" Value="0" />
                    <asp:HiddenField ID="hdnEaOldRoute" runat="server" Value="0" />
                    <asp:HiddenField ID="hdnEaActive" runat="server" Value="0" />
                </asp:Panel>
            </asp:View>

            <%-- ============================================================ --%>
            <%-- TAB 6: SEARCH ASSIGNMENTS (read only)                        --%>
            <%-- ============================================================ --%>
            <asp:View ID="vSearchAssign" runat="server">
                <div class="search-panel">
                    <div class="search-panel-title"><i class="fas fa-search-location"></i> البحث في التسكين</div>
                    <div class="row g-3">
                        <div class="col-md-3">
                            <label class="form-label">اسم المشترك</label>
                            <asp:TextBox ID="txtSaName" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل اسم المشترك"></asp:TextBox>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">خط السير</label>
                            <asp:DropDownList ID="ddlSaRoute" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                        <div class="col-md-2">
                            <label class="form-label">المستوى الوظيفي</label>
                            <asp:DropDownList ID="ddlSaJobLevel" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                        </div>
                        <div class="col-md-2">
                            <label class="form-label">حالة الاشتراك</label>
                            <asp:DropDownList ID="ddlSaStatus" runat="server" CssClass="form-control enhanced-dropdown">
                                <asp:ListItem Text="الكل" Value=""></asp:ListItem>
                                <asp:ListItem Text="نشط" Value="active"></asp:ListItem>
                                <asp:ListItem Text="منتهي" Value="expired"></asp:ListItem>
                                <asp:ListItem Text="مخفي" Value="hidden"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-2">
                            <label class="form-label">التسكين</label>
                            <asp:DropDownList ID="ddlSaState" runat="server" CssClass="form-control enhanced-dropdown">
                                <asp:ListItem Text="الكل" Value=""></asp:ListItem>
                                <asp:ListItem Text="مسكّن على خط" Value="assigned"></asp:ListItem>
                                <asp:ListItem Text="غير مسكّن" Value="unassigned"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-12 d-flex align-items-end mt-3">
                            <asp:Button ID="btnSaSearch" runat="server" Text="بحث" CssClass="btn btn-search w-100 me-2" OnClick="btnSaSearch_Click" />
                            <asp:Button ID="btnSaReset" runat="server" Text="إعادة تعيين" CssClass="btn btn-reset w-100" OnClick="btnSaReset_Click" />
                        </div>
                    </div>
                </div>

                <asp:Panel ID="pnlSaResults" runat="server" CssClass="result-box mb-4" Visible="false">
                    <div class="table-responsive">
                        <asp:GridView ID="gvSearchAsg" runat="server" CssClass="table table-striped table-bordered table-hover"
                            AutoGenerateColumns="false" EmptyDataText="لا توجد نتائج" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gvSearchAsg_PageIndexChanging" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" />
                                <asp:BoundField DataField="name" HeaderText="اسم المشترك" />
                                <asp:BoundField DataField="job_level" HeaderText="المستوى الوظيفي" />
                                <asp:BoundField DataField="position" HeaderText="الوظيفة" />
                                <asp:BoundField DataField="route_name" HeaderText="خط السير" />
                                <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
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

        <!-- Capacity-threshold confirmation flag (used by tabs 4 and 5) -->
        <asp:HiddenField ID="hdnCrossedThreshold" runat="server" Value="false" />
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

// ===== Tab 4: assign to route =====
function validateAssign() {
    var isValid = true;
    var route = getInput('<%= ddlAsRoute.ClientID %>');
    if (route && route.value === "0") { showError(route.id, 'الرجاء اختيار خط السير'); isValid = false; }
    else if (route) { clearError(route.id); }

    if (selectedTotal('<%= cblSubscribers.ClientID %>', '<%= lblAsSelectedCount.ClientID %>') === 0) {
        alert("الرجاء اختيار مشترك واحد على الأقل");
        isValid = false;
    }
    return isValid;
}

document.addEventListener('DOMContentLoaded', function () {
    var cbl = document.getElementById('<%= cblSubscribers.ClientID %>');
    if (cbl) {
        var upd = function () { updateCount('<%= cblSubscribers.ClientID %>', '<%= lblAsSelectedCount.ClientID %>'); };
        cbl.addEventListener('change', upd);
        upd();
    }
});
    </script>

</asp:Content>
