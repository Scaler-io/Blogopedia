using Gateway.Api.Data.Entities;

namespace Gateway.Api.Contracts.V1.Apis;

public sealed class ApiSummaryResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public ApiStatus Status { get; set; }

    public bool SubscriptionRequired { get; set; }

    public int RouteCount { get; set; }

    public string? ClusterId { get; set; }

    public string? OpenApiUrl { get; set; }

    public DateTimeOffset? LastImportedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;
}
