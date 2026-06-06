using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class FittingRoomSession : BaseEntity
    {
        [Key]
        public int FittingRoomSessionId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int ProductId { get; set; }

        public int? FitRecommendationResultId { get; set; }

        public int? TryOnResultId { get; set; }

        [StringLength(10)]
        public string? SelectedSize { get; set; }

        public int? SelectedVariantId { get; set; }

        public FittingRoomSessionStatus Status { get; set; } = FittingRoomSessionStatus.Started;

        public DateTime? CompletedAt { get; set; }

        public User User { get; set; } = null!;

        public Product Product { get; set; } = null!;

        public FitRecommendationResult? FitRecommendationResult { get; set; }

        public TryOnResult? TryOnResult { get; set; }

        public ProductVariant? SelectedVariant { get; set; }

        public ICollection<FitFeedback> FitFeedbacks { get; set; } = new List<FitFeedback>();

        public ICollection<AiAdvisorConversation> AiAdvisorConversations { get; set; } = new List<AiAdvisorConversation>();
    }
}
