namespace Services.Models
{
    public class FitAnalysisResult
    {
        public int FitRecommendationResultId { get; set; }
        public int ProductId { get; set; }
        public string RecommendedSize { get; set; } = string.Empty;
        public string? AlternativeSize { get; set; }
        public string FitType { get; set; } = string.Empty;
        public int ComfortScore { get; set; }
        public int ConfidenceScore { get; set; }
        public string Explanation { get; set; } = string.Empty;
        public string? WarningMessage { get; set; }
        public List<FitZoneResult> Zones { get; set; } = new();
        public List<SizeComparisonItem> SizeComparison { get; set; } = new();
    }
}
