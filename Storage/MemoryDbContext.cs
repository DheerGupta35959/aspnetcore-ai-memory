using AspNetCoreAIMemory.Models;
using Microsoft.EntityFrameworkCore;

namespace AspNetCoreAIMemory.Storage;

public class MemoryDbContext : DbContext
{
    public MemoryDbContext(DbContextOptions<MemoryDbContext> options) : base(options) { }

    public DbSet<MemoryRecord> MemoryRecords => Set<MemoryRecord>();
    public DbSet<ConversationSummary> ConversationSummaries => Set<ConversationSummary>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MemoryRecord>(entity =>
        {
            entity.ToTable("memory_records");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content).HasColumnType("text");
            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.UserId).HasMaxLength(100);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.ExpiresAt);
        });

        modelBuilder.Entity<ConversationSummary>(entity =>
        {
            entity.ToTable("conversation_summaries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Summary).HasColumnType("text");
            entity.Property(e => e.KeyTopics).HasColumnType("text");
            entity.Property(e => e.ConversationId).HasMaxLength(100);
            entity.Property(e => e.UserId).HasMaxLength(100);
            entity.HasIndex(e => e.ConversationId);
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("user_profiles");
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.UserId).HasMaxLength(100);
        });
    }
}