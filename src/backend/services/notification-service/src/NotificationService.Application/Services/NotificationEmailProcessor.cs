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
                new() { Key = "[expiresInMinutes]", Value = RemainingMinutes(message.ExpiresAt).ToString() }
            };

            await PersistAndSendAsync(
                message,
                EmailTemplateNames.AdminTwoFactor,
                "Your Blogopedia admin verification code",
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
                new() { Key = "[expiresInMinutes]", Value = RemainingMinutes(message.ExpiresAt).ToString() }
            };

            await PersistAndSendAsync(
                message,
                EmailTemplateNames.AdminPasswordReset,
                "Reset your Blogopedia admin password",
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
        string templateName,
        string subject,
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

            var tenant = message switch
            {
                AdminTwoFactorCodeIssued twoFactor => twoFactor.Tenant,
                AdminPasswordResetRequested reset => reset.Tenant,
                _ => Tenants.Admin
            };
            var recipient = message switch
            {
                AdminTwoFactorCodeIssued twoFactor => twoFactor.Email,
                AdminPasswordResetRequested reset => reset.Email,
                _ => string.Empty
            };

            var now = DateTimeOffset.UtcNow;
            var history = new NotificationHistory
            {
                NotificationId = Guid.NewGuid().ToString("N"),
                Tenant = string.IsNullOrWhiteSpace(tenant) ? Tenants.Admin : tenant,
                EventId = message.EventId,
                CorrelationId = message.CorrelationId,
                TemplateName = templateName,
                RecipientEmail = recipient,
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
                "Recorded notification {NotificationId} for event {EventId} template {TemplateName}",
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
                var html = renderer.Render(template, history.PlaceholderData);
                await emailSender.SendAsync(
                    new EmailMessage
                    {
                        To = history.RecipientEmail,
                        Subject = history.Subject,
                        HtmlBody = html
                    },
                    cancellationToken);

                history.Status = NotificationHistoryStatuses.Sent;
                history.LastError = string.Empty;
                history.SentAt = DateTimeOffset.UtcNow;
                await historyStore.UpdateAsync(history, cancellationToken);
                logger.Here().Information(
                    "Sent notification {NotificationId} for event {EventId} template {TemplateName}",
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

    private static int RemainingMinutes(DateTimeOffset expiresAt)
    {
        var minutes = (int)Math.Ceiling((expiresAt - DateTimeOffset.UtcNow).TotalMinutes);
        return Math.Max(1, minutes);
    }
}
