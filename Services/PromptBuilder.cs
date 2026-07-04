using AspNetCoreAIMemory.Models;
using OpenAI.Chat;

namespace AspNetCoreAIMemory.Services;

public class PromptBuilder
{
    private readonly ILogger<PromptBuilder> _logger;

    // ponytail: fixed token budget; make configurable if models with different context windows are added
    private const int MaxPromptTokens = 8000;
    private const int SafetyBuffer = 500;

    public PromptBuilder(ILogger<PromptBuilder> logger)
    {
        _logger = logger;
    }

    public (List<OpenAI.Chat.ChatMessage> messages, int totalTokens) BuildPrompt(
        string userMessage, MemoryContext context, string systemPrompt = "")
    {
        var messages = new List<OpenAI.Chat.ChatMessage>();
        var estimatedTokens = 0;

        // 1. System prompt with user profile
        var systemContent = BuildSystemPrompt(systemPrompt, context.UserProfile);
        messages.Add(new SystemChatMessage(systemContent));
        estimatedTokens += EstimateTokens(systemContent);

        // 2. Conversation summary (if available)
        if (context.Summary != null && !string.IsNullOrEmpty(context.Summary.Summary))
        {
            var summaryText = $"[Previous conversation summary: {context.Summary.Summary}]";
            if (context.Summary.KeyTopics != null)
                summaryText += $"\n[Key topics: {context.Summary.KeyTopics}]";

            messages.Add(new SystemChatMessage(summaryText));
            estimatedTokens += EstimateTokens(summaryText);
        }

        // 3. Relevant semantic memories
        if (context.RelevantMemories.Count > 0)
        {
            var memoriesText = "[Relevant memories from past conversations:\n" +
                string.Join("\n", context.RelevantMemories.Select(m => $"- {m.Content}")) + "]";

            messages.Add(new SystemChatMessage(memoriesText));
            estimatedTokens += EstimateTokens(memoriesText);
        }

        // 4. Recent conversation messages
        foreach (var msg in context.RecentMessages)
        {
            messages.Add(msg.Role == "user"
                ? new UserChatMessage(msg.Content)
                : new AssistantChatMessage(msg.Content));
            estimatedTokens += EstimateTokens(msg.Content);
        }

        // 5. Current question
        messages.Add(new UserChatMessage(userMessage));
        estimatedTokens += EstimateTokens(userMessage);

        _logger.LogInformation(
            "Built prompt: {MsgCount} messages, ~{Tokens} tokens (budget: {Budget})",
            messages.Count, estimatedTokens, MaxPromptTokens);

        return (messages, estimatedTokens);
    }

    private static string BuildSystemPrompt(string basePrompt, UserProfile? profile)
    {
        var prompt = basePrompt;
        if (string.IsNullOrEmpty(prompt))
        {
            prompt = "You are a helpful AI assistant.";
        }

        if (profile != null && profile.Preferences != "{}")
        {
            prompt += $"\n\nUser preferences: {profile.Preferences}";
        }

        return prompt;
    }

    // ponytail: rough 4-char-per-token estimate; switch to actual tokenizer if budget pressure arises
    private static int EstimateTokens(string text) => text.Length / 4 + 1;
}