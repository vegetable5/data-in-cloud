using System.Text.Json;
using CarSalon.Messaging.ServiceBus;
using CarSalon.Messaging.Stats;
using CarSalon.Model.Events;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CarSalon.UnitTests.Events;

public class EventMessageHandlerTests
{
    private readonly Mock<IEntityStatsService> _stats = new();

    [Fact]
    public void Handle_ValidJson_RecordsEvent()
    {
        var domainEvent = new DomainEvent
        {
            EntityType = "car",
            Operation = EventOperation.Created,
            EntityId = "1",
            OccurredAt = DateTime.UtcNow
        };
        var json = JsonSerializer.Serialize(domainEvent);

        EventMessageHandler.Handle(json, _stats.Object, NullLogger.Instance);

        _stats.Verify(s => s.Record("car", EventOperation.Created), Times.Once);
    }

    [Fact]
    public void Handle_UpdatedOperation_PassedThrough()
    {
        var json = JsonSerializer.Serialize(new DomainEvent
        {
            EntityType = "customer",
            Operation = EventOperation.Updated,
            EntityId = Guid.NewGuid().ToString(),
            OccurredAt = DateTime.UtcNow
        });

        EventMessageHandler.Handle(json, _stats.Object, NullLogger.Instance);

        _stats.Verify(s => s.Record("customer", EventOperation.Updated), Times.Once);
    }

    [Fact]
    public void Handle_MalformedJson_DoesNotThrow()
    {
        var act = () => EventMessageHandler.Handle("{not-json", _stats.Object, NullLogger.Instance);

        act.Should().NotThrow();
        _stats.Verify(s => s.Record(It.IsAny<string>(), It.IsAny<EventOperation>()), Times.Never);
    }

    [Fact]
    public void Handle_EmptyEntityType_IgnoresEvent()
    {
        var json = JsonSerializer.Serialize(new DomainEvent
        {
            EntityType = string.Empty,
            Operation = EventOperation.Created,
            EntityId = "1",
            OccurredAt = DateTime.UtcNow
        });

        EventMessageHandler.Handle(json, _stats.Object, NullLogger.Instance);

        _stats.Verify(s => s.Record(It.IsAny<string>(), It.IsAny<EventOperation>()), Times.Never);
    }

    [Fact]
    public void Handle_NullJson_IgnoresEvent()
    {
        EventMessageHandler.Handle("null", _stats.Object, NullLogger.Instance);

        _stats.Verify(s => s.Record(It.IsAny<string>(), It.IsAny<EventOperation>()), Times.Never);
    }
}
