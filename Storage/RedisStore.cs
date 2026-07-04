using System.Text.Json;
using AspNetCoreAIMemory.Models;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using AspNetCoreAIMemory.Configuration;

namespace AspNetCoreAIMemory.Storage;

// ponytail: single Redis multiplexer per process; add connection pooling only if latency measurements show queue buildup
public class RedisStore : IDisposable
{
    private readonly ConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private readonly int _messageExpiryHours;
    private readonly int _sessionExpiryHours;

    public RedisStore(IOptions<RedisOptions> options)
    {
        var opts = options.Value;
        _redis = ConnectionMultiplexer.Connect(opts.ConnectionString);
        _db = _redis.GetDatabase();
        _messageExpiryHours = opts.MessageExpiryHours;
        _sessionExpiryHours = opts.SessionExpiryHours;
    }

    public async Task PushMessageAsync(string conversationId, ChatMessage message)
    {
        var key = $"conv:{conversationId}:messages";
        var json = JsonSerializer.Serialize(message);
        await _db.ListRightPushAsync(key, json);
        await _db.KeyExpireAsync(key, TimeSpan.FromHours(_messageExpiryHours));
    }

    public async Task<List<ChatMessage>> GetRecentMessagesAsync(string conversationId, int count = 20)
    {
        var key = $"conv:{conversationId}:messages";
        var entries = await _db.ListRangeAsync(key, -count, -1);
        return entries.Select(e => JsonSerializer.Deserialize<ChatMessage>(e!)!)
                      .Where(m => m != null && !m.IsArchived)
                      .ToList();
    }

    public async Task<List<ChatMessage>> GetAllMessagesAsync(string conversationId)
    {
        var key = $"conv:{conversationId}:messages";
        var entries = await _db.ListRangeAsync(key);
        return entries.Select(e => JsonSerializer.Deserialize<ChatMessage>(e!)!)
                      .Where(m => m != null)
                      .ToList()!;
    }

    public async Task ArchiveMessagesAsync(string conversationId)
    {
        var key = $"conv:{conversationId}:messages";
        var entries = await _db.ListRangeAsync(key);
        foreach (var entry in entries)
        {
            var msg = JsonSerializer.Deserialize<ChatMessage>(entry!);
            if (msg != null)
            {
                msg.IsArchived = true;
                // ponytail: rewriting each entry; if conv size grows past 5K msgs, switch to a Lua script
                await _db.ListSetByIndexAsync(key, Array.IndexOf(entries.ToArray(), entry), JsonSerializer.Serialize(msg));
            }
        }
    }

    public async Task<bool> DeleteConversationAsync(string conversationId)
    {
        return await _db.KeyDeleteAsync($"conv:{conversationId}:messages");
    }

    public async Task SetUserProfileAsync(string userId, string profileJson)
    {
        await _db.StringSetAsync($"user:{userId}:profile", profileJson, TimeSpan.FromHours(_sessionExpiryHours));
    }

    public async Task<string?> GetUserProfileAsync(string userId)
    {
        return await _db.StringGetAsync($"user:{userId}:profile");
    }

    public async Task SetCacheAsync(string key, string value, TimeSpan? expiry = null)
    {
        await _db.StringSetAsync(key, value, expiry ?? TimeSpan.FromMinutes(10));
    }

    public async Task<string?> GetCacheAsync(string key)
    {
        return await _db.StringGetAsync(key);
    }

    public void Dispose()
    {
        _redis?.Dispose();
    }
}