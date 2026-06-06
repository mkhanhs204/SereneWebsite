using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace SereneWebAPI.ViewModels
{
    public class CheckoutViewModel
    {
        [Required]
        [StringLength(100)]
        public string ReceiverName { get; set; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(15)]
        public string ReceiverPhone { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string ShippingAddress { get; set; } = string.Empty;

        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;

        [StringLength(50)]
        public string? CouponCode { get; set; }

        [StringLength(1000)]
        public string? Note { get; set; }
    }
}
