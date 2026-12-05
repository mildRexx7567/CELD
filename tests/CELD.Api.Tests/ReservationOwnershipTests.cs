using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CELD.Api.Tests;

public sealed class ReservationOwnershipTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public ReservationOwnershipTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync(
        string username,
        string passwordVariable)
    {
        var client = _factory.CreateClient();

        var password =
            Environment.GetEnvironmentVariable(passwordVariable);

        Assert.False(string.IsNullOrWhiteSpace(password));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        var token = body.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    [Fact]
    public async Task Student_OnlySeesOwnReservations()
    {
        using var client = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response =
            await client.GetAsync("/api/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        foreach (var reservation in reservations.EnumerateArray())
        {
            Assert.Equal(
                "999000001",
                reservation.GetProperty("studentNumber").GetString());
        }
    }

    [Fact]
    public async Task Student_CannotBypassOwnershipUsingFilter()
    {
        using var client = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response = await client.GetAsync(
            "/api/reservations?studentNumber=999000002");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        foreach (var reservation in reservations.EnumerateArray())
        {
            Assert.Equal(
                "999000001",
                reservation.GetProperty("studentNumber").GetString());
        }
    }

    [Fact]
    public async Task Student_CannotAccessAnotherStudentsReservation()
    {
        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response = await admin.GetAsync(
            "/api/reservations?studentNumber=999000002");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        var reservation = reservations.EnumerateArray().First();

        Assert.Equal(
            "999000002",
            reservation.GetProperty("studentNumber").GetString());

        var reservationId =
            reservation.GetProperty("id").GetGuid();

        var adminResponse = await admin.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.OK,
            adminResponse.StatusCode);

        var studentResponse = await student.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            studentResponse.StatusCode);
    }

    [Fact]
    public async Task Student_CannotSpoofStudentNumberWhenCreatingReservation()
    {
        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        var start = DateTime.UtcNow.AddDays(120);

        var response = await student.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = Guid.Parse(
                    "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe"),
                studentNumber = "999000002",
                reservedFromUtc = start,
                reservedUntilUtc = start.AddHours(2)
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservation = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var reservationId =
            reservation.GetProperty("id").GetGuid();

        try
        {
            Assert.Equal(
                "999000001",
                reservation.GetProperty("studentNumber").GetString());

            var persisted = await admin.GetAsync(
                $"/api/reservations/{reservationId}");

            Assert.Equal(HttpStatusCode.OK, persisted.StatusCode);

            var saved = await persisted.Content
                .ReadFromJsonAsync<JsonElement>();

            Assert.Equal(
                "999000001",
                saved.GetProperty("studentNumber").GetString());
        }
        finally
        {
            var cancel = await student.DeleteAsync(
                $"/api/reservations/{reservationId}");

            Assert.Equal(
                HttpStatusCode.NoContent,
                cancel.StatusCode);
        }
    }

    [Fact]
    public async Task Student_CannotCancelAnotherStudentsReservation()
    {
        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response = await admin.GetAsync(
            "/api/reservations?studentNumber=999000002");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        var reservation = reservations.EnumerateArray().First();

        var reservationId =
            reservation.GetProperty("id").GetGuid();

        var cancel = await student.DeleteAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);

        var persisted = await admin.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.OK, persisted.StatusCode);

        var saved = await persisted.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            reservation.GetProperty("status").GetString(),
            saved.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Staff_CannotCancelReservation()
    {
        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        var response = await admin.DeleteAsync(
            $"/api/reservations/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }


    [Theory]
    [InlineData("student1", "CELD_TEST_STUDENT_PASSWORD", "999000001",
                "student2", "CELD_TEST_STUDENT2_PASSWORD", "999000002")]
    [InlineData("student2", "CELD_TEST_STUDENT2_PASSWORD", "999000002",
                "student1", "CELD_TEST_STUDENT_PASSWORD", "999000001")]
    public async Task Students_CannotAccessOrCancelEachOthersReservations(
        string username,
        string passwordVariable,
        string studentNumber,
        string otherUsername,
        string otherPasswordVariable,
        string otherStudentNumber)
    {
        using var student = await LoginAsync(
            username, passwordVariable);

        using var otherStudent = await LoginAsync(
            otherUsername, otherPasswordVariable);

        var ownResponse = await student.GetAsync(
            "/api/reservations");

        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);

        var ownReservations = await ownResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(ownReservations.EnumerateArray());

        Assert.All(ownReservations.EnumerateArray(), r =>
            Assert.Equal(
                studentNumber,
                r.GetProperty("studentNumber").GetString()));

        var otherResponse = await otherStudent.GetAsync(
            "/api/reservations");

        Assert.Equal(HttpStatusCode.OK, otherResponse.StatusCode);

        var otherReservations = await otherResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(otherReservations.EnumerateArray());

        Assert.All(otherReservations.EnumerateArray(), r =>
            Assert.Equal(
                otherStudentNumber,
                r.GetProperty("studentNumber").GetString()));

        var target = otherReservations.EnumerateArray()
            .First(r => r.GetProperty("status").GetString() == "Reserved");

        var reservationId = target.GetProperty("id").GetGuid();

        var filtered = await student.GetAsync(
            $"/api/reservations?studentNumber={otherStudentNumber}");

        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);

        var filteredReservations = await filtered.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(filteredReservations.EnumerateArray());

        Assert.All(filteredReservations.EnumerateArray(), r =>
            Assert.Equal(
                studentNumber,
                r.GetProperty("studentNumber").GetString()));

        var forbiddenRead = await student.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            forbiddenRead.StatusCode);

        var forbiddenCancel = await student.DeleteAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            forbiddenCancel.StatusCode);

        var ownerRead = await otherStudent.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.OK, ownerRead.StatusCode);

        var persisted = await ownerRead.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "Reserved",
            persisted.GetProperty("status").GetString());

        Assert.Equal(
            otherStudentNumber,
            persisted.GetProperty("studentNumber").GetString());
    }

}
