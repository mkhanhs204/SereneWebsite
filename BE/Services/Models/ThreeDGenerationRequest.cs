namespace Services.Models
{
    public class ThreeDGenerationRequest
    {
        public string ImageUrl { get; set; } = string.Empty;
        public string SourceType { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string OutputFormat { get; set; } = "glb";
    }
}
