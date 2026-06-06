using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;

namespace Services.Implementations
{
    public class ProductService : IProductService
    {
        private readonly AppDbContext _context;

        public ProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<Product>>> GetAllProductsAsync(int? categoryId, string? searchTerm, bool? isFeatured = null)
        {
            var query = _context.Products
                .Include(p => p.Images)
                .Include(p => p.Category)
                .Where(p => !p.IsDeleted && p.Status == ProductStatus.Active)
                .AsQueryable();

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(p =>
                    p.Name.Contains(term) ||
                    (p.Description != null && p.Description.Contains(term)) ||
                    (p.Brand != null && p.Brand.Contains(term)));
            }

            if (isFeatured.HasValue)
                query = query.Where(p => p.IsFeatured == isFeatured.Value);

            var products = await query
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return ServiceResult<List<Product>>.Ok(products);
        }

        public async Task<ServiceResult<PagedResult<Product>>> GetProductsPageAsync(int? categoryId, string? searchTerm, bool? isFeatured, string? sortBy, int pageNumber, int pageSize)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 48);

            var query = _context.Products
                .Include(p => p.Images)
                .Include(p => p.Category)
                .Where(p => !p.IsDeleted && p.Status == ProductStatus.Active)
                .AsQueryable();

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(p =>
                    p.Name.Contains(term) ||
                    (p.Description != null && p.Description.Contains(term)) ||
                    (p.Brand != null && p.Brand.Contains(term)));
            }

            if (isFeatured.HasValue)
                query = query.Where(p => p.IsFeatured == isFeatured.Value);

            query = sortBy switch
            {
                "price_asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
                "price_desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
                "name" => query.OrderBy(p => p.Name),
                "oldest" => query.OrderBy(p => p.CreatedAt),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            var totalCount = await query.CountAsync();
            var products = await query
                .AsNoTracking()
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return ServiceResult<PagedResult<Product>>.Ok(new PagedResult<Product>
            {
                Items = products,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            });
        }

        public async Task<ServiceResult<Product>> GetProductByIdAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .Include(p => p.Category)
                .Include(p => p.FitProfile)
                .Include(p => p.SizeMeasurements)
                .Include(p => p.Product3DAssets)
                .Include(p => p.Reviews.Where(r => r.Status == ReviewStatus.Approved))
                    .ThenInclude(r => r.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == id && !p.IsDeleted && p.Status == ProductStatus.Active);

            if (product == null)
                return ServiceResult<Product>.Fail("Product not found.");

            return ServiceResult<Product>.Ok(product);
        }

        public async Task<ServiceResult<List<Category>>> GetCategoriesAsync()
        {
            var categories = await _context.Categories
                .Where(c => !c.IsDeleted)
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            return ServiceResult<List<Category>>.Ok(categories);
        }

        public async Task<ServiceResult<List<Product>>> GetTryOnProductsAsync()
        {
            var products = await _context.Products
                .Include(p => p.Images)
                .Include(p => p.Category)
                .Where(p => !p.IsDeleted && p.Status == ProductStatus.Active && !string.IsNullOrEmpty(p.TryOnImageUrl))
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return ServiceResult<List<Product>>.Ok(products);
        }

        public async Task<ServiceResult<bool>> CreateProductAsync(Product product)
        {
            product.CreatedAt = DateTime.UtcNow;
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true, "Product created successfully.");
        }

        public async Task<ServiceResult<bool>> UpdateProductAsync(Product product)
        {
            product.UpdatedAt = DateTime.UtcNow;
            _context.Products.Update(product);
            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true, "Product updated successfully.");
        }

        public async Task<ServiceResult<bool>> DeleteProductAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return ServiceResult<bool>.Fail("Product not found.");

            product.IsDeleted = true;
            product.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Product deleted successfully.");
        }
    }
}
