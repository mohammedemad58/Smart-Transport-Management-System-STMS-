<%@ Page Title="موافقة كاتب الجراج" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true"
    CodeBehind="GarageWriterApproval.aspx.cs"
    Inherits="car_WebApplication1.GarageWriterApproval" %>

<%@ Register Src="~/WorkOrderApprovalControl.ascx" TagPrefix="uc" TagName="Approval" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <uc:Approval ID="ucApproval" runat="server" Step="1" />
</asp:Content>