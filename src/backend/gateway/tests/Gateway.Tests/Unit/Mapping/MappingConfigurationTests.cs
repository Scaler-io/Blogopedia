using AutoMapper;
using Gateway.Api.Mapping.Apis;
using Microsoft.Extensions.DependencyInjection;

namespace Gateway.Tests.Unit.Mapping;

[Trait("Category", "Unit")]
public sealed class MappingConfigurationTests
{
    [Fact]
    public void EntityAndContractProfilesAreValid()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddAutoMapper(_ => { }, typeof(ApisProfile).Assembly)
            .BuildServiceProvider();

        provider.GetRequiredService<IMapper>().ConfigurationProvider.AssertConfigurationIsValid();
    }
}
