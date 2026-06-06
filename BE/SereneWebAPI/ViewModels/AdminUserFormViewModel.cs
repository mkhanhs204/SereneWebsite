using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminUserFormViewModel
    {
        public int? UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [StringLength(15)]
        public string? Phone { get; set; }

        public UserRole Role { get; set; } = UserRole.Customer;

        public bool IsActive { get; set; } = true;

        [DataType(DataType.Password)]
        [MinLength(6)]
        public string? Password { get; set; }
    }
}
