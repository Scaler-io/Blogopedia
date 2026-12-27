using Blogopedia.Contracts.Constants;
using Serilog.Events;

namespace Blogopedia.Observability;

public static class HealthCheckLogFilter
{
    public static bool IsHealthCheck(LogEvent logEvent)
    {
        if (TryGetPath(logEvent, out var path) && IsHealthPath(path))
        {
            return true;
        }

        var message = logEvent.RenderMessage();
        return message.Contains($"\"{HealthPaths.Health}\"", StringComparison.OrdinalIgnoreCase)
            || message.Contains($" {HealthPaths.Health}", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsHealthPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var value = path.Trim().Trim('"');
        return value.Equals(HealthPaths.Health, StringComparison.OrdinalIgnoreCase)
            || value.StartsWith(HealthPaths.Health + "/", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith(HealthPaths.Health + "?", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryGetPath(LogEvent logEvent, out string path)
    {
        path = string.Empty;
        foreach (var name in new[] { "RequestPath", "Path", "url.path" })
        {
            if (!logEvent.Properties.TryGetValue(name, out var value))
            {
                continue;
            }

            path = value switch
            {
                ScalarValue { Value: string text } => text,
                _ => value.ToString().Trim('"')
            };
            return true;
        }

        return false;
    }
}
