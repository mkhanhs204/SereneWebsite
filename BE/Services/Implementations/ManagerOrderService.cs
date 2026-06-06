using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;

namespace Services.Implementations
{
    public class ManagerOrderService : IManagerOrderService
    {
        private readonly AppDbContext _context;

        public ManagerOrderService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<Order>>> GetOperationalOrdersAsync(OrderStatus? status, string? searchTerm)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                .AsNoTracking()
                .AsQueryable();

            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(o =>
                    o.OrderId.ToString() == term ||
                    o.ReceiverPhone.Contains(term) ||
                    o.ReceiverName.Contains(term) ||
                    o.User.FullName.Contains(term) ||
                    o.User.Email.Contains(term));
            }

            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return ServiceResult<List<Order>>.Ok(orders);
        }

        public async Task<ServiceResult<PagedResult<Order>>> GetOperationalOrdersPageAsync(OrderStatus? status, string? searchTerm, DateTime? dateFrom, DateTime? dateTo, int pageNumber, int pageSize)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = BuildOperationalOrdersQuery(status, searchTerm, dateFrom, dateTo);

            var totalCount = await query.CountAsync();
            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return ServiceResult<PagedResult<Order>>.Ok(new PagedResult<Order>
            {
                Items = orders,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            });
        }

        public List<OrderStatus> GetNextStatuses(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.PendingPayment => new(),
                OrderStatus.Pending => new() { OrderStatus.Confirmed },
                OrderStatus.Confirmed => new() { OrderStatus.Processing },
                OrderStatus.Processing => new() { OrderStatus.Shipping },
                OrderStatus.Shipping => new() { OrderStatus.Delivered },
                OrderStatus.Delivered => new() { OrderStatus.Completed },
                _ => new()
            };
        }

        private IQueryable<Order> BuildOperationalOrdersQuery(OrderStatus? status, string? searchTerm, DateTime? dateFrom, DateTime? dateTo)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                .AsNoTracking()
                .AsQueryable();

            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            if (dateFrom.HasValue)
                query = query.Where(o => o.OrderDate >= dateFrom.Value.Date);

            if (dateTo.HasValue)
                query = query.Where(o => o.OrderDate < dateTo.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(o =>
                    o.OrderId.ToString() == term ||
                    o.ReceiverPhone.Contains(term) ||
                    o.ReceiverName.Contains(term) ||
                    o.User.FullName.Contains(term) ||
                    o.User.Email.Contains(term));
            }

            return query;
        }
    }
}
