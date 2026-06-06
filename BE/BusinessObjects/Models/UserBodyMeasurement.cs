using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Số đo cơ thể người dùng (UserBodyMeasurement) - Lưu trữ thông tin số đo cơ thể.
    /// Đảm nhận: Cung cấp dữ liệu cho hệ thống AI gợi ý size phù hợp, hỗ trợ tính năng
    /// Virtual Try-On, và giúp khách hàng chọn đúng size ngay lần đầu (giảm tỷ lệ đổi trả).
    /// Quan hệ 1-1 với User: Mỗi người dùng chỉ có một bộ số đo.
    /// </summary>
    public class UserBodyMeasurement
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của bản ghi số đo.
        /// </summary>
        [Key]
        public int MeasurementId { get; set; }

        /// <summary>
        /// Khóa ngoại - Liên kết đến người dùng sở hữu số đo này.
        /// UNIQUE constraint: Mỗi user chỉ có 1 bản ghi số đo.
        /// </summary>
        [Required]
        public int UserId { get; set; }

        /// <summary>
        /// Chiều cao (đơn vị: cm). Phạm vi hợp lệ: 50-250 cm.
        /// Dùng kết hợp với cân nặng để tính BMI và gợi ý size tổng thể.
        /// </summary>
        [Range(50, 250)]
        [Column(TypeName = "decimal(5,1)")]
        public decimal? Height { get; set; }

        /// <summary>
        /// Cân nặng (đơn vị: kg). Phạm vi hợp lệ: 20-300 kg.
        /// Dùng kết hợp với chiều cao để gợi ý size.
        /// </summary>
        [Range(20, 300)]
        [Column(TypeName = "decimal(5,1)")]
        public decimal? Weight { get; set; }

        /// <summary>
        /// Số đo vòng ngực (đơn vị: cm). Phạm vi hợp lệ: 50-200 cm.
        /// Quan trọng cho việc chọn size áo ngủ, đặc biệt với áo sát nách và váy ngủ.
        /// </summary>
        [Range(50, 200)]
        [Column(TypeName = "decimal(5,1)")]
        public decimal? Chest { get; set; }

        /// <summary>
        /// Số đo vòng eo (đơn vị: cm). Phạm vi hợp lệ: 40-200 cm.
        /// Quan trọng cho quần ngủ và bộ đồ ngủ có lưng thun.
        /// </summary>
        [Range(40, 200)]
        [Column(TypeName = "decimal(5,1)")]
        public decimal? Waist { get; set; }

        /// <summary>
        /// Số đo vòng hông/mông (đơn vị: cm). Phạm vi hợp lệ: 50-200 cm.
        /// Quan trọng cho quần ngủ và váy ngủ để đảm bảo thoải mái khi di chuyển.
        /// </summary>
        [Range(50, 200)]
        [Column(TypeName = "decimal(5,1)")]
        public decimal? Hip { get; set; }

        /// <summary>
        /// Giới tính - Ảnh hưởng đến bảng size được sử dụng khi gợi ý.
        /// Bảng size nam và nữ có thang đo khác nhau.
        /// </summary>
        public Gender? Gender { get; set; }

        /// <summary>
        /// Size được AI gợi ý dựa trên số đo cơ thể (ví dụ: "S", "M", "L", "XL").
        /// Được tính toán tự động khi người dùng cập nhật số đo.
        /// </summary>
        [StringLength(10)]
        public string? SuggestedSize { get; set; }

        /// <summary>
        /// Thời điểm người dùng cập nhật số đo lần cuối.
        /// Số đo cơ thể có thể thay đổi theo thời gian nên cần theo dõi.
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Người dùng sở hữu bộ số đo này.</summary>
        public User User { get; set; } = null!;
    }
}
