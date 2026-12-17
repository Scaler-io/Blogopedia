using System.Diagnostics;

namespace IdentityServer.Host.Telemetry;

public static class IdentityTelemetry
{
    public const string SourceName = "Blogopedia.IdentityServer";

    public static readonly ActivitySource Source = new(SourceName);
}
