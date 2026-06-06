using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class Product3DController : Controller
    {
        private readonly IProduct3DAssetService _product3DAssetService;

        public Product3DController(IProduct3DAssetService product3DAssetService)
        {
            _product3DAssetService = product3DAssetService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(int productId, bool regenerate = false)
        {
            var result = await _product3DAssetService.GenerateAsync(productId, regenerate);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;

            return RedirectToAction("Edit", "ProductFit", new { area = "Admin", productId });
        }

        [HttpGet]
        public async Task<IActionResult> Status(int assetId)
        {
            var result = await _product3DAssetService.RefreshStatusAsync(assetId);
            if (!result.Success || result.Data == null)
                return Json(new { success = false, message = result.Message });

            return Json(new
            {
                success = true,
                status = result.Data.Status.ToString(),
                modelUrl = result.Data.ModelUrl,
                previewImageUrl = result.Data.PreviewImageUrl,
                errorMessage = result.Data.ErrorMessage
            });
        }
    }
}
