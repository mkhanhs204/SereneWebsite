using BusinessObjects.Common;
using BusinessObjects.Models;
using Services.Models;

namespace Services.Interfaces
{
    public interface IAiChatProvider
    {
        Task<ServiceResult<AiAdvisorResponse>> GenerateAsync(
            AiAdvisorContext context,
            IReadOnlyList<AiAdvisorMessage> history,
            string userMessage);
    }
}
