using System.ComponentModel.DataAnnotations;
using Dwaba.Api.Domain;

namespace Dwaba.Api.Dtos;

public record UpsertListingDto
{
    [Required] public Guid CropId { get; init; }
    public Unit? Unit { get; init; }
    [Range(1, 100000)] public int QuantityAvailable { get; init; }
    [Range(1, 100000000)] public long PricePerUnitMinor { get; init; }
    public DateTimeOffset? HarvestDate { get; init; }
    [Range(1, 365)] public int? ShelfLifeDays { get; init; }
    [MaxLength(1000)] public string? Description { get; init; }
    [Required] public Guid RegionId { get; init; }
    [Range(-90, 90)] public double Latitude { get; init; }
    [Range(-180, 180)] public double Longitude { get; init; }
}

public record SetListingStatusDto { public ListingStatus Status { get; init; } }

public record RestockListingDto { [Range(1, 100000)] public int QuantityToAdd { get; init; } }

public record PhotoDto(Guid Id, string Url, string PreviewUrl, int SortOrder);

/// <summary>Search result card for buyers.</summary>
public record ListingCardDto(
    Guid Id, string Crop, string Unit, int QuantityAvailable, long PricePerUnitMinor, string Price,
    bool Perishable, DateTimeOffset BestBefore, int FreshnessDaysLeft,
    string FarmerName, string Region, double? DistanceKm, string? PreviewUrl,
    ListingStatus Status = ListingStatus.Active,
    DateTimeOffset? EstimatedRestockAt = null,
    string? EstimatedRestockText = null);

public record ListingDetailDto(
    Guid Id, string Crop, string Unit, int QuantityAvailable, long PricePerUnitMinor, string Price,
    bool Perishable, DateTimeOffset HarvestDate, DateTimeOffset BestBefore, int FreshnessDaysLeft,
    string? Description, Guid FarmerId, string FarmerName, string? FarmerBusiness,
    double FarmerRating, int FarmerRatingCount, string Region, string? District,
    double Latitude, double Longitude, ListingStatus Status, double? DistanceKm,
    IReadOnlyList<PhotoDto> Photos,
    DateTimeOffset? EstimatedRestockAt = null,
    string? EstimatedRestockText = null);
