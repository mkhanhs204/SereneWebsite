using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Địa chỉ giao hàng (Address) - Lưu trữ các địa chỉ nhận hàng của người dùng.
    /// Đảm nhận: Cho phép người dùng lưu nhiều địa chỉ giao hàng, chọn địa chỉ mặc định,
    /// và sử dụng lại khi đặt hàng mà không cần nhập lại thông tin.
    /// </summary>
    public class Address : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của địa chỉ.
        /// </summary>
        [Key]
        public int AddressId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến người dùng sở hữu địa chỉ này.
        /// </summary>
        [Required]
        public int UserId { get; set; }

        /// <summary>
        /// Tên người nhận hàng.
        /// Có thể khác tên người đặt hàng (ví dụ: gửi quà cho người khác).
        /// </summary>
        [Required]
        [StringLength(100)]
        public string ReceiverName { get; set; } = null!;

        /// <summary>
        /// Số điện thoại người nhận hàng.
        /// Shipper sẽ liên hệ số này để giao hàng.
        /// </summary>
        [Required]
        [Phone]
        [StringLength(15)]
        public string Phone { get; set; } = null!;

        /// <summary>
        /// Tỉnh/Thành phố (ví dụ: "TP. Hồ Chí Minh", "Hà Nội").
        /// </summary>
        [Required]
        [StringLength(100)]
        public string Province { get; set; } = null!;

        /// <summary>
        /// Quận/Huyện (ví dụ: "Quận 1", "Quận Hoàn Kiếm").
        /// </summary>
        [Required]
        [StringLength(100)]
        public string District { get; set; } = null!;

        /// <summary>
        /// Phường/Xã (ví dụ: "Phường Bến Nghé").
        /// </summary>
        [Required]
        [StringLength(100)]
        public string Ward { get; set; } = null!;

        /// <summary>
        /// Địa chỉ chi tiết (số nhà, tên đường, tòa nhà, tầng, v.v.).
        /// Ví dụ: "123 Nguyễn Huệ, Tòa nhà ABC, Tầng 5".
        /// </summary>
        [Required]
        [StringLength(500)]
        public string DetailAddress { get; set; } = null!;

        /// <summary>
        /// Đánh dấu đây là địa chỉ mặc định.
        /// Địa chỉ mặc định sẽ được tự động điền khi đặt hàng.
        /// Mỗi user chỉ nên có 1 địa chỉ mặc định.
        /// </summary>
        public bool IsDefault { get; set; } = false;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Người dùng sở hữu địa chỉ này.</summary>
        public User User { get; set; } = null!;
    }
}
