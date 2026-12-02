namespace Dwaba.Api.Domain;

/// <summary>A rating left after a completed order (buyer rates farmer, or either rates the driver).</summary>
public class Review
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Guid RaterId { get; set; }
    public Guid RateeId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
