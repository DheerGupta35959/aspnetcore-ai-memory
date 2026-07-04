namespace AspNetCoreAIMemory.Configuration;

public class RedisOptions
{
    public const string Section = "Redis";
    public string ConnectionString { get; set; } = "localhost:6379";
    public int MessageExpiryHours { get; set; } = 24;
    public int SessionExpiryHours { get; set; } = 24;
}