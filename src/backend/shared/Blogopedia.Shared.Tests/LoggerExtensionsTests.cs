using Blogopedia.Observability;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Blogopedia.Shared.Tests;

public sealed class LoggerExtensionsTests
{
    [Fact]
    public void Here_AddsCallerContext()
    {
        var sink = new CollectingSink();
        var logger = CreateLogger(sink);

        logger.Here().Information("Login started");

        var logEvent = Assert.Single(sink.Events);
        Assert.Equal("Login started", logEvent.RenderMessage());
        Assert.Equal(nameof(Here_AddsCallerContext), logEvent.Properties["MemberName"].ToString().Trim('"'));
        Assert.Equal(nameof(LoggerExtensionsTests), logEvent.Properties["CallerType"].ToString().Trim('"'));
    }

    [Fact]
    public void MethodEnteredAndExited_WriteBoundaryMessages()
    {
        var sink = new CollectingSink();
        var logger = CreateLogger(sink);

        logger.Here().MethodEntered();
        logger.Here().MethodExited();

        Assert.Equal(2, sink.Events.Count);
        Assert.Equal("Method entered", sink.Events[0].RenderMessage());
        Assert.Equal("Method exited", sink.Events[1].RenderMessage());
        Assert.All(sink.Events, logEvent =>
            Assert.Equal(nameof(MethodEnteredAndExited_WriteBoundaryMessages), logEvent.Properties["MemberName"].ToString().Trim('"')));
    }

    private static Serilog.ILogger CreateLogger(CollectingSink sink) =>
        new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.Sink(sink)
            .CreateLogger();

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
