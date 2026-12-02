using System.ComponentModel.DataAnnotations;
using Dwaba.Api.Domain;

namespace Dwaba.Api.Dtos;

public record CreateOrderDto
{
    [Required] public Guid ListingId { get; init; }
    [Range(1, 100000)] public int Quantity { get; init; }
    [MaxLength(300)] public string? DropoffAddress { get; init; }
    [Range(-90, 90)] public double? DropoffLatitude { get; init; }
    [Range(-180, 180)] public double? DropoffLongitude { get; init; }
    [MaxLength(500)] public string? BuyerNote { get; init; }
}

public record RejectOrderDto { [MaxLength(500)] public string? Reason { get; init; } }

public record OrderEventDto(string Type, string? Note, DateTimeOffset At);

public record DeliveryDto(
    Guid Id, DeliveryStatus Status, Guid? DriverId, string? DriverName,
    long FeeMinor, string? DropoffAddress, DateTimeOffset? AssignedAt, DateTimeOffset? PickedUpAt, DateTimeOffset? DeliveredAt);

public record OrderDto(
    Guid Id, OrderStatus Status, PaymentStatus PaymentStatus,
    Guid BuyerId, string BuyerName, Guid FarmerId, string FarmerName,
    Guid ListingId, string Crop, string Unit, int Quantity, long UnitPriceMinor, long TotalAmountMinor, string Total,
    string? DropoffAddress, string? BuyerNote,
    DateTimeOffset CreatedAt, DateTimeOffset? AcceptedAt, DateTimeOffset? CompletedAt,
    DeliveryDto? Delivery, IReadOnlyList<OrderEventDto> Events);

public record AssignDriverDto { [Required] public Guid DriverId { get; init; } [Range(0, 100000000)] public long FeeMinor { get; init; } }

public record ReviewOrderDto
{
    [Range(1, 5)] public int Rating { get; init; }
    [MaxLength(600)] public string? Comment { get; init; }
}
