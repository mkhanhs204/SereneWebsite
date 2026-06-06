using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity Đánh giá sản phẩm (Review) - Lưu trữ nhận xét và xếp hạng từ khách hàng đã mua.
    /// Đảm nhận: Xây dựng social proof (bằng chứng xã hội) cho sản phẩm, giúp khách hàng mới
    /// ra quyết định mua hàng dựa trên trải nghiệm thực tế của người mua trước.
    /// Hỗ trợ: Hình ảnh review, admin reply, trạng thái kiểm duyệt, liên kết đến đơn hàng.
    /// Unique constraint: Mỗi user chỉ được đánh giá 1 lần cho mỗi sản phẩm.
    /// </summary>
    public class Review : BaseEntity
    {
        /// <summary>
        /// Khóa chính - Mã định danh duy nhất của đánh giá.
        /// </summary>
        [Key]
        public int ReviewId { get; set; }

        /// <summary>
        /// Khóa ngoại - Sản phẩm được đánh giá.
        /// Cascade delete: Xóa sản phẩm sẽ xóa luôn tất cả đánh giá của sản phẩm đó.
        /// </summary>
        [Required]
        public int ProductId { get; set; }

        /// <summary>
        /// Khóa ngoại - Người dùng viết đánh giá.
        /// Restrict delete: Không thể xóa user khi còn đánh giá.
        /// </summary>
        [Required]
        public int UserId { get; set; }

        /// <summary>
        /// Khóa ngoại - Đơn hàng liên kết (tùy chọn).
        /// Chứng minh người đánh giá đã thực sự mua sản phẩm.
        /// Hiển thị badge "Đã mua hàng" bên cạnh review.
        /// </summary>
        public int? OrderId { get; set; }

        /// <summary>
        /// Số sao đánh giá trên thang 1-5.
        /// 1★ = Rất tệ, 2★ = Tệ, 3★ = Bình thường, 4★ = Tốt, 5★ = Xuất sắc.
        /// Dùng để tính điểm trung bình và hiển thị sao trên giao diện.
        /// </summary>
        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }

        /// <summary>
        /// Nội dung nhận xét chi tiết (tùy chọn).
        /// Khách hàng chia sẻ trải nghiệm mặc, chất lượng vải, size có đúng không, v.v.
        /// </summary>
        [StringLength(1000)]
        public string? Comment { get; set; }

        /// <summary>
        /// URL hình ảnh review từ khách hàng (tùy chọn).
        /// Ảnh thực tế từ khách = social proof cực mạnh, tăng niềm tin cho người mua sau.
        /// </summary>
        [Url]
        public string? ImageUrl { get; set; }

        /// <summary>
        /// Trạng thái kiểm duyệt: Pending (chờ duyệt), Approved (đã duyệt), Rejected (bị từ chối).
        /// Admin phải duyệt trước khi review hiển thị công khai → tránh spam và nội dung xấu.
        /// </summary>
        public ReviewStatus Status { get; set; } = ReviewStatus.Pending;

        /// <summary>
        /// Phản hồi từ Admin/Staff cho đánh giá này (tùy chọn).
        /// Ví dụ: "Cảm ơn bạn! Rất vui vì bạn thích sản phẩm ❤️".
        /// Thể hiện sự chăm sóc khách hàng và chuyên nghiệp.
        /// </summary>
        [StringLength(1000)]
        public string? AdminReply { get; set; }

        /// <summary>
        /// Thời điểm Admin phản hồi đánh giá.
        /// </summary>
        public DateTime? RepliedAt { get; set; }

        // ==========================================
        // NAVIGATION PROPERTIES
        // ==========================================

        /// <summary>Sản phẩm được đánh giá.</summary>
        public Product Product { get; set; } = null!;

        /// <summary>Người dùng viết đánh giá.</summary>
        public User User { get; set; } = null!;

        /// <summary>Đơn hàng liên kết (chứng minh đã mua).</summary>
        public Order? Order { get; set; }
    }
}
