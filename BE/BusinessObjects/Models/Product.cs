using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Sản phẩm (Product) - Trung tâm của hệ thống bán hàng, lưu trữ thông tin sản phẩm.
    /// Đảm nhận: Quản lý toàn bộ thông tin sản phẩm đồ ngủ bao gồm mô tả, giá, chất liệu,
    /// hướng dẫn bảo quản, kiểu dáng, họa tiết, độ dày, mùa phù hợp, và hình ảnh thử đồ ảo.
    /// Liên kết với: Category (phân loại), Material (chất liệu), Variants (biến thể size/màu),
    /// Images (hình ảnh), Reviews (đánh giá), Collections (bộ sưu tập).
    /// </summary>
    public class Product : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của sản phẩm.
        /// </summary>
        [Key]
        public int ProductId { get; set; }

        /// <summary>
        /// Tên sản phẩm hiển thị trên giao diện.
        /// Nên bao gồm loại + chất liệu + đặc điểm nổi bật.
        /// Ví dụ: "Bộ Pijama Lụa Satin Tay Dài Họa Tiết Hoa Nhí".
        /// </summary>
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = null!;

        /// <summary>
        /// Mô tả chi tiết sản phẩm (hỗ trợ HTML).
        /// Nên mô tả: cảm giác khi mặc, ưu điểm, tình huống sử dụng.
        /// Ví dụ: "Bộ pijama lụa satin cao cấp, mềm mại, mát lạnh trên da, phù hợp mùa hè."
        /// </summary>
        [StringLength(2000)]
        public string? Description { get; set; }

        /// <summary>
        /// Giá bán chính (giá gốc) của sản phẩm (đơn vị: VNĐ).
        /// Đây là giá mặc định, có thể bị override bởi PriceOverride trong ProductVariant.
        /// Phạm vi: 0 - 100.000.000 VNĐ.
        /// </summary>
        [Required]
        [Range(0, 100_000_000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        /// <summary>
        /// URL hình ảnh thumbnail (ảnh đại diện) của sản phẩm.
        /// Hiển thị trên danh sách sản phẩm, kết quả tìm kiếm, giỏ hàng.
        /// </summary>
        [Url]
        public string? ThumbnailUrl { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến danh mục chứa sản phẩm.
        /// Mỗi sản phẩm thuộc duy nhất 1 danh mục (nhưng có thể thuộc nhiều Collection).
        /// </summary>
        [Required]
        public int CategoryId { get; set; }

        /// <summary>
        /// Trạng thái sản phẩm: Active (đang bán), OutOfStock (hết hàng), Hidden (ẩn), Deleted (đã xóa).
        /// Quyết định sản phẩm có hiển thị trên website hay không.
        /// </summary>
        public ProductStatus Status { get; set; } = ProductStatus.Active;

        // ==========================================
        // SEO & MARKETING
        // ==========================================

        /// <summary>
        /// Thương hiệu sản phẩm (tùy chọn).
        /// Ví dụ: "Serene", "Serene Her", "Serene Luxury".
        /// </summary>
        [StringLength(200)]
        public string? Brand { get; set; }

        /// <summary>
        /// Chuỗi URL thân thiện SEO (slug), không dấu, viết thường, nối bằng gạch ngang.
        /// Ví dụ: "bo-pijama-lua-sat-tay-dai-hoa-nhi".
        /// UNIQUE constraint: Mỗi sản phẩm phải có slug duy nhất.
        /// </summary>
        [StringLength(300)]
        public string? Slug { get; set; }

        // ==========================================
        // SLEEPWEAR-SPECIFIC FIELDS (Trường chuyên biệt cho đồ ngủ)
        // ==========================================

        /// <summary>
        /// Tên chất liệu vải của sản phẩm (ví dụ: Lụa satin, Cotton, Linen).
        /// </summary>
        [StringLength(100)]
        public string? MaterialName { get; set; }
        
        /// <summary>
        /// Đánh dấu sản phẩm nổi bật để hiển thị trên trang chủ.
        /// </summary>
        public bool IsFeatured { get; set; }

        /// <summary>
        /// Hướng dẫn bảo quản sản phẩm.
        /// CỰC KỲ QUAN TRỌNG cho đồ ngủ (đặc biệt lụa, satin, voan dễ hỏng nếu giặt sai).
        /// Ví dụ: "Giặt tay nhẹ nhàng ở 30°C. Không vắt mạnh. Phơi nơi thoáng mát."
        /// </summary>
        [StringLength(1000)]
        public string? CareInstructions { get; set; }

        /// <summary>
        /// Kiểu dáng thiết kế của sản phẩm đồ ngủ.
        /// Ví dụ: "Tay dài - quần dài", "Tay ngắn - quần sooc", "Váy ngủ", "Áo choàng", "Croptop - quần đùi".
        /// Dùng cho bộ lọc sản phẩm theo kiểu dáng.
        /// </summary>
        [StringLength(100)]
        public string? Style { get; set; }

        /// <summary>
        /// Họa tiết/hoa văn trên sản phẩm.
        /// Ví dụ: "Trơn", "Hoa nhí", "Kẻ caro", "Hoạt hình", "Sọc ngang", "Chấm bi".
        /// Dùng cho bộ lọc và giúp khách hàng tìm đúng phong cách mong muốn.
        /// </summary>
        [StringLength(100)]
        public string? Pattern { get; set; }

        /// <summary>
        /// Độ dày/Độ ấm của vải trên thang điểm 1-5.
        /// 1 = Siêu mỏng (váy ngủ lụa, mùa hè nóng).
        /// 3 = Vừa phải (cotton, quanh năm).
        /// 5 = Rất dày (nỉ bông, mùa đông).
        /// Giúp khách hàng chọn đồ ngủ phù hợp với thời tiết/mùa.
        /// </summary>
        [Range(1, 5)]
        public int? Thickness { get; set; }

        /// <summary>
        /// Mùa phù hợp để mặc sản phẩm này.
        /// AllSeason (cả 4 mùa), Summer (hè), Winter (đông), SpringAutumn (xuân/thu).
        /// Dùng cho bộ lọc và gợi ý sản phẩm theo mùa.
        /// </summary>
        public Season? Season { get; set; }

        /// <summary>
        /// URL hình ảnh sản phẩm dành riêng cho tính năng AI Virtual Try-On.
        /// Phải là ảnh flat-lay (trải phẳng) hoặc ảnh trên mannequin, nền trắng/trong suốt.
        /// Hệ thống AI sẽ ghép ảnh này lên ảnh người dùng.
        /// </summary>
        [Url]
        public string? TryOnImageUrl { get; set; }

        public TryOnSegmentationType TryOnSegmentationType { get; set; } = TryOnSegmentationType.Auto;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Danh mục chứa sản phẩm này.</summary>
        public Category Category { get; set; } = null!;

        /// <summary>Danh sách biến thể (theo size + màu) của sản phẩm.</summary>
        public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();

        /// <summary>Danh sách hình ảnh chi tiết của sản phẩm (nhiều góc, cận cảnh vải).</summary>
        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

        /// <summary>Danh sách đánh giá từ khách hàng đã mua.</summary>
        public ICollection<Review> Reviews { get; set; } = new List<Review>();

        /// <summary>Danh sách kết quả thử đồ ảo liên quan đến sản phẩm này.</summary>
        public ICollection<TryOnResult> TryOnResults { get; set; } = new List<TryOnResult>();

        public ProductFitProfile? FitProfile { get; set; }

        public ICollection<ProductSizeMeasurement> SizeMeasurements { get; set; } = new List<ProductSizeMeasurement>();

        public ICollection<FitRecommendationResult> FitRecommendationResults { get; set; } = new List<FitRecommendationResult>();

        public ICollection<FittingRoomSession> FittingRoomSessions { get; set; } = new List<FittingRoomSession>();

        public ICollection<FitFeedback> FitFeedbacks { get; set; } = new List<FitFeedback>();

        public ICollection<AiAdvisorConversation> AiAdvisorConversations { get; set; } = new List<AiAdvisorConversation>();

        public ICollection<Product3DAsset> Product3DAssets { get; set; } = new List<Product3DAsset>();

        public ICollection<TryOn3DAsset> TryOn3DAssets { get; set; } = new List<TryOn3DAsset>();
    }
}
