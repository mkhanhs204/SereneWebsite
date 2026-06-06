using System.ComponentModel.DataAnnotations;

namespace BusinessObjects.Models
{
    public class AiAdvisorConversation : BaseEntity
    {
        [Key]
        public int AiAdvisorConversationId { get; set; }

        [Required]
        public int UserId { get; set; }

        public int? ProductId { get; set; }

        public int? FittingRoomSessionId { get; set; }

        public int? OrderId { get; set; }

        [StringLength(200)]
        public string Title { get; set; } = "AI Fit Advisor";

        public User User { get; set; } = null!;

        public Product? Product { get; set; }

        public FittingRoomSession? FittingRoomSession { get; set; }

        public Order? Order { get; set; }

        public ICollection<AiAdvisorMessage> Messages { get; set; } = new List<AiAdvisorMessage>();
    }
}
