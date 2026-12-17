using Blogopedia.Hosting;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Blogopedia.Shared.Tests;

public sealed class MassTransitUsageTelemetryTests
{
    [Fact]
    public void RabbitMqHostSetup_DisablesUsageTelemetry()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:Enabled"] = "false"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddBlogopediaRabbitMq(configuration);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<UsageTelemetryOptions>>();

        Assert.False(options.Value.Enabled);
    }
}
