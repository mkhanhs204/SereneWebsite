using BusinessObjects.Models;

namespace SereneWebAPI.ViewModels
{
    public class AdminReportViewModel
    {
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
        public int CustomerCount { get; set; }
        public int LowStockVariantCount { get; set; }
        public List<ProductSalesReportItem> TopProducts { get; set; } = new();
        public List<CustomerReportItem> PotentialCustomers { get; set; } = new();
        public List<ProductVariant> LowStockVariants { get; set; } = new();
    }

    public class ProductSalesReportItem
    {
        public string ProductName { get; set; } = string.Empty;
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class CustomerReportItem
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal TotalSpent { get; set; }
    }
}
