using BusinessObjects.Enums;

namespace Services.Models
{
    public class ProfileFitUpdateModel
    {
        public decimal? Height { get; set; }
        public decimal? Weight { get; set; }
        public decimal? Chest { get; set; }
        public decimal? Waist { get; set; }
        public decimal? Hip { get; set; }
        public Gender? Gender { get; set; }
        public PreferredFit PreferredFit { get; set; } = PreferredFit.Relaxed;
        public bool LikesOversize { get; set; }
        public bool AvoidTightChest { get; set; }
        public bool AvoidTightWaist { get; set; } = true;
        public bool AvoidTightHip { get; set; } = true;
        public bool SensitiveSkin { get; set; }
        public string? PreferredMaterials { get; set; }
        public string? DislikedMaterials { get; set; }
    }
}
