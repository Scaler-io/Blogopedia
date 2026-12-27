using Blogopedia.Hosting;
using Microsoft.Extensions.Configuration;

namespace Blogopedia.Shared.Tests.Unit.Caching;

[Trait("Category", "Unit")]
public sealed class BlogopediaRedisCacheExtensionsTests
{
    [Fact]
    public void ResolveConnection_PrefersExplicitConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["REDIS_HOST"] = "redis",
                ["REDIS_PORT"] = "6379"
            })
            .Build();

        var connection = BlogopediaRedisCacheExtensions.ResolveConnection(
            new BlogopediaRedisOptions { Configuration = "localhost:6379" },
            configuration);

        Assert.Equal("localhost:6379", connection);
    }

    [Fact]
    public void ResolveConnection_BuildsTheComposeConnectionFromEnvironmentValues()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["REDIS_HOST"] = "redis",
                ["REDIS_PORT"] = "6379",
                ["REDIS_PASSWORD"] = "local-secret"
            })
            .Build();

        var connection = BlogopediaRedisCacheExtensions.ResolveConnection(new BlogopediaRedisOptions(), configuration);

        Assert.Equal("redis:6379,password=local-secret", connection);
    }

    [Fact]
    public void ResolveConnection_ThrowsWhenRedisIsNotConfigured()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();

        Assert.Throws<InvalidOperationException>(() =>
            BlogopediaRedisCacheExtensions.ResolveConnection(new BlogopediaRedisOptions(), configuration));
    }
}
