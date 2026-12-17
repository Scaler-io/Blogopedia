using System.Net;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NotificationService.Tests;

public sealed class NotificationHostTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public NotificationHostTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("RabbitMq:Enabled", "false");
            builder.UseSetting("AzureStorage:UseInMemory", "true");
            builder.UseSetting("Observability:OpenTelemetry:Enabled", "false");
        });
    }

    [Fact]
    public async Task NotificationApi_ExposesHealthAndDevelopmentSwagger()
    {
        using var client = _factory.CreateClient();

        var health = await client.GetAsync(HealthPaths.Health);
        var swagger = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
    }
}
