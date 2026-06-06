using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class PasswordResetToken : BaseEntity
    {
        [Key]
        public int PasswordResetTokenId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [StringLength(128)]
        public string TokenHash { get; set; } = null!;

        [Required]
        public DateTime ExpiresAt { get; set; }

        public DateTime? UsedAt { get; set; }

        public User User { get; set; } = null!;
    }
}
