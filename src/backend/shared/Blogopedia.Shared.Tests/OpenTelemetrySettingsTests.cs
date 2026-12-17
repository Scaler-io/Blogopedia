using System.Net;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using OpenTelemetry.Exporter;

namespace Blogopedia.Shared.Tests;

public sealed class OpenTelemetrySettingsTests
{
    [Fact]
    public void ContentApi_UsesItsOwnTraceServiceName()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("content-appsettings.json")
            .Build();

        var options = configuration.GetSection(ObservabilityOptions.SectionName).Get<ObservabilityOptions>();

        Assert.NotNull(options);
        Assert.False(options.OpenTelemetry.Enabled);
        Assert.Equal("Blogopedia.ContentService.Api", options.OpenTelemetry.ServiceName);
        Assert.Equal("http://localhost:4317", options.OpenTelemetry.Jaeger.Endpoint);
        Assert.Equal("grpc", options.OpenTelemetry.Jaeger.Protocol);
        Assert.Equal("Blogopedia.ContentService.Api", OpenTelemetryConfiguration.ResolveServiceName(options));
        Assert.Equal(OtlpExportProtocol.Grpc, OpenTelemetryConfiguration.ResolveProtocol(options.OpenTelemetry.Jaeger.Protocol));
    }

    [Fact]
    public async Task ContentApi_StartsWhenOpenTelemetryIsEnabled()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Observability:OpenTelemetry:Enabled", "true");
            builder.UseSetting("Observability:OpenTelemetry:ServiceName", "Blogopedia.ContentService.Api");
            builder.UseSetting("Observability:OpenTelemetry:Jaeger:Endpoint", "http://localhost:4317");
            builder.UseSetting("Observability:OpenTelemetry:Jaeger:Protocol", "grpc");
        });

        using var client = factory.CreateClient();
        var health = await client.GetAsync(HealthPaths.Health);
        var swagger = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
    }
}
