using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface IManagerOrderService
    {
        Task<ServiceResult<List<Order>>> GetOperationalOrdersAsync(OrderStatus? status, string? searchTerm);
        Task<ServiceResult<PagedResult<Order>>> GetOperationalOrdersPageAsync(OrderStatus? status, string? searchTerm, DateTime? dateFrom, DateTime? dateTo, int pageNumber, int pageSize);
        List<OrderStatus> GetNextStatuses(OrderStatus status);
    }
}
