using System.ComponentModel.DataAnnotations;
using Dwaba.Api.Domain;

namespace Dwaba.Api.Dtos;

public record VerificationItemDto(
    Guid UserId, string Phone, UserRole Role, string? FullName, string? BusinessName,
    string? Region, DateTimeOffset CreatedAt);

public record RejectDto { [Required, MaxLength(500)] public string Reason { get; init; } = default!; }
public record SuspendDto { [MaxLength(500)] public string? Reason { get; init; } }

public record AdminUserRowDto(
    Guid Id, string Phone, UserRole Role, string? FullName, string? BusinessName,
    VerificationStatus VerificationStatus, double AverageRating, int RatingCount, DateTimeOffset CreatedAt);

public record AdminListingRowDto(
    Guid Id, string Crop, string FarmerName, int QuantityAvailable, long PricePerUnitMinor,
    ListingStatus Status, string Region, DateTimeOffset CreatedAt);

public record AdminOrderRowDto(
    Guid Id, string Crop, int Quantity, long TotalAmountMinor, OrderStatus Status, PaymentStatus PaymentStatus,
    string BuyerName, string FarmerName, DateTimeOffset CreatedAt);

public record MetricsDto(
    DateTimeOffset From, DateTimeOffset To,
    int Signups, int Farmers, int Buyers, int Drivers,
    int ActiveListings, int Orders, int CompletedOrders, long GmvMinor,
    int PendingVerifications);
