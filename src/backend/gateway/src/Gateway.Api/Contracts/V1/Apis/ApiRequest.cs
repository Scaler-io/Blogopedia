namespace Gateway.Api.Contracts.V1.Apis;

public sealed class ApiRequest
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? OpenApiUrl { get; set; }

    public string? BasePath { get; set; }

    public bool SubscriptionRequired { get; set; } = true;
}
