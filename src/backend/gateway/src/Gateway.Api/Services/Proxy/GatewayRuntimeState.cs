namespace Gateway.Api.Services.Proxy;

public sealed class GatewayRuntimeState
{
    private readonly Lock _gate = new();

    public long? LoadedVersion { get; private set; }

    public DateTimeOffset? LastRefreshAt { get; private set; }

    public DateTimeOffset? LastAttemptAt { get; private set; }

    public string? LastError { get; private set; }

    public void Loaded(long version, DateTimeOffset at)
    {
        lock (_gate)
        {
            LoadedVersion = version;
            LastRefreshAt = at;
            LastAttemptAt = at;
            LastError = null;
        }
    }

    public void Failed(string error, DateTimeOffset at)
    {
        lock (_gate)
        {
            LastAttemptAt = at;
            LastError = error;
        }
    }

    public void Checked(DateTimeOffset at)
    {
        lock (_gate)
        {
            LastAttemptAt = at;
        }
    }
}
