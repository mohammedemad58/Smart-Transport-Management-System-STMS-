<%@ Page Language="C#" AutoEventWireup="true"
    MasterPageFile="~/Site.master"
    CodeBehind="vehicle_management.aspx.cs"
    Inherits="car_WebApplication1.vehicle_management" %>

<%@ Register Assembly="System.Web.Extensions" Namespace="System.Web.UI" TagPrefix="asp" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManager ID="ScriptManager1" runat="server" EnablePageMethods="true"></asp:ScriptManager>

    <link rel="stylesheet" href="vendor/fontawesome/css/all.min.css" />
    <script src="vendor/jquery/jquery-3.6.0.min.js"></script>
    <script src="vendor/bootstrap-4.5.2/js/bootstrap.min.js"></script>

    <style>
        .page-title { font-weight: bold; color: #0f203c; text-align: center; margin-bottom: 30px; }
        .form-label { font-weight: bold; }
        .form-control { text-align: right; }
        .required-field::after { content: " *"; color: #0e2a47; font-weight: bold; }

        /* ---------- tabs ---------- */
        .btn-tab { background: transparent; border: none; color: #4a5d73; font-weight: bold; padding: 10px 20px; margin: 0 2px; cursor: pointer; }
        .btn-tab.active { color: #0a1f35; border-bottom: 3px solid #0e2a47; }
        .btn-tab:hover { color: #173b60; }

        /* ---------- one unified card for entry / edit ---------- */
        .main-box { border: 2px solid #0f203c; border-radius: 14px; padding: 0; background: #fff; margin-bottom: 20px; overflow: hidden; }
        .main-box .box-head { background: linear-gradient(90deg, #0a1f35, #0e2a47); color: #fff; font-weight: bold; font-size: 18px; padding: 12px 22px; }
        .main-box .box-body { padding: 22px; }
        .main-box .sub-title { display: flex; align-items: center; gap: 10px; font-weight: bold; color: #0a1f35; margin: 22px 0 14px; font-size: 16px; }
        .main-box .sub-title::after { content: ""; flex: 1; border-top: 2px solid #cfd8e3; }
        .main-box .key-row { background: #eef2f7; border: 1px dashed #0e2a47; border-radius: 10px; padding: 14px 14px 4px; margin-bottom: 6px; }
        .main-box .hint { font-size: 12px; color: #b45309; }
        .main-box .field { margin-bottom: 14px; }
        .chk-box { background: #fffbeb; border-right: 4px solid #d97706; border-radius: 6px; padding: 8px 12px; margin-bottom: 12px; font-weight: bold; }

        /* ---------- buttons ---------- */
        .btn-save, .btn-search { background: #0a1f35; border-color: #0e2a47; color: #fff; font-weight: bold; height: 50px; width: 100%; }
        .btn-save:hover, .btn-search:hover { background: #071628; color: #fff; }
        .btn-clear { background: #4a5d73; color: #fff; font-weight: bold; height: 50px; width: 100%; }
        .btn-clear:hover { background: #3b4b5e; color: #fff; }
        .btn-sm { padding: 5px 10px; font-size: 12px; margin: 0 2px; border-radius: 4px; cursor: pointer; }
        .btn-info { background: #1d4ed8; border-color: #1d4ed8; color: #fff; border: none; }
        .btn-info:hover { background: #1e40af; color: #fff; }
        .btn-toggle { background: #1d4ed8; color: #fff; font-weight: bold; border: none; border-radius: 6px; padding: 8px 14px; cursor: pointer; }
        .btn-toggle:hover { background: #1e40af; color: #fff; }

        /* ---------- plate ---------- */
        .car-number-container { display: flex; align-items: center; gap: 5px; flex-wrap: wrap; background: #f8f9fa; padding: 8px; border-radius: 8px; border: 1px solid #d9e0e8; }
        .car-letter-box { width: 55px; }
        .car-number-single-box { width: 100px; }
        .car-letter, .car-number-single { text-align: center; font-size: 18px; font-weight: bold; direction: ltr; }
        .car-letter { background: #eef2f7; border-color: #0e2a47; }
        .car-number-single { background: #f1f4f8; border-color: #0f203c; letter-spacing: 2px; }
        .car-number-separator { font-size: 20px; font-weight: bold; color: #0e2a47; margin: 0 5px; }
        .chassis-key { direction: ltr; text-align: left; font-weight: bold; letter-spacing: 1px; }
        .chassis-locked { background: #eef2f7 !important; cursor: not-allowed; }
        .chassis-valid { border-color: #059669 !important; background: #f0fff0 !important; }
        .chassis-invalid { border-color: #dc2626 !important; background: #fef2f2 !important; }
        .validation-message { font-size: 12px; margin-top: 5px; }
        .validation-message.error { color: #dc2626; }
        .validation-message.success { color: #059669; }

        /* ---------- search / grids ---------- */
        .search-box, .result-box { border: 2px solid #0f203c; border-radius: 14px; padding: 22px; background: #fff; margin-bottom: 20px; }
        .result-box { background: #f8f9fa; margin-top: 20px; }
        .section-header { background: linear-gradient(90deg, #0e2a47, #fff); padding: 10px 15px; border-radius: 8px; margin-bottom: 18px; font-weight: bold; color: #0f203c; overflow: auto; }
        .info-card { background: #fff; border-radius: 10px; padding: 15px; margin-bottom: 20px; box-shadow: 0 2px 4px rgba(15,32,60,.1); }
        .info-label { font-size: 13px; color: #4a5d73; margin-bottom: 5px; }
        .info-value { font-size: 16px; font-weight: bold; color: #0f203c; }
        .grid-search-box { background: #fff; border: 1px solid #d9e0e8; border-radius: 8px; padding: 8px; margin-bottom: 10px; display: flex; gap: 6px; align-items: center; }
        .grid-search-box select { flex: 1; height: 38px; direction: ltr; text-align: left; font-weight: bold; }
        .warning-box { background: #fffbeb; border-right: 4px solid #d97706; padding: 12px; margin-top: 15px; border-radius: 8px; color: #b45309; font-weight: bold; }
        .table, .grid-view { width: 100%; border-collapse: collapse; background: #fff; border-radius: 10px; overflow: hidden; box-shadow: 0 0 20px rgba(15,32,60,.08); margin-bottom: 0; }
        .table th, .grid-view th { background: #0a1f35 !important; color: #fff !important; font-weight: bold; padding: 12px !important; text-align: center !important; }
        .table td, .grid-view td { padding: 10px; text-align: center; border-bottom: 1px solid #d9e0e8; vertical-align: middle; }
        .table tbody tr:hover, .grid-view tr:hover { background: #f1f4f8; }
        .km-column { font-weight: bold; color: #059669; }
        .cost-column { font-weight: bold; color: #0a1f35; }
        .notes-column { max-width: 220px; text-align: right !important; font-size: 13px; color: #4a5d73; }
        .pagination-ys { background: #f8f9fa; padding: 10px; text-align: center; border-radius: 0 0 10px 10px; }
        .pagination-ys a, .pagination-ys span { display: inline-block; padding: 5px 10px; margin: 0 2px; border: 1px solid #d9e0e8; border-radius: 4px; text-decoration: none; color: #0a1f35; font-weight: bold; }
        .pagination-ys a:hover { background: #173b60; color: #fff; }
        .pagination-ys span { background: #0a1f35; color: #fff; }
        .status-active { color: #047857; background: #ecfdf5; padding: 3px 10px; border-radius: 12px; font-weight: bold; display: inline-block; }
        .status-warning { color: #b45309; background: #fffbeb; padding: 3px 10px; border-radius: 12px; font-weight: bold; display: inline-block; }
        .status-expired { color: #b91c1c; background: #fef2f2; padding: 3px 10px; border-radius: 12px; font-weight: bold; display: inline-block; }

        .section-buttons { display: flex; gap: 10px; flex-wrap: wrap; margin-bottom: 20px; }
        .btn-section { background: #0f203c; color: #fff; border: none; padding: 10px 20px; border-radius: 8px; font-weight: bold; cursor: pointer; transition: all .3s; }
        .btn-section:hover { background: #23272b; transform: translateY(-2px); }
        .btn-section.active { background: #0a1f35; }
        .btn-section i { margin-left: 8px; }
        .badge-count { background: #0a1f35; color: #fff; border-radius: 50%; padding: 2px 8px; margin-right: 5px; font-size: 12px; }
        .btn-section.active .badge-count { background: #fff; color: #0a1f35; }
        .section-container { display: none; animation: fadeIn .4s; }
        .section-container.active { display: block; }
        @keyframes fadeIn { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: translateY(0); } }

        .alert-card { border: 2px solid #d97706; border-radius: 10px; padding: 15px; margin-bottom: 20px; background: #fffbeb; }
        .alert-header { color: #b45309; font-weight: bold; font-size: 18px; margin-bottom: 10px; }
        .alert-item { background: #fff; border-right: 4px solid #dc2626; padding: 15px; margin-bottom: 15px; border-radius: 5px; }
        .alert-item-warning { border-right-color: #d97706; background: #fffbeb; }
        .alert-item-success { border-right-color: #059669; background: #ecfdf5; }
        .badge-danger { background: #dc2626; color: #fff; padding: 5px 10px; border-radius: 5px; font-size: 12px; }
        .badge-warning { background: #d97706; color: #0f203c; padding: 5px 10px; border-radius: 5px; font-size: 12px; }
        .badge-success { background: #059669; color: #fff; padding: 5px 10px; border-radius: 5px; font-size: 12px; }
        .alert-message-text { background: #fffbeb; border-radius: 5px; padding: 8px 12px; color: #b45309; font-weight: bold; margin: 5px 0; }

        @media (max-width: 768px) {
            .car-letter-box { width: 45px; } .car-number-single-box { width: 80px; }
            .section-buttons { flex-direction: column; }
            .main-box .box-body { padding: 14px; }
        }
    </style>

    <div class="container mt-4" dir="rtl">
        <h2 class="page-title">إدارة المركبات</h2>

        <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
        <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

        <div class="text-center mb-4" style="border-bottom: 2px solid #d9e0e8;">
            <asp:Button ID="btnTabEntry" runat="server" Text="إدخال سيارة جديدة" CssClass="btn-tab active" OnClick="BtnTabEntry_Click" CausesValidation="false" />
            <asp:Button ID="btnTabSearch" runat="server" Text="استعلام عن بيانات سيارة" CssClass="btn-tab" OnClick="BtnTabSearch_Click" CausesValidation="false" />
            <asp:Button ID="btnTabEdit" runat="server" Text="تعديل بيانات السيارة" CssClass="btn-tab" OnClick="BtnTabEdit_Click" CausesValidation="false" />
        </div>

        <%-- Shared form used by BOTH "إدخال" and "تعديل" --%>
        <asp:Panel ID="pnlForm" runat="server" Visible="false">
            <div class="main-box">
                <div class="box-head"><i class="fas fa-car"></i> <asp:Label ID="lblFormTitle" runat="server" Text="إدخال سيارة جديدة"></asp:Label></div>
                <div class="box-body">

                    <div class="key-row">
                        <div class="row">
                            <div class="col-md-4 field">
                                <label class="form-label required-field">رقم الشاسيه</label>
                                <asp:TextBox ID="txtChassis" runat="server" CssClass="form-control chassis-key" MaxLength="17"
                                    onkeyup="this.value = this.value.toUpperCase(); validateChassisRealTime();" onblur="validateChassisRealTime();"
                                    placeholder="مثال: 1HGCM82633A123456"></asp:TextBox>
                                <div id="chassisValidationMessage" class="validation-message"></div>
                                <small class="hint" id="chassisLockedNote" runat="server" visible="false">رقم الشاسيه هو المفتاح الأساسي ولا يمكن تعديله</small>
                            </div>
                            <div class="col-md-4 field">
                                <label class="form-label required-field">رقم الموتور</label>
                                <asp:TextBox ID="txtMotor" runat="server" CssClass="form-control"></asp:TextBox>
                            </div>
                            <div class="col-md-4 field">
                                <label class="form-label required-field">رقم السيارة</label>
                                <div class="car-number-container">
                                    <div class="car-letter-box"><asp:TextBox ID="txtCarLetter1" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="أ" onkeyup="moveToNext(this, 'txtCarLetter2');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, ''); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox></div>
                                    <div class="car-letter-box"><asp:TextBox ID="txtCarLetter2" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="ب" onkeyup="moveToNext(this, 'txtCarLetter3');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtCarLetter1'); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox></div>
                                    <div class="car-letter-box"><asp:TextBox ID="txtCarLetter3" runat="server" CssClass="form-control car-letter" MaxLength="1" placeholder="ج" onkeyup="moveToNext(this, 'txtCarNumbers');" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtCarLetter2'); }" onkeypress="return isArabicLetter(event);" autocomplete="off"></asp:TextBox></div>
                                    <span class="car-number-separator">-</span>
                                    <div class="car-number-single-box"><asp:TextBox ID="txtCarNumbers" runat="server" CssClass="form-control car-number-single" MaxLength="4" placeholder="1234" onkeydown="if(event.keyCode === 8 && this.value.length === 0) { moveToPrevious(this, 'txtCarLetter3'); }" onkeypress="return isNumber(event);" autocomplete="off"></asp:TextBox></div>
                                </div>
                            </div>
                        </div>
                    </div>

                    <div class="sub-title"><i class="fas fa-info-circle"></i> البيانات الأساسية</div>
                    <div class="row">
                        <div class="col-md-3 field">
                            <label class="form-label required-field">نوع السيارة (العلامة التجارية)</label>
                            <asp:UpdatePanel ID="upCarType" runat="server" UpdateMode="Conditional"><ContentTemplate>
                                <asp:DropDownList ID="ddlCarType" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="DdlCarType_SelectedIndexChanged"><asp:ListItem Value="">-- اختر نوع السيارة --</asp:ListItem></asp:DropDownList>
                            </ContentTemplate></asp:UpdatePanel>
                        </div>
                        <div class="col-md-3 field">
                            <label class="form-label required-field">الموديل</label>
                            <asp:UpdatePanel ID="upCarModel" runat="server" UpdateMode="Conditional"><ContentTemplate>
                                <asp:DropDownList ID="ddlCarModel" runat="server" CssClass="form-control"><asp:ListItem Value="">-- اختر الموديل --</asp:ListItem></asp:DropDownList>
                            </ContentTemplate><Triggers><asp:AsyncPostBackTrigger ControlID="ddlCarType" EventName="SelectedIndexChanged" /></Triggers></asp:UpdatePanel>
                        </div>
                        <div class="col-md-3 field">
                            <label class="form-label required-field">هيكل السيارة</label>
                            <asp:DropDownList ID="ddlCarBody" runat="server" CssClass="form-control"><asp:ListItem Value="">-- اختر هيكل السيارة --</asp:ListItem></asp:DropDownList>
                        </div>
                        <div class="col-md-3 field">
                            <label class="form-label required-field">سنة الصنع</label>
                            <asp:DropDownList ID="ddlYear" runat="server" CssClass="form-control"><asp:ListItem Value="">-- اختر سنة الصنع --</asp:ListItem></asp:DropDownList>
                        </div>
                        <div class="col-md-3 field">
                            <label class="form-label required-field">حالة السيارة</label>
                            <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control"><asp:ListItem Value="">-- اختر الحالة --</asp:ListItem></asp:DropDownList>
                        </div>
                        <div class="col-md-3 field">
                            <label class="form-label required-field">نوع الوقود</label>
                            <asp:DropDownList ID="ddlFuelType" runat="server" CssClass="form-control"><asp:ListItem Value="">-- اختر نوع الوقود --</asp:ListItem></asp:DropDownList>
                        </div>
                        <div class="col-md-2 field">
                            <label class="form-label required-field">غاز طبيعي</label>
                            <asp:DropDownList ID="ddlNaturalGas" runat="server" CssClass="form-control">
                                <asp:ListItem Value="">-- اختر --</asp:ListItem><asp:ListItem Value="1">نعم</asp:ListItem><asp:ListItem Value="0">لا</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-2 field">
                            <label class="form-label required-field">عدد الركاب</label>
                            <asp:TextBox ID="txtPassengers" runat="server" CssClass="form-control" TextMode="Number" min="1"></asp:TextBox>
                        </div>
                        <div class="col-md-2 field">
                            <label class="form-label required-field">العداد الابتدائي (كم)</label>
                            <asp:TextBox ID="txtInitialKM" runat="server" CssClass="form-control" TextMode="Number" step="0.1" min="0"></asp:TextBox>
                        </div>
                    </div>

                    <div class="sub-title"><i class="fas fa-id-card"></i> الترخيص <small class="text-muted">(اختياري عند الإدخال)</small></div>
                    <div class="chk-box" id="boxNewLicense" runat="server" visible="false">
                        <asp:CheckBox ID="chkNewLicense" runat="server" Text=" تسجيل ترخيص جديد (تجديد) بدلاً من تعديل الترخيص الحالي" />
                    </div>
                    <div class="row">
                        <div class="col-md-3 field"><label class="form-label">رقم الترخيص</label><asp:TextBox ID="txtLicenseNumber" runat="server" CssClass="form-control" MaxLength="50"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">نوع الترخيص</label><asp:DropDownList ID="ddlLicenseType" runat="server" CssClass="form-control"></asp:DropDownList></div>
                        <div class="col-md-3 field"><label class="form-label">تاريخ الإصدار</label><asp:TextBox ID="txtIssueDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">تاريخ الانتهاء</label><asp:TextBox ID="txtExpiryDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">وحدة المرور</label><asp:DropDownList ID="ddlTrafficUnit" runat="server" CssClass="form-control"></asp:DropDownList></div>
                        <div class="col-md-3 field"><label class="form-label">تكلفة التجديد</label><asp:TextBox ID="txtRenewCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">رقم التسجيل</label><asp:TextBox ID="txtRegistrationNumber" runat="server" CssClass="form-control" MaxLength="50"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">تاريخ الفحص الفني</label><asp:TextBox ID="txtTechInspectionDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">انتهاء الفحص الفني</label><asp:TextBox ID="txtTechInspectionExpiry" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                        <div class="col-md-9 field"><label class="form-label">ملاحظات الترخيص</label><asp:TextBox ID="txtLicenseNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="1"></asp:TextBox></div>
                    </div>

                    <div class="sub-title"><i class="fas fa-shield-alt"></i> التأمين الإجباري <small class="text-muted">(يبدأ وينتهي مع الترخيص)</small></div>
                    <div class="row">
                        <div class="col-md-4 field"><label class="form-label">شركة التأمين الإجباري</label><asp:DropDownList ID="ddlMandatoryInsurance" runat="server" CssClass="form-control"></asp:DropDownList></div>
                        <div class="col-md-4 field"><label class="form-label">التكلفة</label><asp:TextBox ID="txtMandatoryInsuranceCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox></div>
                        <div class="col-md-4 field"><label class="form-label">ملاحظات</label><asp:TextBox ID="txtMandatoryInsuranceNotes" runat="server" CssClass="form-control"></asp:TextBox></div>
                    </div>

                    <div class="sub-title"><i class="fas fa-umbrella"></i> التأمين الشامل <small class="text-muted">(اختياري)</small></div>
                    <div class="chk-box" id="boxNewInsurance" runat="server" visible="false">
                        <asp:CheckBox ID="chkNewInsurance" runat="server" Text=" تسجيل تأمين شامل جديد بدلاً من تعديل الحالي" />
                    </div>
                    <div class="row">
                        <div class="col-md-3 field"><label class="form-label">شركة التأمين</label><asp:DropDownList ID="ddlInsuranceCompany" runat="server" CssClass="form-control"></asp:DropDownList></div>
                        <div class="col-md-3 field"><label class="form-label">التكلفة</label><asp:TextBox ID="txtInsuranceCost" runat="server" CssClass="form-control" TextMode="Number" step="0.01" min="0" placeholder="0.00"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">تاريخ البداية</label><asp:TextBox ID="txtInsuranceStartDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                        <div class="col-md-3 field"><label class="form-label">تاريخ النهاية</label><asp:TextBox ID="txtInsuranceEndDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox></div>
                        <div class="col-md-12 field"><label class="form-label">ملاحظات</label><asp:TextBox ID="txtInsuranceNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="1"></asp:TextBox></div>
                    </div>

                    <div class="row mt-3">
                        <div class="col-md-6"><asp:Button ID="btnSave" runat="server" Text="حفظ البيانات" CssClass="btn btn-save" OnClick="BtnSave_Click" OnClientClick="return validateForm();" /></div>
                        <div class="col-md-6"><asp:Button ID="btnClear" runat="server" Text="مسح الحقول" CssClass="btn btn-clear" OnClick="BtnClear_Click" CausesValidation="false" /></div>
                    </div>
                </div>
            </div>
        </asp:Panel>

        <asp:MultiView ID="MainMultiView" runat="server" ActiveViewIndex="0">

            <%-- ENTRY: shared form is shown --%>
            <asp:View ID="viewEntry" runat="server"></asp:View>

            <%-- ================= SEARCH / VIEW ================= --%>
            <asp:View ID="viewSearch" runat="server">

                <%-- hidden driver dropdown (only shown for role 'driver') --%>
                <div id="colDriverCar" runat="server" visible="false" class="search-box mb-4">
                    <div class="row align-items-end">
                        <div class="col-md-8">
                            <label class="form-label">السيارة</label>
                            <asp:DropDownList ID="ddlDriverCar" runat="server" CssClass="form-control"></asp:DropDownList>
                        </div>
                        <div class="col-md-4 text-center">
                            <asp:Button ID="btnDriverSearch" runat="server" Text="بحث" CssClass="btn btn-search w-100 mt-3" OnClick="BtnDriverSearch_Click" CausesValidation="false" />
                        </div>
                    </div>
                </div>

                <%-- the whole panel (header + button + drop-down + grid) is hidden once a car is chosen --%>
                <asp:Panel ID="pnlSearchGrid" runat="server">
                    <div class="info-card">
                        <div class="section-header"><i class="fas fa-list"></i> السيارات المسجلة في النظام</div>
                        <div style="text-align:left; margin-bottom:10px;">
                            <asp:Button ID="btnToggleSearchGrid" runat="server" Text="عرض قائمة السيارات" CssClass="btn-toggle"
                                OnClick="BtnToggleSearchGrid_Click" CausesValidation="false" />
                        </div>
                        <asp:Panel ID="pnlSearchGridBody" runat="server" Visible="false">
                            <div class="grid-search-box">
                                <asp:DropDownList ID="ddlSearchChassisFind" runat="server" CssClass="form-control" AutoPostBack="true"
                                    OnSelectedIndexChanged="DdlSearchChassisFind_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                            <asp:GridView ID="gvSearchChassis" runat="server" AutoGenerateColumns="False" AllowPaging="True" PageSize="6" DataKeyNames="v_id"
                                OnPageIndexChanging="GvSearchChassis_PageIndexChanging" OnRowCommand="GvSearchChassis_RowCommand"
                                CssClass="table" GridLines="None" EmptyDataText="لا توجد سيارات مسجلة">
                                <Columns>
                                    <asp:BoundField DataField="chassis" HeaderText="رقم الشاسيه" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#0a1f35" />
                                    <asp:BoundField DataField="car_display" HeaderText="رقم السيارة" />
                                    <asp:BoundField DataField="car_brand" HeaderText="النوع" />
                                    <asp:BoundField DataField="car_type_name" HeaderText="الموديل" />
                                    <asp:BoundField DataField="v_year" HeaderText="سنة الصنع" />
                                    <asp:BoundField DataField="status" HeaderText="الحالة" />
                                    <asp:TemplateField HeaderText="اختيار">
                                        <ItemTemplate>
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info" CommandName="SelectCar" CommandArgument='<%# Eval("v_id") %>' CausesValidation="false"><i class="fas fa-hand-pointer"></i> اختيار</asp:LinkButton>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                                <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                            </asp:GridView>
                        </asp:Panel>
                    </div>
                </asp:Panel>

                <div class="result-box" id="resultBox" runat="server" visible="false">
                    <asp:HiddenField ID="hdnVehicleID" runat="server" Value="" />
                    <asp:HiddenField ID="hdnCarNumberId" runat="server" Value="" />

                    <div class="section-header"><i class="fas fa-car"></i> البيانات الأساسية</div>
                    <div class="info-card">
                        <div class="row g-3">
                            <div class="col-md-4"><div class="info-label">رقم السيارة</div><div class="info-value"><asp:Label ID="lblCarNumber" runat="server" Font-Bold="true" Font-Size="18px"></asp:Label></div></div>
                            <div class="col-md-4"><label class="form-label">نوع السيارة (العلامة التجارية)</label><asp:TextBox ID="txtType" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">الموديل</label><asp:TextBox ID="txtModel" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">هيكل السيارة</label><asp:TextBox ID="txtCarBody" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">سنة الصنع</label><asp:TextBox ID="txtYear" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">حالة السيارة</label><asp:TextBox ID="txtStatus" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-6"><label class="form-label">رقم الشاسيه</label><asp:TextBox ID="txtChassisView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-6"><label class="form-label">رقم الموتور</label><asp:TextBox ID="txtMotorView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">نوع الوقود</label><asp:TextBox ID="txtGasView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">السياره مزوده ب غاز طبيعي</label><asp:TextBox ID="txtNaturalGasView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-4"><label class="form-label">عدد الركاب</label><asp:TextBox ID="txtPassengersView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                        </div>
                    </div>

                    <div class="section-header"><i class="fas fa-id-card"></i> الترخيص الحالي</div>
                    <div class="info-card">
                        <div class="row g-3">
                            <div class="col-md-3"><label class="form-label">رقم الترخيص</label><asp:TextBox ID="txtCurrentLicenseNumber" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-3"><label class="form-label">نوع الترخيص</label><asp:TextBox ID="txtLicenseTypeView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-2"><label class="form-label">بداية الترخيص</label><asp:TextBox ID="txtLicenseStartView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-2"><label class="form-label">نهاية الترخيص</label><asp:TextBox ID="txtLicenseEndView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                            <div class="col-md-2"><label class="form-label">وحدة المرور</label><asp:TextBox ID="txtTrafficUnitView" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                        </div>
                        <div class="warning-box" id="licenseWarning" runat="server" visible="false">
                            <div id="mandatoryInsuranceContainer" style="display: none; margin-top: 15px;"></div>
                            <i class="fas fa-exclamation-triangle"></i> <asp:Label ID="lblLicenseWarning" runat="server"></asp:Label>
                        </div>
                    </div>

                    <div class="row g-3 mb-3">
                        <div class="col-md-6"><div class="info-card" style="background:#eaf6fc; border-right:4px solid #1a558f;">
                            <div class="info-label"><i class="fas fa-flag-checkered"></i> العداد الابتدائي (عند الاستلام)</div>
                            <div class="info-value" style="font-size:24px; color:#1a558f;"><asp:Label ID="lblInitialKM" runat="server" Text="0"></asp:Label> <span style="font-size:14px;">كم</span></div>
                        </div></div>
                        <div class="col-md-6"><div class="info-card" style="background:#d1e7dd; border-right:4px solid #059669;">
                            <div class="info-label"><i class="fas fa-tachometer-alt"></i> العداد الحالي (آخر قراءة)</div>
                            <div class="info-value" style="font-size:24px; color:#059669;"><asp:Label ID="lblCurrentKM" runat="server" Text="0"></asp:Label> <span style="font-size:14px;">كم</span></div>
                        </div></div>
                    </div>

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

                    <div class="row g-3 mb-3" id="engineOverhaulRow" runat="server" visible="false">
                        <div class="col-md-12"><div class="info-card" style="background:linear-gradient(135deg,#fffbeb,#fde68a); border-right:4px solid #d97706;">
                            <div class="info-label"><i class="fas fa-oil-can"></i> عمرة الموتور (للتعديل: صفحة الصيانة)</div>
                            <div class="row mt-2">
                                <div class="col-md-3"><div class="info-label">تاريخ العمرة</div><div class="info-value" style="color:#d97706;"><asp:Label ID="lblEngineOverhaulDate" runat="server" Text="—"></asp:Label></div></div>
                                <div class="col-md-3"><div class="info-label">العداد عند العمرة</div><div class="info-value" style="color:#d97706;"><asp:Label ID="lblEngineOverhaulOdometer" runat="server" Text="—"></asp:Label> كم</div></div>
                                <div class="col-md-3"><div class="info-label">المسافة منذ العمرة</div><div class="info-value" style="color:#d97706;"><asp:Label ID="lblEngineOverhaulDistance" runat="server" Text="—"></asp:Label> كم</div></div>
                                <div class="col-md-3"><div class="info-label">تكلفة العمرة</div><div class="info-value" style="color:#d97706;"><asp:Label ID="lblEngineOverhaulCost" runat="server" Text="—"></asp:Label> ج.م</div></div>
                            </div>
                            <div class="info-label mt-2">ملاحظات العمرة</div>
                            <div class="info-value" style="font-size:14px;"><asp:Label ID="lblEngineOverhaulNotes" runat="server" Text="—"></asp:Label></div>
                            <div id="overhaulStatusDiv" runat="server" class="alert mt-2" style="padding:8px; font-size:13px;"><asp:Label ID="lblOverhaulStatus" runat="server"></asp:Label></div>
                        </div></div>
                    </div>

                    <div class="section-header mt-3"><i class="fas fa-sticky-note"></i> الملاحظات</div>
                    <div class="info-card"><asp:TextBox ID="txtNoteView" runat="server" CssClass="form-control" ReadOnly="true" TextMode="MultiLine" Rows="2" /></div>

                    <div class="section-buttons mt-4">
                        <button type="button" id="btnSecLicense" class="btn-section" onclick="showSection('license', this)"><i class="fas fa-id-card"></i> سجل التراخيص <span class="badge-count" id="licenseCount">0</span></button>
                        <button type="button" id="btnSecInsurance" class="btn-section" onclick="showSection('insurance', this)"><i class="fas fa-shield-alt"></i> التأمين <span class="badge-count" id="insuranceCount">0</span></button>
                        <button type="button" id="btnSecMaintenance" class="btn-section" onclick="showSection('maintenance', this)"><i class="fas fa-wrench"></i> الصيانة <span class="badge-count" id="maintenanceCount">0</span></button>
                    </div>

                    <div id="licenseSection" class="section-container">
                        <div class="section-header"><i class="fas fa-id-card"></i> سجل التراخيص</div>
                        <div class="info-card">
                            <asp:UpdatePanel ID="upLicense" runat="server" UpdateMode="Conditional"><ContentTemplate>
                                <asp:GridView ID="gvLicense" runat="server" CssClass="table" AutoGenerateColumns="False" GridLines="None" EmptyDataText="لا توجد تراخيص سابقة" ShowHeaderWhenEmpty="True" AllowPaging="True" PageSize="6" OnPageIndexChanging="GvLicense_PageIndexChanging">
                                    <Columns>
                                        <asp:BoundField DataField="license_number" HeaderText="رقم الترخيص" />
                                        <asp:BoundField DataField="license_type" HeaderText="نوع الترخيص" />
                                        <asp:BoundField DataField="issue_date" HeaderText="تاريخ الإصدار" DataFormatString="{0:yyyy-MM-dd}" />
                                        <asp:BoundField DataField="expiry_date" HeaderText="تاريخ الانتهاء" DataFormatString="{0:yyyy-MM-dd}" />
                                        <asp:BoundField DataField="traffic_unit" HeaderText="وحدة المرور" />
                                        <asp:BoundField DataField="renewal_cost" HeaderText="تكلفة التجديد" DataFormatString="{0:N2}" ItemStyle-CssClass="cost-column" />
                                        <asp:TemplateField HeaderText="الحالة"><ItemTemplate>
                                            <asp:Label runat="server" CssClass='<%# Convert.ToDateTime(Eval("expiry_date")) > DateTime.Now ? "status-active" : "status-expired" %>' Text='<%# Convert.ToDateTime(Eval("expiry_date")) > DateTime.Now ? "ساري" : "منتهي" %>'></asp:Label>
                                        </ItemTemplate></asp:TemplateField>
                                        <asp:TemplateField HeaderText="عرض"><ItemTemplate>
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info" OnClick="ViewLicenseDetails_Click" CommandArgument='<%# Eval("license_id") %>'><i class="fas fa-eye"></i> عرض</asp:LinkButton>
                                        </ItemTemplate></asp:TemplateField>
                                    </Columns>
                                    <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                                </asp:GridView>
                            </ContentTemplate></asp:UpdatePanel>
                        </div>
                    </div>

                    <div id="insuranceSection" class="section-container">
                        <div class="section-header"><i class="fas fa-shield-alt"></i> سجل التأمين</div>
                        <div class="info-card">
                            <asp:UpdatePanel ID="upInsurance" runat="server" UpdateMode="Conditional"><ContentTemplate>
                                <asp:GridView ID="gvInsurance" runat="server" CssClass="table" AutoGenerateColumns="False" GridLines="None" EmptyDataText="لا توجد تأمينات" ShowHeaderWhenEmpty="True" AllowPaging="True" PageSize="6" OnPageIndexChanging="GvInsurance_PageIndexChanging">
                                    <Columns>
                                        <asp:BoundField DataField="company_name" HeaderText="شركة التأمين" />
                                        <asp:BoundField DataField="insurance_name" HeaderText="نوع التأمين" />
                                        <asp:BoundField DataField="start_date" HeaderText="تاريخ البداية" DataFormatString="{0:yyyy-MM-dd}" />
                                        <asp:BoundField DataField="end_date" HeaderText="تاريخ النهاية" DataFormatString="{0:yyyy-MM-dd}" />
                                        <asp:BoundField DataField="cost" HeaderText="التكلفة" DataFormatString="{0:N2}" ItemStyle-CssClass="cost-column" />
                                        <asp:TemplateField HeaderText="عرض"><ItemTemplate>
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info" OnClick="ViewInsurance_Click" CommandArgument='<%# Eval("insurance_id") %>'><i class="fas fa-eye"></i> عرض</asp:LinkButton>
                                        </ItemTemplate></asp:TemplateField>
                                    </Columns>
                                    <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                                </asp:GridView>
                            </ContentTemplate></asp:UpdatePanel>
                        </div>
                    </div>

                    <div id="maintenanceSection" class="section-container">
                        <div class="section-header"><i class="fas fa-wrench"></i> سجل الصيانة <small>(الإدخال والتعديل من صفحة الصيانة)</small></div>
                        <div class="info-card">
                            <asp:UpdatePanel ID="upMaintenance" runat="server" UpdateMode="Conditional"><ContentTemplate>
                                <asp:GridView ID="gvMaintenance" runat="server" CssClass="grid-view" AutoGenerateColumns="False" GridLines="None" EmptyDataText="لا توجد سجلات صيانة لهذه السيارة" ShowHeaderWhenEmpty="True" AllowPaging="True" PageSize="6" OnPageIndexChanging="GvMaintenance_PageIndexChanging">
                                    <Columns>
                                        <asp:BoundField DataField="ServiceDate" HeaderText="تاريخ الصيانة" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="False" />
                                        <asp:BoundField DataField="MaintenanceType" HeaderText="نوع الصيانة" />
                                        <asp:BoundField DataField="PartsNames" HeaderText="قطع الغيار" />
                                        <asp:BoundField DataField="OdometerReading" HeaderText="قراءة العداد" ItemStyle-CssClass="km-column" />
                                        <asp:BoundField DataField="Cost" HeaderText="التكلفة" DataFormatString="{0:N2}" ItemStyle-CssClass="cost-column" />
                                        <asp:BoundField DataField="Notes" HeaderText="ملاحظات" ItemStyle-CssClass="notes-column" />
                                    </Columns>
                                    <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                                </asp:GridView>
                            </ContentTemplate></asp:UpdatePanel>
                        </div>
                    </div>
                </div>
            </asp:View>

            <%-- ================= EDIT ================= --%>
            <asp:View ID="viewEdit" runat="server">
                <%-- the whole panel (header + button + drop-down + grid) is hidden once a car is chosen --%>
                <asp:Panel ID="pnlEditPick" runat="server" CssClass="info-card">
                    <div class="section-header"><i class="fas fa-list"></i> السيارات المسجلة في النظام</div>
                    <div style="text-align:left; margin-bottom:10px;">
                        <asp:Button ID="btnToggleEditGrid" runat="server" Text="عرض قائمة السيارات" CssClass="btn-toggle"
                            OnClick="BtnToggleEditGrid_Click" CausesValidation="false" />
                    </div>
                    <asp:Panel ID="pnlEditGridBody" runat="server" Visible="false">
                        <div class="grid-search-box">
                            <asp:DropDownList ID="ddlEditChassisFind" runat="server" CssClass="form-control" AutoPostBack="true"
                                OnSelectedIndexChanged="DdlEditChassisFind_SelectedIndexChanged"></asp:DropDownList>
                        </div>
                        <asp:GridView ID="gvEditChassis" runat="server" AutoGenerateColumns="False" AllowPaging="True" PageSize="6" DataKeyNames="v_id"
                            OnPageIndexChanging="GvEditChassis_PageIndexChanging" OnRowCommand="GvEditChassis_RowCommand"
                            CssClass="table" GridLines="None" EmptyDataText="لا توجد سيارات مسجلة">
                            <Columns>
                                <asp:BoundField DataField="chassis" HeaderText="رقم الشاسيه" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#0a1f35" />
                                <asp:BoundField DataField="car_display" HeaderText="رقم السيارة" />
                                <asp:BoundField DataField="car_brand" HeaderText="النوع" />
                                <asp:BoundField DataField="car_type_name" HeaderText="الموديل" />
                                <asp:BoundField DataField="v_year" HeaderText="سنة الصنع" />
                                <asp:BoundField DataField="status" HeaderText="الحالة" />
                                <asp:TemplateField HeaderText="تعديل"><ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info" CommandName="SelectCar" CommandArgument='<%# Eval("v_id") %>' CausesValidation="false"><i class="fas fa-edit"></i> تعديل</asp:LinkButton>
                                </ItemTemplate></asp:TemplateField>
                            </Columns>
                            <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                        </asp:GridView>
                    </asp:Panel>
                </asp:Panel>
            </asp:View>
        </asp:MultiView>
    </div>

    <%-- details modal --%>
    <div id="detailsModal" style="display:none; position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(15,32,60,.5); z-index:9999; direction:rtl;">
        <div style="position:relative; width:85%; max-width:900px; margin:50px auto; background:#fff; border-radius:10px; box-shadow:0 5px 20px rgba(15,32,60,.3);">
            <div style="background:#0a1f35; color:#fff; padding:15px 20px; border-radius:10px 10px 0 0; display:flex; justify-content:space-between; align-items:center;">
                <h5 style="margin:0;"><i class="fas fa-info-circle"></i> <span id="modalTitle">تفاصيل</span></h5>
                <button type="button" id="modalCloseBtn" style="background:transparent; border:none; color:#fff; font-size:28px; cursor:pointer; line-height:1;">&times;</button>
            </div>
            <div style="padding:20px; max-height:500px; overflow-y:auto;"><div id="detailsContainer"></div></div>
            <div style="padding:15px 20px; border-top:1px solid #d9e0e8; text-align:left;">
                <button type="button" id="modalFooterCloseBtn" style="background:#4a5d73; color:#fff; border:none; padding:8px 20px; border-radius:5px; cursor:pointer;">إغلاق</button>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        function getEl(id) { return document.getElementById(id) || document.querySelector('[id$="' + id + '"]'); }

        function moveToNext(cur, nextId) {
            if (cur.value.length === cur.maxLength) { var n = getEl(nextId); if (n) n.focus(); }
        }
        function moveToPrevious(cur, prevId) {
            if (cur.value.length === 0 && prevId) { var p = getEl(prevId); if (p) p.focus(); }
        }
        function isArabicLetter(ev) {
            var c = ev.which || ev.keyCode;
            if (c === 8 || c === 9 || c === 13 || c === 37 || c === 39 || c === 46) return true;
            return /[\u0600-\u06FF]/.test(String.fromCharCode(c));
        }
        function isNumber(ev) {
            var c = ev.which || ev.keyCode;
            if (c >= 48 && c <= 57) return true;
            if (c === 8 || c === 9 || c === 13 || c === 37 || c === 39 || c === 46) return true;
            return /[\u0660-\u0669]/.test(String.fromCharCode(c));
        }

        function validateChassisNumber(v) {
            if (!v || v.trim() === '') return { valid: false, message: 'رقم الشاسيه مطلوب' };
            v = v.trim().toUpperCase();
            if (v.length !== 17) return { valid: false, message: 'رقم الشاسيه يجب أن يكون 17 رمزاً بالضبط' };
            if (v.indexOf('I') !== -1 || v.indexOf('O') !== -1) return { valid: false, message: 'رقم الشاسيه لا يمكن أن يحتوي على الحرفين I أو O' };
            if (!/^[A-HJ-NPR-Z0-9]{17}$/.test(v)) return { valid: false, message: 'رقم الشاسيه يجب أن يحتوي فقط على أرقام (0-9) وحروف أبجدية (ما عدا I, O)' };
            return { valid: true, message: 'رقم الشاسيه صحيح' };
        }

        function validateChassisRealTime() {
            var inp = document.getElementById('<%= txtChassis.ClientID %>');
            var msg = document.getElementById('chassisValidationMessage');
            if (!inp || !msg || inp.readOnly) return;
            if (inp.value) {
                var r = validateChassisNumber(inp.value);
                inp.classList.toggle('chassis-invalid', !r.valid);
                inp.classList.toggle('chassis-valid', r.valid);
                msg.className = 'validation-message ' + (r.valid ? 'success' : 'error');
                msg.innerHTML = (r.valid ? '✅ ' : '❌ ') + r.message;
            } else {
                inp.classList.remove('chassis-valid', 'chassis-invalid');
                msg.className = 'validation-message'; msg.innerHTML = '';
            }
        }

        function val(id) { var e = document.getElementById(id); return e ? e.value : ''; }

        function validateForm() {
            var chassis = document.getElementById('<%= txtChassis.ClientID %>');
            if (!chassis.readOnly) {
                if (!chassis.value) { alert('❌ الرجاء إدخال رقم الشاسيه'); chassis.focus(); return false; }
                var cr = validateChassisNumber(chassis.value);
                if (!cr.valid) { alert('❌ ' + cr.message); chassis.focus(); return false; }
            }
            var checks = [
                ['<%= txtMotor.ClientID %>', 'رقم الموتور'],
                ['<%= txtCarLetter1.ClientID %>', 'رقم السيارة (حرف واحد على الأقل)'],
                ['<%= txtCarNumbers.ClientID %>', 'أرقام السيارة'],
                ['<%= ddlCarType.ClientID %>', 'نوع السيارة'],
                ['<%= ddlCarModel.ClientID %>', 'الموديل'],
                ['<%= ddlCarBody.ClientID %>', 'هيكل السيارة'],
                ['<%= ddlYear.ClientID %>', 'سنة الصنع'],
                ['<%= ddlStatus.ClientID %>', 'حالة السيارة'],
                ['<%= ddlFuelType.ClientID %>', 'نوع الوقود'],
                ['<%= ddlNaturalGas.ClientID %>', 'هل السيارة مزودة بغاز طبيعي'],
                ['<%= txtPassengers.ClientID %>', 'عدد الركاب']
            ];
            for (var i = 0; i < checks.length; i++) {
                var el = document.getElementById(checks[i][0]);
                if (el && !el.value) { alert('❌ الرجاء إدخال/اختيار: ' + checks[i][1]); el.focus(); return false; }
            }
            if (val('<%= txtLicenseNumber.ClientID %>')) {
                if (!val('<%= ddlLicenseType.ClientID %>')) { alert('❌ الرجاء اختيار نوع الترخيص'); return false; }
                var iss = val('<%= txtIssueDate.ClientID %>'), exp = val('<%= txtExpiryDate.ClientID %>');
                if (!iss || !exp) { alert('❌ الرجاء إدخال تاريخ إصدار وانتهاء الترخيص'); return false; }
                if (new Date(exp) <= new Date(iss)) { alert('❌ تاريخ الانتهاء يجب أن يكون بعد تاريخ الإصدار'); return false; }
            }
            if (val('<%= ddlInsuranceCompany.ClientID %>')) {
                var s = val('<%= txtInsuranceStartDate.ClientID %>'), e2 = val('<%= txtInsuranceEndDate.ClientID %>');
                if (!s || !e2) { alert('❌ الرجاء إدخال تاريخ بداية ونهاية التأمين الشامل'); return false; }
                if (new Date(e2) <= new Date(s)) { alert('❌ تاريخ نهاية التأمين يجب أن يكون بعد البداية'); return false; }
            }
            return true;
        }

        function showSection(name, btn) {
            var secs = document.getElementsByClassName('section-container');
            for (var i = 0; i < secs.length; i++) secs[i].classList.remove('active');
            var btns = document.getElementsByClassName('btn-section');
            for (var j = 0; j < btns.length; j++) btns[j].classList.remove('active');
            var s = document.getElementById(name + 'Section');
            if (s) s.classList.add('active');
            if (btn) btn.classList.add('active');
        }

        function pageLoad() {
            validateChassisRealTime();
            if (document.getElementById('licenseSection') && !document.querySelector('.section-container.active')) {
                showSection('license', document.getElementById('btnSecLicense'));
            }
        }

        var modalVisible = false;
        function showDetailsModal(title, data) {
            document.getElementById('modalTitle').innerHTML = title;
            var html = '<div class="row">';
            for (var k in data) {
                if (data.hasOwnProperty(k))
                    html += '<div class="col-md-6 mb-3"><div class="border-bottom pb-1"><strong class="text-primary">' + k + ':</strong><br><span class="text-dark">' + (data[k] || '—') + '</span></div></div>';
            }
            document.getElementById('detailsContainer').innerHTML = html + '</div>';
            document.getElementById('detailsModal').style.display = 'block';
            modalVisible = true;
        }
        function closeDetailsModal() { document.getElementById('detailsModal').style.display = 'none'; modalVisible = false; }

        function showLicenseDetailsWithInsurance(d) {
            var data = {
                'رقم الترخيص': d.license_number, 'نوع الترخيص': d.license_type, 'تاريخ الإصدار': d.issue_date,
                'تاريخ الانتهاء': d.expiry_date, 'وحدة المرور': d.traffic_unit, 'تكلفة التجديد': d.renewal_cost + ' ج.م',
                'رقم التسجيل': d.registration_number
            };
            if (d.mandatory_insurance_company && d.mandatory_insurance_company !== '-') {
                data['شركة التأمين الإجباري'] = d.mandatory_insurance_company;
                data['تكلفة التأمين'] = d.mandatory_insurance_cost + ' ج.م';
                data['بداية التأمين'] = d.mandatory_insurance_start_date;
                data['نهاية التأمين'] = d.mandatory_insurance_end_date;
            }
            showDetailsModal('تفاصيل الترخيص', data);
        }

        document.addEventListener('DOMContentLoaded', function () {
            document.getElementById('modalCloseBtn').onclick = closeDetailsModal;
            document.getElementById('modalFooterCloseBtn').onclick = closeDetailsModal;
            var m = document.getElementById('detailsModal');
            m.onclick = function (e) { if (e.target === m) closeDetailsModal(); };
            document.onkeyup = function (e) { if (e.keyCode === 27 && modalVisible) closeDetailsModal(); };
        });
    </script>
</asp:Content>
