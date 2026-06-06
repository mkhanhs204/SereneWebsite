using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminResetPasswordViewModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [MinLength(6)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
