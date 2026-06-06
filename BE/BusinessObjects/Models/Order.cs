using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Đơn hàng (Order) - Quản lý toàn bộ thông tin một đơn đặt hàng.
    /// Đảm nhận: Lưu trữ thông tin thanh toán, vận chuyển, trạng thái, lịch sử xử lý đơn hàng.
    /// Là entity nghiệp vụ quan trọng nhất, liên kết: User (người đặt), OrderDetails (sản phẩm mua),
    /// Coupon (mã giảm giá), ShippingMethod (đơn vị vận chuyển), PaymentTransaction (thanh toán),
    /// GiftService (dịch vụ quà tặng).
    /// Trạng thái đơn hàng: Pending → Confirmed → Processing → Shipping → Delivered → Completed.
    /// </summary>
    public class Order : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã đơn hàng duy nhất.
        /// Hiển thị cho khách hàng dưới dạng "#" + OrderId (ví dụ: #1234).
        /// </summary>
        [Key]
        public int OrderId { get; set; }

        /// <summary>
        /// Khóa ngoại - Người dùng đặt đơn hàng này.
        /// Restrict delete: Không thể xóa user khi còn đơn hàng.
        /// </summary>
        [Required]
        public int UserId { get; set; }

        // ==========================================
        // PHÂN TÁCH GIÁ (Price Breakdown)
        // Công thức: TotalPrice = SubTotal + ShippingFee - DiscountAmount
        // ==========================================

        /// <summary>
        /// Tổng tiền hàng trước phí ship và giảm giá (đơn vị: VNĐ).
        /// = Tổng (UnitPrice × Quantity) của tất cả OrderDetail.
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        /// <summary>
        /// Phí vận chuyển (đơn vị: VNĐ).
        /// = 0 nếu đơn hàng đủ điều kiện freeship hoặc có Promotion FreeShipping.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingFee { get; set; } = 0;

        /// <summary>
        /// Số tiền được giảm giá (đơn vị: VNĐ).
        /// Từ Coupon hoặc Promotion áp dụng cho đơn hàng.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; } = 0;

        /// <summary>
        /// Tổng tiền khách cần thanh toán (đơn vị: VNĐ).
        /// = SubTotal + ShippingFee - DiscountAmount.
        /// Đây là số tiền cuối cùng khách phải trả.
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        /// <summary>
        /// Trạng thái đơn hàng hiện tại.
        /// Flow: Pending → Confirmed → Processing → Shipping → Delivered → Completed.
        /// Nhánh phụ: Cancelled (hủy), Refunded (hoàn tiền).
        /// </summary>
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        /// <summary>
        /// Phương thức thanh toán khách hàng chọn.
        /// COD (thanh toán khi nhận hàng), VNPay, Momo, Banking (chuyển khoản).
        /// </summary>
        public PaymentMethod PaymentMethod { get; set; }

        // ==========================================
        // THÔNG TIN GIAO HÀNG (Shipping Information)
        // ==========================================

        /// <summary>
        /// Tên người nhận hàng (có thể khác tên người đặt).
        /// Ví dụ: Đặt quà tặng → tên người nhận là người được tặng.
        /// </summary>
        [Required]
        [StringLength(100)]
        public string ReceiverName { get; set; } = null!;

        /// <summary>
        /// Số điện thoại người nhận hàng. Shipper sẽ gọi số này.
        /// </summary>
        [Required]
        [Phone]
        [StringLength(15)]
        public string ReceiverPhone { get; set; } = null!;

        /// <summary>
        /// Địa chỉ giao hàng đầy đủ (đã gộp từ Province + District + Ward + DetailAddress).
        /// Lưu snapshot tại thời điểm đặt hàng, không bị ảnh hưởng nếu user thay đổi địa chỉ sau đó.
        /// </summary>
        [Required]
        [StringLength(500)]
        public string ShippingAddress { get; set; } = null!;

        /// <summary>
        /// Ghi chú của khách hàng cho đơn hàng (tùy chọn).
        /// Ví dụ: "Giao giờ hành chính", "Gọi trước khi giao", "Để ở quầy bảo vệ".
        /// </summary>
        [StringLength(1000)]
        public string? Note { get; set; }

        /// <summary>
        /// Đánh dấu đơn hàng là quà tặng.
        /// Khi = true, đơn hàng sẽ không kèm hóa đơn giá.
        /// </summary>
        public bool IsGift { get; set; } = false;

        /// <summary>
        /// Lời chúc kèm theo nếu đơn hàng là quà tặng.
        /// </summary>
        [StringLength(1000)]
        public string? GiftMessage { get; set; }

        // ==========================================
        // THEO DÕI ĐƠN HÀNG (Tracking & Timeline)
        // ==========================================

        /// <summary>
        /// Mã vận đơn từ đơn vị vận chuyển (tùy chọn).
        /// Ví dụ: "VN123456789". Khách hàng dùng mã này để tra cứu trên website hãng vận chuyển.
        /// </summary>
        [StringLength(100)]
        public string? TrackingNumber { get; set; }

        /// <summary>Thời điểm đơn hàng được đặt.</summary>
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        /// <summary>Thời điểm thanh toán thành công. Null nếu chưa thanh toán hoặc COD.</summary>
        public DateTime? PaidAt { get; set; }

        /// <summary>Thời điểm đơn hàng được giao cho đơn vị vận chuyển.</summary>
        public DateTime? ShippedAt { get; set; }

        /// <summary>Thời điểm đơn hàng được giao thành công đến tay khách.</summary>
        public DateTime? DeliveredAt { get; set; }

        /// <summary>Thời điểm đơn hàng bị hủy. Null nếu không bị hủy.</summary>
        public DateTime? CancelledAt { get; set; }

        /// <summary>
        /// Lý do hủy đơn hàng (khi Status = Cancelled).
        /// Ví dụ: "Đổi ý", "Đặt nhầm size", "Thời gian giao quá lâu".
        /// </summary>
        [StringLength(500)]
        public string? CancelReason { get; set; }

        /// <summary>
        /// Khóa ngoại - Mã coupon (mã giảm giá) đã áp dụng cho đơn hàng (tùy chọn).
        /// Null nếu không sử dụng mã giảm giá.
        /// </summary>
        public int? CouponId { get; set; }

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Người dùng đặt đơn hàng.</summary>
        public User User { get; set; } = null!;

        /// <summary>Mã giảm giá đã áp dụng (nullable).</summary>
        public Coupon? Coupon { get; set; }

        /// <summary>Danh sách chi tiết sản phẩm trong đơn hàng.</summary>
        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();

        /// <summary>Giao dịch thanh toán liên kết (quan hệ 1-1, nullable nếu COD).</summary>
        public PaymentTransaction? PaymentTransaction { get; set; }

        public CouponUsage? CouponUsage { get; set; }

        public ICollection<OrderStatusHistory> StatusHistories { get; set; } = new List<OrderStatusHistory>();

        public ICollection<FitFeedback> FitFeedbacks { get; set; } = new List<FitFeedback>();

        public ICollection<AiAdvisorConversation> AiAdvisorConversations { get; set; } = new List<AiAdvisorConversation>();
    }
}
