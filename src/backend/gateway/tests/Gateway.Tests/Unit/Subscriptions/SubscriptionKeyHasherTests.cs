using Gateway.Api.Services.Subscriptions;

namespace Gateway.Tests.Unit.Subscriptions;

[Trait("Category", "Unit")]
public sealed class SubscriptionKeyHasherTests
{
    [Fact]
    public void Generate_CreatesUniquePrefixedUrlSafeKeys()
    {
        var keys = Enumerable.Range(0, 50).Select(_ => SubscriptionKeyHasher.Generate()).ToList();

        Assert.Equal(keys.Count, keys.Distinct(StringComparer.Ordinal).Count());
        Assert.All(keys, key =>
        {
            Assert.StartsWith(SubscriptionKeyHasher.KeyPrefix, key);
            Assert.Equal(SubscriptionKeyHasher.KeyPrefix.Length + 43, key.Length);
            Assert.DoesNotContain(key, character => character is '+' or '/' or '=');
        });
    }

    [Fact]
    public void Hash_IsStableLowercaseSha256Hex()
    {
        var hash = SubscriptionKeyHasher.Hash("bgk_example");

        Assert.Equal(hash, SubscriptionKeyHasher.Hash("bgk_example"));
        Assert.Equal(64, hash.Length);
        Assert.Matches("^[0-9a-f]{64}$", hash);
        Assert.NotEqual(hash, SubscriptionKeyHasher.Hash("bgk_Example"));
    }

    [Theory]
    [InlineData("bgk_abcdWXYZ", "WXYZ")]
    [InlineData("abc", "abc")]
    public void Hint_KeepsOnlyTheLastFourCharacters(string key, string expected) =>
        Assert.Equal(expected, SubscriptionKeyHasher.Hint(key));
}
