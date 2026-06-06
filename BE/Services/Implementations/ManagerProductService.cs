using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;

namespace Services.Implementations
{
    public class ManagerProductService : IManagerProductService
    {
        private readonly AppDbContext _context;

        public ManagerProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<Product>>> GetOperationalProductsAsync(string? searchTerm, ProductStatus? status)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Variants)
                .Include(p => p.FitProfile)
                .Include(p => p.SizeMeasurements)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(p => p.Name.Contains(term) || (p.Brand != null && p.Brand.Contains(term)));
            }

            if (status.HasValue)
                query = query.Where(p => p.Status == status.Value);

            var products = await query.OrderBy(p => p.Name).ToListAsync();
            return ServiceResult<List<Product>>.Ok(products);
        }

        public async Task<ServiceResult<Product>> GetProductForOperationAsync(int productId)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Variants)
                    .ThenInclude(v => v.InventoryLogs.OrderByDescending(l => l.CreatedAt).Take(20))
                        .ThenInclude(l => l.CreatedByUser)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == productId);

            return product == null
                ? ServiceResult<Product>.Fail("Product not found.")
                : ServiceResult<Product>.Ok(product);
        }

        public async Task<ServiceResult<bool>> UpdateProductOperationAsync(int productId, decimal price, ProductStatus status)
        {
            var product = await _context.Products
                .Include(p => p.Variants)
                .FirstOrDefaultAsync(p => p.ProductId == productId);

            if (product == null)
                return ServiceResult<bool>.Fail("Product not found.");

            if (price < 0)
                return ServiceResult<bool>.Fail("Price cannot be negative.");

            if (status == ProductStatus.Deleted)
                return ServiceResult<bool>.Fail("Manager cannot delete products.");

            if (status == ProductStatus.Active && !product.Variants.Any(v => v.IsActive && v.StockQuantity > 0))
                return ServiceResult<bool>.Fail("Cannot set product active while every active variant is out of stock.");

            product.Price = price;
            product.Status = status;
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Product operation fields updated.");
        }

        public async Task<ServiceResult<int>> UpdateVariantOperationAsync(int variantId, int stockQuantity, decimal? priceOverride, bool isActive, int? changedByUserId = null, string? reason = null)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.VariantId == variantId);

            if (variant == null)
                return ServiceResult<int>.Fail("Variant not found.");

            if (stockQuantity < 0)
                return ServiceResult<int>.Fail("Stock cannot be negative.");

            if (priceOverride < 0)
                return ServiceResult<int>.Fail("Price override cannot be negative.");

            var beforeQuantity = variant.StockQuantity;
            variant.StockQuantity = stockQuantity;
            variant.PriceOverride = priceOverride;
            variant.IsActive = isActive;

            if (beforeQuantity != stockQuantity)
            {
                _context.InventoryLogs.Add(new InventoryLog
                {
                    VariantId = variant.VariantId,
                    Action = InventoryAction.Adjust,
                    QuantityChange = stockQuantity - beforeQuantity,
                    BeforeQuantity = beforeQuantity,
                    AfterQuantity = stockQuantity,
                    CreatedByUserId = changedByUserId,
                    Reason = string.IsNullOrWhiteSpace(reason) ? "Inventory adjusted by manager." : reason.Trim(),
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            return ServiceResult<int>.Ok(variant.ProductId, "Variant inventory updated.");
        }

        public async Task<ServiceResult<bool>> SetProductVisibilityAsync(int productId, ProductStatus status)
        {
            if (status == ProductStatus.Deleted)
                return ServiceResult<bool>.Fail("Manager cannot delete products.");

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
                return ServiceResult<bool>.Fail("Product not found.");

            product.Status = status;
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Product visibility updated.");
        }
    }
}
