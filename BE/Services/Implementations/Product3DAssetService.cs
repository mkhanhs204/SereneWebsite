using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class Product3DAssetService : IProduct3DAssetService
    {
        private readonly AppDbContext _context;
        private readonly IThreeDGenerationService _threeDGenerationService;
        private readonly ILogger<Product3DAssetService> _logger;

        public Product3DAssetService(
            AppDbContext context,
            IThreeDGenerationService threeDGenerationService,
            ILogger<Product3DAssetService> logger)
        {
            _context = context;
            _threeDGenerationService = threeDGenerationService;
            _logger = logger;
        }

        public async Task<ServiceResult<Product3DAsset>> GetLatestAsync(int productId)
        {
            var asset = await _context.Product3DAssets
                .Include(a => a.Product)
                .Where(a => a.ProductId == productId)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync();

            return asset == null
                ? ServiceResult<Product3DAsset>.Fail("No 3D product asset found.")
                : ServiceResult<Product3DAsset>.Ok(asset);
        }

        public async Task<ServiceResult<Product3DAsset>> GenerateAsync(int productId, bool regenerate = false)
        {
            var product = await _context.Products
                .Include(p => p.Images)
                .Include(p => p.Product3DAssets)
                .FirstOrDefaultAsync(p => p.ProductId == productId);

            if (product == null)
                return ServiceResult<Product3DAsset>.Fail("Product not found.");

            var existing = product.Product3DAssets
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefault(a => a.Status is ThreeDAssetStatus.Completed or ThreeDAssetStatus.Processing or ThreeDAssetStatus.Pending);

            if (existing != null && !regenerate)
                return ServiceResult<Product3DAsset>.Ok(existing, "Existing 3D product asset returned.");

            if (regenerate)
            {
                foreach (var oldAsset in product.Product3DAssets.Where(a => !a.IsDeleted))
                {
                    oldAsset.IsDeleted = true;
                    oldAsset.DeletedAt = DateTime.UtcNow;
                    oldAsset.UpdatedAt = DateTime.UtcNow;
                }
            }

            var sourceImageUrl = ResolveSourceImage(product);
            if (string.IsNullOrWhiteSpace(sourceImageUrl))
                return ServiceResult<Product3DAsset>.Fail("Product needs TryOnImageUrl, ThumbnailUrl, or a product image before generating 3D.");

            if (!IsPublicUrl(sourceImageUrl))
                return ServiceResult<Product3DAsset>.Fail("Product 3D generation requires a public http/https product image URL.");

            var asset = new Product3DAsset
            {
                ProductId = product.ProductId,
                SourceImageUrl = sourceImageUrl,
                Provider = "Tripo3D",
                Status = ThreeDAssetStatus.Processing,
                Format = "GLB",
                CreatedAt = DateTime.UtcNow
            };

            _context.Product3DAssets.Add(asset);
            await _context.SaveChangesAsync();

            var generation = await _threeDGenerationService.StartFromImageAsync(new ThreeDGenerationRequest
            {
                ImageUrl = sourceImageUrl,
                SourceType = ThreeDAssetSourceType.ProductImage.ToString(),
                Name = product.Name,
                OutputFormat = "glb"
            });

            ApplyGenerationResult(asset, generation);
            await _context.SaveChangesAsync();

            if (!generation.Success)
                _logger.LogWarning("Product 3D generation failed for product {ProductId}: {Message}", productId, generation.Message);

            return generation.Success
                ? ServiceResult<Product3DAsset>.Ok(asset, generation.Message)
                : ServiceResult<Product3DAsset>.Fail(generation.Message);
        }

        public async Task<ServiceResult<Product3DAsset>> RefreshStatusAsync(int product3DAssetId)
        {
            var asset = await _context.Product3DAssets
                .Include(a => a.Product)
                .FirstOrDefaultAsync(a => a.Product3DAssetId == product3DAssetId);

            if (asset == null)
                return ServiceResult<Product3DAsset>.Fail("3D product asset not found.");

            if (asset.Status == ThreeDAssetStatus.Completed || asset.Status == ThreeDAssetStatus.Failed)
                return ServiceResult<Product3DAsset>.Ok(asset);

            if (string.IsNullOrWhiteSpace(asset.ExternalTaskId))
                return ServiceResult<Product3DAsset>.Fail("3D product asset does not have an external task id.");

            var generation = await _threeDGenerationService.RefreshStatusAsync(asset.ExternalTaskId);
            ApplyGenerationResult(asset, generation);
            await _context.SaveChangesAsync();

            return generation.Success
                ? ServiceResult<Product3DAsset>.Ok(asset, generation.Message)
                : ServiceResult<Product3DAsset>.Fail(generation.Message);
        }

        private static void ApplyGenerationResult(Product3DAsset asset, ServiceResult<ThreeDGenerationResult> generation)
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

        private static string? ResolveSourceImage(Product product)
        {
            return FirstNonEmpty(
                product.TryOnImageUrl,
                product.ThumbnailUrl,
                product.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.DisplayOrder)
                    .FirstOrDefault()?.ImageUrl);
        }

        private static string? FirstNonEmpty(params string?[] values)
        {
            return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
        }

        private static bool IsPublicUrl(string? value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
