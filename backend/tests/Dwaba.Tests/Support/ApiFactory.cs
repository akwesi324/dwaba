using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Dwaba.Tests.Support;

/// <summary>Runs the real API against a throwaway SQLite file database, seeded as in Development.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"dwaba-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "Sqlite",
            ["ConnectionStrings:Sqlite"] = $"Data Source={_dbPath}",
            ["Jwt:Key"] = "dwaba-integration-test-signing-key-32chars++",
            ["Otp:DevEchoCode"] = "true",
            ["Otp:RequestCooldownSeconds"] = "0"
        }));
    }

    public async Task<(HttpClient Client, JsonElement Auth)> SignInAsync(string phone, string role = "buyer")
    {
        var client = CreateClient();
        var req = await client.PostAsJsonAsync("/api/auth/request-otp", new { phone, role, acceptPrivacyPolicy = true });
        req.EnsureSuccessStatusCode();
        var code = (await req.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("devCode").GetString();
        var verify = await client.PostAsJsonAsync("/api/auth/verify-otp", new { phone, code });
        verify.EnsureSuccessStatusCode();
        var auth = await verify.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.GetProperty("token").GetString());
        return (client, auth);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { /* best effort */ }
    }
}
