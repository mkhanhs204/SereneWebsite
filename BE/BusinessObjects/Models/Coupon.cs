using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Mã giảm giá (Coupon) - Quản lý các mã khuyến mãi mà khách hàng nhập thủ công khi checkout.
    /// Đảm nhận: Tạo và quản lý mã giảm giá theo phần trăm hoặc số tiền cố định,
    /// kiểm soát giới hạn sử dụng (tổng + per-user), thời hạn hiệu lực, và giá trị đơn hàng tối thiểu.
    /// Khác với Promotion (áp dụng tự động), Coupon yêu cầu khách hàng phải nhập mã.
    /// </summary>
    public class Coupon : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của coupon.
        /// </summary>
        [Key]
        public int CouponId { get; set; }

        /// <summary>
        /// Mã coupon mà khách hàng nhập khi checkout.
        /// UNIQUE constraint: Mỗi mã chỉ tồn tại 1 lần.
        /// Ví dụ: "WELCOME10", "FREESHIP", "SUMMER50K".
        /// Nên viết hoa, không dấu, dễ nhớ.
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = null!;

        /// <summary>
        /// Mô tả ngắn về coupon, hiển thị cho khách hàng khi nhập mã thành công.
        /// Ví dụ: "Giảm 10% cho khách hàng mới", "Miễn phí vận chuyển".
        /// </summary>
        [StringLength(200)]
        public string? Description { get; set; }

        /// <summary>
        /// Loại giảm giá: Percentage (giảm theo %) hoặc FixedAmount (giảm số tiền cố định).
        /// </summary>
        [Required]
        public CouponType Type { get; set; }

        /// <summary>
        /// Giá trị giảm giá (đơn vị: VNĐ hoặc %).
        /// Nếu Type = Percentage: DiscountValue = 10 → giảm 10%.
        /// Nếu Type = FixedAmount: DiscountValue = 50000 → giảm 50.000đ.
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountValue { get; set; }

        /// <summary>
        /// Số tiền giảm tối đa (chỉ áp dụng cho loại Percentage).
        /// Ví dụ: Giảm 20% nhưng tối đa 100.000đ → MaxDiscountAmount = 100000.
        /// Null = không giới hạn số tiền giảm.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? MaxDiscountAmount { get; set; }

        /// <summary>
        /// Giá trị đơn hàng tối thiểu để áp dụng coupon (đơn vị: VNĐ).
        /// Ví dụ: MinOrderValue = 300000 → Đơn hàng phải từ 300.000đ trở lên mới được dùng mã.
        /// Null = không yêu cầu giá trị tối thiểu.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? MinOrderValue { get; set; }

        /// <summary>
        /// Giới hạn tổng số lần sử dụng mã trên toàn hệ thống.
        /// Ví dụ: MaxUsageCount = 1000 → Mã chỉ được dùng 1000 lần cho tất cả khách.
        /// Null = không giới hạn.
        /// </summary>
        public int? MaxUsageCount { get; set; }

        /// <summary>
        /// Số lần mã đã được sử dụng hiện tại.
        /// Tăng dần mỗi khi có đơn hàng sử dụng mã thành công.
        /// Khi CurrentUsageCount >= MaxUsageCount → mã hết lượt.
        /// </summary>
        public int CurrentUsageCount { get; set; } = 0;

        /// <summary>
        /// Giới hạn số lần mỗi khách hàng được sử dụng mã này.
        /// Ví dụ: MaxUsagePerUser = 1 → Mỗi khách chỉ dùng được 1 lần.
        /// Mặc định: 1 lần/khách.
        /// </summary>
        public int MaxUsagePerUser { get; set; } = 1;

        /// <summary>
        /// Ngày bắt đầu hiệu lực của mã giảm giá.
        /// Mã chỉ có thể dùng từ ngày này trở đi.
        /// </summary>
        [Required]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Ngày kết thúc hiệu lực (hết hạn).
        /// Sau ngày này, mã không thể sử dụng dù vẫn còn lượt.
        /// </summary>
        [Required]
        public DateTime EndDate { get; set; }

        /// <summary>
        /// Trạng thái hoạt động. false = vô hiệu hóa mã (Admin tắt thủ công).
        /// Khác với hết hạn (EndDate): Admin có thể tắt mã bất cứ lúc nào.
        /// </summary>
        public bool IsActive { get; set; } = true;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Danh sách đơn hàng đã sử dụng mã giảm giá này.</summary>
        public ICollection<Order> Orders { get; set; } = new List<Order>();

        public ICollection<CouponUsage> CouponUsages { get; set; } = new List<CouponUsage>();
    }
}
