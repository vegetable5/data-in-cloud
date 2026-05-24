using CarSalon.Messaging;
using CarSalon.Model.Customer;
using CarSalon.Model.Events;
using CarSalon.Model.Exceptions;
using CarSalon.Orchestrator.Customer;
using FluentAssertions;
using Moq;

namespace CarSalon.UnitTests.Customer;

public class CustomerOrchestratorTests
{
    private readonly Mock<ICustomerRepository> _repository = new(MockBehavior.Strict);
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly CustomerOrchestrator _sut;

    public CustomerOrchestratorTests()
    {
        _sut = new CustomerOrchestrator(_repository.Object, _publisher.Object);
    }

    private static CustomerDto SampleCustomer(Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        FullName = "Ivan Petrenko",
        Email = "ivan@example.com",
        PhoneNumber = "+380501112233",
        BirthDate = new DateTime(1995, 5, 17),
        RegisteredAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public async Task GetByIdAsync_WhenRepositoryReturnsNull_ThrowsEntityNotFound()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((CustomerDto?)null);

        var act = () => _sut.GetByIdAsync(id);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetByIdAsync_WhenRepositoryReturnsCustomer_ReturnsSameCustomer()
    {
        var customer = SampleCustomer();
        _repository.Setup(r => r.GetByIdAsync(customer.Id, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        var result = await _sut.GetByIdAsync(customer.Id);

        result.Should().BeSameAs(customer);
    }

    [Fact]
    public async Task GetAllAsync_DelegatesToRepository()
    {
        var customers = new List<CustomerDto> { SampleCustomer() };
        _repository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(customers);

        var result = await _sut.GetAllAsync();

        result.Should().BeEquivalentTo(customers);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsEmpty_ReturnsEmpty()
    {
        _repository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CustomerDto>());

        var result = await _sut.GetAllAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_StampsRegisteredAtAndForwardsToRepository()
    {
        var input = SampleCustomer();
        input.RegisteredAt = default;

        var before = DateTime.UtcNow;
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<CustomerDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerDto dto, CancellationToken _) => dto);

        var created = await _sut.CreateAsync(input);
        var after = DateTime.UtcNow;

        created.RegisteredAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task UpdateAsync_WhenMissing_ThrowsEntityNotFound()
    {
        var customer = SampleCustomer();
        _repository.Setup(r => r.GetByIdAsync(customer.Id, It.IsAny<CancellationToken>())).ReturnsAsync((CustomerDto?)null);

        var act = () => _sut.UpdateAsync(customer);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_WhenFound_PreservesRegisteredAtAndCallsRepository()
    {
        var existing = SampleCustomer();
        var incoming = SampleCustomer(existing.Id);
        incoming.FullName = "Petro Ivanenko";
        incoming.RegisteredAt = DateTime.UtcNow;

        _repository.Setup(r => r.GetByIdAsync(existing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _repository.Setup(r => r.UpdateAsync(It.IsAny<CustomerDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _sut.UpdateAsync(incoming);

        result.RegisteredAt.Should().Be(existing.RegisteredAt);
        result.FullName.Should().Be("Petro Ivanenko");
        _repository.Verify(
            r => r.UpdateAsync(
                It.Is<CustomerDto>(d => d.FullName == "Petro Ivanenko" && d.RegisteredAt == existing.RegisteredAt),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenMissing_ThrowsEntityNotFound()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((CustomerDto?)null);

        var act = () => _sut.DeleteAsync(id);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_CallsRepositoryDelete()
    {
        var customer = SampleCustomer();
        _repository.Setup(r => r.GetByIdAsync(customer.Id, It.IsAny<CancellationToken>())).ReturnsAsync(customer);
        _repository.Setup(r => r.DeleteAsync(customer.Id, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await _sut.DeleteAsync(customer.Id);

        _repository.Verify(r => r.DeleteAsync(customer.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_PublishesCreatedEvent()
    {
        var input = SampleCustomer();
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<CustomerDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerDto dto, CancellationToken _) => dto);

        await _sut.CreateAsync(input);

        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<DomainEvent>(e => e.EntityType == "customer" && e.Operation == EventOperation.Created && e.EntityId == input.Id.ToString()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_PublishesUpdatedEvent()
    {
        var existing = SampleCustomer();
        var incoming = SampleCustomer(existing.Id);
        _repository.Setup(r => r.GetByIdAsync(existing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _repository.Setup(r => r.UpdateAsync(It.IsAny<CustomerDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await _sut.UpdateAsync(incoming);

        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<DomainEvent>(e => e.EntityType == "customer" && e.Operation == EventOperation.Updated && e.EntityId == incoming.Id.ToString()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DoesNotPublishEvent()
    {
        var customer = SampleCustomer();
        _repository.Setup(r => r.GetByIdAsync(customer.Id, It.IsAny<CancellationToken>())).ReturnsAsync(customer);
        _repository.Setup(r => r.DeleteAsync(customer.Id, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await _sut.DeleteAsync(customer.Id);

        _publisher.Verify(p => p.PublishAsync(It.IsAny<DomainEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
