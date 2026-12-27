using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace IdentityServer.Host.Services;

public sealed class UserAccountService(
    UserManager<UserUser> userManager,
    UserIdentityDbContext userDb,
    UserProfileService profileService,
    IIdentityEmailEventPublisher emailEvents,
    IHostEnvironment environment,
    Serilog.ILogger logger)
{
    public const string ConfirmationIssuedAtToken = "EmailConfirmationIssuedAt";
    public const string TokenProvider = "Blogopedia";
    public static readonly TimeSpan ConfirmationLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    public async Task<UserRegistrationResult> RegisterAsync(UserRegistrationInput input, string correlationId, Func<UserUser, string, string> confirmationUrlFactory, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var email = input.Email.Trim();
            var existing = await userManager.FindByEmailAsync(email);
            if (existing is not null)
            {
                return UserRegistrationResult.Failed("Input.Email", "An account with this email already exists.");
            }

            var user = new UserUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = false,
                DisplayName = DisplayNameFromEmail(email),
                AccountType = input.AccountType,
                AccountStatus = AccountStatuses.PendingEmailConfirmation,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var created = await userManager.CreateAsync(user, input.Password);
            if (!created.Succeeded)
            {
                return UserRegistrationResult.IdentityFailed(created.Errors.Select(error => error.Description));
            }

            var roleResult = await userManager.AddToRoleAsync(user, Roles.User);
            if (!roleResult.Succeeded)
            {
                return UserRegistrationResult.IdentityFailed(roleResult.Errors.Select(error => error.Description));
            }

            var permissions = await profileService.GetPermissionsAsync(user, cancellationToken);
            await emailEvents.PublishAsync(
                new AccountRegistered
                {
                    EventId = Guid.NewGuid(),
                    OccurredAt = DateTimeOffset.UtcNow,
                    CorrelationId = correlationId,
                    UserId = user.Id,
                    Tenant = Tenants.User,
                    Email = email,
                    DisplayName = user.DisplayName,
                    AccountType = user.AccountType,
                    Roles = [Roles.User],
                    Permissions = permissions
                },
                cancellationToken);

            await IssueConfirmationAsync(user, correlationId, confirmationUrlFactory, cancellationToken);
            logger.Here().Information("Registered user-tenant account {AccountId} as {AccountType}", user.Id, user.AccountType);
            return UserRegistrationResult.Success(user);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<UserConfirmationResult> ConfirmEmailAsync(string userId, string token, string correlationId, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return UserConfirmationResult.Failed("The confirmation link is invalid or expired.");
            }

            if (user.EmailConfirmed)
            {
                return UserConfirmationResult.Success(user, user.AccountStatus);
            }

            string decoded;
            try
            {
                decoded = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return UserConfirmationResult.Failed("The confirmation link is invalid or expired.");
            }

            var confirmed = await userManager.ConfirmEmailAsync(user, decoded);
            if (!confirmed.Succeeded)
            {
                return UserConfirmationResult.Failed("The confirmation link is invalid or expired.");
            }

            if (string.Equals(user.AccountType, AccountTypes.Author, StringComparison.Ordinal))
            {
                user.AccountStatus = AccountStatuses.PendingApproval;
                await userManager.UpdateAsync(user);

                var application = await userDb.AuthorApplications
                    .Where(row => row.UserId == user.Id && row.Status == AuthorApplicationStatuses.Pending)
                    .OrderByDescending(row => row.SubmittedAt)
                    .FirstOrDefaultAsync(cancellationToken);
                if (application is not null)
                {
                    await emailEvents.PublishAsync(
                        new AuthorApplicationSubmitted
                        {
                            EventId = Guid.NewGuid(),
                            OccurredAt = DateTimeOffset.UtcNow,
                            CorrelationId = correlationId,
                            ApplicationId = application.ApplicationId,
                            UserId = user.Id,
                            Email = user.Email ?? string.Empty,
                            DisplayName = user.DisplayName,
                            Source = application.Source,
                            SubmittedAt = application.SubmittedAt
                        },
                        cancellationToken);
                }
            }
            else
            {
                user.AccountStatus = AccountStatuses.Active;
                await userManager.UpdateAsync(user);
            }

            await emailEvents.PublishAsync(
                new AccountEmailConfirmed
                {
                    EventId = Guid.NewGuid(),
                    OccurredAt = DateTimeOffset.UtcNow,
                    CorrelationId = correlationId,
                    UserId = user.Id,
                    Tenant = Tenants.User,
                    AccountStatus = user.AccountStatus
                },
                cancellationToken);

            logger.Here().Information("Confirmed email for {AccountId} with status {AccountStatus}", user.Id, user.AccountStatus);
            return UserConfirmationResult.Success(user, user.AccountStatus);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<UserResendResult> ResendConfirmationAsync(
        string email,
        string correlationId,
        Func<UserUser, string, string> confirmationUrlFactory,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await userManager.FindByEmailAsync(email.Trim());
            if (user is null || user.EmailConfirmed || user.AccountStatus != AccountStatuses.PendingEmailConfirmation)
            {
                return UserResendResult.Accepted(0);
            }

            var wait = await GetResendWaitSecondsAsync(user);
            if (wait > 0)
            {
                return UserResendResult.Cooldown(wait);
            }

            await IssueConfirmationAsync(user, correlationId, confirmationUrlFactory, cancellationToken);
            return UserResendResult.Accepted(60);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task RequestPasswordResetAsync(
        string email,
        string correlationId,
        Func<UserUser, string, string> resetUrlFactory,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await userManager.FindByEmailAsync(email.Trim());
            if (user is null || user.AccountStatus == AccountStatuses.Deactivated)
            {
                logger.Here().Information("User forgot-password requested for an unknown or deactivated email");
                return;
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var resetUrl = resetUrlFactory(user, encoded);
            await emailEvents.PublishAsync(
                new UserPasswordResetRequested
                {
                    EventId = Guid.NewGuid(),
                    OccurredAt = DateTimeOffset.UtcNow,
                    CorrelationId = correlationId,
                    AccountId = user.Id,
                    Tenant = Tenants.User,
                    Email = user.Email ?? email,
                    DisplayName = user.DisplayName,
                    ResetUrl = resetUrl,
                    ExpiresAt = DateTimeOffset.UtcNow.Add(ConfirmationLifetime)
                },
                cancellationToken);

            if (environment.IsDevelopment())
            {
                logger.Here().Information("Development user password reset URL for {AccountId}: {ResetUrl}", user.Id, resetUrl);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task IssueConfirmationAsync(
        UserUser user,
        string correlationId,
        Func<UserUser, string, string> confirmationUrlFactory,
        CancellationToken cancellationToken)
    {
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var confirmationUrl = confirmationUrlFactory(user, encoded);
        await userManager.SetAuthenticationTokenAsync(
            user,
            TokenProvider,
            ConfirmationIssuedAtToken,
            DateTimeOffset.UtcNow.ToString("O"));

        await emailEvents.PublishAsync(
            new UserEmailConfirmationRequested
            {
                EventId = Guid.NewGuid(),
                OccurredAt = DateTimeOffset.UtcNow,
                CorrelationId = correlationId,
                AccountId = user.Id,
                Tenant = Tenants.User,
                Email = user.Email ?? string.Empty,
                DisplayName = user.DisplayName,
                ConfirmationUrl = confirmationUrl,
                ExpiresAt = DateTimeOffset.UtcNow.Add(ConfirmationLifetime)
            },
            cancellationToken);

        if (environment.IsDevelopment())
        {
            logger.Here().Information("Development user email confirmation URL for {AccountId}: {ConfirmationUrl}", user.Id, confirmationUrl);
        }
    }

    private async Task<int> GetResendWaitSecondsAsync(UserUser user)
    {
        var stored = await userManager.GetAuthenticationTokenAsync(user, TokenProvider, ConfirmationIssuedAtToken);
        if (!DateTimeOffset.TryParse(stored, out var issuedAt))
        {
            return 0;
        }

        var elapsed = DateTimeOffset.UtcNow - issuedAt;
        if (elapsed >= ResendCooldown)
        {
            return 0;
        }

        return (int)Math.Ceiling((ResendCooldown - elapsed).TotalSeconds);
    }

    private static string DisplayNameFromEmail(string email)
    {
        var local = email.Split('@', 2)[0].Trim();
        if (local.Length == 0)
        {
            local = email.Trim();
        }

        return local.Length <= 60 ? local : local[..60];
    }
}

public sealed class UserRegistrationInput
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string AccountType { get; set; } = AccountTypes.Reader;
}

public sealed record UserRegistrationResult(bool Succeeded, UserUser? User, string? Field, IReadOnlyList<string> Errors)
{
    public static UserRegistrationResult Success(UserUser user) => new(true, user, null, []);

    public static UserRegistrationResult Failed(string field, string error) => new(false, null, field, [error]);

    public static UserRegistrationResult IdentityFailed(IEnumerable<string> errors) =>
        new(false, null, "Input.Password", errors.ToArray());
}

public sealed record UserConfirmationResult(bool Succeeded, UserUser? User, string? AccountStatus, string? Error)
{
    public static UserConfirmationResult Success(UserUser user, string status) => new(true, user, status, null);

    public static UserConfirmationResult Failed(string error) => new(false, null, null, error);
}

public sealed record UserResendResult(bool Succeeded, int ResendWaitSeconds, string? Error)
{
    public static UserResendResult Accepted(int wait) => new(true, wait, null);

    public static UserResendResult Cooldown(int wait) => new(false, wait, "Wait before requesting another confirmation email.");
}
