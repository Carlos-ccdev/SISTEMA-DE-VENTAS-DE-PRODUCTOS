using System;
using System.Collections.Generic;

namespace CapaEntidad
{
    public class DashboardSummary
    {
        public decimal SalesTodayAmount { get; set; }
        public int SalesTodayCount { get; set; }
        public decimal SalesMonthAmount { get; set; }
        public int SalesMonthCount { get; set; }

        // Payment method figures cover the current month
        public decimal CashAmount { get; set; }
        public int CashCount { get; set; }
        public decimal QrAmount { get; set; }
        public int QrCount { get; set; }

        public decimal PurchasesMonthAmount { get; set; }
        public int PurchasesMonthCount { get; set; }

        public int ActiveProducts { get; set; }
        public int UnitsInStock { get; set; }
        public int ActiveClients { get; set; }

        public List<LowStockItem> LowStock { get; } = new List<LowStockItem>();
        public List<RecentSale> RecentSales { get; } = new List<RecentSale>();
    }

    public class LowStockItem
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public int Stock { get; set; }
    }

    public class RecentSale
    {
        public DateTime Date { get; set; }
        public string Number { get; set; }
        public string Client { get; set; }
        public string PaymentMethod { get; set; }
        public decimal Total { get; set; }
        public bool IsVoided { get; set; }
    }
}
