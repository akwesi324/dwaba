using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dwaba.Tests.Support;
using Xunit;

namespace Dwaba.Tests;

public class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public ApiIntegrationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_Ok()
    {
        var res = await _factory.CreateClient().GetAsync("/health");
        res.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Search_Returns_Seeded_Listings()
    {
        var res = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/listings");
        Assert.True(res.GetProperty("total").GetInt32() >= 1);
    }

    [Fact]
    public async Task Buyer_Cannot_Create_Listing()
    {
        var (buyer, _) = await _factory.SignInAsync("+233209000001", "buyer");
        var crops = await buyer.GetFromJsonAsync<JsonElement>("/api/crops");
        var regions = await buyer.GetFromJsonAsync<JsonElement>("/api/regions");
        var res = await buyer.PostAsJsonAsync("/api/listings", new
        {
            cropId = crops[0].GetProperty("id").GetString(),
            regionId = regions[0].GetProperty("id").GetString(),
            quantityAvailable = 10, pricePerUnitMinor = 5000, latitude = 6.69, longitude = -1.62
        });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Unverified_Farmer_Cannot_Create_Listing_Until_Approved()
    {
        var (farmer, auth) = await _factory.SignInAsync("+233209000010", "farmer");
        Assert.Equal("Unverified", auth.GetProperty("verificationStatus").GetString());
        var crops = await farmer.GetFromJsonAsync<JsonElement>("/api/crops");
        var regions = await farmer.GetFromJsonAsync<JsonElement>("/api/regions");
        object listingBody = new
        {
            cropId = crops[0].GetProperty("id").GetString(),
            regionId = regions[0].GetProperty("id").GetString(),
            quantityAvailable = 20, pricePerUnitMinor = 8000, latitude = 6.69, longitude = -1.62
        };

        var blocked = await farmer.PostAsJsonAsync("/api/listings", listingBody);
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);

        // Admin approves, then the farmer can post.
        var (admin, _) = await _factory.SignInAsync("+233200000000", "buyer");
        var farmerId = auth.GetProperty("userId").GetString();
        (await admin.PostAsync($"/api/admin/users/{farmerId}/approve", null)).EnsureSuccessStatusCode();

        var ok = await farmer.PostAsJsonAsync("/api/listings", listingBody);
        ok.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Full_Order_Lifecycle_Holds_Then_Releases_Escrow()
    {
        // Approved farmer with a listing.
        var (farmer, fAuth) = await _factory.SignInAsync("+233209000020", "farmer");
        var farmerId = fAuth.GetProperty("userId").GetString();
        var (admin, _) = await _factory.SignInAsync("+233200000000", "buyer");
        (await admin.PostAsync($"/api/admin/users/{farmerId}/approve", null)).EnsureSuccessStatusCode();

        var crops = await farmer.GetFromJsonAsync<JsonElement>("/api/crops");
        var regions = await farmer.GetFromJsonAsync<JsonElement>("/api/regions");
        var created = await farmer.PostAsJsonAsync("/api/listings", new
        {
            cropId = crops[0].GetProperty("id").GetString(),
            regionId = regions[0].GetProperty("id").GetString(),
            quantityAvailable = 10, pricePerUnitMinor = 10000, latitude = 6.69, longitude = -1.62
        });
        created.EnsureSuccessStatusCode();
        var listingId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        // Buyer places an order.
        var (buyer, _) = await _factory.SignInAsync("+233209000021", "buyer");
        var placed = await buyer.PostAsJsonAsync("/api/orders", new { listingId, quantity = 3, dropoffAddress = "Kejetia Market" });
        placed.EnsureSuccessStatusCode();
        var order = await placed.Content.ReadFromJsonAsync<JsonElement>();
        var orderId = order.GetProperty("id").GetString();
        Assert.Equal("Placed", order.GetProperty("status").GetString());
        Assert.Equal("Pending", order.GetProperty("paymentStatus").GetString());
        Assert.Equal(30000, order.GetProperty("totalAmountMinor").GetInt64());

        // Farmer accepts -> payment Held (escrow).
        var accepted = await farmer.PostAsync($"/api/orders/{orderId}/accept", null);
        accepted.EnsureSuccessStatusCode();
        Assert.Equal("Held", (await accepted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("paymentStatus").GetString());

        // Assign the seeded driver.
        var (driver, dAuth) = await _factory.SignInAsync("+233200000500", "buyer");
        var driverId = dAuth.GetProperty("userId").GetString();
        (await farmer.PostAsJsonAsync($"/api/orders/{orderId}/assign-driver", new { driverId, feeMinor = 2000 })).EnsureSuccessStatusCode();

        // Driver picks up and delivers.
        (await driver.PostAsync($"/api/orders/{orderId}/pickup", null)).EnsureSuccessStatusCode();
        var delivered = await driver.PostAsync($"/api/orders/{orderId}/deliver", null);
        delivered.EnsureSuccessStatusCode();
        Assert.Equal("Delivered", (await delivered.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        // Buyer confirms -> order Completed, payment Released.
        var confirmed = await buyer.PostAsync($"/api/orders/{orderId}/confirm", null);
        confirmed.EnsureSuccessStatusCode();
        var final = await confirmed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Completed", final.GetProperty("status").GetString());
        Assert.Equal("Released", final.GetProperty("paymentStatus").GetString());

        // Buyer can review once.
        (await buyer.PostAsJsonAsync($"/api/orders/{orderId}/review", new { rating = 5, comment = "Fresh!" })).EnsureSuccessStatusCode();
        var dup = await buyer.PostAsJsonAsync($"/api/orders/{orderId}/review", new { rating = 1 });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
    }

    [Fact]
    public async Task Order_Reserves_And_Restores_Stock_On_Reject()
    {
        var (farmer, fAuth) = await _factory.SignInAsync("+233209000030", "farmer");
        var (admin, _) = await _factory.SignInAsync("+233200000000", "buyer");
        (await admin.PostAsync($"/api/admin/users/{fAuth.GetProperty("userId").GetString()}/approve", null)).EnsureSuccessStatusCode();
        var crops = await farmer.GetFromJsonAsync<JsonElement>("/api/crops");
        var regions = await farmer.GetFromJsonAsync<JsonElement>("/api/regions");
        var listingId = (await (await farmer.PostAsJsonAsync("/api/listings", new
        {
            cropId = crops[0].GetProperty("id").GetString(), regionId = regions[0].GetProperty("id").GetString(),
            quantityAvailable = 5, pricePerUnitMinor = 10000, latitude = 6.69, longitude = -1.62
        })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var (buyer, _) = await _factory.SignInAsync("+233209000031", "buyer");
        var orderId = (await (await buyer.PostAsJsonAsync("/api/orders", new { listingId, quantity = 5 })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        // Listing is now sold out (0 left) -> not in search.
        var soldOut = await buyer.GetFromJsonAsync<JsonElement>($"/api/listings/{listingId}");
        Assert.Equal(0, soldOut.GetProperty("quantityAvailable").GetInt32());

        // Farmer rejects -> stock restored, payment refunded.
        var rejected = await farmer.PostAsJsonAsync($"/api/orders/{orderId}/reject", new { reason = "Sold elsewhere" });
        rejected.EnsureSuccessStatusCode();
        Assert.Equal("Refunded", (await rejected.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("paymentStatus").GetString());
        var restored = await buyer.GetFromJsonAsync<JsonElement>($"/api/listings/{listingId}");
        Assert.Equal(5, restored.GetProperty("quantityAvailable").GetInt32());
    }

    [Fact]
    public async Task Admin_Endpoints_Require_Admin()
    {
        var (buyer, _) = await _factory.SignInAsync("+233209000040", "buyer");
        Assert.Equal(HttpStatusCode.Forbidden, (await buyer.GetAsync("/api/admin/metrics")).StatusCode);

        var (admin, auth) = await _factory.SignInAsync("+233200000000", "buyer");
        Assert.Equal("Admin", auth.GetProperty("role").GetString());
        (await admin.GetAsync("/api/admin/metrics")).EnsureSuccessStatusCode();
    }
}
