using CarSalon.Messaging;
using CarSalon.Model.Car;
using CarSalon.Model.Events;
using CarSalon.Model.Exceptions;
using CarSalon.Orchestrator.Car;
using FluentAssertions;
using Moq;

namespace CarSalon.UnitTests.Car;

public class CarOrchestratorTests
{
    private readonly Mock<ICarRepository> _repository = new(MockBehavior.Strict);
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly CarOrchestrator _sut;

    public CarOrchestratorTests()
    {
        _sut = new CarOrchestrator(_repository.Object, _publisher.Object);
    }

    private static CarDto SampleCar(int id = 1) => new()
    {
        Id = id,
        Brand = "Toyota",
        Model = "Corolla",
        Vin = "1HGBH41JXMN109186",
        Year = 2020,
        Price = 18_500m,
        Mileage = 42_000,
        AddedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public async Task GetByIdAsync_WhenRepositoryReturnsNull_ThrowsEntityNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync((CarDto?)null);

        var act = () => _sut.GetByIdAsync(42);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetByIdAsync_WhenRepositoryReturnsCar_ReturnsSameCar()
    {
        var car = SampleCar();
        _repository.Setup(r => r.GetByIdAsync(car.Id, It.IsAny<CancellationToken>())).ReturnsAsync(car);

        var result = await _sut.GetByIdAsync(car.Id);

        result.Should().BeSameAs(car);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public async Task GetByIdAsync_BoundaryIds_DelegatesToRepository(int id)
    {
        var car = SampleCar(id);
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(car);

        var result = await _sut.GetByIdAsync(id);

        result.Id.Should().Be(id);
    }

    [Fact]
    public async Task GetAllAsync_DelegatesToRepository()
    {
        var cars = new List<CarDto> { SampleCar() };
        _repository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(cars);

        var result = await _sut.GetAllAsync();

        result.Should().BeEquivalentTo(cars);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsEmpty_ReturnsEmpty()
    {
        _repository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CarDto>());

        var result = await _sut.GetAllAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_StampsAddedAtAndForwardsToRepository()
    {
        var input = SampleCar(id: 0);
        input.AddedAt = default;

        var before = DateTime.UtcNow;
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<CarDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CarDto dto, CancellationToken _) => { dto.Id = 99; return dto; });

        var created = await _sut.CreateAsync(input);
        var after = DateTime.UtcNow;

        created.Id.Should().Be(99);
        created.AddedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task UpdateAsync_WhenMissing_ThrowsEntityNotFound()
    {
        var car = SampleCar();
        _repository.Setup(r => r.GetByIdAsync(car.Id, It.IsAny<CancellationToken>())).ReturnsAsync((CarDto?)null);

        var act = () => _sut.UpdateAsync(car);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_WhenFound_PreservesAddedAtAndCallsRepository()
    {
        var existing = SampleCar();
        var incoming = SampleCar();
        incoming.Brand = "Honda";
        incoming.AddedAt = DateTime.UtcNow;

        _repository.Setup(r => r.GetByIdAsync(existing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _repository.Setup(r => r.UpdateAsync(It.IsAny<CarDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _sut.UpdateAsync(incoming);

        result.AddedAt.Should().Be(existing.AddedAt);
        result.Brand.Should().Be("Honda");
        _repository.Verify(r => r.UpdateAsync(It.Is<CarDto>(d => d.Brand == "Honda" && d.AddedAt == existing.AddedAt), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenMissing_ThrowsEntityNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync((CarDto?)null);

        var act = () => _sut.DeleteAsync(5);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_CallsRepositoryDelete()
    {
        var car = SampleCar();
        _repository.Setup(r => r.GetByIdAsync(car.Id, It.IsAny<CancellationToken>())).ReturnsAsync(car);
        _repository.Setup(r => r.DeleteAsync(car.Id, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await _sut.DeleteAsync(car.Id);

        _repository.Verify(r => r.DeleteAsync(car.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_PublishesCreatedEvent()
    {
        var input = SampleCar(id: 0);
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<CarDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CarDto dto, CancellationToken _) => { dto.Id = 77; return dto; });

        await _sut.CreateAsync(input);

        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<DomainEvent>(e => e.EntityType == "car" && e.Operation == EventOperation.Created && e.EntityId == "77"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_PublishesUpdatedEvent()
    {
        var existing = SampleCar();
        var incoming = SampleCar();
        _repository.Setup(r => r.GetByIdAsync(existing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _repository.Setup(r => r.UpdateAsync(It.IsAny<CarDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await _sut.UpdateAsync(incoming);

        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<DomainEvent>(e => e.EntityType == "car" && e.Operation == EventOperation.Updated && e.EntityId == incoming.Id.ToString()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DoesNotPublishEvent()
    {
        var car = SampleCar();
        _repository.Setup(r => r.GetByIdAsync(car.Id, It.IsAny<CancellationToken>())).ReturnsAsync(car);
        _repository.Setup(r => r.DeleteAsync(car.Id, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await _sut.DeleteAsync(car.Id);

        _publisher.Verify(p => p.PublishAsync(It.IsAny<DomainEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
