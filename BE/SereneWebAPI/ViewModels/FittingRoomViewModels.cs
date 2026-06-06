using BusinessObjects.Models;
using Services.Models;

namespace SereneWebAPI.ViewModels
{
    public class FittingRoomIndexViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<FittingRoomSession> Sessions { get; set; } = new();
        public bool HasRequiredBodyMeasurements { get; set; }
    }

    public class FittingRoomProductViewModel
    {
        public Product Product { get; set; } = null!;
        public FittingRoomSession? Session { get; set; }
        public FitAnalysisResult? FitResult { get; set; }
        public bool HasRequiredBodyMeasurements { get; set; }
        public int DailyLimit { get; set; }
    }

    public class FittingRoomSessionViewModel
    {
        public FittingRoomSession Session { get; set; } = null!;
        public FitAnalysisResult? FitResult { get; set; }
        public FitFeedback? ExistingFeedback { get; set; }
        public AiAdvisorConversationView? AiAdvisorConversation { get; set; }
        public TryOn3DAsset? TryOn3DAsset { get; set; }
        public int DailyLimit { get; set; }
    }
}
