using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CarSalon.IntegrationTests.Stats;

public class StatsEndpointTests : IDisposable
{
    private readonly TestWebAppFactory _factory = new();
    private readonly HttpClient _client;

    public StatsEndpointTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static object CarPayload(string vin) => new
    {
        brand = "Toyota",
        model = "Corolla",
        vin,
        year = 2020,
        price = 18_500m,
        mileage = 42_000
    };

    private static object CustomerPayload(string email) => new
    {
        fullName = "Ivan Petrenko",
        email,
        phoneNumber = "+380501112233",
        birthDate = "1995-05-17"
    };

    [Fact]
    public async Task GetStats_OnFreshService_ReturnsEmpty()
    {
        var response = await _client.GetAsync("/api/v1/stats");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, EntityCounters>>();
        body.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task PostCar_IncrementsCarCreated()
    {
        var post = await _client.PostAsJsonAsync("/api/v1/cars", CarPayload("1HGBH41JXMN109186"));
        post.StatusCode.Should().Be(HttpStatusCode.Created);

        var stats = await GetStatsAsync();

        stats.Should().ContainKey("car");
        stats["car"].Created.Should().Be(1);
        stats["car"].Updated.Should().Be(0);
    }

    [Fact]
    public async Task PutCar_IncrementsCarUpdated()
    {
        var created = await _client.PostAsJsonAsync("/api/v1/cars", CarPayload("2HGBH41JXMN109187"));
        var carId = (await created.Content.ReadFromJsonAsync<CreatedCarShort>())!.Id;

        var put = await _client.PutAsJsonAsync($"/api/v1/cars/{carId}", CarPayload("2HGBH41JXMN109187"));
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        var stats = await GetStatsAsync();
        stats["car"].Created.Should().Be(1);
        stats["car"].Updated.Should().Be(1);
    }

    [Fact]
    public async Task PostCustomer_IncrementsCustomerCreated()
    {
        var post = await _client.PostAsJsonAsync("/api/v1/customers", CustomerPayload("ivan@example.com"));
        post.StatusCode.Should().Be(HttpStatusCode.Created);

        var stats = await GetStatsAsync();
        stats["customer"].Created.Should().Be(1);
    }

    [Fact]
    public async Task PostPurchase_IncrementsPurchaseCreated()
    {
        var carResp = await _client.PostAsJsonAsync("/api/v1/cars", CarPayload("3HGBH41JXMN109188"));
        var carId = (await carResp.Content.ReadFromJsonAsync<CreatedCarShort>())!.Id;

        var customerResp = await _client.PostAsJsonAsync("/api/v1/customers", CustomerPayload("petro@example.com"));
        var customerId = (await customerResp.Content.ReadFromJsonAsync<CreatedCustomerShort>())!.Id;

        var purchase = new
        {
            purchaseDate = "2025-06-01T00:00:00Z",
            price = 20_000m,
            notes = "cash"
        };
        var post = await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", purchase);
        post.StatusCode.Should().Be(HttpStatusCode.Created);

        var stats = await GetStatsAsync();
        stats["purchase"].Created.Should().Be(1);
    }

    [Fact]
    public async Task MultipleOperations_AggregateCounters()
    {
        await _client.PostAsJsonAsync("/api/v1/cars", CarPayload("4HGBH41JXMN109189"));
        await _client.PostAsJsonAsync("/api/v1/cars", CarPayload("5HGBH41JXMN109190"));
        await _client.PostAsJsonAsync("/api/v1/customers", CustomerPayload("a@example.com"));
        await _client.PostAsJsonAsync("/api/v1/customers", CustomerPayload("b@example.com"));
        await _client.PostAsJsonAsync("/api/v1/customers", CustomerPayload("c@example.com"));

        var stats = await GetStatsAsync();
        stats["car"].Created.Should().Be(2);
        stats["customer"].Created.Should().Be(3);
    }

    private async Task<Dictionary<string, EntityCounters>> GetStatsAsync()
    {
        var response = await _client.GetAsync("/api/v1/stats");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<Dictionary<string, EntityCounters>>())!;
    }

    private sealed record EntityCounters(long Created, long Updated);
    private sealed record CreatedCarShort(int Id);
    private sealed record CreatedCustomerShort(Guid Id);
}
