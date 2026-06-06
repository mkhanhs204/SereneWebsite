using System.Text.Json;
using BusinessObjects.Common;
using BusinessObjects.Enums;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class AiAdvisorContextBuilder : IAiAdvisorContextBuilder
    {
        private readonly AppDbContext _context;

        public AiAdvisorContextBuilder(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<AiAdvisorContext>> BuildForFittingRoomSessionAsync(int userId, int fittingRoomSessionId)
        {
            var session = await _context.FittingRoomSessions
                .AsNoTracking()
                .Include(s => s.User).ThenInclude(u => u.BodyMeasurement)
                .Include(s => s.User).ThenInclude(u => u.FitPreference)
                .Include(s => s.Product).ThenInclude(p => p.Category)
                .Include(s => s.Product).ThenInclude(p => p.FitProfile)
                .Include(s => s.Product).ThenInclude(p => p.SizeMeasurements)
                .Include(s => s.Product).ThenInclude(p => p.Variants)
                .Include(s => s.FitRecommendationResult)
                .Include(s => s.TryOnResult)
                .Include(s => s.SelectedVariant)
                .FirstOrDefaultAsync(s => s.FittingRoomSessionId == fittingRoomSessionId && s.UserId == userId);

            if (session == null)
                return ServiceResult<AiAdvisorContext>.Fail("Fitting room session not found.");

            return ServiceResult<AiAdvisorContext>.Ok(await BuildContextAsync(
                session.User,
                session.Product,
                session.FitRecommendationResult,
                session.FittingRoomSessionId,
                null,
                session.TryOnResult?.Status.ToString(),
                session.TryOnResult?.ResultImageUrl,
                session.SelectedSize,
                session.SelectedVariant?.Color));
        }

        public async Task<ServiceResult<AiAdvisorContext>> BuildForProductAsync(int userId, int productId)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.BodyMeasurement)
                .Include(u => u.FitPreference)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return ServiceResult<AiAdvisorContext>.Fail("User not found.");

            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.FitProfile)
                .Include(p => p.SizeMeasurements)
                .Include(p => p.Variants)
                .FirstOrDefaultAsync(p => p.ProductId == productId);

            if (product == null)
                return ServiceResult<AiAdvisorContext>.Fail("Product not found.");

            var latestRecommendation = await _context.FitRecommendationResults
                .AsNoTracking()
                .Where(r => r.UserId == userId && r.ProductId == productId)
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync();

            return ServiceResult<AiAdvisorContext>.Ok(await BuildContextAsync(
                user,
                product,
                latestRecommendation,
                null,
                null,
                null,
                null,
                latestRecommendation?.RecommendedSize,
                null));
        }

        private async Task<AiAdvisorContext> BuildContextAsync(
            BusinessObjects.Models.User user,
            BusinessObjects.Models.Product product,
            BusinessObjects.Models.FitRecommendationResult? recommendation,
            int? fittingRoomSessionId,
            int? orderId,
            string? tryOnStatus,
            string? tryOnResultImageUrl,
            string? selectedSize,
            string? selectedColor)
        {
            var measurement = user.BodyMeasurement;
            var preference = user.FitPreference;
            var feedbackSummary = await BuildFeedbackSummaryAsync(product.ProductId, recommendation?.RecommendedSize);

            var payload = new
            {
                customer = new
                {
                    user.FullName,
                    measurement?.Height,
                    measurement?.Weight,
                    measurement?.Chest,
                    measurement?.Waist,
                    measurement?.Hip,
                    preferredFit = preference?.PreferredFit.ToString(),
                    preference?.AvoidTightChest,
                    preference?.AvoidTightWaist,
                    preference?.AvoidTightHip,
                    preference?.SensitiveSkin,
                    preference?.PreferredMaterials,
                    preference?.DislikedMaterials
                },
                product = new
                {
                    product.ProductId,
                    product.Name,
                    product.Price,
                    category = product.Category?.CategoryName,
                    product.MaterialName,
                    product.Style,
                    product.Pattern,
                    product.Season,
                    fitProfile = product.FitProfile == null ? null : new
                    {
                        garmentType = product.FitProfile.GarmentType.ToString(),
                        fitType = product.FitProfile.FitType.ToString(),
                        fabricStretch = product.FitProfile.FabricStretch.ToString(),
                        fabricThickness = product.FitProfile.FabricThickness.ToString(),
                        fabricDrape = product.FitProfile.FabricDrape.ToString(),
                        product.FitProfile.SoftnessScore,
                        product.FitProfile.BreathabilityScore,
                        product.FitProfile.WarmthScore,
                        product.FitProfile.StretchScore,
                        product.FitProfile.Notes
                    },
                    variants = product.Variants
                        .Where(v => v.IsActive && !v.IsDeleted)
                        .Select(v => new
                        {
                            v.VariantId,
                            v.Size,
                            v.Color,
                            v.StockQuantity,
                            price = v.PriceOverride ?? product.Price
                        })
                        .ToList(),
                    sizeChart = product.SizeMeasurements
                        .Where(m => !m.IsDeleted)
                        .OrderBy(m => m.Size)
                        .Select(m => new
                        {
                            m.Size,
                            m.Chest,
                            m.Shoulder,
                            m.SleeveLength,
                            m.TopLength,
                            m.WaistRelaxed,
                            m.WaistStretched,
                            m.Hip,
                            m.Thigh,
                            m.PantsLength,
                            m.Inseam,
                            m.MeasurementNote
                        })
                        .ToList()
                },
                fitting = new
                {
                    fittingRoomSessionId,
                    selectedSize,
                    selectedColor,
                    tryOnStatus,
                    hasTryOnResult = !string.IsNullOrWhiteSpace(tryOnResultImageUrl),
                    fitRecommendation = recommendation == null ? null : new
                    {
                        recommendation.FitRecommendationResultId,
                        recommendation.RecommendedSize,
                        recommendation.AlternativeSize,
                        recommendation.FitType,
                        recommendation.ComfortScore,
                        recommendation.ConfidenceScore,
                        recommendation.WarningMessage,
                        recommendation.Explanation,
                        zoneAnalysis = recommendation.ZoneAnalysisJson,
                        sizeComparison = recommendation.SizeComparisonJson
                    }
                },
                feedbackSummary
            };

            var fallback = BuildFallbackAnswer(product.Name, measurement != null, recommendation, product.FitProfile?.FabricDrape, product.FitProfile?.BreathabilityScore, product.FitProfile?.WarmthScore);

            return new AiAdvisorContext
            {
                UserId = user.UserId,
                ProductId = product.ProductId,
                FittingRoomSessionId = fittingRoomSessionId,
                OrderId = orderId,
                Title = $"AI Advisor - {product.Name}",
                ContextJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = false }),
                HasBodyMeasurements = measurement?.Chest != null && measurement.Waist != null && measurement.Hip != null,
                HasFitRecommendation = recommendation != null,
                RecommendedSize = recommendation?.RecommendedSize,
                ConfidenceScore = recommendation?.ConfidenceScore,
                FallbackAnswer = fallback
            };
        }

        private async Task<object> BuildFeedbackSummaryAsync(int productId, string? recommendedSize)
        {
            var feedback = await _context.FitFeedbacks
                .AsNoTracking()
                .Where(f => f.ProductId == productId)
                .GroupBy(f => f.SelectedSize ?? "Unknown")
                .Select(g => new
                {
                    size = g.Key,
                    total = g.Count(),
                    justRight = g.Count(f => f.OverallFeedback == FitFeedbackValue.JustRight),
                    tight = g.Count(f => f.OverallFeedback == FitFeedbackValue.TooTight || f.OverallFeedback == FitFeedbackValue.SlightlyTight),
                    loose = g.Count(f => f.OverallFeedback == FitFeedbackValue.TooLoose || f.OverallFeedback == FitFeedbackValue.SlightlyLoose)
                })
                .OrderByDescending(g => g.size == recommendedSize)
                .ThenByDescending(g => g.total)
                .Take(5)
                .ToListAsync();

            return feedback;
        }

        private static string BuildFallbackAnswer(
            string productName,
            bool hasMeasurement,
            BusinessObjects.Models.FitRecommendationResult? recommendation,
            FabricDrape? drape,
            int? breathability,
            int? warmth)
        {
            if (!hasMeasurement)
                return $"Để tư vấn chính xác cho {productName}, bạn cần cập nhật số đo ngực, eo và hông trước. Sau đó mình sẽ so size chart với số đo của bạn và giải thích size phù hợp nhất.";

            if (recommendation == null)
                return $"Mình đã có số đo của bạn, nhưng sản phẩm {productName} chưa có kết quả phân tích size trong phiên này. Hãy chạy Find My Best Size trước, rồi mình sẽ giải thích nên chọn size nào và vì sao.";

            var fabricNote = breathability >= 8
                ? "Chất liệu có độ thoáng tốt, hợp mặc ngủ hoặc mặc ở nhà trong thời tiết ấm."
                : warmth >= 7
                    ? "Chất liệu thiên về giữ ấm, hợp buổi tối lạnh hoặc phòng điều hòa."
                    : drape == FabricDrape.Flowy
                        ? "Form vải rũ mềm nên cảm giác mặc sẽ nhẹ và nữ tính hơn."
                        : "Chất liệu ở mức cân bằng, phù hợp sử dụng hằng ngày.";

            return $"Với dữ liệu hiện tại, mình nghiêng về size {recommendation.RecommendedSize} cho {productName}. Điểm thoải mái là {recommendation.ComfortScore}% và độ tin cậy {recommendation.ConfidenceScore}%. {recommendation.Explanation} {fabricNote} Ảnh try-on giúp xem tổng thể kiểu dáng, còn độ vừa nên ưu tiên theo số đo và size chart.";
        }
    }

}
