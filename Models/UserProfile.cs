namespace AspNetCoreAIMemory.Models;

public class UserProfile
{
    public string UserId { get; set; } = string.Empty;
    public string Preferences { get; set; } = "{}";
    public string Skills { get; set; } = "[]";
    public string Technologies { get; set; } = "[]";
    public string Interests { get; set; } = "[]";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}