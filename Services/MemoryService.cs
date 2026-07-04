using AspNetCoreAIMemory.Models;
using AspNetCoreAIMemory.Storage;

namespace AspNetCoreAIMemory.Services;

public class MemoryService
{
    private readonly VectorStore _vectorStore;
    private readonly EmbeddingService _embeddings;
    private readonly ILogger<MemoryService> _logger;

    public MemoryService(VectorStore vectorStore, EmbeddingService embeddings, ILogger<MemoryService> logger)
    {
        _vectorStore = vectorStore;
        _embeddings = embeddings;
        _logger = logger;
    }

    public async Task StoreMemoryAsync(string userId, string content, string category = "general", double importance = 0.5)
    {
        var embedding = await _embeddings.GenerateEmbeddingAsync(content);
        var record = new MemoryRecord
        {
            UserId = userId,
            Content = content,
            Embedding = embedding,
            Category = category,
            ImportanceScore = importance,
            ExpiresAt = category switch
            {
                "session" => DateTime.UtcNow.AddHours(24),
                "preference" => DateTime.UtcNow.AddYears(1),
                _ => null
            }
        };

        await _vectorStore.StoreMemoryAsync(record);
        _logger.LogInformation("Stored memory for user {UserId}: {Category} ({Importance})", userId, category, importance);
    }

    public async Task<List<MemoryRecord>> RetrieveRelevantMemoriesAsync(
        string userId, string query, int topK = 10, double minSimilarity = 0.7)
    {
        var queryEmbedding = await _embeddings.GenerateEmbeddingAsync(query);
        return await _vectorStore.SearchSimilarAsync(userId, queryEmbedding, topK, minSimilarity);
    }

    public async Task<bool> DeleteMemoryAsync(Guid memoryId)
    {
        return await _vectorStore.DeleteMemoryAsync(memoryId);
    }

    public async Task<int> DeleteAllUserMemoriesAsync(string userId)
    {
        _logger.LogInformation("Deleting all memories for user {UserId}", userId);
        return await _vectorStore.DeleteUserMemoriesAsync(userId);
    }

    public async Task<List<MemoryRecord>> GetUserMemoriesAsync(string userId, int page = 1, int pageSize = 50)
    {
        return await _vectorStore.GetUserMemoriesAsync(userId, page, pageSize);
    }

    // ponytail: extracts facts from messages and stores them; tune importance scoring if false-positive rate exceeds 20%
    public async Task ExtractAndStoreMemoriesAsync(string userId, List<ChatMessage> messages)
    {
        var userMessages = messages.Where(m => m.Role == "user").ToList();
        if (userMessages.Count == 0) return;

        foreach (var msg in userMessages.TakeLast(5))
        {
            if (msg.Content.Length > 100)
            {
                await StoreMemoryAsync(userId, msg.Content, "conversation", 0.3);
            }
        }
    }
}