namespace Dwaba.Api.Domain;

/// <summary>
/// A farmer's offer of produce for sale. Money is stored in integer minor units (pesewas) to avoid
/// floating-point drift. Only <see cref="ListingStatus.Active"/> listings from approved farmers show
/// in buyer search.
/// </summary>
public class Listing
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FarmerId { get; set; }
    public User Farmer { get; set; } = default!;

    public Guid CropId { get; set; }
    public Crop Crop { get; set; } = default!;

    public Unit Unit { get; set; }

    /// <summary>Units currently available for sale.</summary>
    public int QuantityAvailable { get; set; }

    /// <summary>Price per unit in pesewas (GHS minor units).</summary>
    public long PricePerUnitMinor { get; set; }

    public DateTimeOffset HarvestDate { get; set; }
    /// <summary>Freshness window; a buyer/driver sees how long the produce stays good.</summary>
    public int ShelfLifeDays { get; set; } = 7;

    public string? Description { get; set; }

    public Guid RegionId { get; set; }
    public Region Region { get; set; } = default!;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Active;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ListingPhoto> Photos { get; set; } = new List<ListingPhoto>();

    /// <summary>The date the produce is expected to spoil, for freshness sorting/warnings.</summary>
    public DateTimeOffset BestBefore => HarvestDate.AddDays(ShelfLifeDays);
}
