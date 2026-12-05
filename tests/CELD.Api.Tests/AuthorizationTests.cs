using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CELD.Api.Tests;

public sealed class AuthorizationTests
    : IClassFixture<CeldApiFactory>
{
    private readonly HttpClient _client;

    public AuthorizationTests(CeldApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> LoginAsync(
        string username,
        string passwordVariable,
        string expectedRole)
    {
        var password =
            Environment.GetEnvironmentVariable(passwordVariable);

        Assert.False(string.IsNullOrWhiteSpace(password));

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { username, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            expectedRole,
            body.GetProperty("role").GetString());

        var token = body.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return token!;
    }

    [Fact]
    public async Task Admin_CanAccessStudents()
    {
        await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD",
            "Staff");

        var response =
            await _client.GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotAccessStudents()
    {
        await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD",
            "Student");

        var response =
            await _client.GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Student_CanAccessEquipment()
    {
        await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD",
            "Student");

        var response =
            await _client.GetAsync("/api/equipment");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotAccessLending()
    {
        await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD",
            "Student");

        var response =
            await _client.GetAsync("/api/lending");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesSession()
    {
        await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD",
            "Staff");

        var logout =
            await _client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var response =
            await _client.GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotCreateReservation()
    {
        await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD",
            "Staff");

        var start = DateTime.UtcNow.AddDays(10);

        var response = await _client.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = Guid.Parse(
                    "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                studentNumber = "999000001",
                reservedFromUtc = start,
                reservedUntilUtc = start.AddHours(2)
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_CannotCreateReservation()
    {
        var start = DateTime.UtcNow.AddDays(10);

        var response = await _client.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = Guid.Parse(
                    "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                studentNumber = "999000001",
                reservedFromUtc = start,
                reservedUntilUtc = start.AddHours(2)
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_CannotCancelReservation()
    {
        var response = await _client.DeleteAsync(
            $"/api/reservations/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotCheckoutEquipment()
    {
        await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD",
            "Student");

        var response = await _client.PostAsJsonAsync(
            "/api/lending/checkout",
            new
            {
                reservationId = Guid.NewGuid(),
                equipmentItemId = Guid.Parse(
                    "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                studentNumber = "999000001"
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
