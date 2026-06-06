using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class ManagerVariantUpdateViewModel
    {
        public int VariantId { get; set; }

        [Range(0, 100_000)]
        public int StockQuantity { get; set; }

        [Range(0, 100_000_000)]
        public decimal? PriceOverride { get; set; }

        public bool IsActive { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }
    }
}
