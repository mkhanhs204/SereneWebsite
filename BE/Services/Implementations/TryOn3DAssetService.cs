using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class TryOn3DAssetService : ITryOn3DAssetService
    {
        private readonly AppDbContext _context;
        private readonly IThreeDGenerationService _threeDGenerationService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TryOn3DAssetService> _logger;

        public TryOn3DAssetService(
            AppDbContext context,
            IThreeDGenerationService threeDGenerationService,
            IConfiguration configuration,
            ILogger<TryOn3DAssetService> logger)
        {
            _context = context;
            _threeDGenerationService = threeDGenerationService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ServiceResult<TryOn3DAsset>> GetLatestForTryOnAsync(int userId, int tryOnResultId)
        {
            var asset = await _context.TryOn3DAssets
                .Include(a => a.Product)
                .Include(a => a.TryOnResult)
                .Where(a => a.UserId == userId && a.TryOnResultId == tryOnResultId)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync();

            return asset == null
                ? ServiceResult<TryOn3DAsset>.Fail("No 3D try-on asset found.")
                : ServiceResult<TryOn3DAsset>.Ok(asset);
        }

        public async Task<ServiceResult<TryOn3DAsset>> GenerateAsync(int userId, int tryOnResultId, bool regenerate = false)
        {
            var tryOnResult = await _context.TryOnResults
                .Include(r => r.Product)
                .Include(r => r.TryOn3DAssets)
                .FirstOrDefaultAsync(r => r.TryOnResultId == tryOnResultId && r.UserId == userId);

            if (tryOnResult == null)
                return ServiceResult<TryOn3DAsset>.Fail("Try-on result not found.");

            if (tryOnResult.Status != TryOnStatus.Completed)
                return ServiceResult<TryOn3DAsset>.Fail("Only completed try-on results can generate a 360 preview.");

            if (string.IsNullOrWhiteSpace(tryOnResult.ResultImageUrl))
                return ServiceResult<TryOn3DAsset>.Fail("Try-on result does not have a result image URL.");

            if (!IsPublicUrl(tryOnResult.ResultImageUrl))
                return ServiceResult<TryOn3DAsset>.Fail("3D try-on generation requires a public http/https try-on result image URL.");

            var existing = tryOnResult.TryOn3DAssets
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefault(a => a.Status is ThreeDAssetStatus.Completed or ThreeDAssetStatus.Processing or ThreeDAssetStatus.Pending);

            if (existing != null && !regenerate)
                return ServiceResult<TryOn3DAsset>.Ok(existing, "Existing 3D try-on asset returned.");

            if (regenerate)
            {
                foreach (var oldAsset in tryOnResult.TryOn3DAssets.Where(a => !a.IsDeleted))
                {
                    oldAsset.IsDeleted = true;
                    oldAsset.DeletedAt = DateTime.UtcNow;
                    oldAsset.UpdatedAt = DateTime.UtcNow;
                }
            }

            var dailyLimit = int.TryParse(_configuration["ThreeD:DailyLimitPerUser"], out var configuredDailyLimit)
                ? configuredDailyLimit
                : 3;
            var today = DateTime.UtcNow.Date;
            var generatedToday = await _context.TryOn3DAssets
                .CountAsync(a => a.UserId == userId && a.CreatedAt >= today);

            if (!regenerate && generatedToday >= dailyLimit)
                return ServiceResult<TryOn3DAsset>.Fail($"You have reached today's 3D preview limit ({dailyLimit}).");

            var asset = new TryOn3DAsset
            {
                TryOnResultId = tryOnResult.TryOnResultId,
                UserId = userId,
                ProductId = tryOnResult.ProductId,
                SourceTryOnImageUrl = tryOnResult.ResultImageUrl,
                Provider = "Tripo3D",
                Status = ThreeDAssetStatus.Processing,
                Format = "GLB",
                CreatedAt = DateTime.UtcNow
            };

            _context.TryOn3DAssets.Add(asset);
            await _context.SaveChangesAsync();

            var generation = await _threeDGenerationService.StartFromImageAsync(new ThreeDGenerationRequest
            {
                ImageUrl = tryOnResult.ResultImageUrl,
                SourceType = ThreeDAssetSourceType.TryOnResultImage.ToString(),
                Name = $"{tryOnResult.Product.Name} try-on",
                OutputFormat = "glb"
            });

            ApplyGenerationResult(asset, generation);
            await _context.SaveChangesAsync();

            if (!generation.Success)
                _logger.LogWarning("Try-on 3D generation failed for try-on result {TryOnResultId}: {Message}", tryOnResultId, generation.Message);

            return generation.Success
                ? ServiceResult<TryOn3DAsset>.Ok(asset, generation.Message)
                : ServiceResult<TryOn3DAsset>.Fail(generation.Message);
        }

        public async Task<ServiceResult<TryOn3DAsset>> RefreshStatusAsync(int userId, int tryOn3DAssetId)
        {
            var asset = await _context.TryOn3DAssets
                .Include(a => a.Product)
                .Include(a => a.TryOnResult)
                .FirstOrDefaultAsync(a => a.TryOn3DAssetId == tryOn3DAssetId && a.UserId == userId);

            if (asset == null)
                return ServiceResult<TryOn3DAsset>.Fail("3D try-on asset not found.");

            if (asset.Status == ThreeDAssetStatus.Completed || asset.Status == ThreeDAssetStatus.Failed)
                return ServiceResult<TryOn3DAsset>.Ok(asset);

            if (string.IsNullOrWhiteSpace(asset.ExternalTaskId))
                return ServiceResult<TryOn3DAsset>.Fail("3D try-on asset does not have an external task id.");

            var generation = await _threeDGenerationService.RefreshStatusAsync(asset.ExternalTaskId);
            ApplyGenerationResult(asset, generation);
            await _context.SaveChangesAsync();

            return generation.Success
                ? ServiceResult<TryOn3DAsset>.Ok(asset, generation.Message)
                : ServiceResult<TryOn3DAsset>.Fail(generation.Message);
        }

        private static void ApplyGenerationResult(TryOn3DAsset asset, ServiceResult<ThreeDGenerationResult> generation)
        {
            asset.UpdatedAt = DateTime.UtcNow;

            if (!generation.Success || generation.Data == null)
            {
                asset.Status = ThreeDAssetStatus.Failed;
                asset.ErrorMessage = generation.Message;
                return;
            }

            asset.Provider = generation.Data.Provider;
            asset.ExternalTaskId = generation.Data.ExternalTaskId ?? asset.ExternalTaskId;
            asset.ModelUrl = generation.Data.ModelUrl ?? asset.ModelUrl;
            asset.PreviewImageUrl = generation.Data.PreviewImageUrl ?? asset.PreviewImageUrl;
            asset.Format = generation.Data.Format;
            asset.Status = generation.Data.Status;
            asset.ErrorMessage = generation.Data.ErrorMessage;
            asset.ProviderRawResponse = generation.Data.RawResponse;
            asset.CompletedAt = generation.Data.CompletedAt ?? asset.CompletedAt;
        }

        private static bool IsPublicUrl(string? value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
