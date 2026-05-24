namespace CarSalon.Model.Events;

public class DomainEvent
{
    public string EntityType { get; set; } = string.Empty;
    public EventOperation Operation { get; set; }
    public string EntityId { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
}
