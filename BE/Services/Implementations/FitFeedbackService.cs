using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class FitFeedbackService : IFitFeedbackService
    {
        private readonly AppDbContext _context;

        public FitFeedbackService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<bool>> SubmitAsync(FitFeedbackSubmitRequest request)
        {
            if (request.ProductId <= 0)
                return ServiceResult<bool>.Fail("Product is required.");

            if (!Enum.IsDefined(typeof(FitFeedbackValue), request.OverallFeedback))
                return ServiceResult<bool>.Fail("Overall fit feedback is required.");

            FittingRoomSession? session = null;
            if (request.FittingRoomSessionId.HasValue)
            {
                session = await _context.FittingRoomSessions
                    .FirstOrDefaultAsync(s =>
                        s.FittingRoomSessionId == request.FittingRoomSessionId.Value &&
                        s.UserId == request.UserId &&
                        s.ProductId == request.ProductId);

                if (session == null)
                    return ServiceResult<bool>.Fail("Fitting room session not found.");

                var alreadySubmitted = await _context.FitFeedbacks
                    .AnyAsync(f => f.UserId == request.UserId && f.FittingRoomSessionId == session.FittingRoomSessionId);

                if (alreadySubmitted)
                    return ServiceResult<bool>.Fail("You already submitted fit feedback for this fitting session.");

                request.FitRecommendationResultId ??= session.FitRecommendationResultId;
                request.VariantId ??= session.SelectedVariantId;
                request.SelectedSize ??= session.SelectedSize;
            }

            Order? order = null;
            if (request.OrderId.HasValue)
            {
                order = await _context.Orders
                    .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.Variant)
                    .FirstOrDefaultAsync(o => o.OrderId == request.OrderId.Value && o.UserId == request.UserId);

                if (order == null)
                    return ServiceResult<bool>.Fail("Order not found.");

                if (order.Status is not (OrderStatus.Delivered or OrderStatus.Completed))
                    return ServiceResult<bool>.Fail("Fit feedback is available after the order is delivered.");

                var matchingDetails = order.OrderDetails
                    .Where(d => d.Variant.ProductId == request.ProductId)
                    .ToList();

                if (request.VariantId.HasValue)
                    matchingDetails = matchingDetails.Where(d => d.VariantId == request.VariantId.Value).ToList();

                if (!matchingDetails.Any())
                    return ServiceResult<bool>.Fail("This product was not found in the delivered order.");

                var detail = matchingDetails.First();
                request.VariantId ??= detail.VariantId;
                request.SelectedSize ??= detail.Size;

                var alreadySubmitted = await _context.FitFeedbacks
                    .AnyAsync(f =>
                        f.UserId == request.UserId &&
                        f.OrderId == order.OrderId &&
                        f.VariantId == request.VariantId);

                if (alreadySubmitted)
                    return ServiceResult<bool>.Fail("You already submitted fit feedback for this ordered item.");
            }

            if (!request.FittingRoomSessionId.HasValue && !request.OrderId.HasValue)
                return ServiceResult<bool>.Fail("Fit feedback must be linked to a fitting session or delivered order.");

            if (request.FitRecommendationResultId.HasValue)
            {
                var recommendationExists = await _context.FitRecommendationResults.AnyAsync(r =>
                    r.FitRecommendationResultId == request.FitRecommendationResultId.Value &&
                    r.UserId == request.UserId &&
                    r.ProductId == request.ProductId);

                if (!recommendationExists)
                    return ServiceResult<bool>.Fail("Fit recommendation not found.");
            }

            if (request.VariantId.HasValue)
            {
                var variantMatches = await _context.ProductVariants.AnyAsync(v =>
                    v.VariantId == request.VariantId.Value &&
                    v.ProductId == request.ProductId);

                if (!variantMatches)
                    return ServiceResult<bool>.Fail("Variant does not match this product.");
            }

            _context.FitFeedbacks.Add(new FitFeedback
            {
                UserId = request.UserId,
                ProductId = request.ProductId,
                OrderId = request.OrderId,
                VariantId = request.VariantId,
                FittingRoomSessionId = request.FittingRoomSessionId,
                FitRecommendationResultId = request.FitRecommendationResultId,
                SelectedSize = string.IsNullOrWhiteSpace(request.SelectedSize) ? null : request.SelectedSize.Trim(),
                OverallFeedback = request.OverallFeedback,
                ChestFeedback = request.ChestFeedback,
                WaistFeedback = request.WaistFeedback,
                HipFeedback = request.HipFeedback,
                Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true, "Thank you. Your fit feedback will improve future recommendations.");
        }

        public async Task<ServiceResult<List<FitFeedback>>> GetForOrderAsync(int userId, int orderId)
        {
            var feedbacks = await _context.FitFeedbacks
                .AsNoTracking()
                .Where(f => f.UserId == userId && f.OrderId == orderId)
                .ToListAsync();

            return ServiceResult<List<FitFeedback>>.Ok(feedbacks);
        }

        public async Task<ServiceResult<FitFeedback?>> GetForSessionAsync(int userId, int fittingRoomSessionId)
        {
            var feedback = await _context.FitFeedbacks
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.UserId == userId && f.FittingRoomSessionId == fittingRoomSessionId);

            return ServiceResult<FitFeedback?>.Ok(feedback);
        }
    }
}
