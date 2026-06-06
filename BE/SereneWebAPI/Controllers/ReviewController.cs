using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using System.Security.Claims;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    public class ReviewController : Controller
    {
        private readonly IReviewModerationService _reviewModerationService;

        public ReviewController(IReviewModerationService reviewModerationService)
        {
            _reviewModerationService = reviewModerationService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Invalid review data.";
                return RedirectToAction("Details", "Product", new { id = model.ProductId });
            }

            var result = await _reviewModerationService.SubmitReviewAsync(
                GetCurrentUserId(),
                model.ProductId,
                model.Rating,
                model.Comment,
                model.ImageUrl);

            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Details", "Product", new { id = model.ProductId });
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
    }
}
