using Azure;
using Azure.Data.Tables;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Infrastructure.Persistence;

internal sealed class NotificationHistoryEntity : ITableEntity
{
    public string PartitionKey { get; set; } = string.Empty;

    public string RowKey { get; set; } = string.Empty;

    public DateTimeOffset? Timestamp { get; set; }

    public ETag ETag { get; set; }

    public string EventId { get; set; } = string.Empty;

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

    public static NotificationHistoryEntity FromDomain(NotificationHistory history) =>
        new()
        {
            PartitionKey = history.Tenant,
            RowKey = history.NotificationId,
            EventId = history.EventId.ToString("D"),
            CorrelationId = history.CorrelationId,
            Channel = string.IsNullOrWhiteSpace(history.Channel) ? NotificationChannels.Email : history.Channel,
            TemplateName = history.TemplateName,
            RecipientEmail = history.RecipientEmail,
            RecipientPhone = history.RecipientPhone,
            Subject = history.Subject,
            PlaceholderData = history.PlaceholderData,
            Status = history.Status,
            AttemptCount = history.AttemptCount,
            LastError = history.LastError,
            CreatedAt = history.CreatedAt,
            UpdatedAt = history.UpdatedAt,
            NextAttemptAt = history.NextAttemptAt,
            SentAt = history.SentAt
        };

    public NotificationHistory ToDomain() =>
        new()
        {
            NotificationId = RowKey,
            Tenant = PartitionKey,
            EventId = Guid.Parse(EventId),
            CorrelationId = CorrelationId,
            Channel = string.IsNullOrWhiteSpace(Channel) ? NotificationChannels.Email : Channel,
            TemplateName = TemplateName,
            RecipientEmail = RecipientEmail,
            RecipientPhone = RecipientPhone ?? string.Empty,
            Subject = Subject,
            PlaceholderData = PlaceholderData,
            Status = Status,
            AttemptCount = AttemptCount,
            LastError = LastError,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt,
            NextAttemptAt = NextAttemptAt,
            SentAt = SentAt
        };
}
