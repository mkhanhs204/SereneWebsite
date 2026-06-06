using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace SereneWebAPI.Areas.Manager.Controllers
{
    [Area("Manager")]
    [Authorize(Policy = "StaffOrAdmin")]
    public class ReviewsController : Controller
    {
        private readonly IReviewModerationService _reviewModerationService;

        public ReviewsController(IReviewModerationService reviewModerationService)
        {
            _reviewModerationService = reviewModerationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(ReviewStatus? status)
        {
            ViewData["Status"] = status;
            var result = await _reviewModerationService.GetReviewsAsync(status);
            return View(result.Data ?? new());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, ReviewStatus? status)
        {
            var result = await _reviewModerationService.ApproveAsync(id);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, ReviewStatus? status)
        {
            var result = await _reviewModerationService.RejectAsync(id);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(int id, string reply, ReviewStatus? status)
        {
            var result = await _reviewModerationService.ReplyAsync(id, reply);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { status });
        }
    }
}
