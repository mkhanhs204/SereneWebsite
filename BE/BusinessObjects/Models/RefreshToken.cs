using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class RefreshToken : BaseEntity
    {
        [Key]
        public int RefreshTokenId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [StringLength(128)]
        public string TokenHash { get; set; } = null!;

        [Required]
        public DateTime ExpiresAt { get; set; }

        public DateTime? RevokedAt { get; set; }

        [StringLength(128)]
        public string? ReplacedByTokenHash { get; set; }

        [StringLength(45)]
        public string? CreatedByIp { get; set; }

        [StringLength(45)]
        public string? RevokedByIp { get; set; }

        public bool IsActive => RevokedAt == null && DateTime.UtcNow < ExpiresAt && !IsDeleted;

        public User User { get; set; } = null!;
    }
}
