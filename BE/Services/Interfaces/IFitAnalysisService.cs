using BusinessObjects.Common;
using BusinessObjects.Enums;
using Services.Models;

namespace Services.Interfaces
{
    public interface IFitAnalysisService
    {
        Task<ServiceResult<FitAnalysisResult>> AnalyzeAsync(int userId, int productId, PreferredFit? preferredFit = null);
        Task<ServiceResult<FitAnalysisResult>> GetResultAsync(int fitRecommendationResultId, int userId);
    }
}
