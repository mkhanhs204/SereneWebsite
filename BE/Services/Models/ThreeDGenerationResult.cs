using BusinessObjects.Enums;

namespace Services.Models
{
    public class ThreeDGenerationResult
    {
        public string Provider { get; set; } = "Tripo3D";
        public string? ExternalTaskId { get; set; }
        public ThreeDAssetStatus Status { get; set; } = ThreeDAssetStatus.Processing;
        public string? ModelUrl { get; set; }
        public string? PreviewImageUrl { get; set; }
        public string Format { get; set; } = "GLB";
        public string? ErrorMessage { get; set; }
        public string? RawResponse { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
