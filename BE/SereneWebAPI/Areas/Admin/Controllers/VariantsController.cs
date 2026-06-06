using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SereneWebAPI.ViewModels;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class VariantsController : Controller
    {
        private readonly AppDbContext _context;

        public VariantsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int productId)
        {
            var product = await _context.Products
                .Include(p => p.Variants)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == productId);

            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int productId)
        {
            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductId == productId);
            if (product == null)
                return NotFound();

            return View(new AdminVariantFormViewModel
            {
                ProductId = product.ProductId,
                ProductName = product.Name,
                IsActive = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminVariantFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (await _context.ProductVariants.AnyAsync(v => v.ProductId == model.ProductId && v.Size == model.Size && v.Color == model.Color))
                ModelState.AddModelError(string.Empty, "This size/color variant already exists.");

            if (!string.IsNullOrWhiteSpace(model.SKU) && await _context.ProductVariants.AnyAsync(v => v.SKU == model.SKU))
                ModelState.AddModelError(nameof(model.SKU), "SKU already exists.");

            if (!ModelState.IsValid)
                return View(model);

            var variant = new ProductVariant();
            MapVariant(model, variant);

            _context.ProductVariants.Add(variant);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Variant created.";
            return RedirectToAction(nameof(Index), new { productId = model.ProductId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.VariantId == id);

            if (variant == null)
                return NotFound();

            return View(new AdminVariantFormViewModel
            {
                VariantId = variant.VariantId,
                ProductId = variant.ProductId,
                ProductName = variant.Product.Name,
                Size = variant.Size,
                Color = variant.Color,
                StockQuantity = variant.StockQuantity,
                PriceOverride = variant.PriceOverride,
                ImageUrl = variant.ImageUrl,
                SKU = variant.SKU,
                IsActive = variant.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminVariantFormViewModel model)
        {
            if (!model.VariantId.HasValue)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var variant = await _context.ProductVariants.FindAsync(model.VariantId.Value);
            if (variant == null)
                return NotFound();

            if (await _context.ProductVariants.AnyAsync(v => v.VariantId != variant.VariantId && v.ProductId == model.ProductId && v.Size == model.Size && v.Color == model.Color))
                ModelState.AddModelError(string.Empty, "This size/color variant already exists.");

            if (!string.IsNullOrWhiteSpace(model.SKU) && await _context.ProductVariants.AnyAsync(v => v.VariantId != variant.VariantId && v.SKU == model.SKU))
                ModelState.AddModelError(nameof(model.SKU), "SKU already exists.");

            if (!ModelState.IsValid)
                return View(model);

            MapVariant(model, variant);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Variant updated.";
            return RedirectToAction(nameof(Index), new { productId = model.ProductId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var variant = await _context.ProductVariants.FindAsync(id);
            if (variant == null)
                return NotFound();

            variant.IsDeleted = true;
            variant.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Variant deleted.";
            return RedirectToAction(nameof(Index), new { productId = variant.ProductId });
        }

        private static void MapVariant(AdminVariantFormViewModel model, ProductVariant variant)
        {
            variant.ProductId = model.ProductId;
            variant.Size = model.Size.Trim();
            variant.Color = model.Color.Trim();
            variant.StockQuantity = model.StockQuantity;
            variant.PriceOverride = model.PriceOverride;
            variant.ImageUrl = model.ImageUrl;
            variant.SKU = model.SKU;
            variant.IsActive = model.IsActive;
        }
    }
}
