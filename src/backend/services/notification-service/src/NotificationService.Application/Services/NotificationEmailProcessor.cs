using System.Globalization;
using System.Text.Json;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using Microsoft.Extensions.Options;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Application.Services;

public sealed class NotificationEmailProcessor(
    INotificationHistoryStore historyStore,
    IEmailTemplateStore templateStore,
    EmailTemplateRenderer renderer,
    IEmailSender emailSender,
    ISmsSender smsSender,
    IOptions<NotificationRetryOptions> retryOptions,
    Serilog.ILogger logger)
{
    public async Task HandleAsync(AdminTwoFactorCodeIssued message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = message.DisplayName },
                new() { Key = "[code]", Value = message.Code },
                new() { Key = "[expiresInMinutes]", Value = RemainingMinutes(message.ExpiresAt).ToString(CultureInfo.InvariantCulture) }
            };

            await PersistAndSendAsync(
                message,
                NotificationChannels.Email,
                EmailTemplateNames.AdminTwoFactor,
                "Your Blogopedia admin verification code",
                message.Tenant,
                recipientEmail: message.Email,
                recipientPhone: string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(UserEmailConfirmationRequested message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = message.DisplayName },
                new() { Key = "[confirmationUrl]", Value = message.ConfirmationUrl },
                new() { Key = "[expiresInMinutes]", Value = RemainingMinutes(message.ExpiresAt).ToString(CultureInfo.InvariantCulture) }
            };

            await PersistAndSendAsync(
                message,
                NotificationChannels.Email,
                EmailTemplateNames.UserEmailConfirmation,
                "Confirm your Blogopedia email",
                message.Tenant,
                recipientEmail: message.Email,
                recipientPhone: string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(UserPasswordResetRequested message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = message.DisplayName },
                new() { Key = "[resetUrl]", Value = message.ResetUrl },
                new() { Key = "[expiresInMinutes]", Value = RemainingMinutes(message.ExpiresAt).ToString(CultureInfo.InvariantCulture) }
            };

            await PersistAndSendAsync(
                message,
                NotificationChannels.Email,
                EmailTemplateNames.UserPasswordReset,
                "Reset your Blogopedia password",
                message.Tenant,
                recipientEmail: message.Email,
                recipientPhone: string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(AdminPasswordResetRequested message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = message.DisplayName },
                new() { Key = "[resetUrl]", Value = message.ResetUrl },
                new() { Key = "[expiresInMinutes]", Value = RemainingMinutes(message.ExpiresAt).ToString(CultureInfo.InvariantCulture) }
            };

            await PersistAndSendAsync(
                message,
                NotificationChannels.Email,
                EmailTemplateNames.AdminPasswordReset,
                "Reset your Blogopedia admin password",
                message.Tenant,
                recipientEmail: message.Email,
                recipientPhone: string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(AdminSecurityCodeIssued message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var (kicker, heading, summary, smsLabel, subjectLabel) = DescribePurpose(message.Purpose);
            var expiresIn = RemainingMinutes(message.ExpiresAt).ToString(CultureInfo.InvariantCulture);
            var isSms = string.Equals(message.Channel, AdminSecurityChannels.Sms, StringComparison.OrdinalIgnoreCase);

            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = message.DisplayName },
                new() { Key = "[code]", Value = message.Code },
                new() { Key = "[expiresInMinutes]", Value = expiresIn },
                new() { Key = "[purposeKicker]", Value = kicker },
                new() { Key = "[purposeHeading]", Value = heading },
                new() { Key = "[purposeSummary]", Value = summary },
                new() { Key = "[purposeLabel]", Value = smsLabel }
            };

            await PersistAndSendAsync(
                message,
                isSms ? NotificationChannels.Sms : NotificationChannels.Email,
                isSms ? EmailTemplateNames.AdminSecurityCodeSms : EmailTemplateNames.AdminSecurityCode,
                isSms ? $"Blogopedia {smsLabel} SMS code" : $"Your Blogopedia admin {subjectLabel} code",
                message.Tenant,
                recipientEmail: message.Email ?? string.Empty,
                recipientPhone: message.PhoneNumber ?? string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(UserTwoFactorCodeIssued message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = message.DisplayName },
                new() { Key = "[code]", Value = message.Code },
                new() { Key = "[expiresInMinutes]", Value = RemainingMinutes(message.ExpiresAt).ToString(CultureInfo.InvariantCulture) }
            };

            await PersistAndSendAsync(
                message,
                NotificationChannels.Email,
                EmailTemplateNames.UserTwoFactor,
                "Your Blogopedia verification code",
                message.Tenant,
                recipientEmail: message.Email,
                recipientPhone: string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(UserSecurityCodeIssued message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var (kicker, heading, summary, smsLabel, subjectLabel) = DescribeUserPurpose(message.Purpose);
            var expiresIn = RemainingMinutes(message.ExpiresAt).ToString(CultureInfo.InvariantCulture);
            var isSms = string.Equals(message.Channel, AdminSecurityChannels.Sms, StringComparison.OrdinalIgnoreCase);

            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = message.DisplayName },
                new() { Key = "[code]", Value = message.Code },
                new() { Key = "[expiresInMinutes]", Value = expiresIn },
                new() { Key = "[purposeKicker]", Value = kicker },
                new() { Key = "[purposeHeading]", Value = heading },
                new() { Key = "[purposeSummary]", Value = summary },
                new() { Key = "[purposeLabel]", Value = smsLabel }
            };

            await PersistAndSendAsync(
                message,
                isSms ? NotificationChannels.Sms : NotificationChannels.Email,
                isSms ? EmailTemplateNames.UserSecurityCodeSms : EmailTemplateNames.UserSecurityCode,
                isSms ? $"Blogopedia {smsLabel} SMS code" : $"Your Blogopedia {subjectLabel} code",
                message.Tenant,
                recipientEmail: message.Email ?? string.Empty,
                recipientPhone: message.PhoneNumber ?? string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(UserAccountSecurityChanged message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var (heading, summary, subject) = DescribeUserSecurityChange(message.Change);
            var displayName = string.IsNullOrWhiteSpace(message.DisplayName) ? message.Email : message.DisplayName;
            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = displayName },
                new() { Key = "[changeHeading]", Value = heading },
                new() { Key = "[changeSummary]", Value = summary },
                new()
                {
                    Key = "[occurredAtUtc]",
                    Value = message.OccurredAt.ToUniversalTime().ToString("dd MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture)
                }
            };

            await PersistAndSendAsync(
                message,
                NotificationChannels.Email,
                EmailTemplateNames.UserSecurityChanged,
                subject,
                message.Tenant,
                recipientEmail: message.Email,
                recipientPhone: string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task HandleAsync(AdminAccountSecurityChanged message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var (heading, summary, subject) = DescribeSecurityChange(message.Change);
            var displayName = string.IsNullOrWhiteSpace(message.DisplayName) ? message.Email : message.DisplayName;
            var placeholders = new List<EmailPlaceholder>
            {
                new() { Key = "[displayName]", Value = displayName },
                new() { Key = "[changeHeading]", Value = heading },
                new() { Key = "[changeSummary]", Value = summary },
                new()
                {
                    Key = "[occurredAtUtc]",
                    Value = message.OccurredAt.ToUniversalTime().ToString("dd MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture)
                }
            };

            await PersistAndSendAsync(
                message,
                NotificationChannels.Email,
                EmailTemplateNames.AdminSecurityChanged,
                subject,
                message.Tenant,
                recipientEmail: message.Email,
                recipientPhone: string.Empty,
                placeholders,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task RetryDueAsync(CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var options = retryOptions.Value;
            var due = await historyStore.GetDueUnsentAsync(DateTimeOffset.UtcNow, options.MaxAttempts, cancellationToken);
            foreach (var history in due)
            {
                if (history.AttemptCount >= options.MaxAttempts)
                {
                    history.Status = NotificationHistoryStatuses.Dead;
                    history.UpdatedAt = DateTimeOffset.UtcNow;
                    await historyStore.UpdateAsync(history, cancellationToken);
                    logger.Here().Information(
                        "Notification {NotificationId} moved to Dead after {AttemptCount} attempts",
                        history.NotificationId,
                        history.AttemptCount);
                    continue;
                }

                await SendExistingAsync(history, cancellationToken);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task PersistAndSendAsync(
        IBlogopediaEvent message,
        string channel,
        string templateName,
        string subject,
        string tenant,
        string recipientEmail,
        string recipientPhone,
        IReadOnlyList<EmailPlaceholder> placeholders,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var existing = await historyStore.FindByEventIdAsync(message.EventId, cancellationToken);
            if (existing is not null)
            {
                logger.Here().Information(
                    "Skipping duplicate notification event {EventId} for template {TemplateName}",
                    message.EventId,
                    templateName);
                return;
            }

            var now = DateTimeOffset.UtcNow;
            var history = new NotificationHistory
            {
                NotificationId = Guid.NewGuid().ToString("N"),
                Tenant = string.IsNullOrWhiteSpace(tenant) ? Tenants.Admin : tenant,
                EventId = message.EventId,
                CorrelationId = message.CorrelationId,
                Channel = channel,
                TemplateName = templateName,
                RecipientEmail = recipientEmail,
                RecipientPhone = recipientPhone,
                Subject = subject,
                PlaceholderData = JsonSerializer.Serialize(placeholders),
                Status = NotificationHistoryStatuses.Pending,
                AttemptCount = 0,
                CreatedAt = now,
                UpdatedAt = now,
                NextAttemptAt = now
            };

            await historyStore.AddAsync(history, cancellationToken);
            logger.Here().Information(
                "Recorded {Channel} notification {NotificationId} for event {EventId} template {TemplateName}",
                history.Channel,
                history.NotificationId,
                history.EventId,
                history.TemplateName);

            await SendExistingAsync(history, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task SendExistingAsync(NotificationHistory history, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var options = retryOptions.Value;
            history.AttemptCount += 1;
            history.UpdatedAt = DateTimeOffset.UtcNow;

            try
            {
                var template = await templateStore.GetTemplateAsync(history.TemplateName, cancellationToken);
                var rendered = renderer.Render(template, history.PlaceholderData);

                if (string.Equals(history.Channel, NotificationChannels.Sms, StringComparison.OrdinalIgnoreCase))
                {
                    await smsSender.SendAsync(
                        new SmsMessage
                        {
                            To = history.RecipientPhone,
                            Body = rendered.Trim()
                        },
                        cancellationToken);
                }
                else
                {
                    await emailSender.SendAsync(
                        new EmailMessage
                        {
                            To = history.RecipientEmail,
                            Subject = history.Subject,
                            HtmlBody = rendered
                        },
                        cancellationToken);
                }

                history.Status = NotificationHistoryStatuses.Sent;
                history.LastError = string.Empty;
                history.SentAt = DateTimeOffset.UtcNow;
                await historyStore.UpdateAsync(history, cancellationToken);
                logger.Here().Information(
                    "Sent {Channel} notification {NotificationId} for event {EventId} template {TemplateName}",
                    history.Channel,
                    history.NotificationId,
                    history.EventId,
                    history.TemplateName);
            }
            catch (Exception ex)
            {
                history.LastError = ex.Message;
                history.NextAttemptAt = DateTimeOffset.UtcNow.AddSeconds(options.RetryDelaySeconds);
                history.Status = history.AttemptCount >= options.MaxAttempts
                    ? NotificationHistoryStatuses.Dead
                    : NotificationHistoryStatuses.Failed;
                await historyStore.UpdateAsync(history, cancellationToken);
                logger.Here().Error(
                    ex,
                    "Notification {NotificationId} send failed on attempt {AttemptCount} with status {Status}",
                    history.NotificationId,
                    history.AttemptCount,
                    history.Status);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private static (string Kicker, string Heading, string Summary, string SmsLabel, string SubjectLabel) DescribePurpose(string purpose) =>
        purpose switch
        {
            AdminSecurityPurposes.PasswordChange => (
                "Password security",
                "Confirm your password change",
                "A password change was requested in Blogopedia Account Center. Enter this 6-digit verification code to set your new password.",
                "password verification",
                "password verification"),
            AdminSecurityPurposes.PhoneVerify => (
                "Phone verification",
                "Verify your mobile phone number",
                "Enter this 6-digit verification code in Blogopedia Account Center to confirm your mobile number for SMS security codes.",
                "phone verification",
                "phone verification"),
            AdminSecurityPurposes.TwoFactorToggle => (
                "Two-factor security",
                "Confirm your two-factor change",
                "Enter this 6-digit verification code in Blogopedia Account Center to update your two-factor verification settings.",
                "two-factor verification",
                "two-factor verification"),
            AdminSecurityPurposes.IdentityConfigChange => (
                "Identity console security",
                "Confirm identity configuration changes",
                "Someone asked to unlock editing in the Blogopedia Identity console. Enter this 6-digit verification code to change clients, scopes, resources, or secrets. If this was not you, change your password now.",
                "identity console unlock",
                "identity console verification"),
            _ => (
                "Sign-in verification",
                "Confirm your admin sign-in",
                "A Blogopedia admin sign-in is waiting for a verification code. Enter this code on the Admin login page to continue.",
                "sign-in",
                "verification")
        };

    private static (string Kicker, string Heading, string Summary, string SmsLabel, string SubjectLabel) DescribeUserPurpose(string purpose) =>
        purpose switch
        {
            AdminSecurityPurposes.PhoneVerify => (
                "Phone verification",
                "Verify your mobile phone number",
                "Enter this 6-digit verification code in Blogopedia Account Center to confirm your mobile number for SMS security codes.",
                "phone verification",
                "phone verification"),
            AdminSecurityPurposes.TwoFactorToggle => (
                "Two-factor security",
                "Confirm your two-factor change",
                "Enter this 6-digit verification code in Blogopedia Account Center to update your two-factor verification settings.",
                "two-factor verification",
                "two-factor verification"),
            _ => (
                "Sign-in verification",
                "Confirm your sign-in",
                "A Blogopedia sign-in is waiting for a verification code. Enter this code on the sign-in page to continue.",
                "sign-in",
                "verification")
        };

    private static (string Heading, string Summary, string Subject) DescribeUserSecurityChange(string change) =>
        change switch
        {
            AdminSecurityChanges.PasswordChanged => (
                "Your password was changed",
                "The password for your Blogopedia account was updated and your security stamp was rotated.",
                "Blogopedia security notice: password changed"),
            AdminSecurityChanges.PhoneVerified => (
                "A mobile phone number was verified",
                "A mobile phone number was verified and saved on your Blogopedia account for SMS security codes.",
                "Blogopedia security notice: mobile number verified"),
            AdminSecurityChanges.TwoFactorEnabled => (
                "Two-factor verification was enabled",
                "Two-factor verification is now active on your Blogopedia account.",
                "Blogopedia security notice: two-factor enabled"),
            AdminSecurityChanges.TwoFactorDisabled => (
                "Two-factor verification was disabled",
                "Two-factor verification was turned off on your Blogopedia account.",
                "Blogopedia security notice: two-factor disabled"),
            AdminSecurityChanges.TwoFactorChannelChanged => (
                "Your two-factor channel was updated",
                "The delivery channel for two-factor verification codes on your Blogopedia account was changed.",
                "Blogopedia security notice: two-factor channel updated"),
            _ => (
                "Your account security settings changed",
                "A security setting on your Blogopedia account was updated.",
                "Blogopedia security notice: account security updated")
        };

    private static (string Heading, string Summary, string Subject) DescribeSecurityChange(string change) =>
        change switch
        {
            AdminSecurityChanges.PasswordChanged => (
                "Your admin password was changed",
                "The password for your Blogopedia admin account was updated and your security stamp was rotated.",
                "Blogopedia security notice: admin password changed"),
            AdminSecurityChanges.PhoneVerified => (
                "A mobile phone number was verified",
                "A mobile phone number was verified and saved on your Blogopedia admin account for SMS security codes.",
                "Blogopedia security notice: mobile number verified"),
            AdminSecurityChanges.TwoFactorEnabled => (
                "Two-factor verification was enabled",
                "Two-factor verification is now active on your Blogopedia admin account.",
                "Blogopedia security notice: two-factor enabled"),
            AdminSecurityChanges.TwoFactorDisabled => (
                "Two-factor verification was disabled",
                "Two-factor verification was turned off on your Blogopedia admin account.",
                "Blogopedia security notice: two-factor disabled"),
            AdminSecurityChanges.TwoFactorChannelChanged => (
                "Your two-factor channel was updated",
                "The delivery channel for two-factor verification codes on your Blogopedia admin account was changed.",
                "Blogopedia security notice: two-factor channel updated"),
            _ => (
                "Your account security settings changed",
                "A security setting on your Blogopedia admin account was updated.",
                "Blogopedia security notice: account security updated")
        };

    private static int RemainingMinutes(DateTimeOffset expiresAt)
    {
        var minutes = (int)Math.Ceiling((expiresAt - DateTimeOffset.UtcNow).TotalMinutes);
        return Math.Max(1, minutes);
    }
}
