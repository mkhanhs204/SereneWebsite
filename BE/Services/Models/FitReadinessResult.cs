namespace Services.Models
{
    public class FitReadinessResult
    {
        public bool IsReady => MissingItems.Count == 0;

        public List<string> MissingItems { get; set; } = new();

        public List<string> Warnings { get; set; } = new();

        public string StatusText => IsReady ? "Ready" : "Missing";

        public string Summary
        {
            get
            {
                if (IsReady && Warnings.Count == 0)
                    return "Ready for Smart Fitting.";

                if (IsReady)
                    return string.Join("; ", Warnings);

                return string.Join("; ", MissingItems);
            }
        }
    }
}
