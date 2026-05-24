using CarSalon.Messaging;
using CarSalon.Messaging.Stats;
using CarSalon.Model.Events;

namespace CarSalon.IntegrationTests.Events;

public class InMemoryEventBus : IEventPublisher
{
    private readonly IEntityStatsService _stats;

    public InMemoryEventBus(IEntityStatsService stats)
    {
        _stats = stats;
    }

    public Task PublishAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        _stats.Record(domainEvent.EntityType, domainEvent.Operation);
        return Task.CompletedTask;
    }
}
