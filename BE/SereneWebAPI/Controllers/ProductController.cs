using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using System.Security.Claims;

namespace SereneWebAPI.Controllers
{
    public class ProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly IReviewModerationService _reviewModerationService;
        private readonly IFitAnalysisService _fitAnalysisService;

        public ProductController(IProductService productService, IReviewModerationService reviewModerationService, IFitAnalysisService fitAnalysisService)
        {
            _productService = productService;
            _reviewModerationService = reviewModerationService;
            _fitAnalysisService = fitAnalysisService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? categoryId, string? searchTerm, bool? isFeatured, string? sortBy, int page = 1)
        {
            const int pageSize = 12;
            var productsResult = await _productService.GetProductsPageAsync(categoryId, searchTerm, isFeatured, sortBy, page, pageSize);
            var categoriesResult = await _productService.GetCategoriesAsync();
            var pagedProducts = productsResult.Data ?? new();

            var model = new ProductIndexViewModel
            {
                Products = pagedProducts.Items,
                PagedProducts = pagedProducts,
                Categories = categoriesResult.Data ?? new(),
                CategoryId = categoryId,
                SearchTerm = searchTerm,
                IsFeatured = isFeatured,
                SortBy = sortBy
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, int? fitResultId)
        {
            var result = await _productService.GetProductByIdAsync(id);
            if (!result.Success || result.Data == null)
                return NotFound();

            await LoadReviewStateAsync(id);
            await LoadFitResultAsync(fitResultId);
            return View(result.Data);
        }

        private async Task LoadFitResultAsync(int? fitResultId)
        {
            ViewBag.FitResult = null;

            if (!fitResultId.HasValue || User.Identity?.IsAuthenticated != true || !User.IsInRole("Customer"))
                return;

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return;

            var result = await _fitAnalysisService.GetResultAsync(fitResultId.Value, userId);
            if (result.Success)
                ViewBag.FitResult = result.Data;
        }

        private async Task LoadReviewStateAsync(int productId)
        {
            ViewBag.CanReview = false;

            if (User.Identity?.IsAuthenticated != true || !User.IsInRole("Customer"))
                return;

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return;

            var result = await _reviewModerationService.CanUserReviewAsync(userId, productId);
            ViewBag.CanReview = result.Success;
        }
    }
}
