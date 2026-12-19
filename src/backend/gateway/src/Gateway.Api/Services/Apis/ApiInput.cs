namespace Gateway.Api.Services.Apis;

public sealed class ApiInput
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? OpenApiUrl { get; set; }

    public string? BasePath { get; set; }

    public bool SubscriptionRequired { get; set; } = true;
}
