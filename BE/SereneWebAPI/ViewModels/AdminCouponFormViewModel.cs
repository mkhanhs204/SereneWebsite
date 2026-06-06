using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminCouponFormViewModel
    {
        public int? CouponId { get; set; }

        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        public CouponType Type { get; set; } = CouponType.Percentage;

        [Range(0, 100_000_000)]
        public decimal DiscountValue { get; set; }

        public decimal? MaxDiscountAmount { get; set; }
        public decimal? MinOrderValue { get; set; }
        public int? MaxUsageCount { get; set; }
        public int MaxUsagePerUser { get; set; } = 1;
        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        public DateTime EndDate { get; set; } = DateTime.UtcNow.AddMonths(1);
        public bool IsActive { get; set; } = true;
    }
}
