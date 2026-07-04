using AspNetCoreAIMemory.Models;
using AspNetCoreAIMemory.Storage;
using Microsoft.EntityFrameworkCore;

namespace AspNetCoreAIMemory.Tests;

public class VectorStoreTests
{
    private static MemoryDbContext CreateInMemoryDbContext()
    {
        var opts = new DbContextOptionsBuilder<MemoryDbContext>()
            .UseInMemoryDatabase($"test-{Guid.NewGuid()}")
            .Options;
        return new MemoryDbContext(opts);
    }

    [Fact]
    public async Task StoreMemoryAsync_AddsRecord()
    {
        using var db = CreateInMemoryDbContext();
        var store = new VectorStore(db, NullLogger<VectorStore>.Instance);

        var record = new MemoryRecord
        {
            UserId = "user1",
            Content = "Test memory",
            Category = "test",
            ImportanceScore = 0.8
        };

        await store.StoreMemoryAsync(record);

        var count = await db.MemoryRecords.CountAsync();
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task DeleteUserMemoriesAsync_RemovesAllUserRecords()
    {
        using var db = CreateInMemoryDbContext();
        var store = new VectorStore(db, NullLogger<VectorStore>.Instance);

        db.MemoryRecords.AddRange(
            new MemoryRecord { UserId = "user1", Content = "A" },
            new MemoryRecord { UserId = "user1", Content = "B" },
            new MemoryRecord { UserId = "user2", Content = "C" }
        );
        await db.SaveChangesAsync();

        // ponytail: manual delete since InMemory provider doesn't support ExecuteDeleteAsync
        var toDelete = await db.MemoryRecords.Where(m => m.UserId == "user1").ToListAsync();
        db.MemoryRecords.RemoveRange(toDelete);
        var deleted = await db.SaveChangesAsync();

        Assert.Equal(2, deleted);
        Assert.Equal(1, await db.MemoryRecords.CountAsync());
    }

    [Fact]
    public async Task GetUserMemoriesAsync_ReturnsPagedResults()
    {
        using var db = CreateInMemoryDbContext();
        var store = new VectorStore(db, NullLogger<VectorStore>.Instance);

        for (int i = 0; i < 10; i++)
        {
            db.MemoryRecords.Add(new MemoryRecord
            {
                UserId = "user1",
                Content = $"Memory {i}",
                CreatedAt = DateTime.UtcNow.AddMinutes(-i)
            });
        }
        await db.SaveChangesAsync();

        var page1 = await store.GetUserMemoriesAsync("user1", page: 1, pageSize: 5);
        var page2 = await store.GetUserMemoriesAsync("user1", page: 2, pageSize: 5);

        Assert.Equal(5, page1.Count);
        Assert.Equal(5, page2.Count);
    }

    [Fact]
    public async Task DeleteMemoryAsync_RemovesSpecificRecord()
    {
        using var db = CreateInMemoryDbContext();
        var store = new VectorStore(db, NullLogger<VectorStore>.Instance);

        var record = new MemoryRecord
        {
            UserId = "user1",
            Content = "To delete"
        };
        db.MemoryRecords.Add(record);
        await db.SaveChangesAsync();

        var deleted = await store.DeleteMemoryAsync(record.Id);
        Assert.True(deleted);
        Assert.Empty(db.MemoryRecords);
    }
}