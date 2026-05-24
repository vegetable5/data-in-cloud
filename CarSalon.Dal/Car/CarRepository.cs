using AutoMapper;
using CarSalon.Model.Car;
using Microsoft.EntityFrameworkCore;

namespace CarSalon.Dal.Car;

public class CarRepository : ICarRepository
{
    private readonly SqlDbContext _db;
    private readonly IMapper _mapper;

    public CarRepository(SqlDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    public async Task<CarDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var dao = await _db.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        return dao is null ? null : _mapper.Map<CarDto>(dao);
    }

    public async Task<IReadOnlyList<CarDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var daos = await _db.Cars.AsNoTracking().ToListAsync(cancellationToken);
        return _mapper.Map<List<CarDto>>(daos);
    }

    public async Task<CarDto> CreateAsync(CarDto car, CancellationToken cancellationToken = default)
    {
        var dao = _mapper.Map<CarDao>(car);
        dao.Id = 0;
        _db.Cars.Add(dao);
        await _db.SaveChangesAsync(cancellationToken);
        return _mapper.Map<CarDto>(dao);
    }

    public async Task UpdateAsync(CarDto car, CancellationToken cancellationToken = default)
    {
        var dao = _mapper.Map<CarDao>(car);
        _db.Cars.Update(dao);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var dao = await _db.Cars.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (dao is null)
        {
            return;
        }

        _db.Cars.Remove(dao);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
