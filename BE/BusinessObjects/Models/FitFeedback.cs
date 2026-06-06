using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class FitFeedback : BaseEntity
    {
        [Key]
        public int FitFeedbackId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int ProductId { get; set; }

        public int? OrderId { get; set; }

        public int? VariantId { get; set; }

        public int? FittingRoomSessionId { get; set; }

        public int? FitRecommendationResultId { get; set; }

        [StringLength(10)]
        public string? SelectedSize { get; set; }

        public FitFeedbackValue OverallFeedback { get; set; } = FitFeedbackValue.JustRight;

        public FitFeedbackValue? ChestFeedback { get; set; }

        public FitFeedbackValue? WaistFeedback { get; set; }

        public FitFeedbackValue? HipFeedback { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }

        public User User { get; set; } = null!;

        public Product Product { get; set; } = null!;

        public Order? Order { get; set; }

        public ProductVariant? Variant { get; set; }

        public FittingRoomSession? FittingRoomSession { get; set; }

        public FitRecommendationResult? FitRecommendationResult { get; set; }
    }
}
