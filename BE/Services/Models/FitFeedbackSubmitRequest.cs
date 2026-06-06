using BusinessObjects.Enums;

namespace Services.Models
{
    public class FitFeedbackSubmitRequest
    {
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public int? OrderId { get; set; }
        public int? VariantId { get; set; }
        public int? FittingRoomSessionId { get; set; }
        public int? FitRecommendationResultId { get; set; }
        public string? SelectedSize { get; set; }
        public FitFeedbackValue OverallFeedback { get; set; }
        public FitFeedbackValue? ChestFeedback { get; set; }
        public FitFeedbackValue? WaistFeedback { get; set; }
        public FitFeedbackValue? HipFeedback { get; set; }
        public string? Comment { get; set; }
    }
}
