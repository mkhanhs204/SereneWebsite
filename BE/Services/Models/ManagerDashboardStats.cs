namespace Services.Models
{
    public class ManagerDashboardStats
    {
        public int PendingOrderCount { get; set; }
        public int ProcessingOrderCount { get; set; }
        public int ShippingOrderCount { get; set; }
        public int LowStockVariantCount { get; set; }
        public int ActiveCouponCount { get; set; }
        public int CustomerCount { get; set; }
        public decimal TodayRevenue { get; set; }
    }
}
