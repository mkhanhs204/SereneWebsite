namespace Services.Models
{
    public class SizeComparisonItem
    {
        public string Size { get; set; } = string.Empty;
        public int ComfortScore { get; set; }
        public string FitType { get; set; } = string.Empty;
        public bool IsRecommended { get; set; }
        public string? Warning { get; set; }
        public List<FitZoneResult> Zones { get; set; } = new();
    }
}
