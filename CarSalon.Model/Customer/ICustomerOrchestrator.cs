namespace CarSalon.Model.Customer;

public interface ICustomerOrchestrator
{
    Task<CustomerDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerDto> CreateAsync(CustomerDto customer, CancellationToken cancellationToken = default);
    Task<CustomerDto> UpdateAsync(CustomerDto customer, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
