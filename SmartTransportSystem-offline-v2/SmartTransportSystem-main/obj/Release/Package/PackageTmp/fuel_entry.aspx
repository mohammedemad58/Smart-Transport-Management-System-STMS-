<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="fuel_entry.aspx.cs" Inherits="car_WebApplication1.fuel_entry" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="HeadContent" runat="server">
    <title>إدارة الوقود والكروت</title>
    <link href="vendor/bootstrap-5.3.2/css/bootstrap.min.css" rel="stylesheet" />
    <style>
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f8f9fa; }
        .entry-container { background-color: white; border-radius: 15px; padding: 25px; box-shadow: 0 0 20px rgba(0,0,0,0.1); margin-top: 30px; }
        .page-title { color: #a50d25; font-weight: bold; margin-bottom: 25px; padding-bottom: 10px; border-bottom: 2px solid #c8102e; }
        .btn-save { background-color: #a50d25; border-color: #c8102e; color: white; font-weight: bold; height: 38px; }
        .btn-save:hover { background-color: #a50d25; border-color: #a50d25; color: white; }
        .btn-reset { background-color: #6c757d; border-color: #6c757d; color: white; font-weight: bold; height: 38px; }
        .btn-reset:hover { background-color: #5a6268; border-color: #545b62; color: white; }
        .btn-export { background-color: #198754; border-color: #198754; color: white; font-weight: bold; height: 38px; }
        .btn-export:hover { background-color: #157347; border-color: #146c43; color: white; }
        .group-bar { margin-bottom: 14px; }
        .btn-group-tab { background-color: #f1f3f5; border: 2px solid #dee2e6; color: #495057; font-weight: bold; padding: 8px 34px; margin: 0 4px; border-radius: 10px; cursor: pointer; }
        .btn-group-tab.active { background-color: #a50d25; border-color: #a50d25; color: #fff; }
        .btn-group-tab:hover { border-color: #c8102e; }
        .tabs-bar { border-bottom: 2px solid #dee2e6; overflow-x: auto; white-space: nowrap; }
        .btn-tab { background-color: transparent; border: none; color: #495057; font-weight: bold; padding: 10px 20px; margin: 0 2px; border-radius: 0; cursor: pointer; }
        .btn-tab.active { color: #a50d25; border-bottom: 3px solid #c8102e; background-color: transparent; }
        .btn-tab:hover { color: #a50d25; }
        .form-section { background-color: #f8f9fa; border-radius: 10px; padding: 20px; margin-bottom: 20px; border-right: 4px solid #c8102e; }
        .section-title { color: #a50d25; font-weight: bold; margin-bottom: 15px; font-size: 1.1rem; }
        .required-field label::after { content: " *"; color: #c8102e; font-weight: bold; }
        .readonly-field { background-color: #e9ecef !important; }
        .table-header { background-color: #a50d25; color: white; }
        .summary-item { background-color: #f8f9fa; border-radius: 10px; padding: 15px; margin: 10px 0; border-right: 4px solid #c8102e; text-align: center; }
        .summary-label { font-size: 14px; color: #6c757d; margin-bottom: 5px; }
        .summary-value { font-size: 20px; font-weight: bold; color: #343a40; }
        .consumption-rate { font-size: 18px; font-weight: bold; color: #a50d25; }
        .transaction-number-col { font-family: monospace; font-weight: bold; direction: ltr; }
        .card-balance-hint { color: #0d6efd; font-weight: bold; }
        .transactions-scroll { max-height: 420px; overflow-y: auto; }
        .transactions-scroll table thead th { position: sticky; top: 0; z-index: 1; }
        .card-pager table { margin: 15px auto 0 auto; border-collapse: separate; border-spacing: 4px; }
        .card-pager td { padding: 0 !important; }
        .card-pager a, .card-pager span { display: inline-block; min-width: 36px; padding: 6px 10px; border-radius: 8px; border: 1px solid #dee2e6; font-weight: bold; text-decoration: none; text-align: center; }
        .card-pager a { color: #a50d25; background-color: #fff; }
        .card-pager a:hover { background-color: #f8d7da; border-color: #c8102e; }
        .card-pager span { color: #fff; background-color: #a50d25; border-color: #a50d25; }
        .card-stats { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; border-radius: 10px; padding: 15px; margin: 10px 0; }
        .text-primary { color: #0d6efd !important; }
        .text-danger { color: #dc3545 !important; }
        .text-success { color: #198754 !important; }
        .text-dark { color: #343a40 !important; }
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container mt-4" dir="rtl">
        <div class="entry-container">

            <h3 class="page-title text-center">
                <i class="fas fa-gas-pump"></i> إدارة الوقود والكروت
            </h3>

            <asp:Panel ID="pnlMessage" runat="server" CssClass="alert" Visible="false" role="alert">
                <asp:Label ID="lblMessage" runat="server"></asp:Label>
            </asp:Panel>

            <!-- Level 1: the two groups. Level 2: the tabs of the open group (every tab is a section for role_permissions.aspx) -->
            <div class="text-center group-bar">
                <asp:Button ID="btnGroupFuel" runat="server" Text="الوقود"
                    CssClass="btn-group-tab active" OnClick="btnGroupFuel_Click" CausesValidation="false" />
                <asp:Button ID="btnGroupCards" runat="server" Text="الكروت"
                    CssClass="btn-group-tab" OnClick="btnGroupCards_Click" CausesValidation="false" />
            </div>

            <div class="text-center mb-4 tabs-bar">
                <asp:Panel ID="pnlSubFuel" runat="server" CssClass="d-inline">
                    <asp:Button ID="btnTabFuel" runat="server" Text="تعبئة وقود"
                        CssClass="btn-tab active" OnClick="btnTabFuel_Click" CausesValidation="false" />
                    <asp:Button ID="btnTabReport" runat="server" Text="تقرير الوقود"
                        CssClass="btn-tab" OnClick="btnTabReport_Click" CausesValidation="false" />
                    <asp:Button ID="btnTabAnalysis" runat="server" Text="تحليل الاستهلاك"
                        CssClass="btn-tab" OnClick="btnTabAnalysis_Click" CausesValidation="false" />
                </asp:Panel>
                <asp:Panel ID="pnlSubCards" runat="server" CssClass="d-inline" Visible="false">
                    <asp:Button ID="btnTabTransactions" runat="server" Text="معاملات الكروت"
                        CssClass="btn-tab" OnClick="btnTabTransactions_Click" CausesValidation="false" />
                    <asp:Button ID="btnTabCardReport" runat="server" Text="تقرير معاملات الكروت"
                        CssClass="btn-tab" OnClick="btnTabCardReport_Click" CausesValidation="false" />
                </asp:Panel>
            </div>

            <!-- Report filter: shared by the three report tabs -->
            <asp:Panel ID="pnlReportFilter" runat="server" Visible="false">
                <div class="row mb-4 g-3">
                    <div class="col-md-4">
                        <label class="form-label fw-bold">اختر السيارة</label>
                        <asp:DropDownList ID="ddlRptVehicle" runat="server" CssClass="form-select">
                            <asp:ListItem Text="-- اختر السيارة --" Value="0"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label fw-bold">من تاريخ</label>
                        <asp:TextBox ID="txtRptFrom" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label fw-bold">إلى تاريخ</label>
                        <asp:TextBox ID="txtRptTo" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="col-md-2 d-flex gap-2 align-items-end">
                        <asp:Button ID="btnRptSearch" runat="server" Text="بحث" CssClass="btn btn-save w-100"
                            OnClick="btnRptSearch_Click" CausesValidation="false" />
                    </div>
                </div>
                <div class="row mb-3">
                    <div class="col-md-12 text-start">
                        <asp:Button ID="btnExportExcel" runat="server" Text="تصدير إلى Excel"
                            CssClass="btn btn-export" OnClick="btnExportExcel_Click" CausesValidation="false" Visible="false" />
                    </div>
                </div>
            </asp:Panel>

            <asp:MultiView ID="MainMultiView" runat="server" ActiveViewIndex="0">

                <!-- ============ Fuel entry ============ -->
                <asp:View ID="viewFuel" runat="server">
                    <div class="form-section">
                        <div class="section-title"><i class="fas fa-car"></i> بيانات السيارة</div>

                        <div class="row g-3">
                            <div class="col-md-4 required-field">
                                <label class="form-label fw-bold">اختر السيارة</label>
                                <asp:DropDownList ID="ddlVehicle" runat="server" CssClass="form-select"
                                    AutoPostBack="true" OnSelectedIndexChanged="ddlVehicle_SelectedIndexChanged">
                                    <asp:ListItem Text="-- اختر السيارة --" Value="0"></asp:ListItem>
                                </asp:DropDownList>
                                <asp:RequiredFieldValidator ID="rfvVehicle" runat="server" ValidationGroup="fuel"
                                    ControlToValidate="ddlVehicle" InitialValue="0"
                                    ErrorMessage="الرجاء اختيار السيارة" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                            </div>

                            <div class="col-md-4">
                                <label class="form-label fw-bold">مزودة بغاز طبيعي</label>
                                <asp:TextBox ID="txtHasNaturalGas" runat="server" CssClass="form-control readonly-field"
                                    ReadOnly="true" placeholder="سيتم عرض الحالة تلقائياً"></asp:TextBox>
                            </div>

                            <div class="col-md-4 required-field">
                                <label class="form-label fw-bold">العداد الحالي (كم)</label>
                                <asp:TextBox ID="txtCurrentOdometer" runat="server" CssClass="form-control"
                                    TextMode="Number" step="0.1" min="0" placeholder="أدخل قراءة العداد الحالية"
                                    OnTextChanged="txtCurrentOdometer_TextChanged" AutoPostBack="true"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvOdometer" runat="server" ValidationGroup="fuel"
                                    ControlToValidate="txtCurrentOdometer"
                                    ErrorMessage="الرجاء إدخال قراءة العداد الحالية" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                                <small class="text-muted">أدخل قراءة العداد الحالية للسيارة</small>
                            </div>

                            <div class="col-md-4">
                                <label class="form-label fw-bold">المسافة المقطوعة منذ آخر تعبئة (كم)</label>
                                <asp:TextBox ID="txtDistance" runat="server" CssClass="form-control readonly-field"
                                    ReadOnly="true" placeholder="سيتم حسابها تلقائياً"></asp:TextBox>
                                <small class="text-muted">تحسب تلقائياً من فرق العداد</small>
                            </div>
                        </div>

                        <div class="row g-3 mt-2">
                            <div class="col-md-6">
                                <div class="alert alert-info">
                                    <i class="fas fa-info-circle"></i>
                                    <strong>آخر تعبئة:</strong>
                                    <asp:Label ID="lblLastFuelInfo" runat="server" Text="لا توجد تعبئة سابقة"></asp:Label>
                                </div>
                            </div>
                            <div class="col-md-6">
                                <div class="alert alert-success" id="consumptionAlert" runat="server" visible="false">
                                    <i class="fas fa-chart-line"></i>
                                    <strong>معدل الاستهلاك السابق:</strong>
                                    <asp:Label ID="lblPreviousConsumption" runat="server" Text="0.00"></asp:Label>
                                    <asp:Label ID="lblConsumptionUnit" runat="server" Text="كم/لتر"></asp:Label>
                                </div>
                            </div>
                        </div>
                    </div>

                    <div class="form-section">
                        <div class="section-title"><i class="fas fa-oil-can"></i> بيانات التعبئة</div>

                        <div class="row g-3">
                            <div class="col-md-3 required-field">
                                <label class="form-label fw-bold">تاريخ التعبئة</label>
                                <asp:TextBox ID="txtRegDate" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvRegDate" runat="server" ValidationGroup="fuel"
                                    ControlToValidate="txtRegDate"
                                    ErrorMessage="الرجاء إدخال التاريخ" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                            </div>

                            <div class="col-md-3 required-field">
                                <label class="form-label fw-bold">نوع الوقود</label>
                                <asp:DropDownList ID="ddlFuelType" runat="server" CssClass="form-select">
                                    <asp:ListItem Text="-- اختر النوع --" Value="0"></asp:ListItem>
                                </asp:DropDownList>
                                <asp:RequiredFieldValidator ID="rfvFuelType" runat="server" ValidationGroup="fuel"
                                    ControlToValidate="ddlFuelType" InitialValue="0"
                                    ErrorMessage="الرجاء اختيار نوع الوقود" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                            </div>

                            <div id="divLiters" runat="server" class="col-md-3 required-field">
                                <label class="form-label fw-bold">عدد اللترات</label>
                                <asp:TextBox ID="txtLiters" runat="server" CssClass="form-control"
                                    TextMode="Number" step="0.01" placeholder="0.00"></asp:TextBox>
                                <small class="text-muted">لتر</small>
                            </div>
                        </div>

                        <!-- Natural gas fields: only for gas vehicles -->
                        <div class="row g-3 mt-2" id="naturalGasFields" runat="server">
                            <div class="col-md-12">
                                <hr />
                                <h6 class="text-primary"><i class="fas fa-fire"></i> بيانات الغاز الطبيعي</h6>
                            </div>
                            <div class="col-md-4">
                                <label class="form-label fw-bold">عدد الأمتار المكعبة</label>
                                <asp:TextBox ID="txtCubicMeters" runat="server" CssClass="form-control"
                                    TextMode="Number" step="0.01" placeholder="0.00"></asp:TextBox>
                                <small class="text-muted">متر مكعب (م³)</small>
                            </div>
                        </div>

                        <div class="row g-3 mt-2">
                            <div class="col-md-4">
                                <label class="form-label fw-bold">المحطة</label>
                                <asp:TextBox ID="txtStation" runat="server" CssClass="form-control" placeholder="اسم المحطة"></asp:TextBox>
                            </div>

                            <div class="col-md-4 required-field">
                                <label class="form-label fw-bold">رقم الكارت</label>
                                <asp:DropDownList ID="ddlCardNumber" runat="server" CssClass="form-select"
                                    AutoPostBack="true" OnSelectedIndexChanged="ddlCardNumber_SelectedIndexChanged">
                                    <asp:ListItem Text="-- اختر الكارت --" Value="0"></asp:ListItem>
                                </asp:DropDownList>
                                <asp:RequiredFieldValidator ID="rfvCardNumber" runat="server" ValidationGroup="fuel"
                                    ControlToValidate="ddlCardNumber" InitialValue="0"
                                    ErrorMessage="الرجاء اختيار رقم الكارت" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                                <small class="card-balance-hint">
                                    <asp:Label ID="lblCardBalance" runat="server" Text=""></asp:Label>
                                </small>
                            </div>

                            <div class="col-md-4">
                                <label class="form-label fw-bold">ملاحظات</label>
                                <asp:TextBox ID="txtNotes" runat="server" CssClass="form-control"
                                    TextMode="MultiLine" Rows="1" placeholder="أي ملاحظات إضافية..."></asp:TextBox>
                            </div>
                        </div>
                    </div>

                    <div class="row mt-3">
                        <div class="col-md-6 d-flex gap-2">
                            <asp:Button ID="btnSaveFuel" runat="server" Text="حفظ بيانات التعبئة" ValidationGroup="fuel"
                                CssClass="btn btn-save" OnClick="btnSaveFuel_Click" />
                            <asp:Button ID="btnResetFuel" runat="server" Text="إعادة تعيين"
                                CssClass="btn btn-reset" OnClick="btnResetFuel_Click" CausesValidation="false" />
                        </div>
                    </div>
                </asp:View>

                <!-- ============ Card transactions ============ -->
                <asp:View ID="viewTransactions" runat="server">
                    <div class="form-section">
                        <div class="section-title"><i class="fas fa-exchange-alt"></i> إضافة معاملة كارت</div>
                        <div class="row g-3">
                            <div class="col-md-3 required-field">
                                <label class="form-label fw-bold">اختر الكارت</label>
                                <asp:DropDownList ID="ddlTransactionCard" runat="server" CssClass="form-select"
                                    AutoPostBack="true" OnSelectedIndexChanged="ddlTransactionCard_SelectedIndexChanged">
                                    <asp:ListItem Text="-- اختر الكارت --" Value="0"></asp:ListItem>
                                </asp:DropDownList>
                                <asp:RequiredFieldValidator ID="rfvTransactionCard" runat="server" ValidationGroup="tx"
                                    ControlToValidate="ddlTransactionCard" InitialValue="0"
                                    ErrorMessage="الرجاء اختيار الكارت" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                                <small class="card-balance-hint">
                                    <asp:Label ID="lblTransactionCardBalance" runat="server" Text=""></asp:Label>
                                </small>
                            </div>
                            <div class="col-md-2 required-field">
                                <label class="form-label fw-bold">نوع المعاملة</label>
                                <asp:DropDownList ID="ddlTransactionType" runat="server" CssClass="form-select"
                                    AutoPostBack="true" OnSelectedIndexChanged="ddlTransactionType_SelectedIndexChanged">
                                    <asp:ListItem Text="شحن" Value="شحن"></asp:ListItem>
                                    <asp:ListItem Text="تحويل" Value="تحويل"></asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="col-md-2 required-field" id="divToCard" runat="server" visible="false">
                                <label class="form-label fw-bold">تحويل إلى كارت</label>
                                <asp:DropDownList ID="ddlTransferToCard" runat="server" CssClass="form-select">
                                    <asp:ListItem Text="-- اختر الكارت --" Value="0"></asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="col-md-2 required-field">
                                <label class="form-label fw-bold">الوحدة</label>
                                <asp:DropDownList ID="ddlTransactionUnit" runat="server" CssClass="form-select">
                                    <asp:ListItem Text="لتر" Value="liter"></asp:ListItem>
                                    <asp:ListItem Text="متر مكعب" Value="cubic"></asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="col-md-2 required-field">
                                <label class="form-label fw-bold">الكمية</label>
                                <asp:TextBox ID="txtTransactionAmount" runat="server" CssClass="form-control"
                                    TextMode="Number" step="0.01" placeholder="0.00"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvTransactionAmount" runat="server" ValidationGroup="tx"
                                    ControlToValidate="txtTransactionAmount"
                                    ErrorMessage="الرجاء إدخال الكمية" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                            </div>
                            <div class="col-md-2 required-field">
                                <label class="form-label fw-bold">التاريخ</label>
                                <asp:TextBox ID="txtTransactionDate" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvTransactionDate" runat="server" ValidationGroup="tx"
                                    ControlToValidate="txtTransactionDate"
                                    ErrorMessage="الرجاء إدخال التاريخ" CssClass="text-danger small" Display="Dynamic">
                                </asp:RequiredFieldValidator>
                            </div>
                        </div>
                        <div class="row mt-3">
                            <div class="col-md-12">
                                <asp:Button ID="btnAddTransaction" runat="server" Text="تنفيذ المعاملة" ValidationGroup="tx"
                                    CssClass="btn btn-save" OnClick="btnAddTransaction_Click" />
                            </div>
                        </div>
                    </div>

                    <div class="section-title mt-4"><i class="fas fa-history"></i> آخر المعاملات</div>

                    <div class="table-responsive transactions-scroll">
                        <asp:GridView ID="gvTransactions" runat="server"
                            CssClass="table table-bordered table-striped table-hover"
                            AutoGenerateColumns="false"
                            EmptyDataText="لا توجد معاملات"
                            EmptyDataRowStyle-CssClass="text-center text-muted p-5"
                            HeaderStyle-CssClass="table-header"
                            DataKeyNames="transaction_id"
                            OnRowCommand="gvTransactions_RowCommand"
                            AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gvTransactions_PageIndexChanging"
                            PagerSettings-Mode="NumericFirstLast"
                            PagerSettings-Position="Bottom"
                            PagerSettings-PageButtonCount="5"
                            PagerStyle-CssClass="card-pager"
                            PagerStyle-HorizontalAlign="Center">
                            <Columns>
                                <asp:BoundField DataField="transaction_number" HeaderText="رقم المعاملة" ItemStyle-CssClass="transaction-number-col" />
                                <asp:BoundField DataField="transaction_date" HeaderText="التاريخ" />
                                <asp:BoundField DataField="card_number" HeaderText="الكارت" />
                                <asp:BoundField DataField="vehicle_number" HeaderText="رقم السيارة" />
                                <asp:BoundField DataField="transaction_type" HeaderText="نوع المعاملة" />
                                <asp:BoundField DataField="quantity" HeaderText="الكمية" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="unit_display" HeaderText="الوحدة" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="to_card_number" HeaderText="إلى كارت" />
                                <asp:TemplateField HeaderText="إجراءات">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="btnDeleteTransaction" runat="server"
                                            CommandName="DeleteTransaction"
                                            CommandArgument='<%# Eval("transaction_id") %>'
                                            CssClass="btn btn-sm btn-outline-danger"
                                            CausesValidation="false"
                                            OnClientClick="return confirm('هل أنت متأكد من حذف هذه المعاملة؟ سيتم إرجاع تأثيرها على الرصيد.');">
                                            <i class="fas fa-trash"></i> حذف
                                        </asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>

                    <div class="row mt-4">
                        <div class="col-md-4">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-plus-circle"></i> إجمالي الشحن (لتر)</div>
                                <div class="summary-value text-success"><asp:Label ID="lblTotalChargeLiters" runat="server" Text="0.00"></asp:Label></div>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-plus-circle"></i> إجمالي الشحن (م³)</div>
                                <div class="summary-value text-info"><asp:Label ID="lblTotalChargeCubic" runat="server" Text="0.00"></asp:Label></div>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-minus-circle"></i> إجمالي الاستهلاك (خصم تلقائي)</div>
                                <div class="summary-value text-danger"><asp:Label ID="lblTotalDeduction" runat="server" Text="0.00"></asp:Label></div>
                            </div>
                        </div>
                    </div>
                </asp:View>

                <!-- ============ Fuel report ============ -->
                <asp:View ID="viewReport" runat="server">
                    <div class="table-responsive">
                        <asp:GridView ID="gvFuel" runat="server"
                            CssClass="table table-bordered table-striped table-hover"
                            AutoGenerateColumns="false"
                            EmptyDataText="اختر السيارة والفترة ثم اضغط بحث"
                            EmptyDataRowStyle-CssClass="text-center text-muted p-5"
                            HeaderStyle-CssClass="table-header"
                            OnRowDataBound="gvFuel_RowDataBound">
                            <Columns>
                                <%-- Column order matters for the Excel export (13 columns) --%>
                                <asp:BoundField DataField="رقم_المعاملة" HeaderText="رقم المعاملة" />
                                <asp:BoundField DataField="التاريخ" HeaderText="التاريخ" />
                                <asp:BoundField DataField="نوع_الوقود" HeaderText="نوع الوقود" />
                                <asp:BoundField DataField="اللترات" HeaderText="اللترات" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="سعر_اللتر" HeaderText="سعر اللتر" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="عدد_الأمتار_المكعبة" HeaderText="عدد الأمتار المكعبة (م³)" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="سعر_المتر_المكعب" HeaderText="سعر المتر المكعب" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="التكلفة" HeaderText="التكلفة" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="المسافة" HeaderText="المسافة (كم)" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="معدل_الاستهلاك" HeaderText="معدل الاستهلاك كيلومتر لكل لتر" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="المحطة" HeaderText="المحطة" />
                                <asp:BoundField DataField="رقم_الكارت" HeaderText="رقم الكارت" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="ملاحظات" HeaderText="ملاحظات" />
                            </Columns>
                        </asp:GridView>
                    </div>

                    <hr />
                    <div class="row text-center mt-4">
                        <div class="col-md-3">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-oil-can"></i> إجمالي اللترات</div>
                                <div class="summary-value"><asp:Label ID="lblTotalLiters" runat="server" CssClass="fw-bold text-primary" Text="0.00"></asp:Label></div>
                            </div>
                        </div>
                        <div class="col-md-3">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-money-bill"></i> إجمالي التكلفة</div>
                                <div class="summary-value"><asp:Label ID="lblTotalCost" runat="server" CssClass="fw-bold text-danger" Text="0.00"></asp:Label> ج</div>
                            </div>
                        </div>
                        <div class="col-md-3">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-credit-card"></i> مسحوب الكارت (لتر)</div>
                                <div class="summary-value"><asp:Label ID="lblCardAmount" runat="server" CssClass="fw-bold text-success" Text="0.00"></asp:Label> لتر</div>
                            </div>
                        </div>
                        <div class="col-md-3">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-chart-line"></i> الفرق (لترات بدون خصم من كارت)</div>
                                <div class="summary-value"><asp:Label ID="lblDifference" runat="server" CssClass="fw-bold text-dark" Text="0.00"></asp:Label> لتر</div>
                            </div>
                        </div>
                    </div>
                </asp:View>

                <!-- ============ Card transactions report ============ -->
                <asp:View ID="viewCardReport" runat="server">
                    <div class="table-responsive">
                        <asp:GridView ID="gvCardTransactions" runat="server"
                            CssClass="table table-bordered table-striped table-hover"
                            AutoGenerateColumns="false"
                            EmptyDataText="لا توجد معاملات كارت لهذه السيارة"
                            EmptyDataRowStyle-CssClass="text-center text-muted p-5"
                            HeaderStyle-CssClass="table-header">
                            <Columns>
                                <asp:BoundField DataField="رقم_المعاملة" HeaderText="رقم المعاملة" />
                                <asp:BoundField DataField="التاريخ" HeaderText="التاريخ" />
                                <asp:BoundField DataField="رقم_الكارت" HeaderText="رقم الكارت" />
                                <asp:BoundField DataField="السيارة" HeaderText="رقم السيارة" />
                                <asp:BoundField DataField="نوع_المعاملة" HeaderText="نوع المعاملة" />
                                <asp:BoundField DataField="الكمية" HeaderText="الكمية" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Center" />
                                <asp:BoundField DataField="الوحدة" HeaderText="الوحدة" ItemStyle-HorizontalAlign="Center" />
                            </Columns>
                        </asp:GridView>
                    </div>

                    <div class="row mt-4">
                        <div class="col-md-4">
                            <div class="card-stats text-center">
                                <i class="fas fa-arrow-down fa-2x"></i>
                                <h6>إجمالي المسحوب من الكارت (لتر)</h6>
                                <h4><asp:Label ID="lblCardWithdrawnLiters" runat="server" Text="0.00"></asp:Label> لتر</h4>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="card-stats text-center">
                                <i class="fas fa-arrow-down fa-2x"></i>
                                <h6>إجمالي المسحوب من الكارت (م³)</h6>
                                <h4><asp:Label ID="lblCardWithdrawnCubic" runat="server" Text="0.00"></asp:Label> م³</h4>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="card-stats text-center">
                                <i class="fas fa-balance-scale fa-2x"></i>
                                <h6>الرصيد الحالي للكروت المستخدمة</h6>
                                <h5><asp:Label ID="lblRptCardBalance" runat="server" Text="0.00 لتر / 0.00 م³"></asp:Label></h5>
                            </div>
                        </div>
                    </div>
                </asp:View>

                <!-- ============ Consumption analysis ============ -->
                <asp:View ID="viewAnalysis" runat="server">
                    <div class="row">
                        <div class="col-md-4">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-tachometer-alt"></i> متوسط الاستهلاك</div>
                                <div class="consumption-rate"><asp:Label ID="lblAvgConsumption" runat="server" Text="0.00"></asp:Label></div>
                                <small><asp:Label ID="lblRptConsumptionUnit" runat="server" Text="كم/لتر"></asp:Label></small>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-chart-line"></i> أعلى معدل استهلاك</div>
                                <div class="summary-value text-success">
                                    <asp:Label ID="lblBestConsumption" runat="server" Text="0.00"></asp:Label> <small>كم/لتر</small>
                                </div>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-chart-line"></i> أدنى معدل استهلاك</div>
                                <div class="summary-value text-danger">
                                    <asp:Label ID="lblWorstConsumption" runat="server" Text="0.00"></asp:Label> <small>كم/لتر</small>
                                </div>
                            </div>
                        </div>
                    </div>

                    <div class="row mt-3">
                        <div class="col-md-12">
                            <div class="summary-item">
                                <div class="summary-label"><i class="fas fa-chart-pie"></i> تحليل استهلاك الغاز الطبيعي</div>
                                <div class="row mt-3">
                                    <div class="col-md-6 text-center">
                                        <h6>إجمالي الأمتار المكعبة المستهلكة</h6>
                                        <h3 class="text-info"><asp:Label ID="lblTotalCubicMeters" runat="server" Text="0.00"></asp:Label> م³</h3>
                                    </div>
                                    <div class="col-md-6 text-center">
                                        <h6>إجمالي تكلفة الغاز الطبيعي</h6>
                                        <h3 class="text-success"><asp:Label ID="lblTotalGasCost" runat="server" Text="0.00"></asp:Label> ج</h3>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>
                </asp:View>
            </asp:MultiView>

            <hr class="my-4" />

            <div class="text-start">
                <asp:HyperLink ID="hlManageCards" runat="server"
                    NavigateUrl="~/lookup_management.aspx" CssClass="btn btn-outline-primary me-2">
                    <i class="fas fa-credit-card"></i> إدارة الكروت
                </asp:HyperLink>
            </div>

        </div>
    </div>

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css" />
    <script src="vendor/bootstrap-5.3.2/js/bootstrap.bundle.min.js"></script>
</asp:Content>
