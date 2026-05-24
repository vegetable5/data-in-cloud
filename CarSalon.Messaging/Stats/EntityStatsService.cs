using CarSalon.Model.Events;

namespace CarSalon.Messaging.Stats;

public class EntityStatsService : IEntityStatsService
{
    private readonly Dictionary<string, EntityStatsCounters> _counters = new();
    private readonly object _lock = new();

    public void Record(string entityType, EventOperation operation)
    {
        lock (_lock)
        {
            if (!_counters.TryGetValue(entityType, out var counters))
            {
                counters = new EntityStatsCounters();
                _counters[entityType] = counters;
            }

            if (operation == EventOperation.Created)
            {
                counters.Created++;
            }
            else
            {
                counters.Updated++;
            }
        }
    }

    public IReadOnlyDictionary<string, EntityStatsCounters> GetSnapshot()
    {
        lock (_lock)
        {
            var copy = new Dictionary<string, EntityStatsCounters>();
            foreach (var kvp in _counters)
            {
                copy[kvp.Key] = new EntityStatsCounters
                {
                    Created = kvp.Value.Created,
                    Updated = kvp.Value.Updated
                };
            }
            return copy;
        }
    }
}
