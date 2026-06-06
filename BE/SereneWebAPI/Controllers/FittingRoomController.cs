using System.Security.Claims;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using Services.Models;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    [Route("[controller]")]
    public class FittingRoomController : Controller
    {
        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/jpg",
            "image/png"
        };

        private readonly IProductService _productService;
        private readonly IFitAnalysisService _fitAnalysisService;
        private readonly IFittingRoomSessionService _fittingRoomSessionService;
        private readonly IFitFeedbackService _fitFeedbackService;
        private readonly IAiAdvisorService _aiAdvisorService;
        private readonly ITryOnService _tryOnService;
        private readonly ITryOn3DAssetService _tryOn3DAssetService;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FittingRoomController> _logger;

        public FittingRoomController(
            IProductService productService,
            IFitAnalysisService fitAnalysisService,
            IFittingRoomSessionService fittingRoomSessionService,
            IFitFeedbackService fitFeedbackService,
            IAiAdvisorService aiAdvisorService,
            ITryOnService tryOnService,
            ITryOn3DAssetService tryOn3DAssetService,
            IWebHostEnvironment environment,
            IConfiguration configuration,
            ILogger<FittingRoomController> logger)
        {
            _productService = productService;
            _fitAnalysisService = fitAnalysisService;
            _fittingRoomSessionService = fittingRoomSessionService;
            _fitFeedbackService = fitFeedbackService;
            _aiAdvisorService = aiAdvisorService;
            _tryOnService = tryOnService;
            _tryOn3DAssetService = tryOn3DAssetService;
            _environment = environment;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var productsResult = await _productService.GetProductsPageAsync(null, null, null, null, 1, 12);
            var historyResult = await _fittingRoomSessionService.GetHistoryAsync(GetUserId());

            return View(new FittingRoomIndexViewModel
            {
                Products = productsResult.Data?.Items ?? new(),
                Sessions = historyResult.Data ?? new(),
                HasRequiredBodyMeasurements = await _fittingRoomSessionService.HasRequiredBodyMeasurementsAsync(GetUserId())
            });
        }

        [HttpGet("Product/{id:int}")]
        public async Task<IActionResult> Product(int id, int? fitRecommendationResultId = null)
        {
            var productResult = await _productService.GetProductByIdAsync(id);
            if (!productResult.Success || productResult.Data == null)
                return NotFound();

            var userId = GetUserId();
            var hasMeasurements = await _fittingRoomSessionService.HasRequiredBodyMeasurementsAsync(userId);
            var sessionResult = hasMeasurements
                ? await _fittingRoomSessionService.EnsureStartedAsync(userId, id)
                : await _fittingRoomSessionService.MarkNeedBodyMeasurementAsync(userId, id);

            FitAnalysisResult? fitResult = null;
            if (fitRecommendationResultId.HasValue)
            {
                var loaded = await _fitAnalysisService.GetResultAsync(fitRecommendationResultId.Value, userId);
                if (loaded.Success && loaded.Data?.ProductId == id)
                {
                    fitResult = loaded.Data;
                    sessionResult = await _fittingRoomSessionService.RecordFitAnalyzedAsync(userId, id, fitResult.FitRecommendationResultId);
                }
            }
            else if (sessionResult.Data?.FitRecommendationResultId is int sessionFitResultId)
            {
                var loaded = await _fitAnalysisService.GetResultAsync(sessionFitResultId, userId);
                if (loaded.Success)
                    fitResult = loaded.Data;
            }

            return View(new FittingRoomProductViewModel
            {
                Product = productResult.Data,
                Session = sessionResult.Data,
                FitResult = fitResult,
                HasRequiredBodyMeasurements = hasMeasurements,
                DailyLimit = _configuration.GetValue<int?>("TryOn:DailyLimitPerUser") ?? 5
            });
        }

        [HttpPost("Analyze")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Analyze(int productId, PreferredFit? preferredFit)
        {
            var userId = GetUserId();
            var result = await _fitAnalysisService.AnalyzeAsync(userId, productId, preferredFit);
            if (!result.Success || result.Data == null)
            {
                TempData["ErrorMessage"] = result.Message;
                if (RequiresBodyMeasurementUpdate(result.Message))
                {
                    await _fittingRoomSessionService.MarkNeedBodyMeasurementAsync(userId, productId);
                    return RedirectToAction("BodyMeasurements", "Account");
                }

                return RedirectToAction(nameof(Product), new { id = productId });
            }

            var sessionResult = await _fittingRoomSessionService.RecordFitAnalyzedAsync(
                userId,
                productId,
                result.Data.FitRecommendationResultId);

            TempData["SuccessMessage"] = "Your fitting room recommendation is ready.";
            return sessionResult.Success && sessionResult.Data != null
                ? RedirectToAction(nameof(Session), new { id = sessionResult.Data.FittingRoomSessionId })
                : RedirectToAction(nameof(Product), new { id = productId, fitRecommendationResultId = result.Data.FitRecommendationResultId });
        }

        [HttpPost("StartTryOn")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("TryOnPolicy")]
        public async Task<IActionResult> StartTryOn(int productId, IFormFile? userImage, bool consent, int? fitRecommendationResultId = null)
        {
            if (userImage == null || userImage.Length == 0)
            {
                TempData["ErrorMessage"] = "Please upload a clear full-body photo.";
                return RedirectToAction(nameof(Product), new { id = productId, fitRecommendationResultId });
            }

            var validationError = await ValidateImageAsync(userImage);
            if (!string.IsNullOrWhiteSpace(validationError))
            {
                TempData["ErrorMessage"] = validationError;
                return RedirectToAction(nameof(Product), new { id = productId, fitRecommendationResultId });
            }

            if (!consent)
            {
                TempData["ErrorMessage"] = "Please confirm that you own this photo and consent to AI processing.";
                return RedirectToAction(nameof(Product), new { id = productId, fitRecommendationResultId });
            }

            var upload = await SaveUploadAsync(userImage);
            var command = new TryOnStartCommand
            {
                UserId = GetUserId(),
                ProductId = productId,
                UserImageUrl = upload.PublicUrl,
                UserImageDataUrl = upload.DataUrl,
                UserImageBytes = upload.Bytes,
                UserImageContentType = userImage.ContentType,
                UserImageFileName = userImage.FileName,
                HasConsent = consent,
                FitRecommendationResultId = fitRecommendationResultId
            };

            var result = await _tryOnService.StartAsync(command);
            if (!result.Success || result.Data == null)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Product), new { id = productId, fitRecommendationResultId });
            }

            var sessionResult = await _fittingRoomSessionService.RecordTryOnAsync(
                GetUserId(),
                productId,
                result.Data.TryOnResultId,
                fitRecommendationResultId);

            return sessionResult.Success && sessionResult.Data != null
                ? RedirectToAction(nameof(Session), new { id = sessionResult.Data.FittingRoomSessionId })
                : RedirectToAction("Result", "TryOn", new { id = result.Data.TryOnResultId });
        }

        [HttpGet("Session/{id:int}")]
        public async Task<IActionResult> Session(int id)
        {
            var userId = GetUserId();
            var sessionResult = await _fittingRoomSessionService.GetSessionAsync(userId, id);
            if (!sessionResult.Success || sessionResult.Data == null)
            {
                TempData["ErrorMessage"] = sessionResult.Message;
                return RedirectToAction(nameof(Index));
            }

            if (sessionResult.Data.TryOnResultId is int tryOnResultId &&
                sessionResult.Data.Status == FittingRoomSessionStatus.TryOnProcessing)
            {
                var refreshed = await _tryOnService.RefreshStatusAsync(tryOnResultId, userId);
                if (refreshed.Success && refreshed.Data != null)
                {
                    await _fittingRoomSessionService.RecordTryOnAsync(
                        userId,
                        refreshed.Data.ProductId,
                        refreshed.Data.TryOnResultId,
                        sessionResult.Data.FitRecommendationResultId);

                    sessionResult = await _fittingRoomSessionService.GetSessionAsync(userId, id);
                }
            }

            FitAnalysisResult? fitResult = null;
            if (sessionResult.Data?.FitRecommendationResultId is int fitRecommendationResultId)
            {
                var loaded = await _fitAnalysisService.GetResultAsync(fitRecommendationResultId, userId);
                if (loaded.Success)
                    fitResult = loaded.Data;
            }

            TryOn3DAsset? tryOn3DAsset = null;
            if (sessionResult.Data?.TryOnResultId is int completedTryOnResultId)
            {
                var latest3D = await _tryOn3DAssetService.GetLatestForTryOnAsync(userId, completedTryOnResultId);
                if (latest3D.Success)
                    tryOn3DAsset = latest3D.Data;
            }

            return View(new FittingRoomSessionViewModel
            {
                Session = sessionResult.Data!,
                FitResult = fitResult,
                ExistingFeedback = (await _fitFeedbackService.GetForSessionAsync(userId, id)).Data,
                AiAdvisorConversation = (await _aiAdvisorService.GetFittingRoomConversationAsync(userId, id)).Data,
                TryOn3DAsset = tryOn3DAsset,
                DailyLimit = _configuration.GetValue<int?>("TryOn:DailyLimitPerUser") ?? 5
            });
        }

        [HttpGet("Status/{id:int}")]
        public async Task<IActionResult> Status(int id)
        {
            var userId = GetUserId();
            var sessionResult = await _fittingRoomSessionService.GetSessionAsync(userId, id);
            if (!sessionResult.Success || sessionResult.Data == null)
                return Json(new { success = false, message = sessionResult.Message });

            if (sessionResult.Data.TryOnResultId is not int tryOnResultId)
                return Json(new { success = true, status = sessionResult.Data.Status.ToString(), redirectUrl = Url.Action(nameof(Session), new { id }) });

            var refreshed = await _tryOnService.RefreshStatusAsync(tryOnResultId, userId);
            if (refreshed.Success && refreshed.Data != null)
            {
                await _fittingRoomSessionService.RecordTryOnAsync(
                    userId,
                    refreshed.Data.ProductId,
                    refreshed.Data.TryOnResultId,
                    sessionResult.Data.FitRecommendationResultId);
            }

            var updated = await _fittingRoomSessionService.GetSessionAsync(userId, id);
            return Json(new
            {
                success = true,
                status = updated.Data?.Status.ToString() ?? sessionResult.Data.Status.ToString(),
                redirectUrl = Url.Action(nameof(Session), new { id })
            });
        }

        private int GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(value, out var userId))
                throw new InvalidOperationException("Authenticated user id is missing.");

            return userId;
        }

        private async Task<string?> ValidateImageAsync(IFormFile file)
        {
            var maxBytes = _configuration.GetValue<long?>("TryOn:MaxUploadBytes") ?? 5 * 1024 * 1024;
            if (file.Length > maxBytes)
                return $"Image is too large. Maximum upload size is {maxBytes / 1024 / 1024} MB.";

            if (!AllowedContentTypes.Contains(file.ContentType))
                return "Only JPG and PNG images are supported.";

            await using var stream = file.OpenReadStream();
            var dimensions = TryReadImageDimensions(stream);
            if (dimensions == null)
                return "Could not read image dimensions. Please upload a valid JPG or PNG file.";

            var minDimension = _configuration.GetValue<int?>("TryOn:MinImageDimension") ?? 512;
            if (dimensions.Value.Width < minDimension || dimensions.Value.Height < minDimension)
                return $"Image must be at least {minDimension}x{minDimension}px.";

            return null;
        }

        private async Task<UploadResult> SaveUploadAsync(IFormFile file)
        {
            var extension = file.ContentType.Equals("image/png", StringComparison.OrdinalIgnoreCase) ? ".png" : ".jpg";
            var dateFolder = DateTime.UtcNow.ToString("yyyyMMdd");
            var relativeFolder = Path.Combine("uploads", "tryon", dateFolder);
            var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var absoluteFolder = Path.Combine(webRoot, relativeFolder);
            Directory.CreateDirectory(absoluteFolder);

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var absolutePath = Path.Combine(absoluteFolder, fileName);

            await using var input = file.OpenReadStream();
            using var memory = new MemoryStream();
            await input.CopyToAsync(memory);
            var bytes = memory.ToArray();
            await System.IO.File.WriteAllBytesAsync(absolutePath, bytes);

            var publicUrl = "/" + Path.Combine(relativeFolder, fileName).Replace("\\", "/");
            var dataUrl = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";

            _logger.LogInformation("Saved fitting room try-on upload for user {UserId} at {PublicUrl}.", GetUserId(), publicUrl);
            return new UploadResult(publicUrl, dataUrl, bytes);
        }

        private static (int Width, int Height)? TryReadImageDimensions(Stream stream)
        {
            Span<byte> header = stackalloc byte[32];
            var read = stream.Read(header);
            stream.Position = 0;

            if (read >= 24 &&
                header[0] == 0x89 &&
                header[1] == 0x50 &&
                header[2] == 0x4E &&
                header[3] == 0x47)
            {
                var width = ReadBigEndianInt32(header.Slice(16, 4));
                var height = ReadBigEndianInt32(header.Slice(20, 4));
                return (width, height);
            }

            if (read >= 2 && header[0] == 0xFF && header[1] == 0xD8)
                return TryReadJpegDimensions(stream);

            return null;
        }

        private static (int Width, int Height)? TryReadJpegDimensions(Stream stream)
        {
            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            if (reader.ReadByte() != 0xFF || reader.ReadByte() != 0xD8)
                return null;

            while (stream.Position < stream.Length)
            {
                if (reader.ReadByte() != 0xFF)
                    continue;

                var marker = reader.ReadByte();
                while (marker == 0xFF)
                    marker = reader.ReadByte();

                var length = ReadBigEndianUInt16(reader.ReadBytes(2));
                if (length < 2)
                    return null;

                if (marker is >= 0xC0 and <= 0xC3 or >= 0xC5 and <= 0xC7 or >= 0xC9 and <= 0xCB or >= 0xCD and <= 0xCF)
                {
                    reader.ReadByte();
                    var height = ReadBigEndianUInt16(reader.ReadBytes(2));
                    var width = ReadBigEndianUInt16(reader.ReadBytes(2));
                    return (width, height);
                }

                stream.Seek(length - 2, SeekOrigin.Current);
            }

            return null;
        }

        private static bool RequiresBodyMeasurementUpdate(string message)
        {
            return message.Contains("body measurements", StringComparison.OrdinalIgnoreCase) ||
                   message.Contains("Chest, waist, and hip", StringComparison.OrdinalIgnoreCase);
        }

        private static int ReadBigEndianInt32(ReadOnlySpan<byte> bytes)
        {
            return (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3];
        }

        private static int ReadBigEndianUInt16(byte[] bytes)
        {
            return (bytes[0] << 8) | bytes[1];
        }

        private sealed record UploadResult(string PublicUrl, string DataUrl, byte[] Bytes);
    }
}
