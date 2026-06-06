namespace Services.Models
{
    public class TryOnStartCommand
    {
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public int? FitRecommendationResultId { get; set; }
        public string UserImageUrl { get; set; } = string.Empty;
        public string UserImageDataUrl { get; set; } = string.Empty;
        public byte[] UserImageBytes { get; set; } = Array.Empty<byte>();
        public string UserImageContentType { get; set; } = "image/jpeg";
        public string UserImageFileName { get; set; } = "person.jpg";
        public bool HasConsent { get; set; }
    }
}
