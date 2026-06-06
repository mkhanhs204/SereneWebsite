using BusinessObjects.Models;

namespace Services.Models
{
    public static class FitReadinessEvaluator
    {
        private static readonly string[] RequiredSizes = ["S", "M", "L", "XL"];

        public static FitReadinessResult EvaluateUser(UserBodyMeasurement? measurement)
        {
            var result = new FitReadinessResult();

            if (measurement == null)
            {
                result.MissingItems.Add("Customer has not completed body measurements.");
                return result;
            }

            if (!measurement.Chest.HasValue)
                result.MissingItems.Add("Customer chest measurement is missing.");

            if (!measurement.Waist.HasValue)
                result.MissingItems.Add("Customer waist measurement is missing.");

            if (!measurement.Hip.HasValue)
                result.MissingItems.Add("Customer hip measurement is missing.");

            return result;
        }

        public static FitReadinessResult EvaluateProduct(Product product)
        {
            var result = new FitReadinessResult();

            if (product.FitProfile == null)
                result.MissingItems.Add("Product fit profile is missing.");

            var measurementsBySize = product.SizeMeasurements
                .Where(m => !m.IsDeleted && !string.IsNullOrWhiteSpace(m.Size))
                .GroupBy(m => NormalizeSize(m.Size))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var requiredSize in RequiredSizes)
            {
                if (!measurementsBySize.TryGetValue(requiredSize, out var measurement))
                {
                    result.MissingItems.Add($"Size {requiredSize} is missing.");
                    continue;
                }

                AddRequiredField(result, requiredSize, "Chest", measurement.Chest);
                AddRequiredField(result, requiredSize, "WaistRelaxed", measurement.WaistRelaxed);
                AddRequiredField(result, requiredSize, "WaistStretched", measurement.WaistStretched);
                AddRequiredField(result, requiredSize, "Hip", measurement.Hip);

                if (IsShortSleepwear(product))
                {
                    AddRecommendedField(result, requiredSize, "Shoulder", measurement.Shoulder);
                    AddRecommendedField(result, requiredSize, "SleeveLength", measurement.SleeveLength);
                    AddRecommendedField(result, requiredSize, "TopLength", measurement.TopLength);
                    AddRecommendedField(result, requiredSize, "Thigh", measurement.Thigh);
                    AddRecommendedField(result, requiredSize, "PantsLength", measurement.PantsLength);
                    AddRecommendedField(result, requiredSize, "Inseam", measurement.Inseam);
                }
            }

            return result;
        }

        public static bool HasCoreMeasurementData(ProductSizeMeasurement measurement)
        {
            return !string.IsNullOrWhiteSpace(measurement.Size) &&
                   measurement.Chest.HasValue &&
                   measurement.WaistRelaxed.HasValue &&
                   measurement.WaistStretched.HasValue &&
                   measurement.Hip.HasValue;
        }

        private static void AddRequiredField(FitReadinessResult result, string size, string field, decimal? value)
        {
            if (!value.HasValue)
                result.MissingItems.Add($"Size {size} is missing {field}.");
        }

        private static void AddRecommendedField(FitReadinessResult result, string size, string field, decimal? value)
        {
            if (!value.HasValue)
                result.Warnings.Add($"Short sleepwear size {size} should include {field}.");
        }

        private static string NormalizeSize(string size)
        {
            return size.Trim().ToUpperInvariant();
        }

        private static bool IsShortSleepwear(Product product)
        {
            var text = $"{product.Name} {product.Style}".ToLowerInvariant();

            return text.Contains("short") ||
                   text.Contains("shorts") ||
                   text.Contains("ngắn") ||
                   text.Contains("quan dui") ||
                   text.Contains("quần đùi") ||
                   text.Contains("đùi");
        }
    }
}
