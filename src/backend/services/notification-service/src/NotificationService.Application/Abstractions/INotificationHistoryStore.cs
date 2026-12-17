using NotificationService.Domain.Entities;

namespace NotificationService.Application.Abstractions;

public interface INotificationHistoryStore
{
    Task EnsureCreatedAsync(CancellationToken cancellationToken = default);

    Task<NotificationHistory?> FindByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default);

    Task AddAsync(NotificationHistory history, CancellationToken cancellationToken = default);

    Task UpdateAsync(NotificationHistory history, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationHistory>> GetDueUnsentAsync(DateTimeOffset now, int maxAttempts, CancellationToken cancellationToken = default);
}
