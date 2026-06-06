using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;
using System.Security.Claims;

namespace SereneWebAPI.Areas.Manager.Controllers
{
    [Area("Manager")]
    [Authorize(Policy = "StaffOrAdmin")]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IManagerOrderService _managerOrderService;

        public OrdersController(IOrderService orderService, IManagerOrderService managerOrderService)
        {
            _orderService = orderService;
            _managerOrderService = managerOrderService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(OrderStatus? status, string? searchTerm, DateTime? dateFrom, DateTime? dateTo, int page = 1)
        {
            const int pageSize = 20;
            ViewData["Status"] = status;
            ViewData["SearchTerm"] = searchTerm;
            ViewData["DateFrom"] = dateFrom?.ToString("yyyy-MM-dd");
            ViewData["DateTo"] = dateTo?.ToString("yyyy-MM-dd");

            var result = await _managerOrderService.GetOperationalOrdersPageAsync(status, searchTerm, dateFrom, dateTo, page, pageSize);
            return View(result.Data ?? new());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _orderService.GetOrderByIdForAdminAsync(id);
            if (!result.Success || result.Data == null)
                return NotFound();

            ViewBag.NextStatuses = _managerOrderService.GetNextStatuses(result.Data.Status);
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, string? note)
        {
            var result = await _orderService.UpdateOrderStatusAsync(id, (int)status, GetCurrentUserId(), note);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            var result = await _orderService.CancelOrderAsync(id, GetCurrentUserId(), reason, managerScope: true);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int id, string? note)
        {
            var result = await _orderService.ConfirmManualPaymentAsync(id, GetCurrentUserId(), note);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
    }
}
