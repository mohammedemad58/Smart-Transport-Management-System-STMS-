<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="fuel_entry.aspx.cs" Inherits="car_WebApplication1.fuel_entry" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="HeadContent" runat="server">
    <title>إدارة الوقود</title>
    <link href="vendor/bootstrap-5.3.2/css/bootstrap.min.css" rel="stylesheet" />
    <style>
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f8f9fa; }
        .entry-container { background-color: white; border-radius: 15px; padding: 25px; box-shadow: 0 0 20px rgba(15,32,60,0.1); margin-top: 30px; }
        .page-title { color: #0a1f35; font-weight: bold; margin-bottom: 25px; padding-bottom: 10px; border-bottom: 2px solid #0e2a47; }
        .btn-save { background-color: #0a1f35; border-color: #0e2a47; color: white; font-weight: bold; height: 38px; }
        .btn-save:hover { background-color: #173b60; border-color: #173b60; color: white; }
        .btn-reset { background-color: #4a5d73; border-color: #4a5d73; color: white; font-weight: bold; height: 38px; }
        .btn-reset:hover { background-color: #3b4b5e; border-color: #3b4b5e; color: white; }
        .btn-export { background-color: #059669; border-color: #059669; color: white; font-weight: bold; height: 38px; }
        .btn-export:hover { background-color: #157347; border-color: #146c43; color: white; }
        .tabs-bar { border-bottom: 2px solid #d9e0e8; overflow-x: auto; white-space: nowrap; }
        .btn-tab { background-color: transparent; border: none; color: #4a5d73; font-weight: bold; padding: 10px 20px; margin: 0 2px; border-radius: 0; cursor: pointer; }
        .btn-tab.active { color: #0a1f35; border-bottom: 3px solid #0e2a47; background-color: transparent; }
        .btn-tab:hover { color: #173b60; }
        .form-section { background-color: #f8f9fa; border-radius: 10px; padding: 20px; margin-bottom: 20px; border-right: 4px solid #0e2a47; }
        .section-title { color: #0a1f35; font-weight: bold; margin-bottom: 15px; font-size: 1.1rem; }
        .required-field label::after { content: " *"; color: #0e2a47; font-weight: bold; }
        .readonly-field { background-color: #eef2f7 !important; }
        .table-header { background-color: #0a1f35; color: white; }
        .summary-item { background-color: #f8f9fa; border-radius: 10px; padding: 15px; margin: 10px 0; border-right: 4px solid #0e2a47; text-align: center; }
        .summary-label { font-size: 14px; color: #4a5d73; margin-bottom: 5px; }
        .summary-value { font-size: 20px; font-weight: bold; color: #0f203c; }
        .consumption-rate { font-size: 18px; font-weight: bold; color: #0a1f35; }
        .card-balance-hint { color: #1a558f; font-weight: bold; }
        .text-primary { color: #1a558f !important; }
        .text-danger { color: #dc2626 !important; }
        .text-success { color: #059669 !important; }
        .text-dark { color: #0f203c !important; }
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container mt-4" dir="rtl">
        <div class="entry-container">

            <h3 class="page-title text-center">
                <i class="fas fa-gas-pump"></i> إدارة الوقود
            </h3>

            <asp:Panel ID="pnlMessage" runat="server" CssClass="alert" Visible="false" role="alert">
                <asp:Label ID="lblMessage" runat="server"></asp:Label>
            </asp:Panel>

            <!-- Tabs of the fuel page (each one is a section of ~/fuel_entry.aspx for role_permissions.aspx) -->
            <div class="text-center mb-4 tabs-bar">
                <asp:Button ID="btnTabFuel" runat="server" Text="تعبئة وقود"
                    CssClass="btn-tab active" OnClick="btnTabFuel_Click" CausesValidation="false" />
                <asp:Button ID="btnTabReport" runat="server" Text="تقرير الوقود"
                    CssClass="btn-tab" OnClick="btnTabReport_Click" CausesValidation="false" />
                <asp:Button ID="btnTabAnalysis" runat="server" Text="تحليل الاستهلاك"
                    CssClass="btn-tab" OnClick="btnTabAnalysis_Click" CausesValidation="false" />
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
                <asp:HyperLink ID="hlCards" runat="server"
                    NavigateUrl="~/card_management.aspx" CssClass="btn btn-outline-primary me-2">
                    <i class="fas fa-credit-card"></i> الكروت
                </asp:HyperLink>
            </div>

        </div>
    </div>

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css" />
    <script src="vendor/bootstrap-5.3.2/js/bootstrap.bundle.min.js"></script>
</asp:Content>
