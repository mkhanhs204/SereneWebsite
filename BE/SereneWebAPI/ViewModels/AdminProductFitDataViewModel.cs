using BusinessObjects.Enums;
using BusinessObjects.Models;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminProductFitDataViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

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

        public Product3DAsset? LatestProduct3DAsset { get; set; }

        public List<AdminProductSizeMeasurementRowViewModel> SizeMeasurements { get; set; } = new();
    }

    public class AdminProductSizeMeasurementRowViewModel
    {
        public int? ProductSizeMeasurementId { get; set; }

        [StringLength(10)]
        public string? Size { get; set; }

        [Range(0, 300)]
        public decimal? Chest { get; set; }

        [Range(0, 300)]
        public decimal? Shoulder { get; set; }

        [Range(0, 300)]
        public decimal? SleeveLength { get; set; }

        [Range(0, 300)]
        public decimal? TopLength { get; set; }

        [Range(0, 300)]
        public decimal? WaistRelaxed { get; set; }

        [Range(0, 300)]
        public decimal? WaistStretched { get; set; }

        [Range(0, 300)]
        public decimal? Hip { get; set; }

        [Range(0, 300)]
        public decimal? Thigh { get; set; }

        [Range(0, 300)]
        public decimal? PantsLength { get; set; }

        [Range(0, 300)]
        public decimal? Inseam { get; set; }

        [StringLength(500)]
        public string? MeasurementNote { get; set; }
    }
}
