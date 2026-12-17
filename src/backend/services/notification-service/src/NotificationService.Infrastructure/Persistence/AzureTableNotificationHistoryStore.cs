using Azure;
using Azure.Data.Tables;
using Blogopedia.Observability;
using Microsoft.Extensions.Options;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Infrastructure.Persistence;

public sealed class AzureTableNotificationHistoryStore(
    IOptions<AzureStorageOptions> options,
    Serilog.ILogger logger) : INotificationHistoryStore
{
    private readonly TableClient _table = new(options.Value.ConnectionString, options.Value.HistoryTableName);

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            await _table.CreateIfNotExistsAsync(cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<NotificationHistory?> FindByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var filter = TableClient.CreateQueryFilter($"EventId eq {eventId:D}");
            await foreach (var entity in _table.QueryAsync<NotificationHistoryEntity>(filter, cancellationToken: cancellationToken))
            {
                return entity.ToDomain();
            }

            return null;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task AddAsync(NotificationHistory history, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            await _table.AddEntityAsync(NotificationHistoryEntity.FromDomain(history), cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task UpdateAsync(NotificationHistory history, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            await _table.UpsertEntityAsync(NotificationHistoryEntity.FromDomain(history), TableUpdateMode.Replace, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IReadOnlyList<NotificationHistory>> GetDueUnsentAsync(
        DateTimeOffset now,
        int maxAttempts,
        CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var results = new List<NotificationHistory>();
            var pending = TableClient.CreateQueryFilter($"Status eq {NotificationHistoryStatuses.Pending}");
            var failed = TableClient.CreateQueryFilter($"Status eq {NotificationHistoryStatuses.Failed}");
            await CollectDueAsync(pending, now, maxAttempts, results, cancellationToken);
            await CollectDueAsync(failed, now, maxAttempts, results, cancellationToken);
            return results;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task CollectDueAsync(
        string filter,
        DateTimeOffset now,
        int maxAttempts,
        List<NotificationHistory> results,
        CancellationToken cancellationToken)
    {
        await foreach (var entity in _table.QueryAsync<NotificationHistoryEntity>(filter, cancellationToken: cancellationToken))
        {
            if (entity.NextAttemptAt <= now && entity.AttemptCount < maxAttempts)
            {
                results.Add(entity.ToDomain());
            }
        }
    }
}
