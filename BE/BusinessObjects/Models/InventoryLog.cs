using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class InventoryLog : BaseEntity
    {
        [Key]
        public int InventoryLogId { get; set; }

        [Required]
        public int VariantId { get; set; }

        [Required]
        public InventoryAction Action { get; set; }

        public int QuantityChange { get; set; }

        public int BeforeQuantity { get; set; }

        public int AfterQuantity { get; set; }

        public int? CreatedByUserId { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        public ProductVariant Variant { get; set; } = null!;

        public User? CreatedByUser { get; set; }
    }
}
