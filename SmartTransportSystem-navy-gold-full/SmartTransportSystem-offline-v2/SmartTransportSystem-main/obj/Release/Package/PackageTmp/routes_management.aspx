<%@ Page Language="C#" AutoEventWireup="true"
    CodeBehind="routes_management.aspx.cs"
    Inherits="car_WebApplication1.RoutesManagement"
    MasterPageFile="~/Site.master"
    Title="تسكين السيارة/الخط" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

<style>
    /* ---------- tabs (same design as vehicle_management) ---------- */
    .btn-tab { background: transparent; border: none; color: #4a5d73; font-weight: bold; padding: 10px 20px; margin: 0 2px; cursor: pointer; }
    .btn-tab.active { color: #0a1f35; border-bottom: 3px solid #0e2a47; }
    .btn-tab:hover { color: #173b60; }

    .main-box .box-head { background: linear-gradient(90deg, #0a1f35, #0e2a47); color: #fff; font-weight: bold; font-size: 18px; padding: 12px 22px; margin: -30px -30px 20px; border-radius: 12px 12px 0 0; }
    .info-card { background: #fff; border-radius: 10px; padding: 15px; margin-bottom: 20px; box-shadow: 0 2px 4px rgba(15,32,60,.1); }

    .page-title { font-weight: bold; color: #0f203c; text-align: center; margin-bottom: 30px; font-size: 32px; }
    .main-box { border: 2px solid #0f203c; border-radius: 14px; padding: 30px; background-color: #fff; margin-bottom: 20px; }
    .section-header { background: linear-gradient(90deg, #0e2a47, #ffffff); padding: 12px 18px; border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #0f203c; overflow: auto; font-size: 18px; }
    .form-label { font-weight: bold; font-size: 15px; margin-bottom: 6px; }
    .required-field::after { content: " *"; color: #0e2a47; font-weight: bold; }

    .btn-save { background-color: #0a1f35; border-color: #0e2a47; color: white; font-weight: bold; height: 52px; width: 100%; font-size: 17px; border: none; border-radius: 6px; cursor: pointer; }
    .btn-save:hover { background-color: #071628; }
    .btn-clear { background-color: #4a5d73; color: #fff; font-weight: bold; height: 52px; width: 100%; font-size: 17px; border: none; border-radius: 6px; cursor: pointer; }
    .btn-clear:hover { background-color: #3b4b5e; }

    .btn-edit-route { background-color: #d97706; color: #0f203c; border: none; padding: 6px 12px; border-radius: 5px; font-size: 13px; cursor: pointer; text-decoration: none; display: inline-block; }
    .btn-edit-route:hover { background-color: #b45309; color: #0f203c; }
    .btn-delete-route { background-color: #dc2626; color: white; border: none; padding: 6px 12px; border-radius: 5px; font-size: 13px; cursor: pointer; text-decoration: none; display: inline-block; }
    .btn-delete-route:hover { background-color: #b91c1c; color: white; }

    .route-item { background: #f8f9fa; border-right: 4px solid #0a1f35; padding: 12px 18px; margin-bottom: 10px; border-radius: 5px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; }
    .route-item:hover { background: #eef2f7; }
    .route-info { flex: 1; }
    .route-name { font-weight: bold; color: #0a1f35; font-size: 18px; }
    .route-stats { margin-top: 8px; display: flex; gap: 12px; flex-wrap: wrap; }
    .stat-badge { background-color: #eaf6fc; padding: 3px 10px; border-radius: 12px; font-size: 12px; color: #1a558f; }
    .route-actions { margin-right: 10px; white-space: nowrap; }

    .form-control { font-size: 15px; padding: 10px 14px; height: 42px; }
    select.form-control { height: 42px; padding: 8px 12px; }
    input[readonly].form-control { background-color: #f1f4f8; }

    .alert { font-size: 16px; padding: 15px 20px; }
    .badge-secondary { background-color: #4a5d73; color: white; padding: 5px 10px; border-radius: 20px; font-size: 12px; }

    .car-info-box { background: #f8f9fa; border: 1px solid #d9e0e8; border-radius: 8px; padding: 15px; margin-top: 15px; }
    .car-info-title { font-weight: bold; color: #0a1f35; margin-bottom: 10px; }
    .edit-banner { background: #fffbeb; color: #b45309; border: 1px solid #fde68a; border-radius: 6px; padding: 10px 15px; margin-bottom: 15px; font-weight: bold; }

    .filter-box { background: #f8f9fa; border: 1px solid #d9e0e8; border-radius: 8px; padding: 15px; margin-bottom: 15px; }
    .filter-box .form-label { color: #0a1f35; }
    .filter-buttons { display: flex; gap: 8px; margin-top: 12px; }
    .btn-search { background-color: #0a1f35; color: #fff; font-weight: bold; border: none; border-radius: 6px; height: 40px; padding: 0 22px; cursor: pointer; }
    .btn-search:hover { background-color: #071628; }
    .btn-search-reset { background-color: #4a5d73; color: #fff; font-weight: bold; border: none; border-radius: 6px; height: 40px; padding: 0 18px; cursor: pointer; }
    .btn-search-reset:hover { background-color: #3b4b5e; }

    .pager-bar { display: flex; justify-content: center; align-items: center; gap: 6px; flex-wrap: wrap; margin-top: 15px; }
    .pager-bar a { display: inline-block; min-width: 38px; text-align: center; padding: 7px 12px; border: 1px solid #cfd8e3; border-radius: 6px; background: #fff; color: #0a1f35; text-decoration: none; font-weight: bold; font-size: 14px; }
    .pager-bar a:hover { background: #f1f4f8; }
    .pager-bar a.pager-active { background: #0a1f35; color: #fff; border-color: #0a1f35; cursor: default; }
    .pager-bar a.aspNetDisabled, .pager-bar a.pager-disabled { color: #adb5bd; background: #f8f9fa; cursor: not-allowed; pointer-events: none; }
    .pager-info { text-align: center; color: #4a5d73; font-size: 13px; margin-top: 8px; }

    .select2-container { direction: rtl; text-align: right; }
    .select2-container--default .select2-selection--single { height: 42px; border: 1px solid #cfd8e3; border-radius: 6px; }
    .select2-container--default .select2-selection--single .select2-selection__rendered { line-height: 40px; padding-right: 14px; padding-left: 28px; font-size: 15px; }
    .select2-container--default .select2-selection--single .select2-selection__arrow { height: 40px; right: auto; left: 6px; }
    .select2-container--default .select2-selection--single .select2-selection__clear { float: left; margin-left: 10px; }
    .select2-dropdown { direction: rtl; text-align: right; }
    .select2-search--dropdown .select2-search__field { direction: rtl; }

    @media (max-width: 768px) {
        .page-title { font-size: 24px; }
        .main-box { padding: 15px !important; }
        .route-item { flex-direction: column; align-items: flex-start; }
        .route-actions { margin-top: 10px; margin-right: 0; }
        .btn-save, .btn-clear { height: 46px !important; font-size: 15px !important; }
        .section-header { font-size: 15px !important; padding: 10px 14px !important; }
    }
</style>

<link rel="stylesheet" href="vendor/fontawesome/css/all.min.css" />
<link rel="stylesheet" href="vendor/select2/css/select2.min.css" />

<div class="container mt-4" dir="rtl">
    <div class="text-center mb-4">
        <h2 class="page-title">تسكين السيارة/الخط</h2>
    </div>

    <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
    <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

    <%-- tabs: entry / view / edit --%>
    <div class="text-center mb-4" style="border-bottom: 2px solid #d9e0e8;">
        <asp:Button ID="btnTabEntry" runat="server" Text="إدخال تسكين جديد" CssClass="btn-tab active" OnClick="BtnTabEntry_Click" CausesValidation="false" />
        <asp:Button ID="btnTabView" runat="server" Text="عرض التسكينات" CssClass="btn-tab" OnClick="BtnTabView_Click" CausesValidation="false" />
        <asp:Button ID="btnTabEdit" runat="server" Text="تعديل / حذف تسكين" CssClass="btn-tab" OnClick="BtnTabEdit_Click" CausesValidation="false" />
    </div>

    <%-- Shared form used by BOTH "إدخال" and "تعديل" --%>
    <asp:Panel ID="pnlForm" runat="server" Visible="false">
        <div class="main-box">
            <div class="box-head"><i class="fas fa-plus-circle"></i> <asp:Label ID="lblFormTitle" runat="server" Text="تسكين سيارة على خط"></asp:Label></div>

            <asp:Panel ID="pnlEditMode" runat="server" Visible="false" CssClass="edit-banner">
                <i class="fas fa-edit"></i> أنت الآن في وضع تعديل تسكين موجود — اضغط "مسح الحقول" للخروج من وضع التعديل
            </asp:Panel>

            <div class="row g-3">
                <div class="col-md-12">
                    <label class="form-label required-field">الخط</label>
                    <asp:DropDownList ID="ddlRoute" runat="server" CssClass="form-control"></asp:DropDownList>
                </div>

                <div class="col-md-6">
                    <label class="form-label required-field">السيارة</label>
                    <asp:DropDownList ID="ddlCar" runat="server" CssClass="form-control"></asp:DropDownList>
                    <small class="text-muted">تظهر فقط السيارات غير الموجودة في مأمورية حالياً</small>
                </div>

                <div class="col-md-6">
                    <label class="form-label required-field">السائق</label>
                    <asp:DropDownList ID="ddlDriver" runat="server" CssClass="form-control"></asp:DropDownList>
                    <small class="text-muted">يظهر فقط السائقون غير الموجودين في مأمورية أو مسكّنين حالياً</small>
                </div>
            </div>

            <div class="car-info-box" id="carInfoBox" style="display:none;">
                <div class="car-info-title"><i class="fas fa-car"></i> بيانات السيارة</div>
                <div class="row g-3">
                    <div class="col-md-3"><label class="form-label">الموديل</label><input type="text" id="infoModel" class="form-control" readonly="readonly" /></div>
                    <div class="col-md-3"><label class="form-label">هيكل السيارة</label><input type="text" id="infoBody" class="form-control" readonly="readonly" /></div>
                    <div class="col-md-3"><label class="form-label">سنة الصنع</label><input type="text" id="infoYear" class="form-control" readonly="readonly" /></div>
                    <div class="col-md-3"><label class="form-label">عدد الركاب</label><input type="text" id="infoPassengers" class="form-control" readonly="readonly" /></div>
                </div>
            </div>

            <div class="row mt-4">
                <div class="col-md-6">
                    <asp:Button ID="btnSaveRoute" runat="server" Text="حفظ التسكين" CssClass="btn btn-save" OnClick="BtnSaveRoute_Click" />
                </div>
                <div class="col-md-6">
                    <asp:Button ID="btnClearRoute" runat="server" Text="مسح الحقول" CssClass="btn btn-clear" OnClick="BtnClearRoute_Click" CausesValidation="false" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <%-- list header + filters (view and edit tabs) --%>
    <asp:Panel ID="pnlFilterBar" runat="server" Visible="false">
        <div class="info-card">
            <div class="section-header">
                <i class="fas fa-list"></i> جميع التسكينات
                <span class="badge badge-secondary"><asp:Label ID="lblTotalCount" runat="server" Text="0"></asp:Label></span>
            </div>

            <div class="filter-box">
                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label"><i class="fas fa-route"></i> بحث بالخط</label>
                        <asp:DropDownList ID="ddlFilterRoute" runat="server" CssClass="form-control"></asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label"><i class="fas fa-car"></i> بحث بالسيارة</label>
                        <asp:DropDownList ID="ddlFilterCar" runat="server" CssClass="form-control"></asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label"><i class="fas fa-user"></i> بحث بالسائق</label>
                        <asp:DropDownList ID="ddlFilterDriver" runat="server" CssClass="form-control"></asp:DropDownList>
                    </div>
                </div>
                <div class="filter-buttons">
                    <asp:Button ID="btnSearch" runat="server" Text="بحث" CssClass="btn-search" CausesValidation="false" OnClick="BtnSearch_Click" />
                    <asp:Button ID="btnResetSearch" runat="server" Text="مسح الفلاتر" CssClass="btn-search-reset" CausesValidation="false" OnClick="BtnResetSearch_Click" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <asp:MultiView ID="MainMultiView" runat="server" ActiveViewIndex="0">

        <%-- ENTRY: the shared form above is shown --%>
        <asp:View ID="viewEntry" runat="server"></asp:View>

        <%-- VIEW: read only list --%>
        <asp:View ID="viewView" runat="server">
            <asp:Repeater ID="rptViewRoutes" runat="server">
                <ItemTemplate>
                    <div class="route-item">
                        <div class="route-info">
                            <div class="route-name">
                                <i class="fas fa-route"></i> <%# Server.HtmlEncode(Convert.ToString(Eval("route_name"))) %>
                            </div>
                            <div class="route-stats">
                                <span class="stat-badge">
                                    <i class="fas fa-map-marker-alt"></i>
                                    <%# Server.HtmlEncode(Convert.ToString(Eval("start_loc"))) %>
                                    <i class="fas fa-arrow-left"></i>
                                    <%# Server.HtmlEncode(Convert.ToString(Eval("end_loc"))) %>
                                </span>
                                <span class="stat-badge">
                                    <i class="fas fa-car"></i>
                                    السيارة: <%# Server.HtmlEncode(Convert.ToString(Eval("car_display"))) %>
                                </span>
                                <span class="stat-badge">
                                    <i class="fas fa-user"></i>
                                    السائق: <%# Server.HtmlEncode(Convert.ToString(Eval("driver_display"))) %>
                                </span>
                            </div>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </asp:View>

        <%-- EDIT: list with edit / delete buttons --%>
        <asp:View ID="viewEdit" runat="server">
            <asp:Repeater ID="rptEditRoutes" runat="server" OnItemCommand="rptAllRoutes_ItemCommand">
                <ItemTemplate>
                    <div class="route-item">
                        <div class="route-info">
                            <div class="route-name">
                                <i class="fas fa-route"></i> <%# Server.HtmlEncode(Convert.ToString(Eval("route_name"))) %>
                            </div>
                            <div class="route-stats">
                                <span class="stat-badge">
                                    <i class="fas fa-map-marker-alt"></i>
                                    <%# Server.HtmlEncode(Convert.ToString(Eval("start_loc"))) %>
                                    <i class="fas fa-arrow-left"></i>
                                    <%# Server.HtmlEncode(Convert.ToString(Eval("end_loc"))) %>
                                </span>
                                <span class="stat-badge">
                                    <i class="fas fa-car"></i>
                                    السيارة: <%# Server.HtmlEncode(Convert.ToString(Eval("car_display"))) %>
                                </span>
                                <span class="stat-badge">
                                    <i class="fas fa-user"></i>
                                    السائق: <%# Server.HtmlEncode(Convert.ToString(Eval("driver_display"))) %>
                                </span>
                            </div>
                        </div>
                        <div class="route-actions">
                            <asp:LinkButton ID="btnEditRoute" runat="server"
                                CommandName="EditPlacement"
                                CommandArgument='<%# Eval("placement_id") %>'
                                CssClass="btn-edit-route"
                                CausesValidation="false">
                                <i class="fas fa-edit"></i> تعديل
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnDeleteRoute" runat="server"
                                CommandName="DeletePlacement"
                                CommandArgument='<%# Eval("placement_id") %>'
                                CssClass="btn-delete-route"
                                CausesValidation="false"
                                OnClientClick="return confirm('هل أنت متأكد من حذف هذا التسكين؟');">
                                <i class="fas fa-trash"></i> حذف
                            </asp:LinkButton>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </asp:View>
    </asp:MultiView>

    <%-- empty message + pager (view and edit tabs) --%>
    <asp:Panel ID="pnlListFooter" runat="server" Visible="false">
        <asp:Label ID="lblNoRoutes" runat="server"
            Text="لا توجد تسكينات"
            CssClass="text-center d-block p-3 text-muted"
            Visible="false">
        </asp:Label>

        <asp:Panel ID="pnlPager" runat="server" Visible="false">
            <div class="pager-bar">
                <asp:LinkButton ID="btnNextPage" runat="server" CausesValidation="false" OnClick="BtnNextPage_Click">
                    <i class="fas fa-chevron-right"></i> التالي
                </asp:LinkButton>

                <asp:Repeater ID="rptPager" runat="server" OnItemCommand="rptPager_ItemCommand">
                    <ItemTemplate>
                        <asp:LinkButton ID="btnPageNum" runat="server"
                            CommandName="GoPage"
                            CommandArgument='<%# Eval("PageIndex") %>'
                            CssClass='<%# Eval("Css") %>'
                            CausesValidation="false"><%# Eval("Label") %></asp:LinkButton>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:LinkButton ID="btnPrevPage" runat="server" CausesValidation="false" OnClick="BtnPrevPage_Click">
                    السابق <i class="fas fa-chevron-left"></i>
                </asp:LinkButton>
            </div>
            <div class="pager-info">
                <asp:Label ID="lblPagerInfo" runat="server"></asp:Label>
            </div>
        </asp:Panel>
    </asp:Panel>
</div>

<script src="vendor/jquery/jquery-3.6.0.min.js"></script>
<script src="vendor/select2/js/select2.min.js"></script>
<script type="text/javascript">
    // @ts-nocheck

// so it works with any master-page prefix (ctl00_MainContent_...).
(function () {
    var $j = window.jQuery.noConflict(true);

    var select2Arabic = {
        noResults: function () { return 'لا توجد نتائج'; },
        searching: function () { return 'جاري البحث...'; }
    };

    function ctl(idEnd) {
        return $j('[id$="' + idEnd + '"]').filter('select, input, a, button');
    }

    function setValue(id, value) {
        var el = document.getElementById(id);
        if (el) el.value = value || '';
    }

    // window.carsData is written by the server AFTER this script runs,
    // so it is read here at call time (not when the page loads).
    function updateCarInfo() {
        var cars = window.carsData || [];
        var box = document.getElementById('carInfoBox');
        var id = ctl('ddlCar').val();
        if (!box) return;
        if (!id) { box.style.display = 'none'; return; }

        var car = null;
        for (var i = 0; i < cars.length; i++) {
            if (String(cars[i].id) === String(id)) { car = cars[i]; break; }
        }
        if (!car) { box.style.display = 'none'; return; }

        setValue('infoModel', car.model);
        setValue('infoBody', car.body);
        setValue('infoYear', car.year);
        setValue('infoPassengers', car.passengers);
        box.style.display = 'block';
    }

    $j(function () {
        ctl('ddlRoute').select2({ dir: 'rtl', width: '100%', language: select2Arabic, placeholder: '-- اختر الخط --' });
        ctl('ddlCar').select2({ dir: 'rtl', width: '100%', language: select2Arabic, placeholder: '-- اختر السيارة --' });
        ctl('ddlDriver').select2({ dir: 'rtl', width: '100%', language: select2Arabic, placeholder: '-- اختر السائق --' });

        ctl('ddlCar').on('change', updateCarInfo);
        updateCarInfo();

        var filters = ['ddlFilterRoute', 'ddlFilterCar', 'ddlFilterDriver'];
        for (var i = 0; i < filters.length; i++) {
            ctl(filters[i]).select2({ dir: 'rtl', width: '100%', language: select2Arabic });
            ctl(filters[i]).on('change', function () {
                document.getElementById(ctl('btnSearch').attr('id')).click();
            });
        }
    });
})();
</script>

</asp:Content>
