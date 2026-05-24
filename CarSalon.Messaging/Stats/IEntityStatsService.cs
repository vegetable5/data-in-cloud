using CarSalon.Model.Events;

namespace CarSalon.Messaging.Stats;

public interface IEntityStatsService
{
    void Record(string entityType, EventOperation operation);

    IReadOnlyDictionary<string, EntityStatsCounters> GetSnapshot();
}
