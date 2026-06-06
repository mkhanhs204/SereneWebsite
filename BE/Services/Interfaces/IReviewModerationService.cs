using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface IReviewModerationService
    {
        Task<ServiceResult<bool>> SubmitReviewAsync(int userId, int productId, int rating, string? comment, string? imageUrl);
        Task<ServiceResult<bool>> CanUserReviewAsync(int userId, int productId);
        Task<ServiceResult<List<Review>>> GetReviewsAsync(ReviewStatus? status);
        Task<ServiceResult<bool>> ApproveAsync(int reviewId);
        Task<ServiceResult<bool>> RejectAsync(int reviewId);
        Task<ServiceResult<bool>> ReplyAsync(int reviewId, string reply);
    }
}
