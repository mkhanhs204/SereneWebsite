using BusinessObjects.Models;
using BusinessObjects.Common;

namespace Services.Interfaces
{
    public interface ICartService
    {
        Task<ServiceResult<Cart>> GetCartByUserIdAsync(int userId);
        Task<ServiceResult<bool>> AddToCartAsync(int userId, int productId, int quantity, string? size = null, string? color = null);
        Task<ServiceResult<bool>> UpdateCartItemAsync(int userId, int cartItemId, int quantity);
        Task<ServiceResult<bool>> RemoveFromCartAsync(int userId, int cartItemId);
        Task<ServiceResult<bool>> ClearCartAsync(int userId);
    }
}
