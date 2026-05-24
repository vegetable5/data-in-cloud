using Azure.Messaging.ServiceBus;
using CarSalon.Messaging.Stats;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CarSalon.Messaging.ServiceBus;

public class EventConsumerHostedService : BackgroundService
{
    private readonly ServiceBusClient _client;
    private readonly IEntityStatsService _stats;
    private readonly ILogger<EventConsumerHostedService> _logger;
    private readonly ServiceBusOptions _options;
    private ServiceBusProcessor? _processor;

    public EventConsumerHostedService(
        ServiceBusClient client,
        IOptions<ServiceBusOptions> options,
        IEntityStatsService stats,
        ILogger<EventConsumerHostedService> logger)
    {
        _client = client;
        _stats = stats;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = _client.CreateProcessor(_options.TopicName, _options.SubscriptionName);
        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync += HandleErrorAsync;

        await _processor.StartProcessingAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (TaskCanceledException)
        {
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }
        await base.StopAsync(cancellationToken);
    }

    private Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        var body = args.Message.Body.ToString();
        EventMessageHandler.Handle(body, _stats, _logger);
        return args.CompleteMessageAsync(args.Message);
    }

    private Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus processor error in {Source}", args.ErrorSource);
        return Task.CompletedTask;
    }
}
