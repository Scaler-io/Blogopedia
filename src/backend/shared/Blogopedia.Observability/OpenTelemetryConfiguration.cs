using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Blogopedia.Observability;

public static class OpenTelemetryConfiguration
{
    public static IServiceCollection AddBlogopediaOpenTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isHttpHost)
    {
        var options = configuration.GetSection(ObservabilityOptions.SectionName).Get<ObservabilityOptions>()
            ?? new ObservabilityOptions();

        if (!options.OpenTelemetry.Enabled)
        {
            return services;
        }

        var serviceName = ResolveServiceName(options);
        var endpoint = ResolveJaegerEndpoint(options.OpenTelemetry.Jaeger);

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing.SetSampler(new AlwaysOnSampler());

                if (isHttpHost && options.OpenTelemetry.InstrumentAspNetCore)
                {
                    tracing.AddAspNetCoreInstrumentation(instrumentation =>
                    {
                        instrumentation.Filter = context => !IsNoisePath(context.Request.Path);
                    });
                }

                if (options.OpenTelemetry.InstrumentHttpClient)
                {
                    tracing.AddHttpClientInstrumentation();
                }

                tracing.AddSource("MassTransit");

                foreach (var source in options.OpenTelemetry.ActivitySources)
                {
                    if (!string.IsNullOrWhiteSpace(source))
                    {
                        tracing.AddSource(source.Trim());
                    }
                }

                tracing.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Protocol = ResolveProtocol(options.OpenTelemetry.Jaeger.Protocol);
                });
            });

        return services;
    }

    public static string ResolveServiceName(ObservabilityOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.OpenTelemetry.ServiceName))
        {
            return options.OpenTelemetry.ServiceName.Trim();
        }

        return string.IsNullOrWhiteSpace(options.ApplicationName) ? "blogopedia" : options.ApplicationName.Trim();
    }

    public static Uri ResolveJaegerEndpoint(JaegerExporterOptions jaeger)
    {
        if (string.IsNullOrWhiteSpace(jaeger.Endpoint))
        {
            throw new InvalidOperationException("Observability:OpenTelemetry:Jaeger:Endpoint is required when OpenTelemetry is enabled.");
        }

        return new Uri(jaeger.Endpoint.Trim(), UriKind.Absolute);
    }

    public static OtlpExportProtocol ResolveProtocol(string? protocol)
    {
        return protocol?.Trim().ToLowerInvariant() switch
        {
            "http" or "http/protobuf" or "httpprotobuf" => OtlpExportProtocol.HttpProtobuf,
            _ => OtlpExportProtocol.Grpc
        };
    }

    private static bool IsNoisePath(PathString path)
    {
        return path.StartsWithSegments("/health")
            || path.StartsWithSegments("/swagger")
            || path.StartsWithSegments("/openapi");
    }
}
