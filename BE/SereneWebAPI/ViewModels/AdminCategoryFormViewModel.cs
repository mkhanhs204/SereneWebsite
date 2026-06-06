using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminCategoryFormViewModel
    {
        public int? CategoryId { get; set; }

        [Required]
        [StringLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Url]
        public string? ImageUrl { get; set; }

        public int? ParentCategoryId { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
