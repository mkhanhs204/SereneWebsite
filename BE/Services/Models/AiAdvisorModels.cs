using BusinessObjects.Models;

namespace Services.Models
{
    public class AiAdvisorAskRequest
    {
        public int UserId { get; set; }
        public int? ConversationId { get; set; }
        public int? ProductId { get; set; }
        public int? FittingRoomSessionId { get; set; }
        public int? OrderId { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class AiAdvisorResponse
    {
        public int ConversationId { get; set; }
        public string Answer { get; set; } = string.Empty;
        public string? RecommendedSize { get; set; }
        public int? Confidence { get; set; }
        public bool UsedFallback { get; set; }
        public List<string> SuggestedActions { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class AiAdvisorContext
    {
        public int UserId { get; set; }
        public int? ProductId { get; set; }
        public int? FittingRoomSessionId { get; set; }
        public int? OrderId { get; set; }
        public string Title { get; set; } = "AI Fit Advisor";
        public string ContextJson { get; set; } = "{}";
        public bool HasBodyMeasurements { get; set; }
        public bool HasFitRecommendation { get; set; }
        public string? RecommendedSize { get; set; }
        public int? ConfidenceScore { get; set; }
        public string? FallbackAnswer { get; set; }
    }

    public class AiAdvisorConversationView
    {
        public AiAdvisorConversation Conversation { get; set; } = null!;
        public List<AiAdvisorMessage> Messages { get; set; } = new();
    }
}
