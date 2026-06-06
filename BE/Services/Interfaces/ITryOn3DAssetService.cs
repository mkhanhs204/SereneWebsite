using BusinessObjects.Common;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface ITryOn3DAssetService
    {
        Task<ServiceResult<TryOn3DAsset>> GetLatestForTryOnAsync(int userId, int tryOnResultId);
        Task<ServiceResult<TryOn3DAsset>> GenerateAsync(int userId, int tryOnResultId, bool regenerate = false);
        Task<ServiceResult<TryOn3DAsset>> RefreshStatusAsync(int userId, int tryOn3DAssetId);
    }
}
