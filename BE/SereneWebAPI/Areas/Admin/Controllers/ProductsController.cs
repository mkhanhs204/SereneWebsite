using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SereneWebAPI.ViewModels;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm)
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

            ViewData["SearchTerm"] = searchTerm;
            return View(await query.OrderByDescending(p => p.CreatedAt).ToListAsync());
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAsync();
            return View(new AdminProductFormViewModel());
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminProductFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync();
                return View(model);
            }

            var product = new Product();
            MapProduct(model, product);
            product.CreatedAt = DateTime.UtcNow;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product created.";
            return RedirectToAction("Edit", "ProductFit", new { area = "Admin", productId = product.ProductId });
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null)
                return NotFound();

            await LoadCategoriesAsync();
            return View(ToForm(product));
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminProductFormViewModel model)
        {
            if (!model.ProductId.HasValue)
                return BadRequest();

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync();
                return View(model);
            }

            var product = await _context.Products.FindAsync(model.ProductId.Value);
            if (product == null)
                return NotFound();

            MapProduct(model, product);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product updated.";
            return RedirectToAction(nameof(Edit), new { id = product.ProductId });
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            product.IsDeleted = true;
            product.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product deleted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadCategoriesAsync()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName");
        }

        private static AdminProductFormViewModel ToForm(Product product)
        {
            return new AdminProductFormViewModel
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                ThumbnailUrl = product.ThumbnailUrl,
                CategoryId = product.CategoryId,
                Status = product.Status,
                Brand = product.Brand,
                Slug = product.Slug,
                MaterialName = product.MaterialName,
                IsFeatured = product.IsFeatured,
                CareInstructions = product.CareInstructions,
                Style = product.Style,
                Pattern = product.Pattern,
                Thickness = product.Thickness,
                Season = product.Season,
                TryOnImageUrl = product.TryOnImageUrl,
                TryOnSegmentationType = product.TryOnSegmentationType
            };
        }

        private static void MapProduct(AdminProductFormViewModel model, Product product)
        {
            product.Name = model.Name.Trim();
            product.Description = model.Description;
            product.Price = model.Price;
            product.ThumbnailUrl = model.ThumbnailUrl;
            product.CategoryId = model.CategoryId;
            product.Status = model.Status;
            product.Brand = model.Brand;
            product.Slug = model.Slug;
            product.MaterialName = model.MaterialName;
            product.IsFeatured = model.IsFeatured;
            product.CareInstructions = model.CareInstructions;
            product.Style = model.Style;
            product.Pattern = model.Pattern;
            product.Thickness = model.Thickness;
            product.Season = model.Season;
            product.TryOnImageUrl = model.TryOnImageUrl;
            product.TryOnSegmentationType = model.TryOnSegmentationType;
        }
    }
}
