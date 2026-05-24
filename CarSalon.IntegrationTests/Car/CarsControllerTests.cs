using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CarSalon.IntegrationTests.Car;

public class CarsControllerTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public CarsControllerTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static object ValidCarPayload(string vin = "1HGBH41JXMN109186") => new
    {
        brand = "Toyota",
        model = "Corolla",
        vin,
        year = 2020,
        price = 18_500m,
        mileage = 42_000
    };

    private async Task<int> CreateCarAsync(string vin = "1HGBH41JXMN109186")
    {
        var response = await _client.PostAsJsonAsync("/api/v1/cars", ValidCarPayload(vin));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreatedCar>();
        return created!.Id;
    }

    [Fact]
    public async Task Post_ValidCar_Returns201AndLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/cars", ValidCarPayload());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var body = await response.Content.ReadFromJsonAsync<CreatedCar>();
        body!.Id.Should().BeGreaterThan(0);
        body.AddedAt.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Post_InvalidVin_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/cars", ValidCarPayload(vin: "INVALID"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_Existing_Returns200()
    {
        var id = await CreateCarAsync("2HGBH41JXMN109187");

        var response = await _client.GetAsync($"/api/v1/cars/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var car = await response.Content.ReadFromJsonAsync<CreatedCar>();
        car!.Id.Should().Be(id);
    }

    [Fact]
    public async Task GetById_Missing_Returns404()
    {
        var response = await _client.GetAsync("/api/v1/cars/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_ReturnsListIncludingCreated()
    {
        var id = await CreateCarAsync("3HGBH41JXMN109188");

        var response = await _client.GetAsync("/api/v1/cars");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cars = await response.Content.ReadFromJsonAsync<List<CreatedCar>>();
        cars!.Should().Contain(c => c.Id == id);
    }

    [Fact]
    public async Task Put_Existing_UpdatesFields()
    {
        var id = await CreateCarAsync("4HGBH41JXMN109189");

        var payload = new
        {
            brand = "Honda",
            model = "Civic",
            vin = "4HGBH41JXMN109189",
            year = 2022,
            price = 25_000m,
            mileage = 10_000
        };

        var response = await _client.PutAsJsonAsync($"/api/v1/cars/{id}", payload);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<CreatedCar>();
        updated!.Brand.Should().Be("Honda");
        updated.Model.Should().Be("Civic");
    }

    [Fact]
    public async Task Put_Missing_Returns404()
    {
        var payload = ValidCarPayload();

        var response = await _client.PutAsJsonAsync("/api/v1/cars/999999", payload);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Existing_Returns204()
    {
        var id = await CreateCarAsync("5HGBH41JXMN109190");

        var response = await _client.DeleteAsync($"/api/v1/cars/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getAfter = await _client.GetAsync($"/api/v1/cars/{id}");
        getAfter.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Missing_Returns404()
    {
        var response = await _client.DeleteAsync("/api/v1/cars/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private sealed record CreatedCar(int Id, string Brand, string Model, string Vin, int Year, decimal Price, int Mileage, DateTime AddedAt);
}
