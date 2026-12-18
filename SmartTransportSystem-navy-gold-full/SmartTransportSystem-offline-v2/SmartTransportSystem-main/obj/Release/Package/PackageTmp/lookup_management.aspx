<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="lookup_management.aspx.cs" Inherits="car_WebApplication1.lookup_management" MasterPageFile="~/Site.master" %>
<%@ Import Namespace="System.Data" %>
<%@ Import Namespace="System.Globalization" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    
    <style>
        .routes-wrap { overflow-x: auto; width: 100%; }
        .routes-grid { width: 100%; min-width: 1200px; table-layout: fixed; border-collapse: collapse; }
        .routes-grid th { background: #0a1f35; color: #fff; padding: 10px 6px; font-size: 13px; text-align: center; }
        .routes-grid td { padding: 8px 6px; text-align: center; border-bottom: 1px solid #d9e0e8;
                          vertical-align: middle; word-wrap: break-word; overflow-wrap: anywhere; font-size: 13px; }
        .routes-grid .inline-input { width: 100%; min-width: 0; box-sizing: border-box; }
        .routes-grid .act a { display: inline-block; margin: 2px; text-decoration: none; }
        
        .lookup-container { padding: 20px; direction: rtl; }
        .lookup-header { background: linear-gradient(135deg, #0a1f35 0%, #0e2a47 100%); color: white; padding: 15px; border-radius: 10px; margin-bottom: 25px; text-align: center; }
        .lookup-header h2 { margin: 0; font-weight: bold; }
        
        .lookup-tabs { display: flex; flex-wrap: wrap; gap: 10px; margin-bottom: 25px; border-bottom: 2px solid #d9e0e8; padding-bottom: 10px; }
        .lookup-tab-btn { background: #f8f9fa; border: none; padding: 10px 20px; border-radius: 8px; cursor: pointer; font-weight: bold; transition: all 0.3s; color: #4a5d73; }
        .lookup-tab-btn:hover { background: #eef2f7; }
        .lookup-tab-btn.active { background: #0a1f35; color: white; }
        
        .lookup-section { display: none; animation: fadeIn 0.3s; }
        .lookup-section.active { display: block; }
        @keyframes fadeIn { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: translateY(0); } }
        
        .card { border: 1px solid #d9e0e8; border-radius: 10px; box-shadow: 0 2px 4px rgba(15,32,60,0.1); margin-bottom: 20px; }
        .card-header { background: #f8f9fa; padding: 15px; border-bottom: 1px solid #d9e0e8; font-weight: bold; font-size: 18px; border-radius: 10px 10px 0 0; }
        .card-body { padding: 20px; }
        
        .form-group { margin-bottom: 15px; }
        .form-label { font-weight: bold; margin-bottom: 5px; display: block; }
        .required:after { content: " *"; color: #0a1f35; }
        
        .btn-primary { background: #0a1f35; border: none; padding: 8px 20px; border-radius: 6px; color: white; font-weight: bold; cursor: pointer; }
        .btn-primary:hover { background: #0e2a47; }
        .btn-secondary { background: #4a5d73; border: none; padding: 8px 20px; border-radius: 6px; color: white; cursor: pointer; }
        .btn-danger { background: #dc2626; border: none; padding: 6px 12px; border-radius: 4px; color: white; cursor: pointer; font-size: 12px; }
        .btn-success { background: #059669; border: none; padding: 6px 12px; border-radius: 4px; color: white; cursor: pointer; font-size: 12px; }
        .btn-warning { background: #d97706; border: none; padding: 6px 12px; border-radius: 4px; color: #0f203c; cursor: pointer; font-size: 12px; }
        
        .lookup-table { width: 100%; border-collapse: collapse; }
        .lookup-table th { background: #0a1f35; color: white; padding: 12px; text-align: center; }
        .lookup-table td { padding: 10px; text-align: center; border-bottom: 1px solid #d9e0e8; vertical-align: middle; }
        .lookup-table tr:hover { background: rgba(10,31,53,0.05); }
        
        .status-badge { display: inline-block; padding: 4px 12px; border-radius: 20px; font-size: 12px; font-weight: bold; }
        .status-active { background: #ecfdf5; color: #047857; }
        .status-inactive { background: #fef2f2; color: #b91c1c; }
        
        .search-box { margin-bottom: 20px; }
        .search-input { width: 100%; padding: 8px 12px; border: 1px solid #cfd8e3; border-radius: 6px; }
        
        .alert { padding: 12px; border-radius: 6px; margin-bottom: 20px; }
        .alert-success { background: #ecfdf5; color: #047857; border: 1px solid #a7f3d0; }
        .alert-danger { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; }
        .alert-info { background: #dbeafe; color: #0b2e57; border: 1px solid #bfdbfe; }
        
        .inline-input { padding: 6px 10px; border: 1px solid #cfd8e3; border-radius: 4px; width: 95%; min-width: 120px; }
        .action-cell { min-width: 120px; white-space: nowrap; }
        
        .row { display: flex; flex-wrap: wrap; gap: 15px; }
        .col-md-3, .col-md-4, .col-md-6, .col-md-8, .col-md-12 { flex: 1; min-width: 200px; }
        .w-100 { width: 100%; }
        
        .pagination-row { margin-top: 15px; text-align: center; }
        
        .card-number-display { font-size: 1.1rem; font-weight: bold; color: #0e2a47; direction: ltr; text-align: left; font-family: monospace; }
        .card-item { background-color: white; border-radius: 8px; padding: 15px; margin-bottom: 10px; border: 1px solid #d9e0e8; border-right: 3px solid #0e2a47; }
        
        .emp-subtabs { display: flex; gap: 10px; margin-bottom: 20px; }
        .emp-subtab-btn { background: #f8f9fa; border: 1px solid #d9e0e8; padding: 8px 24px; border-radius: 8px; cursor: pointer; font-weight: bold; color: #4a5d73; }
        .emp-subtab-btn.active { background: #0a1f35; border-color: #0a1f35; color: #fff; }

        @media (max-width: 768px) {
            .lookup-table { font-size: 12px; }
            .inline-input { width: 100%; min-width: auto; }
            .action-cell { min-width: auto; }
        }
    </style>
    
    <div class="lookup-container">
        
        <div class="lookup-header">
            <h2><i class="fas fa-database"></i> إدارة القوائم الرئيسية</h2>
            <p>إدارة أنواع السيارات، سنة الصنع، الكروت، الموظفين، المسارات، وغيرها</p>
        </div>
        
        <asp:Label ID="lblMessage" runat="server" CssClass="alert" Visible="false"></asp:Label>
        <asp:HiddenField ID="hdnCurrentTab" runat="server" Value="carTypes" />
        
        <div class="lookup-tabs">
            <button type="button" class="lookup-tab-btn" data-tab="carTypes" onclick="showTab('carTypes')">أنواع السيارات</button>
            <button type="button" class="lookup-tab-btn" data-tab="carModels" onclick="showTab('carModels')">سنة الصنع</button>
            <button type="button" class="lookup-tab-btn" data-tab="carBodyTypes" onclick="showTab('carBodyTypes')">هياكل السيارات</button>
            <button type="button" class="lookup-tab-btn" data-tab="carStatus" onclick="showTab('carStatus')">حالات السيارة</button>
            <button type="button" class="lookup-tab-btn" data-tab="trafficUnits" onclick="showTab('trafficUnits')">وحدات المرور</button>
            <button type="button" class="lookup-tab-btn" data-tab="fuelTypes" onclick="showTab('fuelTypes')">أنواع الوقود</button>
            <button type="button" class="lookup-tab-btn" data-tab="fuelPrices" onclick="showTab('fuelPrices')">اسعار الوقود والغاز</button>
            <button type="button" class="lookup-tab-btn" data-tab="licenseTypes" onclick="showTab('licenseTypes')">أنواع الترخيص</button>
            <button type="button" class="lookup-tab-btn" data-tab="insuranceCompanies" onclick="showTab('insuranceCompanies')">شركات التأمين</button>
            <button type="button" class="lookup-tab-btn" data-tab="violationTypes" onclick="showTab('violationTypes')">أنواع المخالفات</button>
            <button type="button" class="lookup-tab-btn" data-tab="cardsManagement" onclick="showTab('cardsManagement')">إدارة الكروت</button>  
            <button type="button" class="lookup-tab-btn" data-tab="employees" onclick="showTab('employees')">الموظفين</button>
            <button type="button" class="lookup-tab-btn" data-tab="routesManagement" onclick="showTab('routesManagement')">إدارة المسارات</button>
            <button type="button" class="lookup-tab-btn" data-tab="systemJobs" onclick="showTab('systemJobs')">مهن النظام</button>
        </div>
        
        <!-- Car Types Section -->
        <div id="carTypesSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة نوع سيارة جديد</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label required">العلامة التجارية</label>
                                <asp:TextBox ID="txtCarBrand" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label required">موديل السيارة</label>
                                <asp:TextBox ID="txtCarTypeName" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddCarType" runat="server" Text="إضافة نوع سيارة" CssClass="btn-primary w-100" OnClick="BtnAddCarType_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة أنواع السيارات</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchCarType" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchCarType_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvCarTypes" runat="server" AutoGenerateColumns="false" CssClass="lookup-table" 
                        OnRowCommand="GvCarTypes_RowCommand" OnRowEditing="GvCarTypes_RowEditing" OnRowCancelingEdit="GvCarTypes_RowCancelingEdit"
                        OnRowUpdating="GvCarTypes_RowUpdating" DataKeyNames="car_type_id" AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvCarTypes_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="car_brand" HeaderText="العلامة التجارية" />
                            <asp:BoundField DataField="car_type_name" HeaderText="موديل السيارة" />
                            <asp:BoundField DataField="full_name" HeaderText="الاسم الكامل" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("car_type_id") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("car_type_id") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditBrand" runat="server" Text='<%# Eval("car_brand") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:TextBox ID="txtEditName" runat="server" Text='<%# Eval("car_type_name") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>
        
        <!-- Car Models Section -->
        <div id="carModelsSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة سنة صنع جديدة</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-8">
                            <div class="form-group">
                                <label class="form-label required">سنة الصنع</label>
                                <asp:TextBox ID="txtModelYear" runat="server" CssClass="form-control" TextMode="Number" placeholder="مثل: 2023"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddModel" runat="server" Text="إضافة سنة" CssClass="btn-primary w-100" OnClick="BtnAddModel_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة سنوات الصنع</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchModel" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchModel_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvModels" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvModels_RowCommand" OnRowEditing="GvModels_RowEditing" OnRowCancelingEdit="GvModels_RowCancelingEdit"
                        OnRowUpdating="GvModels_RowUpdating" DataKeyNames="year_id" AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvModels_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="40px" ReadOnly="true" />
                            <asp:BoundField DataField="year_value" HeaderText="سنة الصنع" />
                            <asp:TemplateField HeaderText="الحالة" ItemStyle-Width="80px">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات" ItemStyle-Width="150px">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("year_id") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("year_id") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditYear" runat="server" Text='<%# Eval("year_value") %>' CssClass="inline-input" Width="100px" TextMode="Number"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>

        <!-- Car Body Types Section -->
        <div id="carBodyTypesSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة هيكل سيارة جديد</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-8">
                            <div class="form-group">
                                <label class="form-label required">اسم هيكل السيارة</label>
                                <asp:TextBox ID="txtCarBodyTypeName" runat="server" CssClass="form-control" placeholder="مثل: سيدان، دفع رباعي، هاتشباك"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddCarBodyType" runat="server" Text="إضافة هيكل" CssClass="btn-primary w-100" OnClick="BtnAddCarBodyType_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة هياكل السيارات</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchCarBodyType" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchCarBodyType_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvCarBodyTypes" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvCarBodyTypes_RowCommand" OnRowEditing="GvCarBodyTypes_RowEditing" OnRowCancelingEdit="GvCarBodyTypes_RowCancelingEdit"
                        OnRowUpdating="GvCarBodyTypes_RowUpdating" DataKeyNames="body_id" AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvCarBodyTypes_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="40px" ReadOnly="true" />
                            <asp:BoundField DataField="body_type_name" HeaderText="هيكل السيارة" />
                            <asp:TemplateField HeaderText="الحالة" ItemStyle-Width="80px">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات" ItemStyle-Width="150px">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("body_id") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("body_id") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditCarBodyType" runat="server" Text='<%# Eval("body_type_name") %>' CssClass="inline-input" Width="120px"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>
        
        <!-- Car Status Section -->
        <div id="carStatusSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة حالة سيارة جديدة</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label required">حالة السيارة</label>
                                <asp:TextBox ID="txtStatusName" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddStatus" runat="server" Text="إضافة حالة" CssClass="btn-primary w-100" OnClick="BtnAddStatus_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة حالات السيارة</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchStatus" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchStatus_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvStatus" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvStatus_RowCommand" OnRowEditing="GvStatus_RowEditing" OnRowCancelingEdit="GvStatus_RowCancelingEdit"
                        OnRowUpdating="GvStatus_RowUpdating" DataKeyNames="s_id" AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvStatus_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="status" HeaderText="حالة السيارة" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("s_id") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("s_id") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditStatus" runat="server" Text='<%# Eval("status") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>
        
        <!-- Traffic Units Section -->
        <div id="trafficUnitsSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة وحدة مرور جديدة</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label required">اسم وحدة المرور</label>
                                <asp:TextBox ID="txtTrafficUnitName" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddTrafficUnit" runat="server" Text="إضافة وحدة مرور" CssClass="btn-primary w-100" OnClick="BtnAddTrafficUnit_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة وحدات المرور</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchTrafficUnit" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchTrafficUnit_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvTrafficUnits" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvTrafficUnits_RowCommand" OnRowEditing="GvTrafficUnits_RowEditing" OnRowCancelingEdit="GvTrafficUnits_RowCancelingEdit"
                        OnRowUpdating="GvTrafficUnits_RowUpdating" DataKeyNames="id_TF" AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvTrafficUnits_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="name" HeaderText="وحدة المرور" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("id_TF") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("id_TF") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditTrafficUnit" runat="server" Text='<%# Eval("name") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>
        
        <!-- Fuel Types Section -->
        <div id="fuelTypesSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة نوع وقود جديد</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label required">نوع الوقود</label>
                                <asp:TextBox ID="txtFuelTypeName" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddFuelType" runat="server" Text="إضافة نوع وقود" CssClass="btn-primary w-100" OnClick="BtnAddFuelType_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة أنواع الوقود</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchFuelType" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchFuelType_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvFuelTypes" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvFuelTypes_RowCommand" OnRowEditing="GvFuelTypes_RowEditing" OnRowCancelingEdit="GvFuelTypes_RowCancelingEdit"
                        OnRowUpdating="GvFuelTypes_RowUpdating" DataKeyNames="fuel_id" AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvFuelTypes_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="type" HeaderText="نوع الوقود" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("fuel_id") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("fuel_id") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditFuelType" runat="server" Text='<%# Eval("type") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>

        <!-- Fuel Prices Section -->
        <div id="fuelPricesSection" class="lookup-section">
            <div class="card">
                <div class="card-header">
                    <i class="fas fa-gas-pump"></i> أسعار الوقود والغاز الطبيعي
                </div>
                <div class="card-body">
                    <div class="alert alert-info">
                        <i class="fas fa-info-circle"></i> 
                        قم بتحديث أسعار الوقود السائل والغاز الطبيعي هنا. سيتم تطبيق هذه الأسعار تلقائياً عند إدخال تعبئة وقود جديدة.
                    </div>
                    
                    <div class="card mb-3">
                        <div class="card-header" style="background-color: #fffbeb; border-bottom: 2px solid #d97706;">
                            <i class="fas fa-oil-can" style="color: #d97706;"></i> 
                            <strong>أسعار الوقود السائل (بنزين - سولار)</strong>
                        </div>
                        <div class="card-body">
                            <div class="table-responsive">
                                <asp:GridView ID="gvFuelLiquidPrices" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                                    OnRowCommand="GvFuelLiquidPrices_RowCommand" OnRowEditing="GvFuelLiquidPrices_RowEditing" 
                                    OnRowCancelingEdit="GvFuelLiquidPrices_RowCancelingEdit" OnRowUpdating="GvFuelLiquidPrices_RowUpdating"
                                    DataKeyNames="fuel_type_id" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GvFuelLiquidPrices_PageIndexChanging">
                                    <Columns>
                                        <asp:BoundField DataField="fuel_type_name" HeaderText="نوع الوقود" ItemStyle-Width="40%" ReadOnly="true" />
                                        <asp:TemplateField HeaderText="سعر اللتر (ج.ن)" ItemStyle-Width="30%">
                                            <ItemTemplate>
                                                <asp:Label ID="lblPricePerLiter" runat="server" 
                                                    Text='<%# Convert.ToDecimal(Eval("price_per_liter")).ToString("N2") %>'
                                                    CssClass="fw-bold text-primary"></asp:Label>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:TextBox ID="txtEditPricePerLiter" runat="server" 
                                                    Text='<%# Convert.ToDecimal(Eval("price_per_liter")).ToString("N2") %>' 
                                                    CssClass="inline-input" TextMode="Number" step="0.01" min="0"
                                                    Width="100%"></asp:TextBox>
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="الإجراءات" ItemStyle-Width="30%">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" 
                                                    CommandArgument='<%# Eval("fuel_type_id") %>' 
                                                    CssClass="btn-warning" CausesValidation="false">
                                                    <i class="fas fa-edit"></i> تعديل السعر
                                                </asp:LinkButton>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" 
                                                    CssClass="btn-success" CausesValidation="false">
                                                    <i class="fas fa-save"></i> حفظ
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" 
                                                    CssClass="btn-secondary" CausesValidation="false">
                                                    <i class="fas fa-times"></i> إلغاء
                                                </asp:LinkButton>
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                                </asp:GridView>
                            </div>
                        </div>
                    </div>
                    
                    <div class="card">
                        <div class="card-header" style="background-color: #dbeafe; border-bottom: 2px solid #1d4ed8;">
                            <i class="fas fa-fire" style="color: #1d4ed8;"></i> 
                            <strong>أسعار الغاز الطبيعي</strong>
                        </div>
                        <div class="card-body">
                            <div class="table-responsive">
                                <asp:GridView ID="gvGasPrices" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                                    OnRowCommand="GvGasPrices_RowCommand" OnRowEditing="GvGasPrices_RowEditing" 
                                    OnRowCancelingEdit="GvGasPrices_RowCancelingEdit" OnRowUpdating="GvGasPrices_RowUpdating"
                                    DataKeyNames="fuel_type_id" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GvGasPrices_PageIndexChanging">
                                    <Columns>
                                        <asp:BoundField DataField="fuel_type_name" HeaderText="نوع الوقود" ItemStyle-Width="40%" ReadOnly="true" />
                                        <asp:TemplateField HeaderText="سعر المتر المكعب (ج.ن)" ItemStyle-Width="30%">
                                            <ItemTemplate>
                                                <asp:Label ID="lblPricePerCubic" runat="server" 
                                                    Text='<%# Convert.ToDecimal(Eval("price_per_cubic_meter")).ToString("N2") %>'
                                                    CssClass="fw-bold text-success"></asp:Label>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:TextBox ID="txtEditPricePerCubic" runat="server" 
                                                    Text='<%# Convert.ToDecimal(Eval("price_per_cubic_meter")).ToString("N2") %>' 
                                                    CssClass="inline-input" TextMode="Number" step="0.01" min="0"
                                                    Width="100%"></asp:TextBox>
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="الإجراءات" ItemStyle-Width="30%">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" 
                                                    CommandArgument='<%# Eval("fuel_type_id") %>' 
                                                    CssClass="btn-warning" CausesValidation="false">
                                                    <i class="fas fa-edit"></i> تعديل السعر
                                                </asp:LinkButton>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" 
                                                    CssClass="btn-success" CausesValidation="false">
                                                    <i class="fas fa-save"></i> حفظ
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" 
                                                    CssClass="btn-secondary" CausesValidation="false">
                                                    <i class="fas fa-times"></i> إلغاء
                                                </asp:LinkButton>
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                                </asp:GridView>
                            </div>
                        </div>
                    </div>
                    
                    <div class="mt-3 text-muted">
                        <small>
                            <i class="fas fa-info-circle"></i> 
                            <strong>ملاحظة:</strong> يتم تحديث الأسعار هنا وتطبيقها تلقائياً في صفحة إدخال الوقود.
                        </small>
                    </div>
                </div>
            </div>
        </div>
        
        <!-- License Types Section -->
        <div id="licenseTypesSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة نوع ترخيص جديد</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label required">نوع الترخيص</label>
                                <asp:TextBox ID="txtLicenseTypeName" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddLicenseType" runat="server" Text="إضافة نوع ترخيص" CssClass="btn-primary w-100" OnClick="BtnAddLicenseType_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة أنواع الترخيص</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchLicenseType" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchLicenseType_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvLicenseTypes" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvLicenseTypes_RowCommand" OnRowEditing="GvLicenseTypes_RowEditing" OnRowCancelingEdit="GvLicenseTypes_RowCancelingEdit"
                        OnRowUpdating="GvLicenseTypes_RowUpdating" DataKeyNames="id_LT" AllowPaging="true" PageSize="10"
                        OnPageIndexChanging="GvLicenseTypes_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="type" HeaderText="نوع الترخيص" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("id_LT") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("id_LT") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditLicenseType" runat="server" Text='<%# Eval("type") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>

        <!-- Insurance Companies Section -->
        <div id="insuranceCompaniesSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة شركة تأمين جديدة</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label required">اسم شركة التأمين</label>
                                <asp:TextBox ID="txtInsuranceCompanyName" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddInsuranceCompany" runat="server" Text="إضافة شركة تأمين" CssClass="btn-primary w-100" OnClick="BtnAddInsuranceCompany_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة شركات التأمين</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchInsuranceCompany" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchInsuranceCompany_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvInsuranceCompanies" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvInsuranceCompanies_RowCommand" OnRowEditing="GvInsuranceCompanies_RowEditing" 
                        OnRowCancelingEdit="GvInsuranceCompanies_RowCancelingEdit" OnRowUpdating="GvInsuranceCompanies_RowUpdating"
                        DataKeyNames="id" AllowPaging="true" PageSize="10" OnPageIndexChanging="GvInsuranceCompanies_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="company_name" HeaderText="شركة التأمين" />
                            <asp:TemplateField HeaderText="الحالة">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("id") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("id") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditCompanyName" runat="server" Text='<%# Eval("company_name") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>
        
        <!-- Violation Types Section -->
        <div id="violationTypesSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة نوع مخالفة جديد</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label required">نوع المخالفة</label>
                                <asp:TextBox ID="txtViolationTypeName" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddViolationType" runat="server" Text="إضافة نوع مخالفة" CssClass="btn-primary w-100" OnClick="BtnAddViolationType_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <div class="card">
                <div class="card-header">قائمة أنواع المخالفات</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchViolationType" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchViolationType_TextChanged"></asp:TextBox>
                    </div>
                    <asp:GridView ID="gvViolationTypes" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                        OnRowCommand="GvViolationTypes_RowCommand" OnRowEditing="GvViolationTypes_RowEditing" 
                        OnRowCancelingEdit="GvViolationTypes_RowCancelingEdit" OnRowUpdating="GvViolationTypes_RowUpdating"
                        DataKeyNames="id" AllowPaging="true" PageSize="10" OnPageIndexChanging="GvViolationTypes_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                            <asp:BoundField DataField="type_name" HeaderText="نوع المخالفة" />
                            <asp:TemplateField HeaderText="الحالة" ItemStyle-Width="80px">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="الإجراءات" ItemStyle-CssClass="action-cell" ItemStyle-Width="150px">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CommandArgument='<%# Eval("id") %>' CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("id") %>' CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditTypeName" runat="server" Text='<%# Eval("type_name") %>' CssClass="inline-input"></asp:TextBox>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>
        
        <!-- Cards Management Section -->
        <div id="cardsManagementSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة كارت جديد</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label required">رقم الكارت</label>
                                <asp:TextBox ID="txtNewCardNumber" runat="server" CssClass="form-control" placeholder="أدخل رقم الكارت" dir="ltr"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddCard" runat="server" Text="إضافة كارت" CssClass="btn-primary w-100" OnClick="BtnAddCard_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            <div class="card">
                <div class="card-header">قائمة الكروت الموجودة</div>
                <div class="card-body">
                    <asp:Repeater ID="rptCards" runat="server" OnItemCommand="RptCards_ItemCommand">
                        <ItemTemplate>
                            <div class="card-item">
                                <div style="display: flex; justify-content: space-between; align-items: center;">
                                    <div>
                                        <span class="card-number-display"><%# Eval("card_number") %></span>
                                    </div>
                                    <div>
                                        <asp:LinkButton ID="btnDeleteCard" runat="server" 
                                            CommandName="DeleteCard" 
                                            CommandArgument='<%# Eval("card_id") %>'
                                            CssClass="btn-danger"
                                            OnClientClick="return confirm('هل أنت متأكد من حذف هذا الكارت؟');">
                                            <i class="fas fa-trash"></i> حذف
                                        </asp:LinkButton>
                                    </div>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Panel ID="pnlNoCards" runat="server" CssClass="text-center text-muted" Visible="false">
                        <p>لا توجد كروت مضافة</p>
                    </asp:Panel>
                </div>
            </div>
        </div>

        <!-- MERGED EMPLOYEES SECTION -->
        <div id="employeesSection" class="lookup-section">

            <div class="emp-subtabs">
                <asp:Button ID="btnTabAddEmp" runat="server" Text="إضافة موظف" CssClass="emp-subtab-btn active"
                    OnClick="BtnTabAddEmp_Click" CausesValidation="false" />
                <asp:Button ID="btnTabEditEmp" runat="server" Text="تعديل موظف" CssClass="emp-subtab-btn"
                    OnClick="BtnTabEditEmp_Click" CausesValidation="false" />
            </div>

          

            <!-- EDIT TAB ONLY: search by national id -->
            <asp:Panel ID="pnlEditSearch" runat="server" Visible="false">
                <div class="card">
                    <div class="card-header">البحث عن موظف بالرقم القومي</div>
                    <div class="card-body">
                        <div class="search-box">
                            <div class="row g-3 align-items-end">
                                <div class="col-md-8">
                                    <asp:TextBox ID="txtSearchEmployee" runat="server" CssClass="search-input" MaxLength="14" dir="ltr" placeholder="أدخل الرقم القومي (14 رقم)"></asp:TextBox>
                                </div>
                                <div class="col-md-4 d-flex gap-2">
                                    <asp:Button ID="btnSearchEmp" runat="server" Text="بحث" CssClass="btn-primary w-50" OnClick="BtnSearchEmp_Click" />
                                    <asp:Button ID="btnResetEmp" runat="server" Text="إعادة تعيين" CssClass="btn-secondary w-50" OnClick="BtnResetEmp_Click" />
                                </div>
                            </div>
                        </div>

                        <!-- Shows only the searched person -->
                        <div class="routes-wrap">
                            <asp:GridView ID="gvEmployees" runat="server" AutoGenerateColumns="false" CssClass="routes-grid"
                                DataKeyNames="employee_id" AllowPaging="false" Visible="false"
                                EmptyDataText="لا يوجد موظف بهذا الرقم القومي"
                                OnRowCommand="GvEmployees_RowCommand">
                                <Columns>
                                    <asp:TemplateField HeaderText="الاسم"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("employee_name"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="الرقم القومي"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("national_id"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="القطاع"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("sector"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="الإدارة المركزية"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("central_admin"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="الإدارة العامة"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("general_admin"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="الحالة الوظيفية"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("job_status"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="مجموعة الوظائف"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("job_group"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="المستوى"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("job_level"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="المسمى الوظيفي"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("job_title"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="البريد"><ItemTemplate><%# Server.HtmlEncode(Convert.ToString(Eval("email"))) %></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="الحالة">
                                        <ItemTemplate>
                                            <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                                <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                            </span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="الإجراءات" ItemStyle-CssClass="act">
                                        <ItemTemplate>
                                            <asp:LinkButton ID="btnEditEmp" runat="server" CommandName="EditEmp" CommandArgument='<%# Eval("employee_id") %>'
                                                CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                            <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("employee_id") %>'
                                                CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                                <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                            </asp:LinkButton>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </asp:Panel>

            <!-- SHARED FORM (same fields for add and edit) -->
            <asp:Panel ID="pnlEmpForm" runat="server">
                <div class="card">
                    <div class="card-header"><asp:Label ID="lblEmpFormTitle" runat="server" Text="إضافة موظف جديد"></asp:Label></div>
                    <div class="card-body">

                        <div class="row">
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label required">اسم الموظف</label>
                                    <asp:TextBox ID="txtEmpName" runat="server" CssClass="form-control" MaxLength="200"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label required">الرقم القومي</label>
                                    <asp:TextBox ID="txtEmpNationalId" runat="server" CssClass="form-control" MaxLength="14" placeholder="14 رقم" dir="ltr"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">رقم الهاتف</label>
                                    <asp:TextBox ID="txtEmpPhone" runat="server" CssClass="form-control" MaxLength="11" dir="ltr"></asp:TextBox>
                                </div>
                            </div>
                        </div>

                        <div class="row">
                            <div class="col-md-6">
                                <div class="form-group">
                                    <label class="form-label">البريد الإلكتروني</label>
                                    <asp:TextBox ID="txtEmpEmail" runat="server" CssClass="form-control" MaxLength="200" dir="ltr"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col-md-6">
                                <div class="form-group">
                                    <label class="form-label">الحالة الوظيفية</label>
                                    <asp:DropDownList ID="ddlJobStatus" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                            </div>
                        </div>

                        <div class="row">
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">القطاع</label>
                                    <asp:DropDownList ID="ddlSector" runat="server" CssClass="form-control"
                                        AutoPostBack="true" OnSelectedIndexChanged="ddlSector_SelectedIndexChanged"></asp:DropDownList>
                                </div>
                            </div>
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">الإدارة المركزية</label>
                                    <asp:DropDownList ID="ddlCentralAdmin" runat="server" CssClass="form-control"
                                        AutoPostBack="true" OnSelectedIndexChanged="ddlCentralAdmin_SelectedIndexChanged"></asp:DropDownList>
                                </div>
                            </div>
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">الإدارة العامة</label>
                                    <asp:DropDownList ID="ddlGeneralAdmin" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                            </div>
                        </div>

                        <div class="row">
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">مجموعة الوظائف</label>
                                    <asp:DropDownList ID="ddlJobGroup" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                            </div>
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">المستوى</label>
                                    <asp:DropDownList ID="ddlJobLevel" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                            </div>
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">المسمى الوظيفي</label>
                                    <asp:DropDownList ID="ddlJobTitle" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                            </div>
                        </div>

                        <div class="row mt-3">
                            <div class="col-md-3">
                                <asp:Button ID="btnAddEmployee" runat="server" Text="إضافة موظف" CssClass="btn-primary w-100" OnClick="BtnAddEmployee_Click" />
                                <asp:Button ID="btnUpdateEmployee" runat="server" Text="تعديل الموظف" CssClass="btn-primary w-100" OnClick="BtnUpdateEmployee_Click" Visible="false" />
                            </div>
                            <div class="col-md-3">
                                <asp:Button ID="btnCancelEmpEdit" runat="server" Text="إلغاء" CssClass="btn-secondary w-100" OnClick="BtnCancelEmpEdit_Click" CausesValidation="false" Visible="false" />
                            </div>
                        </div>
                    </div>
                </div>
            </asp:Panel>
        </div>

        <!-- Routes Management Section -->
        <div id="routesManagementSection" class="lookup-section">
            <div class="card">
                <div class="card-header">إضافة خط جديد</div>
                <div class="card-body">
                    <div class="row">
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label required">اسم الخط</label>
                                <asp:TextBox ID="txtLookupRouteName" runat="server" CssClass="form-control" MaxLength="200" placeholder="مثل: القاهرة - الإسكندرية"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label required">نقطة البداية</label>
                                <asp:TextBox ID="txtLookupStartLoc" runat="server" CssClass="form-control" MaxLength="200" placeholder="القاهرة"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-4">
                            <div class="form-group">
                                <label class="form-label required">نقطة النهاية</label>
                                <asp:TextBox ID="txtLookupEndLoc" runat="server" CssClass="form-control" MaxLength="200" placeholder="الإسكندرية"></asp:TextBox>
                            </div>
                        </div>
                    </div>
                    <div class="row">
                        <div class="col-md-6">
                            <div class="form-group">
                                <label class="form-label">وصف</label>
                                <asp:TextBox ID="txtLookupDescription" runat="server" CssClass="form-control" MaxLength="500" placeholder="وصف الخط (اختياري)"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-3">
                            <div class="form-group">
                                <label class="form-label">المسافة التقريبية (كم)</label>
                                <asp:TextBox ID="txtLookupKM" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col-md-3">
                            <div class="form-group">
                                <label class="form-label">&nbsp;</label>
                                <asp:Button ID="btnAddLookupRoute" runat="server" Text="إضافة خط" CssClass="btn-primary w-100" OnClick="BtnAddLookupRoute_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            <div class="card">
                <div class="card-header">قائمة الخطوط</div>
                <div class="card-body">
                    <div class="search-box">
                        <asp:TextBox ID="txtSearchLookupRoute" runat="server" CssClass="search-input" placeholder="بحث..." AutoPostBack="true" OnTextChanged="TxtSearchLookupRoute_TextChanged"></asp:TextBox>
                    </div>

                    <div class="routes-wrap">
                    <asp:GridView ID="gvLookupRoutes" runat="server" AutoGenerateColumns="false" CssClass="routes-grid"
                        OnRowCommand="GvLookupRoutes_RowCommand" OnRowEditing="GvLookupRoutes_RowEditing"
                        OnRowCancelingEdit="GvLookupRoutes_RowCancelingEdit" OnRowUpdating="GvLookupRoutes_RowUpdating"
                        DataKeyNames="route_id" AllowPaging="true" PageSize="10" EmptyDataText="لا توجد خطوط"
                        OnPageIndexChanging="GvLookupRoutes_PageIndexChanging">
                        <Columns>
                            <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="40px" ReadOnly="true" />

                            <asp:TemplateField HeaderText="اسم الخط">
                                <ItemTemplate><%# Eval("route_name") %></ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditRouteName" runat="server" CssClass="inline-input" MaxLength="200"
                                        Text='<%# Bind("route_name") %>'></asp:TextBox>
                                </EditItemTemplate>
                            </asp:TemplateField>

                            <asp:TemplateField HeaderText="نقطة البداية">
                                <ItemTemplate><%# Eval("start_loc") %></ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditStartLoc" runat="server" CssClass="inline-input" MaxLength="200"
                                        Text='<%# Bind("start_loc") %>'></asp:TextBox>
                                </EditItemTemplate>
                            </asp:TemplateField>

                            <asp:TemplateField HeaderText="نقطة النهاية">
                                <ItemTemplate><%# Eval("end_loc") %></ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditEndLoc" runat="server" CssClass="inline-input" MaxLength="200"
                                        Text='<%# Bind("end_loc") %>'></asp:TextBox>
                                </EditItemTemplate>
                            </asp:TemplateField>

                            <asp:TemplateField HeaderText="وصف">
                                <ItemTemplate>
                                    <%# Eval("description") %>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditDescription" runat="server"
                                        Text='<%# Bind("description") %>'
                                        CssClass="inline-input" MaxLength="500"></asp:TextBox>
                                </EditItemTemplate>
                            </asp:TemplateField>

                            <asp:TemplateField HeaderText="المسافة (كم)">
                                <ItemTemplate><%# Eval("KM") %></ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditKM" runat="server" TextMode="Number" step="0.01" min="0" CssClass="inline-input"
                                        Text='<%# Bind("KM") %>'></asp:TextBox>
                                </EditItemTemplate>
                            </asp:TemplateField>

                            <asp:TemplateField HeaderText="الحالة" ItemStyle-Width="80px">
                                <ItemTemplate>
                                    <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>

                            <asp:TemplateField HeaderText="الإجراءات" ItemStyle-Width="150px">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit" CssClass="btn-warning" CausesValidation="false">تعديل</asp:LinkButton>
                                    <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus" CommandArgument='<%# Eval("route_id") %>'
                                        CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>' CausesValidation="false">
                                        <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                    </asp:LinkButton>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update" CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                    <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel" CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                    </asp:GridView>
                    </div>
                </div>
            </div>
        </div>
                <!-- System Jobs / Positions Section -->
        <div id="systemJobsSection" class="lookup-section">

            <div class="emp-subtabs">
                <asp:Button ID="btnTabAddJob" runat="server" Text="إضافة مهنة" CssClass="emp-subtab-btn active"
                    OnClick="BtnTabAddJob_Click" CausesValidation="false" />
                <asp:Button ID="btnTabEditJob" runat="server" Text="تعديل / عرض المهن" CssClass="emp-subtab-btn"
                    OnClick="BtnTabEditJob_Click" CausesValidation="false" />
            </div>

            <%-- ============ ADD sub-section ============ --%>
            <asp:Panel ID="pnlJobAdd" runat="server">
                <div class="card">
                    <div class="card-header">إضافة مهنة جديدة</div>
                    <div class="card-body">
                        <div class="row">
                            <div class="col-md-8">
                                <div class="form-group">
                                    <label class="form-label required">اسم المهنة</label>
                                    <asp:TextBox ID="txtSystemJobName" runat="server" CssClass="form-control"
                                        MaxLength="150" placeholder="مثل: سائق، كاتب جراج، مدير تشغيل"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col-md-4">
                                <div class="form-group">
                                    <label class="form-label">&nbsp;</label>
                                    <asp:Button ID="btnAddSystemJob" runat="server" Text="إضافة المهنة"
                                        CssClass="btn-primary w-100" OnClick="BtnAddSystemJob_Click" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </asp:Panel>

            <%-- ============ EDIT / LIST sub-section ============ --%>
            <asp:Panel ID="pnlJobEdit" runat="server" Visible="false">
                <div class="card">
                    <div class="card-header">قائمة المهن</div>
                    <div class="card-body">
                        <div class="search-box">
                            <asp:TextBox ID="txtSearchSystemJob" runat="server" CssClass="search-input"
                                placeholder="بحث باسم المهنة..." AutoPostBack="true"
                                OnTextChanged="TxtSearchSystemJob_TextChanged"></asp:TextBox>
                        </div>

                        <asp:GridView ID="gvSystemJobs" runat="server" AutoGenerateColumns="false" CssClass="lookup-table"
                            DataKeyNames="id"
                            OnRowCommand="GvSystemJobs_RowCommand"
                            OnRowEditing="GvSystemJobs_RowEditing"
                            OnRowCancelingEdit="GvSystemJobs_RowCancelingEdit"
                            OnRowUpdating="GvSystemJobs_RowUpdating"
                            AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="GvSystemJobs_PageIndexChanging"
                            EmptyDataText="لا توجد مهن مسجلة">
                            <Columns>
                                <asp:BoundField DataField="RowNum" HeaderText="#" ItemStyle-Width="50px" ReadOnly="true" />
                                <asp:BoundField DataField="position_name" HeaderText="اسم المهنة" />
                                <asp:TemplateField HeaderText="الحالة" ItemStyle-Width="100px">
                                    <ItemTemplate>
                                        <span class='status-badge <%# Convert.ToBoolean(Eval("is_active")) ? "status-active" : "status-inactive" %>'>
                                            <%# Convert.ToBoolean(Eval("is_active")) ? "نشط" : "غير نشط" %>
                                        </span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="الإجراءات" ItemStyle-Width="180px">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="btnEdit" runat="server" CommandName="Edit"
                                            CommandArgument='<%# Eval("id") %>' CssClass="btn-warning"
                                            CausesValidation="false">تعديل</asp:LinkButton>
                                        <asp:LinkButton ID="btnToggle" runat="server" CommandName="ToggleStatus"
                                            CommandArgument='<%# Eval("id") %>'
                                            CssClass='<%# Convert.ToBoolean(Eval("is_active")) ? "btn-danger" : "btn-success" %>'
                                            CausesValidation="false">
                                            <%# Convert.ToBoolean(Eval("is_active")) ? "تعطيل" : "تفعيل" %>
                                        </asp:LinkButton>
                                    </ItemTemplate>
                                    <EditItemTemplate>
                                        <asp:TextBox ID="txtEditSystemJob" runat="server" Text='<%# Bind("position_name") %>'
                                            CssClass="inline-input" MaxLength="150"></asp:TextBox>
                                        <asp:LinkButton ID="btnUpdate" runat="server" CommandName="Update"
                                            CssClass="btn-success" CausesValidation="false">حفظ</asp:LinkButton>
                                        <asp:LinkButton ID="btnCancel" runat="server" CommandName="Cancel"
                                            CssClass="btn-secondary" CausesValidation="false">إلغاء</asp:LinkButton>
                                    </EditItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <PagerStyle CssClass="pagination-row" HorizontalAlign="Center" />
                        </asp:GridView>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>

    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0/css/all.min.css" />
    
    <script type="text/javascript">
        function showTab(tabName) {
            var sections = document.getElementsByClassName('lookup-section');
            for (var i = 0; i < sections.length; i++) {
                sections[i].classList.remove('active');
            }
            var tabs = document.getElementsByClassName('lookup-tab-btn');
            for (var i = 0; i < tabs.length; i++) {
                tabs[i].classList.remove('active');
            }
            var selectedSection = document.getElementById(tabName + 'Section');
            if (selectedSection) {
                selectedSection.classList.add('active');
            }
            if (event && event.target) {
                event.target.classList.add('active');
            }
            var hdnCurrentTab = document.getElementById('<%= hdnCurrentTab.ClientID %>');
            if (hdnCurrentTab) {
                hdnCurrentTab.value = tabName;
            }
        }

        function restoreLastTab() {
    var hdnCurrentTab = document.getElementById('<%= hdnCurrentTab.ClientID %>');
    if (hdnCurrentTab && hdnCurrentTab.value) {
        var lastTab = hdnCurrentTab.value;
        var buttons = document.getElementsByClassName('lookup-tab-btn');
        for (var i = 0; i < buttons.length; i++) {
            if (buttons[i].getAttribute('data-tab') === lastTab) {
                buttons[i].click();
                break;
            }
        }
    }
}

document.addEventListener('DOMContentLoaded', function () {
    restoreLastTab();
});
    </script>
    
</asp:Content>
