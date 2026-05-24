namespace CarSalon.Model.Purchase;

public interface IPurchaseOrchestrator
{
    Task<PurchaseDto> CreateAsync(PurchaseDto purchase, CancellationToken cancellationToken = default);

    Task<PurchaseDto> UpdateAsync(PurchaseDto purchase, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid customerId, int carId, CancellationToken cancellationToken = default);

    Task<PurchaseDto> GetAsync(Guid customerId, int carId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PurchaseDto>> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default);
}
