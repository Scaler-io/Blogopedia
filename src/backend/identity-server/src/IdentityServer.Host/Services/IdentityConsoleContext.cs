using Microsoft.AspNetCore.Authorization;

namespace IdentityServer.Host.Services;

public sealed class IdentityConsoleContext(
    AdminSignInService signInService,
    IdentityConfigStepUpService stepUp,
    AdminSecurityCodeService securityCodes,
    IdentityConfigurationService configuration,
    IAuthorizationService authorization,
    Serilog.ILogger logger)
{
    public AdminSignInService SignIn { get; } = signInService;

    public IdentityConfigStepUpService StepUp { get; } = stepUp;

    public AdminSecurityCodeService SecurityCodes { get; } = securityCodes;

    public IdentityConfigurationService Configuration { get; } = configuration;

    public IAuthorizationService Authorization { get; } = authorization;

    public Serilog.ILogger Logger { get; } = logger;
}
