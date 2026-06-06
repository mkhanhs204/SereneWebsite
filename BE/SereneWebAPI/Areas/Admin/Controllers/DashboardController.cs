using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class DashboardController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IProductService _productService;

        public DashboardController(IOrderService orderService, IProductService productService)
        {
            _orderService = orderService;
            _productService = productService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var orders = (await _orderService.GetAllOrdersAsync()).Data ?? new();
            var products = (await _productService.GetAllProductsAsync(null, null)).Data ?? new();

            var model = new AdminDashboardViewModel
            {
                ProductCount = products.Count,
                OrderCount = orders.Count,
                PendingOrderCount = orders.Count(o => o.Status == OrderStatus.Pending),
                Revenue = orders
                    .Where(o => o.Status is OrderStatus.Delivered or OrderStatus.Completed)
                    .Sum(o => o.TotalPrice)
            };

            return View(model);
        }
    }
}
