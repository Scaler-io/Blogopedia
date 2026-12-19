namespace Gateway.Api.Data.Entities;

public sealed class GatewayDestination
{
    public Guid Id { get; set; }

    public Guid GatewayClusterId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string? Health { get; set; }

    public string? Host { get; set; }

    public Dictionary<string, string>? Metadata { get; set; }
}
