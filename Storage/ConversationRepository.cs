using AspNetCoreAIMemory.Models;
using Microsoft.EntityFrameworkCore;

namespace AspNetCoreAIMemory.Storage;

// ponytail: single table for all conversations; partition by UserId if any single user exceeds 100K rows
public class ConversationRepository
{
    private readonly MemoryDbContext _db;

    public ConversationRepository(MemoryDbContext db)
    {
        _db = db;
    }

    public async Task<ConversationSummary?> GetSummaryAsync(string conversationId)
    {
        return await _db.ConversationSummaries
            .Where(s => s.ConversationId == conversationId)
            .OrderByDescending(s => s.UpdatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task UpsertSummaryAsync(ConversationSummary summary)
    {
        var existing = await _db.ConversationSummaries
            .Where(s => s.ConversationId == summary.ConversationId)
            .OrderByDescending(s => s.UpdatedAt)
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            existing.Summary = summary.Summary;
            existing.KeyTopics = summary.KeyTopics;
            existing.MessageCount = summary.MessageCount;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _db.ConversationSummaries.Add(summary);
        }

        await _db.SaveChangesAsync();
    }

    public async Task<UserProfile?> GetUserProfileAsync(string userId)
    {
        return await _db.UserProfiles.FindAsync(userId);
    }

    public async Task UpsertUserProfileAsync(UserProfile profile)
    {
        var existing = await _db.UserProfiles.FindAsync(profile.UserId);
        if (existing != null)
        {
            existing.Preferences = profile.Preferences;
            existing.Skills = profile.Skills;
            existing.Technologies = profile.Technologies;
            existing.Interests = profile.Interests;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _db.UserProfiles.Add(profile);
        }

        await _db.SaveChangesAsync();
    }

    public async Task<int> CleanupExpiredSummariesAsync(int retentionDays)
    {
        var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
        return await _db.ConversationSummaries
            .Where(s => s.UpdatedAt < cutoff)
            .ExecuteDeleteAsync();
    }
}