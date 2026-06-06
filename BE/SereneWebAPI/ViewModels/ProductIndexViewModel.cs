using BusinessObjects.Models;
using BusinessObjects.Common;

namespace SereneWebAPI.ViewModels
{
    public class ProductIndexViewModel
    {
        public List<Product> Products { get; set; } = new();
        public PagedResult<Product> PagedProducts { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public int? CategoryId { get; set; }
        public string? SearchTerm { get; set; }
        public bool? IsFeatured { get; set; }
        public string? SortBy { get; set; }
    }
}
