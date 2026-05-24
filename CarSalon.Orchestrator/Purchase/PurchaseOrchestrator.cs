using System.Text.Json;
using CarSalon.Messaging;
using CarSalon.Model.Car;
using CarSalon.Model.Customer;
using CarSalon.Model.Events;
using CarSalon.Model.Exceptions;
using CarSalon.Model.Purchase;
using CarSalon.Platform.BlobStorage;

namespace CarSalon.Orchestrator.Purchase;

public class PurchaseOrchestrator : IPurchaseOrchestrator
{
    private const string EntityName = "Purchase";
    private const string EntityType = "purchase";

    private readonly ICustomerOrchestrator _customerOrchestrator;
    private readonly ICarOrchestrator _carOrchestrator;
    private readonly IBlobStorage _blobStorage;
    private readonly IEventPublisher _publisher;

    public PurchaseOrchestrator(
        ICustomerOrchestrator customerOrchestrator,
        ICarOrchestrator carOrchestrator,
        IBlobStorage blobStorage,
        IEventPublisher publisher)
    {
        _customerOrchestrator = customerOrchestrator;
        _carOrchestrator = carOrchestrator;
        _blobStorage = blobStorage;
        _publisher = publisher;
    }

    public async Task<PurchaseDto> CreateAsync(PurchaseDto purchase, CancellationToken cancellationToken = default)
    {
        await _customerOrchestrator.GetByIdAsync(purchase.CustomerId, cancellationToken);
        await _carOrchestrator.GetByIdAsync(purchase.CarId, cancellationToken);

        var blobName = BuildBlobName(purchase.CustomerId, purchase.CarId);

        if (await _blobStorage.ExistsAsync(blobName, cancellationToken))
        {
            throw new ConflictException(
                $"{EntityName} for customer '{purchase.CustomerId}' and car '{purchase.CarId}' already exists.");
        }

        purchase.CreatedAt = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(purchase);
        await _blobStorage.UploadJsonAsync(blobName, json, overwrite: false, cancellationToken);

        await _publisher.PublishAsync(new DomainEvent
        {
            EntityType = EntityType,
            Operation = EventOperation.Created,
            EntityId = BuildCompositeId(purchase.CustomerId, purchase.CarId),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);

        return purchase;
    }

    public async Task<PurchaseDto> UpdateAsync(PurchaseDto purchase, CancellationToken cancellationToken = default)
    {
        await _customerOrchestrator.GetByIdAsync(purchase.CustomerId, cancellationToken);
        await _carOrchestrator.GetByIdAsync(purchase.CarId, cancellationToken);

        var blobName = BuildBlobName(purchase.CustomerId, purchase.CarId);
        var existingJson = await _blobStorage.DownloadJsonAsync(blobName, cancellationToken);
        if (existingJson is null)
        {
            throw new EntityNotFoundException(EntityName, BuildCompositeId(purchase.CustomerId, purchase.CarId));
        }

        var existing = JsonSerializer.Deserialize<PurchaseDto>(existingJson)!;

        purchase.CreatedAt = existing.CreatedAt; // keep original timestamp
        var json = JsonSerializer.Serialize(purchase);
        await _blobStorage.UploadJsonAsync(blobName, json, overwrite: true, cancellationToken);

        await _publisher.PublishAsync(new DomainEvent
        {
            EntityType = EntityType,
            Operation = EventOperation.Updated,
            EntityId = BuildCompositeId(purchase.CustomerId, purchase.CarId),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);

        return purchase;
    }

    public async Task DeleteAsync(Guid customerId, int carId, CancellationToken cancellationToken = default)
    {
        var blobName = BuildBlobName(customerId, carId);
        var deleted = await _blobStorage.DeleteIfExistsAsync(blobName, cancellationToken);
        if (!deleted)
        {
            throw new EntityNotFoundException(EntityName, BuildCompositeId(customerId, carId));
        }
    }

    public async Task<PurchaseDto> GetAsync(Guid customerId, int carId, CancellationToken cancellationToken = default)
    {
        var blobName = BuildBlobName(customerId, carId);
        var json = await _blobStorage.DownloadJsonAsync(blobName, cancellationToken);
        if (json is null)
        {
            throw new EntityNotFoundException(EntityName, BuildCompositeId(customerId, carId));
        }

        return JsonSerializer.Deserialize<PurchaseDto>(json)!;
    }

    public async Task<IReadOnlyList<PurchaseDto>> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        await _customerOrchestrator.GetByIdAsync(customerId, cancellationToken);

        var prefix = $"{customerId}/";
        var blobNames = await _blobStorage.ListByPrefixAsync(prefix, cancellationToken);
        var result = new List<PurchaseDto>();
        foreach (var blobName in blobNames)
        {
            var json = await _blobStorage.DownloadJsonAsync(blobName, cancellationToken);
            if (json is null)
            {
                continue;
            }

            var dto = JsonSerializer.Deserialize<PurchaseDto>(json);
            if (dto is not null)
            {
                result.Add(dto);
            }
        }

        return result;
    }

    private static string BuildBlobName(Guid customerId, int carId) => $"{customerId}/{carId}.json";

    private static string BuildCompositeId(Guid customerId, int carId) => $"{customerId}/{carId}";
}
