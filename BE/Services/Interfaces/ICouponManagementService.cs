using BusinessObjects.Common;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface ICouponManagementService
    {
        Task<ServiceResult<List<Coupon>>> GetCouponsAsync();
        Task<ServiceResult<Coupon>> GetCouponDetailsAsync(int couponId);
        Task<ServiceResult<bool>> CreateCouponAsync(Coupon coupon);
        Task<ServiceResult<bool>> ToggleCouponAsync(int couponId);
    }
}
