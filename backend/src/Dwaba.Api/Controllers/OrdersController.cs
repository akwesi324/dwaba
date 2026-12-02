using Dwaba.Api.Auth;
using Dwaba.Api.Data;
using Dwaba.Api.Domain;
using Dwaba.Api.Dtos;
using Dwaba.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwaba.Api.Controllers;

/// <summary>
/// The order lifecycle with escrow-style payment. Money is Held when the farmer accepts and only
/// Released once the buyer confirms delivery — which is how Dwaba reduces payment risk for both sides.
/// </summary>
[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(AppDbContext db, CurrentUser current, IClock clock) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> Create(CreateOrderDto dto, CancellationToken ct)
    {
        var listing = await db.Listings.Include(l => l.Crop).Include(l => l.Farmer)
            .FirstOrDefaultAsync(l => l.Id == dto.ListingId, ct);
        if (listing is null || listing.Status != ListingStatus.Active)
            return NotFound(new { error = "Listing is not available." });
        if (listing.Farmer.VerificationStatus != VerificationStatus.Approved)
            return BadRequest(new { error = "This farmer is not currently approved." });
        if (dto.Quantity > listing.QuantityAvailable)
            return BadRequest(new { error = $"Only {listing.QuantityAvailable} {listing.Unit}(s) available." });

        var now = clock.UtcNow;
        var order = new Order
        {
            BuyerId = current.Id, ListingId = listing.Id, FarmerId = listing.FarmerId,
            Quantity = dto.Quantity, Unit = listing.Unit, UnitPriceMinor = listing.PricePerUnitMinor,
            TotalAmountMinor = listing.PricePerUnitMinor * dto.Quantity,
            Status = OrderStatus.Placed, PaymentStatus = PaymentStatus.Pending,
            DropoffAddress = dto.DropoffAddress, DropoffLatitude = dto.DropoffLatitude, DropoffLongitude = dto.DropoffLongitude,
            BuyerNote = dto.BuyerNote, CreatedAt = now, UpdatedAt = now
        };
        // Reserve stock so two buyers can't buy the same crate; restored on reject/cancel.
        listing.QuantityAvailable -= dto.Quantity;
        if (listing.QuantityAvailable == 0) listing.Status = ListingStatus.SoldOut;
        db.Orders.Add(order);
        Event(order, "placed", $"{dto.Quantity} {listing.Unit} of {listing.Crop.Name}");
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(order.Id, ct));
    }

    [HttpGet("/api/me/orders")]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var q = db.Orders.AsQueryable();
        q = current.Role switch
        {
            UserRole.Buyer => q.Where(o => o.BuyerId == current.Id),
            UserRole.Farmer => q.Where(o => o.FarmerId == current.Id),
            UserRole.Driver => q.Where(o => o.Delivery != null && o.Delivery.DriverId == current.Id),
            _ => q.Where(o => false)
        };
        var orders = await Include(q).OrderByDescending(o => o.CreatedAt).Take(200).ToListAsync(ct);
        return Ok(orders.Select(Mapper.Order));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var o = await Include(db.Orders).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (o is null || !IsParty(o)) return NotFound(new { error = "Order not found." });
        return Ok(Mapper.Order(o));
    }

    [HttpPost("{id:guid}/accept")]
    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o is null || o.FarmerId != current.Id) return NotFound();
        if (o.Status != OrderStatus.Placed) return Conflict(new { error = "Only a placed order can be accepted." });

        var now = clock.UtcNow;
        o.Status = OrderStatus.Accepted; o.AcceptedAt = now; o.UpdatedAt = now;
        o.PaymentStatus = PaymentStatus.Held; // escrow: buyer's funds held until delivery is confirmed
        // Add via the DbSet (not the reference navigation) so EF reliably INSERTs the new delivery.
        db.Deliveries.Add(new Delivery
        {
            OrderId = o.Id, Status = DeliveryStatus.Unassigned,
            PickupLatitude = o.Listing.Latitude, PickupLongitude = o.Listing.Longitude,
            DropoffAddress = o.DropoffAddress, DropoffLatitude = o.DropoffLatitude, DropoffLongitude = o.DropoffLongitude,
            CreatedAt = now
        });
        Event(o, "accepted"); Event(o, "payment_held", "Buyer funds held in escrow.");
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(id, ct));
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> Reject(Guid id, RejectOrderDto dto, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o is null || o.FarmerId != current.Id) return NotFound();
        if (o.Status != OrderStatus.Placed) return Conflict(new { error = "Only a placed order can be rejected." });
        RestoreStock(o);
        o.Status = OrderStatus.Rejected; o.PaymentStatus = PaymentStatus.Refunded; o.UpdatedAt = clock.UtcNow;
        Event(o, "rejected", dto.Reason);
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(id, ct));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o is null || o.BuyerId != current.Id) return NotFound();
        if (o.Status is not (OrderStatus.Placed or OrderStatus.Accepted))
            return Conflict(new { error = "This order can no longer be cancelled." });
        RestoreStock(o);
        o.Status = OrderStatus.Cancelled;
        o.PaymentStatus = o.PaymentStatus == PaymentStatus.Held ? PaymentStatus.Refunded : o.PaymentStatus;
        o.UpdatedAt = clock.UtcNow;
        Event(o, "cancelled", "Cancelled by buyer.");
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(id, ct));
    }

    [HttpPost("{id:guid}/assign-driver")]
    [Authorize(Roles = "Farmer,Admin")]
    public async Task<IActionResult> AssignDriver(Guid id, AssignDriverDto dto, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o is null || (current.Role != UserRole.Admin && o.FarmerId != current.Id)) return NotFound();
        if (o.Status is not (OrderStatus.Accepted or OrderStatus.AwaitingPickup)) return Conflict(new { error = "Order is not ready for a driver." });
        var driver = await db.Users.FirstOrDefaultAsync(u => u.Id == dto.DriverId && u.Role == UserRole.Driver, ct);
        if (driver is null) return BadRequest(new { error = "Driver not found." });
        if (driver.VerificationStatus != VerificationStatus.Approved) return BadRequest(new { error = "Driver is not approved." });

        var delivery = o.Delivery;
        if (delivery is null)
        {
            delivery = new Delivery { OrderId = o.Id, PickupLatitude = o.Listing.Latitude, PickupLongitude = o.Listing.Longitude, CreatedAt = clock.UtcNow };
            db.Deliveries.Add(delivery);
        }
        var now = clock.UtcNow;
        delivery.DriverId = driver.Id; delivery.FeeMinor = dto.FeeMinor; delivery.Status = DeliveryStatus.Assigned; delivery.AssignedAt = now;
        o.Status = OrderStatus.AwaitingPickup; o.UpdatedAt = now;
        Event(o, "driver_assigned", driver.FullName);
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(id, ct));
    }

    [HttpPost("{id:guid}/pickup")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> Pickup(Guid id, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o?.Delivery is null || o.Delivery.DriverId != current.Id) return NotFound();
        if (o.Status != OrderStatus.AwaitingPickup) return Conflict(new { error = "Order is not awaiting pickup." });
        var now = clock.UtcNow;
        o.Delivery.Status = DeliveryStatus.PickedUp; o.Delivery.PickedUpAt = now;
        o.Status = OrderStatus.InTransit; o.UpdatedAt = now;
        Event(o, "picked_up");
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(id, ct));
    }

    [HttpPost("{id:guid}/deliver")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> Deliver(Guid id, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o?.Delivery is null || o.Delivery.DriverId != current.Id) return NotFound();
        if (o.Status != OrderStatus.InTransit) return Conflict(new { error = "Order is not in transit." });
        var now = clock.UtcNow;
        o.Delivery.Status = DeliveryStatus.Delivered; o.Delivery.DeliveredAt = now;
        o.Status = OrderStatus.Delivered; o.UpdatedAt = now;
        Event(o, "delivered", "Awaiting buyer confirmation.");
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(id, ct));
    }

    /// <summary>Buyer confirms receipt. This completes the order and RELEASES the escrowed payment.</summary>
    [HttpPost("{id:guid}/confirm")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o is null || o.BuyerId != current.Id) return NotFound();
        if (o.Status != OrderStatus.Delivered) return Conflict(new { error = "Only a delivered order can be confirmed." });
        var now = clock.UtcNow;
        o.Status = OrderStatus.Completed; o.CompletedAt = now; o.UpdatedAt = now;
        o.PaymentStatus = PaymentStatus.Released; // escrow released to the farmer
        Event(o, "completed"); Event(o, "payment_released", "Funds released to farmer.");
        await db.SaveChangesAsync(ct);
        return Ok(await LoadAsync(id, ct));
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> Review(Guid id, ReviewOrderDto dto, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o is null || o.BuyerId != current.Id) return NotFound();
        if (o.Status != OrderStatus.Completed) return Conflict(new { error = "You can review only a completed order." });
        if (await db.Reviews.AnyAsync(r => r.OrderId == id && r.RaterId == current.Id && r.RateeId == o.FarmerId, ct))
            return Conflict(new { error = "You have already reviewed this order." });

        db.Reviews.Add(new Review
        {
            OrderId = id, RaterId = current.Id, RateeId = o.FarmerId,
            Rating = dto.Rating, Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
            CreatedAt = clock.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await RecomputeRatingAsync(o.FarmerId, ct);
        return Ok(new { message = "Thanks for your review." });
    }

    // -- helpers ---------------------------------------------------------
    private static IQueryable<Order> Include(IQueryable<Order> q) => q
        .Include(o => o.Buyer)
        .Include(o => o.Listing).ThenInclude(l => l.Crop)
        .Include(o => o.Listing).ThenInclude(l => l.Farmer)
        .Include(o => o.Delivery).ThenInclude(d => d!.Driver)
        .Include(o => o.Events);

    private Task<Order?> Load(Guid id, CancellationToken ct) =>
        db.Orders.Include(o => o.Listing).Include(o => o.Delivery).Include(o => o.Events).FirstOrDefaultAsync(o => o.Id == id, ct);

    private async Task<OrderDto> LoadAsync(Guid id, CancellationToken ct) =>
        Mapper.Order(await Include(db.Orders).FirstAsync(o => o.Id == id, ct));

    private bool IsParty(Order o) =>
        current.Role == UserRole.Admin || o.BuyerId == current.Id || o.FarmerId == current.Id
        || (o.Delivery?.DriverId is { } d && d == current.Id);

    private void RestoreStock(Order o)
    {
        o.Listing.QuantityAvailable += o.Quantity;
        if (o.Listing.Status == ListingStatus.SoldOut && o.Listing.QuantityAvailable > 0)
            o.Listing.Status = ListingStatus.Active;
    }

    // Add through the DbSet (state = Added) rather than the tracked parent's collection: a new
    // entity with a pre-set Guid key added via a navigation collection is wrongly treated as
    // Modified by EF and UPDATEs a non-existent row.
    private void Event(Order o, string type, string? note = null) =>
        db.OrderEvents.Add(new OrderEvent { OrderId = o.Id, ActorId = current.IdOrNull, Type = type, Note = note, CreatedAt = clock.UtcNow });

    private async Task RecomputeRatingAsync(Guid userId, CancellationToken ct)
    {
        var stats = await db.Reviews.Where(r => r.RateeId == userId)
            .GroupBy(_ => 1).Select(g => new { Count = g.Count(), Avg = g.Average(x => (double)x.Rating) }).FirstOrDefaultAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return;
        user.RatingCount = stats?.Count ?? 0;
        user.AverageRating = stats is null ? 0 : Math.Round(stats.Avg, 2);
        await db.SaveChangesAsync(ct);
    }
}
