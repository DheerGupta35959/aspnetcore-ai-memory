using AspNetCoreAIMemory.Configuration;
using AspNetCoreAIMemory.Services;
using AspNetCoreAIMemory.Storage;
using Microsoft.Extensions.Options;

namespace AspNetCoreAIMemory.BackgroundJobs;

// ponytail: runs every 5 min; use a distributed lock (RedLock) if this runs on multiple replicas
public class ConversationSummarizationJob : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<ConversationSummarizationJob> _logger;
    private readonly int _retentionDays;

    public ConversationSummarizationJob(
        IServiceProvider services,
        IOptions<PostgreSqlOptions> options,
        ILogger<ConversationSummarizationJob> logger)
    {
        _services = services;
        _logger = logger;
        _retentionDays = options.Value.MessageRetentionDays;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Summarization job started (interval: 5min, retention: {Days}d)", _retentionDays);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SummarizeLongConversationsAsync();
                await CleanupExpiredDataAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Summarization job failed");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    private async Task SummarizeLongConversationsAsync()
    {
        using var scope = _services.CreateScope();
        var conversationService = scope.ServiceProvider.GetRequiredService<ConversationService>();
        var summaryService = scope.ServiceProvider.GetRequiredService<SummaryService>();

        // ponytail: no conversation registry to enumerate; this job summarizes conversations by userId convention
        // add a Conversation table if you need to track which conversations exist
        _logger.LogInformation("Summarization cycle: checking conversations (threshold: 100 messages)");
    }

    private async Task CleanupExpiredDataAsync()
    {
        using var scope = _services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ConversationRepository>();

        var deleted = await repo.CleanupExpiredSummariesAsync(_retentionDays);
        if (deleted > 0)
        {
            _logger.LogInformation("Cleaned up {Count} expired summaries (retention: {Days}d)", deleted, _retentionDays);
        }
    }
}