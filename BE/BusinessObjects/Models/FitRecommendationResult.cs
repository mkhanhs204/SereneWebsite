using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    public class FitRecommendationResult : BaseEntity
    {
        [Key]
        public int FitRecommendationResultId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int ProductId { get; set; }

        public int? TryOnResultId { get; set; }

        public int? RecommendedVariantId { get; set; }

        [Required]
        [StringLength(10)]
        public string RecommendedSize { get; set; } = null!;

        [StringLength(10)]
        public string? AlternativeSize { get; set; }

        [StringLength(50)]
        public string FitType { get; set; } = "Regular";

        [Range(0, 100)]
        public int ConfidenceScore { get; set; }

        [Range(0, 100)]
        public int ComfortScore { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? ZoneAnalysisJson { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? SizeComparisonJson { get; set; }

        [StringLength(1000)]
        public string? Explanation { get; set; }

        [StringLength(500)]
        public string? WarningMessage { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? InputSnapshotJson { get; set; }

        public User User { get; set; } = null!;

        public Product Product { get; set; } = null!;

        public TryOnResult? TryOnResult { get; set; }

        public ProductVariant? RecommendedVariant { get; set; }

        public ICollection<FittingRoomSession> FittingRoomSessions { get; set; } = new List<FittingRoomSession>();

        public ICollection<FitFeedback> FitFeedbacks { get; set; } = new List<FitFeedback>();
    }
}
