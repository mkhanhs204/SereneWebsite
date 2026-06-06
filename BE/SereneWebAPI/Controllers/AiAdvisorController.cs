using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using Services.Models;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    [Route("[controller]")]
    public class AiAdvisorController : Controller
    {
        private readonly IAiAdvisorService _aiAdvisorService;
        private readonly ILogger<AiAdvisorController> _logger;

        public AiAdvisorController(IAiAdvisorService aiAdvisorService, ILogger<AiAdvisorController> logger)
        {
            _aiAdvisorService = aiAdvisorService;
            _logger = logger;
        }

        [HttpPost("Ask")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask(AiAdvisorAskViewModel model)
        {
            var userId = GetUserId();
            var result = await _aiAdvisorService.AskAsync(new AiAdvisorAskRequest
            {
                UserId = userId,
                ConversationId = model.ConversationId,
                ProductId = model.ProductId,
                FittingRoomSessionId = model.FittingRoomSessionId,
                OrderId = model.OrderId,
                Message = model.Message
            });

            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Message;
                _logger.LogWarning("AI advisor question failed for user {UserId}: {Message}", userId, result.Message);
            }

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            if (model.FittingRoomSessionId.HasValue)
                return RedirectToAction("Session", "FittingRoom", new { id = model.FittingRoomSessionId.Value });

            if (model.ProductId.HasValue)
                return RedirectToAction("Details", "Product", new { id = model.ProductId.Value });

            return RedirectToAction("Index", "FittingRoom");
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
