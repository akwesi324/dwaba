using Dwaba.Api.Domain;
using Dwaba.Api.Dtos;

namespace Dwaba.Api.Services;

/// <summary>Pure entity-to-DTO mapping.</summary>
public static class Mapper
{
    public static string MediaUrl(string key) => "/media/" + key;

    public static int FreshnessDaysLeft(Listing l, DateTimeOffset now) =>
        Math.Max(0, (int)Math.Ceiling((l.BestBefore - now).TotalDays));

    public static PhotoDto Photo(ListingPhoto p) => new(p.Id, MediaUrl(p.FileKey), MediaUrl(p.PreviewKey), p.SortOrder);

    public static CropDto Crop(Crop c) => new(c.Id, c.Name, c.Slug, c.DefaultUnit, c.Perishable, c.DefaultShelfLifeDays, c.Active);
    public static RegionDto Region(Region r) => new(r.Id, r.Name, r.District, r.Latitude, r.Longitude, r.Active);

    public static ListingCardDto Card(Listing l, DateTimeOffset now, double? distanceKm, RestockPrediction? restock = null)
    {
        var preview = l.Photos.OrderBy(p => p.SortOrder).FirstOrDefault();
        return new ListingCardDto(
            l.Id, l.Crop.Name, l.Unit.ToString(), l.QuantityAvailable, l.PricePerUnitMinor, Money.Format(l.PricePerUnitMinor),
            l.Crop.Perishable, l.BestBefore, FreshnessDaysLeft(l, now),
            l.Farmer.BusinessName ?? l.Farmer.FullName ?? "Farmer", l.Region.Name,
            distanceKm is null ? null : Math.Round(distanceKm.Value, 1),
            preview is null ? null : MediaUrl(preview.PreviewKey),
            l.Status,
            restock?.EstimatedRestockAt,
            restock?.EstimatedRestockText);
    }

    public static ListingDetailDto Detail(Listing l, DateTimeOffset now, double? distanceKm, RestockPrediction? restock = null) => new(
        l.Id, l.Crop.Name, l.Unit.ToString(), l.QuantityAvailable, l.PricePerUnitMinor, Money.Format(l.PricePerUnitMinor),
        l.Crop.Perishable, l.HarvestDate, l.BestBefore, FreshnessDaysLeft(l, now), l.Description,
        l.FarmerId, l.Farmer.FullName ?? "Farmer", l.Farmer.BusinessName,
        Math.Round(l.Farmer.AverageRating, 2), l.Farmer.RatingCount, l.Region.Name, l.Region.District,
        l.Latitude, l.Longitude, l.Status, distanceKm is null ? null : Math.Round(distanceKm.Value, 1),
        l.Photos.OrderBy(p => p.SortOrder).Select(Photo).ToList(),
        restock?.EstimatedRestockAt,
        restock?.EstimatedRestockText);

    public static DeliveryDto? Delivery(Delivery? d) => d is null ? null : new(
        d.Id, d.Status, d.DriverId, d.Driver?.FullName, d.FeeMinor, d.DropoffAddress, d.AssignedAt, d.PickedUpAt, d.DeliveredAt);

    public static OrderDto Order(Order o) => new(
        o.Id, o.Status, o.PaymentStatus, o.BuyerId, o.Buyer?.FullName ?? o.Buyer?.BusinessName ?? "Buyer",
        o.FarmerId, o.Listing?.Farmer?.BusinessName ?? o.Listing?.Farmer?.FullName ?? "Farmer",
        o.ListingId, o.Listing?.Crop?.Name ?? "", o.Unit.ToString(), o.Quantity, o.UnitPriceMinor, o.TotalAmountMinor, Money.Format(o.TotalAmountMinor),
        o.DropoffAddress, o.BuyerNote, o.CreatedAt, o.AcceptedAt, o.CompletedAt,
        Delivery(o.Delivery),
        o.Events.OrderBy(e => e.CreatedAt).Select(e => new OrderEventDto(e.Type, e.Note, e.CreatedAt)).ToList());
}
