using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Kết quả thử đồ ảo (TryOnResult) - Lưu trữ kết quả từ tính năng AI Virtual Try-On.
    /// Đảm nhận: Cho phép khách hàng upload ảnh bản thân, hệ thống AI sẽ ghép ảnh sản phẩm lên
    /// để xem trước sản phẩm khi mặc. Đồng thời AI phân tích ảnh để gợi ý size phù hợp.
    /// Đây là tính năng premium giúp giảm tỷ lệ đổi trả và tăng tỷ lệ chốt đơn.
    /// </summary>
    public class TryOnResult : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của kết quả thử đồ.
        /// </summary>
        [Key]
        public int TryOnResultId { get; set; }

        /// <summary>
        /// Khóa ngoại - Người dùng thực hiện thử đồ ảo.
        /// Cascade delete: Xóa user sẽ xóa luôn lịch sử thử đồ.
        /// </summary>
        [Required]
        public int UserId { get; set; }

        /// <summary>
        /// Khóa ngoại - Sản phẩm được thử.
        /// Sản phẩm phải có TryOnImageUrl (ảnh flat-lay) để AI xử lý.
        /// </summary>
        [Required]
        public int ProductId { get; set; }

        /// <summary>
        /// URL ảnh người dùng đã upload (ảnh chân dung hoặc toàn thân).
        /// Ảnh này được gửi đến AI để ghép sản phẩm lên.
        /// Lưu trên cloud storage, không lưu local.
        /// </summary>
        [Required]
        [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "nvarchar(max)")]
        public string UserImageUrl { get; set; } = null!;

        /// <summary>
        /// URL ảnh kết quả sau khi AI xử lý (ảnh người dùng + sản phẩm đã ghép).
        /// Null nếu đang xử lý (Processing) hoặc xử lý thất bại (Failed).
        /// </summary>
        [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "nvarchar(max)")]
        public string? ResultImageUrl { get; set; }

        [StringLength(100)]
        public string? ExternalTaskId { get; set; }

        [StringLength(50)]
        public string Provider { get; set; } = "TryOnCloud";

        [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "nvarchar(max)")]
        public string? InputProductImageUrl { get; set; }

        [StringLength(50)]
        public string? SegmentationType { get; set; }

        public DateTime? CompletedAt { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "nvarchar(max)")]
        public string? ProviderRawResponse { get; set; }

        /// <summary>
        /// Size được AI gợi ý dựa trên phân tích hình ảnh cơ thể.
        /// Ví dụ: "M", "L". AI phát hiện kích thước cơ thể từ ảnh để gợi ý.
        /// Kết hợp với UserBodyMeasurement để tăng độ chính xác.
        /// </summary>
        [StringLength(10)]
        public string? RecommendedSize { get; set; }

        /// <summary>
        /// Điểm tin cậy của AI (0.0 - 1.0).
        /// 0.0 = không tự tin, 1.0 = rất tự tin.
        /// Ví dụ: ConfidenceScore = 0.92 → AI 92% tự tin về gợi ý size.
        /// Hiển thị cho khách: "AI tự tin 92% rằng size L phù hợp với bạn".
        /// </summary>
        public double? ConfidenceScore { get; set; }

        /// <summary>
        /// Trạng thái xử lý: Processing (đang xử lý), Completed (hoàn thành), Failed (thất bại).
        /// Processing: AI đang ghép ảnh (thường mất 5-15 giây).
        /// Completed: Kết quả sẵn sàng hiển thị.
        /// Failed: Có lỗi (ảnh không hợp lệ, AI service down).
        /// </summary>
        public TryOnStatus Status { get; set; } = TryOnStatus.Processing;

        /// <summary>
        /// ID nhiệm vụ từ nhà cung cấp AI bên thứ ba (ví dụ: Kling AI).
        /// Dùng để kiểm tra trạng thái (polling) sau khi đã gửi yêu cầu.
        /// </summary>
        /* 
        [StringLength(100)]
        public string? ExternalTaskId { get; set; }
        */

        /// <summary>
        /// Thông báo lỗi khi xử lý thất bại (Status = Failed).
        /// Ví dụ: "Không phát hiện được người trong ảnh", "Ảnh quá mờ".
        /// Giúp khách hàng biết lý do và thử lại với ảnh khác.
        /// </summary>
        [StringLength(500)]
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Thời gian AI xử lý (đơn vị: milliseconds).
        /// Dùng để theo dõi performance của AI service.
        /// Ví dụ: 8500 = 8.5 giây.
        /// </summary>
        public long? ProcessingTimeMs { get; set; }

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Người dùng thực hiện thử đồ ảo.</summary>
        public User User { get; set; } = null!;

        /// <summary>Sản phẩm được thử.</summary>
        public Product Product { get; set; } = null!;

        public ICollection<FitRecommendationResult> FitRecommendationResults { get; set; } = new List<FitRecommendationResult>();

        public ICollection<FittingRoomSession> FittingRoomSessions { get; set; } = new List<FittingRoomSession>();

        public ICollection<TryOn3DAsset> TryOn3DAssets { get; set; } = new List<TryOn3DAsset>();
    }
}
