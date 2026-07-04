namespace AspNetCoreAIMemory.Models;

public class MemoryContext
{
    public List<ChatMessage> RecentMessages { get; set; } = [];
    public List<MemoryRecord> RelevantMemories { get; set; } = [];
    public ConversationSummary? Summary { get; set; }
    public UserProfile? UserProfile { get; set; }
}