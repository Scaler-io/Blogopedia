namespace Gateway.Api.Services.Clusters;

public sealed class ClusterSummaryModel
{
    public Guid Id { get; set; }

    public string ClusterId { get; set; } = string.Empty;

    public Guid? ApiId { get; set; }

    public string? LoadBalancingPolicy { get; set; }

    public int DestinationCount { get; set; }

    public int RouteCount { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;
}
