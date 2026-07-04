namespace AspNetCoreAIMemory.Models;

public class ChatRequest
{
    public string UserId { get; set; } = string.Empty;
    public string ConversationId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IncludeMemory { get; set; } = true;
}