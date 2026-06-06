using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Hình ảnh sản phẩm (ProductImage) - Lưu trữ nhiều hình ảnh cho mỗi sản phẩm.
    /// Đảm nhận: Hỗ trợ gallery hình ảnh đa góc (trước/sau/bên, cận cảnh vải, lifestyle),
    /// sắp xếp thứ tự hiển thị, và đánh dấu ảnh chính (primary).
    /// Đồ ngủ cần nhiều ảnh: ảnh mặc thực tế, ảnh cận chất liệu vải, ảnh phối cảnh phòng ngủ.
    /// </summary>
    public class ProductImage
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của hình ảnh.
        /// </summary>
        [Key]
        public int ProductImageId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến sản phẩm sở hữu hình ảnh này.
        /// Cascade delete: Xóa sản phẩm sẽ xóa luôn tất cả hình ảnh.
        /// </summary>
        [Required]
        public int ProductId { get; set; }

        /// <summary>
        /// URL đầy đủ đến file hình ảnh (lưu trên cloud storage).
        /// Nên dùng ảnh chất lượng cao (tối thiểu 800x800px) để hỗ trợ zoom.
        /// </summary>
        [Required]
        [Url]
        public string ImageUrl { get; set; } = null!;

        /// <summary>
        /// Văn bản thay thế (Alt Text) cho hình ảnh, phục vụ SEO và accessibility.
        /// Ví dụ: "Bộ pijama lụa satin màu hồng nhạt - Mặt trước".
        /// </summary>
        [StringLength(200)]
        public string? AltText { get; set; }

        /// <summary>
        /// Thứ tự hiển thị trong gallery (0 = đầu tiên).
        /// Ảnh có DisplayOrder nhỏ hơn sẽ hiển thị trước.
        /// </summary>
        public int DisplayOrder { get; set; } = 0;

        /// <summary>
        /// Đánh dấu đây là ảnh chính (primary image).
        /// Ảnh chính hiển thị ở vị trí nổi bật nhất trong gallery.
        /// Mỗi sản phẩm chỉ nên có 1 ảnh chính.
        /// </summary>
        public bool IsPrimary { get; set; } = false;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Sản phẩm sở hữu hình ảnh này.</summary>
        public Product Product { get; set; } = null!;
    }
}
