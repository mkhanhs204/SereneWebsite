using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class UserBodyMeasurementViewModel
    {
        [Range(50, 250)]
        public decimal? Height { get; set; }

        [Range(20, 300)]
        public decimal? Weight { get; set; }

        [Range(50, 200)]
        public decimal? Chest { get; set; }

        [Range(40, 200)]
        public decimal? Waist { get; set; }

        [Range(50, 200)]
        public decimal? Hip { get; set; }

        public Gender? Gender { get; set; }

        public PreferredFit PreferredFit { get; set; } = PreferredFit.Relaxed;

        public bool LikesOversize { get; set; }

        public bool AvoidTightChest { get; set; }

        public bool AvoidTightWaist { get; set; } = true;

        public bool AvoidTightHip { get; set; } = true;

        public bool SensitiveSkin { get; set; }

        [StringLength(300)]
        public string? PreferredMaterials { get; set; }

        [StringLength(300)]
        public string? DislikedMaterials { get; set; }
    }
}
