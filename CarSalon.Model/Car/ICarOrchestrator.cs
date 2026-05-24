namespace CarSalon.Model.Car;

public interface ICarOrchestrator
{
    Task<CarDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CarDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CarDto> CreateAsync(CarDto car, CancellationToken cancellationToken = default);
    Task<CarDto> UpdateAsync(CarDto car, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
