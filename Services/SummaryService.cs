using System.Diagnostics;
using System.Text.Json;
using AspNetCoreAIMemory.Configuration;
using AspNetCoreAIMemory.Models;
using AspNetCoreAIMemory.Storage;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using ChatMessage = AspNetCoreAIMemory.Models.ChatMessage;

namespace AspNetCoreAIMemory.Services;

public class SummaryService
{
    private readonly ChatClient _client;
    private readonly ConversationRepository _repo;
    private readonly ILogger<SummaryService> _logger;

    public SummaryService(IOptions<OpenAIOptions> options, ConversationRepository repo, ILogger<SummaryService> logger)
    {
        _client = new ChatClient(options.Value.ChatModel, options.Value.ApiKey);
        _repo = repo;
        _logger = logger;
    }

    public async Task<ConversationSummary> GenerateSummaryAsync(string userId, string conversationId, List<ChatMessage> messages)
    {
        var sw = Stopwatch.StartNew();

        var messagesText = string.Join("\n", messages.Select(m => $"{m.Role}: {m.Content}"));

        var prompt = $"""
Summarize this conversation in 3-5 sentences. Extract key topics, decisions, and user preferences.

CONVERSATION:
{messagesText}

SUMMARY (3-5 sentences):
""";

        var result = await _client.CompleteChatAsync(prompt);
        var summary = result.Value.Content[0].Text;

        // ponytail: simple topic extraction via LLM; add NLP parser if structured extraction becomes a requirement
        var topicPrompt = $"Extract 3-5 key topics from this conversation as a JSON array of strings:\n\n{messagesText}\n\nTopics (JSON array):";
        var topicResult = await _client.CompleteChatAsync(topicPrompt);
        var topics = topicResult.Value.Content[0].Text;

        sw.Stop();

        var conversationSummary = new ConversationSummary
        {
            ConversationId = conversationId,
            UserId = userId,
            Summary = summary,
            KeyTopics = topics,
            MessageCount = messages.Count
        };

        await _repo.UpsertSummaryAsync(conversationSummary);

        _logger.LogInformation(
            "Generated summary for {ConversationId} ({Count} msgs) in {Elapsed}ms",
            conversationId, messages.Count, sw.ElapsedMilliseconds);

        return conversationSummary;
    }

    public async Task<ConversationSummary?> GetSummaryAsync(string conversationId)
    {
        return await _repo.GetSummaryAsync(conversationId);
    }

    public async Task UpdateUserProfileAsync(string userId, List<ChatMessage> messages)
    {
        var existing = await _repo.GetUserProfileAsync(userId);
        var profile = existing ?? new UserProfile { UserId = userId };

        var messagesText = string.Join("\n", messages.Select(m => $"{m.Role}: {m.Content}"));

        var prompt = $$"""
From this conversation, extract user preferences, skills, technologies mentioned, and interests.
Return as JSON:
{"preferences": {}, "skills": [], "technologies": [], "interests": []}

CONVERSATION:
{{messagesText}}

JSON:
""";

        var result = await _client.CompleteChatAsync(prompt);
        var json = result.Value.Content[0].Text;

        try
        {
            var extracted = JsonSerializer.Deserialize<UserProfileExtract>(json);
            if (extracted != null)
            {
                profile.Preferences = JsonSerializer.Serialize(extracted.Preferences);
                profile.Skills = JsonSerializer.Serialize(extracted.Skills);
                profile.Technologies = JsonSerializer.Serialize(extracted.Technologies);
                profile.Interests = JsonSerializer.Serialize(extracted.Interests);
                await _repo.UpsertUserProfileAsync(profile);
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse user profile from LLM response for user {UserId}", userId);
        }
    }

    private record UserProfileExtract(
        Dictionary<string, string> Preferences,
        List<string> Skills,
        List<string> Technologies,
        List<string> Interests);
}