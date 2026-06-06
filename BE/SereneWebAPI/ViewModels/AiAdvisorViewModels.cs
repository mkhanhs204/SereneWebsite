namespace SereneWebAPI.ViewModels
{
    public class AiAdvisorAskViewModel
    {
        public int? ConversationId { get; set; }
        public int? ProductId { get; set; }
        public int? FittingRoomSessionId { get; set; }
        public int? OrderId { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ReturnUrl { get; set; }
    }
}
