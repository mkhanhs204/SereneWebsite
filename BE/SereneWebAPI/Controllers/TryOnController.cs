using System.Security.Claims;
using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Services.Interfaces;
using Services.Models;
using SereneWebAPI.ViewModels;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    [Route("[controller]")]
    public class TryOnController : Controller
    {
        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/jpg",
            "image/png"
        };

        private readonly IProductService _productService;
        private readonly ITryOnService _tryOnService;
        private readonly IFitAnalysisService _fitAnalysisService;
        private readonly IFittingRoomSessionService _fittingRoomSessionService;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TryOnController> _logger;

        public TryOnController(
            IProductService productService,
            ITryOnService tryOnService,
            IFitAnalysisService fitAnalysisService,
            IFittingRoomSessionService fittingRoomSessionService,
            IWebHostEnvironment environment,
            IConfiguration configuration,
            ILogger<TryOnController> logger)
        {
            _productService = productService;
            _tryOnService = tryOnService;
            _fitAnalysisService = fitAnalysisService;
            _fittingRoomSessionService = fittingRoomSessionService;
            _environment = environment;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var productsResult = await _productService.GetTryOnProductsAsync();
            var historyResult = await _tryOnService.GetHistoryAsync(GetUserId());

            return View(new TryOnIndexViewModel
            {
                Products = productsResult.Data ?? new(),
                History = historyResult.Data ?? new()
            });
        }

        [HttpGet("Product/{id:int}")]
        public async Task<IActionResult> Product(int id, int? fitRecommendationResultId = null)
        {
            var productResult = await _productService.GetProductByIdAsync(id);
            if (!productResult.Success || productResult.Data == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(productResult.Data.TryOnImageUrl))
            {
                TempData["ErrorMessage"] = "This product is not configured for virtual try-on.";
                return RedirectToAction("Details", "Product", new { id });
            }

            FitAnalysisResult? fitResult = null;
            if (fitRecommendationResultId.HasValue)
            {
                var result = await _fitAnalysisService.GetResultAsync(fitRecommendationResultId.Value, GetUserId());
                if (result.Success && result.Data?.ProductId == id)
                    fitResult = result.Data;
                else
                    fitRecommendationResultId = null;
            }

            return View(new TryOnProductViewModel
            {
                Product = productResult.Data,
                DailyLimit = _configuration.GetValue<int?>("TryOn:DailyLimitPerUser") ?? 5,
                FitRecommendationResultId = fitRecommendationResultId,
                FitResult = fitResult
            });
        }

        [HttpPost("Start")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("TryOnPolicy")]
        public async Task<IActionResult> Start(int productId, IFormFile? userImage, bool consent, int? fitRecommendationResultId = null)
        {
            if (userImage == null || userImage.Length == 0)
            {
                TempData["ErrorMessage"] = "Please upload a clear full-body photo.";
                return RedirectToAction(nameof(Product), new { id = productId });
            }

            var validationError = await ValidateImageAsync(userImage);
            if (!string.IsNullOrWhiteSpace(validationError))
            {
                TempData["ErrorMessage"] = validationError;
                return RedirectToAction(nameof(Product), new { id = productId });
            }

            if (!consent)
            {
                TempData["ErrorMessage"] = "Please confirm that you own this photo and consent to AI processing.";
                return RedirectToAction(nameof(Product), new { id = productId });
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
                return RedirectToAction(nameof(Product), new { id = productId });
            }

            await _fittingRoomSessionService.RecordTryOnAsync(
                GetUserId(),
                productId,
                result.Data.TryOnResultId,
                fitRecommendationResultId);

            return RedirectToAction(nameof(Result), new { id = result.Data.TryOnResultId });
        }

        [HttpGet("Status/{id:int}")]
        public async Task<IActionResult> Status(int id)
        {
            var result = await _tryOnService.RefreshStatusAsync(id, GetUserId());
            if (!result.Success || result.Data == null)
            {
                return Json(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Json(new
            {
                success = true,
                status = result.Data.Status.ToString(),
                resultImageUrl = result.Data.ResultImageUrl,
                errorMessage = result.Data.ErrorMessage,
                redirectUrl = Url.Action(nameof(Result), new { id = result.Data.TryOnResultId })
            });
        }

        [HttpGet("Result/{id:int}")]
        public async Task<IActionResult> Result(int id)
        {
            var refreshed = await _tryOnService.RefreshStatusAsync(id, GetUserId());
            if (!refreshed.Success)
            {
                var result = await _tryOnService.GetResultAsync(id, GetUserId());
                if (!result.Success || result.Data == null)
                    return NotFound();

                TempData["ErrorMessage"] = refreshed.Message;
                return View(result.Data);
            }

            if (refreshed.Data != null)
            {
                await _fittingRoomSessionService.RecordTryOnAsync(
                    GetUserId(),
                    refreshed.Data.ProductId,
                    refreshed.Data.TryOnResultId);
            }

            return View(refreshed.Data);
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
            var absoluteFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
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

            _logger.LogInformation("Saved try-on upload for user {UserId} at {PublicUrl}.", GetUserId(), publicUrl);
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
