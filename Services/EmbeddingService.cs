using System.Diagnostics;
using AspNetCoreAIMemory.Configuration;
using AspNetCoreAIMemory.Storage;
using Microsoft.Extensions.Options;
using OpenAI.Embeddings;

namespace AspNetCoreAIMemory.Services;

// ponytail: single OpenAI client per process; add retry via built-in SDK retry, not a custom wrapper
public class EmbeddingService
{
    private readonly EmbeddingClient _client;
    private readonly RedisStore _cache;
    private readonly ILogger<EmbeddingService> _logger;
    private readonly int _dimensions;

    public EmbeddingService(IOptions<OpenAIOptions> options, RedisStore cache, ILogger<EmbeddingService> logger)
    {
        var opts = options.Value;
        _client = new EmbeddingClient(opts.EmbeddingModel, opts.ApiKey);
        _cache = cache;
        _logger = logger;
        _dimensions = opts.EmbeddingDimensions;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var sw = Stopwatch.StartNew();

        var cacheKey = $"emb:{ComputeHash(text)}";
        var cached = await _cache.GetCacheAsync(cacheKey);
        if (cached != null)
        {
            sw.Stop();
            _logger.LogInformation("Embedding cache hit for text hash {Hash} ({Elapsed}ms)", cacheKey, sw.ElapsedMilliseconds);
            return System.Text.Json.JsonSerializer.Deserialize<float[]>(cached)!;
        }

        var result = await _client.GenerateEmbeddingAsync(text, new EmbeddingGenerationOptions { Dimensions = _dimensions });
        var embedding = result.Value.ToFloats().ToArray();

        await _cache.SetCacheAsync(cacheKey, System.Text.Json.JsonSerializer.Serialize(embedding), TimeSpan.FromDays(1));

        sw.Stop();
        _logger.LogInformation("Generated embedding ({Dimensions}d) in {Elapsed}ms", embedding.Length, sw.ElapsedMilliseconds);

        return embedding;
    }

    public async Task<List<float[]>> GenerateEmbeddingsBatchAsync(IEnumerable<string> texts)
    {
        var results = new List<float[]>();
        var batch = new List<string>();

        foreach (var text in texts)
        {
            batch.Add(text);
            if (batch.Count >= 20)
            {
                var embeddings = await GenerateBatchInternalAsync(batch);
                results.AddRange(embeddings);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            var embeddings = await GenerateBatchInternalAsync(batch);
            results.AddRange(embeddings);
        }

        return results;
    }

    private async Task<List<float[]>> GenerateBatchInternalAsync(List<string> texts)
    {
        var sw = Stopwatch.StartNew();
        var result = await _client.GenerateEmbeddingsAsync(texts, new EmbeddingGenerationOptions { Dimensions = _dimensions });
        sw.Stop();
        _logger.LogInformation("Batch embedded {Count} texts in {Elapsed}ms", texts.Count, sw.ElapsedMilliseconds);
        return result.Value.Select(e => e.ToFloats().ToArray()).ToList();
    }

    // ponytail: not crypto-secure; only used for cache keys, not security
    private static string ComputeHash(string input) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(input)))[..16];
}