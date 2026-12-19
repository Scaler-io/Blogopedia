using Gateway.Api.Data.Entities;
using Gateway.Api.Contracts.V1.Clusters;
using Gateway.Api.Contracts.V1.Routes;

namespace Gateway.Api.Contracts.V1.Apis;

public sealed class ApiDetailResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? OpenApiUrl { get; set; }

    public string? BasePath { get; set; }

    public ApiStatus Status { get; set; }

    public bool SubscriptionRequired { get; set; }

    public DateTimeOffset? LastImportedAt { get; set; }

    public long ConfigVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;

    public List<ClusterResponse> Clusters { get; set; } = [];

    public List<RouteResponse> Routes { get; set; } = [];
}
