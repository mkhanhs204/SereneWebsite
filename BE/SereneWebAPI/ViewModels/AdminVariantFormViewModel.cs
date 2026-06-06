using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminVariantFormViewModel
    {
        public int? VariantId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string Size { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Color { get; set; } = string.Empty;

        [Range(0, 100_000)]
        public int StockQuantity { get; set; }

        public decimal? PriceOverride { get; set; }

        [Url]
        public string? ImageUrl { get; set; }

        [StringLength(50)]
        public string? SKU { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
