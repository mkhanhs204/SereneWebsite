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
    public class CategoriesController : Controller
    {
        private readonly AppDbContext _context;

        public CategoriesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Include(c => c.ParentCategory)
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            return View(categories);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadParentCategoriesAsync(null);
            return View(new AdminCategoryFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadParentCategoriesAsync(null);
                return View(model);
            }

            var category = new Category();
            MapCategory(model, category);

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Category created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null)
                return NotFound();

            await LoadParentCategoriesAsync(id);
            return View(new AdminCategoryFormViewModel
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                Description = category.Description,
                ImageUrl = category.ImageUrl,
                ParentCategoryId = category.ParentCategoryId,
                IsActive = category.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminCategoryFormViewModel model)
        {
            if (!model.CategoryId.HasValue)
                return BadRequest();

            if (model.ParentCategoryId == model.CategoryId)
                ModelState.AddModelError(nameof(model.ParentCategoryId), "Category cannot be its own parent.");

            if (!ModelState.IsValid)
            {
                await LoadParentCategoriesAsync(model.CategoryId);
                return View(model);
            }

            var category = await _context.Categories.FindAsync(model.CategoryId.Value);
            if (category == null)
                return NotFound();

            MapCategory(model, category);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Category updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .Include(c => c.SubCategories)
                .FirstOrDefaultAsync(c => c.CategoryId == id);

            if (category == null)
                return NotFound();

            if (category.Products.Any() || category.SubCategories.Any())
            {
                TempData["ErrorMessage"] = "Category has products or child categories.";
                return RedirectToAction(nameof(Index));
            }

            category.IsDeleted = true;
            category.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Category deleted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadParentCategoriesAsync(int? currentCategoryId)
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => !currentCategoryId.HasValue || c.CategoryId != currentCategoryId.Value)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.ParentCategories = new SelectList(categories, "CategoryId", "CategoryName");
        }

        private static void MapCategory(AdminCategoryFormViewModel model, Category category)
        {
            category.CategoryName = model.CategoryName.Trim();
            category.Description = model.Description;
            category.ImageUrl = model.ImageUrl;
            category.ParentCategoryId = model.ParentCategoryId;
            category.IsActive = model.IsActive;
        }
    }
}
