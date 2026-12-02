namespace Dwaba.Api.Domain;

/// <summary>The logistics leg of an order: a driver moves produce from farmer to buyer.</summary>
public class Delivery
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = default!;

    public Guid? DriverId { get; set; }
    public User? Driver { get; set; }

    public DeliveryStatus Status { get; set; } = DeliveryStatus.Unassigned;

    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }
    public string? DropoffAddress { get; set; }
    public double? DropoffLatitude { get; set; }
    public double? DropoffLongitude { get; set; }

    /// <summary>Delivery fee in pesewas (flat for the pilot).</summary>
    public long FeeMinor { get; set; }

    public DateTimeOffset? AssignedAt { get; set; }
    public DateTimeOffset? PickedUpAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? ProofNote { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
