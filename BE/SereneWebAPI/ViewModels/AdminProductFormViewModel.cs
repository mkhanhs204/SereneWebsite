using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminProductFormViewModel
    {
        public int? ProductId { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Range(0, 100_000_000)]
        public decimal Price { get; set; }

        [Url]
        public string? ThumbnailUrl { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
        public int CategoryId { get; set; }

        public ProductStatus Status { get; set; } = ProductStatus.Active;

        [StringLength(200)]
        public string? Brand { get; set; }

        [StringLength(300)]
        public string? Slug { get; set; }

        [StringLength(100)]
        public string? MaterialName { get; set; }

        public bool IsFeatured { get; set; }

        [StringLength(1000)]
        public string? CareInstructions { get; set; }

        [StringLength(100)]
        public string? Style { get; set; }

        [StringLength(100)]
        public string? Pattern { get; set; }

        [Range(1, 5)]
        public int? Thickness { get; set; }

        public Season? Season { get; set; }

        [Url]
        public string? TryOnImageUrl { get; set; }

        public TryOnSegmentationType TryOnSegmentationType { get; set; } = TryOnSegmentationType.Auto;
    }
}
