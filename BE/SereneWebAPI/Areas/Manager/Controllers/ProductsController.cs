using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using System.Security.Claims;

namespace SereneWebAPI.Areas.Manager.Controllers
{
    [Area("Manager")]
    [Authorize(Policy = "StaffOrAdmin")]
    public class ProductsController : Controller
    {
        private readonly IManagerProductService _managerProductService;

        public ProductsController(IManagerProductService managerProductService)
        {
            _managerProductService = managerProductService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, ProductStatus? status)
        {
            ViewData["SearchTerm"] = searchTerm;
            ViewData["Status"] = status;

            var result = await _managerProductService.GetOperationalProductsAsync(searchTerm, status);
            return View(result.Data ?? new());
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await _managerProductService.GetProductForOperationAsync(id);
            if (!result.Success || result.Data == null)
                return NotFound();

            return View(ToOperationModel(result.Data));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProduct(int id, decimal price, ProductStatus status)
        {
            var result = await _managerProductService.UpdateProductOperationAsync(id, price, status);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateVariant(ManagerVariantUpdateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Invalid inventory data.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _managerProductService.UpdateVariantOperationAsync(
                model.VariantId,
                model.StockQuantity,
                model.PriceOverride,
                model.IsActive,
                GetCurrentUserId(),
                model.Reason);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;

            return result.Success
                ? RedirectToAction(nameof(Edit), new { id = result.Data })
                : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetVisibility(int id, ProductStatus status)
        {
            var result = await _managerProductService.SetProductVisibilityAsync(id, status);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        private static ManagerProductOperationViewModel ToOperationModel(BusinessObjects.Models.Product product)
        {
            return new ManagerProductOperationViewModel
            {
                ProductId = product.ProductId,
                Name = product.Name,
                CategoryName = product.Category.CategoryName,
                Price = product.Price,
                Status = product.Status,
                TotalStock = product.Variants.Sum(v => v.StockQuantity),
                Variants = product.Variants
                    .OrderBy(v => v.Size)
                    .ThenBy(v => v.Color)
                    .Select(v => new ManagerVariantOperationViewModel
                    {
                        VariantId = v.VariantId,
                        Size = v.Size,
                        Color = v.Color,
                        SKU = v.SKU,
                        StockQuantity = v.StockQuantity,
                        PriceOverride = v.PriceOverride,
                        IsActive = v.IsActive,
                        InventoryLogs = v.InventoryLogs
                            .OrderByDescending(l => l.CreatedAt)
                            .Select(l => new ManagerInventoryLogViewModel
                            {
                                Action = l.Action,
                                QuantityChange = l.QuantityChange,
                                BeforeQuantity = l.BeforeQuantity,
                                AfterQuantity = l.AfterQuantity,
                                CreatedByName = l.CreatedByUser?.FullName,
                                Reason = l.Reason,
                                CreatedAt = l.CreatedAt
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
    }
}
