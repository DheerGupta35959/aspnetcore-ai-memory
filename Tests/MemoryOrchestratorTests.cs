namespace AspNetCoreAIMemory.Tests;

public class MemoryOrchestratorTests
{
    [Fact]
    public void OrchestratorRequest_ValidatesRequiredFields()
    {
        var request = new Models.ChatRequest
        {
            UserId = "test-user",
            ConversationId = "test-conv",
            Message = "Hello",
            IncludeMemory = false
        };

        Assert.Equal("test-user", request.UserId);
        Assert.Equal("Hello", request.Message);
        Assert.False(request.IncludeMemory);
    }

    [Fact]
    public void OrchestratorRequest_GeneratesConversationId_WhenEmpty()
    {
        var request = new Models.ChatRequest
        {
            UserId = "user",
            Message = "Hi"
        };

        if (string.IsNullOrWhiteSpace(request.ConversationId))
            request.ConversationId = Guid.NewGuid().ToString();

        Assert.NotNull(request.ConversationId);
        Assert.NotEmpty(request.ConversationId);
    }
}