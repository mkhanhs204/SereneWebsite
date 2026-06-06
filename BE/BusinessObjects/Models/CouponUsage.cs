using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    public class CouponUsage : BaseEntity
    {
        [Key]
        public int CouponUsageId { get; set; }

        [Required]
        public int CouponId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int OrderId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        public DateTime UsedAt { get; set; } = DateTime.UtcNow;

        public Coupon Coupon { get; set; } = null!;

        public User User { get; set; } = null!;

        public Order Order { get; set; } = null!;
    }
}
