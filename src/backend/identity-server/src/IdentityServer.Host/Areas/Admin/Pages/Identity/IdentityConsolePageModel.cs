using Blogopedia.Contracts.Constants;
using Duende.IdentityModel;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity;

public abstract class IdentityConsolePageModel(IdentityConsoleContext console) : PageModel
{
    public const string StatusTempDataKey = "IdentityConsole.Status";
    public const string SecretTempDataKey = "IdentityConsole.Secret";
    public const string SecretClientTempDataKey = "IdentityConsole.SecretClient";

    protected IdentityConsoleContext Console => console;

    protected IdentityConfigurationService Config => console.Configuration;

    protected Serilog.ILogger Logger => console.Logger;

    public AdminUser? CurrentUser { get; private set; }

    public DateTimeOffset? UnlockedUntil { get; private set; }

    public bool IsUnlocked => UnlockedUntil is not null;

    public bool CanManageResources { get; private set; }

    public bool CanManageClients { get; private set; }

    public bool CanManageSecrets { get; private set; }

    public bool CanWriteAnything => CanManageResources || CanManageClients || CanManageSecrets;

    public string StepUpDestination { get; private set; } = string.Empty;

    public int StepUpResendWaitSeconds { get; private set; }

    public int StepUpMinutes => (int)console.StepUp.Window.TotalMinutes;

    public string? StatusMessage { get; private set; }

    public string? GeneratedSecret { get; private set; }

    public string? GeneratedSecretClient { get; private set; }

    public string? FormError =>
        ModelState.TryGetValue(string.Empty, out var entry) && entry.Errors.Count > 0
            ? entry.Errors[0].ErrorMessage
            : null;

    public string SessionId => User.FindFirst(JwtClaimTypes.SessionId)?.Value ?? string.Empty;

    protected IdentityConfigActor Actor => new(CurrentUser!.Id, HttpContext.TraceIdentifier);

    protected async Task<bool> LoadConsoleAsync(CancellationToken cancellationToken)
    {
        CurrentUser = await console.SignIn.GetAuthenticatedAdminAsync(User);
        if (CurrentUser is null)
        {
            return false;
        }

        CanManageResources = await HasPolicyAsync(AdminAuthorizationPolicies.IdentityResourceManage);
        CanManageClients = await HasPolicyAsync(AdminAuthorizationPolicies.IdentityClientManage);
        CanManageSecrets = await HasPolicyAsync(AdminAuthorizationPolicies.IdentitySecretManage);
        UnlockedUntil = await console.StepUp.GetUnlockedUntilAsync(CurrentUser, SessionId);
        StepUpDestination = AdminSecurityCodeService.MaskDestination(
            CurrentUser,
            IdentityConfigStepUpService.ResolveChannel(CurrentUser));
        StepUpResendWaitSeconds = await console.SecurityCodes.GetResendWaitSecondsAsync(
            CurrentUser,
            AdminSecurityPurposes.IdentityConfigChange,
            cancellationToken);
        StatusMessage = TempData[StatusTempDataKey] as string;
        GeneratedSecret = TempData[SecretTempDataKey] as string;
        GeneratedSecretClient = TempData[SecretClientTempDataKey] as string;
        return true;
    }

    protected bool RequireUnlocked()
    {
        if (IsUnlocked)
        {
            return true;
        }

        ModelState.AddModelError(string.Empty, "Editing is locked. Send a verification code and unlock editing first.");
        return false;
    }

    protected void AddResultErrors(IdentityConfigResult result, string prefix, params string[] knownFields)
    {
        foreach (var (field, message) in result.Errors)
        {
            var key = !string.IsNullOrEmpty(field) && knownFields.Contains(field, StringComparer.Ordinal)
                ? $"{prefix}.{field}"
                : string.Empty;
            ModelState.AddModelError(key, message);
        }
    }

    protected IActionResult Saved(string message, string url, string? secret = null, string? secretClient = null)
    {
        TempData[StatusTempDataKey] = message;
        if (secret is not null)
        {
            TempData[SecretTempDataKey] = secret;
            TempData[SecretClientTempDataKey] = secretClient;
        }

        return this.Complete(LocalRedirect(url));
    }

    protected void KeepOnlyPrefix(string prefix)
    {
        foreach (var key in ModelState.Keys
                     .Where(key => !key.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase))
                     .ToList())
        {
            ModelState.Remove(key);
        }
    }

    protected static bool ConfirmMatches(string? typed, string expected) =>
        string.Equals(typed?.Trim(), expected, StringComparison.Ordinal);

    private async Task<bool> HasPolicyAsync(string policy) =>
        (await console.Authorization.AuthorizeAsync(User, policy)).Succeeded;
}
