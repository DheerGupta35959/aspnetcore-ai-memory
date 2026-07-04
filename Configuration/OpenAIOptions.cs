namespace AspNetCoreAIMemory.Configuration;

public class OpenAIOptions
{
    public const string Section = "OpenAI";
    public string ApiKey { get; set; } = string.Empty;
    public string ChatModel { get; set; } = "gpt-4o";
    public string EmbeddingModel { get; set; } = "text-embedding-3-small";
    public int MaxTokens { get; set; } = 4096;
    public int EmbeddingDimensions { get; set; } = 1536;
}