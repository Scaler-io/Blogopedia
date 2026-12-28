using AutoMapper;
using MediaService.Api.Extensions;
using MediaService.Application.Mapping.Media;
using Microsoft.Extensions.DependencyInjection;

namespace MediaService.Tests.Unit.Media;

[Trait("Category", "Unit")]
public sealed class MediaMapperTests
{
    [Fact]
    public void ApplicationAndApiProfilesAreValid()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddAutoMapper(_ => { }, typeof(MediaProfile).Assembly, typeof(MediaApiServiceCollectionExtensions).Assembly)
            .BuildServiceProvider();

        provider.GetRequiredService<IMapper>().ConfigurationProvider.AssertConfigurationIsValid();
    }
}
