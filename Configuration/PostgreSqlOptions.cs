namespace AspNetCoreAIMemory.Configuration;

public class PostgreSqlOptions
{
    public const string Section = "PostgreSQL";
    public string ConnectionString { get; set; } = "Host=localhost;Database=aimemory;Username=postgres;Password=postgres";
    public int SummaryExpiryDays { get; set; } = 365;
    public int MessageRetentionDays { get; set; } = 30;
}