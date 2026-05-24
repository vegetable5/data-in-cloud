using System.Collections.Concurrent;
using CarSalon.Model.Customer;

namespace CarSalon.IntegrationTests.Customer;

public class InMemoryCustomerRepository : ICustomerRepository
{
    private readonly ConcurrentDictionary<Guid, CustomerDto> _store = new();

    public Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(id, out var dto);
        return Task.FromResult(dto is null ? null : Clone(dto));
    }

    public Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CustomerDto> snapshot = _store.Values.Select(Clone).ToList();
        return Task.FromResult(snapshot);
    }

    public Task<CustomerDto> CreateAsync(CustomerDto customer, CancellationToken cancellationToken = default)
    {
        if (customer.Id == Guid.Empty)
        {
            customer.Id = Guid.NewGuid();
        }

        var stored = Clone(customer);
        _store[stored.Id] = stored;
        return Task.FromResult(Clone(stored));
    }

    public Task UpdateAsync(CustomerDto customer, CancellationToken cancellationToken = default)
    {
        _store[customer.Id] = Clone(customer);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _store.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    private static CustomerDto Clone(CustomerDto source) => new()
    {
        Id = source.Id,
        FullName = source.FullName,
        Email = source.Email,
        PhoneNumber = source.PhoneNumber,
        BirthDate = source.BirthDate,
        RegisteredAt = source.RegisteredAt
    };
}
