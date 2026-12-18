<%@ Page Language="C#" AutoEventWireup="true" MasterPageFile="~/Site.master" 
    CodeBehind="DriverTripEntry.aspx.cs" Inherits="car_WebApplication1.DriverTripEntry" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        .page-title { font-weight: bold; color: #0f203c; font-size: 28px; margin-bottom: 25px; }
        .result-box { border: 2px solid #0f203c; border-radius: 14px; padding: 25px; margin-top: 20px; background-color: #f8f9fa; }
        .form-label { font-weight: bold; margin-bottom: 8px; color: #0f203c; font-size: 14px; }
        .form-control { text-align: right; height: 45px; font-size: 15px; }
        .enhanced-dropdown { background: #fff; border: 2px solid #d9e0e8; border-radius: 8px; transition: all 0.3s ease; padding: 0 10px; }
        .enhanced-dropdown:focus { border-color: #0e2a47; box-shadow: 0 0 0 3px rgba(14,42,71,0.1); outline: none; }
        .section-header { background: linear-gradient(90deg, #0e2a47, #ffffff); padding: 10px 15px; border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #0f203c; font-size: 18px; }
        .section-header i { margin-left: 10px; color: #0e2a47; }

        .btn-save { background: #059669; color: white; border: none; height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-save:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }
        .btn-clear { background: #4a5d73; color: white; border: none; height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-clear:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }
        .btn-cancel { background: #dc2626; color: white; border: none; height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-cancel:hover { background: #b91c1c; transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }

        /* ===== Trip action buttons ===== */
        .btn-start { background: #059669; color: white; border: none; height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-end   { background: #1a558f; color: white; border: none; height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-break { background: #d97706; color: #0f203c; border: none; height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .btn-start:hover:enabled, .btn-end:hover:enabled, .btn-break:hover:enabled { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }
        .btn-start:disabled, .btn-end:disabled, .btn-break:disabled { opacity: 0.45; cursor: not-allowed; }

        /* ===== Trip status badges ===== */
        .trip-badge { display: inline-block; padding: 5px 14px; border-radius: 20px; font-size: 13px; font-weight: bold; color: white; }
        .trip-pending  { background-color: #4a5d73; }
        .trip-onroad   { background-color: #1a558f; }
        .trip-finished { background-color: #059669; }
        .trip-broken   { background-color: #dc2626; }

        .info-card { background: #eaf6fc; border-right: 4px solid #0e2a47; padding: 15px; border-radius: 8px; margin-bottom: 20px; }
        .driver-info { font-size: 16px; margin-bottom: 10px; }
        .driver-info strong { color: #0e2a47; }
        .readonly-field { background-color: #eef2f7; }
        .table-header { background-color: #0e2a47; color: white; }
        .table-row:hover { background-color: #f1f4f8; }
        .table-alt-row { background-color: #f8f9fa; }
        .me-2 { margin-left: 8px; }
        .mt-2 { margin-top: 10px; }
        .mt-3 { margin-top: 15px; }
        .mb-4 { margin-bottom: 20px; }
        .w-100 { width: 100%; }
        .text-center { text-align: center; }
        .d-flex { display: flex; }
        .align-items-end { align-items: flex-end; }
        .alert { padding: 12px 20px; border-radius: 8px; margin-bottom: 20px; }
        .alert-danger { background-color: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; }
        .alert-success { background-color: #ecfdf5; color: #047857; border: 1px solid #a7f3d0; }
        .alert-warning { background-color: #fffbeb; color: #b45309; border: 1px solid #fde68a; }
        .alert-info { background-color: #dbeafe; color: #0b2e57; border: 1px solid #bfdbfe; }
        .d-block { display: block; }
        .text-danger { color: #dc2626; }
        .text-muted { color: #4a5d73; }
    </style>

    <div class="container mt-4" dir="rtl">

        <div class="text-center">
            <h2 class="page-title">
                <i class="fas fa-truck-moving" style="color: #0e2a47; margin-left: 10px;"></i>
                تسجيل بيانات الرحلة
            </h2>
        </div>

        <!-- رسائل -->
        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblWarning" runat="server" CssClass="alert alert-warning text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblInfo" runat="server" CssClass="alert alert-info text-center d-block" Visible="false"></asp:Label>

        <!-- الاستعلام -->
        <!-- Driver account: mission-number and driver-name are hidden by the code-behind.
             The car dropdown only CHOOSES a car (no auto search); the search button applies it. -->
        <div class="result-box mb-4">
            <div id="searchHeader" runat="server" class="section-header">
                <i class="fas fa-search"></i> بحث عن المأموريات
            </div>
            
            <div class="row g-3">
                <div id="colMissionNumber" runat="server" class="col-md-4">
                    <label class="form-label">رقم المأمورية</label>
                    <asp:TextBox ID="txtMissionNumberSearch" runat="server" CssClass="form-control enhanced-dropdown" 
                        placeholder="أدخل رقم المأمورية" TextMode="Number" min="1" step="1"></asp:TextBox>
                </div>
                <div id="colDriverName" runat="server" class="col-md-4">
                    <label class="form-label">اسم السائق <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtDriverNameSearch" runat="server" CssClass="form-control enhanced-dropdown" 
                        placeholder="أدخل اسم السائق"
                        AutoPostBack="true" CausesValidation="false"
                        OnTextChanged="txtDriverNameSearch_TextChanged"></asp:TextBox>
                    <asp:RequiredFieldValidator ID="rfvDriverName" runat="server" 
                        ControlToValidate="txtDriverNameSearch" 
                        ValidationGroup="Search"
                        ErrorMessage="الرجاء إدخال اسم السائق"
                        CssClass="text-danger" Display="Dynamic" />
                </div>

                <!-- السيارة: only the cars of this driver, choose only -->
                <div id="colCar" runat="server" class="col-md-4" visible="false">
                    <label class="form-label">السيارة</label>
                    <asp:DropDownList ID="ddlCar" runat="server" CssClass="form-control enhanced-dropdown"></asp:DropDownList>
                </div>

                <div class="col-md-4 d-flex align-items-end">
                    <asp:Button ID="btnSearch" runat="server" Text="بحث" CssClass="btn btn-save w-100 me-2" 
                        OnClick="btnSearch_Click" ValidationGroup="Search" />
                
                </div>
            </div>
            
            <div id="rowSearchNote" runat="server" class="row g-3 mt-2">
                <div class="col-md-12">
                    <small class="text-muted">ملاحظة: اكتب اسم السائق فتظهر سياراته فقط، اختر السيارة ثم اضغط بحث. رقم المأمورية اختياري. تظهر كل المأموريات التي لم تنته رحلتها مهما كان تاريخها.</small>
                </div>
            </div>
        </div>

        <!-- قائمة المأموريات -->
        <div id="workOrdersPanel" runat="server" class="result-box mb-4" visible="false">
            <div class="section-header">
                <i class="fas fa-list"></i> المأموريات
            </div>
            
            <div class="table-responsive">
                <asp:GridView ID="gvWorkOrders" runat="server" 
                    CssClass="table table-striped table-bordered table-hover"
                    AutoGenerateColumns="false"
                    EmptyDataText="لا توجد مأموريات"
                    OnRowCommand="gvWorkOrders_RowCommand"
                    GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="mission_id" HeaderText="رقم المأمورية" />
                        <asp:BoundField DataField="driver_name" HeaderText="اسم السائق" />
                        <asp:BoundField DataField="car_number" HeaderText="رقم السيارة" />
                        <asp:BoundField DataField="mission_type" HeaderText="نوع المأمورية" />
                        <asp:BoundField DataField="order_date" HeaderText="تاريخ الأمر" DataFormatString="{0:yyyy-MM-dd}" />
                        <asp:TemplateField HeaderText="حالة الرحلة">
                            <ItemTemplate>
                                <span class='<%# GetStatusClass(Eval("trip_status")) %>'><%# GetStatusText(Eval("trip_status")) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="إجراءات">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnSelect" runat="server" 
                                    CommandName="SelectMission" 
                                    CommandArgument='<%# Eval("mission_id") %>'
                                    CssClass="btn btn-success btn-sm"
                                    CausesValidation="false">
                                    <i class="fas fa-edit"></i> إدارة الرحلة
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
        </div>

        <!-- معلومات المأمورية -->
        <div id="missionInfo" runat="server" class="result-box mb-4" visible="false">
            <div class="section-header">
                <i class="fas fa-info-circle"></i> معلومات المأمورية
            </div>
            
            <div class="info-card">
                <div class="driver-info">
                    <strong>حالة الرحلة:</strong> <asp:Label ID="lblTripStatus" runat="server" Text="" CssClass="trip-badge trip-pending"></asp:Label>
                </div>
                <div class="driver-info">
                    <strong>تاريخ أمر الشغل:</strong> <asp:Label ID="lblWorkOrderDate" runat="server" Text=""></asp:Label>
                </div>
                <div class="driver-info">
                    <strong>رقم السيارة:</strong> <asp:TextBox ID="txtCarNumber" runat="server" CssClass="form-control enhanced-dropdown" 
                        ReadOnly="true" BackColor="#eef2f7" style="display: inline-block; width: auto;"></asp:TextBox>
                </div>
                <div class="driver-info">
                    <strong>السائق:</strong> <asp:Label ID="lblDriverName" runat="server" Text="" style="font-weight: normal;"></asp:Label>
                </div>
                <div class="driver-info">
                    <strong>نوع المأمورية:</strong> <asp:Label ID="lblMissionType" runat="server" Text="" style="font-weight: normal;"></asp:Label>
                </div>
                <div class="driver-info">
                    <strong>التفاصيل:</strong> <asp:Label ID="lblMissionDetails" runat="server" Text="" style="font-weight: normal;"></asp:Label>
                </div>
            </div>
            
            <!-- بيانات الوقت والمسافة -->
            <div class="section-header mt-3">
                <i class="fas fa-clock"></i> بيانات الوقت والمسافة
            </div>
            
            <div class="row g-3">
                <div class="col-md-6">
                    <label class="form-label">بداية الرحلة</label>
                    <asp:TextBox ID="txtStartTime" runat="server" CssClass="form-control enhanced-dropdown readonly-field" 
                        TextMode="DateTimeLocal" ReadOnly="true" BackColor="#F8F9FA"></asp:TextBox>
                </div>
                <div class="col-md-6">
                    <label class="form-label">وقت العودة</label>
                    <asp:TextBox ID="txtReturnTime" runat="server" CssClass="form-control enhanced-dropdown readonly-field" 
                        TextMode="DateTimeLocal" ReadOnly="true" BackColor="#F8F9FA"></asp:TextBox>
                </div>
            </div>
            
            <div class="row g-3 mt-2">
                <div class="col-md-6">
                    <label class="form-label">عداد البداية (كم)</label>
                    <asp:TextBox ID="txtStartKM" runat="server" CssClass="form-control enhanced-dropdown readonly-field" 
                        placeholder="عداد البداية" TextMode="Number" step="0.1" min="0" ReadOnly="true" BackColor="#F8F9FA"></asp:TextBox>
                </div>
                <div class="col-md-6">
                    <label class="form-label">عداد العودة (كم) <span class="text-danger">* عند إنهاء الرحلة</span></label>
                    <asp:TextBox ID="txtEndKM" runat="server" CssClass="form-control enhanced-dropdown" 
                        placeholder="أدخل عداد العودة ثم اضغط إنهاء الرحلة" TextMode="Number" step="0.1" min="0"></asp:TextBox>
                </div>
            </div>
            
            <!-- أزرار الرحلة -->
            <div class="row g-3 mt-4">
                <div class="col-md-3">
                    <asp:Button ID="btnStartTrip" runat="server" Text="بدء الرحلة" CssClass="btn btn-start w-100" 
                        OnClick="btnStartTrip_Click" CausesValidation="false"
                        OnClientClick="return confirm('هل تريد بدء الرحلة الآن؟');" />
                </div>
                <div class="col-md-3">
                    <asp:Button ID="btnBreakdown" runat="server" Text="تسجيل عطل" CssClass="btn btn-break w-100" 
                        OnClick="btnBreakdown_Click" CausesValidation="false"
                        OnClientClick="return confirm('هل تريد تسجيل أن الرحلة معطلة؟');" />
                </div>
                <div class="col-md-3">
                    <asp:Button ID="btnEndTrip" runat="server" Text="إنهاء الرحلة" CssClass="btn btn-end w-100" 
                        OnClick="btnEndTrip_Click" CausesValidation="false"
                        OnClientClick="return validateEndTrip();" />
                </div>
                <div class="col-md-3">
                    <asp:Button ID="btnCancel" runat="server" Text="إلغاء" CssClass="btn btn-cancel w-100" 
                        OnClick="btnCancel_Click" CausesValidation="false" />
                </div>
            </div>
        </div>

    </div>

    <script type="text/javascript">
        // @ts-nocheck
        function validateEndTrip() {
            var endInput = document.getElementById('<%= txtEndKM.ClientID %>');
            var startInput = document.getElementById('<%= txtStartKM.ClientID %>');

            if (endInput.readOnly) {
                alert('لا يمكن تعديل عداد العودة في هذه الحالة');
                return false;
            }

            var endKM = endInput.value.trim();
            var startKM = startInput.value.trim();

            if (!endKM || parseFloat(endKM) <= 0) {
                alert('الرجاء إدخال عداد العودة قبل إنهاء الرحلة');
                return false;
            }

            // Check decimal places (max 2)
            var parts = endKM.split('.');
            if (parts.length > 1 && parts[1].length > 2) {
                alert('عداد العودة يقبل منزلتين عشريتين فقط');
                return false;
            }

            if (startKM && parseFloat(startKM) > 0 && parseFloat(endKM) <= parseFloat(startKM)) {
                alert('عداد العودة يجب أن يكون أكبر من عداد البداية');
                return false;
            }

            return confirm('هل تريد إنهاء الرحلة الآن؟ لن يمكن تعديلها بعد ذلك.');
        }
    </script>

</asp:Content>