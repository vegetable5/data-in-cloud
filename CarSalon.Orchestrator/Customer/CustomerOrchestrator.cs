using CarSalon.Messaging;
using CarSalon.Model.Customer;
using CarSalon.Model.Events;
using CarSalon.Model.Exceptions;

namespace CarSalon.Orchestrator.Customer;

public class CustomerOrchestrator : ICustomerOrchestrator
{
    private const string EntityName = "Customer";
    private const string EntityType = "customer";

    private readonly ICustomerRepository _repository;
    private readonly IEventPublisher _publisher;

    public CustomerOrchestrator(ICustomerRepository repository, IEventPublisher publisher)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<CustomerDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var customer = await _repository.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            throw new EntityNotFoundException(EntityName, id);
        }

        return customer;
    }

    public Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => _repository.GetAllAsync(cancellationToken);

    public async Task<CustomerDto> CreateAsync(CustomerDto customer, CancellationToken cancellationToken = default)
    {
        customer.RegisteredAt = DateTime.UtcNow;
        var created = await _repository.CreateAsync(customer, cancellationToken);
        await _publisher.PublishAsync(new DomainEvent
        {
            EntityType = EntityType,
            Operation = EventOperation.Created,
            EntityId = created.Id.ToString(),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);
        return created;
    }

    public async Task<CustomerDto> UpdateAsync(CustomerDto customer, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(customer.Id, cancellationToken);
        if (existing is null)
        {
            throw new EntityNotFoundException(EntityName, customer.Id);
        }

        customer.RegisteredAt = existing.RegisteredAt;
        await _repository.UpdateAsync(customer, cancellationToken);
        await _publisher.PublishAsync(new DomainEvent
        {
            EntityType = EntityType,
            Operation = EventOperation.Updated,
            EntityId = customer.Id.ToString(),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);
        return customer;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            throw new EntityNotFoundException(EntityName, id);
        }

        await _repository.DeleteAsync(id, cancellationToken);
    }
}
