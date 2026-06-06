using BusinessObjects.Common;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface IFittingRoomSessionService
    {
        Task<ServiceResult<List<FittingRoomSession>>> GetHistoryAsync(int userId);
        Task<ServiceResult<FittingRoomSession>> GetSessionAsync(int userId, int fittingRoomSessionId);
        Task<ServiceResult<FittingRoomSession>> EnsureStartedAsync(int userId, int productId);
        Task<ServiceResult<FittingRoomSession>> MarkNeedBodyMeasurementAsync(int userId, int productId);
        Task<ServiceResult<FittingRoomSession>> RecordFitAnalyzedAsync(int userId, int productId, int fitRecommendationResultId);
        Task<ServiceResult<FittingRoomSession>> RecordTryOnAsync(int userId, int productId, int tryOnResultId, int? fitRecommendationResultId = null);
        Task<bool> HasRequiredBodyMeasurementsAsync(int userId);
    }
}
