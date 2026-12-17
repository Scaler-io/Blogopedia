using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace Blogopedia.Observability;

public static class ObservabilityHostExtensions
{
    public static WebApplicationBuilder AddBlogopediaObservability(this WebApplicationBuilder builder)
    {
        ConfigureLogger(builder.Configuration, builder.Environment.EnvironmentName);
        builder.Host.UseSerilog();
        builder.Services.AddSingleton<Serilog.ILogger>(_ => Log.Logger);
        builder.Services.AddBlogopediaOpenTelemetry(builder.Configuration, isHttpHost: true);
        return builder;
    }

    public static HostApplicationBuilder AddBlogopediaObservability(this HostApplicationBuilder builder)
    {
        ConfigureLogger(builder.Configuration, builder.Environment.EnvironmentName);
        builder.Services.AddSerilog();
        builder.Services.AddSingleton<Serilog.ILogger>(_ => Log.Logger);
        builder.Services.AddBlogopediaOpenTelemetry(builder.Configuration, isHttpHost: false);
        return builder;
    }

    public static void ConfigureLogger(IConfiguration configuration, string environmentName)
    {
        var options = configuration.GetSection(ObservabilityOptions.SectionName).Get<ObservabilityOptions>()
            ?? new ObservabilityOptions();

        if (string.IsNullOrWhiteSpace(options.ApplicationName))
        {
            options.ApplicationName = "blogopedia";
        }

        var minimumLevel = ParseLevel(options.Console.MinimumLevel, LogEventLevel.Information);
        var logger = new LoggerConfiguration()
            .MinimumLevel.Is(minimumLevel)
            .MinimumLevel.Override(options.Console.OverrideSource, LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .Enrich.With<ActivityTraceEnricher>()
            .Enrich.WithProperty("Application", options.ApplicationName)
            .WriteTo.Console(outputTemplate: options.Console.OutputTemplate)
            .WriteToBlogopediaElasticsearch(options.Elasticsearch, environmentName);

        Log.Logger = logger.CreateLogger();
    }

    private static LogEventLevel ParseLevel(string? value, LogEventLevel fallback)
    {
        return Enum.TryParse<LogEventLevel>(value, ignoreCase: true, out var level) ? level : fallback;
    }
}
