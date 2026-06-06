using BusinessObjects.Common;
using BusinessObjects.Models;
using Services.Models;

namespace Services.Interfaces
{
    public interface ITryOnService
    {
        Task<ServiceResult<TryOnResult>> StartAsync(TryOnStartCommand command);
        Task<ServiceResult<TryOnResult>> RefreshStatusAsync(int tryOnResultId, int userId);
        Task<ServiceResult<TryOnResult>> GetResultAsync(int tryOnResultId, int userId);
        Task<ServiceResult<List<TryOnResult>>> GetHistoryAsync(int userId);
    }
}
