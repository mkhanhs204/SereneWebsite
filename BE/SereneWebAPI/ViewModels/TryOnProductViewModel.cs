using BusinessObjects.Models;
using Services.Models;

namespace SereneWebAPI.ViewModels
{
    public class TryOnProductViewModel
    {
        public Product Product { get; set; } = null!;
        public int DailyLimit { get; set; }
        public int? FitRecommendationResultId { get; set; }
        public FitAnalysisResult? FitResult { get; set; }
    }
}
