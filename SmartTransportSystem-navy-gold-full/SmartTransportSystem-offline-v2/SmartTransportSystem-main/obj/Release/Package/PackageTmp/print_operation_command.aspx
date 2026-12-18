<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="print_operation_command.aspx.cs" 
    Inherits="car_WebApplication1.print_operation_command" %>

<!DOCTYPE html>
<html dir="rtl">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>طباعة أمر الشغل</title>
    <style>
        body {
            font-family: 'Arial', 'Segoe UI', sans-serif;
            margin: 20px;
            background-color: #fff;
        }
        .print-container {
            border: 2px solid #0f203c;
            padding: 30px;
            max-width: 800px;
            margin: 0 auto;
            background-color: #fff;
        }
        .header {
            text-align: center;
            margin-bottom: 30px;
            border-bottom: 3px solid #0e2a47;
            padding-bottom: 15px;
        }
        .company-name {
            font-size: 24px;
            font-weight: bold;
            color: #0e2a47;
        }
        .document-title {
            font-size: 20px;
            font-weight: bold;
            margin-top: 10px;
        }
        .work-order-info {
            background-color: #f8f9fa;
            padding: 15px;
            border-radius: 5px;
            margin-bottom: 20px;
        }
        .info-grid {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 15px;
            margin-bottom: 20px;
        }
        .info-item {
            margin-bottom: 10px;
        }
        .info-label {
            font-weight: bold;
            color: #0f203c;
            margin-bottom: 5px;
        }
        .info-value {
            color: #4a5d73;
            padding: 5px 10px;
            background-color: #f8f9fa;
            border-radius: 3px;
            border: 1px solid #d9e0e8;
        }
        .signatures {
            margin-top: 40px;
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 20px;
            text-align: center;
        }
        .signature-line {
            border-top: 1px solid #0f203c;
            width: 80%;
            margin: 0 auto;
            padding-top: 10px;
        }
        .footer {
            text-align: center;
            margin-top: 30px;
            font-size: 12px;
            color: #4a5d73;
            border-top: 1px solid #d9e0e8;
            padding-top: 10px;
        }
        @media print {
            body {
                margin: 0;
                padding: 0;
            }
            .print-container {
                border: none;
                padding: 0;
            }
            .no-print {
                display: none;
            }
            button {
                display: none;
            }
        }
    </style>
</head>
<body>
    <div class="print-container">
        <div class="header">
            <div class="company-name">إدارة التشغيل والنقل</div>
            <div class="document-title">أمر شغل رقم: <span id="workOrderId"></span></div>
        </div>
        
        <div class="work-order-info">
            <div style="text-align: center; font-weight: bold; margin-bottom: 10px;">
                بيانات أمر الشغل
            </div>
            <div id="workOrderDetails">
                <!-- Details will be loaded here -->
            </div>
        </div>
        
        <div class="signatures">
            <div>
                <div>اسم السائق</div>
                <div class="signature-line"></div>
            </div>
            <div>
                <div>كاتب الجراج</div>
                <div class="signature-line"></div>
            </div>
            <div>
                <div>مدير التشغيل</div>
                <div class="signature-line"></div>
            </div>
        </div>
        
        <div class="footer">
            <div>تاريخ الطباعة: <span id="printDate"></span></div>
            <div>هذا المستند تم إنشاؤه تلقائياً من نظام إدارة السيارات</div>
        </div>
    </div>
    
    <div class="no-print" style="text-align: center; margin-top: 20px;">
        <button onclick="window.print()" style="padding: 10px 20px; background-color: #0e2a47; color: white; border: none; border-radius: 5px; cursor: pointer;">
            طباعة المستند
        </button>
        <button onclick="window.close()" style="padding: 10px 20px; background-color: #4a5d73; color: white; border: none; border-radius: 5px; cursor: pointer; margin-left: 10px;">
            إغلاق
        </button>
    </div>
    
    <script>
        // @ts-nocheck
        (function () {
            function setText(id, text) { var el = document.getElementById(id); if (el) el.textContent = text; }
            function setHtml(id, html) { var el = document.getElementById(id); if (el) el.innerHTML = html; }

            // Get work order ID from URL
            var urlParams = new URLSearchParams(window.location.search);
            var workOrderId = urlParams.get('id');

            if (workOrderId) {
                setText('workOrderId', workOrderId);

                // Load work order details via AJAX
                fetch('print_operation_command.aspx/GetWorkOrderDetails?id=' + encodeURIComponent(workOrderId))
                    .then(function (response) { return response.json(); })
                    .then(function (data) {
                        if (data) setHtml('workOrderDetails', data);
                    })
                    .catch(function (error) {
                        console.error('Error loading work order details:', error);
                        setHtml('workOrderDetails', '<div style="color: #dc2626; text-align: center;">خطأ في تحميل البيانات</div>');
                    });
            }

            // Set print date
            var now = new Date();
            setText('printDate', now.toLocaleDateString('ar-EG') + ' ' + now.toLocaleTimeString('ar-EG'));

            // Auto print after 1 second
            setTimeout(function () { window.print(); }, 1000);
        })();
    </script>
</body>
</html>