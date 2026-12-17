namespace Blogopedia.Observability;

public sealed class ObservabilityOptions
{
    public const string SectionName = "Observability";

    public string ApplicationName { get; set; } = "blogopedia";

    public ConsoleSinkOptions Console { get; set; } = new();

    public ElasticsearchSinkOptions Elasticsearch { get; set; } = new();

    public OpenTelemetryOptions OpenTelemetry { get; set; } = new();
}

public sealed class ConsoleSinkOptions
{
    public string MinimumLevel { get; set; } = "Information";

    public string OverrideSource { get; set; } = "Microsoft";

    public string OutputTemplate { get; set; } =
        "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}";
}

public sealed class ElasticsearchSinkOptions
{
    public bool Enabled { get; set; }

    public string? Uri { get; set; }

    public string? IndexPattern { get; set; }

    public bool AutoRegisterTemplate { get; set; } = true;
}

public sealed class OpenTelemetryOptions
{
    public bool Enabled { get; set; }

    public string? ServiceName { get; set; }

    public bool InstrumentAspNetCore { get; set; } = true;

    public bool InstrumentHttpClient { get; set; } = true;

    public string[] ActivitySources { get; set; } = [];

    public JaegerExporterOptions Jaeger { get; set; } = new();
}

public sealed class JaegerExporterOptions
{
    public string Endpoint { get; set; } = "http://localhost:4317";

    public string Protocol { get; set; } = "grpc";
}
