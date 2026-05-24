using CarSalon.Model.Events;

namespace CarSalon.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default);
}
