using CarSalon.Messaging;
using CarSalon.Model.Car;
using CarSalon.Model.Events;
using CarSalon.Model.Exceptions;

namespace CarSalon.Orchestrator.Car;

public class CarOrchestrator : ICarOrchestrator
{
    private const string EntityName = "Car";
    private const string EntityType = "car";

    private readonly ICarRepository _repository;
    private readonly IEventPublisher _publisher;

    public CarOrchestrator(ICarRepository repository, IEventPublisher publisher)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<CarDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var car = await _repository.GetByIdAsync(id, cancellationToken);
        if (car is null)
        {
            throw new EntityNotFoundException(EntityName, id);
        }

        return car;
    }

    public Task<IReadOnlyList<CarDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => _repository.GetAllAsync(cancellationToken);

    public async Task<CarDto> CreateAsync(CarDto car, CancellationToken cancellationToken = default)
    {
        car.AddedAt = DateTime.UtcNow;
        var created = await _repository.CreateAsync(car, cancellationToken);
        await _publisher.PublishAsync(new DomainEvent
        {
            EntityType = EntityType,
            Operation = EventOperation.Created,
            EntityId = created.Id.ToString(),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);
        return created;
    }

    public async Task<CarDto> UpdateAsync(CarDto car, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(car.Id, cancellationToken);
        if (existing is null)
        {
            throw new EntityNotFoundException(EntityName, car.Id);
        }

        car.AddedAt = existing.AddedAt; // keep original timestamp
        await _repository.UpdateAsync(car, cancellationToken);
        await _publisher.PublishAsync(new DomainEvent
        {
            EntityType = EntityType,
            Operation = EventOperation.Updated,
            EntityId = car.Id.ToString(),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);
        return car;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            throw new EntityNotFoundException(EntityName, id);
        }

        await _repository.DeleteAsync(id, cancellationToken);
    }
}
