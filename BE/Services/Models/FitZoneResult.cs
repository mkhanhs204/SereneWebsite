namespace Services.Models
{
    public class FitZoneResult
    {
        public string Zone { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal? EaseCm { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
