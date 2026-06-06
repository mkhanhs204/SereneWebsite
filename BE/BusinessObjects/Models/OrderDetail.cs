using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Chi tiết đơn hàng (OrderDetail) - Mỗi dòng sản phẩm trong đơn hàng.
    /// Đảm nhận: Lưu snapshot thông tin sản phẩm tại thời điểm đặt hàng (tên, giá, size, màu),
    /// đảm bảo dữ liệu lịch sử không bị ảnh hưởng khi sản phẩm thay đổi giá hoặc bị xóa sau đó.
    /// Mối quan hệ: Order (1) → OrderDetail (N) → ProductVariant (N-1).
    /// </summary>
    public class OrderDetail
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của dòng chi tiết.
        /// </summary>
        [Key]
        public int OrderDetailId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến đơn hàng chứa dòng chi tiết này.
        /// Cascade delete: Xóa đơn hàng sẽ xóa luôn các chi tiết.
        /// </summary>
        [Required]
        public int OrderId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến biến thể sản phẩm đã mua (size + màu).
        /// Restrict delete: Không thể xóa biến thể khi còn tồn tại trong đơn hàng.
        /// </summary>
        [Required]
        public int VariantId { get; set; }

        /// <summary>
        /// Số lượng sản phẩm đã mua.
        /// Phạm vi: 1 - 100.
        /// </summary>
        [Required]
        [Range(1, 100)]
        public int Quantity { get; set; }

        /// <summary>
        /// Snapshot giá đơn vị tại thời điểm đặt hàng (đơn vị: VNĐ).
        /// QUAN TRỌNG: Giá này được "chốt" lúc đặt hàng, không thay đổi theo giá hiện tại của sản phẩm.
        /// Lấy từ ProductVariant.PriceOverride (nếu có) hoặc Product.Price.
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// Tổng tiền của dòng chi tiết này (đơn vị: VNĐ).
        /// = UnitPrice × Quantity.
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        // ==========================================
        // SNAPSHOT THÔNG TIN SẢN PHẨM (Historical Records)
        // Lưu lại để đảm bảo lịch sử đơn hàng vẫn đúng
        // ngay cả khi sản phẩm gốc bị thay đổi tên, xóa, v.v.
        // ==========================================

        /// <summary>
        /// Snapshot tên sản phẩm tại thời điểm mua.
        /// Ví dụ: "Bộ Pijama Lụa Satin Hồng". Không thay đổi nếu sản phẩm đổi tên sau đó.
        /// </summary>
        [Required]
        [StringLength(200)]
        public string ProductName { get; set; } = null!;

        /// <summary>
        /// Snapshot size đã chọn.
        /// Ví dụ: "M", "L", "XL".
        /// </summary>
        [StringLength(10)]
        public string? Size { get; set; }

        /// <summary>
        /// Snapshot màu sắc đã chọn.
        /// Ví dụ: "Hồng pastel", "Trắng ngà".
        /// </summary>
        [StringLength(50)]
        public string? Color { get; set; }

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Đơn hàng chứa dòng chi tiết này.</summary>
        public Order Order { get; set; } = null!;

        /// <summary>Biến thể sản phẩm đã mua.</summary>
        public ProductVariant Variant { get; set; } = null!;
    }
}
