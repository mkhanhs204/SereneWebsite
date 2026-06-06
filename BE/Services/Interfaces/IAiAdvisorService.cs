using BusinessObjects.Common;
using Services.Models;

namespace Services.Interfaces
{
    public interface IAiAdvisorService
    {
        Task<ServiceResult<AiAdvisorConversationView>> GetFittingRoomConversationAsync(int userId, int fittingRoomSessionId);
        Task<ServiceResult<AiAdvisorResponse>> AskAsync(AiAdvisorAskRequest request);
    }
}
