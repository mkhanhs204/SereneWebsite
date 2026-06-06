using BusinessObjects.Models;

namespace Services.Models
{
    public class VnPayPaymentResult
    {
        public bool Success { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int? OrderId { get; set; }
        public Order? Order { get; set; }
    }
}
