using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class ReviewFormViewModel
    {
        public int ProductId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; } = 5;

        [StringLength(1000)]
        public string? Comment { get; set; }

        [Url]
        public string? ImageUrl { get; set; }
    }
}
