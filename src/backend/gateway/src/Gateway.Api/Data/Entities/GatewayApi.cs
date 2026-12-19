namespace Gateway.Api.Data.Entities;

public sealed class GatewayApi : IVersionedConfigEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? OpenApiUrl { get; set; }

    public string? BasePath { get; set; }

    public ApiStatus Status { get; set; } = ApiStatus.Draft;

    public bool SubscriptionRequired { get; set; } = true;

    public DateTimeOffset? LastImportedAt { get; set; }

    public long ConfigVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;

    public uint RowVersion { get; set; }

    public List<GatewayRoute> Routes { get; set; } = [];

    public List<GatewayCluster> Clusters { get; set; } = [];

    public List<GatewaySubscriptionApi> Subscriptions { get; set; } = [];
}
