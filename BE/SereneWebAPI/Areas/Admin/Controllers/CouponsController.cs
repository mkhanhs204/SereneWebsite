using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SereneWebAPI.ViewModels;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class CouponsController : Controller
    {
        private readonly AppDbContext _context;

        public CouponsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var coupons = await _context.Coupons
                .AsNoTracking()
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(coupons);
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
            ValidateCoupon(model);

            if (!ModelState.IsValid)
                return View(model);

            if (await _context.Coupons.AnyAsync(c => c.Code == model.Code.Trim().ToUpperInvariant()))
            {
                ModelState.AddModelError(nameof(model.Code), "Coupon code already exists.");
                return View(model);
            }

            var coupon = new Coupon();
            MapCoupon(model, coupon);

            _context.Coupons.Add(coupon);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Coupon created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var coupon = await _context.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.CouponId == id);
            if (coupon == null)
                return NotFound();

            return View(new AdminCouponFormViewModel
            {
                CouponId = coupon.CouponId,
                Code = coupon.Code,
                Description = coupon.Description,
                Type = coupon.Type,
                DiscountValue = coupon.DiscountValue,
                MaxDiscountAmount = coupon.MaxDiscountAmount,
                MinOrderValue = coupon.MinOrderValue,
                MaxUsageCount = coupon.MaxUsageCount,
                MaxUsagePerUser = coupon.MaxUsagePerUser,
                StartDate = coupon.StartDate,
                EndDate = coupon.EndDate,
                IsActive = coupon.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminCouponFormViewModel model)
        {
            if (!model.CouponId.HasValue)
                return BadRequest();

            ValidateCoupon(model);

            if (!ModelState.IsValid)
                return View(model);

            var coupon = await _context.Coupons.FindAsync(model.CouponId.Value);
            if (coupon == null)
                return NotFound();

            var code = model.Code.Trim().ToUpperInvariant();
            if (await _context.Coupons.AnyAsync(c => c.CouponId != coupon.CouponId && c.Code == code))
            {
                ModelState.AddModelError(nameof(model.Code), "Coupon code already exists.");
                return View(model);
            }

            MapCoupon(model, coupon);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Coupon updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            var coupon = await _context.Coupons.FindAsync(id);
            if (coupon == null)
                return NotFound();

            coupon.IsActive = !coupon.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = coupon.IsActive ? "Coupon enabled." : "Coupon disabled.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var coupon = await _context.Coupons.FindAsync(id);
            if (coupon == null)
                return NotFound();

            coupon.IsDeleted = true;
            coupon.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Coupon deleted.";
            return RedirectToAction(nameof(Index));
        }

        private void ValidateCoupon(AdminCouponFormViewModel model)
        {
            if (model.EndDate <= model.StartDate)
                ModelState.AddModelError(nameof(model.EndDate), "End date must be after start date.");
        }

        private static void MapCoupon(AdminCouponFormViewModel model, Coupon coupon)
        {
            coupon.Code = model.Code.Trim().ToUpperInvariant();
            coupon.Description = model.Description;
            coupon.Type = model.Type;
            coupon.DiscountValue = model.DiscountValue;
            coupon.MaxDiscountAmount = model.MaxDiscountAmount;
            coupon.MinOrderValue = model.MinOrderValue;
            coupon.MaxUsageCount = model.MaxUsageCount;
            coupon.MaxUsagePerUser = model.MaxUsagePerUser;
            coupon.StartDate = model.StartDate;
            coupon.EndDate = model.EndDate;
            coupon.IsActive = model.IsActive;
        }
    }
}
