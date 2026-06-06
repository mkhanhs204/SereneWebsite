using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using Services.Models;

namespace SereneWebAPI.Areas.Manager.Controllers
{
    [Area("Manager")]
    [Authorize(Policy = "StaffOrAdmin")]
    public class DashboardController : Controller
    {
        private readonly IManagerDashboardService _managerDashboardService;

        public DashboardController(IManagerDashboardService managerDashboardService)
        {
            _managerDashboardService = managerDashboardService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var result = await _managerDashboardService.GetDashboardStatsAsync();
            return View(ToViewModel(result.Data ?? new ManagerDashboardStats()));
        }

        private static ManagerDashboardViewModel ToViewModel(ManagerDashboardStats stats)
        {
            return new ManagerDashboardViewModel
            {
                PendingOrderCount = stats.PendingOrderCount,
                ProcessingOrderCount = stats.ProcessingOrderCount,
                ShippingOrderCount = stats.ShippingOrderCount,
                LowStockVariantCount = stats.LowStockVariantCount,
                ActiveCouponCount = stats.ActiveCouponCount,
                CustomerCount = stats.CustomerCount,
                TodayRevenue = stats.TodayRevenue
            };
        }
    }
}
