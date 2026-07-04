using AspNetCoreAIMemory.Models;
using AspNetCoreAIMemory.Services;
using OpenAI.Chat;

namespace AspNetCoreAIMemory.Tests;

public class PromptBuilderTests
{
    private readonly PromptBuilder _sut = new(NullLogger<PromptBuilder>.Instance);

    [Fact]
    public void BuildPrompt_WithEmptyContext_ReturnsSystemAndUserMessages()
    {
        var context = new MemoryContext();
        var (messages, tokens) = _sut.BuildPrompt("Hello", context);

        Assert.Equal(2, messages.Count);
        Assert.IsType<SystemChatMessage>(messages[0]);
        Assert.IsType<UserChatMessage>(messages[1]);
        Assert.True(tokens > 0);
    }

    [Fact]
    public void BuildPrompt_WithSummary_IncludesExtraSystemMessage()
    {
        var context = new MemoryContext
        {
            Summary = new ConversationSummary
            {
                Summary = "User discussed ASP.NET Core",
                KeyTopics = "[\"ASP.NET Core\"]"
            }
        };

        var (messages, _) = _sut.BuildPrompt("Tell me more", context);

        // system (profile) + system (summary) + user
        Assert.Equal(3, messages.Count);
        Assert.IsType<SystemChatMessage>(messages[1]);
    }

    [Fact]
    public void BuildPrompt_WithMemories_IncludesMemorySystemMessage()
    {
        var context = new MemoryContext
        {
            RelevantMemories =
            [
                new MemoryRecord { Content = "User prefers C#" }
            ]
        };

        var (messages, _) = _sut.BuildPrompt("What do I use?", context);

        // system + system(memories) + user
        Assert.Equal(3, messages.Count);
        Assert.IsType<SystemChatMessage>(messages[1]);
    }

    [Fact]
    public void BuildPrompt_WithRecentMessages_IncludesConversationHistory()
    {
        var context = new MemoryContext
        {
            RecentMessages =
            [
                new Models.ChatMessage { Role = "user", Content = "Hi" },
                new Models.ChatMessage { Role = "assistant", Content = "Hello" }
            ]
        };

        var (messages, _) = _sut.BuildPrompt("Next", context);

        // system + user(Hi) + assistant(Hello) + user(Next)
        Assert.Equal(4, messages.Count);
        Assert.IsType<AssistantChatMessage>(messages[2]);
        Assert.IsType<UserChatMessage>(messages[3]);
    }
}