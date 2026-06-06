using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class ProductFitProfile : BaseEntity
    {
        [Key]
        public int ProductFitProfileId { get; set; }

        [Required]
        public int ProductId { get; set; }

        public GarmentType GarmentType { get; set; } = GarmentType.PajamaSet;

        public ProductFitType FitType { get; set; } = ProductFitType.Regular;

        public FabricStretch FabricStretch { get; set; } = FabricStretch.Medium;

        public FabricThickness FabricThickness { get; set; } = FabricThickness.Light;

        public FabricDrape FabricDrape { get; set; } = FabricDrape.Normal;

        [Range(1, 10)]
        public int SoftnessScore { get; set; } = 7;

        [Range(1, 10)]
        public int BreathabilityScore { get; set; } = 7;

        [Range(1, 10)]
        public int WarmthScore { get; set; } = 4;

        [Range(1, 10)]
        public int StretchScore { get; set; } = 5;

        [StringLength(500)]
        public string? Notes { get; set; }

        public Product Product { get; set; } = null!;
    }
}
