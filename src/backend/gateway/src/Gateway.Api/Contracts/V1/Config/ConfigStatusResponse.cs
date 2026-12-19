namespace Gateway.Api.Contracts.V1.Config;

public sealed class ConfigStatusResponse
{
    public long StoredVersion { get; set; }

    public long? LoadedVersion { get; set; }

    public bool InSync { get; set; }

    public DateTimeOffset? LastRefreshAt { get; set; }

    public DateTimeOffset? LastAttemptAt { get; set; }

    public string? LastError { get; set; }

    public int ApiCount { get; set; }

    public int RouteCount { get; set; }

    public int ClusterCount { get; set; }

    public int SubscriptionCount { get; set; }

    public int LiveRouteCount { get; set; }

    public int LiveClusterCount { get; set; }
}
