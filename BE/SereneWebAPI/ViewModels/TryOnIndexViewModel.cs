using BusinessObjects.Models;

namespace SereneWebAPI.ViewModels
{
    public class TryOnIndexViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<TryOnResult> History { get; set; } = new();
    }
}
