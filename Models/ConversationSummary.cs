namespace AspNetCoreAIMemory.Models;

public class ConversationSummary
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ConversationId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? KeyTopics { get; set; }
    public int MessageCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // ponytail: flat JSON fields instead of a FK chain; add a separate topic table if query-by-topic becomes a requirement
}