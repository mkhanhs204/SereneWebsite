using System.Security.Claims;
using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    public class FitController : Controller
    {
        private readonly IFitAnalysisService _fitAnalysisService;
        private readonly IFittingRoomSessionService _fittingRoomSessionService;

        public FitController(
            IFitAnalysisService fitAnalysisService,
            IFittingRoomSessionService fittingRoomSessionService)
        {
            _fitAnalysisService = fitAnalysisService;
            _fittingRoomSessionService = fittingRoomSessionService;
        }

        [HttpGet]
        public IActionResult Profile()
        {
            return RedirectToAction("BodyMeasurements", "Account");
        }

        [HttpPost]
        [ActionName("Profile")]
        [ValidateAntiForgeryToken]
        public IActionResult SaveProfile()
        {
            return RedirectToAction("BodyMeasurements", "Account");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Analyze(int productId, PreferredFit? preferredFit)
        {
            var result = await _fitAnalysisService.AnalyzeAsync(GetCurrentUserId(), productId, preferredFit);
            if (!result.Success || result.Data == null)
            {
                TempData["ErrorMessage"] = result.Message;
                if (RequiresBodyMeasurementUpdate(result.Message))
                    return RedirectToAction("BodyMeasurements", "Account");

                return RedirectToAction("Details", "Product", new { id = productId });
            }

            await _fittingRoomSessionService.RecordFitAnalyzedAsync(
                GetCurrentUserId(),
                productId,
                result.Data.FitRecommendationResultId);

            TempData["SuccessMessage"] = "AI Size Advisor has found your recommended size.";
            return RedirectToAction("Details", "Product", new
            {
                id = productId,
                fitResultId = result.Data.FitRecommendationResultId
            });
        }

        [HttpGet]
        public async Task<IActionResult> Result(int id)
        {
            var result = await _fitAnalysisService.GetResultAsync(id, GetCurrentUserId());
            if (!result.Success || result.Data == null)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction("Index", "Product");
            }

            return View(result.Data);
        }

        private int GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(value, out var userId))
                throw new InvalidOperationException("Authenticated user id is missing.");

            return userId;
        }

        private static bool RequiresBodyMeasurementUpdate(string message)
        {
            return message.Contains("body measurements", StringComparison.OrdinalIgnoreCase) ||
                   message.Contains("Chest, waist, and hip", StringComparison.OrdinalIgnoreCase);
        }
    }
}
