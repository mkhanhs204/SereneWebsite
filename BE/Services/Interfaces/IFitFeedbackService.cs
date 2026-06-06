using BusinessObjects.Common;
using BusinessObjects.Models;
using Services.Models;

namespace Services.Interfaces
{
    public interface IFitFeedbackService
    {
        Task<ServiceResult<bool>> SubmitAsync(FitFeedbackSubmitRequest request);
        Task<ServiceResult<List<FitFeedback>>> GetForOrderAsync(int userId, int orderId);
        Task<ServiceResult<FitFeedback?>> GetForSessionAsync(int userId, int fittingRoomSessionId);
    }
}
