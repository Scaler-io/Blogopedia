using NotificationService.Application.Abstractions;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Infrastructure.Persistence;

public sealed class InMemoryNotificationHistoryStore : INotificationHistoryStore
{
    private readonly Dictionary<string, NotificationHistory> _rows = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public Task EnsureCreatedAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<NotificationHistory?> FindByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_rows.Values.FirstOrDefault(row => row.EventId == eventId));
        }
    }

    public Task AddAsync(NotificationHistory history, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _rows[Key(history)] = Clone(history);
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(NotificationHistory history, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _rows[Key(history)] = Clone(history);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<NotificationHistory>> GetDueUnsentAsync(
        DateTimeOffset now,
        int maxAttempts,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            IReadOnlyList<NotificationHistory> due = _rows.Values
                .Where(row =>
                    (row.Status == NotificationHistoryStatuses.Pending || row.Status == NotificationHistoryStatuses.Failed)
                    && row.NextAttemptAt <= now
                    && row.AttemptCount < maxAttempts)
                .Select(Clone)
                .ToList();
            return Task.FromResult(due);
        }
    }

    public NotificationHistory? Get(string notificationId)
    {
        lock (_gate)
        {
            return _rows.Values.Where(row => row.NotificationId == notificationId).Select(Clone).FirstOrDefault();
        }
    }

    public IReadOnlyList<NotificationHistory> All()
    {
        lock (_gate)
        {
            return _rows.Values.Select(Clone).ToList();
        }
    }

    private static string Key(NotificationHistory history) => $"{history.Tenant}:{history.NotificationId}";

    private static NotificationHistory Clone(NotificationHistory history) =>
        new()
        {
            NotificationId = history.NotificationId,
            Tenant = history.Tenant,
            EventId = history.EventId,
            CorrelationId = history.CorrelationId,
            Channel = history.Channel,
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
}
