namespace Gateway.Api.Data.Entities;

public sealed class GatewayConfigState
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    public long Version { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
