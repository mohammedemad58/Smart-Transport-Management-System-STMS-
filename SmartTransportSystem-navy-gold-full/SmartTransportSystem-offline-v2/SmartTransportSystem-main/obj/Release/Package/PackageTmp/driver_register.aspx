<%@ Page Language="C#" AutoEventWireup="true"
    MasterPageFile="~/Site.master"
    CodeBehind="driver_register.aspx.cs"
    Inherits="car_WebApplication1.driver_register" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        .page-title { font-weight: bold; color: #0f203c; font-size: 28px; margin-bottom: 25px; }

        .search-box {
            border: 2px solid #0f203c; border-radius: 14px; padding: 25px;
            background-color: #fff; margin-bottom: 25px;
        }

        .result-box {
            border: 2px solid #0f203c; border-radius: 14px; padding: 25px;
            margin-top: 20px; background-color: #f8f9fa;
        }

        .form-label { font-weight: bold; margin-bottom: 8px; color: #0f203c; font-size: 14px; }

        .form-control, .enhanced-dropdown {
            text-align: right; background: #fff; border: 2px solid #d9e0e8;
            border-radius: 8px; transition: all 0.3s ease; height: 45px; width: 100%; padding: 0 10px;
        }

        /* Remove the lock icon shown inside the text boxes (username / password / confirm password) */
        .search-box input.form-control { background-image: none !important; padding: 0 10px !important; }

        .form-control:focus, .enhanced-dropdown:focus {
            border-color: #0e2a47; box-shadow: 0 0 0 3px rgba(14,42,71,0.1); outline: none;
        }

        .btn-save {
            background: #0e2a47; color: white; border: none; height: 45px; font-size: 16px;
            font-weight: bold; border-radius: 8px; transition: all 0.3s ease;
        }
        .btn-save:hover { background: #173b60; color: white; transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }

        .btn-clear {
            background: #4a5d73; color: white; border: none; height: 45px; font-size: 16px;
            font-weight: bold; border-radius: 8px;
        }
        .btn-clear:hover { background: #3b4b5e; color: white; }

        .section-header {
            background: linear-gradient(90deg, #0e2a47, #ffffff); padding: 10px 15px; border-radius: 8px;
            margin-bottom: 20px; font-weight: bold; color: #0f203c; font-size: 18px;
        }
        .section-header i { margin-left: 10px; color: #0e2a47; }

        .table-header { background-color: #0e2a47; color: white; }
        .table-row:hover { background-color: #f1f4f8; }
        .table-alt-row { background-color: #f8f9fa; }

        .btn-warning { background: #d97706; color: #0f203c; border: none; padding: 5px 12px; border-radius: 4px; }
        .btn-warning:hover { background: #b45309; }
        .btn-edit { background: #1a558f; color: #fff; border: none; padding: 5px 12px; border-radius: 4px; }
        .btn-edit:hover { background: #0b2e57; color: #fff; }

        .form-group { margin-bottom: 18px; }

        /* ---- tabs ---- */
        .tabs-bar { display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 20px; border-bottom: 3px solid #0e2a47; }
        .tab-btn-custom {
            background: #fff; border: 2px solid #d9e0e8; border-bottom: none; border-radius: 10px 10px 0 0;
            padding: 10px 22px; font-weight: bold; font-size: 15px; color: #0f203c; cursor: pointer; transition: all .2s;
        }
        .tab-btn-custom i { margin-left: 8px; color: #0e2a47; }
        .tab-btn-custom:hover { background: #eef2f7; }
        .tab-btn-custom.active { background: #0e2a47; color: #fff; border-color: #0e2a47; }
        .tab-btn-custom.active i { color: #fff; }

        .tab-pane-custom { display: none; }
        .tab-pane-custom.active { display: block; }

        .edit-box { border: 2px dashed #0e2a47; border-radius: 14px; padding: 25px; background: #f8f9fa; margin-bottom: 25px; }
    </style>

    <div class="container-fluid" style="padding: 25px;">

        <h2 class="page-title">
            <i class="fas fa-user-plus"></i>
            تسجيل الحسابات
        </h2>

        <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="alert" style="border-radius:10px; margin-bottom:20px; font-weight:bold;">
            <asp:Literal ID="litMessage" runat="server"></asp:Literal>
        </asp:Panel>

        <!-- remembers the open tab across postbacks -->
        <asp:HiddenField ID="hdnActiveTab" runat="server" Value="tabEntry" />

        <!-- Tab buttons (data-tab = id of the pane; role_permissions hides the ones the role does not have) -->
        <div class="tabs-bar">
            <button type="button" class="tab-btn-custom" data-tab="tabEntry"><i class="fas fa-user-plus"></i>إدخال حساب جديد</button>
            <button type="button" class="tab-btn-custom" data-tab="tabView"><i class="fas fa-list"></i>عرض الحسابات</button>
            <button type="button" class="tab-btn-custom" data-tab="tabEdit"><i class="fas fa-user-edit"></i>تعديل حساب</button>
        </div>

        <!-- ================= Tab 1: entry ================= -->
        <div id="tabEntry" class="tab-pane-custom">
            <div class="search-box">
                <div class="section-header">
                    <i class="fas fa-id-card"></i>
                    بيانات الحساب الجديد
                </div>

                <div class="row">
                    <div class="col-md-4 form-group">
                        <label class="form-label">اسم الموظف</label>
                        <asp:DropDownList ID="ddlDriverEmployee" runat="server" CssClass="enhanced-dropdown">
                        </asp:DropDownList>
                    </div>

                    <div class="col-md-4 form-group">
                        <label class="form-label">المهنة</label>
                        <asp:DropDownList ID="ddlPosition" runat="server" CssClass="enhanced-dropdown">
                        </asp:DropDownList>
                    </div>

                    <div class="col-md-4 form-group">
                        <label class="form-label">اسم المستخدم</label>
                        <asp:TextBox ID="txtUserName" runat="server" CssClass="form-control" placeholder="اسم الدخول"
                            autocomplete="off" data-lpignore="true" data-1p-ignore="true" data-bwignore="true" data-form-type="other"></asp:TextBox>
                    </div>

                    <div class="col-md-4 form-group">
                        <label class="form-label">كلمة المرور</label>
                        <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" TextMode="Password" placeholder="كلمة المرور"
                            autocomplete="new-password" data-lpignore="true" data-1p-ignore="true" data-bwignore="true" data-form-type="other"></asp:TextBox>
                    </div>

                    <div class="col-md-4 form-group">
                        <label class="form-label">تأكيد كلمة المرور</label>
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control" TextMode="Password" placeholder="أعد كتابة كلمة المرور"
                            autocomplete="new-password" data-lpignore="true" data-1p-ignore="true" data-bwignore="true" data-form-type="other"></asp:TextBox>
                    </div>
                </div>

                <div class="row mt-3">
                    <div class="col-md-3">
                        <asp:Button ID="btnSave" runat="server" Text="حفظ الحساب" CssClass="btn btn-save w-100" OnClick="btnSave_Click" />
                    </div>
                    <div class="col-md-3">
                        <asp:Button ID="btnClear" runat="server" Text="مسح الحقول" CssClass="btn btn-clear w-100" OnClick="btnClear_Click" CausesValidation="false" />
                    </div>
                </div>
            </div>
        </div>

        <!-- ================= Tab 2: view ================= -->
        <div id="tabView" class="tab-pane-custom">
            <div class="result-box" style="margin-top:0;">
                <div class="section-header">
                    <i class="fas fa-list"></i>
                    الحسابات الحالية
                </div>

                <div class="table-responsive">
                    <asp:GridView ID="gvDriverLogins" runat="server" AutoGenerateColumns="false"
                        CssClass="table table-bordered" GridLines="None" Width="100%"
                        EmptyDataText="لا توجد حسابات مسجلة بعد" DataKeyNames="user_id">
                        <HeaderStyle CssClass="table-header" />
                        <RowStyle CssClass="table-row" />
                        <AlternatingRowStyle CssClass="table-alt-row" />
                        <Columns>
                            <asp:BoundField DataField="user_id" HeaderText="#" />
                            <asp:BoundField DataField="user_name" HeaderText="اسم المستخدم" />
                            <asp:BoundField DataField="employee_name" HeaderText="اسم الموظف" />
                            <asp:BoundField DataField="role_display" HeaderText="المهنه / الصلاحية" />
                            <asp:BoundField DataField="created_at" HeaderText="تاريخ الإنشاء" DataFormatString="{0:yyyy-MM-dd}" />
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

        <!-- ================= Tab 3: edit ================= -->
        <div id="tabEdit" class="tab-pane-custom">

            <asp:Panel ID="pnlEditForm" runat="server" Visible="false">
                <div class="edit-box">
                    <div class="section-header">
                        <i class="fas fa-user-edit"></i>
                        تعديل الحساب:
                        <asp:Label ID="lblEditEmployee" runat="server"></asp:Label>
                    </div>

                    <asp:HiddenField ID="hdnEditUserId" runat="server" />

                    <div class="row">
                        <div class="col-md-4 form-group">
                            <label class="form-label">اسم المستخدم</label>
                            <asp:TextBox ID="txtEditUserName" runat="server" CssClass="form-control"
                                autocomplete="off" data-lpignore="true" data-1p-ignore="true" data-bwignore="true" data-form-type="other"></asp:TextBox>
                        </div>

                        <div class="col-md-4 form-group">
                            <label class="form-label">المهنة</label>
                            <asp:DropDownList ID="ddlEditPosition" runat="server" CssClass="enhanced-dropdown">
                            </asp:DropDownList>
                        </div>

                        <div class="col-md-4 form-group"></div>

                        <div class="col-md-4 form-group">
                            <label class="form-label">كلمة مرور جديدة (اتركها فارغة بدون تغيير)</label>
                            <asp:TextBox ID="txtEditPassword" runat="server" CssClass="form-control" TextMode="Password"
                                autocomplete="new-password" data-lpignore="true" data-1p-ignore="true" data-bwignore="true" data-form-type="other"></asp:TextBox>
                        </div>

                        <div class="col-md-4 form-group">
                            <label class="form-label">تأكيد كلمة المرور الجديدة</label>
                            <asp:TextBox ID="txtEditConfirmPassword" runat="server" CssClass="form-control" TextMode="Password"
                                autocomplete="new-password" data-lpignore="true" data-1p-ignore="true" data-bwignore="true" data-form-type="other"></asp:TextBox>
                        </div>
                    </div>

                    <div class="row mt-3">
                        <div class="col-md-3">
                            <asp:Button ID="btnUpdateAccount" runat="server" Text="حفظ التعديلات" CssClass="btn btn-save w-100" OnClick="btnUpdateAccount_Click" />
                        </div>
                        <div class="col-md-3">
                            <asp:Button ID="btnCancelEdit" runat="server" Text="إلغاء" CssClass="btn btn-clear w-100" OnClick="btnCancelEdit_Click" CausesValidation="false" />
                        </div>
                    </div>
                </div>
            </asp:Panel>

            <div class="result-box" style="margin-top:0;">
                <div class="section-header">
                    <i class="fas fa-users-cog"></i>
                    اختر الحساب المراد تعديله
                </div>

                <div class="table-responsive">
                    <asp:GridView ID="gvEditLogins" runat="server" AutoGenerateColumns="false"
                        CssClass="table table-bordered" GridLines="None" Width="100%"
                        EmptyDataText="لا توجد حسابات مسجلة بعد"
                        OnRowCommand="gvEditLogins_RowCommand" DataKeyNames="user_id">
                        <HeaderStyle CssClass="table-header" />
                        <RowStyle CssClass="table-row" />
                        <AlternatingRowStyle CssClass="table-alt-row" />
                        <Columns>
                            <asp:BoundField DataField="user_id" HeaderText="#" />
                            <asp:BoundField DataField="user_name" HeaderText="اسم المستخدم" />
                            <asp:BoundField DataField="employee_name" HeaderText="اسم الموظف" />
                            <asp:BoundField DataField="role_display" HeaderText="المهنه / الصلاحية" />
                            <asp:TemplateField HeaderText="إجراءات">
                                <ItemTemplate>
                                    <asp:Button ID="btnEditAccount" runat="server" Text="تعديل"
                                        CssClass="btn btn-edit btn-sm"
                                        CommandName="EditAccount"
                                        CommandArgument='<%# Eval("user_id") %>' />
                                    <asp:Button ID="btnResetPassword" runat="server" Text="إعادة تعيين كلمة المرور"
                                        CssClass="btn btn-warning btn-sm"
                                        CommandName="ResetPassword"
                                        CommandArgument='<%# Eval("user_id") %>'
                                        OnClientClick="return confirm('سيتم تعيين كلمة مرور جديدة لهذا الحساب. متابعة؟');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

    </div>

    <script>
        // @ts-nocheck
        (function () {
    var hid = document.getElementById('<%= hdnActiveTab.ClientID %>');
    var buttons = document.querySelectorAll('.tab-btn-custom');
    var panes = document.querySelectorAll('.tab-pane-custom');

    function show(id) {
        for (var i = 0; i < panes.length; i++) panes[i].classList.toggle('active', panes[i].id === id);
        for (var j = 0; j < buttons.length; j++) buttons[j].classList.toggle('active', buttons[j].getAttribute('data-tab') === id);
        if (hid) hid.value = id;
    }

    for (var k = 0; k < buttons.length; k++) {
        buttons[k].addEventListener('click', function () { show(this.getAttribute('data-tab')); });
    }

    // role_permissions opens the first allowed tab when the open one is not allowed
    show((hid && hid.value) ? hid.value : 'tabEntry');
})();
</script>

</asp:Content>
