using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class UserFitPreference : BaseEntity
    {
        [Key]
        public int UserFitPreferenceId { get; set; }

        [Required]
        public int UserId { get; set; }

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

        public User User { get; set; } = null!;
    }
}
