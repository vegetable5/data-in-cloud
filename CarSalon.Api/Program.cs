using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using CarSalon.Api.Car;
using CarSalon.Api.Customer;
using CarSalon.Api.Middleware;
using CarSalon.Api.Purchase;
using CarSalon.Dal;
using CarSalon.Dal.Car;
using CarSalon.Dal.Customer;
using CarSalon.Messaging;
using CarSalon.Messaging.ServiceBus;
using CarSalon.Messaging.Stats;
using CarSalon.Model.Car;
using CarSalon.Model.Customer;
using CarSalon.Model.Purchase;
using CarSalon.Orchestrator.Car;
using CarSalon.Orchestrator.Customer;
using CarSalon.Orchestrator.Purchase;
using CarSalon.Platform.BlobStorage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAutoMapper(typeof(CarMappingProfile), typeof(CustomerMappingProfile), typeof(PurchaseMappingProfile), typeof(DaoMappingProfile));

builder.Services.AddDbContext<SqlDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<CosmosDbContext>(options =>
    options.UseCosmos(
        builder.Configuration.GetConnectionString("CosmosConnection") ?? string.Empty,
        builder.Configuration["Cosmos:Database"] ?? "CarSalon",
        cosmos =>
        {
            if (builder.Environment.IsDevelopment())
            {
                cosmos.HttpClientFactory(() => new HttpClient(new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                }));
                cosmos.ConnectionMode(Microsoft.Azure.Cosmos.ConnectionMode.Gateway);
            }
        }));

builder.Services.AddScoped<ICarRepository, CarRepository>();
builder.Services.AddScoped<ICarOrchestrator, CarOrchestrator>();

builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerOrchestrator, CustomerOrchestrator>();

builder.Services.Configure<BlobOptions>(builder.Configuration.GetSection("BlobStorage"));
builder.Services.AddSingleton<BlobServiceClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<BlobOptions>>().Value;
    return new BlobServiceClient(options.ConnectionString);
});
builder.Services.AddScoped<IBlobStorage, BlobStorage>();
builder.Services.AddScoped<IPurchaseOrchestrator, PurchaseOrchestrator>();

builder.Services.Configure<ServiceBusOptions>(builder.Configuration.GetSection("ServiceBus"));
builder.Services.AddSingleton<ServiceBusClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<ServiceBusOptions>>().Value;
    return new ServiceBusClient(options.ConnectionString);
});
builder.Services.AddSingleton<IEventPublisher, ServiceBusEventPublisher>();
builder.Services.AddSingleton<IEntityStatsService, EntityStatsService>();

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<EventConsumerHostedService>();
}

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var sqlDb = scope.ServiceProvider.GetRequiredService<SqlDbContext>();
    if (sqlDb.Database.IsRelational())
    {
        sqlDb.Database.EnsureCreated(); // create schema on first run
    }
}

if (!app.Environment.IsEnvironment("Testing"))
{
    _ = Task.Run(async () =>
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var cosmos = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
            await cosmos.Database.EnsureCreatedAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Cosmos init failed");
        }
    });

    _ = Task.Run(async () =>
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var client = scope.ServiceProvider.GetRequiredService<BlobServiceClient>();
            var options = scope.ServiceProvider.GetRequiredService<IOptions<BlobOptions>>().Value;
            await client.GetBlobContainerClient(options.ContainerName).CreateIfNotExistsAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Blob container init failed");
        }
    });
}

app.Run();

public partial class Program { }
