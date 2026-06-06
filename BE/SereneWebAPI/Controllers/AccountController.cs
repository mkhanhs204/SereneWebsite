using BusinessObjects.Models;
using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using Services.Models;
using System.Security.Claims;

namespace SereneWebAPI.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IEmailService _emailService;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private const string ExternalCookieScheme = "SereneExternal";

        public AccountController(IAuthService authService, IEmailService emailService, IWebHostEnvironment environment, IConfiguration configuration)
        {
            _authService = authService;
            _emailService = emailService;
            _environment = environment;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            var email = Request.Cookies["RememberEmail"];
            return View(new LoginViewModel 
            { 
                ReturnUrl = returnUrl,
                Email = email,
                RememberMe = !string.IsNullOrEmpty(email)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.LoginAsync(model.Email, model.Password);
            if (!result.Success || result.Data == null)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            await SignInUserAsync(result.Data, model.RememberMe);

            // Save email to cookie if RememberMe is checked
            if (model.RememberMe)
            {
                Response.Cookies.Append("RememberEmail", model.Email, new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddDays(30),
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict
                });
            }
            else
            {
                Response.Cookies.Delete("RememberEmail");
            }

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            return result.Data.Role switch
            {
                UserRole.Admin => RedirectToAction("Index", "Dashboard", new { area = "Admin" }),
                UserRole.Staff => RedirectToAction("Index", "Dashboard", new { area = "Manager" }),
                _ => RedirectToAction("Index", "Home")
            };
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("LoginPolicy")]
        public IActionResult GoogleLogin(string? returnUrl = null)
        {
            if (!IsGoogleLoginConfigured())
            {
                TempData["ErrorMessage"] = "Google login is not configured.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            var redirectUrl = Url.Action(nameof(GoogleCallback), "Account", new { returnUrl });
            var properties = new AuthenticationProperties
            {
                RedirectUri = redirectUrl
            };

            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet]
        public async Task<IActionResult> GoogleCallback(string? returnUrl = null)
        {
            var externalResult = await HttpContext.AuthenticateAsync(ExternalCookieScheme);
            if (!externalResult.Succeeded || externalResult.Principal == null)
            {
                TempData["ErrorMessage"] = "Google login failed. Please try again.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            var googleId = externalResult.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
            var email = externalResult.Principal.FindFirstValue(ClaimTypes.Email);
            var fullName = externalResult.Principal.FindFirstValue(ClaimTypes.Name);
            var avatarUrl = externalResult.Principal.FindFirstValue("urn:google:picture");

            await HttpContext.SignOutAsync(ExternalCookieScheme);

            if (string.IsNullOrWhiteSpace(googleId) || string.IsNullOrWhiteSpace(email))
            {
                TempData["ErrorMessage"] = "Google did not return enough account information.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            var result = await _authService.LoginWithGoogleAsync(googleId, email, fullName ?? email, avatarUrl);
            if (!result.Success || result.Data == null)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            await SignInUserAsync(result.Data, rememberMe: true);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return result.Data.Role switch
            {
                UserRole.Admin => RedirectToAction("Index", "Dashboard", new { area = "Admin" }),
                UserRole.Staff => RedirectToAction("Index", "Dashboard", new { area = "Manager" }),
                _ => RedirectToAction("Index", "Home")
            };
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("EmailPolicy")]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new User
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                Phone = model.Phone?.Trim()
            };

            var result = await _authService.RegisterAsync(
                user,
                model.Password,
                model.ConfirmPassword,
                model.Province,
                model.District,
                model.Ward,
                model.Address);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            var verificationUrl = Url.Action(
                nameof(VerifyEmail),
                "Account",
                new { token = result.Message },
                Request.Scheme);

            if (!string.IsNullOrWhiteSpace(verificationUrl) && result.Data != null)
            {
                var emailResult = await _emailService.SendEmailVerificationAsync(
                    result.Data.Email,
                    result.Data.FullName,
                    verificationUrl);

                HandleEmailDeliveryResult(emailResult, verificationUrl);
            }

            TempData["SuccessMessage"] = "Account created. Please check your email to verify your account before signing in.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public async Task<IActionResult> VerifyEmail(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                TempData["ErrorMessage"] = "Verification token is missing.";
                return RedirectToAction(nameof(Login));
            }

            var result = await _authService.VerifyEmailAsync(token);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;

            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("EmailPolicy")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.ForgotPasswordAsync(model.Email);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(result.Data))
            {
                var resetUrl = Url.Action(
                    nameof(ResetPassword),
                    "Account",
                    new { token = result.Data },
                    Request.Scheme);

                if (!string.IsNullOrWhiteSpace(resetUrl))
                {
                    var emailResult = await _emailService.SendPasswordResetAsync(
                        model.Email.Trim(),
                        model.Email.Trim(),
                        resetUrl);

                    HandleEmailDeliveryResult(emailResult, resetUrl);
                }
            }

            TempData["SuccessMessage"] = "If the email exists, password reset instructions were sent. Please check your email.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ResendVerification()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("EmailPolicy")]
        public async Task<IActionResult> ResendVerification(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.ResendVerificationEmailAsync(model.Email);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(result.Data))
            {
                var verificationUrl = Url.Action(
                    nameof(VerifyEmail),
                    "Account",
                    new { token = result.Data },
                    Request.Scheme);

                if (!string.IsNullOrWhiteSpace(verificationUrl))
                {
                    var emailResult = await _emailService.SendEmailVerificationAsync(
                        model.Email.Trim(),
                        model.Email.Trim(),
                        verificationUrl);

                    HandleEmailDeliveryResult(emailResult, verificationUrl);
                }
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ResetPassword(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                TempData["ErrorMessage"] = "Password reset token is missing.";
                return RedirectToAction(nameof(Login));
            }

            return View(new ResetPasswordViewModel { Token = token });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.ResetPasswordAsync(model.Token, model.NewPassword, model.ConfirmPassword);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                await _authService.LogoutAsync(userId);

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Challenge();

            var result = await _authService.GetProfileAsync(userId);
            if (!result.Success || result.Data == null)
                return NotFound();

            return View(BuildProfileViewModel(result.Data));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> BodyMeasurements()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Challenge();

            var result = await _authService.GetProfileAsync(userId);
            if (!result.Success || result.Data == null)
                return NotFound();

            return View(BuildProfileViewModel(result.Data));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBodyMeasurements([Bind(Prefix = "BodyMeasurement")] UserBodyMeasurementViewModel model)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Challenge();

            if (!ModelState.IsValid)
            {
                var profileResult = await _authService.GetProfileAsync(userId);
                if (!profileResult.Success || profileResult.Data == null)
                    return NotFound();

                var profile = BuildProfileViewModel(profileResult.Data);
                profile.BodyMeasurement = model;
                return View("BodyMeasurements", profile);
            }

            var result = await _authService.UpdateProfileFitAsync(userId, new ProfileFitUpdateModel
            {
                Height = model.Height,
                Weight = model.Weight,
                Chest = model.Chest,
                Waist = model.Waist,
                Hip = model.Hip,
                Gender = model.Gender,
                PreferredFit = model.PreferredFit,
                LikesOversize = model.LikesOversize,
                AvoidTightChest = model.AvoidTightChest,
                AvoidTightWaist = model.AvoidTightWaist,
                AvoidTightHip = model.AvoidTightHip,
                SensitiveSkin = model.SensitiveSkin,
                PreferredMaterials = model.PreferredMaterials,
                DislikedMaterials = model.DislikedMaterials
            });

            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(BodyMeasurements));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private async Task SignInUserAsync(User user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.ToString()),
                new("SecurityStamp", user.SecurityStamp)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = rememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(rememberMe ? 30 : 7)
                });
        }

        private void HandleEmailDeliveryResult(BusinessObjects.Common.ServiceResult<bool> emailResult, string fallbackUrl)
        {
            if (emailResult.Success)
                return;

            if (_environment.IsDevelopment())
            {
                TempData["DevLink"] = fallbackUrl;
                TempData["ErrorMessage"] = "Email service is not configured or failed. Development link is shown for local testing.";
                return;
            }

            TempData["ErrorMessage"] = "We could not send the email right now. Please try resending the email in a few minutes.";
        }

        private bool IsGoogleLoginConfigured()
        {
            return !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"]) &&
                   !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientSecret"]);
        }

        private static ProfileViewModel BuildProfileViewModel(User user)
        {
            return new ProfileViewModel
            {
                User = user,
                BodyMeasurement = new UserBodyMeasurementViewModel
                {
                    Height = user.BodyMeasurement?.Height,
                    Weight = user.BodyMeasurement?.Weight,
                    Chest = user.BodyMeasurement?.Chest,
                    Waist = user.BodyMeasurement?.Waist,
                    Hip = user.BodyMeasurement?.Hip,
                    Gender = user.BodyMeasurement?.Gender ?? user.Gender,
                    PreferredFit = user.FitPreference?.PreferredFit ?? PreferredFit.Relaxed,
                    LikesOversize = user.FitPreference?.LikesOversize ?? false,
                    AvoidTightChest = user.FitPreference?.AvoidTightChest ?? false,
                    AvoidTightWaist = user.FitPreference?.AvoidTightWaist ?? true,
                    AvoidTightHip = user.FitPreference?.AvoidTightHip ?? true,
                    SensitiveSkin = user.FitPreference?.SensitiveSkin ?? false,
                    PreferredMaterials = user.FitPreference?.PreferredMaterials,
                    DislikedMaterials = user.FitPreference?.DislikedMaterials
                }
            };
        }
    }
}
