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
    public class ProductFitController : Controller
    {
        private readonly AppDbContext _context;

        public ProductFitController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.FitProfile)
                .Include(p => p.SizeMeasurements)
                .Include(p => p.Product3DAssets)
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

        [HttpGet]
        public async Task<IActionResult> Edit(int productId)
        {
            var product = await _context.Products
                .Include(p => p.FitProfile)
                .Include(p => p.SizeMeasurements)
                .Include(p => p.Product3DAssets)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == productId);

            if (product == null)
                return NotFound();

            return View(ToViewModel(product));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminProductFitDataViewModel model)
        {
            var product = await _context.Products
                .Include(p => p.FitProfile)
                .Include(p => p.SizeMeasurements)
                .FirstOrDefaultAsync(p => p.ProductId == model.ProductId);

            if (product == null)
                return NotFound();

            model.ProductName = product.Name;

            if (!ModelState.IsValid)
                return View(model);

            var profile = product.FitProfile ?? new ProductFitProfile
            {
                ProductId = product.ProductId,
                CreatedAt = DateTime.UtcNow
            };

            profile.GarmentType = model.GarmentType;
            profile.FitType = model.FitType;
            profile.FabricStretch = model.FabricStretch;
            profile.FabricThickness = model.FabricThickness;
            profile.FabricDrape = model.FabricDrape;
            profile.SoftnessScore = model.SoftnessScore;
            profile.BreathabilityScore = model.BreathabilityScore;
            profile.WarmthScore = model.WarmthScore;
            profile.StretchScore = model.StretchScore;
            profile.Notes = model.Notes?.Trim();
            profile.UpdatedAt = DateTime.UtcNow;

            if (product.FitProfile == null)
                _context.ProductFitProfiles.Add(profile);

            foreach (var row in model.SizeMeasurements)
            {
                var size = row.Size?.Trim().ToUpperInvariant();
                var existing = row.ProductSizeMeasurementId.HasValue
                    ? product.SizeMeasurements.FirstOrDefault(m => m.ProductSizeMeasurementId == row.ProductSizeMeasurementId.Value)
                    : product.SizeMeasurements.FirstOrDefault(m => string.Equals(m.Size, size, StringComparison.OrdinalIgnoreCase));

                if (string.IsNullOrWhiteSpace(size))
                {
                    if (existing != null)
                    {
                        existing.IsDeleted = true;
                        existing.DeletedAt = DateTime.UtcNow;
                    }

                    continue;
                }

                var measurement = existing ?? new ProductSizeMeasurement
                {
                    ProductId = product.ProductId,
                    CreatedAt = DateTime.UtcNow
                };

                measurement.Size = size;
                measurement.Chest = row.Chest;
                measurement.Shoulder = row.Shoulder;
                measurement.SleeveLength = row.SleeveLength;
                measurement.TopLength = row.TopLength;
                measurement.WaistRelaxed = row.WaistRelaxed;
                measurement.WaistStretched = row.WaistStretched;
                measurement.Hip = row.Hip;
                measurement.Thigh = row.Thigh;
                measurement.PantsLength = row.PantsLength;
                measurement.Inseam = row.Inseam;
                measurement.MeasurementNote = row.MeasurementNote?.Trim();
                measurement.IsDeleted = false;
                measurement.DeletedAt = null;
                measurement.UpdatedAt = DateTime.UtcNow;

                if (existing == null)
                    _context.ProductSizeMeasurements.Add(measurement);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product fit data updated.";
            return RedirectToAction(nameof(Edit), new { productId = product.ProductId });
        }

        private static AdminProductFitDataViewModel ToViewModel(Product product)
        {
            var model = new AdminProductFitDataViewModel
            {
                ProductId = product.ProductId,
                ProductName = product.Name,
                GarmentType = product.FitProfile?.GarmentType ?? BusinessObjects.Enums.GarmentType.PajamaSet,
                FitType = product.FitProfile?.FitType ?? BusinessObjects.Enums.ProductFitType.Regular,
                FabricStretch = product.FitProfile?.FabricStretch ?? BusinessObjects.Enums.FabricStretch.Medium,
                FabricThickness = product.FitProfile?.FabricThickness ?? BusinessObjects.Enums.FabricThickness.Light,
                FabricDrape = product.FitProfile?.FabricDrape ?? BusinessObjects.Enums.FabricDrape.Normal,
                SoftnessScore = product.FitProfile?.SoftnessScore ?? 7,
                BreathabilityScore = product.FitProfile?.BreathabilityScore ?? 7,
                WarmthScore = product.FitProfile?.WarmthScore ?? 4,
                StretchScore = product.FitProfile?.StretchScore ?? 5,
                Notes = product.FitProfile?.Notes,
                LatestProduct3DAsset = product.Product3DAssets
                    .OrderByDescending(a => a.CreatedAt)
                    .FirstOrDefault()
            };

            model.SizeMeasurements = product.SizeMeasurements
                .OrderBy(m => SizeSort(m.Size))
                .ThenBy(m => m.Size)
                .Select(m => new AdminProductSizeMeasurementRowViewModel
                {
                    ProductSizeMeasurementId = m.ProductSizeMeasurementId,
                    Size = m.Size,
                    Chest = m.Chest,
                    Shoulder = m.Shoulder,
                    SleeveLength = m.SleeveLength,
                    TopLength = m.TopLength,
                    WaistRelaxed = m.WaistRelaxed,
                    WaistStretched = m.WaistStretched,
                    Hip = m.Hip,
                    Thigh = m.Thigh,
                    PantsLength = m.PantsLength,
                    Inseam = m.Inseam,
                    MeasurementNote = m.MeasurementNote
                })
                .ToList();

            foreach (var defaultSize in new[] { "S", "M", "L", "XL" })
            {
                if (!model.SizeMeasurements.Any(m => string.Equals(m.Size, defaultSize, StringComparison.OrdinalIgnoreCase)))
                    model.SizeMeasurements.Add(new AdminProductSizeMeasurementRowViewModel { Size = defaultSize });
            }

            return model;
        }

        private static int SizeSort(string size)
        {
            return size.ToUpperInvariant() switch
            {
                "XS" => 1,
                "S" => 2,
                "M" => 3,
                "L" => 4,
                "XL" => 5,
                "XXL" => 6,
                _ => 99
            };
        }
    }
}
