namespace AspNetCoreAIMemory.Models;

public class ChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public string ConversationId { get; set; } = string.Empty;
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int MemoriesRetrieved { get; set; }
    public bool UsedSummary { get; set; }
}