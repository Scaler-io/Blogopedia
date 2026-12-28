using Blogopedia.Hosting;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Options;
using MediaService.Infrastructure.Hosting;
using MediaService.Infrastructure.Messaging.Media;
using MediaService.Infrastructure.Options;
using MediaService.Infrastructure.Persistence;
using MediaService.Infrastructure.Persistence.Repositories.Media;
using MediaService.Infrastructure.Storage.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MediaService.Infrastructure.Extensions;

public static class MediaInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddMediaInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MediaStorageOptions>()
            .Bind(configuration.GetSection(MediaStorageOptions.SectionName))
            .Validate(
                options => options.UseInMemory || !string.IsNullOrWhiteSpace(options.ConnectionString),
                "MediaStorage:ConnectionString is required.")
            .Validate(
                options => options.UploadSasMinutes > 0 && options.ReadSasMinutes > 0 && options.SweepIntervalSeconds > 0,
                "MediaStorage SAS lifetimes and SweepIntervalSeconds must be positive.")
            .ValidateOnStart();
        services.Configure<MediaDatabaseOptions>(configuration.GetSection(MediaDatabaseOptions.SectionName));
        services.AddBlogopediaClientCredentials(configuration);

        var connectionString = MediaConnectionStringResolver.Resolve(configuration);
        services.AddDbContext<MediaDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IMediaAssetRepository, MediaAssetRepository>();
        services.AddScoped<IMediaEventPublisher, MassTransitMediaEventPublisher>();

        var storage = configuration.GetSection(MediaStorageOptions.SectionName).Get<MediaStorageOptions>()
            ?? new MediaStorageOptions();
        if (storage.UseInMemory)
        {
            services.AddSingleton<InMemoryMediaBlobStore>();
            services.AddSingleton<IMediaBlobStore>(provider => provider.GetRequiredService<InMemoryMediaBlobStore>());
        }
        else
        {
            services.AddSingleton<IMediaBlobStore, AzureMediaBlobStore>();
        }

        services.AddHostedService<MediaDatabaseMigrator>();
        services.AddHostedService<MediaStorageBootstrapper>();
        services.AddHostedService<MediaUploadSweeper>();
        services.AddBlogopediaRabbitMq(configuration);
        return services;
    }
}
