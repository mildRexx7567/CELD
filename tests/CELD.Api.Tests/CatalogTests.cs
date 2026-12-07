using System.Net;
using System.Text.Json;
using System.Net.Http.Json;

namespace CELD.Api.Tests;

public sealed class CatalogTests
    : IClassFixture<CeldApiFactory>
{
    private readonly HttpClient _client;

    private const string LaptopCategory =
        "11111111-1111-1111-1111-111111111111";

    private const string CameraCategory =
        "22222222-2222-2222-2222-222222222222";

    private const string DellId =
        "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

    public CatalogTests(CeldApiFactory factory)
    {
        _client = TestHttpClient.Create(factory);
    }

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content
            .ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Catalog_WithoutToken_Returns200()
    {
        var items = await GetJsonAsync("/api/equipment");

        Assert.Equal(JsonValueKind.Array, items.ValueKind);
        Assert.True(items.GetArrayLength() >= 6);
    }

    [Fact]
    public async Task EquipmentDetails_WithoutToken_Returns200()
    {
        var item = await GetJsonAsync(
            $"/api/equipment/{DellId}");

        Assert.Equal(
            "Dell Latitude 7450",
            item.GetProperty("name").GetString());

        Assert.Equal(
            "LT-001",
            item.GetProperty("assetTag").GetString());

        Assert.Equal(
            LaptopCategory,
            item.GetProperty("categoryId").GetString());
    }

    [Fact]
    public async Task Availability_WithoutToken_Returns200()
    {
        var items = await GetJsonAsync(
            "/api/equipment/availability");

        Assert.True(items.GetArrayLength() >= 6);

        Assert.All(items.EnumerateArray(), item =>
        {
            Assert.NotEqual(
                Guid.Empty,
                item.GetProperty("equipmentItemId").GetGuid());

            Assert.True(
                item.GetProperty("isAvailable").ValueKind
                    is JsonValueKind.True or JsonValueKind.False);
        });
    }

    [Fact]
    public async Task Search_IsCaseInsensitive()
    {
        var upper = await GetJsonAsync(
            "/api/equipment?name=DELL");

        var lower = await GetJsonAsync(
            "/api/equipment?name=dell");

        Assert.True(upper.GetArrayLength() > 0);

        var upperIds = upper.EnumerateArray()
            .Select(x => x.GetProperty("id").GetGuid())
            .OrderBy(x => x)
            .ToArray();

        var lowerIds = lower.EnumerateArray()
            .Select(x => x.GetProperty("id").GetGuid())
            .OrderBy(x => x)
            .ToArray();

        Assert.Equal(upperIds, lowerIds);

        Assert.All(upper.EnumerateArray(), item =>
            Assert.Contains(
                "dell",
                item.GetProperty("name").GetString()!,
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Filter_ByCategory_ReturnsMatchingItems()
    {
        var items = await GetJsonAsync(
            $"/api/equipment?categoryId={CameraCategory}");

        Assert.True(items.GetArrayLength() > 0);

        Assert.All(items.EnumerateArray(), item =>
            Assert.Equal(
                CameraCategory,
                item.GetProperty("categoryId").GetString()));
    }

    [Fact]
    public async Task Search_AndCategory_CanBeCombined()
    {
        var items = await GetJsonAsync(
            $"/api/equipment?name=dell&categoryId={LaptopCategory}");

        Assert.True(items.GetArrayLength() > 0);

        Assert.All(items.EnumerateArray(), item =>
        {
            Assert.Equal(
                LaptopCategory,
                item.GetProperty("categoryId").GetString());

            Assert.Contains(
                "dell",
                item.GetProperty("name").GetString()!,
                StringComparison.OrdinalIgnoreCase);
        });

        var incompatible = await GetJsonAsync(
            $"/api/equipment?name=dell&categoryId={CameraCategory}");

        Assert.Equal(0, incompatible.GetArrayLength());
    }

    [Fact]
    public async Task Search_WithoutMatches_ReturnsEmptyArray()
    {
        var items = await GetJsonAsync(
            $"/api/equipment?name={Guid.NewGuid()}");

        Assert.Equal(0, items.GetArrayLength());
    }

    [Fact]
    public async Task Equipment_NotFound_Returns404()
    {
        var response = await _client.GetAsync(
            $"/api/equipment/{Guid.NewGuid()}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Equipment_ContainsDescription()
    {
        var item = await GetJsonAsync(
            $"/api/equipment/{DellId}");

        Assert.Equal(
            "Laptop for academic work and productivity.",
            item.GetProperty("description").GetString());
    }

    [Fact]
    public async Task EquipmentHistory_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync(
            $"/api/equipment/{DellId}/history");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateEquipment_WithoutToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/equipment",
            new
            {
                assetTag = "TEST-UNAUTHORIZED",
                name = "Unauthorized equipment",
                categoryId = LaptopCategory
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}
