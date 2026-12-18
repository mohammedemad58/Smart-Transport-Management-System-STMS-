<%@ Page Title="موافقة ملاحظ المركبات" Language="C#" MasterPageFile="~/Site.master" %>
<%@ Register Src="~/WorkOrderApprovalControl.ascx" TagPrefix="uc" TagName="Approval" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <uc:Approval ID="ucApproval" runat="server" Step="2" />
</asp:Content>
