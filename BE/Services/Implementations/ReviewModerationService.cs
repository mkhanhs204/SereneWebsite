using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;

namespace Services.Implementations
{
    public class ReviewModerationService : IReviewModerationService
    {
        private readonly AppDbContext _context;

        public ReviewModerationService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<bool>> SubmitReviewAsync(int userId, int productId, int rating, string? comment, string? imageUrl)
        {
            if (rating < 1 || rating > 5)
                return ServiceResult<bool>.Fail("Rating must be between 1 and 5.");

            var canReview = await CanUserReviewAsync(userId, productId);
            if (!canReview.Success)
                return ServiceResult<bool>.Fail(canReview.Message);

            var order = await _context.Orders
                .Where(o => o.UserId == userId)
                .Where(o => o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Completed)
                .Where(o => o.OrderDetails.Any(d => d.Variant.ProductId == productId))
                .OrderByDescending(o => o.OrderDate)
                .FirstOrDefaultAsync();

            if (order == null)
                return ServiceResult<bool>.Fail("You can only review products from delivered orders.");

            _context.Reviews.Add(new Review
            {
                ProductId = productId,
                UserId = userId,
                OrderId = order.OrderId,
                Rating = rating,
                Comment = comment?.Trim(),
                ImageUrl = imageUrl?.Trim(),
                Status = ReviewStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true, "Review submitted and is waiting for approval.");
        }

        public async Task<ServiceResult<bool>> CanUserReviewAsync(int userId, int productId)
        {
            var productExists = await _context.Products.AnyAsync(p => p.ProductId == productId && p.Status == ProductStatus.Active);
            if (!productExists)
                return ServiceResult<bool>.Fail("Product not found.");

            var alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.UserId == userId && r.ProductId == productId);

            if (alreadyReviewed)
                return ServiceResult<bool>.Fail("You already reviewed this product.");

            var hasDeliveredOrder = await _context.Orders
                .Where(o => o.UserId == userId)
                .Where(o => o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Completed)
                .AnyAsync(o => o.OrderDetails.Any(d => d.Variant.ProductId == productId));

            return hasDeliveredOrder
                ? ServiceResult<bool>.Ok(true)
                : ServiceResult<bool>.Fail("You can only review products from delivered orders.");
        }

        public async Task<ServiceResult<List<Review>>> GetReviewsAsync(ReviewStatus? status)
        {
            var query = _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .Include(r => r.Order)
                .AsNoTracking()
                .AsQueryable();

            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            var reviews = await query
                .OrderBy(r => r.Status)
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();

            return ServiceResult<List<Review>>.Ok(reviews);
        }

        public async Task<ServiceResult<bool>> ApproveAsync(int reviewId)
        {
            return await SetStatusAsync(reviewId, ReviewStatus.Approved, "Review approved.");
        }

        public async Task<ServiceResult<bool>> RejectAsync(int reviewId)
        {
            return await SetStatusAsync(reviewId, ReviewStatus.Rejected, "Review rejected.");
        }

        public async Task<ServiceResult<bool>> ReplyAsync(int reviewId, string reply)
        {
            if (string.IsNullOrWhiteSpace(reply))
                return ServiceResult<bool>.Fail("Reply cannot be empty.");

            var review = await _context.Reviews.FindAsync(reviewId);
            if (review == null)
                return ServiceResult<bool>.Fail("Review not found.");

            review.AdminReply = reply.Trim();
            review.RepliedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Review reply saved.");
        }

        private async Task<ServiceResult<bool>> SetStatusAsync(int reviewId, ReviewStatus status, string message)
        {
            var review = await _context.Reviews.FindAsync(reviewId);
            if (review == null)
                return ServiceResult<bool>.Fail("Review not found.");

            review.Status = status;
            review.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, message);
        }
    }
}
