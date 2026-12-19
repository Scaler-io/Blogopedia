namespace Gateway.Api.Contracts.V1.Clusters;

public sealed class DestinationResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string? Health { get; set; }

    public string? Host { get; set; }

    public Dictionary<string, string>? Metadata { get; set; }
}
