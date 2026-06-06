using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    [Route("[controller]")]
    public class TryOn3DController : Controller
    {
        private readonly ITryOn3DAssetService _tryOn3DAssetService;

        public TryOn3DController(ITryOn3DAssetService tryOn3DAssetService)
        {
            _tryOn3DAssetService = tryOn3DAssetService;
        }

        [HttpPost("Generate/{tryOnResultId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(int tryOnResultId, bool regenerate = false, string? returnUrl = null)
        {
            var result = await _tryOn3DAssetService.GenerateAsync(GetUserId(), tryOnResultId, regenerate);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return result.Success && result.Data != null
                ? RedirectToAction(nameof(View), new { assetId = result.Data.TryOn3DAssetId })
                : RedirectToAction("Index", "FittingRoom");
        }

        [HttpGet("Status/{assetId:int}")]
        public async Task<IActionResult> Status(int assetId)
        {
            var result = await _tryOn3DAssetService.RefreshStatusAsync(GetUserId(), assetId);
            if (!result.Success || result.Data == null)
                return Json(new { success = false, message = result.Message });

            return Json(new
            {
                success = true,
                status = result.Data.Status.ToString(),
                modelUrl = result.Data.ModelUrl,
                previewImageUrl = result.Data.PreviewImageUrl,
                errorMessage = result.Data.ErrorMessage,
                viewUrl = Url.Action(nameof(View), new { assetId = result.Data.TryOn3DAssetId })
            });
        }

        [HttpGet("View/{assetId:int}")]
        public async Task<IActionResult> View(int assetId)
        {
            var result = await _tryOn3DAssetService.RefreshStatusAsync(GetUserId(), assetId);
            if (!result.Success || result.Data == null)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction("Index", "FittingRoom");
            }

            return base.View(result.Data);
        }

        private int GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(value, out var userId))
                throw new InvalidOperationException("Authenticated user id is missing.");

            return userId;
        }
    }
}
