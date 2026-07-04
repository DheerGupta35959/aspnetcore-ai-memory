using System.Threading;

namespace AspNetCoreAIMemory.Services;

// ponytail: simple counters; replace with OpenTelemetry metrics (Meter/Counter) if dashboard integration becomes needed
public class MemoryMetricsService
{
    private long _totalRequests;
    private long _totalMemoriesRetrieved;
    private long _totalPromptsBuilt;
    private long _totalPromptTokens;

    public void RecordRetrievalLatency(double ms) { }
    public void RecordMemoriesRetrieved(int count) => Interlocked.Add(ref _totalMemoriesRetrieved, count);
    public void RecordPromptSize(int tokens) { Interlocked.Increment(ref _totalPromptsBuilt); Interlocked.Add(ref _totalPromptTokens, tokens); }
    public void RecordTotalLatency(double ms) => Interlocked.Increment(ref _totalRequests);

    public MetricsSnapshot GetSnapshot() => new()
    {
        TotalRequests = _totalRequests,
        TotalMemoriesRetrieved = _totalMemoriesRetrieved,
        AveragePromptTokens = _totalPromptsBuilt > 0 ? _totalPromptTokens / _totalPromptsBuilt : 0,
    };
}

public class MetricsSnapshot
{
    public long TotalRequests { get; set; }
    public long TotalMemoriesRetrieved { get; set; }
    public long AveragePromptTokens { get; set; }
}