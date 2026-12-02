namespace Dwaba.Api.Domain;

public enum UserRole
{
    Buyer = 0,
    Farmer = 1,
    Driver = 2,
    Admin = 3
}

/// <summary>Trust state for farmers and drivers (buyers are auto-approved). Admin-managed.</summary>
public enum VerificationStatus
{
    Unverified = 0,
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Suspended = 4
}

/// <summary>Sale unit for produce. Crate/bunch suit the Kumasi pilot (tomatoes, plantain).</summary>
public enum Unit
{
    Crate = 0,
    Kilogram = 1,
    Bag = 2,
    Sack = 3,
    Bunch = 4,
    Piece = 5
}

public enum ListingStatus
{
    Active = 0,
    Reserved = 1,
    SoldOut = 2,
    Expired = 3,
    Removed = 4
}

/// <summary>Order lifecycle. Escrow payment state is tracked separately on <see cref="PaymentStatus"/>.</summary>
public enum OrderStatus
{
    Placed = 0,
    Accepted = 1,
    Rejected = 2,
    AwaitingPickup = 3,
    InTransit = 4,
    Delivered = 5,
    Completed = 6,
    Cancelled = 7,
    Disputed = 8
}

/// <summary>
/// Escrow-style payment state that reduces payment risk: the buyer's money is Held when an order
/// is accepted and only Released to the farmer once delivery is confirmed.
/// </summary>
public enum PaymentStatus
{
    Pending = 0,
    Held = 1,
    Released = 2,
    Refunded = 3
}

public enum DeliveryStatus
{
    Unassigned = 0,
    Assigned = 1,
    PickedUp = 2,
    Delivered = 3,
    Failed = 4
}
