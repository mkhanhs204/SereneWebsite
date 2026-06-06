using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class ManagerProductOperationViewModel
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;

        [Range(0, 100_000_000)]
        public decimal Price { get; set; }

        public ProductStatus Status { get; set; }
        public int TotalStock { get; set; }
        public List<ManagerVariantOperationViewModel> Variants { get; set; } = new();
    }

    public class ManagerVariantOperationViewModel
    {
        public int VariantId { get; set; }
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string? SKU { get; set; }

        [Range(0, 100_000)]
        public int StockQuantity { get; set; }

        [Range(0, 100_000_000)]
        public decimal? PriceOverride { get; set; }

        public bool IsActive { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        public List<ManagerInventoryLogViewModel> InventoryLogs { get; set; } = new();
    }

    public class ManagerInventoryLogViewModel
    {
        public InventoryAction Action { get; set; }
        public int QuantityChange { get; set; }
        public int BeforeQuantity { get; set; }
        public int AfterQuantity { get; set; }
        public string? CreatedByName { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
