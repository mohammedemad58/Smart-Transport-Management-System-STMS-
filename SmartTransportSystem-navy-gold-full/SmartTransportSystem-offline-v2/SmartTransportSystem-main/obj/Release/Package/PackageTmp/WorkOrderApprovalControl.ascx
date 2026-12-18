<%@ Control Language="C#" AutoEventWireup="true" 
    CodeBehind="WorkOrderApprovalControl.ascx.cs" 
    Inherits="car_WebApplication1.WorkOrderApprovalControl" %>
<style>
    .appr-title { color: #0f203c; font-weight: bold; font-size: 28px; margin-bottom: 25px; }
    .appr-box { border: 2px solid #0f203c; border-radius: 10px; padding: 20px; background-color: #fff; margin-bottom: 25px; }
    .appr-result { border: 2px solid #0f203c; border-radius: 10px; padding: 25px; margin-top: 20px; background-color: #f8f9fa; }
    .appr-label { font-weight: bold; margin-bottom: 8px; color: #0f203c; font-size: 14px; display: block; }
    .appr-input { height: 45px; font-size: 15px; background: #fff; border: 2px solid #d9e0e8; border-radius: 8px; }
    .appr-input:focus { border-color: #0e2a47; box-shadow: 0 0 0 3px rgba(14,42,71,0.1); outline: none; }
    .appr-section { background: linear-gradient(90deg, #0e2a47, #ffffff); padding: 10px 15px; border-radius: 8px; margin-bottom: 20px; font-weight: bold; color: #0f203c; font-size: 18px; }
    .appr-section i { margin-left: 10px; color: #0e2a47; }
    .appr-btn-search { background-color: #0e2a47; color: #fff; font-weight: bold; height: 45px; font-size: 16px; border: none; border-radius: 8px; }
    .appr-btn-search:hover { background-color: #173b60; color: #fff; }
    .appr-btn { height: 50px; font-size: 16px; font-weight: bold; border-radius: 8px; border: none; color: #fff; transition: all 0.3s ease; }
    .appr-btn:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(15,32,60,0.2); }
    .appr-approve { background: #059669; }
    .appr-reject { background: #dc2626; }
    .appr-back { background: #4a5d73; }
    .appr-info { background: #eaf6fc; border-right: 4px solid #0e2a47; padding: 15px; border-radius: 8px; margin-bottom: 20px; }
    .appr-info div { font-size: 16px; margin-bottom: 8px; }
    .appr-info strong { color: #0e2a47; }
    .appr-header { background-color: #0e2a47; color: white; }
    .appr-badge { display: inline-block; padding: 4px 12px; border-radius: 16px; font-size: 12px; font-weight: bold; color: white; white-space: nowrap; }
    .appr-b-wait { background-color: #d97706; }
    .appr-b-ok { background-color: #059669; }
    .appr-b-no { background-color: #dc2626; }
    .appr-b-grey { background-color: #4a5d73; }
</style>

<div class="container mt-4" dir="rtl" style="direction: rtl; text-align: right;">

    <div class="text-center">
        <h2 class="appr-title">
            <i class="fas fa-user-check" style="color: #0e2a47; margin-left: 10px;"></i>
            <asp:Label ID="lblTitle" runat="server"></asp:Label>
        </h2>
    </div>

    <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-danger text-center d-block" Visible="false"></asp:Label>
    <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success text-center d-block" Visible="false"></asp:Label>

    <!-- ===== LIST ===== -->
    <asp:Panel ID="pnlList" runat="server">

        <div class="appr-box">
            <div class="row g-3">
                <div class="col-md-4">
                    <label class="appr-label">الحالة</label>
                    <asp:DropDownList ID="ddlFilter" runat="server" CssClass="form-control appr-input" AutoPostBack="true" OnSelectedIndexChanged="ddlFilter_SelectedIndexChanged">
                        <asp:ListItem Text="بانتظار قراري" Value="waiting" Selected="True"></asp:ListItem>
                        <asp:ListItem Text="تمت الموافقة" Value="approved"></asp:ListItem>
                        <asp:ListItem Text="تم الرفض" Value="rejected"></asp:ListItem>
                        <asp:ListItem Text="الكل" Value="all"></asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="col-md-5">
                    <label class="appr-label">بحث (رقم الأمر / رقم السيارة / اسم السائق)</label>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control appr-input" placeholder="اكتب للبحث"></asp:TextBox>
                </div>
                <div class="col-md-3 d-flex align-items-end">
                    <asp:Button ID="btnSearch" runat="server" Text="بحث" CssClass="btn appr-btn-search w-100" OnClick="btnSearch_Click" />
                </div>
            </div>
        </div>

        <div class="appr-result">
            <div class="appr-section"><i class="fas fa-list"></i> أوامر الشغل</div>
            <div class="table-responsive">
                <asp:GridView ID="gvOrders" runat="server" CssClass="table table-striped table-bordered table-hover"
                    AutoGenerateColumns="false" EmptyDataText="لا توجد أوامر شغل" GridLines="None"
                    OnRowCommand="gvOrders_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="mission_id" HeaderText="رقم الأمر" />
                        <asp:BoundField DataField="order_date" HeaderText="التاريخ" DataFormatString="{0:yyyy-MM-dd}" />
                        <asp:BoundField DataField="car_number" HeaderText="رقم السيارة" />
                        <asp:BoundField DataField="driver_name" HeaderText="اسم السائق" />
                        <asp:BoundField DataField="mission_type" HeaderText="نوع المأمورية" />
                        <asp:BoundField DataField="mission_details" HeaderText="التفاصيل" />
                        <asp:TemplateField HeaderText="قراري">
                            <ItemTemplate>
                                <span class='<%# GetMyStatusClass(Eval("my_status"), Eval("approval_status")) %>'><%# GetMyStatusText(Eval("my_status"), Eval("approval_status")) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="إجراءات">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnOpen" runat="server" CommandName="OpenOrder" CommandArgument='<%# Eval("mission_id") %>' CssClass="btn btn-sm btn-info">
                                    <i class="fas fa-eye"></i> عرض
                                </asp:LinkButton>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <HeaderStyle CssClass="appr-header" BackColor="#0e2a47" ForeColor="White" />
                </asp:GridView>
            </div>
        </div>
    </asp:Panel>

    <!-- ===== DETAILS + DECISION ===== -->
    <asp:Panel ID="pnlDetail" runat="server" Visible="false" CssClass="appr-result">
        <div class="appr-section"><i class="fas fa-info-circle"></i> بيانات أمر الشغل</div>

        <asp:Literal ID="litDetails" runat="server"></asp:Literal>

        <asp:Panel ID="pnlDecision" runat="server">
            <div class="appr-section"><i class="fas fa-gavel"></i> القرار</div>
            <div class="row g-3">
                <div class="col-md-12">
                    <label class="appr-label">سبب الرفض (مطلوب عند الرفض فقط)</label>
                    <asp:TextBox ID="txtReason" runat="server" CssClass="form-control appr-input" TextMode="MultiLine" Rows="3" MaxLength="500" style="height: auto;"></asp:TextBox>
                </div>
            </div>
            <div class="row mt-4">
                <div class="col-md-4 text-center">
                    <asp:Button ID="btnApprove" runat="server" Text="موافقة" CssClass="btn appr-btn appr-approve w-100"
                        OnClick="btnApprove_Click" OnClientClick="return confirm('هل أنت متأكد من الموافقة على أمر الشغل؟');" />
                </div>
                <div class="col-md-4 text-center">
                    <asp:Button ID="btnReject" runat="server" Text="رفض" CssClass="btn appr-btn appr-reject w-100"
                        OnClick="btnReject_Click" OnClientClick="return confirm('هل أنت متأكد من رفض أمر الشغل؟');" />
                </div>
                <div class="col-md-4 text-center">
                    <asp:Button ID="btnBack" runat="server" Text="رجوع" CssClass="btn appr-btn appr-back w-100" OnClick="btnBack_Click" />
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlBackOnly" runat="server" Visible="false">
            <div class="row mt-4">
                <div class="col-md-4">
                    <asp:Button ID="btnBack2" runat="server" Text="رجوع" CssClass="btn appr-btn appr-back w-100" OnClick="btnBack_Click" />
                </div>
            </div>
        </asp:Panel>
    </asp:Panel>

</div>
