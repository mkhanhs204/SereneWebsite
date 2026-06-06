using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using Services.Models;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    public class FitFeedbackController : Controller
    {
        private readonly IFitFeedbackService _fitFeedbackService;

        public FitFeedbackController(IFitFeedbackService fitFeedbackService)
        {
            _fitFeedbackService = fitFeedbackService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FitFeedbackFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please complete the fit feedback form.";
                return RedirectBack(model);
            }

            var result = await _fitFeedbackService.SubmitAsync(new FitFeedbackSubmitRequest
            {
                UserId = GetUserId(),
                ProductId = model.ProductId,
                OrderId = model.OrderId,
                VariantId = model.VariantId,
                FittingRoomSessionId = model.FittingRoomSessionId,
                FitRecommendationResultId = model.FitRecommendationResultId,
                SelectedSize = model.SelectedSize,
                OverallFeedback = model.OverallFeedback,
                ChestFeedback = model.ChestFeedback,
                WaistFeedback = model.WaistFeedback,
                HipFeedback = model.HipFeedback,
                Comment = model.Comment
            });

            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectBack(model);
        }

        private IActionResult RedirectBack(FitFeedbackFormViewModel model)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            if (model.FittingRoomSessionId.HasValue)
                return RedirectToAction("Session", "FittingRoom", new { id = model.FittingRoomSessionId.Value });

            if (model.OrderId.HasValue)
                return RedirectToAction("Details", "Order", new { id = model.OrderId.Value });

            return RedirectToAction("Details", "Product", new { id = model.ProductId });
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
