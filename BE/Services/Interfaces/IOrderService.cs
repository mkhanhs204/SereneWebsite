using BusinessObjects.Models;
using BusinessObjects.Common;
using BusinessObjects.Enums;

namespace Services.Interfaces
{
    public interface IOrderService
    {
        Task<ServiceResult<Order>> CheckoutAsync(int userId, Order order, string? couponCode = null);
        Task<ServiceResult<List<Order>>> GetUserOrdersAsync(int userId);
        Task<ServiceResult<Order>> GetOrderByIdAsync(int orderId, int userId);
        
        // Admin
        Task<ServiceResult<List<Order>>> GetAllOrdersAsync();
        Task<ServiceResult<PagedResult<Order>>> GetOrdersPageAsync(OrderStatus? status, string? searchTerm, DateTime? dateFrom, DateTime? dateTo, int pageNumber, int pageSize);
        Task<ServiceResult<Order>> GetOrderByIdForAdminAsync(int orderId);
        Task<ServiceResult<bool>> UpdateOrderStatusAsync(int orderId, int status, int? changedByUserId = null, string? note = null);
        Task<ServiceResult<bool>> CancelOrderAsync(int orderId, int? changedByUserId, string? reason = null, bool managerScope = false);
        Task<ServiceResult<bool>> RefundOrderAsync(int orderId, int? changedByUserId, string? note = null);
        Task<ServiceResult<bool>> ConfirmManualPaymentAsync(int orderId, int changedByUserId, string? note = null);
    }
}
