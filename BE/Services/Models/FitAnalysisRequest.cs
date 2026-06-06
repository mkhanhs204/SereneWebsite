using BusinessObjects.Enums;

namespace Services.Models
{
    public class FitAnalysisRequest
    {
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public PreferredFit? PreferredFit { get; set; }
    }
}
