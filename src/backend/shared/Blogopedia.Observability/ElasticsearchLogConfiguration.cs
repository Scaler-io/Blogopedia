using Elastic.Ingest.Elasticsearch;
using Elastic.Ingest.Elasticsearch.DataStreams;
using Elastic.Serilog.Sinks;
using Serilog;

namespace Blogopedia.Observability;

public static class ElasticsearchLogConfiguration
{
    public static LoggerConfiguration WriteToBlogopediaElasticsearch(
        this LoggerConfiguration logger,
        ElasticsearchSinkOptions options,
        string environmentName)
    {
        if (!options.Enabled || string.IsNullOrWhiteSpace(options.Uri) || string.IsNullOrWhiteSpace(options.IndexPattern))
        {
            return logger;
        }

        var indexName = ResolveIndexName(options.IndexPattern, environmentName);
        var dataSet = indexName.Replace(".", "-", StringComparison.Ordinal);

        return logger.WriteTo.Logger(sink => sink
            .Filter.ByExcluding(HealthCheckLogFilter.IsHealthCheck)
            .WriteTo.Elasticsearch(
                [new Uri(options.Uri)],
                opts =>
                {
                    opts.DataStream = new DataStreamName("logs", dataSet);
                    opts.BootstrapMethod = options.AutoRegisterTemplate
                        ? BootstrapMethod.Silent
                        : BootstrapMethod.None;
                }));
    }

    public static string ResolveIndexName(string indexPattern, string environmentName)
    {
        var environment = string.IsNullOrWhiteSpace(environmentName)
            ? "development"
            : environmentName.Trim().ToLowerInvariant().Replace(".", "-", StringComparison.Ordinal);

        return indexPattern
            .Replace("{environment}", environment, StringComparison.OrdinalIgnoreCase)
            .Trim()
            .ToLowerInvariant();
    }
}
