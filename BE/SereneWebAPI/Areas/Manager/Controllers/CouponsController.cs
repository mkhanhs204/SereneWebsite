using BusinessObjects.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;

namespace SereneWebAPI.Areas.Manager.Controllers
{
    [Area("Manager")]
    [Authorize(Policy = "StaffOrAdmin")]
    public class CouponsController : Controller
    {
        private readonly ICouponManagementService _couponManagementService;

        public CouponsController(ICouponManagementService couponManagementService)
        {
            _couponManagementService = couponManagementService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var result = await _couponManagementService.GetCouponsAsync();
            return View(result.Data ?? new());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new AdminCouponFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCouponFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var coupon = new Coupon
            {
                Code = model.Code,
                Description = model.Description,
                Type = model.Type,
                DiscountValue = model.DiscountValue,
                MaxDiscountAmount = model.MaxDiscountAmount,
                MinOrderValue = model.MinOrderValue,
                MaxUsageCount = model.MaxUsageCount,
                MaxUsagePerUser = model.MaxUsagePerUser,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                IsActive = model.IsActive
            };

            var result = await _couponManagementService.CreateCouponAsync(coupon);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _couponManagementService.GetCouponDetailsAsync(id);
            if (!result.Success || result.Data == null)
                return NotFound();

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            var result = await _couponManagementService.ToggleCouponAsync(id);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
