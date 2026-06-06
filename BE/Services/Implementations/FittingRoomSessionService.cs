using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;

namespace Services.Implementations
{
    public class FittingRoomSessionService : IFittingRoomSessionService
    {
        private readonly AppDbContext _context;

        public FittingRoomSessionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<FittingRoomSession>>> GetHistoryAsync(int userId)
        {
            var sessions = await _context.FittingRoomSessions
                .Include(s => s.Product)
                    .ThenInclude(p => p.Category)
                .Include(s => s.FitRecommendationResult)
                .Include(s => s.TryOnResult)
                .Include(s => s.SelectedVariant)
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .Take(20)
                .AsNoTracking()
                .ToListAsync();

            return ServiceResult<List<FittingRoomSession>>.Ok(sessions);
        }

        public async Task<ServiceResult<FittingRoomSession>> GetSessionAsync(int userId, int fittingRoomSessionId)
        {
            var session = await _context.FittingRoomSessions
                .Include(s => s.Product)
                    .ThenInclude(p => p.Category)
                .Include(s => s.Product)
                    .ThenInclude(p => p.FitProfile)
                .Include(s => s.Product)
                    .ThenInclude(p => p.Images)
                .Include(s => s.Product)
                    .ThenInclude(p => p.Variants)
                .Include(s => s.FitRecommendationResult)
                .Include(s => s.TryOnResult)
                .Include(s => s.SelectedVariant)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.FittingRoomSessionId == fittingRoomSessionId && s.UserId == userId);

            return session == null
                ? ServiceResult<FittingRoomSession>.Fail("Fitting room session not found.")
                : ServiceResult<FittingRoomSession>.Ok(session);
        }

        public async Task<ServiceResult<FittingRoomSession>> EnsureStartedAsync(int userId, int productId)
        {
            var productExists = await _context.Products.AnyAsync(p => p.ProductId == productId && p.Status == ProductStatus.Active);
            if (!productExists)
                return ServiceResult<FittingRoomSession>.Fail("Product not found.");

            var session = await FindOpenSessionAsync(userId, productId, null);
            if (session == null)
            {
                session = new FittingRoomSession
                {
                    UserId = userId,
                    ProductId = productId,
                    Status = FittingRoomSessionStatus.Started,
                    CreatedAt = DateTime.UtcNow
                };
                _context.FittingRoomSessions.Add(session);
                await _context.SaveChangesAsync();
            }

            return ServiceResult<FittingRoomSession>.Ok(session);
        }

        public async Task<ServiceResult<FittingRoomSession>> MarkNeedBodyMeasurementAsync(int userId, int productId)
        {
            var sessionResult = await EnsureStartedAsync(userId, productId);
            if (!sessionResult.Success || sessionResult.Data == null)
                return sessionResult;

            var session = await _context.FittingRoomSessions
                .FirstAsync(s => s.FittingRoomSessionId == sessionResult.Data.FittingRoomSessionId);

            session.Status = FittingRoomSessionStatus.NeedBodyMeasurement;
            session.CompletedAt = null;
            await _context.SaveChangesAsync();

            return ServiceResult<FittingRoomSession>.Ok(session, "Body measurements are required before fitting.");
        }

        public async Task<bool> HasRequiredBodyMeasurementsAsync(int userId)
        {
            return await _context.UserBodyMeasurements
                .AnyAsync(m => m.UserId == userId && m.Chest.HasValue && m.Waist.HasValue && m.Hip.HasValue);
        }

        public async Task<ServiceResult<FittingRoomSession>> RecordFitAnalyzedAsync(int userId, int productId, int fitRecommendationResultId)
        {
            var recommendation = await _context.FitRecommendationResults
                .FirstOrDefaultAsync(r =>
                    r.FitRecommendationResultId == fitRecommendationResultId &&
                    r.UserId == userId &&
                    r.ProductId == productId);

            if (recommendation == null)
                return ServiceResult<FittingRoomSession>.Fail("Fit recommendation not found for this fitting room session.");

            var session = await FindOpenSessionAsync(userId, productId, fitRecommendationResultId);
            if (session == null)
            {
                session = new FittingRoomSession
                {
                    UserId = userId,
                    ProductId = productId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.FittingRoomSessions.Add(session);
            }

            session.FitRecommendationResultId = recommendation.FitRecommendationResultId;
            session.SelectedSize = recommendation.RecommendedSize;
            session.SelectedVariantId = recommendation.RecommendedVariantId;
            session.Status = FittingRoomSessionStatus.FitAnalyzed;
            session.CompletedAt = null;

            await _context.SaveChangesAsync();
            return ServiceResult<FittingRoomSession>.Ok(session, "Fitting room session updated with fit analysis.");
        }

        public async Task<ServiceResult<FittingRoomSession>> RecordTryOnAsync(int userId, int productId, int tryOnResultId, int? fitRecommendationResultId = null)
        {
            var tryOnResult = await _context.TryOnResults
                .FirstOrDefaultAsync(t =>
                    t.TryOnResultId == tryOnResultId &&
                    t.UserId == userId &&
                    t.ProductId == productId);

            if (tryOnResult == null)
                return ServiceResult<FittingRoomSession>.Fail("Try-on result not found for this fitting room session.");

            FitRecommendationResult? recommendation = null;
            if (fitRecommendationResultId.HasValue)
            {
                recommendation = await _context.FitRecommendationResults
                    .FirstOrDefaultAsync(r =>
                        r.FitRecommendationResultId == fitRecommendationResultId.Value &&
                        r.UserId == userId &&
                        r.ProductId == productId);

                if (recommendation == null)
                    return ServiceResult<FittingRoomSession>.Fail("Fit recommendation not found for this fitting room session.");
            }

            var session = await _context.FittingRoomSessions
                .FirstOrDefaultAsync(s =>
                    s.UserId == userId &&
                    s.ProductId == productId &&
                    s.TryOnResultId == tryOnResultId);

            session ??= await FindOpenSessionAsync(userId, productId, fitRecommendationResultId);
            if (session == null)
            {
                session = new FittingRoomSession
                {
                    UserId = userId,
                    ProductId = productId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.FittingRoomSessions.Add(session);
            }

            session.FitRecommendationResultId = recommendation?.FitRecommendationResultId ?? session.FitRecommendationResultId;
            session.TryOnResultId = tryOnResult.TryOnResultId;
            session.SelectedSize = recommendation?.RecommendedSize ?? tryOnResult.RecommendedSize ?? session.SelectedSize;
            session.SelectedVariantId = recommendation?.RecommendedVariantId ?? session.SelectedVariantId;
            session.Status = MapTryOnStatus(tryOnResult.Status);
            session.CompletedAt = session.Status is FittingRoomSessionStatus.Completed or FittingRoomSessionStatus.Failed
                ? tryOnResult.CompletedAt ?? DateTime.UtcNow
                : null;

            await _context.SaveChangesAsync();
            return ServiceResult<FittingRoomSession>.Ok(session, "Fitting room session updated with try-on result.");
        }

        private async Task<FittingRoomSession?> FindOpenSessionAsync(int userId, int productId, int? fitRecommendationResultId)
        {
            var query = _context.FittingRoomSessions
                .Where(s =>
                    s.UserId == userId &&
                    s.ProductId == productId &&
                    s.Status != FittingRoomSessionStatus.Completed &&
                    s.Status != FittingRoomSessionStatus.Failed &&
                    s.Status != FittingRoomSessionStatus.Abandoned);

            if (fitRecommendationResultId.HasValue)
                query = query.Where(s => s.FitRecommendationResultId == fitRecommendationResultId.Value || s.FitRecommendationResultId == null);

            return await query
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();
        }

        private static FittingRoomSessionStatus MapTryOnStatus(TryOnStatus status)
        {
            return status switch
            {
                TryOnStatus.Completed => FittingRoomSessionStatus.Completed,
                TryOnStatus.Failed => FittingRoomSessionStatus.Failed,
                _ => FittingRoomSessionStatus.TryOnProcessing
            };
        }
    }
}
