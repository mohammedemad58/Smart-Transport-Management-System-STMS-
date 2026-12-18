<%@ Page Language="C#" AutoEventWireup="true"
    MasterPageFile="~/Site.master"
    CodeBehind="role_permissions.aspx.cs"
    Inherits="car_WebApplication1.role_permissions" %>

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

        .enhanced-dropdown {
            text-align: right; background: #fff; border: 2px solid #d9e0e8;
            border-radius: 8px; height: 45px; width: 100%; padding: 0 10px;
        }

        .enhanced-dropdown:focus {
            border-color: #0e2a47; box-shadow: 0 0 0 3px rgba(14,42,71,0.1); outline: none;
        }

        .btn-save {
            background: #0e2a47; color: white; border: none; height: 45px;
            font-size: 16px; font-weight: bold; border-radius: 8px; transition: all 0.3s ease;
        }
        .btn-save:hover { background: #173b60; color: white; transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }

        .btn-light-action {
            background: #4a5d73; color: white; border: none; height: 45px;
            font-size: 15px; font-weight: bold; border-radius: 8px;
        }
        .btn-light-action:hover { background: #3b4b5e; color: white; }

        .section-header {
            background: linear-gradient(90deg, #0e2a47, #ffffff); padding: 10px 15px;
            border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #0f203c; font-size: 18px;
        }
        .section-header i { margin-left: 10px; color: #0e2a47; }

        .table-header { background-color: #0e2a47; color: white; }
        .table-row:hover { background-color: #f1f4f8; }
        .table-alt-row { background-color: #f8f9fa; }

        /* One card per page; its sections are check-boxes inside the card */
        .page-card { border: 1.5px solid #d9e0e8; border-radius: 10px; margin-bottom: 14px; background: #fff; overflow: hidden; }
        .page-card-head {
            display: flex; align-items: center; flex-wrap: wrap; gap: 10px;
            background: #f4f6f8; padding: 10px 14px; border-bottom: 1px solid #e3e8ee;
        }
        .page-card-head i { color: #0e2a47; }
        .page-card-head strong { font-size: 16px; }
        .page-file { color: #4a5d73; font-size: 12px; direction: ltr; }
        .page-all { margin-right: auto; margin-left: 0; font-size: 13px; color: #4a5d73; cursor: pointer; font-weight: bold; }
        .page-all input { margin-left: 6px; accent-color: #0e2a47; }

        .sections-list table { width: 100%; }
        .sections-list td { width: 33%; padding: 8px 14px; vertical-align: middle; }
        .sections-list input[type=checkbox] { width: 18px; height: 18px; margin-left: 8px; vertical-align: middle; accent-color: #0e2a47; }
        .sections-list label { cursor: pointer; font-size: 15px; vertical-align: middle; }

        .hint { color: #6b7c90; font-size: 13px; margin-top: 12px; }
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

        @media (max-width: 992px) { .sections-list td { width: 50%; } }
        @media (max-width: 576px) { .sections-list td { width: 100%; display: block; } }
    </style>

    <div class="container-fluid" style="padding: 25px;">

        <h2 class="page-title">
            <i class="fas fa-user-shield"></i>
            صلاحيات الصفحات
        </h2>

        <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="alert" style="border-radius:10px; margin-bottom:20px; font-weight:bold;">
            <asp:Literal ID="litMessage" runat="server"></asp:Literal>
        </asp:Panel>

        <!-- Choose the role and its pages -->
        <!-- remembers the open tab across postbacks -->
        <asp:HiddenField ID="hdnActiveTab" runat="server" Value="tabEntry" />

        <!-- Tab buttons (data-tab = id of the pane) -->
        <div class="tabs-bar">
            <button type="button" class="tab-btn-custom" data-tab="tabEntry"><i class="fas fa-user-lock"></i>إدخال وتعديل الصلاحيات</button>
            <button type="button" class="tab-btn-custom" data-tab="tabView"><i class="fas fa-list"></i>عرض ملخص الصلاحيات</button>
        </div>

        <div id="tabEntry" class="tab-pane-custom">
<div class="search-box">
            <div class="section-header">
                <i class="fas fa-sliders-h"></i>
                اختر الصلاحية ثم حدد الصفحات التي تظهر لها
            </div>

            <div class="row">
                <div class="col-md-4 form-group">
                    <label class="form-label">الصلاحية / المهنة</label>
                    <asp:DropDownList ID="ddlRole" runat="server" CssClass="enhanced-dropdown"
                        AutoPostBack="true" OnSelectedIndexChanged="ddlRole_SelectedIndexChanged">
                    </asp:DropDownList>
                </div>
            </div>

            <label class="form-label">كل الصفحات وأجزاء كل صفحة</label>
            <div class="pages-list">
                <asp:Repeater ID="rptPages" runat="server" OnItemDataBound="rptPages_ItemDataBound">
                    <ItemTemplate>
                        <div class="page-card">
                            <div class="page-card-head">
                                <i class="fas <%# Eval("Icon") %>"></i>
                                <strong><%#: Eval("Title") %></strong>
                                <label class="page-all">
                                    <input type="checkbox" class="pg-all" /> تحديد كل أجزاء الصفحة
                                </label>
                            </div>
                            <asp:HiddenField ID="hfPath" runat="server" Value='<%# Eval("Path") %>' />
                            <div class="sections-list">
                                <asp:CheckBoxList ID="cblSections" runat="server" RepeatLayout="Table"
                                    RepeatDirection="Horizontal" RepeatColumns="3" CellPadding="0" CellSpacing="0">
                                </asp:CheckBoxList>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>

            <div class="hint">
                <i class="fas fa-info-circle"></i>
                لا توجد صلاحيات افتراضية: الصلاحية لا ترى إلا ما تم تحديده هنا. تظهر الصفحة للصلاحية إذا تم تحديد جزء واحد على الأقل منها،
                وكل جزء (إدخال / عرض / تعديل / حذف ...) يظهر أو يختفي داخل الصفحة حسب التحديد.
                المدير يرى كل الصفحات ولا يتأثر بهذه الإعدادات. أعطِ جزء «إدخال وتعديل الصلاحيات» لصلاحية موثوقة فقط، لأنه يسمح لها بتغيير صلاحيات الجميع.
                ملاحظة: جزء "التعديل" يُظهر معه قائمة الاختيار التي يحتاجها، دون أن يعطي جزء "العرض" الكامل.
            </div>

            <div class="row mt-3">
                <div class="col-md-3 mb-2">
                    <asp:Button ID="btnSave" runat="server" Text="حفظ الصلاحيات" CssClass="btn btn-save w-100" OnClick="btnSave_Click" />
                </div>
                <div class="col-md-3 mb-2">
                    <asp:Button ID="btnSelectAll" runat="server" Text="تحديد الكل" CssClass="btn btn-light-action w-100" OnClick="btnSelectAll_Click" />
                </div>
                <div class="col-md-3 mb-2">
                    <asp:Button ID="btnClearAll" runat="server" Text="إلغاء الكل" CssClass="btn btn-light-action w-100" OnClick="btnClearAll_Click" />
                </div>
            </div>
        </div>
        </div>

        <!-- Summary of every role -->
        <div id="tabView" class="tab-pane-custom">
<div class="result-box">
            <div class="section-header">
                <i class="fas fa-list"></i>
                ملخص الصلاحيات الحالية
            </div>

            <div class="table-responsive">
                <asp:GridView ID="gvSummary" runat="server" AutoGenerateColumns="false"
                    CssClass="table table-bordered" GridLines="None" Width="100%"
                    EmptyDataText="لا توجد بيانات">
                    <HeaderStyle CssClass="table-header" />
                    <RowStyle CssClass="table-row" />
                    <AlternatingRowStyle CssClass="table-alt-row" />
                    <Columns>
                        <asp:BoundField DataField="role_title" HeaderText="الصلاحية / المهنة" ItemStyle-Width="20%" />
                        <asp:BoundField DataField="pages_count" HeaderText="عدد الصفحات" ItemStyle-Width="10%" />
                        <asp:BoundField DataField="pages_text" HeaderText="الصفحات" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
        </div>

    </div>

    <script type="text/javascript">
        (function () {
            function cardBoxes(card) { return card.querySelectorAll('.sections-list input[type=checkbox]'); }
            function syncCard(card) {
                var boxes = cardBoxes(card), all = card.querySelector('.pg-all'), n = 0, i;
                for (i = 0; i < boxes.length; i++) if (boxes[i].checked) n++;
                if (all) all.checked = boxes.length > 0 && n === boxes.length;
            }
            document.addEventListener('change', function (e) {
                var t = e.target, card = t.closest ? t.closest('.page-card') : null;
                if (!card) return;
                if (t.classList.contains('pg-all')) {
                    var boxes = cardBoxes(card), i;
                    for (i = 0; i < boxes.length; i++) boxes[i].checked = t.checked;
                } else {
                    syncCard(card);
                }
            });
            document.addEventListener('DOMContentLoaded', function () {
                var cards = document.querySelectorAll('.page-card'), i;
                for (i = 0; i < cards.length; i++) syncCard(cards[i]);
            });
        })();
    </script>

    <script type="text/javascript">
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

            show((hid && hid.value) ? hid.value : 'tabEntry');
        })();
    </script>

</asp:Content>
