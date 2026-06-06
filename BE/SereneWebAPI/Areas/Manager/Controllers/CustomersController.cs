using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace SereneWebAPI.Areas.Manager.Controllers
{
    [Area("Manager")]
    [Authorize(Policy = "StaffOrAdmin")]
    public class CustomersController : Controller
    {
        private readonly IManagerCustomerService _managerCustomerService;

        public CustomersController(IManagerCustomerService managerCustomerService)
        {
            _managerCustomerService = managerCustomerService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, int page = 1)
        {
            const int pageSize = 20;
            ViewData["SearchTerm"] = searchTerm;

            var result = await _managerCustomerService.GetCustomersPageAsync(searchTerm, page, pageSize);
            return View(result.Data ?? new());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _managerCustomerService.GetCustomerDetailsAsync(id);
            if (!result.Success || result.Data == null)
                return NotFound();

            return View(result.Data);
        }
    }
}
