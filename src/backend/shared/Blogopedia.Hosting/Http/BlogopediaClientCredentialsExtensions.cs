using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Serilog;

namespace Blogopedia.Hosting;

public static class BlogopediaClientCredentialsExtensions
{
    public static IServiceCollection AddBlogopediaClientCredentials(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration.GetSection(BlogopediaClientCredentialsOptions.SectionName)
            .Get<BlogopediaClientCredentialsOptions>()
            ?? new BlogopediaClientCredentialsOptions();

        services.AddSingleton(options);
        services.AddMemoryCache();
        services.AddHttpClient(BlogopediaMachineTokenProvider.TokenClientName);
        services.TryAddSingleton<IBlogopediaMachineTokenProvider>(provider =>
            new BlogopediaMachineTokenProvider(
                provider.GetRequiredService<IHttpClientFactory>(),
                provider.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
                provider.GetRequiredService<BlogopediaClientCredentialsOptions>(),
                provider.GetRequiredService<ILogger>()));
        return services;
    }

    public static IHttpClientBuilder AddBlogopediaMachineToken(
        this IHttpClientBuilder builder,
        params string[] scopes)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        var requested = scopes.Where(scope => !string.IsNullOrWhiteSpace(scope)).ToArray();
        if (requested.Length == 0)
        {
            throw new ArgumentException("At least one internal scope is required.", nameof(scopes));
        }

        builder.AddHttpMessageHandler(provider =>
            new BlogopediaMachineTokenHandler(
                provider.GetRequiredService<IBlogopediaMachineTokenProvider>(),
                requested));
        return builder;
    }
}
