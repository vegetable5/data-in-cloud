using System.Text.Json;
using CarSalon.Messaging;
using CarSalon.Model.Car;
using CarSalon.Model.Customer;
using CarSalon.Model.Events;
using CarSalon.Model.Exceptions;
using CarSalon.Model.Purchase;
using CarSalon.Orchestrator.Purchase;
using CarSalon.Platform.BlobStorage;
using FluentAssertions;
using Moq;

namespace CarSalon.UnitTests.Purchase;

public class PurchaseOrchestratorTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const int CarId = 7;
    private static readonly string BlobName = $"{CustomerId}/{CarId}.json";
    private static readonly string CompositeId = $"{CustomerId}/{CarId}";

    private readonly Mock<ICustomerOrchestrator> _customerOrchestrator = new(MockBehavior.Strict);
    private readonly Mock<ICarOrchestrator> _carOrchestrator = new(MockBehavior.Strict);
    private readonly Mock<IBlobStorage> _blobStorage = new(MockBehavior.Strict);
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly PurchaseOrchestrator _sut;

    public PurchaseOrchestratorTests()
    {
        _sut = new PurchaseOrchestrator(_customerOrchestrator.Object, _carOrchestrator.Object, _blobStorage.Object, _publisher.Object);
    }

    private static PurchaseDto SamplePurchase(DateTime? createdAt = null) => new()
    {
        CustomerId = CustomerId,
        CarId = CarId,
        PurchaseDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc),
        Price = 25_000m,
        Notes = "loan",
        CreatedAt = createdAt ?? default
    };

    private void SetupCustomerExists() =>
        _customerOrchestrator
            .Setup(o => o.GetByIdAsync(CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerDto { Id = CustomerId });

    private void SetupCarExists() =>
        _carOrchestrator
            .Setup(o => o.GetByIdAsync(CarId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CarDto { Id = CarId });

    [Fact]
    public async Task CreateAsync_HappyPath_StampsCreatedAtAndUploads()
    {
        SetupCustomerExists();
        SetupCarExists();
        _blobStorage.Setup(b => b.ExistsAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        string? captured = null;
        _blobStorage
            .Setup(b => b.UploadJsonAsync(BlobName, It.IsAny<string>(), false, It.IsAny<CancellationToken>()))
            .Callback<string, string, bool, CancellationToken>((_, json, _, _) => captured = json)
            .Returns(Task.CompletedTask);

        var before = DateTime.UtcNow;
        var result = await _sut.CreateAsync(SamplePurchase());
        var after = DateTime.UtcNow;

        result.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        captured.Should().NotBeNullOrEmpty();
        _blobStorage.Verify(b => b.UploadJsonAsync(BlobName, It.IsAny<string>(), false, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenCustomerMissing_ThrowsEntityNotFound()
    {
        _customerOrchestrator
            .Setup(o => o.GetByIdAsync(CustomerId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntityNotFoundException("Customer", CustomerId));

        var act = () => _sut.CreateAsync(SamplePurchase());

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_WhenCarMissing_ThrowsEntityNotFound()
    {
        SetupCustomerExists();
        _carOrchestrator
            .Setup(o => o.GetByIdAsync(CarId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntityNotFoundException("Car", CarId));

        var act = () => _sut.CreateAsync(SamplePurchase());

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_WhenBlobAlreadyExists_ThrowsConflict()
    {
        SetupCustomerExists();
        SetupCarExists();
        _blobStorage.Setup(b => b.ExistsAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => _sut.CreateAsync(SamplePurchase());

        await act.Should().ThrowAsync<ConflictException>();
        _blobStorage.Verify(b => b.UploadJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_HappyPath_PreservesCreatedAt()
    {
        SetupCustomerExists();
        SetupCarExists();
        var existing = SamplePurchase(createdAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        existing.Price = 10_000m;
        var existingJson = JsonSerializer.Serialize(existing);
        _blobStorage.Setup(b => b.DownloadJsonAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(existingJson);
        _blobStorage
            .Setup(b => b.UploadJsonAsync(BlobName, It.IsAny<string>(), true, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var incoming = SamplePurchase(createdAt: DateTime.UtcNow);
        incoming.Price = 30_000m;
        incoming.Notes = "updated";

        var result = await _sut.UpdateAsync(incoming);

        result.CreatedAt.Should().Be(existing.CreatedAt);
        result.Price.Should().Be(30_000m);
        result.Notes.Should().Be("updated");
        _blobStorage.Verify(b => b.UploadJsonAsync(BlobName, It.IsAny<string>(), true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenBlobMissing_ThrowsEntityNotFound()
    {
        SetupCustomerExists();
        SetupCarExists();
        _blobStorage.Setup(b => b.DownloadJsonAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);

        var act = () => _sut.UpdateAsync(SamplePurchase());

        await act.Should().ThrowAsync<EntityNotFoundException>();
        _blobStorage.Verify(b => b.UploadJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_HappyPath_CallsBlobDelete()
    {
        _blobStorage.Setup(b => b.DeleteIfExistsAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await _sut.DeleteAsync(CustomerId, CarId);

        _blobStorage.Verify(b => b.DeleteIfExistsAsync(BlobName, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenBlobMissing_ThrowsEntityNotFound()
    {
        _blobStorage.Setup(b => b.DeleteIfExistsAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var act = () => _sut.DeleteAsync(CustomerId, CarId);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetAsync_HappyPath_ReturnsDeserialized()
    {
        var stored = SamplePurchase(createdAt: new DateTime(2024, 2, 2, 0, 0, 0, DateTimeKind.Utc));
        var json = JsonSerializer.Serialize(stored);
        _blobStorage.Setup(b => b.DownloadJsonAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(json);

        var result = await _sut.GetAsync(CustomerId, CarId);

        result.CustomerId.Should().Be(CustomerId);
        result.CarId.Should().Be(CarId);
        result.Price.Should().Be(stored.Price);
        result.CreatedAt.Should().Be(stored.CreatedAt);
    }

    [Fact]
    public async Task GetAsync_WhenBlobMissing_ThrowsEntityNotFound()
    {
        _blobStorage.Setup(b => b.DownloadJsonAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);

        var act = () => _sut.GetAsync(CustomerId, CarId);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetByCustomerAsync_WhenCustomerMissing_ThrowsEntityNotFound()
    {
        _customerOrchestrator
            .Setup(o => o.GetByIdAsync(CustomerId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntityNotFoundException("Customer", CustomerId));

        var act = () => _sut.GetByCustomerAsync(CustomerId);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_PublishesCreatedEvent()
    {
        SetupCustomerExists();
        SetupCarExists();
        _blobStorage.Setup(b => b.ExistsAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _blobStorage
            .Setup(b => b.UploadJsonAsync(BlobName, It.IsAny<string>(), false, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _sut.CreateAsync(SamplePurchase());

        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<DomainEvent>(e => e.EntityType == "purchase" && e.Operation == EventOperation.Created && e.EntityId == CompositeId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_PublishesUpdatedEvent()
    {
        SetupCustomerExists();
        SetupCarExists();
        var existingJson = JsonSerializer.Serialize(SamplePurchase(createdAt: DateTime.UtcNow));
        _blobStorage.Setup(b => b.DownloadJsonAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(existingJson);
        _blobStorage
            .Setup(b => b.UploadJsonAsync(BlobName, It.IsAny<string>(), true, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _sut.UpdateAsync(SamplePurchase());

        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<DomainEvent>(e => e.EntityType == "purchase" && e.Operation == EventOperation.Updated && e.EntityId == CompositeId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DoesNotPublishEvent()
    {
        _blobStorage.Setup(b => b.DeleteIfExistsAsync(BlobName, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await _sut.DeleteAsync(CustomerId, CarId);

        _publisher.Verify(p => p.PublishAsync(It.IsAny<DomainEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task GetByCustomerAsync_HappyPath_ReturnsList(int count)
    {
        SetupCustomerExists();
        var prefix = $"{CustomerId}/";
        var names = Enumerable.Range(1, count).Select(i => $"{prefix}{i}.json").ToList();
        _blobStorage
            .Setup(b => b.ListByPrefixAsync(prefix, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<string>)names);
        foreach (var (name, i) in names.Select((n, i) => (n, i + 1)))
        {
            var dto = SamplePurchase();
            dto.CarId = i;
            var json = JsonSerializer.Serialize(dto);
            _blobStorage.Setup(b => b.DownloadJsonAsync(name, It.IsAny<CancellationToken>())).ReturnsAsync(json);
        }

        var result = await _sut.GetByCustomerAsync(CustomerId);

        result.Should().HaveCount(count);
        result.Select(r => r.CarId).Should().BeEquivalentTo(Enumerable.Range(1, count));
    }
}
