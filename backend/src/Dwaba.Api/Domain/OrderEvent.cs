namespace Dwaba.Api.Domain;

/// <summary>A timeline entry for an order (status/payment transitions), for transparency and disputes.</summary>
public class OrderEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = default!;
    public Guid? ActorId { get; set; }
    public string Type { get; set; } = default!;   // e.g. "accepted", "payment_held", "delivered"
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
