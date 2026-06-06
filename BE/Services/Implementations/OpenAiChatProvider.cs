using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class OpenAiChatProvider : IAiChatProvider
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<OpenAiChatProvider> _logger;

        public OpenAiChatProvider(
            IConfiguration configuration,
            ILogger<OpenAiChatProvider> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ServiceResult<AiAdvisorResponse>> GenerateAsync(
            AiAdvisorContext context,
            IReadOnlyList<AiAdvisorMessage> history,
            string userMessage)
        {
            var apiKey = _configuration["AI:OpenAI:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return ServiceResult<AiAdvisorResponse>.Ok(BuildFallback(context), "AI API key is not configured.");

            var model = _configuration["AI:OpenAI:Model"] ?? "gpt-4o-mini";
            var baseUrl = _configuration["AI:OpenAI:BaseUrl"] ?? "https://api.openai.com/v1/";

            try
            {
                using var httpClient = new HttpClient();
                httpClient.BaseAddress = new Uri(baseUrl.EndsWith("/", StringComparison.Ordinal) ? baseUrl : $"{baseUrl}/");
                var timeoutSeconds = int.TryParse(_configuration["AI:OpenAI:TimeoutSeconds"], out var configuredTimeout)
                    ? configuredTimeout
                    : 45;
                httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                var messages = new List<object>
                {
                    new
                    {
                        role = "system",
                        content = BuildSystemPrompt()
                    },
                    new
                    {
                        role = "system",
                        content = $"Backend context JSON. Use only this data for product, size, try-on, stock, and feedback facts:\n{context.ContextJson}"
                    }
                };

                foreach (var item in history.TakeLast(8))
                {
                    messages.Add(new
                    {
                        role = item.Role == AiAdvisorMessageRole.Assistant ? "assistant" : "user",
                        content = item.Content
                    });
                }

                messages.Add(new { role = "user", content = userMessage });

                var payload = new
                {
                    model,
                    temperature = 0.4,
                    response_format = new { type = "json_object" },
                    messages
                };

                var response = await httpClient.PostAsJsonAsync("chat/completions", payload);
                var raw = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AI advisor provider returned {StatusCode}: {Response}", response.StatusCode, raw);
                    return ServiceResult<AiAdvisorResponse>.Ok(BuildFallback(context), "AI provider is unavailable. Fallback response was used.");
                }

                using var document = JsonDocument.Parse(raw);
                var content = document.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                if (string.IsNullOrWhiteSpace(content))
                    return ServiceResult<AiAdvisorResponse>.Ok(BuildFallback(context), "AI provider returned an empty response.");

                var parsed = ParseProviderContent(content, context);
                return ServiceResult<AiAdvisorResponse>.Ok(parsed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI advisor provider failed.");
                return ServiceResult<AiAdvisorResponse>.Ok(BuildFallback(context), "AI provider failed. Fallback response was used.");
            }
        }

        private static string BuildSystemPrompt()
        {
            return """
                You are Serene's AI sleepwear advisor, similar to a careful in-store consultant.
                Answer in Vietnamese, warmly and concisely.
                Only use facts from backend context. Do not invent measurements, stock, price, policy, or discounts.
                FitAnalysisService is the source of truth for recommended size. Explain it, do not override it.
                If body measurements are missing, ask the customer to update Fit Profile.
                If product size chart or fit profile is missing, say the size advice is not reliable yet.
                Explain virtual try-on as a visual preview, not a 100% physical fit guarantee.
                Return only valid JSON with:
                answer: string,
                recommendedSize: string or null,
                confidence: number or null,
                suggestedActions: string[],
                warnings: string[]
                """;
        }

        private static AiAdvisorResponse ParseProviderContent(string content, AiAdvisorContext context)
        {
            try
            {
                using var json = JsonDocument.Parse(content);
                var root = json.RootElement;

                return new AiAdvisorResponse
                {
                    Answer = root.TryGetProperty("answer", out var answer) ? answer.GetString() ?? content : content,
                    RecommendedSize = root.TryGetProperty("recommendedSize", out var size) ? size.GetString() : context.RecommendedSize,
                    Confidence = root.TryGetProperty("confidence", out var confidence) && confidence.ValueKind == JsonValueKind.Number
                        ? confidence.GetInt32()
                        : context.ConfidenceScore,
                    SuggestedActions = ReadStringArray(root, "suggestedActions"),
                    Warnings = ReadStringArray(root, "warnings"),
                    UsedFallback = false
                };
            }
            catch
            {
                return new AiAdvisorResponse
                {
                    Answer = content,
                    RecommendedSize = context.RecommendedSize,
                    Confidence = context.ConfidenceScore,
                    UsedFallback = false
                };
            }
        }

        private static List<string> ReadStringArray(JsonElement root, string propertyName)
        {
            if (!root.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
                return new List<string>();

            return array.EnumerateArray()
                .Select(item => item.GetString())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value!)
                .ToList();
        }

        private static AiAdvisorResponse BuildFallback(AiAdvisorContext context)
        {
            var warnings = new List<string>
            {
                "Câu trả lời này đang dùng dữ liệu nội bộ vì AI API chưa được cấu hình hoặc tạm thời không phản hồi."
            };

            if (!context.HasBodyMeasurements)
                warnings.Add("Bạn cần cập nhật số đo ngực, eo và hông để tư vấn size chính xác hơn.");

            return new AiAdvisorResponse
            {
                Answer = context.FallbackAnswer ?? "Mình chưa có đủ dữ liệu để tư vấn chính xác. Bạn hãy cập nhật số đo và chạy Find My Best Size trước nhé.",
                RecommendedSize = context.RecommendedSize,
                Confidence = context.ConfidenceScore,
                UsedFallback = true,
                SuggestedActions = context.HasFitRecommendation
                    ? new List<string> { "TRY_ON", "ADD_RECOMMENDED_SIZE_TO_CART" }
                    : new List<string> { "UPDATE_FIT_PROFILE", "RUN_FIT_ANALYSIS" },
                Warnings = warnings
            };
        }
    }
}
