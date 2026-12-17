namespace Blogopedia.Contracts.Events;

public interface IBlogopediaEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredAt { get; }

    string CorrelationId { get; }
}
