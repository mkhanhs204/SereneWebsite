using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Người dùng (User) - Quản lý toàn bộ thông tin tài khoản trong hệ thống.
    /// Đảm nhận: Xác thực đăng nhập (email/password, Google OAuth), phân quyền (Admin/Staff/Customer),
    /// và là trung tâm liên kết đến các nghiệp vụ: đặt hàng, giỏ hàng, đánh giá, wishlist, thông báo, v.v.
    /// </summary>
    public class User : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của người dùng.
        /// </summary>
        [Key]
        public int UserId { get; set; }

        /// <summary>
        /// Địa chỉ email - Dùng để đăng nhập và liên lạc.
        /// Phải là duy nhất trong hệ thống (UNIQUE constraint).
        /// </summary>
        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = null!;

        /// <summary>
        /// Mật khẩu đã được mã hóa (hashed password).
        /// Lưu dưới dạng SHA-256 hash, không bao giờ lưu plaintext.
        /// Tối thiểu 6 ký tự trước khi hash.
        /// </summary>
        [Required]
        [StringLength(255, MinimumLength = 6)]
        public string Password { get; set; } = null!;

        /// <summary>
        /// Họ và tên đầy đủ của người dùng.
        /// Hiển thị trên giao diện, đơn hàng, và các tương tác trong hệ thống.
        /// </summary>
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = null!;

        /// <summary>
        /// Số điện thoại liên hệ (tùy chọn).
        /// Dùng cho liên lạc đơn hàng, xác thực OTP (nếu có).
        /// </summary>
        [Phone]
        [StringLength(15)]
        public string? Phone { get; set; }

        /// <summary>
        /// Ngày sinh của người dùng (tùy chọn).
        /// Dùng cho marketing (chúc mừng sinh nhật, ưu đãi sinh nhật).
        /// </summary>
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Giới tính (tùy chọn).
        /// Dùng để gợi ý sản phẩm phù hợp (đồ ngủ nam/nữ) và cá nhân hóa trải nghiệm.
        /// </summary>
        public Gender? Gender { get; set; }

        /// <summary>
        /// URL ảnh đại diện người dùng (tùy chọn).
        /// Hiển thị trên trang profile và các comment/review.
        /// </summary>
        [Url]
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Vai trò trong hệ thống: Admin (quản trị), Staff (nhân viên), Customer (khách hàng).
        /// Quyết định quyền truy cập các chức năng quản trị.
        /// Mặc định: Customer.
        /// </summary>
        [Required]
        public UserRole Role { get; set; } = UserRole.Customer;

        /// <summary>
        /// Trạng thái hoạt động của tài khoản.
        /// false = tài khoản bị khóa/vô hiệu hóa bởi Admin, không thể đăng nhập.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Google Account ID - Dùng cho đăng nhập bằng Google OAuth.
        /// Null nếu người dùng đăng ký bằng email/password thông thường.
        /// UNIQUE constraint (cho phép null).
        /// </summary>
        [StringLength(200)]
        public string? GoogleId { get; set; }

        public bool IsEmailVerified { get; set; } = false;

        public DateTime? EmailVerifiedAt { get; set; }

        [Required]
        [StringLength(64)]
        public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

        public DateTime? LastLoginAt { get; set; }

        // ==========================================
        // NAVIGATION PROPERTIES (Quan hệ với các entity khác)
        // ==========================================

        /// <summary>Danh sách đơn hàng của người dùng.</summary>
        public ICollection<Order> Orders { get; set; } = new List<Order>();

        /// <summary>Danh sách giỏ hàng (hỗ trợ nhiều giỏ hàng nếu cần).</summary>
        public ICollection<Cart> Carts { get; set; } = new List<Cart>();

        /// <summary>Danh sách địa chỉ giao hàng đã lưu.</summary>
        public ICollection<Address> Addresses { get; set; } = new List<Address>();

        /// <summary>Danh sách đánh giá sản phẩm của người dùng.</summary>
        public ICollection<Review> Reviews { get; set; } = new List<Review>();

        /// <summary>Danh sách kết quả thử đồ ảo (AI Virtual Try-On).</summary>
        public ICollection<TryOnResult> TryOnResults { get; set; } = new List<TryOnResult>();

        /// <summary>Thông tin số đo cơ thể (quan hệ 1-1). Dùng cho gợi ý size tự động.</summary>
        public UserBodyMeasurement? BodyMeasurement { get; set; }

        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

        public ICollection<EmailVerificationToken> EmailVerificationTokens { get; set; } = new List<EmailVerificationToken>();

        public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();

        public ICollection<CouponUsage> CouponUsages { get; set; } = new List<CouponUsage>();

        public UserFitPreference? FitPreference { get; set; }

        public ICollection<FitRecommendationResult> FitRecommendationResults { get; set; } = new List<FitRecommendationResult>();

        public ICollection<FittingRoomSession> FittingRoomSessions { get; set; } = new List<FittingRoomSession>();

        public ICollection<FitFeedback> FitFeedbacks { get; set; } = new List<FitFeedback>();

        public ICollection<AiAdvisorConversation> AiAdvisorConversations { get; set; } = new List<AiAdvisorConversation>();

        public ICollection<TryOn3DAsset> TryOn3DAssets { get; set; } = new List<TryOn3DAsset>();
    }
}
