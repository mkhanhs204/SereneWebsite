using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Giao dịch thanh toán (PaymentTransaction) - Lưu trữ thông tin thanh toán qua cổng điện tử.
    /// Đảm nhận: Ghi nhận kết quả thanh toán từ các cổng thanh toán (VNPay, Momo, Banking),
    /// lưu mã giao dịch, trạng thái, URL redirect, và response từ cổng thanh toán.
    /// Quan hệ 1-1 với Order: Mỗi đơn hàng chỉ có 1 giao dịch thanh toán.
    /// Không áp dụng cho COD (thanh toán khi nhận hàng) — trường hợp đó không tạo PaymentTransaction.
    /// </summary>
    public class PaymentTransaction
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của giao dịch thanh toán.
        /// </summary>
        [Key]
        public int PaymentTransactionId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến đơn hàng được thanh toán.
        /// UNIQUE constraint: Mỗi đơn hàng chỉ có 1 giao dịch.
        /// Cascade delete: Xóa đơn hàng sẽ xóa luôn giao dịch thanh toán.
        /// </summary>
        [Required]
        public int OrderId { get; set; }

        /// <summary>
        /// Mã giao dịch trả về từ cổng thanh toán (tùy chọn).
        /// Ví dụ: "VNP14023456" (VNPay), "MOMO12345" (Momo).
        /// Dùng để đối soát với cổng thanh toán và xử lý khiếu nại.
        /// </summary>
        [StringLength(200)]
        public string? GatewayTransactionId { get; set; }

        /// <summary>
        /// Phương thức thanh toán sử dụng (VNPay, Momo, Banking).
        /// Phải khớp với PaymentMethod trên Order.
        /// </summary>
        [Required]
        public PaymentMethod PaymentMethod { get; set; }

        /// <summary>
        /// Số tiền thanh toán (đơn vị: VNĐ).
        /// Phải khớp với Order.TotalPrice.
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        /// <summary>
        /// Trạng thái giao dịch: Pending (chờ), Paid (thành công), Failed (thất bại), Refunded (hoàn tiền).
        /// </summary>
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        /// <summary>
        /// Mã phản hồi từ cổng thanh toán (tùy chọn).
        /// "00" = thành công (VNPay), các mã khác = lỗi cụ thể.
        /// Dùng để debug khi thanh toán thất bại.
        /// </summary>
        [StringLength(50)]
        public string? ResponseCode { get; set; }

        /// <summary>
        /// Thông báo phản hồi từ cổng thanh toán (tùy chọn).
        /// Ví dụ: "Giao dịch thành công", "Số dư không đủ", "Thẻ hết hạn".
        /// </summary>
        [StringLength(500)]
        public string? ResponseMessage { get; set; }

        /// <summary>
        /// URL redirect để khách hàng chuyển đến trang thanh toán của cổng (VNPay, Momo).
        /// Sau khi tạo đơn hàng, hệ thống redirect khách đến URL này để xác nhận thanh toán.
        /// </summary>
        [Url]
        public string? PaymentUrl { get; set; }

        /// <summary>Thời điểm tạo giao dịch (gửi yêu cầu thanh toán).</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Thời điểm thanh toán thành công. Null nếu chưa thanh toán hoặc thất bại.</summary>
        public DateTime? PaidAt { get; set; }

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Đơn hàng được thanh toán.</summary>
        public Order Order { get; set; } = null!;
    }
}
