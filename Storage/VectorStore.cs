using AspNetCoreAIMemory.Models;
using Microsoft.EntityFrameworkCore;

namespace AspNetCoreAIMemory.Storage;

// ponytail: EF Core for simplicity; switch to raw Npgsql batch inserts if throughput exceeds 1K embeddings/min
public class VectorStore
{
    private readonly MemoryDbContext _db;
    private readonly ILogger<VectorStore> _logger;

    public VectorStore(MemoryDbContext db, ILogger<VectorStore> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task StoreMemoryAsync(MemoryRecord record)
    {
        if (record.Embedding.Length > 0)
        {
            var vectorStr = "[" + string.Join(",", record.Embedding) + "]";
            await _db.Database.ExecuteSqlRawAsync(
                "INSERT INTO memory_records (id, user_id, content, embedding, category, importance_score, created_at, expires_at, is_deleted) " +
                "VALUES ({0}, {1}, {2}, {3}::vector, {4}, {5}, {6}, {7}, {8})",
                record.Id, record.UserId, record.Content, vectorStr,
                record.Category, record.ImportanceScore, record.CreatedAt,
                record.ExpiresAt ?? (object)DBNull.Value, record.IsDeleted);
        }
        else
        {
            _db.MemoryRecords.Add(record);
            await _db.SaveChangesAsync();
        }
    }

    public async Task StoreMemoriesAsync(IEnumerable<MemoryRecord> records)
    {
        foreach (var record in records)
        {
            await StoreMemoryAsync(record);
        }
    }

    // ponytail: vector passed as string literal; safe since embedding data is application-generated, never user input
    public async Task<List<MemoryRecord>> SearchSimilarAsync(
        string userId, float[] queryEmbedding, int topK = 10, double minSimilarity = 0.7)
    {
        var vectorStr = "[" + string.Join(",", queryEmbedding) + "]";

        var ids = new List<Guid>();
        using var cmd = _db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText = $@"
            SELECT id
            FROM memory_records
            WHERE user_id = @userId
              AND is_deleted = false
              AND (expires_at IS NULL OR expires_at > NOW())
              AND embedding <=> '{vectorStr}'::vector < @threshold
            ORDER BY embedding <=> '{vectorStr}'::vector
            LIMIT @topK";

        var userIdParam = cmd.CreateParameter();
        userIdParam.ParameterName = "@userId";
        userIdParam.Value = userId;
        cmd.Parameters.Add(userIdParam);

        var thresholdParam = cmd.CreateParameter();
        thresholdParam.ParameterName = "@threshold";
        thresholdParam.Value = 1.0 - minSimilarity;
        cmd.Parameters.Add(thresholdParam);

        var topKParam = cmd.CreateParameter();
        topKParam.ParameterName = "@topK";
        topKParam.Value = topK;
        cmd.Parameters.Add(topKParam);

        if (cmd.Connection!.State != System.Data.ConnectionState.Open)
            await cmd.Connection.OpenAsync();

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetGuid(0));
        }

        if (ids.Count == 0) return [];

        var results = await _db.MemoryRecords
            .Where(m => ids.Contains(m.Id))
            .ToListAsync();

        _logger.LogInformation("Vector search for user {UserId} returned {Count} results (topK={TopK}, threshold={Threshold})",
            userId, results.Count, topK, minSimilarity);

        return results;
    }

    // ponytail: hard delete for now; add soft-delete-to-cold-storage if GDPR delete-volume exceeds 1K/day
    public async Task<bool> DeleteMemoryAsync(Guid memoryId)
    {
        var record = await _db.MemoryRecords.FindAsync(memoryId);
        if (record == null) return false;
        _db.MemoryRecords.Remove(record);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<int> DeleteUserMemoriesAsync(string userId)
    {
        return await _db.MemoryRecords.Where(m => m.UserId == userId).ExecuteDeleteAsync();
    }

    public async Task<List<MemoryRecord>> GetUserMemoriesAsync(string userId, int page = 1, int pageSize = 50)
    {
        return await _db.MemoryRecords
            .Where(m => m.UserId == userId && !m.IsDeleted)
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }
}