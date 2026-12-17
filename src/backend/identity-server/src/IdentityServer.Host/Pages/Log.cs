namespace IdentityServer.Host.Pages;

internal static class Log
{
    public static void InvalidId(this Serilog.ILogger logger, string? id) =>
        logger.Error("Invalid id {Id}", id);

    public static void InvalidBackchannelLoginId(this Serilog.ILogger logger, string? id) =>
        logger.Warning("Invalid backchannel login id {Id}", id);

    public static void ExternalClaims(this Serilog.ILogger logger, IEnumerable<string> claims) =>
        logger.Debug("External claims: {Claims}", claims);

    public static void NoMatchingBackchannelLoginRequest(this Serilog.ILogger logger, string id) =>
        logger.Error("No backchannel login request matching id: {Id}", id);

    public static void NoConsentMatchingRequest(this Serilog.ILogger logger, string returnUrl) =>
        logger.Error("No consent request matching request: {ReturnUrl}", returnUrl);
}

internal static class EventIds
{
    private const int UIEventsStart = 10000;

    //////////////////////////////
    // Consent
    //////////////////////////////
    private const int ConsentEventsStart = UIEventsStart + 1000;
    public const int InvalidId = ConsentEventsStart + 0;
    public const int NoConsentMatchingRequest = ConsentEventsStart + 1;

    //////////////////////////////
    // External Login
    //////////////////////////////
    private const int ExternalLoginEventsStart = UIEventsStart + 2000;
    public const int ExternalClaims = ExternalLoginEventsStart + 0;

    //////////////////////////////
    // CIBA
    //////////////////////////////
    private const int CibaEventsStart = UIEventsStart + 3000;
    public const int InvalidBackchannelLoginId = CibaEventsStart + 0;
    public const int NoMatchingBackchannelLoginRequest = CibaEventsStart + 1;
}
