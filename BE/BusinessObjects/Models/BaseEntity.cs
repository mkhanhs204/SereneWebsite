using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    /// <summary>
    /// Entity cơ sở (Base Entity) - Lớp trừu tượng chứa các trường dùng chung cho tất cả entity trong hệ thống.
    /// Cung cấp: theo dõi thời gian tạo/cập nhật (audit trail) và cơ chế xóa mềm (soft delete).
    /// Tất cả entity kế thừa lớp này sẽ tự động có các trường audit và soft delete.
    /// </summary>
    public abstract class BaseEntity
    {
        /// <summary>
        /// Thời điểm bản ghi được tạo (UTC).
        /// Được gán tự động khi insert thông qua SaveChanges override trong AppDbContext.
        /// </summary>
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Thời điểm bản ghi được cập nhật lần cuối (UTC).
        /// Null nếu chưa từng được cập nhật. Được gán tự động khi update thông qua SaveChanges.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Cờ xóa mềm (Soft Delete).
        /// Khi = true, bản ghi sẽ bị ẩn khỏi các truy vấn thông thường nhờ Global Query Filter,
        /// nhưng vẫn tồn tại trong database để phục vụ truy vết và khôi phục.
        /// </summary>
        public bool IsDeleted { get; set; } = false;

        /// <summary>
        /// Thời điểm bản ghi bị xóa mềm (UTC).
        /// Null nếu chưa bị xóa. Dùng để biết chính xác khi nào bản ghi bị xóa.
        /// </summary>
        public DateTime? DeletedAt { get; set; }
    }
}
