using Blogopedia.Observability;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Blogopedia.Shared.Tests.Unit.Observability;

[Trait("Category", "Unit")]
public sealed class HealthCheckLogFilterTests
{
    [Theory]
    [InlineData("/health", true)]
    [InlineData("/health/", true)]
    [InlineData("/health?ready=true", true)]
    [InlineData("/api/v1/content/posts", false)]
    [InlineData("/healthcheck", false)]
    public void IsHealthPath_DetectsOnlyTheHealthEndpoint(string path, bool expected) =>
        Assert.Equal(expected, HealthCheckLogFilter.IsHealthPath(path));

    [Fact]
    public void IsHealthCheck_ExcludesRequestAndBoundaryLogsForHealth()
    {
        var sink = new CollectingSink();
        var logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information("HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms", "GET", "/health", 200, 0.04);
        logger
            .ForContext("RequestPath", "/health")
            .Information("Method entered");
        logger
            .ForContext("RequestPath", "/api/v1/content/posts")
            .Information("Method entered");
        logger.Information("Method entered");
        logger.Information("HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms", "GET", "/api/v1/content/posts", 200, 12.5);

        Assert.Equal(5, sink.Events.Count);
        Assert.True(HealthCheckLogFilter.IsHealthCheck(sink.Events[0]));
        Assert.True(HealthCheckLogFilter.IsHealthCheck(sink.Events[1]));
        Assert.False(HealthCheckLogFilter.IsHealthCheck(sink.Events[2]));
        Assert.False(HealthCheckLogFilter.IsHealthCheck(sink.Events[3]));
        Assert.False(HealthCheckLogFilter.IsHealthCheck(sink.Events[4]));
    }

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
