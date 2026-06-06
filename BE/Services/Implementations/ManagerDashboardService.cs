using BusinessObjects.Common;
using BusinessObjects.Enums;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class ManagerDashboardService : IManagerDashboardService
    {
        private readonly AppDbContext _context;

        public ManagerDashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<ManagerDashboardStats>> GetDashboardStatsAsync()
        {
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);
            var now = DateTime.UtcNow;

            var stats = new ManagerDashboardStats
            {
                PendingOrderCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
                ProcessingOrderCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Processing),
                ShippingOrderCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Shipping),
                LowStockVariantCount = await _context.ProductVariants.CountAsync(v => v.IsActive && v.StockQuantity <= 5),
                ActiveCouponCount = await _context.Coupons.CountAsync(c => c.IsActive && c.StartDate <= now && c.EndDate >= now),
                CustomerCount = await _context.Users.CountAsync(u => u.Role == UserRole.Customer),
                TodayRevenue = await _context.Orders
                    .Where(o => o.OrderDate >= today && o.OrderDate < tomorrow)
                    .Where(o => o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Completed)
                    .SumAsync(o => o.TotalPrice)
            };

            return ServiceResult<ManagerDashboardStats>.Ok(stats);
        }
    }
}
