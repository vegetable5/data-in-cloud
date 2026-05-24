using System.Text.Json;
using Azure.Messaging.ServiceBus;
using CarSalon.Model.Events;
using Microsoft.Extensions.Options;

namespace CarSalon.Messaging.ServiceBus;

public class ServiceBusEventPublisher : IEventPublisher
{
    private readonly ServiceBusSender _sender;

    public ServiceBusEventPublisher(ServiceBusClient client, IOptions<ServiceBusOptions> options)
    {
        _sender = client.CreateSender(options.Value.TopicName);
    }

    public async Task PublishAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(domainEvent);
        var message = new ServiceBusMessage(json);
        await _sender.SendMessageAsync(message, cancellationToken);
    }
}
