using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CarSalon.IntegrationTests.Customer;

public class CustomersControllerTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public CustomersControllerTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static object ValidCustomerPayload(string email = "ivan@example.com", string phone = "+380501112233") => new
    {
        fullName = "Ivan Petrenko",
        email,
        phoneNumber = phone,
        birthDate = new DateTime(1995, 5, 17)
    };

    private async Task<Guid> CreateCustomerAsync(string email = "ivan@example.com")
    {
        var response = await _client.PostAsJsonAsync("/api/v1/customers", ValidCustomerPayload(email));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreatedCustomer>();
        return created!.Id;
    }

    [Fact]
    public async Task Post_ValidCustomer_Returns201AndLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/customers", ValidCustomerPayload());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var body = await response.Content.ReadFromJsonAsync<CreatedCustomer>();
        body!.Id.Should().NotBe(Guid.Empty);
        body.RegisteredAt.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Post_InvalidEmail_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/customers", ValidCustomerPayload(email: "not-an-email"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_Existing_Returns200()
    {
        var id = await CreateCustomerAsync("anna@example.com");

        var response = await _client.GetAsync($"/api/v1/customers/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var customer = await response.Content.ReadFromJsonAsync<CreatedCustomer>();
        customer!.Id.Should().Be(id);
    }

    [Fact]
    public async Task GetById_Missing_Returns404()
    {
        var response = await _client.GetAsync($"/api/v1/customers/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_ReturnsListIncludingCreated()
    {
        var id = await CreateCustomerAsync("olha@example.com");

        var response = await _client.GetAsync("/api/v1/customers");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var customers = await response.Content.ReadFromJsonAsync<List<CreatedCustomer>>();
        customers!.Should().Contain(c => c.Id == id);
    }

    [Fact]
    public async Task Put_Existing_UpdatesFields()
    {
        var id = await CreateCustomerAsync("dmytro@example.com");

        var payload = new
        {
            fullName = "Dmytro Shevchenko",
            email = "dmytro.new@example.com",
            phoneNumber = "+380677778899",
            birthDate = new DateTime(1990, 3, 12)
        };

        var response = await _client.PutAsJsonAsync($"/api/v1/customers/{id}", payload);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<CreatedCustomer>();
        updated!.FullName.Should().Be("Dmytro Shevchenko");
        updated.Email.Should().Be("dmytro.new@example.com");
    }

    [Fact]
    public async Task Put_Missing_Returns404()
    {
        var response = await _client.PutAsJsonAsync($"/api/v1/customers/{Guid.NewGuid()}", ValidCustomerPayload());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Existing_Returns204()
    {
        var id = await CreateCustomerAsync("mykola@example.com");

        var response = await _client.DeleteAsync($"/api/v1/customers/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getAfter = await _client.GetAsync($"/api/v1/customers/{id}");
        getAfter.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Missing_Returns404()
    {
        var response = await _client.DeleteAsync($"/api/v1/customers/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private sealed record CreatedCustomer(Guid Id, string FullName, string Email, string PhoneNumber, DateTime BirthDate, DateTime RegisteredAt);
}
