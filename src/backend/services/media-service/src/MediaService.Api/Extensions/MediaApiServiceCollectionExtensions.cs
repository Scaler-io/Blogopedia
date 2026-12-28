using Blogopedia.Hosting;
using MediaService.Application.Extensions;
using MediaService.Application.Mapping.Media;
using MediaService.Infrastructure.Extensions;

namespace MediaService.Api.Extensions;

public static class MediaApiServiceCollectionExtensions
{
    public static IServiceCollection AddMediaApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddBlogopediaDomainApiAuthentication(configuration);
        services.AddMediaApplication(configuration);
        services.AddMediaInfrastructure(configuration);
        services.AddAutoMapper(
            config => config.LicenseKey = configuration["AutoMapper:LicenseKey"],
            typeof(MediaProfile).Assembly,
            typeof(MediaApiServiceCollectionExtensions).Assembly);
        return services;
    }
}
