using Dwaba.Api.Data;
using Dwaba.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Dwaba.Tests.Support;

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    public void Advance(TimeSpan by) => UtcNow += by;
}

public sealed class CapturingOtpSender : IOtpSender
{
    public string? LastCode { get; private set; }
    public Task SendAsync(string phone, string code, CancellationToken ct = default) { LastCode = code; return Task.CompletedTask; }
}

public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _conn;
    public AppDbContext Context { get; }

    public TestDb()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();
        Context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options);
        Context.Database.EnsureCreated();
    }

    public void Dispose() { Context.Dispose(); _conn.Dispose(); }
}
