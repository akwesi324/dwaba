namespace Dwaba.Api.Domain;

/// <summary>Admin moderation actions, logged with who did it and when.</summary>
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AdminId { get; set; }
    public string Action { get; set; } = default!;
    public string TargetType { get; set; } = default!;
    public Guid TargetId { get; set; }
    public string? Details { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
