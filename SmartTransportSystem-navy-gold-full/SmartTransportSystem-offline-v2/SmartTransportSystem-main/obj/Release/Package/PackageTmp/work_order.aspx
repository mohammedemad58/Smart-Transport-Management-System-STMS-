<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" 
    CodeBehind="work_order.aspx.cs" Inherits="car_WebApplication1.work_order" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        /* Print Styles */
        @media print {
            /* Hide buttons and search sections when printing */
            .btn-search, .search-box, .action-btn, .btn-print, .btn-save, .btn-clear,
            .modal, .modal-footer, .modal-header, .modal-dialog,
            .section-header i, .action-btn, .btn, button {
                display: none !important;
            }
            
            /* Remove background colors for printing */
            .result-box, .search-box, .container, body {
                background-color: white !important;
                border: none !important;
                padding: 0 !important;
                margin: 0 !important;
            }
            
            /* Ensure text is black for printing */
            * {
                color: #0f203c !important;
                background: transparent !important;
                box-shadow: none !important;
            }
            
            /* Show borders for tables */
            table, th, td {
                border: 1px solid #ccc !important;
                border-collapse: collapse !important;
            }
            
            /* Hide the search results section */
            #searchResults {
                display: none !important;
            }
            
            /* Adjust spacing for print */
            .result-box {
                margin: 0 !important;
                padding: 10px !important;
            }
            
            .page-title {
                font-size: 18pt !important;
                margin-bottom: 10px !important;
            }
            
            .section-header {
                background: none !important;
                border-bottom: 2px solid #0f203c !important;
                margin-top: 15px !important;
            }

        }
        
        /* ===== RTL ARABIC SUPPORT ===== */
        * { direction: rtl; text-align: right; }
        body, html, .container, .container-fluid { direction: rtl; }
        .row { margin-right: 0; margin-left: 0; }
        .col-md-2, .col-md-3, .col-md-4, .col-md-6, .col-md-9, .col-md-12 { float: right; }
        .text-center { text-align: center; }
        .form-label { text-align: right; display: block; }
        .modal-header .btn-close { margin: 0; }
        
        .page-title { color: #0f203c; font-weight: bold; font-size: 28px; margin-bottom: 25px; }
        .search-box { border: 2px solid #0f203c; border-radius: 10px; padding: 20px; background-color: #fff; margin-bottom: 25px; }
        .form-label { font-weight: bold; margin-bottom: 8px; color: #0f203c; font-size: 14px; }
        .btn-search { background-color: #0e2a47; color: #fff; font-weight: bold; height: 45px; font-size: 16px; }
        .btn-search:hover { background-color: #173b60; color: #fff; }
        .result-box { border: 2px solid #0f203c; border-radius: 10px; padding: 25px; margin-top: 20px; background-color: #f8f9fa; }
        .dropdown-custom { text-align: right; direction: rtl; height: 45px; font-size: 15px; }
        .form-control { text-align: right; height: 45px; font-size: 15px; }
        .row-spacing { margin-bottom: 20px; }
        
        .enhanced-dropdown { background: #fff; border: 2px solid #d9e0e8; border-radius: 8px; transition: all 0.3s ease; }
        .enhanced-dropdown:hover { border-color: #0e2a47; }
        .enhanced-dropdown:focus { border-color: #0e2a47; box-shadow: 0 0 0 3px rgba(14,42,71,0.1); }
        
        .section-header { background: linear-gradient(90deg, #0e2a47, #ffffff); padding: 10px 15px; border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #0f203c; font-size: 18px; }
        .section-header i { margin-left: 10px; color: #0e2a47; }
        
        .subscribers-container { background: #f8f9fa; padding: 15px; border-radius: 8px; border: 2px solid #d9e0e8; margin-top: 10px; }
        .selected-items { min-height: 60px; max-height: 200px; overflow-y: auto; background: white; border: 2px solid #d9e0e8; border-radius: 8px; padding: 15px; margin-top: 0; }
        
        .subscriber-tag { display: inline-block; background: linear-gradient(135deg, #1a558f 0%, #0b2e57 100%); color: white; padding: 8px 15px; margin: 5px; border-radius: 30px; font-size: 14px; border: none; box-shadow: 0 2px 4px rgba(15,32,60,0.1); }
        .employee-tag { background: linear-gradient(135deg, #059669 0%, #10b981 100%); }
        .subscriber-tag .remove-item { color: #fff; margin-right: 8px; cursor: pointer; font-weight: bold; opacity: 0.8; transition: opacity 0.2s; }
        .subscriber-tag .remove-item:hover { opacity: 1; color: #ffcccc; }
        
        .table-header { background-color: #0e2a47; color: white; }
        .table-row:hover { background-color: #f1f4f8; }
        .table-alt-row { background-color: #f8f9fa; }
        
        .action-btn { height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease; }
        .action-btn:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }
        .btn-save { background: #059669; color: white; border: none; }
        .btn-print { background: #1d4ed8; color: white; border: none; }
        .btn-clear { background: #d97706; color: #0f203c; border: none; }
        
        .form-control[readonly] { background-color: #eef2f7; opacity: 1; cursor: default; }
        .trip-waiting  { background-color: #d97706; }   /* بانتظار الموافقات */
.trip-pending  { background-color: #4a5d73; }   /* لم تبدأ */
.trip-onroad   { background-color: #1a558f; }   /* في الطريق */
.trip-finished { background-color: #059669; }   /* منتهية */
.trip-broken   { background-color: #dc2626; }   /* معطلة / مرفوض */
        
        .km-warning {
            display: none;
            font-size: 12px;
            margin-top: 5px;
            padding: 5px;
            border-radius: 4px;
        }
        .km-warning.show {
            display: block;
        }
        .km-warning.warning {
            background-color: #fffbeb;
            color: #b45309;
            border: 1px solid #fde68a;
        }
        .km-warning.error {
            background-color: #fef2f2;
            color: #b91c1c;
            border: 1px solid #fecaca;
        }
        .input-error {
            border-color: #dc2626 !important;
        }
        
        .employees-textbox {
            background-color: #fff;
        }

        /* ===== Tab Navigation ===== */
        .nav-tabs-custom {
            border-bottom: 2px solid #d9e0e8;
            margin-bottom: 20px;
            display: flex;
            flex-wrap: wrap;
            justify-content: center;
            gap: 2px;
        }

        .nav-tabs-custom .nav-item {
            margin-bottom: -2px;
        }

        .nav-tabs-custom .nav-link {
            background: transparent;
            border: none;
            color: #4a5d73;
            font-weight: bold;
            padding: 12px 24px;
            border-radius: 0;
            cursor: pointer;
            transition: all 0.3s;
            position: relative;
            font-size: 16px;
        }

        .nav-tabs-custom .nav-link:hover {
            color: #0e2a47;
            background: #f8f9fa;
        }

        .nav-tabs-custom .nav-link.active {
            color: #0e2a47;
            border-bottom: 3px solid #0e2a47;
            background: transparent;
        }

        .tab-content-custom {
            padding: 5px 0;
        }

        .tab-pane-custom {
            display: none;
            animation: fadeInTab 0.4s;
        }

        .tab-pane-custom.active {
            display: block;
        }

        @keyframes fadeInTab {
            from { opacity: 0; transform: translateY(10px); }
            to { opacity: 1; transform: translateY(0); }
        }

        @media (max-width: 768px) {
            .nav-tabs-custom .nav-link {
                font-size: 14px !important;
                padding: 10px 15px !important;
            }
        }

        /* ===== Order / trip status badges ===== */
        .trip-badge { 
            display: inline-block; 
            padding: 4px 12px; 
            border-radius: 16px; 
            font-size: 12px; 
            font-weight: bold; 
            color: white; 
            white-space: nowrap; 
        }
        .trip-waiting  { background-color: #d97706; }   /* برتقالي - بانتظار الموافقات */
        .trip-pending  { background-color: #4a5d73; }   /* رمادي  - لم تبدأ */
        .trip-onroad   { background-color: #1a558f; }   /* أزرق   - في الطريق */
        .trip-finished { background-color: #059669; }   /* أخضر   - منتهية / تمت الموافقة */
        .trip-broken   { background-color: #dc2626; }   /* أحمر   - معطلة / مرفوض */
    </style>

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css"/>

    <div class="container mt-4" dir="rtl">

        <div class="text-center">
            <h2 class="page-title">
                <i class="fas fa-clipboard-list" style="color: #0e2a47; margin-left: 10px;"></i>
                بيانات امر الشغل
            </h2>
        </div>

        <!-- رسائل التنبيه -->
        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

        <!-- Hidden field: the active tab. The server sets it (SetTab) and the script restores it after every postback -->
        <asp:HiddenField ID="hfActiveTab" runat="server" Value="tabSearch" />

        <!-- ===== TABS (type="button" so they never submit the form) ===== -->
        <div class="nav-tabs-custom" id="mainTabs">
            <div class="nav-item">
                <button type="button" class="nav-link active" data-tab="tabSearch">
                    <i class="fas fa-search"></i> البحث
                </button>
            </div>
            <div class="nav-item">
                <button type="button" class="nav-link" data-tab="tabForm">
                    <i class="fas fa-clipboard-list"></i> امر شغل جديد
                </button>
            </div>
        </div>

        <div class="tab-content-custom">

            <!-- ===== TAB 1: SEARCH ===== -->
            <div class="tab-pane-custom active" id="tabSearch">
                <!-- Search Section -->
                <div class="search-box">
                    <h5 class="fw-bold mb-3">
                        <i class="fas fa-search" style="color: #0e2a47; margin-left: 8px;"></i>
                        البحث عن أوامر الشغل
                    </h5>
                    <div class="row g-3">
                        <div class="col-md-4">
                            <label class="form-label">رقم السيارة</label>
                            <asp:TextBox ID="txtSearchCarNumber" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل رقم السيارة للبحث"></asp:TextBox>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">اسم السائق</label>
                            <asp:TextBox ID="txtSearchDriverName" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل اسم السائق للبحث"></asp:TextBox>
                        </div>
                        <div class="col-md-2">
                            <label class="form-label">التاريخ</label>
                            <asp:TextBox ID="txtSearchDate" runat="server" CssClass="form-control enhanced-dropdown" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-md-2 d-flex align-items-end">
                            <asp:Button ID="btnSearchOperations" runat="server" Text="بحث" CssClass="btn btn-search w-100" OnClick="btnSearchOperations_Click" />
                        </div>
                    </div>
                </div>

                <!-- Search Results -->
                <div id="searchResults" runat="server" class="result-box" visible="false">
                    <h5 class="fw-bold mb-3"><i class="fas fa-list" style="color: #0e2a47; margin-left: 8px;"></i>نتائج البحث</h5>
                    <div class="table-responsive">
                       <asp:GridView ID="gvSearchResults" runat="server" CssClass="table table-striped table-bordered table-hover"
    AutoGenerateColumns="false" EmptyDataText="لا توجد نتائج للبحث" 
    OnRowCommand="gvSearchResults_RowCommand"
    GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="mission_id" HeaderText="رقم الأمر" />
                                <asp:BoundField DataField="car_number" HeaderText="رقم السيارة" />
                                <asp:BoundField DataField="mission_date" HeaderText="التاريخ" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="driver_name" HeaderText="اسم السائق" />
                                <asp:BoundField DataField="mission_type" HeaderText="نوع المأمورية" />
                                <asp:BoundField DataField="mission_details" HeaderText="التفاصيل" />
                                <asp:BoundField DataField="kilometer_start" HeaderText="بداية (كم)" />
                                <asp:BoundField DataField="kilometer_end" HeaderText="نهاية (كم)" />
                                <asp:BoundField DataField="distance_display" HeaderText="المسافة" />
                                <%-- Order status: waiting for approvals / rejected / otherwise the trip status --%>
                                <asp:TemplateField HeaderText="حالة الأمر">
                                    <ItemTemplate>
                                        <span class='<%# GetOrderStatusClass(Eval("approval_status"), Eval("trip_status")) %>'>
                                            <%# GetOrderStatusText(Eval("approval_status"), Eval("trip_status")) %>
                                        </span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="إجراءات">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="btnSelect" runat="server" CommandName="SelectOperation" CommandArgument='<%# Eval("mission_id") %>' CssClass="btn btn-sm btn-info">
                                            <i class="fas fa-eye"></i> عرض
                                        </asp:LinkButton>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <HeaderStyle CssClass="table-header" BackColor="#0e2a47" ForeColor="White" />
                            <RowStyle CssClass="table-row" />
                            <AlternatingRowStyle CssClass="table-alt-row" />
                        </asp:GridView>
                    </div>
                </div>
            </div>

            <!-- ===== TAB 2: WORK ORDER FORM ===== -->
            <div class="tab-pane-custom" id="tabForm">
                <!-- Main Form -->
                <div class="result-box">
                    <!-- Basic Data Section -->
                    <div class="section-header"><i class="fas fa-info-circle"></i> البيانات الأساسية</div>

                    <!-- Mission Data Section (ROUTE-FIRST: choose mission type / route before car & driver) -->
                    <div class="row g-3 row-spacing">
                        <div class="col-md-4">
                            <label class="form-label">نوع المأمورية <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlMissionType" runat="server" CssClass="form-control dropdown-custom enhanced-dropdown"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlMissionType_SelectedIndexChanged"
                                onchange="storeCurrentTab();">
                                <asp:ListItem Text="-- اختر نوع المأمورية --" Value="0" Selected="True"></asp:ListItem>
                                <asp:ListItem Text="مأمورية" Value="mission"></asp:ListItem>
                                <asp:ListItem Text="خط" Value="route"></asp:ListItem>
                            </asp:DropDownList>
                        </div>

                        <div class="col-md-4" id="routeDropdownContainer" runat="server" visible="false">
                            <label class="form-label">خط السير <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlRoute" runat="server" CssClass="form-control dropdown-custom enhanced-dropdown"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlRoute_SelectedIndexChanged"
                                DataTextField="display_text" DataValueField="route_id"
                                onchange="storeCurrentTab();">
                                <asp:ListItem Text="-- اختر خط السير --" Value="0" Selected="True"></asp:ListItem>
                            </asp:DropDownList>
                            <div id="routeDescriptionContainer" runat="server" class="mt-2 p-2 bg-light border rounded" visible="false">
                                <asp:Label ID="lblRouteDescription" runat="server" CssClass="text-muted"></asp:Label>
                            </div>
                            <!-- Route distance: filled automatically from routes.KM, the user cannot edit it -->
                            <div class="mt-2">
                                <label class="form-label">مسافة الخط (كم)</label>
                                <asp:TextBox ID="txtRouteKM" runat="server" CssClass="form-control enhanced-dropdown"
                                    ReadOnly="true" BackColor="#F8F9FA" placeholder="--"></asp:TextBox>
                            </div>
                        </div>

                        <div class="col-md-4" id="missionTextContainer" runat="server" visible="false">
                            <label class="form-label">نص المأمورية <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtMissionText" runat="server" CssClass="form-control enhanced-dropdown" placeholder="أدخل نص المأمورية" MaxLength="500"></asp:TextBox>
                        </div>

                        <!-- Subscribers of the selected route: shown automatically, read-only (no picking / adding / editing here) -->
                        <div class="col-md-4" id="subscribersContainer" runat="server" visible="false">
                            <label class="form-label">أسماء المشتركين</label>
                            <div class="subscribers-container">
                                <div id="selectedSubscribersList" class="selected-items">
                                    <asp:Literal ID="litSubscribers" runat="server"></asp:Literal>
                                </div>
                            </div>
                            <asp:HiddenField ID="hdnSelectedSubscribers" runat="server" />
                            <asp:HiddenField ID="hdnSubscribersJson" runat="server" />
                        </div>

                        <!-- Employees Container - visible for "مأمورية" -->
                        <div class="col-md-4" id="employeesContainer" runat="server" visible="false">
                            <label class="form-label">الموظفين <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtEmployees" runat="server" CssClass="form-control enhanced-dropdown employees-textbox" 
                                placeholder="أدخل أسماء الموظفين (افصل بينهم بفاصلة)" TextMode="MultiLine" Rows="3"></asp:TextBox>
                            <div class="invalid-feedback">الرجاء إدخال أسماء الموظفين</div>
                            <small class="form-text text-muted">مثال: أحمد محمد، علي حسين، محمود سامي</small>
                            <asp:HiddenField ID="hdnSelectedEmployees" runat="server" />
                        </div>
                    </div>

                    <div class="row g-3 row-spacing">
                        <div class="col-md-4">
                            <label class="form-label">رقم العربية <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlCarNumber" runat="server" CssClass="form-control dropdown-custom enhanced-dropdown"
                                AppendDataBoundItems="false" DataTextField="full_plate_number" DataValueField="car_number_id"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlCarNumber_SelectedIndexChanged"
                                onchange="storeCurrentTab();">
                            </asp:DropDownList>
                        </div>
                        
                        <div class="col-md-4">
                            <label class="form-label">نوع السيارة</label>
                            <asp:DropDownList ID="ddlCarType" runat="server" CssClass="form-control dropdown-custom enhanced-dropdown"
                                DataTextField="car_type_name" DataValueField="car_type_id" Enabled="false">
                                <asp:ListItem Text="-- اختر نوع السيارة --" Value="0" Selected="True"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">اسم السائق <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlDriverName" runat="server" CssClass="form-control dropdown-custom enhanced-dropdown"
                                DataTextField="driver_name" DataValueField="driver_id" AppendDataBoundItems="true"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlDriverName_SelectedIndexChanged"
                                onchange="storeCurrentTab();">
                                <asp:ListItem Text="-- اختر اسم السائق --" Value="0" Selected="True"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- Vehicle Details -->
                    <div class="row g-3 row-spacing">
                        <div class="col-md-3">
                            <label class="form-label">ماركة السيارة</label>
                            <asp:TextBox ID="txtCarBrand" runat="server" CssClass="form-control enhanced-dropdown" ReadOnly="true" placeholder="--"></asp:TextBox>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">سنة الصنع</label>
                            <asp:TextBox ID="txtModelYear" runat="server" CssClass="form-control enhanced-dropdown" ReadOnly="true" placeholder="--"></asp:TextBox>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">نوع الوقود</label>
                            <asp:TextBox ID="txtFuelType" runat="server" CssClass="form-control enhanced-dropdown" ReadOnly="true" placeholder="--"></asp:TextBox>
                        </div>
                        <div class="col-md-3">
                            <!-- Only the fuel cards assigned to the chosen car are listed here -->
                            <label class="form-label">كارت الوقود</label>
                            <asp:DropDownList ID="ddlFuelCard" runat="server" CssClass="form-control dropdown-custom enhanced-dropdown">
                                <asp:ListItem Text="-- اختر السيارة أولاً --" Value="0" Selected="True"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- Garage location + vehicle user (printed on the paper form) -->
                    <div class="row g-3 row-spacing">
                        <div class="col-md-6">
                            <label class="form-label">مقر جراج المركبة</label>
                            <asp:TextBox ID="txtGarageLocation" runat="server" CssClass="form-control enhanced-dropdown"
                                MaxLength="200" placeholder="أدخل مقر جراج المركبة"></asp:TextBox>
                        </div>
                        <div class="col-md-6">
                            <label class="form-label">مستخدم المركبة</label>
                            <asp:TextBox ID="txtVehicleUser" runat="server" CssClass="form-control enhanced-dropdown"
                                MaxLength="200" placeholder="أدخل اسم مستخدم المركبة"></asp:TextBox>
                        </div>
                    </div>

                   <!-- Time and Distance Section -->
<div class="section-header mt-4"><i class="fas fa-clock"></i> بيانات الوقت والمسافة</div>
<div class="row g-3 row-spacing">
    <div class="col-md-3">
        <label class="form-label">بداية المأمورية</label>
        <asp:TextBox ID="txtStartTime" runat="server" CssClass="form-control time-input enhanced-dropdown" 
            TextMode="DateTimeLocal"></asp:TextBox>
    </div>
    <div class="col-md-3">
        <label class="form-label">وقت العودة</label>
        <asp:TextBox ID="txtReturnTime" runat="server" CssClass="form-control time-input enhanced-dropdown"
            TextMode="DateTimeLocal" ReadOnly="true" BackColor="#F8F9FA"></asp:TextBox>
    </div>
    <div class="col-md-3">
        <label class="form-label">عداد البداية (كم)</label>
        <asp:TextBox ID="txtStartKM" runat="server" CssClass="form-control enhanced-dropdown" 
            placeholder="--" TextMode="Number" step="0.1" min="0" ReadOnly="true" BackColor="#F8F9FA"
            oninput="calculateDistance()"></asp:TextBox>
        <div id="kmWarning" class="km-warning"></div>
    </div>
    <div class="col-md-3">
        <label class="form-label">عداد العودة (كم)</label>
        <asp:TextBox ID="txtEndKM" runat="server" CssClass="form-control enhanced-dropdown" 
            placeholder="--" TextMode="Number" step="0.1" min="0" ReadOnly="true" BackColor="#F8F9FA"
            oninput="calculateDistance()"></asp:TextBox>
    </div>
</div>

<!-- NEW: Distance Display -->
<div class="row g-3 row-spacing mt-2">
    <div class="col-md-12">
        <label class="form-label">المسافة المقطوعة (كم)</label>
        <asp:TextBox ID="txtDistance" runat="server" CssClass="form-control enhanced-dropdown" 
            ReadOnly="true" BackColor="#F8F9FA" placeholder="سيتم حسابها تلقائياً"></asp:TextBox>
    </div>
</div>

                    <!-- Approvals Section (read-only):
                         كاتب الجراج / ملاحظ المركبات / مدير التشغيل approve from their own pages,
                         then the driver starts the trip from the driver page. -->
                    <div class="section-header mt-4"><i class="fas fa-user-check"></i> الموافقات</div>
                    <div class="row g-3 row-spacing">
                        <div class="col-md-12">
                            <asp:Literal ID="litApprovals" runat="server"></asp:Literal>
                        </div>
                    </div>

                    <!-- Hidden Fields -->
                    <asp:HiddenField ID="hdnLastKilometer" runat="server" Value="0" />

                    <!-- Action Buttons -->
                    <div class="row mt-5">
                        <div class="col-md-4 text-center">
                            <asp:Button ID="btnSave" runat="server" Text="تسجيل" CssClass="btn action-btn btn-save w-100" 
                                OnClick="btnSave_Click" OnClientClick="return validateAllFields();" />
                        </div>
                        <div class="col-md-4 text-center">
                            <asp:Button ID="btnPrint" runat="server" Text="طباعة" CssClass="btn action-btn btn-print w-100" 
                                OnClick="btnPrint_Click" />
                        </div>
                        <div class="col-md-4 text-center">
                            <asp:Button ID="btnClear" runat="server" Text="امر شغل جديد" CssClass="btn action-btn btn-clear w-100" 
                                OnClick="btnClear_Click" OnClientClick="return confirm('هل أنت متأكد من مسح جميع البيانات؟');" />
                        </div>
                    </div>
                </div>
            </div>

        </div><!-- /.tab-content-custom -->
    </div>

   <script type="text/javascript">

    // @ts-nocheck
    // (the line above silences the editor's TypeScript-style warnings such as
    //  "Property 'value' does not exist on type 'HTMLElement'" - they have no runtime effect)

    // ==================== GLOBAL STATE (declared up-front so the server scripts can safely assign to them) ====================
    var selectedSubscribers = window.selectedSubscribers || [];   // kept only so server scripts can assign to it (subscribers are read-only now)
    var selectedEmployees = window.selectedEmployees || [];       // legacy (employees are a plain textbox now)
    var routeSubscribers = window.routeSubscribers || [];         // subscribers of the selected route (filled by the server)

    // Null-safe element lookup
    function getEl(id) {
        return document.getElementById(id);
    }

    // Legacy no-op functions: the server (ClearForm / BindSelectedEmployees) calls these.
    function updateEmployeesList() { }
    function updateEmployeesHiddenField() { }

    // ==================== SUBSCRIBERS (READ-ONLY) ====================
    // The subscribers of the selected route are rendered by the server (litSubscribers) and their ids are
    // stored in hdnSelectedSubscribers by the server. Nothing can be picked, added or edited on this page.
    // These no-op functions stay only because server-registered scripts still call them by name.
    function loadSubscribersDropdown() { }
    function restoreSelectedSubscribers() { }
    function addSelectedSubscriber() { }
    function removeSubscriber(id) { }
    function updateSubscribersList() { }
    function updateHiddenField() { }

    // ==================== KILOMETER VALIDATION & DISTANCE ====================

    // Calculates the "المسافة المقطوعة" (End KM - Start KM) live as the user types
    function calculateDistance() {
        var startField = getEl('<%= txtStartKM.ClientID %>');
        var endField = getEl('<%= txtEndKM.ClientID %>');
        var distanceField = getEl('<%= txtDistance.ClientID %>');

        if (!startField || !endField || !distanceField) return;

        var startVal = parseFloat(startField.value) || 0;
        var endVal = parseFloat(endField.value) || 0;

        if (startVal > 0 && endVal > 0) {
            var diff = endVal - startVal;
            if (diff < 0) {
                distanceField.value = "خطأ في القراءة (العداد أقل)";
                distanceField.style.color = "#dc2626"; // Red
            } else {
                distanceField.value = diff.toFixed(2);
                distanceField.style.color = "#059669"; // Green
            }
        } else {
            distanceField.value = "";
            distanceField.style.color = "";
        }
    }

    function validateStartKM() {
        const startKM = getEl('<%= txtStartKM.ClientID %>');
        const warningSpan = getEl('kmWarning');
    const lastKMHidden = getEl('<%= hdnLastKilometer.ClientID %>');

    if (!startKM || !startKM.value) {
        if (warningSpan) {
            warningSpan.style.display = 'none';
            warningSpan.innerHTML = '';
        }
        return true;
    }

    if (lastKMHidden && lastKMHidden.value && parseFloat(lastKMHidden.value) > 0) {
        const startValue = parseFloat(startKM.value);
        const lastValue = parseFloat(lastKMHidden.value);

        if (startValue < lastValue) {
            if (warningSpan) {
                warningSpan.style.display = 'block';
                warningSpan.className = 'km-warning error show';
                warningSpan.innerHTML = '⚠️ تحذير: عداد البداية (' + startValue + ' كم) أقل من آخر عداد مسجل (' + lastValue + ' كم)';
            }
            startKM.style.borderColor = '#dc2626';
            return false;
        } else if (startValue > lastValue + 5000) {
            if (warningSpan) {
                warningSpan.style.display = 'block';
                warningSpan.className = 'km-warning warning show';
                warningSpan.innerHTML = '⚠️ تنبيه: عداد البداية (' + startValue + ' كم) أعلى بكثير من آخر عداد مسجل (' + lastValue + ' كم)';
            }
            startKM.style.borderColor = '#d97706';
            return true;
        } else {
            if (warningSpan) {
                warningSpan.style.display = 'none';
                warningSpan.innerHTML = '';
            }
            startKM.style.borderColor = '';
            return true;
        }
    }
    return true;
}

// ==================== VALIDATION FUNCTIONS ====================

function validateAllFields() {
    const missionTypeEl = getEl('<%= ddlMissionType.ClientID %>');
        const carNumberEl = getEl('<%= ddlCarNumber.ClientID %>');
        const driverEl = getEl('<%= ddlDriverName.ClientID %>');
        const employeesText = getEl('<%= txtEmployees.ClientID %>');   // null when not rendered

        const missionType = missionTypeEl ? missionTypeEl.value : '';
        const carNumber = carNumberEl ? carNumberEl.value : '';
        const driver = driverEl ? driverEl.value : '';

        if (!carNumber || carNumber === '0') { alert('الرجاء اختيار رقم العربية'); return false; }
        if (!missionType || missionType === '0') { alert('الرجاء اختيار نوع المأمورية'); return false; }
        if (!driver || driver === '0') { alert('الرجاء اختيار اسم السائق'); return false; }

        if (missionType === 'route') {
            const routeEl = getEl('<%= ddlRoute.ClientID %>');
            const route = routeEl ? routeEl.value : '';
            if (!route || route === '0') { alert('الرجاء اختيار خط السير'); return false; }
            // subscribers are filled automatically by the server - nothing to check here
        } else if (missionType === 'mission') {
            const missionTextEl = getEl('<%= txtMissionText.ClientID %>');
            const missionText = missionTextEl ? missionTextEl.value : '';
            if (!missionText.trim()) { alert('الرجاء إدخال نص المأمورية'); return false; }
            if (employeesText && !employeesText.value.trim()) { alert('الرجاء إدخال الموظفين'); return false; }
        }

        return true;
    }

    // ==================== TAB SWITCHING ====================

    function activateTab(tabId) {
        var tabs = document.querySelectorAll('.nav-tabs-custom .nav-link');
        var panes = document.querySelectorAll('.tab-pane-custom');

        tabs.forEach(function (t) { t.classList.remove('active'); });
        panes.forEach(function (p) { p.classList.remove('active'); });

        tabs.forEach(function (tab) {
            if (tab.getAttribute('data-tab') === tabId) {
                tab.classList.add('active');
            }
        });

        var targetPane = getEl(tabId);
        if (targetPane) targetPane.classList.add('active');

        var activeTabField = getEl('<%= hfActiveTab.ClientID %>');
        if (activeTabField) activeTabField.value = tabId;
    }

    // Store current tab before any postback
    function storeCurrentTab() {
        var activeTabField = getEl('<%= hfActiveTab.ClientID %>');
        if (activeTabField) {
            var tabs = document.querySelectorAll('.nav-tabs-custom .nav-link');
            tabs.forEach(function (tab) {
                if (tab.classList.contains('active')) {
                    activeTabField.value = tab.getAttribute('data-tab');
                }
            });
        }
        return true;
    }

    // ==================== INITIALIZATION ====================

    document.addEventListener('DOMContentLoaded', function () {
        // Calculate distance immediately on page load (in case a saved order is shown)
        calculateDistance();

        // Start KM validation is optional now - only validate if field has value
        const startKM = getEl('<%= txtStartKM.ClientID %>');
        if (startKM) {
            startKM.addEventListener('blur', function () {
                if (startKM.value) {
                    validateStartKM();
                }
            });
            startKM.addEventListener('input', function () {
                const warningSpan = getEl('kmWarning');
                if (warningSpan) {
                    warningSpan.style.display = 'none';
                }
                this.style.borderColor = '';
                calculateDistance();   // <-- Update distance live
            });
        }

        // End KM - recalculate distance live
        const endKM = getEl('<%= txtEndKM.ClientID %>');
        if (endKM) {
            endKM.addEventListener('input', calculateDistance);
        }

        // Tab click handlers
        var tabs = document.querySelectorAll('.nav-tabs-custom .nav-link');
        var activeTabField = getEl('<%= hfActiveTab.ClientID %>');

        tabs.forEach(function (tab) {
            tab.addEventListener('click', function (e) {
                e.preventDefault();
                activateTab(this.getAttribute('data-tab'));
            });
        });

        // Restore the active tab after a postback.
        // The server decides it (SetTab in the code-behind); the user's clicks update it too.
        if (activeTabField && activeTabField.value) {
            activateTab(activeTabField.value);
        }

        // Store current tab before any postback via form submit
        var forms = document.getElementsByTagName('form');
        if (forms.length > 0) {
            forms[0].addEventListener('submit', function () {
                storeCurrentTab();
            });
        }

        // Also store when dropdowns change (for AutoPostBack)
        var dropdowns = document.querySelectorAll('select[onchange*="storeCurrentTab"]');
        dropdowns.forEach(function (ddl) {
            ddl.addEventListener('change', function () {
                storeCurrentTab();
            });
        });
    });

if (typeof Sys !== 'undefined' && Sys.Application) {
    Sys.Application.add_load(function () {
        calculateDistance(); // <-- Re-run after partial postbacks
    });
}
</script>

</asp:Content>
