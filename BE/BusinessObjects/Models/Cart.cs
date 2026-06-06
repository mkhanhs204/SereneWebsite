using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Giỏ hàng (Cart) - Quản lý giỏ hàng của người dùng hoặc khách vãng lai.
    /// Đảm nhận: Lưu trữ các sản phẩm mà khách hàng đang cân nhắc mua trước khi tiến hành thanh toán.
    /// Hỗ trợ cả giỏ hàng cho người dùng đã đăng nhập (UserId) và khách vãng lai (SessionId).
    /// Khi khách vãng lai đăng nhập, giỏ hàng theo session sẽ được merge vào giỏ hàng theo user.
    /// </summary>
    public class Cart
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của giỏ hàng.
        /// </summary>
        [Key]
        public int CartId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến người dùng (nullable).
        /// Null = giỏ hàng của khách vãng lai (chưa đăng nhập), sử dụng SessionId thay thế.
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// Mã phiên (Session ID) cho giỏ hàng khách vãng lai.
        /// Được tạo tự động khi khách truy cập website lần đầu (lưu trong cookie).
        /// Null nếu giỏ hàng thuộc về người dùng đã đăng nhập.
        /// </summary>
        [StringLength(100)]
        public string? SessionId { get; set; }

        /// <summary>
        /// Thời điểm giỏ hàng được tạo.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Thời điểm giỏ hàng được cập nhật lần cuối (thêm/xóa/thay đổi số lượng sản phẩm).
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Người dùng sở hữu giỏ hàng (null nếu là khách vãng lai).</summary>
        public User? User { get; set; }

        /// <summary>Danh sách các mục (sản phẩm) trong giỏ hàng.</summary>
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    }
}
