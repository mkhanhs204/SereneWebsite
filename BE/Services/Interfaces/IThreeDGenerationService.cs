using BusinessObjects.Common;
using Services.Models;

namespace Services.Interfaces
{
    public interface IThreeDGenerationService
    {
        Task<ServiceResult<ThreeDGenerationResult>> StartFromImageAsync(ThreeDGenerationRequest request);
        Task<ServiceResult<ThreeDGenerationResult>> RefreshStatusAsync(string externalTaskId);
    }
}
