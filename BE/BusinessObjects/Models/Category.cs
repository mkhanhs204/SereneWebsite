using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Danh mục sản phẩm (Category) - Phân loại sản phẩm theo cấu trúc phân cấp (cây).
    /// Đảm nhận: Tổ chức sản phẩm theo nhóm (ví dụ: Đồ ngủ Nam → Bộ Pijama → Pijama lụa),
    /// hỗ trợ điều hướng menu, bộ lọc sản phẩm, và SEO theo danh mục.
    /// Hỗ trợ self-referencing: một danh mục có thể có danh mục cha và nhiều danh mục con.
    /// </summary>
    public class Category : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của danh mục.
        /// </summary>
        [Key]
        public int CategoryId { get; set; }

        /// <summary>
        /// Tên danh mục hiển thị trên giao diện.
        /// Ví dụ: "Bộ Pijama", "Váy Ngủ", "Áo Choàng Tắm".
        /// </summary>
        [Required]
        [StringLength(100)]
        public string CategoryName { get; set; } = null!;

        /// <summary>
        /// Mô tả ngắn về danh mục (tùy chọn).
        /// Hiển thị trên trang danh mục, hỗ trợ SEO.
        /// </summary>
        [StringLength(500)]
        public string? Description { get; set; }

        /// <summary>
        /// URL hình ảnh đại diện cho danh mục (tùy chọn).
        /// Hiển thị trên trang chủ và menu danh mục.
        /// </summary>
        [Url]
        public string? ImageUrl { get; set; }

        /// <summary>
        /// Khóa ngoại tự tham chiếu (Self-referencing FK) - Liên kết đến danh mục cha.
        /// Null = danh mục gốc (root category), không có cha.
        /// Ví dụ: "Pijama Lụa" (con) → "Bộ Pijama" (cha) → "Thời Trang Nữ" (gốc).
        /// </summary>
        public int? ParentCategoryId { get; set; }

        /// <summary>Navigation property đến danh mục cha (nếu có).</summary>
        public Category? ParentCategory { get; set; }

        /// <summary>
        /// Trạng thái hiển thị danh mục.
        /// false = ẩn danh mục khỏi giao diện (nhưng không xóa dữ liệu).
        /// </summary>
        public bool IsActive { get; set; } = true;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Danh sách các danh mục con (sub-categories).</summary>
        public ICollection<Category> SubCategories { get; set; } = new List<Category>();

        /// <summary>Danh sách sản phẩm thuộc danh mục này.</summary>
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
