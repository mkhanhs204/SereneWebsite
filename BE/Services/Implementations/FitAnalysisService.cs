using System.Text.Json;
using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class FitAnalysisService : IFitAnalysisService
    {
        private readonly AppDbContext _context;

        public FitAnalysisService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<FitAnalysisResult>> AnalyzeAsync(int userId, int productId, PreferredFit? preferredFit = null)
        {
            var measurement = await _context.UserBodyMeasurements
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (measurement == null)
                return ServiceResult<FitAnalysisResult>.Fail("Please update your body measurements before using AI Size Advisor.");

            if (!measurement.Chest.HasValue || !measurement.Waist.HasValue || !measurement.Hip.HasValue)
                return ServiceResult<FitAnalysisResult>.Fail("Chest, waist, and hip measurements are required for size analysis.");

            var product = await _context.Products
                .Include(p => p.FitProfile)
                .Include(p => p.SizeMeasurements)
                .Include(p => p.Variants)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == productId && p.Status == ProductStatus.Active);

            if (product == null)
                return ServiceResult<FitAnalysisResult>.Fail("Product not found.");

            var productReadiness = FitReadinessEvaluator.EvaluateProduct(product);
            if (!productReadiness.IsReady)
                return ServiceResult<FitAnalysisResult>.Fail($"This product is not ready for Smart Fitting: {productReadiness.Summary}");

            var userPreference = await _context.UserFitPreferences
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            var effectivePreference = preferredFit ?? userPreference?.PreferredFit ?? PreferredFit.Relaxed;
            var comparisons = product.SizeMeasurements
                .Where(FitReadinessEvaluator.HasCoreMeasurementData)
                .Select(m => ScoreSize(product, m, measurement, effectivePreference, userPreference))
                .OrderByDescending(s => s.ComfortScore)
                .ThenByDescending(s => s.Zones.Count(z => z.Status is "Perfect" or "Relaxed"))
                .ToList();

            if (!comparisons.Any())
                return ServiceResult<FitAnalysisResult>.Fail("No valid size measurements are available for this product.");

            var best = comparisons.First();
            best.IsRecommended = true;
            var alternative = comparisons.Skip(1).FirstOrDefault();
            var recommendedVariant = product.Variants
                .Where(v => v.IsActive && !v.IsDeleted && v.StockQuantity > 0)
                .FirstOrDefault(v => string.Equals(v.Size, best.Size, StringComparison.OrdinalIgnoreCase));

            var confidence = CalculateConfidence(product, measurement, best);
            var explanation = BuildExplanation(product, best, alternative, effectivePreference);
            var warning = best.Warning ?? alternative?.Warning;

            var result = new FitAnalysisResult
            {
                ProductId = product.ProductId,
                RecommendedSize = best.Size,
                AlternativeSize = alternative?.Size,
                FitType = best.FitType,
                ComfortScore = best.ComfortScore,
                ConfidenceScore = confidence,
                Zones = best.Zones,
                SizeComparison = comparisons,
                Explanation = explanation,
                WarningMessage = warning
            };

            var recommendation = new FitRecommendationResult
            {
                UserId = userId,
                ProductId = productId,
                RecommendedVariantId = recommendedVariant?.VariantId,
                RecommendedSize = best.Size,
                AlternativeSize = alternative?.Size,
                FitType = best.FitType,
                ComfortScore = best.ComfortScore,
                ConfidenceScore = confidence,
                ZoneAnalysisJson = JsonSerializer.Serialize(best.Zones),
                SizeComparisonJson = JsonSerializer.Serialize(comparisons),
                Explanation = explanation,
                WarningMessage = warning,
                InputSnapshotJson = JsonSerializer.Serialize(new
                {
                    measurement.Height,
                    measurement.Weight,
                    measurement.Chest,
                    measurement.Waist,
                    measurement.Hip,
                    PreferredFit = effectivePreference.ToString(),
                    ProductFit = product.FitProfile?.FitType.ToString(),
                    product.MaterialName
                }),
                CreatedAt = DateTime.UtcNow
            };

            _context.FitRecommendationResults.Add(recommendation);
            await _context.SaveChangesAsync();

            result.FitRecommendationResultId = recommendation.FitRecommendationResultId;
            return ServiceResult<FitAnalysisResult>.Ok(result, "Fit analysis completed.");
        }

        public async Task<ServiceResult<FitAnalysisResult>> GetResultAsync(int fitRecommendationResultId, int userId)
        {
            var recommendation = await _context.FitRecommendationResults
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.FitRecommendationResultId == fitRecommendationResultId && r.UserId == userId);

            if (recommendation == null)
                return ServiceResult<FitAnalysisResult>.Fail("Fit recommendation not found.");

            return ServiceResult<FitAnalysisResult>.Ok(new FitAnalysisResult
            {
                FitRecommendationResultId = recommendation.FitRecommendationResultId,
                ProductId = recommendation.ProductId,
                RecommendedSize = recommendation.RecommendedSize,
                AlternativeSize = recommendation.AlternativeSize,
                FitType = recommendation.FitType,
                ComfortScore = recommendation.ComfortScore,
                ConfidenceScore = recommendation.ConfidenceScore,
                Explanation = recommendation.Explanation ?? string.Empty,
                WarningMessage = recommendation.WarningMessage,
                Zones = Deserialize<List<FitZoneResult>>(recommendation.ZoneAnalysisJson) ?? new(),
                SizeComparison = Deserialize<List<SizeComparisonItem>>(recommendation.SizeComparisonJson) ?? new()
            });
        }

        private static SizeComparisonItem ScoreSize(
            Product product,
            ProductSizeMeasurement size,
            UserBodyMeasurement measurement,
            PreferredFit preference,
            UserFitPreference? userPreference)
        {
            var fitProfile = product.FitProfile;
            var (minEase, maxEase) = GetTargetEaseRange(fitProfile?.FitType ?? ProductFitType.Regular, fitProfile?.FabricStretch ?? FabricStretch.Medium, preference);
            var zones = new List<FitZoneResult>();
            var score = 100;

            AddZone(zones, "Chest", size.Chest, measurement.Chest, minEase, maxEase, userPreference?.AvoidTightChest == true, ref score);
            AddZone(zones, "Waist", size.WaistStretched ?? size.WaistRelaxed, measurement.Waist, minEase, maxEase + 4, userPreference?.AvoidTightWaist != false, ref score);
            AddZone(zones, "Hip", size.Hip, measurement.Hip, minEase, maxEase + 2, userPreference?.AvoidTightHip != false, ref score);

            var warning = zones.FirstOrDefault(z => z.Status is "Tight" or "SlightlyTight")?.Message;
            var fitType = ClassifyFit(zones);

            return new SizeComparisonItem
            {
                Size = size.Size,
                ComfortScore = Math.Clamp(score, 0, 100),
                FitType = fitType,
                Warning = warning,
                Zones = zones
            };
        }

        private static void AddZone(List<FitZoneResult> zones, string zone, decimal? garment, decimal? body, decimal minEase, decimal maxEase, bool avoidTight, ref int score)
        {
            if (!garment.HasValue || !body.HasValue)
            {
                score -= 6;
                return;
            }

            var ease = garment.Value - body.Value;
            var status = ease switch
            {
                var e when e < minEase - 4 => "Tight",
                var e when e < minEase => "SlightlyTight",
                var e when e <= maxEase * 0.65m => "Perfect",
                var e when e <= maxEase => "Relaxed",
                var e when e <= maxEase + 8 => "Loose",
                _ => "TooLoose"
            };

            score -= status switch
            {
                "Tight" => avoidTight ? 35 : 25,
                "SlightlyTight" => avoidTight ? 20 : 12,
                "TooLoose" => 14,
                "Loose" => 5,
                _ => 0
            };

            zones.Add(new FitZoneResult
            {
                Zone = zone,
                Status = status,
                EaseCm = Math.Round(ease, 1),
                Message = BuildZoneMessage(zone, status, ease)
            });
        }

        private static (decimal MinEase, decimal MaxEase) GetTargetEaseRange(ProductFitType productFit, FabricStretch stretch, PreferredFit preference)
        {
            var range = productFit switch
            {
                ProductFitType.Slim => (2m, 8m),
                ProductFitType.Regular => (6m, 14m),
                ProductFitType.Relaxed => (10m, 22m),
                ProductFitType.Oversize => (18m, 34m),
                _ => (6m, 14m)
            };

            var preferenceOffset = preference switch
            {
                PreferredFit.Fitted => -4m,
                PreferredFit.Relaxed => 4m,
                PreferredFit.Oversized => 8m,
                _ => 0m
            };

            var stretchOffset = stretch switch
            {
                FabricStretch.None => 3m,
                FabricStretch.Low => 2m,
                FabricStretch.High => -2m,
                _ => 0m
            };

            return (Math.Max(0, range.Item1 + preferenceOffset + stretchOffset), Math.Max(4, range.Item2 + preferenceOffset + stretchOffset));
        }

        private static string ClassifyFit(List<FitZoneResult> zones)
        {
            if (zones.Any(z => z.Status is "Tight" or "SlightlyTight"))
                return "Close fit";

            if (zones.Count(z => z.Status is "Loose" or "TooLoose") >= 2)
                return "Oversize";

            if (zones.Any(z => z.Status == "Loose"))
                return "Loose";

            if (zones.Any(z => z.Status == "Relaxed"))
                return "Relaxed";

            return "Regular";
        }

        private static int CalculateConfidence(Product product, UserBodyMeasurement measurement, SizeComparisonItem best)
        {
            var confidence = 90;
            if (product.FitProfile == null) confidence -= 10;
            if (!measurement.Height.HasValue || !measurement.Weight.HasValue) confidence -= 6;
            if (best.Zones.Count < 3) confidence -= 12;
            if (best.Warning != null) confidence -= 8;
            return Math.Clamp(confidence, 35, 98);
        }

        private static string BuildExplanation(Product product, SizeComparisonItem best, SizeComparisonItem? alternative, PreferredFit preference)
        {
            var material = string.IsNullOrWhiteSpace(product.MaterialName) ? "this fabric" : product.MaterialName;
            var alternativeText = alternative == null
                ? string.Empty
                : $" Size {alternative.Size} is the closest alternative if you want a different feel.";

            return $"Size {best.Size} is recommended for a {best.FitType.ToLowerInvariant()} feel with your {preference.ToString().ToLowerInvariant()} preference. {material} and this product's fit profile give the best balance across chest, waist, and hip.{alternativeText}";
        }

        private static string BuildZoneMessage(string zone, string status, decimal ease)
        {
            return status switch
            {
                "Tight" => $"{zone} may feel tight ({ease:N1}cm ease).",
                "SlightlyTight" => $"{zone} is close to body measurement ({ease:N1}cm ease).",
                "Perfect" => $"{zone} looks well balanced ({ease:N1}cm ease).",
                "Relaxed" => $"{zone} should feel comfortable for sleep ({ease:N1}cm ease).",
                "Loose" => $"{zone} will feel roomy ({ease:N1}cm ease).",
                _ => $"{zone} may look too loose ({ease:N1}cm ease)."
            };
        }

        private static T? Deserialize<T>(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return default;

            try
            {
                return JsonSerializer.Deserialize<T>(json);
            }
            catch
            {
                return default;
            }
        }
    }
}
