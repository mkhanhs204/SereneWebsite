using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    public class ProductSizeMeasurement : BaseEntity
    {
        [Key]
        public int ProductSizeMeasurementId { get; set; }

        [Required]
        public int ProductId { get; set; }

        public int? VariantId { get; set; }

        [Required]
        [StringLength(10)]
        public string Size { get; set; } = null!;

        [Column(TypeName = "decimal(5,1)")]
        public decimal? Chest { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? Shoulder { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? SleeveLength { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? TopLength { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? WaistRelaxed { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? WaistStretched { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? Hip { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? Thigh { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? PantsLength { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? Inseam { get; set; }

        [StringLength(500)]
        public string? MeasurementNote { get; set; }

        public Product Product { get; set; } = null!;

        public ProductVariant? Variant { get; set; }
    }
}
