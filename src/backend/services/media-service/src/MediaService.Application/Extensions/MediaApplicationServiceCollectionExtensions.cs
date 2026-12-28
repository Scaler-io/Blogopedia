using FluentValidation;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Options;
using MediaService.Application.Services.Media;
using MediaService.Application.Validators.Media;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MediaService.Application.Extensions;

public static class MediaApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddMediaApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MediaLimitOptions>()
            .Bind(configuration.GetSection(MediaLimitOptions.SectionName))
            .Validate(
                options => options.CoverMaxBytes > 0 && options.AvatarMaxBytes > 0 && options.AttachmentMaxBytes > 0,
                "MediaLimits values must be positive.")
            .ValidateOnStart();
        services.AddScoped<IMediaCatalogService, MediaCatalogService>();
        services.AddValidatorsFromAssemblyContaining<StartUploadInputValidator>();
        return services;
    }
}
