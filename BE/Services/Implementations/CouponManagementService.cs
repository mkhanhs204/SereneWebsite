using BusinessObjects.Common;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;

namespace Services.Implementations
{
    public class CouponManagementService : ICouponManagementService
    {
        private readonly AppDbContext _context;

        public CouponManagementService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<Coupon>>> GetCouponsAsync()
        {
            var coupons = await _context.Coupons
                .AsNoTracking()
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return ServiceResult<List<Coupon>>.Ok(coupons);
        }

        public async Task<ServiceResult<Coupon>> GetCouponDetailsAsync(int couponId)
        {
            var coupon = await _context.Coupons
                .Include(c => c.Orders)
                    .ThenInclude(o => o.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CouponId == couponId);

            return coupon == null
                ? ServiceResult<Coupon>.Fail("Coupon not found.")
                : ServiceResult<Coupon>.Ok(coupon);
        }

        public async Task<ServiceResult<bool>> CreateCouponAsync(Coupon coupon)
        {
            if (coupon.EndDate <= coupon.StartDate)
                return ServiceResult<bool>.Fail("End date must be after start date.");

            coupon.Code = coupon.Code.Trim().ToUpperInvariant();

            if (await _context.Coupons.AnyAsync(c => c.Code == coupon.Code))
                return ServiceResult<bool>.Fail("Coupon code already exists.");

            _context.Coupons.Add(coupon);
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Coupon created.");
        }

        public async Task<ServiceResult<bool>> ToggleCouponAsync(int couponId)
        {
            var coupon = await _context.Coupons.FindAsync(couponId);
            if (coupon == null)
                return ServiceResult<bool>.Fail("Coupon not found.");

            coupon.IsActive = !coupon.IsActive;
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, coupon.IsActive ? "Coupon enabled." : "Coupon disabled.");
        }
    }
}
