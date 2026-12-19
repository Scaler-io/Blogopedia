namespace Gateway.Api.Configuration;

public sealed class CorsPolicySettings
{
    public string[] Origins { get; set; } = [];

    public string[] Methods { get; set; } = [];

    public string[] Headers { get; set; } = [];

    public bool AllowCredentials { get; set; }
}
