using System.ComponentModel.DataAnnotations;
using Dwaba.Api.Domain;

namespace Dwaba.Api.Dtos;

public record CropDto(Guid Id, string Name, string Slug, Unit DefaultUnit, bool Perishable, int DefaultShelfLifeDays, bool Active);
public record RegionDto(Guid Id, string Name, string? District, double Latitude, double Longitude, bool Active);

public record CreateCropDto
{
    [Required, MaxLength(60)] public string Name { get; init; } = default!;
    [MaxLength(60)] public string? Slug { get; init; }
    public Unit DefaultUnit { get; init; } = Unit.Crate;
    public bool Perishable { get; init; }
    [Range(1, 365)] public int DefaultShelfLifeDays { get; init; } = 7;
    public bool Active { get; init; } = true;
}

public record CreateRegionDto
{
    [Required, MaxLength(80)] public string Name { get; init; } = default!;
    [MaxLength(80)] public string? District { get; init; }
    [Range(-90, 90)] public double Latitude { get; init; }
    [Range(-180, 180)] public double Longitude { get; init; }
    public bool Active { get; init; } = true;
}
