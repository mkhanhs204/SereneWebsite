using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Biến thể sản phẩm (ProductVariant) - Quản lý các phiên bản cụ thể theo Size + Màu sắc.
    /// Đảm nhận: Mỗi sản phẩm có nhiều biến thể (ví dụ: Pijama lụa hồng size S, Pijama lụa hồng size M...).
    /// Quản lý tồn kho chính xác theo từng biến thể, hỗ trợ giá riêng cho size đặc biệt (XXL),
    /// và theo dõi mã SKU cho quản lý kho.
    /// Unique constraint: Mỗi tổ hợp (ProductId + Size + Color) chỉ được phép tồn tại 1 lần.
    /// </summary>
    public class ProductVariant : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của biến thể.
        /// </summary>
        [Key]
        public int VariantId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến sản phẩm gốc.
        /// Cascade delete: Xóa sản phẩm sẽ xóa luôn tất cả biến thể.
        /// </summary>
        [Required]
        public int ProductId { get; set; }

        /// <summary>
        /// Kích thước (Size) của biến thể.
        /// Ví dụ: "XS", "S", "M", "L", "XL", "XXL", "XXXL", hoặc "Freesize".
        /// Kết hợp với Color tạo thành unique key.
        /// </summary>
        [Required]
        [StringLength(10)]
        public string Size { get; set; } = null!;

        /// <summary>
        /// Màu sắc của biến thể.
        /// Ví dụ: "Hồng pastel", "Trắng ngà", "Xanh mint", "Đen".
        /// Kết hợp với Size tạo thành unique key.
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Color { get; set; } = null!;

        /// <summary>
        /// Số lượng tồn kho hiện tại của biến thể này.
        /// Được cập nhật khi có đơn hàng mới, nhập kho, hoặc điều chỉnh.
        /// Khi = 0, sản phẩm hiển thị "Hết hàng" cho size/màu này.
        /// Phạm vi: 0 - 100.000.
        /// </summary>
        [Required]
        [Range(0, 100_000)]
        public int StockQuantity { get; set; }

        /// <summary>
        /// Giá ghi đè cho biến thể cụ thể (tùy chọn).
        /// Null = sử dụng giá mặc định từ Product.Price.
        /// Ví dụ: Size XXL/XXXL có thể đắt hơn do dùng nhiều vải hơn.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? PriceOverride { get; set; }

        /// <summary>
        /// URL hình ảnh riêng cho biến thể (tùy chọn).
        /// Ví dụ: Ảnh sản phẩm màu "Hồng pastel" khác với ảnh màu "Xanh mint".
        /// Null = sử dụng ảnh chung của Product.
        /// </summary>
        [Url]
        public string? ImageUrl { get; set; }

        /// <summary>
        /// Mã quản lý kho (Stock Keeping Unit) - Mã duy nhất cho từng biến thể.
        /// Ví dụ: "PJ-SILK-PINK-M" (Pijama Lụa Hồng Size M).
        /// UNIQUE constraint (cho phép null). Dùng cho quản lý kho và đối soát.
        /// </summary>
        [StringLength(50)]
        public string? SKU { get; set; }

        /// <summary>
        /// Trạng thái hoạt động của biến thể.
        /// false = ẩn biến thể (ví dụ: ngừng sản xuất size XXXL nhưng vẫn giữ dữ liệu lịch sử).
        /// </summary>
        public bool IsActive { get; set; } = true;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Sản phẩm gốc chứa biến thể này.</summary>
        public Product Product { get; set; } = null!;

        /// <summary>Danh sách mục giỏ hàng chứa biến thể này.</summary>
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

        /// <summary>Danh sách chi tiết đơn hàng chứa biến thể này.</summary>
        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();

        public ICollection<InventoryLog> InventoryLogs { get; set; } = new List<InventoryLog>();

        public ICollection<ProductSizeMeasurement> SizeMeasurements { get; set; } = new List<ProductSizeMeasurement>();

        public ICollection<FitRecommendationResult> FitRecommendationResults { get; set; } = new List<FitRecommendationResult>();

        public ICollection<FittingRoomSession> FittingRoomSessions { get; set; } = new List<FittingRoomSession>();

        public ICollection<FitFeedback> FitFeedbacks { get; set; } = new List<FitFeedback>();
    }
}
