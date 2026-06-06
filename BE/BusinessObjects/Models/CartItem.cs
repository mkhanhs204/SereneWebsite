using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Mục giỏ hàng (CartItem) - Mỗi dòng sản phẩm trong giỏ hàng.
    /// Đảm nhận: Liên kết một biến thể sản phẩm (Variant) cụ thể với giỏ hàng,
    /// kèm số lượng và snapshot giá tại thời điểm thêm vào giỏ.
    /// Unique constraint: Mỗi biến thể chỉ xuất hiện 1 lần trong 1 giỏ hàng (tăng số lượng thay vì thêm dòng mới).
    /// </summary>
    public class CartItem
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của mục giỏ hàng.
        /// </summary>
        [Key]
        public int CartItemId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến giỏ hàng chứa mục này.
        /// Cascade delete: Xóa giỏ hàng sẽ xóa luôn tất cả mục bên trong.
        /// </summary>
        [Required]
        public int CartId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến biến thể sản phẩm cụ thể (size + màu).
        /// Restrict delete: Không thể xóa biến thể nếu còn tồn tại trong giỏ hàng.
        /// </summary>
        [Required]
        public int VariantId { get; set; }

        /// <summary>
        /// Số lượng sản phẩm của biến thể này trong giỏ hàng.
        /// Phạm vi: 1 - 100. Không được vượt quá StockQuantity của Variant.
        /// </summary>
        [Required]
        [Range(1, 100)]
        public int Quantity { get; set; }

        /// <summary>
        /// Snapshot giá đơn vị tại thời điểm thêm vào giỏ (đơn vị: VNĐ).
        /// Lưu giá tại thời điểm thêm để so sánh nếu giá thay đổi sau đó.
        /// Giá này có thể khác giá hiện tại của sản phẩm (do giảm giá, tăng giá).
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// Thời điểm mục này được thêm vào giỏ hàng.
        /// Dùng để sắp xếp hiển thị và phân tích hành vi mua sắm.
        /// </summary>
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Giỏ hàng chứa mục này.</summary>
        public Cart Cart { get; set; } = null!;

        /// <summary>Biến thể sản phẩm (size + màu) được thêm vào giỏ.</summary>
        public ProductVariant Variant { get; set; } = null!;
    }
}
