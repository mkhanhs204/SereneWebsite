using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class AdminSettingsViewModel
    {
        [Range(0, 100_000_000)]
        public decimal DefaultShippingFee { get; set; }

        public bool EnableCod { get; set; } = true;
        public bool EnableVnPay { get; set; }
        public bool EnableMomo { get; set; }
        public bool EnableBanking { get; set; }

        [StringLength(500)]
        public string? LightXApiBaseUrl { get; set; }

        [EmailAddress]
        public string? EmailSenderAddress { get; set; }

        [StringLength(200)]
        public string? EmailSenderName { get; set; }
    }
}
