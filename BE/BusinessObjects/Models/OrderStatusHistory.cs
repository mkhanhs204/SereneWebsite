using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class OrderStatusHistory : BaseEntity
    {
        [Key]
        public int OrderStatusHistoryId { get; set; }

        [Required]
        public int OrderId { get; set; }

        public OrderStatus? OldStatus { get; set; }

        [Required]
        public OrderStatus NewStatus { get; set; }

        public int? ChangedByUserId { get; set; }

        [StringLength(500)]
        public string? Note { get; set; }

        public Order Order { get; set; } = null!;

        public User? ChangedByUser { get; set; }
    }
}
