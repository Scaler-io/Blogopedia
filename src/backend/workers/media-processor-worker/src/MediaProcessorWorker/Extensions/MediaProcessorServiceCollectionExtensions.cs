using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using MediaProcessorWorker.Abstractions.Media;
using MediaProcessorWorker.Clients.Media;
using MediaProcessorWorker.Consumers.Media;
using MediaProcessorWorker.Imaging.Media;
using MediaProcessorWorker.Options;
using MediaProcessorWorker.Services.Media;

namespace MediaProcessorWorker.Extensions;

public static class MediaProcessorServiceCollectionExtensions
{
    public static IServiceCollection AddMediaProcessor(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MediaProcessorOptions>()
            .Bind(configuration.GetSection(MediaProcessorOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(options.MediaServiceBaseUrl, UriKind.Absolute, out _),
                "MediaProcessor:MediaServiceBaseUrl must be an absolute URL.")
            .Validate(
                options => options.ThumbnailMaxPixels > 0 && options.CoverMaxPixels > 0 && options.AvatarPixels > 0,
                "MediaProcessor derivative sizes must be positive.")
            .Validate(
                options => options.JpegQuality is >= 1 and <= 100,
                "MediaProcessor:JpegQuality must be between 1 and 100.")
            .ValidateOnStart();
        services.AddBlogopediaClientCredentials(configuration);
        services.AddHttpClient<IMediaServiceClient, MediaServiceClient>()
            .AddBlogopediaMachineToken(Scopes.MediaInternal);
        services.AddSingleton<IImageDerivativeBuilder, ImageDerivativeBuilder>();
        services.AddScoped<IMediaProcessingService, MediaProcessingService>();
        services.AddBlogopediaRabbitMq(configuration, bus => bus.AddConsumer<MediaUploadedConsumer>());
        return services;
    }
}
