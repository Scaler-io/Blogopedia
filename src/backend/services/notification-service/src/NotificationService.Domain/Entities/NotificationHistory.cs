using NotificationService.Domain.Enums;

namespace NotificationService.Domain.Entities;

public sealed class NotificationHistory
{
    public string NotificationId { get; set; } = string.Empty;

    public string Tenant { get; set; } = string.Empty;

    public Guid EventId { get; set; }

    public string CorrelationId { get; set; } = string.Empty;

    public string Channel { get; set; } = NotificationChannels.Email;

    public string TemplateName { get; set; } = string.Empty;

    public string RecipientEmail { get; set; } = string.Empty;

    public string RecipientPhone { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string PlaceholderData { get; set; } = "[]";

    public string Status { get; set; } = NotificationHistoryStatuses.Pending;

    public int AttemptCount { get; set; }

    public string LastError { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset NextAttemptAt { get; set; }

    public DateTimeOffset? SentAt { get; set; }
}
