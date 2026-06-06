using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SereneWebAPI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class SettingsController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public SettingsController(IConfiguration configuration, IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(new AdminSettingsViewModel
            {
                DefaultShippingFee = _configuration.GetValue<decimal>("Store:DefaultShippingFee"),
                EnableCod = _configuration.GetValue("Payments:COD", true),
                EnableVnPay = _configuration.GetValue<bool>("Payments:VNPay"),
                EnableMomo = _configuration.GetValue<bool>("Payments:Momo"),
                EnableBanking = _configuration.GetValue<bool>("Payments:Banking"),
                LightXApiBaseUrl = _configuration["ExternalApis:LightX:BaseUrl"],
                EmailSenderAddress = _configuration["Email:SenderAddress"],
                EmailSenderName = _configuration["Email:SenderName"]
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AdminSettingsViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var path = Path.Combine(_environment.ContentRootPath, "appsettings.json");
            var json = await System.IO.File.ReadAllTextAsync(path);
            var root = JsonNode.Parse(json)?.AsObject() ?? new JsonObject();

            SetValue(root, "Store", "DefaultShippingFee", model.DefaultShippingFee);
            SetValue(root, "Payments", "COD", model.EnableCod);
            SetValue(root, "Payments", "VNPay", model.EnableVnPay);
            SetValue(root, "Payments", "Momo", model.EnableMomo);
            SetValue(root, "Payments", "Banking", model.EnableBanking);
            SetNestedValue(root, new[] { "ExternalApis", "LightX" }, "BaseUrl", model.LightXApiBaseUrl);
            SetValue(root, "Email", "SenderAddress", model.EmailSenderAddress);
            SetValue(root, "Email", "SenderName", model.EmailSenderName);

            await System.IO.File.WriteAllTextAsync(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

            TempData["SuccessMessage"] = "Settings saved. Restart the app if a setting is cached by a service.";
            return RedirectToAction(nameof(Index));
        }

        private static void SetValue(JsonObject root, string section, string key, object? value)
        {
            if (root[section] is not JsonObject target)
            {
                target = new JsonObject();
                root[section] = target;
            }

            target[key] = JsonValue.Create(value);
        }

        private static void SetNestedValue(JsonObject root, string[] sections, string key, object? value)
        {
            JsonObject current = root;
            foreach (var section in sections)
            {
                if (current[section] is not JsonObject next)
                {
                    next = new JsonObject();
                    current[section] = next;
                }
                current = next;
            }

            current[key] = JsonValue.Create(value);
        }
    }
}
