using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface IManagerProductService
    {
        Task<ServiceResult<List<Product>>> GetOperationalProductsAsync(string? searchTerm, ProductStatus? status);
        Task<ServiceResult<Product>> GetProductForOperationAsync(int productId);
        Task<ServiceResult<bool>> UpdateProductOperationAsync(int productId, decimal price, ProductStatus status);
        Task<ServiceResult<int>> UpdateVariantOperationAsync(int variantId, int stockQuantity, decimal? priceOverride, bool isActive, int? changedByUserId = null, string? reason = null);
        Task<ServiceResult<bool>> SetProductVisibilityAsync(int productId, ProductStatus status);
    }
}
