namespace Dwaba.Api.Domain;

/// <summary>A produce type in the catalogue. Perishable crops (tomatoes, plantain) drive the
/// freshness/spoilage features that are central to Dwaba's pilot.</summary>
public class Crop
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = default!;
    public string Slug { get; set; } = default!;
    public Unit DefaultUnit { get; set; } = Unit.Crate;
    public bool Perishable { get; set; }
    /// <summary>Default shelf life in days, used to warn buyers/drivers on fast-spoiling listings.</summary>
    public int DefaultShelfLifeDays { get; set; } = 7;
    public bool Active { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Listing> Listings { get; set; } = new List<Listing>();
}
