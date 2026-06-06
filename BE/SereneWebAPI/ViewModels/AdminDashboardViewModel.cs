namespace SereneWebAPI.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int ProductCount { get; set; }
        public int OrderCount { get; set; }
        public decimal Revenue { get; set; }
        public int PendingOrderCount { get; set; }
    }
}
