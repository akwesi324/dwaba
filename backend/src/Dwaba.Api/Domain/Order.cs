namespace Dwaba.Api.Domain;

/// <summary>
/// A buyer's purchase of part of a listing. The order and its escrow payment move through explicit
/// states so money is only released to the farmer after delivery is confirmed (reducing payment risk).
/// </summary>
public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BuyerId { get; set; }
    public User Buyer { get; set; } = default!;

    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = default!;

    /// <summary>Denormalised for fast "orders for this farmer" queries.</summary>
    public Guid FarmerId { get; set; }

    public int Quantity { get; set; }
    public Unit Unit { get; set; }
    /// <summary>Unit price captured at order time, in pesewas (the listing price can change later).</summary>
    public long UnitPriceMinor { get; set; }
    public long TotalAmountMinor { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public string? DropoffAddress { get; set; }
    public double? DropoffLatitude { get; set; }
    public double? DropoffLongitude { get; set; }
    public string? BuyerNote { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? AcceptedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public Delivery? Delivery { get; set; }
    public ICollection<OrderEvent> Events { get; set; } = new List<OrderEvent>();
}
