using System.Security.Claims;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SereneWebAPI.Controllers
{
    [Route("[controller]")]
    public class ThreeDAssetController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ThreeDAssetController> _logger;

        public ThreeDAssetController(
            AppDbContext context,
            IHttpClientFactory httpClientFactory,
            ILogger<ThreeDAssetController> logger)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpGet("ProductModel/{assetId:int}")]
        public async Task<IActionResult> ProductModel(int assetId)
        {
            var asset = await _context.Product3DAssets
                .Include(a => a.Product)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Product3DAssetId == assetId);

            if (asset == null ||
                asset.Status != ThreeDAssetStatus.Completed ||
                string.IsNullOrWhiteSpace(asset.ModelUrl) ||
                asset.Product.IsDeleted)
            {
                return NotFound();
            }

            return await ProxyModelAsync(asset.ModelUrl, $"product-3d-{asset.Product3DAssetId}.glb");
        }

        [Authorize(Policy = "CustomerOnly")]
        [HttpGet("TryOnModel/{assetId:int}")]
        public async Task<IActionResult> TryOnModel(int assetId)
        {
            var userId = GetUserId();
            var asset = await _context.TryOn3DAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.TryOn3DAssetId == assetId && a.UserId == userId);

            if (asset == null ||
                asset.Status != ThreeDAssetStatus.Completed ||
                string.IsNullOrWhiteSpace(asset.ModelUrl))
            {
                return NotFound();
            }

            return await ProxyModelAsync(asset.ModelUrl, $"tryon-3d-{asset.TryOn3DAssetId}.glb");
        }

        private async Task<IActionResult> ProxyModelAsync(string modelUrl, string downloadName)
        {
            if (modelUrl.StartsWith("/", StringComparison.Ordinal))
                return Redirect(modelUrl);

            if (!Uri.TryCreate(modelUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return BadRequest("Invalid model URL.");
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Could not proxy 3D model {ModelUrl}. Provider returned {StatusCode}.", modelUrl, response.StatusCode);
                    return StatusCode((int)response.StatusCode, "Could not fetch 3D model from provider.");
                }

                var bytes = await response.Content.ReadAsByteArrayAsync();
                Response.Headers.CacheControl = "private, max-age=300";
                return File(bytes, "model/gltf-binary", downloadName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not proxy 3D model {ModelUrl}.", modelUrl);
                return StatusCode(StatusCodes.Status502BadGateway, "Could not fetch 3D model from provider.");
            }
        }

        private int GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(value, out var userId))
                throw new InvalidOperationException("Authenticated user id is missing.");

            return userId;
        }
    }
}
