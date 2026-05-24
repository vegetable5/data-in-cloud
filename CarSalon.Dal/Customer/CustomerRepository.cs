using AutoMapper;
using CarSalon.Model.Customer;
using Microsoft.EntityFrameworkCore;

namespace CarSalon.Dal.Customer;

public class CustomerRepository : ICustomerRepository
{
    private readonly CosmosDbContext _db;
    private readonly IMapper _mapper;

    public CustomerRepository(CosmosDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dao = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        return dao is null ? null : _mapper.Map<CustomerDto>(dao);
    }

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var daos = await _db.Customers.AsNoTracking().ToListAsync(cancellationToken);
        return _mapper.Map<List<CustomerDto>>(daos);
    }

    public async Task<CustomerDto> CreateAsync(CustomerDto customer, CancellationToken cancellationToken = default)
    {
        var dao = _mapper.Map<CustomerDao>(customer);
        if (dao.Id == Guid.Empty)
        {
            dao.Id = Guid.NewGuid();
        }

        _db.Customers.Add(dao);
        await _db.SaveChangesAsync(cancellationToken);
        return _mapper.Map<CustomerDto>(dao);
    }

    public async Task UpdateAsync(CustomerDto customer, CancellationToken cancellationToken = default)
    {
        var dao = _mapper.Map<CustomerDao>(customer);
        _db.Customers.Update(dao);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dao = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (dao is null)
        {
            return;
        }

        _db.Customers.Remove(dao);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
