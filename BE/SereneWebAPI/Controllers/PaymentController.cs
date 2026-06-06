using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;
using Services.Models;
using System.Security.Claims;

namespace SereneWebAPI.Controllers
{
    public class PaymentController : Controller
    {
        private readonly IVnPayService _vnPayService;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(IVnPayService vnPayService, ILogger<PaymentController> logger)
        {
            _vnPayService = vnPayService;
            _logger = logger;
        }

        [Authorize(Policy = "CustomerOnly")]
        [HttpGet]
        public async Task<IActionResult> PayWithVnPay(int id)
        {
            var returnUrl = Url.Action(nameof(VnPayReturn), "Payment", null, Request.Scheme);
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                TempData["ErrorMessage"] = "Could not create VNPay return URL.";
                return RedirectToAction("Details", "Order", new { id });
            }

            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var result = await _vnPayService.CreatePaymentUrlAsync(id, GetCurrentUserId(), ipAddress, returnUrl);
            if (!result.Success || string.IsNullOrWhiteSpace(result.Data))
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction("Details", "Order", new { id });
            }

            return Redirect(result.Data);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> VnPayReturn()
        {
            var result = await _vnPayService.ProcessGatewayResponseAsync(ToDictionary(Request.Query));
            if (result.Success)
                TempData["SuccessMessage"] = "Payment completed successfully.";
            else
                TempData["ErrorMessage"] = result.Message;

            if (User.Identity?.IsAuthenticated == true && result.OrderId.HasValue)
                return RedirectToAction("Details", "Order", new { id = result.OrderId.Value });

            return View(result);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> VnPayIpn()
        {
            var result = await _vnPayService.ProcessGatewayResponseAsync(ToDictionary(Request.Query));
            _logger.LogInformation("VNPay IPN processed. Code {Code}, order {OrderId}, success {Success}.",
                result.Code,
                result.OrderId,
                result.Success);

            return Json(new
            {
                RspCode = string.IsNullOrWhiteSpace(result.Code) ? "99" : result.Code,
                Message = result.Success || result.Code == "00" ? "Confirm Success" : result.Message
            });
        }

        private int GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(value, out var userId))
                throw new InvalidOperationException("Authenticated user id is missing.");

            return userId;
        }

        private static Dictionary<string, string> ToDictionary(IQueryCollection query)
        {
            return query.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.ToString(),
                StringComparer.OrdinalIgnoreCase);
        }
    }
}
