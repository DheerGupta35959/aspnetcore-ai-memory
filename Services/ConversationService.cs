using AspNetCoreAIMemory.Models;
using AspNetCoreAIMemory.Storage;

namespace AspNetCoreAIMemory.Services;

public class ConversationService
{
    private readonly RedisStore _redis;
    private readonly ConversationRepository _repo;
    private readonly ILogger<ConversationService> _logger;

    public ConversationService(RedisStore redis, ConversationRepository repo, ILogger<ConversationService> logger)
    {
        _redis = redis;
        _repo = repo;
        _logger = logger;
    }

    public async Task<ChatMessage> AddMessageAsync(string userId, string conversationId, string role, string content)
    {
        var message = new ChatMessage
        {
            UserId = userId,
            ConversationId = conversationId,
            Role = role,
            Content = content
        };

        await _redis.PushMessageAsync(conversationId, message);
        return message;
    }

    public async Task<List<ChatMessage>> GetRecentMessagesAsync(string conversationId, int count = 20)
    {
        return await _redis.GetRecentMessagesAsync(conversationId, count);
    }

    public async Task<List<ChatMessage>> GetAllMessagesAsync(string conversationId)
    {
        return await _redis.GetAllMessagesAsync(conversationId);
    }

    public async Task<bool> DeleteConversationAsync(string conversationId)
    {
        _logger.LogInformation("Deleting conversation {ConversationId}", conversationId);
        return await _redis.DeleteConversationAsync(conversationId);
    }

    public async Task ArchiveMessagesAsync(string conversationId)
    {
        _logger.LogInformation("Archiving messages for conversation {ConversationId}", conversationId);
        await _redis.ArchiveMessagesAsync(conversationId);
    }
}