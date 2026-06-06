using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class ManagerCustomerService : IManagerCustomerService
    {
        private readonly AppDbContext _context;

        public ManagerCustomerService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<User>>> GetCustomersAsync(string? searchTerm)
        {
            var query = _context.Users
                .Where(u => u.Role == UserRole.Customer)
                .Include(u => u.Orders)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(u =>
                    u.FullName.Contains(term) ||
                    u.Email.Contains(term) ||
                    (u.Phone != null && u.Phone.Contains(term)));
            }

            var customers = await query
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return ServiceResult<List<User>>.Ok(customers);
        }

        public async Task<ServiceResult<PagedResult<ManagerCustomerListItem>>> GetCustomersPageAsync(string? searchTerm, int pageNumber, int pageSize)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);
            var completedStatuses = new[] { OrderStatus.Delivered, OrderStatus.Completed };

            var query = _context.Users
                .Where(u => u.Role == UserRole.Customer)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(u =>
                    u.FullName.Contains(term) ||
                    u.Email.Contains(term) ||
                    (u.Phone != null && u.Phone.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var customers = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new ManagerCustomerListItem
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    Email = u.Email,
                    Phone = u.Phone,
                    CreatedAt = u.CreatedAt,
                    OrderCount = u.Orders.Count,
                    TotalSpent = u.Orders
                        .Where(o => completedStatuses.Contains(o.Status))
                        .Sum(o => (decimal?)o.TotalPrice) ?? 0m
                })
                .ToListAsync();

            return ServiceResult<PagedResult<ManagerCustomerListItem>>.Ok(new PagedResult<ManagerCustomerListItem>
            {
                Items = customers,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            });
        }

        public async Task<ServiceResult<User>> GetCustomerDetailsAsync(int customerId)
        {
            var customer = await _context.Users
                .Where(u => u.Role == UserRole.Customer)
                .Include(u => u.Addresses)
                .Include(u => u.BodyMeasurement)
                .Include(u => u.Orders)
                    .ThenInclude(o => o.OrderDetails)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == customerId);

            return customer == null
                ? ServiceResult<User>.Fail("Customer not found.")
                : ServiceResult<User>.Ok(customer);
        }
    }
}
