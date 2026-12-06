using Dwaba.Api.Auth;
using Dwaba.Api.Configuration;
using Dwaba.Api.Data;
using Dwaba.Api.Domain;
using Dwaba.Api.Dtos;
using Dwaba.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dwaba.Api.Controllers;

[ApiController]
[Route("api/listings")]
public class ListingsController(
    AppDbContext db, CurrentUser current, IClock clock,
    IFileStorage storage, ImageProcessor images, IOptions<UploadOptions> uploads) : ControllerBase
{
    private const int MaxPhotos = 5;
    private readonly UploadOptions _uploads = uploads.Value;

    /// <summary>Public search of active listings from approved farmers. Sort by distance, freshness or price.</summary>
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string? crop, [FromQuery] Guid? regionId,
        [FromQuery] double? lat, [FromQuery] double? lng, [FromQuery] bool perishableOnly = false,
        [FromQuery] string sort = "distance", [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var now = clock.UtcNow;

        var q = db.Listings
            .Include(l => l.Crop).Include(l => l.Region).Include(l => l.Farmer).Include(l => l.Photos)
            .Where(l => (l.Status == ListingStatus.Active || l.Status == ListingStatus.SoldOut)
                        && l.Farmer.VerificationStatus == VerificationStatus.Approved);

        if (!string.IsNullOrWhiteSpace(crop))
            q = Guid.TryParse(crop, out var cropId) ? q.Where(l => l.CropId == cropId) : q.Where(l => l.Crop.Slug == crop);
        if (regionId is { } rid) q = q.Where(l => l.RegionId == rid);
        if (perishableOnly) q = q.Where(l => l.Crop.Perishable);

        var candidates = await q.ToListAsync(ct);

        (double lat, double lng)? origin = null;
        if (lat is { } la && lng is { } lo && GeoDistance.IsValidLat(la) && GeoDistance.IsValidLon(lo)) origin = (la, lo);
        else if (regionId is { } rid2 && candidates.FirstOrDefault(c => c.RegionId == rid2)?.Region is { } reg) origin = (reg.Latitude, reg.Longitude);

        var withDistance = candidates.Select(l => (L: l,
            D: origin is { } o ? GeoDistance.Km(o.lat, o.lng, l.Latitude, l.Longitude) : (double?)null)).ToList();

        withDistance = (sort.ToLowerInvariant() switch
        {
            "price" => withDistance.OrderBy(x => x.L.PricePerUnitMinor),
            "freshness" => withDistance.OrderByDescending(x => x.L.BestBefore),
            _ when origin is not null => withDistance.OrderBy(x => x.D ?? double.MaxValue),
            _ => withDistance.OrderByDescending(x => x.L.CreatedAt)
        }).ToList();

        var total = withDistance.Count;
        var pageEntries = withDistance.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var soldOutIds = pageEntries.Where(x => x.L.QuantityAvailable <= 0 || x.L.Status == ListingStatus.SoldOut)
            .Select(x => x.L.Id).ToList();

        var orderStats = soldOutIds.Count == 0
            ? new Dictionary<Guid, (int Count, int Units)>()
            : (await db.Orders.Where(o => soldOutIds.Contains(o.ListingId) && o.CreatedAt >= now.AddDays(-7))
                .GroupBy(o => o.ListingId)
                .Select(g => new { g.Key, Count = g.Count(), Units = g.Sum(x => x.Quantity) })
                .ToListAsync(ct))
                .ToDictionary(x => x.Key, x => (x.Count, x.Units));

        var items = pageEntries.Select(x =>
        {
            var stats = orderStats.TryGetValue(x.L.Id, out var s) ? s : (0, 0);
            var pred = RestockPredictor.Predict(x.L, stats.Item1, stats.Item2, now);
            return Mapper.Card(x.L, now, x.D, pred);
        }).ToList();
        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detail(Guid id, [FromQuery] double? lat, [FromQuery] double? lng, CancellationToken ct)
    {
        var l = await db.Listings.Include(x => x.Crop).Include(x => x.Region).Include(x => x.Farmer).Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (l is null) return NotFound(new { error = "Listing not found." });
        // A removed listing is hidden from everyone but its owner; sold-out/reserved stay viewable
        // (a buyer who ordered it, or holds a link, can still see it).
        if (l.Status == ListingStatus.Removed && current.IdOrNull != l.FarmerId)
            return NotFound(new { error = "Listing not found." });

        double? d = lat is { } la && lng is { } lo && GeoDistance.IsValidLat(la) && GeoDistance.IsValidLon(lo)
            ? GeoDistance.Km(la, lo, l.Latitude, l.Longitude) : null;
        var now = clock.UtcNow;
        var stats = await db.Orders.Where(o => o.ListingId == l.Id && o.CreatedAt >= now.AddDays(-7))
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Units = g.Sum(x => x.Quantity) })
            .FirstOrDefaultAsync(ct);
        var pred = RestockPredictor.Predict(l, stats?.Count ?? 0, stats?.Units ?? 0, now);
        return Ok(Mapper.Detail(l, now, d, pred));
    }

    [Authorize(Roles = "Farmer")]
    [HttpGet("/api/me/listings")]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var list = await db.Listings.Include(l => l.Crop).Include(l => l.Region).Include(l => l.Farmer).Include(l => l.Photos)
            .Where(l => l.FarmerId == current.Id).OrderByDescending(l => l.CreatedAt).ToListAsync(ct);
        return Ok(list.Select(l => Mapper.Card(l, now, null)));
    }

    [Authorize(Roles = "Farmer")]
    [HttpPost]
    public async Task<IActionResult> Create(UpsertListingDto dto, CancellationToken ct)
    {
        var farmer = await db.Users.FirstOrDefaultAsync(u => u.Id == current.Id, ct);
        if (farmer is null || farmer.VerificationStatus != VerificationStatus.Approved)
            return StatusCode(403, new { error = "Your farmer account must be approved before you can post listings." });

        var crop = await db.Crops.FirstOrDefaultAsync(c => c.Id == dto.CropId && c.Active, ct);
        if (crop is null) return BadRequest(new { error = "Choose a valid crop." });
        if (!await db.Regions.AnyAsync(r => r.Id == dto.RegionId && r.Active, ct))
            return BadRequest(new { error = "Choose a valid region." });

        var now = clock.UtcNow;
        var listing = new Listing
        {
            FarmerId = current.Id, CropId = dto.CropId, Unit = dto.Unit ?? crop.DefaultUnit,
            QuantityAvailable = dto.QuantityAvailable, PricePerUnitMinor = dto.PricePerUnitMinor,
            HarvestDate = dto.HarvestDate ?? now, ShelfLifeDays = dto.ShelfLifeDays ?? crop.DefaultShelfLifeDays,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            RegionId = dto.RegionId, Latitude = dto.Latitude, Longitude = dto.Longitude,
            Status = ListingStatus.Active, CreatedAt = now, UpdatedAt = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync(ct);
        return Ok(await LoadCardAsync(listing.Id, ct));
    }

    [Authorize(Roles = "Farmer")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpsertListingDto dto, CancellationToken ct)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.FarmerId == current.Id, ct);
        if (l is null) return NotFound(new { error = "Listing not found." });
        if (!await db.Crops.AnyAsync(c => c.Id == dto.CropId && c.Active, ct)) return BadRequest(new { error = "Invalid crop." });
        if (!await db.Regions.AnyAsync(r => r.Id == dto.RegionId && r.Active, ct)) return BadRequest(new { error = "Invalid region." });

        l.CropId = dto.CropId; l.Unit = dto.Unit ?? l.Unit; l.QuantityAvailable = dto.QuantityAvailable;
        l.PricePerUnitMinor = dto.PricePerUnitMinor; if (dto.HarvestDate is { } hd) l.HarvestDate = hd;
        if (dto.ShelfLifeDays is { } sld) l.ShelfLifeDays = sld;
        l.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        l.RegionId = dto.RegionId; l.Latitude = dto.Latitude; l.Longitude = dto.Longitude; l.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(await LoadCardAsync(l.Id, ct));
    }

    [Authorize(Roles = "Farmer")]
    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, SetListingStatusDto dto, CancellationToken ct)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.FarmerId == current.Id, ct);
        if (l is null) return NotFound();
        l.Status = dto.Status; l.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { l.Id, status = l.Status.ToString() });
    }

    [Authorize(Roles = "Farmer")]
    [HttpPost("{id:guid}/restock")]
    public async Task<IActionResult> Restock(Guid id, RestockListingDto dto, CancellationToken ct)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.FarmerId == current.Id, ct);
        if (l is null) return NotFound(new { error = "Listing not found." });
        l.QuantityAvailable += dto.QuantityToAdd;
        if (l.QuantityAvailable > 0 && l.Status == ListingStatus.SoldOut)
            l.Status = ListingStatus.Active;
        l.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(await LoadCardAsync(l.Id, ct));
    }

    [Authorize(Roles = "Farmer")]
    [HttpPost("{id:guid}/photos")]
    [RequestSizeLimit(12_000_000)]
    public async Task<IActionResult> UploadPhoto(Guid id, IFormFile file, CancellationToken ct)
    {
        var l = await db.Listings.Include(x => x.Photos).FirstOrDefaultAsync(x => x.Id == id && x.FarmerId == current.Id, ct);
        if (l is null) return NotFound();
        if (l.Photos.Count >= MaxPhotos) return BadRequest(new { error = $"At most {MaxPhotos} photos." });
        if (file is null || file.Length == 0) return BadRequest(new { error = "No file uploaded." });
        if (file.Length > _uploads.MaxImageBytes) return BadRequest(new { error = "Image too large." });

        await using var stream = file.OpenReadStream();
        var processed = await images.TryProcessAsync(stream, ct);
        if (processed is not { } img) return BadRequest(new { error = "Unsupported image (use JPG or PNG)." });

        var photo = new ListingPhoto
        {
            ListingId = l.Id,
            FileKey = await storage.SaveAsync("listings", ".jpg", img.Full, ct),
            PreviewKey = await storage.SaveAsync("previews", ".jpg", img.Preview, ct),
            SortOrder = l.Photos.Count == 0 ? 0 : l.Photos.Max(p => p.SortOrder) + 1,
            CreatedAt = clock.UtcNow
        };
        db.ListingPhotos.Add(photo);
        await db.SaveChangesAsync(ct);
        return Ok(Mapper.Photo(photo));
    }

    [Authorize(Roles = "Farmer")]
    [HttpDelete("{id:guid}/photos/{photoId:guid}")]
    public async Task<IActionResult> DeletePhoto(Guid id, Guid photoId, CancellationToken ct)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.FarmerId == current.Id, ct);
        if (l is null) return NotFound();
        var photo = await db.ListingPhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.ListingId == id, ct);
        if (photo is null) return NotFound();
        storage.Delete(photo.FileKey); storage.Delete(photo.PreviewKey);
        db.ListingPhotos.Remove(photo);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<ListingCardDto> LoadCardAsync(Guid id, CancellationToken ct)
    {
        var l = await db.Listings.Include(x => x.Crop).Include(x => x.Region).Include(x => x.Farmer).Include(x => x.Photos)
            .FirstAsync(x => x.Id == id, ct);
        return Mapper.Card(l, clock.UtcNow, null);
    }
}
