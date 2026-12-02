namespace Dwaba.Api.Domain;

/// <summary>A one-time sign-in code. The code is stored only as a BCrypt hash, expires after a TTL,
/// is single-use, and is capped per attempt and per request rate.</summary>
public class OtpChallenge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Phone { get; set; } = default!;
    public string CodeHash { get; set; } = default!;
    public UserRole IntendedRole { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
