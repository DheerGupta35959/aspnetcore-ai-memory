using AspNetCoreAIMemory.Models;
using AspNetCoreAIMemory.Storage;

namespace AspNetCoreAIMemory.Tests;

public class SummaryServiceTests
{
    [Fact]
    public void ConversationSummary_Defaults()
    {
        var summary = new ConversationSummary
        {
            ConversationId = "conv1",
            UserId = "user1",
            Summary = "Test"
        };

        Assert.Equal("conv1", summary.ConversationId);
        Assert.Equal("Test", summary.Summary);
        Assert.True(summary.MessageCount >= 0);
    }

    [Fact]
    public void UserProfile_Defaults()
    {
        var profile = new UserProfile { UserId = "user1" };

        Assert.Equal("{}", profile.Preferences);
        Assert.Equal("[]", profile.Skills);
        Assert.Equal("[]", profile.Technologies);
        Assert.Equal("[]", profile.Interests);
    }
}