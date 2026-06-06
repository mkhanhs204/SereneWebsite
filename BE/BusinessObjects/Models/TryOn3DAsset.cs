using BusinessObjects.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessObjects.Models
{
    public class TryOn3DAsset : BaseEntity
    {
        [Key]
        public int TryOn3DAssetId { get; set; }

        [Required]
        public int TryOnResultId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [StringLength(50)]
        public string Provider { get; set; } = "Tripo3D";

        [StringLength(150)]
        public string? ExternalTaskId { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(max)")]
        public string SourceTryOnImageUrl { get; set; } = null!;

        [Column(TypeName = "nvarchar(max)")]
        public string? ModelUrl { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? PreviewImageUrl { get; set; }

        [StringLength(20)]
        public string Format { get; set; } = "GLB";

        public ThreeDAssetStatus Status { get; set; } = ThreeDAssetStatus.Pending;

        [StringLength(500)]
        public string? ErrorMessage { get; set; }

        public DateTime? CompletedAt { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? ProviderRawResponse { get; set; }

        public TryOnResult TryOnResult { get; set; } = null!;

        public User User { get; set; } = null!;

        public Product Product { get; set; } = null!;
    }
}
