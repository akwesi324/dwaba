namespace Dwaba.Api.Domain;

/// <summary>A district/market area. The pilot seeds Ashanti region districts around Kumasi.</summary>
public class Region
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = default!;
    public string? District { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
