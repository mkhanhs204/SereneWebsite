using BusinessObjects.Models;
using BusinessObjects.Common;

namespace Services.Interfaces
{
    public interface IProductService
    {
        Task<ServiceResult<List<Product>>> GetAllProductsAsync(int? categoryId, string? searchTerm, bool? isFeatured = null);
        Task<ServiceResult<PagedResult<Product>>> GetProductsPageAsync(int? categoryId, string? searchTerm, bool? isFeatured, string? sortBy, int pageNumber, int pageSize);
        Task<ServiceResult<Product>> GetProductByIdAsync(int id);
        Task<ServiceResult<List<Category>>> GetCategoriesAsync();
        Task<ServiceResult<List<Product>>> GetTryOnProductsAsync();
        
        // Admin methods
        Task<ServiceResult<bool>> CreateProductAsync(Product product);
        Task<ServiceResult<bool>> UpdateProductAsync(Product product);
        Task<ServiceResult<bool>> DeleteProductAsync(int id);
    }
}
