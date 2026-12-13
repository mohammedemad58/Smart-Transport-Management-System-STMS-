<%@ Page Title="موافقة مدير التشغيل" Language="C#" MasterPageFile="~/Site.master" %>
<%@ Register Src="~/WorkOrderApprovalControl.ascx" TagPrefix="uc" TagName="Approval" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <uc:Approval ID="ucApproval" runat="server" Step="3" />
</asp:Content>
