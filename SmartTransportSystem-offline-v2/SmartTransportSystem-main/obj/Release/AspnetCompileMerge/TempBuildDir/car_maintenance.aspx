<%@ Page Language="C#" AutoEventWireup="true"
    MasterPageFile="~/Site.master"
    CodeBehind="car_maintenance.aspx.cs"
    Inherits="car_WebApplication1.car_maintenance" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css" />

    <style>
        .page-title { font-weight: bold; color: #000; text-align: center; margin-bottom: 30px; }
        .main-box { border: 2px solid #000; border-radius: 14px; padding: 25px; background: #fff; margin-bottom: 20px; }
        .section-header { background: linear-gradient(90deg, #ce1126, #fff); padding: 10px 15px; border-radius: 8px; margin: 18px 0 15px; font-weight: bold; color: #000; overflow: auto; }
        .form-label { font-weight: bold; }
        .btn-tab { background: transparent; border: none; color: #495057; font-weight: bold; padding: 10px 20px; margin: 0 2px; cursor: pointer; }
        .btn-tab.active { color: #a50d25; border-bottom: 3px solid #c8102e; }
        .btn-tab:hover { color: #a50d25; }
        .btn-main { background: #a50d25; border-color: #c8102e; color: #fff; font-weight: bold; height: 48px; width: 100%; }
        .btn-main:hover { background: #8a0b1f; color: #fff; }
        .btn-gray { background: #6c757d; color: #fff; font-weight: bold; height: 48px; width: 100%; }
        .btn-gray:hover { background: #5a6268; color: #fff; }
        .btn-overhaul { background: #ff9800; border-color: #ff9800; color: #fff; font-weight: bold; height: 45px; }
        .btn-overhaul:hover { background: #e68900; color: #fff; }
        .btn-sm-act { padding: 5px 10px; font-size: 12px; margin: 0 2px; border-radius: 4px; border: none; color: #fff; cursor: pointer; text-decoration: none; display: inline-block; }
        .btn-edit { background: #17a2b8; } .btn-edit:hover { background: #138496; color: #fff; }
        .btn-del { background: #dc3545; } .btn-del:hover { background: #c82333; color: #fff; }
        .btn-pick { background: #17a2b8; }
        .btn-toggle { background: #17a2b8; color: #fff; font-weight: bold; border: none; border-radius: 6px; padding: 8px 14px; cursor: pointer; }
        .btn-toggle:hover { background: #138496; color: #fff; }
        .car-info-card { background: #808080; color: #fff; border-radius: 10px; padding: 15px; margin-bottom: 15px; text-align: center; }
        .car-info-card .big { font-size: 24px; font-weight: bold; }
        .chassis-ltr { direction: ltr; text-align: left; font-weight: bold; letter-spacing: 1px; }
        .chassis-locked { background: #e9ecef !important; cursor: not-allowed; }
        .current-odometer { background: #e8f5e9; border: 2px solid #28a745; border-radius: 10px; padding: 12px; margin-bottom: 15px; text-align: center; color: #28a745; font-weight: bold; font-size: 20px; }
        .parts-box { border: 1px solid #dee2e6; border-radius: 8px; padding: 12px; background: #f8f9fa; max-height: 220px; overflow-y: auto; }
        .parts-box table { width: 100%; }
        .parts-box td { padding: 3px 8px; }
        .parts-box label { margin: 0 6px; }
        .grid-view { width: 100%; border-collapse: collapse; background: #fff; border-radius: 10px; overflow: hidden; box-shadow: 0 0 20px rgba(0,0,0,.1); }
        .grid-view th { background: #a50d25; color: #fff; font-weight: bold; padding: 12px; text-align: center; }
        .grid-view td { padding: 10px; border-bottom: 1px solid #dee2e6; text-align: center; vertical-align: middle; }
        .grid-view tr:hover { background: #f5f5f5; }
        .grid-view .km-col { font-weight: bold; color: #28a745; }
        .grid-view .cost-col { font-weight: bold; color: #a50d25; }
        .grid-view .notes-col { max-width: 220px; text-align: right; font-size: 13px; color: #666; }
        .pagination-ys { background: #f8f9fa; padding: 10px; text-align: center; }
        .pagination-ys a, .pagination-ys span { display: inline-block; padding: 5px 10px; margin: 0 2px; border: 1px solid #dee2e6; border-radius: 4px; text-decoration: none; color: #a50d25; font-weight: bold; }
        .pagination-ys a:hover { background: #a50d25; color: #fff; }
        .pagination-ys span { background: #a50d25; color: #fff; }
        .statistics-card { background: #f8f9fa; border-radius: 10px; padding: 12px; text-align: center; box-shadow: 0 2px 4px rgba(0,0,0,.1); margin-bottom: 12px; }
        .statistics-value { font-size: 24px; font-weight: bold; color: #c8102e; }
        .overhaul-card { background: linear-gradient(135deg, #fff8e1, #ffe0b2); border: 2px solid #ff9800; border-radius: 10px; padding: 18px; margin-bottom: 18px; }
        .overhaul-status { padding: 10px; border-radius: 8px; font-weight: bold; text-align: center; margin-bottom: 15px; }
        .edit-card { border: 2px solid #17a2b8; border-radius: 12px; padding: 18px; background: #f4fbfc; margin-bottom: 20px; }
        .view-alert { background: #e8f5e9; border: 2px solid #28a745; border-radius: 12px; padding: 18px; margin-bottom: 18px; }
        .view-alert h4 { color: #28a745; font-weight: bold; margin: 0 0 6px 0; }
        .view-alert p { margin: 0; color: #495057; font-size: 14px; }
        .view-car { background: #e3f2fd; border: 2px solid #0d6efd; border-radius: 12px; padding: 18px; margin-bottom: 18px; color: #0d6efd; font-weight: bold; text-align: center; }
        .view-car .big { font-size: 22px; }
        .grid-search-box { background: #fff; border: 1px solid #dee2e6; border-radius: 8px; padding: 8px; margin-bottom: 10px; display: flex; gap: 6px; align-items: center; }
        .grid-search-box input { flex: 1; height: 38px; }

        .alert-card { border: 2px solid #ffc107; border-radius: 10px; padding: 15px; margin-bottom: 20px; background: #fff3cd; }
        .alert-header { color: #856404; font-weight: bold; font-size: 18px; margin-bottom: 10px; }
        .alert-item { background: #fff; border-right: 4px solid #dc3545; padding: 15px; margin-bottom: 15px; border-radius: 5px; }
        .alert-item-warning { border-right-color: #ffc107; background: #fffbf0; }
        .alert-item-success { border-right-color: #28a745; background: #f0fff4; }
        .badge-danger { background: #dc3545; color: #fff; padding: 5px 10px; border-radius: 5px; font-size: 12px; }
        .badge-warning { background: #ffc107; color: #212529; padding: 5px 10px; border-radius: 5px; font-size: 12px; }
        .badge-success { background: #28a745; color: #fff; padding: 5px 10px; border-radius: 5px; font-size: 12px; }
        .alert-message-text { background: #fff3cd; border-radius: 5px; padding: 8px 12px; color: #856404; font-weight: bold; margin: 5px 0; }
    </style>

    <div class="container mt-4" dir="rtl">
        <h2 class="page-title">الصيانة</h2>

        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

        <div class="text-center mb-4" style="border-bottom: 2px solid #dee2e6;">
            <asp:Button ID="btnTabEntry" runat="server" Text="إدخال صيانة" CssClass="btn-tab active" OnClick="BtnTabEntry_Click" CausesValidation="false" />
            <asp:Button ID="btnTabView" runat="server" Text="عرض الصيانة" CssClass="btn-tab" OnClick="BtnTabView_Click" CausesValidation="false" />
            <asp:Button ID="btnTabEdit" runat="server" Text="تعديل الصيانة" CssClass="btn-tab" OnClick="BtnTabEdit_Click" CausesValidation="false" />
        </div>

        <asp:MultiView ID="MainMultiView" runat="server" ActiveViewIndex="0">

            <%-- ================= ENTRY ================= --%>
            <asp:View ID="viewEntry" runat="server">
                <div class="main-box">
                    <div style="text-align:left; margin-bottom:10px;">
                        <asp:Button ID="btnToggleCarList" runat="server" Text="عرض قائمة السيارات" CssClass="btn btn-toggle"
                            OnClick="BtnToggleCarList_Click" CausesValidation="false" />
                    </div>

                    <asp:Panel ID="pnlEntryCarList" runat="server" Visible="false">
                        <div class="section-header"><i class="fas fa-list"></i> أرقام الشاسيه المسجلة</div>

                        <div class="grid-search-box">
                            <asp:TextBox ID="txtEntryCarListFind" runat="server" CssClass="form-control" placeholder="بحث في القائمة (رقم شاسيه / رقم سيارة)"></asp:TextBox>
                            <asp:Button ID="btnEntryCarListSearch" runat="server" Text="بحث" CssClass="btn-toggle"
                                OnClick="BtnEntryCarListSearch_Click" CausesValidation="false" />
                        </div>

                        <asp:GridView ID="gvEntryChassis" runat="server" CssClass="grid-view" AutoGenerateColumns="False"
                            AllowPaging="True" PageSize="6" DataKeyNames="v_id" GridLines="None"
                            EmptyDataText="لا توجد سيارات" OnPageIndexChanging="GvEntryChassis_PageIndexChanging" OnRowCommand="GvEntryChassis_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="chassis" HeaderText="رقم الشاسيه" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#a50d25" />
                                <asp:BoundField DataField="car_display" HeaderText="رقم السيارة" />
                                <asp:TemplateField HeaderText="اختيار">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server" CssClass="btn-sm-act btn-pick" CommandName="SelectCar" CommandArgument='<%# Eval("v_id") %>' CausesValidation="false"><i class="fas fa-hand-pointer"></i> اختيار</asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                        </asp:GridView>
                    </asp:Panel>

                    <asp:Panel ID="pnlEntryForm" runat="server" Visible="false">
                        <div class="section-header"><i class="fas fa-car"></i> السيارة المختارة</div>
                        <div class="car-info-card">
                            <div class="big">رقم السيارة: <asp:Label ID="lblEntryCar" runat="server"></asp:Label></div>
                            <div style="direction:ltr; letter-spacing:1px;">رقم الشاسيه: <asp:Label ID="lblEntryChassis" runat="server"></asp:Label></div>
                        </div>
                        <div class="current-odometer">قراءة العداد الحالية (آخر أمر شغل): <asp:Label ID="lblEntryOdo" runat="server" Text="0"></asp:Label> كم</div>

                        <div class="overhaul-card">
                            <div class="overhaul-status" id="divOverhaulStatus" runat="server"><asp:Label ID="lblOverhaulStatus" runat="server" Font-Bold="true"></asp:Label></div>
                            <div class="row g-3">
                                <div class="col-md-3"><label class="form-label">تاريخ عمرة الموتور</label><asp:TextBox ID="txtOhDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                                <div class="col-md-3"><label class="form-label">العداد عند العمرة</label><asp:TextBox ID="txtOhOdo" runat="server" CssClass="form-control" TextMode="Number" min="0" placeholder="كم"></asp:TextBox></div>
                                <div class="col-md-3"><label class="form-label">تكلفة العمرة</label><asp:TextBox ID="txtOhCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox></div>
                                <div class="col-md-3"><label class="form-label">ملاحظات العمرة</label><asp:TextBox ID="txtOhNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="1"></asp:TextBox></div>
                            </div>
                            <div class="row mt-3">
                                <div class="col-md-6"><asp:Button ID="btnSaveOverhaul" runat="server" Text="تسجيل عمرة الموتور" CssClass="btn btn-overhaul w-100" OnClick="BtnSaveOverhaul_Click" /></div>
                                <div class="col-md-6"><asp:Button ID="btnClearOverhaul" runat="server" Text="مسح بيانات العمرة" CssClass="btn btn-gray w-100" OnClick="BtnClearOverhaul_Click" OnClientClick="return confirm('هل أنت متأكد من مسح بيانات عمرة الموتور؟');" /></div>
                            </div>
                        </div>

                        <div class="section-header"><i class="fas fa-wrench"></i> إضافة صيانة جديدة</div>
                        <div class="row g-3">
                            <div class="col-md-4">
                                <label class="form-label">نوع الصيانة</label>
                                <asp:DropDownList ID="ddlType" runat="server" CssClass="form-control">
                                    <asp:ListItem Value="">-- اختر نوع الصيانة --</asp:ListItem>
                                    <asp:ListItem Value="صيانة دورية">صيانة دورية</asp:ListItem>
                                    <asp:ListItem Value="اعطال">اعطال</asp:ListItem>
                                    <asp:ListItem Value="صيانة طارئة">صيانة طارئة</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="col-md-4"><label class="form-label">تاريخ الصيانة</label><asp:TextBox ID="txtDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                            <div class="col-md-4"><label class="form-label">قراءة العداد</label><asp:TextBox ID="txtOdo" runat="server" CssClass="form-control" TextMode="Number" min="0" placeholder="كم"></asp:TextBox></div>
                            <div class="col-md-3"><label class="form-label">التكلفة</label><asp:TextBox ID="txtCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox></div>
                            <div class="col-md-9"><label class="form-label">ملاحظات</label><asp:TextBox ID="txtNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2"></asp:TextBox></div>
                            <div class="col-12"><label class="form-label">قطع الغيار</label><div class="parts-box"><asp:CheckBoxList ID="cblParts" runat="server" RepeatColumns="3" RepeatDirection="Horizontal" CellPadding="2"></asp:CheckBoxList></div></div>
                        </div>
                        <div class="row mt-4">
                            <div class="col-md-6"><asp:Button ID="btnSave" runat="server" Text="حفظ الصيانة" CssClass="btn btn-main" OnClick="BtnSave_Click" OnClientClick="return confirm('هل أنت متأكد من حفظ بيانات الصيانة؟');" /></div>
                            <div class="col-md-6"><asp:Button ID="btnEntryClose" runat="server" Text="إغلاق" CssClass="btn btn-gray" OnClick="BtnEntryClose_Click" CausesValidation="false" /></div>
                        </div>

                        <asp:Panel ID="pnlStats" runat="server" CssClass="row mt-4">
                            <div class="col-md-6"><div class="statistics-card"><h6>إجمالي تكاليف الصيانة</h6><div class="statistics-value"><asp:Label ID="lblTotalCost" runat="server" Text="0"></asp:Label> ج.م</div></div></div>
                            <div class="col-md-6"><div class="statistics-card"><h6>عدد مرات الصيانة</h6><div class="statistics-value" style="color:#007bff;"><asp:Label ID="lblCount" runat="server" Text="0"></asp:Label></div></div></div>
                        </asp:Panel>
                    </asp:Panel>
                </div>
            </asp:View>

            <%-- ================= VIEW — toggle only, no search box ================= --%>
            <asp:View ID="viewView" runat="server">
                <div class="main-box">
                    <div style="text-align:left; margin-bottom:10px;">
                        <asp:Button ID="btnToggleViewCarList" runat="server" Text="عرض قائمة السيارات" CssClass="btn btn-toggle"
                            OnClick="BtnToggleViewCarList_Click" CausesValidation="false" />
                    </div>

                    <asp:Panel ID="pnlViewCarList" runat="server" Visible="false">
                        <div class="section-header"><i class="fas fa-list"></i> أرقام الشاسيه المسجلة</div>

                        <div class="grid-search-box">
                            <asp:TextBox ID="txtViewCarListFind" runat="server" CssClass="form-control" placeholder="بحث في القائمة (رقم شاسيه / رقم سيارة)"></asp:TextBox>
                            <asp:Button ID="btnViewCarListSearch" runat="server" Text="بحث" CssClass="btn-toggle"
                                OnClick="BtnViewCarListSearch_Click" CausesValidation="false" />
                        </div>

                        <asp:GridView ID="gvViewChassis" runat="server" CssClass="grid-view" AutoGenerateColumns="False"
                            AllowPaging="True" PageSize="6" DataKeyNames="v_id" GridLines="None"
                            EmptyDataText="لا توجد سيارات" OnPageIndexChanging="GvViewChassis_PageIndexChanging" OnRowCommand="GvViewChassis_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="chassis" HeaderText="رقم الشاسيه" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#a50d25" />
                                <asp:BoundField DataField="car_display" HeaderText="رقم السيارة" />
                                <asp:TemplateField HeaderText="اختيار">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server" CssClass="btn-sm-act btn-pick" CommandName="SelectCar" CommandArgument='<%# Eval("v_id") %>' CausesValidation="false"><i class="fas fa-hand-pointer"></i> اختيار</asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                        </asp:GridView>
                    </asp:Panel>

                    <asp:Panel ID="pnlViewData" runat="server" Visible="false">
                        <div class="view-alert">
                            <h4><i class="fas fa-info-circle"></i> ملخص الصيانة</h4>
                            <p>هذه الشاشة للعرض فقط. لإجراء تعديل على سجل، اضغط زر "تعديل الصيانة" بالأعلى ثم اختر السجل المطلوب.</p>
                        </div>

                        <div class="view-car">
                            <div class="big">رقم السيارة: <asp:Label ID="lblViewCar" runat="server"></asp:Label></div>
                            <div style="direction:ltr; letter-spacing:1px;">رقم الشاسيه: <asp:Label ID="lblViewChassis" runat="server"></asp:Label></div>
                        </div>

                        <div class="current-odometer">قراءة العداد الحالية: <asp:Label ID="lblViewOdo" runat="server" Text="0"></asp:Label> كم</div>

                        <asp:Panel ID="pnlAlerts" runat="server" Visible="false">
                            <div class="alert-card">
                                <div class="alert-header"><i class="fas fa-exclamation-triangle"></i> تنبيهات الصيانة</div>
                                <asp:Repeater ID="rptAlerts" runat="server" OnItemDataBound="RptAlerts_ItemDataBound">
                                    <ItemTemplate>
                                        <div id="alertItem" runat="server" class="alert-item mb-3">
                                            <div class="row mb-2">
                                                <div class="col-md-6"><strong><i class="fas fa-wrench"></i> <asp:Label ID="lblServiceName" runat="server" Font-Size="16px"></asp:Label></strong>
                                                    <small class="text-muted">(<asp:Label ID="lblMaintenanceType" runat="server"></asp:Label>)</small></div>
                                                <div class="col-md-6 text-md-start"><span id="badgeSpan" runat="server" class="badge"><asp:Label ID="lblAlertMessage" runat="server"></asp:Label></span></div>
                                            </div>
                                            <div class="alert-message-text"><i class="fas fa-exclamation-triangle"></i> <asp:Label ID="lblAlertMessageText" runat="server" Font-Bold="true"></asp:Label></div>
                                            <div class="row">
                                                <div class="col-md-3"><small class="text-muted"><i class="fas fa-road"></i> المسافة: <asp:Label ID="lblKMInterval" runat="server" CssClass="fw-bold"></asp:Label></small></div>
                                                <div class="col-md-3"><small class="text-muted"><i class="fas fa-clock"></i> الفترة: <asp:Label ID="lblTimeInterval" runat="server" CssClass="fw-bold"></asp:Label></small></div>
                                                <div class="col-md-3"><small class="text-muted"><i class="fas fa-calendar-alt"></i> آخر صيانة: <asp:Label ID="lblLastServiceDate" runat="server" CssClass="fw-bold"></asp:Label></small></div>
                                                <div class="col-md-3"><small class="text-muted"><i class="fas fa-hourglass-half"></i> المتبقي: <asp:Label ID="lblRemainingDays" runat="server" CssClass="fw-bold"></asp:Label></small></div>
                                            </div>
                                            <div class="row mt-2">
                                                <div class="col-md-6"><small class="text-muted"><i class="fas fa-gauge-high"></i> المتبقي في المسافة: <asp:Label ID="lblRemainingKM" runat="server" CssClass="fw-bold"></asp:Label></small></div>
                                                <div class="col-md-6"><small class="text-info"><i class="fas fa-calendar-alt"></i> الصيانة القادمة: <asp:Label ID="lblNextDue" runat="server" CssClass="fw-bold"></asp:Label></small></div>
                                            </div>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <asp:Label ID="lblNoAlerts" runat="server" Text="لا توجد تنبيهات للصيانة" CssClass="text-success text-center d-block p-3" Visible="false"></asp:Label>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlViewOverhaul" runat="server" Visible="false">
                            <div class="section-header"><i class="fas fa-oil-can"></i> عمرة الموتور</div>
                            <div class="overhaul-card">
                                <div class="row g-3">
                                    <div class="col-md-3"><label class="form-label">تاريخ العمرة</label><div><asp:Label ID="lblViewOhDate" runat="server" Font-Bold="true"></asp:Label></div></div>
                                    <div class="col-md-3"><label class="form-label">العداد عند العمرة</label><div><asp:Label ID="lblViewOhOdo" runat="server" Font-Bold="true"></asp:Label></div></div>
                                    <div class="col-md-3"><label class="form-label">تكلفة العمرة</label><div><asp:Label ID="lblViewOhCost" runat="server" Font-Bold="true"></asp:Label></div></div>
                                    <div class="col-md-3"><label class="form-label">ملاحظات</label><div><asp:Label ID="lblViewOhNotes" runat="server"></asp:Label></div></div>
                                </div>
                                <div class="mt-3"><asp:Label ID="lblViewOhStatus" runat="server" Font-Bold="true"></asp:Label></div>
                            </div>
                        </asp:Panel>

                        <div class="row">
                            <div class="col-md-6"><div class="statistics-card"><h6>إجمالي تكاليف الصيانة</h6><div class="statistics-value"><asp:Label ID="lblViewTotalCost" runat="server" Text="0"></asp:Label> ج.م</div></div></div>
                            <div class="col-md-6"><div class="statistics-card"><h6>عدد مرات الصيانة</h6><div class="statistics-value" style="color:#007bff;"><asp:Label ID="lblViewCount" runat="server" Text="0"></asp:Label></div></div></div>
                        </div>

                        <div class="section-header"><i class="fas fa-history"></i> سجل الصيانة</div>

                        <div class="grid-search-box">
                            <asp:TextBox ID="txtViewGridFind" runat="server" CssClass="form-control" placeholder="بحث في سجل الصيانة (نوع / قطع غيار / ملاحظات)"></asp:TextBox>
                            <asp:Button ID="btnViewGridSearch" runat="server" Text="بحث" CssClass="btn-toggle"
                                OnClick="BtnViewGridSearch_Click" CausesValidation="false" />
                        </div>

                        <asp:GridView ID="gvView" runat="server" CssClass="grid-view" AutoGenerateColumns="False" GridLines="None"
                            DataKeyNames="HistoryID" AllowPaging="True" PageSize="6" ShowHeaderWhenEmpty="True"
                            EmptyDataText="لا توجد سجلات صيانة لهذه السيارة"
                            OnPageIndexChanging="GvView_PageIndexChanging" OnRowCommand="GvView_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="ServiceDate" HeaderText="تاريخ الصيانة" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
                                <asp:BoundField DataField="MaintenanceType" HeaderText="نوع الصيانة" />
                                <asp:BoundField DataField="PartsNames" HeaderText="قطع الغيار" />
                                <asp:BoundField DataField="OdometerReading" HeaderText="قراءة العداد" ItemStyle-CssClass="km-col" />
                                <asp:BoundField DataField="Cost" HeaderText="التكلفة" DataFormatString="{0:N2}" ItemStyle-CssClass="cost-col" />
                                <asp:BoundField DataField="Notes" HeaderText="ملاحظات" ItemStyle-CssClass="notes-col" />
                                <asp:TemplateField HeaderText="إجراءات">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="btnEditRecView" runat="server" CssClass="btn-sm-act btn-edit" CommandName="EditRec" CommandArgument='<%# Eval("HistoryID") %>' CausesValidation="false"><i class="fas fa-edit"></i> تعديل</asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                        </asp:GridView>
                    </asp:Panel>
                </div>
            </asp:View>

            <%-- ================= EDIT — toggle only, no search box ================= --%>
            <asp:View ID="viewEdit" runat="server">
                <div class="main-box">
                    <div style="text-align:left; margin-bottom:10px;">
                        <asp:Button ID="btnToggleEditCarList" runat="server" Text="عرض قائمة السيارات" CssClass="btn btn-toggle"
                            OnClick="BtnToggleEditCarList_Click" CausesValidation="false" />
                    </div>

                    <asp:Panel ID="pnlEditCarList" runat="server" Visible="false">
                        <div class="section-header"><i class="fas fa-list"></i> أرقام الشاسيه المسجلة</div>

                        <div class="grid-search-box">
                            <asp:TextBox ID="txtEditCarListFind" runat="server" CssClass="form-control" placeholder="بحث في القائمة (رقم شاسيه / رقم سيارة)"></asp:TextBox>
                            <asp:Button ID="btnEditCarListSearch" runat="server" Text="بحث" CssClass="btn-toggle"
                                OnClick="BtnEditCarListSearch_Click" CausesValidation="false" />
                        </div>

                        <asp:GridView ID="gvEditChassis" runat="server" CssClass="grid-view" AutoGenerateColumns="False"
                            AllowPaging="True" PageSize="6" DataKeyNames="v_id" GridLines="None"
                            EmptyDataText="لا توجد سيارات" OnPageIndexChanging="GvEditChassis_PageIndexChanging" OnRowCommand="GvEditChassis_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="chassis" HeaderText="رقم الشاسيه" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#a50d25" />
                                <asp:BoundField DataField="car_display" HeaderText="رقم السيارة" />
                                <asp:TemplateField HeaderText="اختيار">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server" CssClass="btn-sm-act btn-pick" CommandName="SelectCar" CommandArgument='<%# Eval("v_id") %>' CausesValidation="false"><i class="fas fa-hand-pointer"></i> اختيار</asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                        </asp:GridView>
                    </asp:Panel>

                    <asp:Panel ID="pnlEditCarData" runat="server" Visible="false">
                        <div class="section-header"><i class="fas fa-car"></i> سيارات مخصصة للتعديل — <asp:Label ID="lblEditCarHeader" runat="server"></asp:Label></div>

                        <div class="grid-search-box">
                            <asp:TextBox ID="txtEditCarRecordsFind" runat="server" CssClass="form-control" placeholder="بحث في سجل هذه السيارة"></asp:TextBox>
                            <asp:Button ID="btnEditCarRecordsSearch" runat="server" Text="بحث" CssClass="btn-toggle"
                                OnClick="BtnEditCarRecordsSearch_Click" CausesValidation="false" />
                        </div>

                        <asp:GridView ID="gvEditCarRecords" runat="server" CssClass="grid-view" AutoGenerateColumns="False"
                            AllowPaging="True" PageSize="6" DataKeyNames="HistoryID" GridLines="None"
                            EmptyDataText="لا توجد سجلات صيانة لهذه السيارة"
                            OnPageIndexChanging="GvEditCarRecords_PageIndexChanging" OnRowCommand="GvEditCarRecords_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="ServiceDate" HeaderText="تاريخ الصيانة" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
                                <asp:BoundField DataField="MaintenanceType" HeaderText="نوع الصيانة" />
                                <asp:BoundField DataField="PartsNames" HeaderText="قطع الغيار" />
                                <asp:BoundField DataField="OdometerReading" HeaderText="قراءة العداد" ItemStyle-CssClass="km-col" />
                                <asp:BoundField DataField="Cost" HeaderText="التكلفة" DataFormatString="{0:N2}" ItemStyle-CssClass="cost-col" />
                                <asp:BoundField DataField="Notes" HeaderText="ملاحظات" ItemStyle-CssClass="notes-col" />
                                <asp:TemplateField HeaderText="تعديل">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server" CssClass="btn-sm-act btn-edit" CommandName="EditRec" CommandArgument='<%# Eval("HistoryID") %>' CausesValidation="false"><i class="fas fa-edit"></i> تعديل</asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                        </asp:GridView>
                    </asp:Panel>

                    <asp:Panel ID="pnlEditRec" runat="server" Visible="false">
                        <div class="section-header"><i class="fas fa-edit"></i> تعديل سجل الصيانة</div>
                        <div class="edit-card">
                            <div class="row g-3">
                                <div class="col-md-6"><label class="form-label">رقم الشاسيه (لا يمكن تعديله)</label><asp:TextBox ID="txtEditChassis" runat="server" CssClass="form-control chassis-ltr chassis-locked" ReadOnly="true"></asp:TextBox></div>
                                <div class="col-md-6"><label class="form-label">رقم السيارة</label><asp:TextBox ID="txtEditCar" runat="server" CssClass="form-control chassis-locked" ReadOnly="true"></asp:TextBox></div>
                                <div class="col-md-4">
                                    <label class="form-label">نوع الصيانة</label>
                                    <asp:DropDownList ID="ddlEditType" runat="server" CssClass="form-control">
                                        <asp:ListItem Value="">-- اختر نوع الصيانة --</asp:ListItem>
                                        <asp:ListItem Value="صيانة دورية">صيانة دورية</asp:ListItem>
                                        <asp:ListItem Value="اعطال">اعطال</asp:ListItem>
                                        <asp:ListItem Value="صيانة طارئة">صيانة طارئة</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                                <div class="col-md-4"><label class="form-label">تاريخ الصيانة</label><asp:TextBox ID="txtEditDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                                <div class="col-md-4"><label class="form-label">قراءة العداد (الحد الأقصى: <asp:Label ID="lblEditMaxOdo" runat="server" Text="-"></asp:Label>)</label><asp:TextBox ID="txtEditOdo" runat="server" CssClass="form-control" TextMode="Number" min="0"></asp:TextBox></div>
                                <div class="col-md-3"><label class="form-label">التكلفة</label><asp:TextBox ID="txtEditCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0"></asp:TextBox></div>
                                <div class="col-md-9"><label class="form-label">ملاحظات</label><asp:TextBox ID="txtEditNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2"></asp:TextBox></div>
                                <div class="col-12"><label class="form-label">قطع الغيار</label><div class="parts-box"><asp:CheckBoxList ID="cblEditParts" runat="server" RepeatColumns="3" RepeatDirection="Horizontal" CellPadding="2"></asp:CheckBoxList></div></div>
                            </div>
                            <div class="row mt-3">
                                <div class="col-md-4"><asp:Button ID="btnSaveEdit" runat="server" Text="حفظ التعديلات" CssClass="btn btn-main" OnClick="BtnSaveEdit_Click" OnClientClick="return confirm('هل أنت متأكد من حفظ التعديلات؟');" /></div>
                                <div class="col-md-4"><asp:Button ID="btnDeleteEdit" runat="server" Text="حذف السجل" CssClass="btn btn-gray" OnClick="BtnDeleteEdit_Click" OnClientClick="return confirm('هل أنت متأكد من حذف سجل الصيانة؟');" /></div>
                                <div class="col-md-4"><asp:Button ID="btnCancelEdit" runat="server" Text="إلغاء" CssClass="btn btn-gray" OnClick="BtnCancelEdit_Click" CausesValidation="false" /></div>
                            </div>
                        </div>
                    </asp:Panel>


                </div>
            </asp:View>

        </asp:MultiView>
    </div>
</asp:Content>