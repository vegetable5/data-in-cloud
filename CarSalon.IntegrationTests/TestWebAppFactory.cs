using CarSalon.Dal;
using CarSalon.IntegrationTests.Customer;
using CarSalon.IntegrationTests.Events;
using CarSalon.IntegrationTests.Purchase;
using CarSalon.Messaging;
using CarSalon.Model.Customer;
using CarSalon.Platform.BlobStorage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarSalon.IntegrationTests;

public class TestWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var sqlDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<SqlDbContext>));
            if (sqlDescriptor is not null)
            {
                services.Remove(sqlDescriptor);
            }

            services.AddDbContext<SqlDbContext>(options => options.UseInMemoryDatabase(_dbName));

            var cosmosDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<CosmosDbContext>));
            if (cosmosDescriptor is not null)
            {
                services.Remove(cosmosDescriptor);
            }

            var cosmosContext = services.SingleOrDefault(d => d.ServiceType == typeof(CosmosDbContext));
            if (cosmosContext is not null)
            {
                services.Remove(cosmosContext);
            }

            var customerRepoDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(ICustomerRepository));
            if (customerRepoDescriptor is not null)
            {
                services.Remove(customerRepoDescriptor);
            }

            services.AddSingleton<ICustomerRepository, InMemoryCustomerRepository>();

            var blobStorageDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IBlobStorage));
            if (blobStorageDescriptor is not null)
            {
                services.Remove(blobStorageDescriptor);
            }

            services.AddSingleton<IBlobStorage, InMemoryBlobStorage>();

            var publisherDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IEventPublisher));
            if (publisherDescriptor is not null)
            {
                services.Remove(publisherDescriptor);
            }

            services.AddSingleton<IEventPublisher, InMemoryEventBus>();
        });
    }
}
