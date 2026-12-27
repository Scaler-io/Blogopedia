using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Blogopedia.Hosting;

public static class BlogopediaRedisCacheExtensions
{
    public static IServiceCollection AddBlogopediaRedisCache(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration.GetSection(BlogopediaRedisOptions.SectionName).Get<BlogopediaRedisOptions>()
            ?? new BlogopediaRedisOptions();
        var connection = ResolveConnection(options, configuration);

        services.AddStackExchangeRedisCache(cache =>
        {
            cache.Configuration = connection;
            cache.InstanceName = options.InstanceName;
        });
        return services;
    }

    internal static string ResolveConnection(BlogopediaRedisOptions options, IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(options.Configuration))
        {
            return options.Configuration;
        }

        var configured = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        var host = configuration["REDIS_HOST"];
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException(
                "Redis is not configured. Set Blogopedia:Redis:Configuration, ConnectionStrings:Redis, or REDIS_HOST.");
        }

        var port = configuration["REDIS_PORT"] ?? "6379";
        var password = configuration["REDIS_PASSWORD"];
        return string.IsNullOrWhiteSpace(password)
            ? $"{host}:{port}"
            : $"{host}:{port},password={password}";
    }
}
