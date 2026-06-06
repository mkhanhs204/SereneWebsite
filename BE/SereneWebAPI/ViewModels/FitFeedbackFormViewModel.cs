using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class FitFeedbackFormViewModel
    {
        [Required]
        public int ProductId { get; set; }

        public int? OrderId { get; set; }

        public int? VariantId { get; set; }

        public int? FittingRoomSessionId { get; set; }

        public int? FitRecommendationResultId { get; set; }

        [StringLength(10)]
        public string? SelectedSize { get; set; }

        [Required]
        public FitFeedbackValue OverallFeedback { get; set; } = FitFeedbackValue.JustRight;

        public FitFeedbackValue? ChestFeedback { get; set; }

        public FitFeedbackValue? WaistFeedback { get; set; }

        public FitFeedbackValue? HipFeedback { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
