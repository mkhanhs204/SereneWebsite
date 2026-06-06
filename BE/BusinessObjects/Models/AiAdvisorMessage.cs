using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    public class AiAdvisorMessage : BaseEntity
    {
        [Key]
        public int AiAdvisorMessageId { get; set; }

        [Required]
        public int AiAdvisorConversationId { get; set; }

        public AiAdvisorMessageRole Role { get; set; } = AiAdvisorMessageRole.User;

        [Required]
        [Column(TypeName = "nvarchar(max)")]
        public string Content { get; set; } = null!;

        [Column(TypeName = "nvarchar(max)")]
        public string? MetadataJson { get; set; }

        public AiAdvisorConversation Conversation { get; set; } = null!;
    }
}
