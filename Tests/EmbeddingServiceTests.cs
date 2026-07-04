namespace AspNetCoreAIMemory.Tests;

public class EmbeddingServiceTests
{
    [Fact]
    public void ComputeHash_ConsistentOutput()
    {
        var input = "hello world";
        var hash1 = ComputeHash(input);
        var hash2 = ComputeHash(input);

        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void ComputeHash_DifferentInputs_DifferentHashes()
    {
        var hash1 = ComputeHash("hello");
        var hash2 = ComputeHash("world");

        Assert.NotEqual(hash1, hash2);
    }

    private static string ComputeHash(string input) =>
        Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(input)))[..16];
}