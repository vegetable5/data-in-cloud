using System.Text.Json;
using CarSalon.Messaging.Stats;
using CarSalon.Model.Events;
using Microsoft.Extensions.Logging;

namespace CarSalon.Messaging.ServiceBus;

public static class EventMessageHandler
{
    public static void Handle(string body, IEntityStatsService stats, ILogger logger)
    {
        try
        {
            var domainEvent = JsonSerializer.Deserialize<DomainEvent>(body);
            if (domainEvent is null || string.IsNullOrEmpty(domainEvent.EntityType))
            {
                logger.LogWarning("Received empty or invalid event payload");
                return;
            }

            stats.Record(domainEvent.EntityType, domainEvent.Operation);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize event payload");
        }
    }
}
