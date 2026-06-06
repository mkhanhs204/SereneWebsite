using BusinessObjects.Common;
using Services.Models;

namespace Services.Interfaces
{
    public interface IAiAdvisorContextBuilder
    {
        Task<ServiceResult<AiAdvisorContext>> BuildForFittingRoomSessionAsync(int userId, int fittingRoomSessionId);
        Task<ServiceResult<AiAdvisorContext>> BuildForProductAsync(int userId, int productId);
    }
}
