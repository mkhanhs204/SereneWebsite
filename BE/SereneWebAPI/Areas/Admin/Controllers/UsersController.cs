using BusinessObjects.Enums;
using BusinessObjects.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using System.Security.Claims;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class UsersController : Controller
    {
        private readonly IAdminUserService _adminUserService;

        public UsersController(IAdminUserService adminUserService)
        {
            _adminUserService = adminUserService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(UserRole? role)
        {
            ViewData["Role"] = role;
            var result = await _adminUserService.GetUsersAsync(role);
            return View(result.Data ?? new List<User>());
        }

        [HttpGet]
        public IActionResult Create(UserRole role = UserRole.Customer)
        {
            return View(new AdminUserFormViewModel { Role = role, IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminUserFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "Password is required.");

            if (!ModelState.IsValid)
                return View(model);

            var result = await _adminUserService.CreateUserAsync(
                model.FullName,
                model.Email,
                model.Phone,
                model.Password!,
                model.Role,
                model.IsActive);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { role = model.Role });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await _adminUserService.GetUserAsync(id);
            if (!result.Success || result.Data == null)
                return NotFound();

            return View(ToFormModel(result.Data));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminUserFormViewModel model)
        {
            if (!model.UserId.HasValue)
                return BadRequest();

            ModelState.Remove(nameof(model.Password));

            if (!ModelState.IsValid)
                return View(model);

            var result = await _adminUserService.UpdateUserAsync(
                model.UserId.Value,
                GetCurrentUserId(),
                model.FullName,
                model.Email,
                model.Phone,
                model.Role,
                model.IsActive);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { role = model.Role });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var result = await _adminUserService.ToggleActiveAsync(id, GetCurrentUserId());
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { role = result.Data!.Role });
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(int id)
        {
            var result = await _adminUserService.GetUserAsync(id);
            if (!result.Success || result.Data == null)
                return NotFound();

            return View(ToResetPasswordModel(result.Data));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(AdminResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _adminUserService.ResetPasswordAsync(model.UserId, model.NewPassword);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id = model.UserId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeStaff(int id)
        {
            var result = await _adminUserService.RevokeStaffAsync(id);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { role = UserRole.Customer });
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }

        private static AdminUserFormViewModel ToFormModel(User user)
        {
            return new AdminUserFormViewModel
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Role = user.Role,
                IsActive = user.IsActive
            };
        }

        private static AdminResetPasswordViewModel ToResetPasswordModel(User user)
        {
            return new AdminResetPasswordViewModel
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email
            };
        }
    }
}
