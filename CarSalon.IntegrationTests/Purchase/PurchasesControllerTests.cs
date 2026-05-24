using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CarSalon.IntegrationTests.Purchase;

public class PurchasesControllerTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public PurchasesControllerTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static int _carCounter;

    private async Task<int> CreateCarAsync()
    {
        var payload = new
        {
            brand = "Toyota",
            model = "Corolla",
            vin = Interlocked.Increment(ref _carCounter).ToString("D17"),
            year = 2020,
            price = 18_500m,
            mileage = 42_000
        };
        var response = await _client.PostAsJsonAsync("/api/v1/cars", payload);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreatedCar>();
        return created!.Id;
    }

    private async Task<Guid> CreateCustomerAsync()
    {
        var payload = new
        {
            fullName = "Test Person",
            email = $"user-{Guid.NewGuid():N}@example.com",
            phoneNumber = "+380501112233",
            birthDate = new DateTime(1995, 5, 17)
        };
        var response = await _client.PostAsJsonAsync("/api/v1/customers", payload);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreatedCustomer>();
        return created!.Id;
    }

    private static object ValidPurchasePayload(decimal price = 25_000m, string? notes = "loan") => new
    {
        purchaseDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc),
        price,
        notes
    };

    private async Task<(Guid customerId, int carId)> CreatePurchasePairAsync()
    {
        var customerId = await CreateCustomerAsync();
        var carId = await CreateCarAsync();
        return (customerId, carId);
    }

    [Fact]
    public async Task Post_Valid_Returns201AndLocation()
    {
        var (customerId, carId) = await CreatePurchasePairAsync();

        var response = await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", ValidPurchasePayload());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        var body = await response.Content.ReadFromJsonAsync<CreatedPurchase>();
        body!.CustomerId.Should().Be(customerId);
        body.CarId.Should().Be(carId);
        body.CreatedAt.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Post_NegativePrice_Returns400()
    {
        var (customerId, carId) = await CreatePurchasePairAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/v1/purchases/{customerId}/cars/{carId}",
            ValidPurchasePayload(price: -1m));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_MissingCustomer_Returns404()
    {
        var carId = await CreateCarAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/v1/purchases/{Guid.NewGuid()}/cars/{carId}",
            ValidPurchasePayload());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Post_MissingCar_Returns404()
    {
        var customerId = await CreateCustomerAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/v1/purchases/{customerId}/cars/999999",
            ValidPurchasePayload());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Post_Duplicate_Returns409()
    {
        var (customerId, carId) = await CreatePurchasePairAsync();
        await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", ValidPurchasePayload());

        var response = await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", ValidPurchasePayload());

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Get_Existing_Returns200()
    {
        var (customerId, carId) = await CreatePurchasePairAsync();
        await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", ValidPurchasePayload());

        var response = await _client.GetAsync($"/api/v1/purchases/{customerId}/cars/{carId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<CreatedPurchase>();
        body!.CustomerId.Should().Be(customerId);
        body.CarId.Should().Be(carId);
        body.Price.Should().Be(25_000m);
    }

    [Fact]
    public async Task Get_Missing_Returns404()
    {
        var customerId = await CreateCustomerAsync();
        var carId = await CreateCarAsync();

        var response = await _client.GetAsync($"/api/v1/purchases/{customerId}/cars/{carId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetByCustomer_NoneCreated_Returns200WithEmpty()
    {
        var customerId = await CreateCustomerAsync();

        var response = await _client.GetAsync($"/api/v1/purchases/{customerId}/cars");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<CreatedPurchase>>();
        body!.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByCustomer_WithItems_ReturnsAllForThatCustomer()
    {
        var customerId = await CreateCustomerAsync();
        var carA = await CreateCarAsync();
        var carB = await CreateCarAsync();
        var otherCustomerId = await CreateCustomerAsync();
        var carC = await CreateCarAsync();

        await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carA}", ValidPurchasePayload(price: 10_000m));
        await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carB}", ValidPurchasePayload(price: 20_000m));
        await _client.PostAsJsonAsync($"/api/v1/purchases/{otherCustomerId}/cars/{carC}", ValidPurchasePayload(price: 30_000m));

        var response = await _client.GetAsync($"/api/v1/purchases/{customerId}/cars");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<CreatedPurchase>>();
        body!.Should().HaveCount(2);
        body!.Select(p => p.CarId).Should().BeEquivalentTo(new[] { carA, carB });
    }

    [Fact]
    public async Task GetByCustomer_MissingCustomer_Returns404()
    {
        var response = await _client.GetAsync($"/api/v1/purchases/{Guid.NewGuid()}/cars");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Put_Existing_UpdatesFieldsAndPreservesCreatedAt()
    {
        var (customerId, carId) = await CreatePurchasePairAsync();
        var postResponse = await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", ValidPurchasePayload(price: 10_000m));
        var created = await postResponse.Content.ReadFromJsonAsync<CreatedPurchase>();

        var putPayload = new
        {
            purchaseDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            price = 30_000m,
            notes = "updated"
        };
        var putResponse = await _client.PutAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", putPayload);

        putResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await putResponse.Content.ReadFromJsonAsync<CreatedPurchase>();
        updated!.Price.Should().Be(30_000m);
        updated.Notes.Should().Be("updated");
        updated.CreatedAt.Should().Be(created!.CreatedAt);
    }

    [Fact]
    public async Task Put_Missing_Returns404()
    {
        var customerId = await CreateCustomerAsync();
        var carId = await CreateCarAsync();

        var response = await _client.PutAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", ValidPurchasePayload());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Existing_Returns204()
    {
        var (customerId, carId) = await CreatePurchasePairAsync();
        await _client.PostAsJsonAsync($"/api/v1/purchases/{customerId}/cars/{carId}", ValidPurchasePayload());

        var response = await _client.DeleteAsync($"/api/v1/purchases/{customerId}/cars/{carId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getAfter = await _client.GetAsync($"/api/v1/purchases/{customerId}/cars/{carId}");
        getAfter.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Missing_Returns404()
    {
        var customerId = await CreateCustomerAsync();
        var carId = await CreateCarAsync();

        var response = await _client.DeleteAsync($"/api/v1/purchases/{customerId}/cars/{carId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private sealed record CreatedCar(int Id);
    private sealed record CreatedCustomer(Guid Id);
    private sealed record CreatedPurchase(Guid CustomerId, int CarId, DateTime PurchaseDate, decimal Price, string? Notes, DateTime CreatedAt);
}
