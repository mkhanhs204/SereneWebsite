using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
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
    public class TryOnCloudTryOnService : ITryOnService
    {
        private const string ProviderName = "TryOnCloud";
        private readonly AppDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TryOnCloudTryOnService> _logger;

        public TryOnCloudTryOnService(
            AppDbContext context,
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<TryOnCloudTryOnService> logger)
        {
            _context = context;
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ServiceResult<TryOnResult>> StartAsync(TryOnStartCommand command)
        {
            if (!command.HasConsent)
                return ServiceResult<TryOnResult>.Fail("Please confirm consent before using virtual try-on.");

            if (command.UserImageBytes.Length == 0)
                return ServiceResult<TryOnResult>.Fail("A valid person image is required.");

            var apiKey = _configuration["ExternalApis:TryOnCloud:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return ServiceResult<TryOnResult>.Fail("TryOnCloud API key is not configured. Set ExternalApis:TryOnCloud:ApiKey in User Secrets or environment variables.");

            var dailyLimit = GetConfigInt("TryOn:DailyLimitPerUser", 5);
            var todayUtc = DateTime.UtcNow.Date;
            var todayCount = await _context.TryOnResults
                .CountAsync(t => t.UserId == command.UserId && t.CreatedAt >= todayUtc);

            if (todayCount >= dailyLimit)
                return ServiceResult<TryOnResult>.Fail($"You have reached today's virtual try-on limit ({dailyLimit}).");

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == command.ProductId && !p.IsDeleted && p.Status == ProductStatus.Active);

            if (product == null)
                return ServiceResult<TryOnResult>.Fail("Product not found.");

            if (string.IsNullOrWhiteSpace(product.TryOnImageUrl))
                return ServiceResult<TryOnResult>.Fail("This product is not configured for virtual try-on.");

            if (!IsPublicUrl(product.TryOnImageUrl))
                return ServiceResult<TryOnResult>.Fail("Product try-on image must be a public URL from a domain registered in TryOnCloud.");

            FitRecommendationResult? linkedRecommendation = null;
            if (command.FitRecommendationResultId.HasValue)
            {
                linkedRecommendation = await _context.FitRecommendationResults
                    .FirstOrDefaultAsync(r =>
                        r.FitRecommendationResultId == command.FitRecommendationResultId.Value &&
                        r.UserId == command.UserId &&
                        r.ProductId == product.ProductId);

                if (linkedRecommendation == null)
                    return ServiceResult<TryOnResult>.Fail("Fit recommendation not found for this product.");
            }

            var result = new TryOnResult
            {
                UserId = command.UserId,
                ProductId = product.ProductId,
                UserImageUrl = command.UserImageUrl,
                InputProductImageUrl = product.TryOnImageUrl,
                SegmentationType = product.TryOnSegmentationType.ToString(),
                Provider = ProviderName,
                Status = TryOnStatus.Processing,
                CreatedAt = DateTime.UtcNow
            };

            _context.TryOnResults.Add(result);
            await _context.SaveChangesAsync();

            if (linkedRecommendation != null)
            {
                linkedRecommendation.TryOnResultId = result.TryOnResultId;
                linkedRecommendation.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            try
            {
                using var form = new MultipartFormDataContent();
                var personContent = new ByteArrayContent(command.UserImageBytes);
                personContent.Headers.ContentType = new MediaTypeHeaderValue(command.UserImageContentType);

                form.Add(personContent, "user_image", SanitizeFileName(command.UserImageFileName));
                form.Add(new StringContent(product.TryOnImageUrl), "product_image_url");

                using var request = new HttpRequestMessage(HttpMethod.Post, "tryon")
                {
                    Content = form
                };
                request.Headers.Add("x-api-key", apiKey);

                var startedAt = DateTime.UtcNow;
                var response = await _httpClient.SendAsync(request);
                var raw = await response.Content.ReadAsStringAsync();

                result.ProviderRawResponse = raw;
                result.UpdatedAt = DateTime.UtcNow;
                result.CompletedAt = DateTime.UtcNow;
                result.ProcessingTimeMs = (long)(result.CompletedAt.Value - startedAt).TotalMilliseconds;

                if (!response.IsSuccessStatusCode)
                {
                    result.Status = TryOnStatus.Failed;
                    result.ErrorMessage = GetProviderError(raw, response.StatusCode switch
                    {
                        System.Net.HttpStatusCode.Unauthorized => "Invalid or missing TryOnCloud API key.",
                        System.Net.HttpStatusCode.Forbidden => "Product image domain is not registered in TryOnCloud.",
                        (System.Net.HttpStatusCode)429 => "TryOnCloud generation limit exceeded.",
                        _ => "TryOnCloud could not process this image."
                    });

                    await _context.SaveChangesAsync();
                    _logger.LogWarning("TryOnCloud request failed with status {StatusCode}: {Response}", response.StatusCode, raw);
                    return ServiceResult<TryOnResult>.Fail(result.ErrorMessage);
                }

                var providerResult = TryParseProviderResponse(raw);
                if (string.IsNullOrWhiteSpace(providerResult.ResultUrl))
                {
                    result.Status = TryOnStatus.Failed;
                    result.ErrorMessage = providerResult.ErrorMessage ?? "TryOnCloud returned a successful response, but no result image URL was found.";
                    await _context.SaveChangesAsync();
                    return ServiceResult<TryOnResult>.Fail(result.ErrorMessage);
                }

                result.Status = TryOnStatus.Completed;
                result.ResultImageUrl = providerResult.ResultUrl;
                result.ErrorMessage = null;
                await _context.SaveChangesAsync();

                var saved = await LoadResultAsync(result.TryOnResultId, command.UserId);
                return ServiceResult<TryOnResult>.Ok(saved!, "Virtual try-on completed.");
            }
            catch (Exception ex)
            {
                result.Status = TryOnStatus.Failed;
                result.ErrorMessage = "Could not connect to TryOnCloud right now.";
                result.CompletedAt = DateTime.UtcNow;
                result.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogError(ex, "Failed to start TryOnCloud try-on for user {UserId} and product {ProductId}.", command.UserId, command.ProductId);
                return ServiceResult<TryOnResult>.Fail(result.ErrorMessage);
            }
        }

        public async Task<ServiceResult<TryOnResult>> RefreshStatusAsync(int tryOnResultId, int userId)
        {
            var result = await LoadResultAsync(tryOnResultId, userId);
            if (result == null)
                return ServiceResult<TryOnResult>.Fail("Try-on result not found.");

            return ServiceResult<TryOnResult>.Ok(result);
        }

        public async Task<ServiceResult<TryOnResult>> GetResultAsync(int tryOnResultId, int userId)
        {
            var result = await LoadResultAsync(tryOnResultId, userId);
            if (result == null)
                return ServiceResult<TryOnResult>.Fail("Try-on result not found.");

            return ServiceResult<TryOnResult>.Ok(result);
        }

        public async Task<ServiceResult<List<TryOnResult>>> GetHistoryAsync(int userId)
        {
            var results = await _context.TryOnResults
                .Include(t => t.Product)
                    .ThenInclude(p => p.Category)
                .Where(t => t.UserId == userId)
                .AsNoTracking()
                .OrderByDescending(t => t.CreatedAt)
                .Take(20)
                .ToListAsync();

            return ServiceResult<List<TryOnResult>>.Ok(results);
        }

        private async Task<TryOnResult?> LoadResultAsync(int tryOnResultId, int userId)
        {
            return await _context.TryOnResults
                .Include(t => t.Product)
                    .ThenInclude(p => p.Category)
                .Include(t => t.FitRecommendationResults)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TryOnResultId == tryOnResultId && t.UserId == userId);
        }

        private static bool IsPublicUrl(string value)
        {
            return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                   value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        private static string SanitizeFileName(string fileName)
        {
            var extension = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(extension))
                extension = ".jpg";

            return $"person{extension}";
        }

        private static string GetProviderError(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return fallback;

            try
            {
                var apiError = JsonSerializer.Deserialize<TryOnCloudError>(raw, JsonOptions);
                if (!string.IsNullOrWhiteSpace(apiError?.Error))
                    return apiError.Error;
            }
            catch
            {
                return fallback;
            }

            return fallback;
        }

        private static ParsedProviderResponse TryParseProviderResponse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return new ParsedProviderResponse(null, "TryOnCloud returned an empty response.");

            try
            {
                using var document = JsonDocument.Parse(raw);
                var root = document.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                    return new ParsedProviderResponse(null, "TryOnCloud response was not a JSON object.");

                if (TryGetString(root, "error", out var error) && !string.IsNullOrWhiteSpace(error))
                    return new ParsedProviderResponse(null, error);

                var directKeys = new[]
                {
                    "result",
                    "result_url",
                    "result_image",
                    "result_image_url",
                    "image_url",
                    "image",
                    "generated_image",
                    "generated_image_url",
                    "tryon_url",
                    "try_on_url",
                    "output_url",
                    "url"
                };

                foreach (var key in directKeys)
                {
                    if (TryGetString(root, key, out var value) && IsResultImageValue(value))
                        return new ParsedProviderResponse(value, null);
                }

                if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
                {
                    foreach (var key in directKeys)
                    {
                        if (TryGetString(data, key, out var value) && IsResultImageValue(value))
                            return new ParsedProviderResponse(value, null);
                    }
                }

                if (root.TryGetProperty("output", out var output))
                {
                    if (output.ValueKind == JsonValueKind.String && IsResultImageValue(output.GetString()))
                        return new ParsedProviderResponse(output.GetString(), null);

                    if (output.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in output.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.String && IsResultImageValue(item.GetString()))
                                return new ParsedProviderResponse(item.GetString(), null);
                        }
                    }
                }

                var recursiveUrl = FindFirstImageValue(root);
                if (!string.IsNullOrWhiteSpace(recursiveUrl))
                    return new ParsedProviderResponse(recursiveUrl, null);

                if (TryGetString(root, "id", out var id) && !string.IsNullOrWhiteSpace(id))
                    return new ParsedProviderResponse(null, $"TryOnCloud returned job id '{id}' instead of a result URL. This endpoint may be asynchronous or requires a status endpoint.");

                return new ParsedProviderResponse(null, $"TryOnCloud response did not contain a known result URL field. Top-level fields: {GetTopLevelFields(root)}.");
            }
            catch (JsonException)
            {
                return new ParsedProviderResponse(null, "TryOnCloud response was not valid JSON.");
            }
        }

        private static bool TryGetString(JsonElement element, string propertyName, out string? value)
        {
            value = null;
            if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String)
                return false;

            value = property.GetString();
            return true;
        }

        private static string? FindFirstImageValue(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    var value = element.GetString();
                    return IsResultImageValue(value) ? value : null;

                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        var found = FindFirstImageValue(property.Value);
                        if (!string.IsNullOrWhiteSpace(found))
                            return found;
                    }
                    break;

                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        var found = FindFirstImageValue(item);
                        if (!string.IsNullOrWhiteSpace(found))
                            return found;
                    }
                    break;
            }

            return null;
        }

        private static string GetTopLevelFields(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object)
                return root.ValueKind.ToString();

            var names = root.EnumerateObject()
                .Select(p => p.Name)
                .Take(12);

            return string.Join(", ", names);
        }

        private static bool IsResultImageValue(string? value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    value.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase));
        }

        private int GetConfigInt(string key, int fallback)
        {
            return int.TryParse(_configuration[key], out var value) ? value : fallback;
        }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private sealed record ParsedProviderResponse(string? ResultUrl, string? ErrorMessage);

        private sealed class TryOnCloudError
        {
            public string? Error { get; set; }
            public DateTime? ResetDate { get; set; }
        }
    }
}
