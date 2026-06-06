using System.Net.Http.Json;
using System.Text.Json;
using BusinessObjects.Common;
using BusinessObjects.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class TripoThreeDGenerationService : IThreeDGenerationService
    {
        private const string ProviderName = "Tripo3D";

        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TripoThreeDGenerationService> _logger;

        public TripoThreeDGenerationService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<TripoThreeDGenerationService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ServiceResult<ThreeDGenerationResult>> StartFromImageAsync(ThreeDGenerationRequest request)
        {
            var apiKey = _configuration["ExternalApis:Tripo3D:ApiKey"]?.Trim();
            if (string.IsNullOrWhiteSpace(apiKey))
                return ServiceResult<ThreeDGenerationResult>.Fail("Tripo3D API key is not configured. Set ExternalApis:Tripo3D:ApiKey in User Secrets or environment variables.");

            if (!IsPublicUrl(request.ImageUrl))
                return ServiceResult<ThreeDGenerationResult>.Fail("3D generation requires a public http/https image URL.");

            var startPath = _configuration["ExternalApis:Tripo3D:StartPath"] ?? "task";
            var requestType = _configuration["ExternalApis:Tripo3D:RequestType"] ?? "image_to_model";

            var payload = new
            {
                type = requestType,
                file = new
                {
                    type = "image",
                    url = request.ImageUrl
                },
                name = request.Name,
                output_format = request.OutputFormat
            };

            try
            {
                using var response = await _httpClient.PostAsJsonAsync(startPath, payload);
                var raw = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Tripo3D start failed with {StatusCode}: {Raw}", response.StatusCode, raw);
                    return ServiceResult<ThreeDGenerationResult>.Fail(ExtractError(raw) ?? $"Tripo3D returned {(int)response.StatusCode}.");
                }

                var result = ParseResult(raw);
                if (string.IsNullOrWhiteSpace(result.ExternalTaskId) && result.Status != ThreeDAssetStatus.Completed)
                    return ServiceResult<ThreeDGenerationResult>.Fail("Tripo3D response did not contain a task id.");

                return ServiceResult<ThreeDGenerationResult>.Ok(result, "3D generation started.");
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Tripo3D start request timed out.");
                return ServiceResult<ThreeDGenerationResult>.Fail("Tripo3D request timed out. Please try again later.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tripo3D start request failed.");
                return ServiceResult<ThreeDGenerationResult>.Fail("Could not start 3D generation.");
            }
        }

        public async Task<ServiceResult<ThreeDGenerationResult>> RefreshStatusAsync(string externalTaskId)
        {
            var apiKey = _configuration["ExternalApis:Tripo3D:ApiKey"]?.Trim();
            if (string.IsNullOrWhiteSpace(apiKey))
                return ServiceResult<ThreeDGenerationResult>.Fail("Tripo3D API key is not configured. Set ExternalApis:Tripo3D:ApiKey in User Secrets or environment variables.");

            if (string.IsNullOrWhiteSpace(externalTaskId))
                return ServiceResult<ThreeDGenerationResult>.Fail("External task id is required.");

            var template = _configuration["ExternalApis:Tripo3D:StatusPathTemplate"] ?? "task/{taskId}";
            var statusPath = template.Replace("{taskId}", Uri.EscapeDataString(externalTaskId));

            try
            {
                using var response = await _httpClient.GetAsync(statusPath);
                var raw = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Tripo3D status failed with {StatusCode}: {Raw}", response.StatusCode, raw);
                    return ServiceResult<ThreeDGenerationResult>.Fail(ExtractError(raw) ?? $"Tripo3D returned {(int)response.StatusCode}.");
                }

                var result = ParseResult(raw);
                result.ExternalTaskId ??= externalTaskId;
                return ServiceResult<ThreeDGenerationResult>.Ok(result, "3D generation status refreshed.");
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Tripo3D status request timed out.");
                return ServiceResult<ThreeDGenerationResult>.Fail("Tripo3D request timed out. Please try again later.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tripo3D status request failed.");
                return ServiceResult<ThreeDGenerationResult>.Fail("Could not refresh 3D generation status.");
            }
        }

        private static ThreeDGenerationResult ParseResult(string raw)
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
            var root = document.RootElement;
            var status = MapStatus(FindString(root, "status", "task_status", "state"));
            var modelUrl = FindUrl(root, ".glb", ".gltf", ".usdz") ??
                           FindString(root, "model_url", "modelUrl", "model", "pbr_model", "result_url", "output_url");
            var previewUrl = FindUrl(root, ".png", ".jpg", ".jpeg", ".webp") ??
                             FindString(root, "preview_image", "previewImage", "preview_url", "thumbnail", "image_url");
            var error = FindString(root, "error", "message", "error_message", "reason");

            if (!string.IsNullOrWhiteSpace(modelUrl))
                status = ThreeDAssetStatus.Completed;

            return new ThreeDGenerationResult
            {
                Provider = ProviderName,
                ExternalTaskId = FindString(root, "task_id", "taskId", "id"),
                Status = status,
                ModelUrl = modelUrl,
                PreviewImageUrl = previewUrl,
                Format = GetFormat(modelUrl),
                ErrorMessage = status == ThreeDAssetStatus.Failed ? error : null,
                RawResponse = raw,
                CompletedAt = status == ThreeDAssetStatus.Completed ? DateTime.UtcNow : null
            };
        }

        private static ThreeDAssetStatus MapStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return ThreeDAssetStatus.Processing;

            return status.Trim().ToLowerInvariant() switch
            {
                "success" or "succeeded" or "complete" or "completed" or "done" => ThreeDAssetStatus.Completed,
                "failed" or "fail" or "error" or "canceled" or "cancelled" => ThreeDAssetStatus.Failed,
                "queued" or "pending" or "created" => ThreeDAssetStatus.Pending,
                _ => ThreeDAssetStatus.Processing
            };
        }

        private static string GetFormat(string? modelUrl)
        {
            if (string.IsNullOrWhiteSpace(modelUrl))
                return "GLB";

            var path = modelUrl.Split('?', '#')[0];
            var extension = Path.GetExtension(path);
            return string.IsNullOrWhiteSpace(extension) ? "GLB" : extension.Trim('.').ToUpperInvariant();
        }

        private static string? ExtractError(string raw)
        {
            try
            {
                using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
                return FindString(document.RootElement, "error", "message", "error_message", "detail");
            }
            catch
            {
                return string.IsNullOrWhiteSpace(raw) ? null : raw;
            }
        }

        private static string? FindString(JsonElement element, params string[] names)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in element.EnumerateObject())
                {
                    if (names.Any(n => string.Equals(n, property.Name, StringComparison.OrdinalIgnoreCase)) &&
                        property.Value.ValueKind == JsonValueKind.String)
                    {
                        return property.Value.GetString();
                    }

                    var nested = FindString(property.Value, names);
                    if (!string.IsNullOrWhiteSpace(nested))
                        return nested;
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    var nested = FindString(item, names);
                    if (!string.IsNullOrWhiteSpace(nested))
                        return nested;
                }
            }

            return null;
        }

        private static string? FindUrl(JsonElement element, params string[] extensions)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                var value = element.GetString();
                if (IsPublicUrl(value) && extensions.Any(ext => value!.Contains(ext, StringComparison.OrdinalIgnoreCase)))
                    return value;
            }
            else if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in element.EnumerateObject())
                {
                    var nested = FindUrl(property.Value, extensions);
                    if (!string.IsNullOrWhiteSpace(nested))
                        return nested;
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    var nested = FindUrl(item, extensions);
                    if (!string.IsNullOrWhiteSpace(nested))
                        return nested;
                }
            }

            return null;
        }

        private static bool IsPublicUrl(string? value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
