<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="card_management.aspx.cs" Inherits="car_WebApplication1.card_management" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="HeadContent" runat="server">
    <title>إدارة الكروت</title>
    <link href="vendor/bootstrap-5.3.2/css/bootstrap.min.css" rel="stylesheet" />
    <style>
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f8f9fa; }
        .entry-container { background-color: white; border-radius: 15px; padding: 25px; box-shadow: 0 0 20px rgba(15,32,60,0.1); margin-top: 30px; }
        .page-title { color: #0a1f35; font-weight: bold; margin-bottom: 25px; padding-bottom: 10px; border-bottom: 2px solid #0e2a47; }
        .btn-save { background-color: #0a1f35; border-color: #0e2a47; color: white; font-weight: bold; height: 38px; }
        .btn-save:hover { background-color: #173b60; border-color: #173b60; color: white; }
        .btn-reset { background-color: #4a5d73; border-color: #4a5d73; color: white; font-weight: bold; height: 38px; }
        .btn-reset:hover { background-color: #3b4b5e; border-color: #3b4b5e; color: white; }
        .tabs-bar { border-bottom: 2px solid #d9e0e8; overflow-x: auto; white-space: nowrap; }
        .btn-tab { background-color: transparent; border: none; color: #4a5d73; font-weight: bold; padding: 10px 20px; margin: 0 2px; border-radius: 0; cursor: pointer; }
        .btn-tab.active { color: #0a1f35; border-bottom: 3px solid #0e2a47; background-color: transparent; }
        .btn-tab:hover { color: #173b60; }
        .form-section { background-color: #f8f9fa; border-radius: 10px; padding: 20px; margin-bottom: 20px; border-right: 4px solid #0e2a47; }
        .section-title { color: #0a1f35; font-weight: bold; margin-bottom: 15px; font-size: 1.1rem; }
        .required-field label::after { content: " *"; color: #0e2a47; font-weight: bold; }
        .table-header { background-color: #0a1f35; color: white; }
        .summary-item { background-color: #f8f9fa; border-radius: 10px; padding: 15px; margin: 10px 0; border-right: 4px solid #0e2a47; text-align: center; }
        .summary-label { font-size: 14px; color: #4a5d73; margin-bottom: 5px; }
        .summary-value { font-size: 20px; font-weight: bold; color: #0f203c; }
        .transaction-number-col { font-family: monospace; font-weight: bold; direction: ltr; }
        .card-balance-hint { color: #1a558f; font-weight: bold; }
        .transactions-scroll { max-height: 420px; overflow-y: auto; }
        .transactions-scroll table thead th { position: sticky; top: 0; z-index: 1; }
        .card-pager table { margin: 15px auto 0 auto; border-collapse: separate; border-spacing: 4px; }
        .card-pager td { padding: 0 !important; }
        .card-pager a, .card-pager span { display: inline-block; min-width: 36px; padding: 6px 10px; border-radius: 8px; border: 1px solid #d9e0e8; font-weight: bold; text-decoration: none; text-align: center; }
        .card-pager a { color: #0a1f35; background-color: #fff; }
        .card-pager a:hover { background-color: #fef2f2; border-color: #0e2a47; }
        .card-pager span { color: #fff; background-color: #0a1f35; border-color: #0a1f35; }
        .card-stats { background: linear-gradient(135deg, #1a558f 0%, #0b2e57 100%); color: white; border-radius: 10px; padding: 15px; margin: 10px 0; }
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
                <i class="fas fa-credit-card"></i> إدارة الكروت
            </h3>

            <asp:Panel ID="pnlMessage" runat="server" CssClass="alert" Visible="false" role="alert">
                <asp:Label ID="lblMessage" runat="server"></asp:Label>
            </asp:Panel>

            <!-- Tabs of the cards page (each one is a section of ~/card_management.aspx for role_permissions.aspx) -->
            <div class="text-center mb-4 tabs-bar">
                <asp:Button ID="btnTabTransactions" runat="server" Text="معاملات الكروت"
                    CssClass="btn-tab active" OnClick="btnTabTransactions_Click" CausesValidation="false" />
                <asp:Button ID="btnTabCardReport" runat="server" Text="تقرير معاملات الكروت"
                    CssClass="btn-tab" OnClick="btnTabCardReport_Click" CausesValidation="false" />
            </div>

            <asp:MultiView ID="MainMultiView" runat="server" ActiveViewIndex="0">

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

                <!-- ============ Card transactions report ============ -->
                <asp:View ID="viewCardReport" runat="server">
                    <!-- Card report filter -->
                    <asp:Panel ID="pnlReportFilter" runat="server">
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
                    </asp:Panel>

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
            </asp:MultiView>

            <hr class="my-4" />

            <div class="text-start">
                <asp:HyperLink ID="hlManageCards" runat="server"
                    NavigateUrl="~/lookup_management.aspx" CssClass="btn btn-outline-primary me-2">
                    <i class="fas fa-credit-card"></i> إدارة الكروت
                </asp:HyperLink>
                <asp:HyperLink ID="hlFuel" runat="server"
                    NavigateUrl="~/fuel_entry.aspx" CssClass="btn btn-outline-secondary me-2">
                    <i class="fas fa-gas-pump"></i> الوقود
                </asp:HyperLink>
            </div>

        </div>
    </div>

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css" />
    <script src="vendor/bootstrap-5.3.2/js/bootstrap.bundle.min.js"></script>
</asp:Content>
