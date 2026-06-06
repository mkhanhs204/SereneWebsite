using BusinessObjects.Common;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface IProduct3DAssetService
    {
        Task<ServiceResult<Product3DAsset>> GetLatestAsync(int productId);
        Task<ServiceResult<Product3DAsset>> GenerateAsync(int productId, bool regenerate = false);
        Task<ServiceResult<Product3DAsset>> RefreshStatusAsync(int product3DAssetId);
    }
}
