using Gateway.Api.Data.Entities;
using Gateway.Api.Services.Clusters;
using Gateway.Api.Services.Routes;

namespace Gateway.Api.Services.Apis;

public sealed class ApiDetailModel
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

    public List<ClusterModel> Clusters { get; set; } = [];

    public List<RouteModel> Routes { get; set; } = [];
}
