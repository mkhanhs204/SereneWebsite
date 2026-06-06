using System.Text.Json;
using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class AiAdvisorService : IAiAdvisorService
    {
        private readonly AppDbContext _context;
        private readonly IAiAdvisorContextBuilder _contextBuilder;
        private readonly IAiChatProvider _chatProvider;
        private readonly ILogger<AiAdvisorService> _logger;

        public AiAdvisorService(
            AppDbContext context,
            IAiAdvisorContextBuilder contextBuilder,
            IAiChatProvider chatProvider,
            ILogger<AiAdvisorService> logger)
        {
            _context = context;
            _contextBuilder = contextBuilder;
            _chatProvider = chatProvider;
            _logger = logger;
        }

        public async Task<ServiceResult<AiAdvisorConversationView>> GetFittingRoomConversationAsync(int userId, int fittingRoomSessionId)
        {
            var session = await _context.FittingRoomSessions
                .AsNoTracking()
                .Include(s => s.Product)
                .FirstOrDefaultAsync(s => s.FittingRoomSessionId == fittingRoomSessionId && s.UserId == userId);

            if (session == null)
                return ServiceResult<AiAdvisorConversationView>.Fail("Fitting room session not found.");

            var conversation = await GetOrCreateConversationAsync(userId, session.ProductId, fittingRoomSessionId, null);
            return ServiceResult<AiAdvisorConversationView>.Ok(await LoadConversationViewAsync(conversation.AiAdvisorConversationId));
        }

        public async Task<ServiceResult<AiAdvisorResponse>> AskAsync(AiAdvisorAskRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return ServiceResult<AiAdvisorResponse>.Fail("Please enter a question for the AI advisor.");

            var conversation = await ResolveConversationAsync(request);
            if (conversation == null)
                return ServiceResult<AiAdvisorResponse>.Fail("AI advisor conversation not found.");

            var contextResult = conversation.FittingRoomSessionId.HasValue
                ? await _contextBuilder.BuildForFittingRoomSessionAsync(request.UserId, conversation.FittingRoomSessionId.Value)
                : conversation.ProductId.HasValue
                    ? await _contextBuilder.BuildForProductAsync(request.UserId, conversation.ProductId.Value)
                    : ServiceResult<AiAdvisorContext>.Fail("This conversation is not linked to a product or fitting room session.");

            if (!contextResult.Success || contextResult.Data == null)
                return ServiceResult<AiAdvisorResponse>.Fail(contextResult.Message);

            var history = await _context.AiAdvisorMessages
                .AsNoTracking()
                .Where(m => m.AiAdvisorConversationId == conversation.AiAdvisorConversationId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            var userMessage = new AiAdvisorMessage
            {
                AiAdvisorConversationId = conversation.AiAdvisorConversationId,
                Role = AiAdvisorMessageRole.User,
                Content = request.Message.Trim()
            };

            _context.AiAdvisorMessages.Add(userMessage);
            await _context.SaveChangesAsync();

            var providerResult = await _chatProvider.GenerateAsync(contextResult.Data, history, userMessage.Content);
            var response = providerResult.Data ?? new AiAdvisorResponse
            {
                Answer = contextResult.Data.FallbackAnswer ?? "Mình chưa thể trả lời ngay lúc này.",
                UsedFallback = true
            };

            response.ConversationId = conversation.AiAdvisorConversationId;

            _context.AiAdvisorMessages.Add(new AiAdvisorMessage
            {
                AiAdvisorConversationId = conversation.AiAdvisorConversationId,
                Role = AiAdvisorMessageRole.Assistant,
                Content = response.Answer,
                MetadataJson = JsonSerializer.Serialize(new
                {
                    response.RecommendedSize,
                    response.Confidence,
                    response.UsedFallback,
                    response.SuggestedActions,
                    response.Warnings,
                    ProviderMessage = providerResult.Message
                })
            });

            conversation.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("AI advisor answered conversation {ConversationId} for user {UserId}.", conversation.AiAdvisorConversationId, request.UserId);
            return ServiceResult<AiAdvisorResponse>.Ok(response, providerResult.Message);
        }

        private async Task<AiAdvisorConversation?> ResolveConversationAsync(AiAdvisorAskRequest request)
        {
            if (request.ConversationId.HasValue)
            {
                return await _context.AiAdvisorConversations
                    .FirstOrDefaultAsync(c => c.AiAdvisorConversationId == request.ConversationId.Value && c.UserId == request.UserId);
            }

            return await GetOrCreateConversationAsync(
                request.UserId,
                request.ProductId,
                request.FittingRoomSessionId,
                request.OrderId);
        }

        private async Task<AiAdvisorConversation> GetOrCreateConversationAsync(int userId, int? productId, int? fittingRoomSessionId, int? orderId)
        {
            var query = _context.AiAdvisorConversations.Where(c => c.UserId == userId);

            if (fittingRoomSessionId.HasValue)
                query = query.Where(c => c.FittingRoomSessionId == fittingRoomSessionId.Value);
            else if (productId.HasValue)
                query = query.Where(c => c.ProductId == productId.Value && c.FittingRoomSessionId == null && c.OrderId == null);
            else if (orderId.HasValue)
                query = query.Where(c => c.OrderId == orderId.Value);

            var conversation = await query.OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt).FirstOrDefaultAsync();
            if (conversation != null)
                return conversation;

            conversation = new AiAdvisorConversation
            {
                UserId = userId,
                ProductId = productId,
                FittingRoomSessionId = fittingRoomSessionId,
                OrderId = orderId,
                Title = "AI Fit Advisor",
                UpdatedAt = DateTime.UtcNow
            };

            _context.AiAdvisorConversations.Add(conversation);
            await _context.SaveChangesAsync();
            return conversation;
        }

        private async Task<AiAdvisorConversationView> LoadConversationViewAsync(int conversationId)
        {
            var conversation = await _context.AiAdvisorConversations
                .AsNoTracking()
                .Include(c => c.Messages.OrderBy(m => m.CreatedAt))
                .FirstAsync(c => c.AiAdvisorConversationId == conversationId);

            return new AiAdvisorConversationView
            {
                Conversation = conversation,
                Messages = conversation.Messages.OrderBy(m => m.CreatedAt).ToList()
            };
        }
    }
}
