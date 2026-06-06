using BusinessObjects.Enums;
using DataAccessObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SereneWebAPI.ViewModels;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class ReportsController : Controller
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var completedStatuses = new[] { OrderStatus.Delivered, OrderStatus.Completed };

            var topProducts = await _context.OrderDetails
                .AsNoTracking()
                .Where(d => completedStatuses.Contains(d.Order.Status))
                .GroupBy(d => d.ProductName)
                .Select(g => new ProductSalesReportItem
                {
                    ProductName = g.Key,
                    QuantitySold = g.Sum(d => d.Quantity),
                    Revenue = g.Sum(d => d.TotalPrice)
                })
                .OrderByDescending(i => i.QuantitySold)
                .Take(10)
                .ToListAsync();

            var potentialCustomers = await _context.Orders
                .AsNoTracking()
                .Where(o => completedStatuses.Contains(o.Status))
                .GroupBy(o => new { o.UserId, o.User.FullName, o.User.Email })
                .Select(g => new CustomerReportItem
                {
                    UserId = g.Key.UserId,
                    FullName = g.Key.FullName,
                    Email = g.Key.Email,
                    OrderCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalPrice)
                })
                .OrderByDescending(c => c.TotalSpent)
                .Take(10)
                .ToListAsync();

            var lowStockVariants = await _context.ProductVariants
                .Include(v => v.Product)
                .AsNoTracking()
                .Where(v => v.StockQuantity <= 5)
                .OrderBy(v => v.StockQuantity)
                .Take(20)
                .ToListAsync();

            var model = new AdminReportViewModel
            {
                Revenue = await _context.Orders
                    .AsNoTracking()
                    .Where(o => completedStatuses.Contains(o.Status))
                    .SumAsync(o => (decimal?)o.TotalPrice) ?? 0m,
                OrderCount = await _context.Orders.AsNoTracking().CountAsync(),
                CustomerCount = await _context.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Customer),
                LowStockVariantCount = await _context.ProductVariants.AsNoTracking().CountAsync(v => v.StockQuantity <= 5),
                TopProducts = topProducts,
                PotentialCustomers = potentialCustomers,
                LowStockVariants = lowStockVariants
            };

            return View(model);
        }
    }
}
