namespace Dwaba.Api.Domain;

/// <summary>A compressed produce photo plus a small preview (low-data first, like the Dwaba brief).</summary>
public class ListingPhoto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = default!;
    public string FileKey { get; set; } = default!;
    public string PreviewKey { get; set; } = default!;
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
