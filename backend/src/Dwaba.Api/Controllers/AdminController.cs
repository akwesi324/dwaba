using Dwaba.Api.Auth;
using Dwaba.Api.Data;
using Dwaba.Api.Domain;
using Dwaba.Api.Dtos;
using Dwaba.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwaba.Api.Controllers;

/// <summary>Admin: verify farmers/drivers, moderate listings/orders, manage the catalogue, read metrics.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(AppDbContext db, CurrentUser current, IClock clock) : ControllerBase
{
    [HttpGet("verifications")]
    public async Task<IActionResult> Verifications(CancellationToken ct)
    {
        var pending = await db.Users.Include(u => u.Region)
            .Where(u => u.VerificationStatus == VerificationStatus.Pending)
            .OrderBy(u => u.CreatedAt).ToListAsync(ct);
        return Ok(pending.Select(u => new VerificationItemDto(
            u.Id, u.Phone, u.Role, u.FullName, u.BusinessName, u.Region != null ? u.Region.Name : null, u.CreatedAt)));
    }

    [HttpPost("users/{id:guid}/approve")]
    public Task<IActionResult> Approve(Guid id, CancellationToken ct) => Transition(id, VerificationStatus.Approved, null, "approve", ct);

    [HttpPost("users/{id:guid}/reject")]
    public Task<IActionResult> Reject(Guid id, RejectDto dto, CancellationToken ct) => Transition(id, VerificationStatus.Rejected, dto.Reason.Trim(), "reject", ct);

    [HttpPost("users/{id:guid}/suspend")]
    public Task<IActionResult> Suspend(Guid id, SuspendDto dto, CancellationToken ct) => Transition(id, VerificationStatus.Suspended, dto.Reason?.Trim(), "suspend", ct);

    [HttpPost("users/{id:guid}/restore")]
    public Task<IActionResult> Restore(Guid id, CancellationToken ct) => Transition(id, VerificationStatus.Approved, null, "restore", ct);

    [HttpGet("users")]
    public async Task<IActionResult> Users([FromQuery] UserRole? role, [FromQuery] VerificationStatus? status, CancellationToken ct)
    {
        var q = db.Users.Where(u => !u.IsDeleted);
        if (role is { } r) q = q.Where(u => u.Role == r);
        if (status is { } s) q = q.Where(u => u.VerificationStatus == s);
        var rows = await q.OrderByDescending(u => u.CreatedAt).Take(300).ToListAsync(ct);
        return Ok(rows.Select(u => new AdminUserRowDto(u.Id, u.Phone, u.Role, u.FullName, u.BusinessName,
            u.VerificationStatus, Math.Round(u.AverageRating, 2), u.RatingCount, u.CreatedAt)));
    }

    [HttpGet("listings")]
    public async Task<IActionResult> Listings([FromQuery] ListingStatus? status, CancellationToken ct)
    {
        var q = db.Listings.Include(l => l.Crop).Include(l => l.Region).Include(l => l.Farmer).AsQueryable();
        if (status is { } s) q = q.Where(l => l.Status == s);
        var rows = await q.OrderByDescending(l => l.CreatedAt).Take(300).ToListAsync(ct);
        return Ok(rows.Select(l => new AdminListingRowDto(l.Id, l.Crop.Name,
            l.Farmer.BusinessName ?? l.Farmer.FullName ?? "Farmer", l.QuantityAvailable, l.PricePerUnitMinor,
            l.Status, l.Region.Name, l.CreatedAt)));
    }

    [HttpDelete("listings/{id:guid}")]
    public async Task<IActionResult> RemoveListing(Guid id, CancellationToken ct)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (l is null) return NotFound();
        l.Status = ListingStatus.Removed; l.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        await AuditAsync("remove_listing", "listing", id, null, ct);
        return Ok(new { id, status = l.Status.ToString() });
    }

    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] OrderStatus? status, CancellationToken ct)
    {
        var q = db.Orders.Include(o => o.Buyer).Include(o => o.Listing).ThenInclude(l => l.Crop)
            .Include(o => o.Listing).ThenInclude(l => l.Farmer).AsQueryable();
        if (status is { } s) q = q.Where(o => o.Status == s);
        var rows = await q.OrderByDescending(o => o.CreatedAt).Take(300).ToListAsync(ct);
        return Ok(rows.Select(o => new AdminOrderRowDto(o.Id, o.Listing.Crop.Name, o.Quantity, o.TotalAmountMinor,
            o.Status, o.PaymentStatus, o.Buyer.FullName ?? o.Buyer.BusinessName ?? "Buyer",
            o.Listing.Farmer.BusinessName ?? o.Listing.Farmer.FullName ?? "Farmer", o.CreatedAt)));
    }

    [HttpGet("metrics")]
    public async Task<IActionResult> Metrics([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, CancellationToken ct)
    {
        var toDate = to ?? clock.UtcNow;
        var fromDate = from ?? toDate.AddDays(-30);
        var signups = await db.Users.Where(u => u.CreatedAt >= fromDate && u.CreatedAt <= toDate).ToListAsync(ct);
        var completed = await db.Orders.Where(o => o.Status == OrderStatus.Completed && o.CompletedAt >= fromDate && o.CompletedAt <= toDate).ToListAsync(ct);
        return Ok(new MetricsDto(
            fromDate, toDate,
            Signups: signups.Count,
            Farmers: signups.Count(u => u.Role == UserRole.Farmer),
            Buyers: signups.Count(u => u.Role == UserRole.Buyer),
            Drivers: signups.Count(u => u.Role == UserRole.Driver),
            ActiveListings: await db.Listings.CountAsync(l => l.Status == ListingStatus.Active, ct),
            Orders: await db.Orders.CountAsync(o => o.CreatedAt >= fromDate && o.CreatedAt <= toDate, ct),
            CompletedOrders: completed.Count,
            GmvMinor: completed.Sum(o => o.TotalAmountMinor),
            PendingVerifications: await db.Users.CountAsync(u => u.VerificationStatus == VerificationStatus.Pending, ct)));
    }

    // -- catalogue -------------------------------------------------------
    [HttpGet("crops")]
    public async Task<IActionResult> AllCrops(CancellationToken ct) =>
        Ok((await db.Crops.OrderBy(c => c.Name).ToListAsync(ct)).Select(Mapper.Crop));

    [HttpPost("crops")]
    public async Task<IActionResult> CreateCrop(CreateCropDto dto, CancellationToken ct)
    {
        var slug = Slugify(string.IsNullOrWhiteSpace(dto.Slug) ? dto.Name : dto.Slug);
        if (await db.Crops.AnyAsync(c => c.Slug == slug, ct)) return Conflict(new { error = "That crop slug already exists." });
        var crop = new Crop { Name = dto.Name.Trim(), Slug = slug, DefaultUnit = dto.DefaultUnit, Perishable = dto.Perishable, DefaultShelfLifeDays = dto.DefaultShelfLifeDays, Active = dto.Active };
        db.Crops.Add(crop);
        await db.SaveChangesAsync(ct);
        await AuditAsync("create_crop", "crop", crop.Id, crop.Name, ct);
        return Ok(Mapper.Crop(crop));
    }

    [HttpPut("crops/{id:guid}")]
    public async Task<IActionResult> UpdateCrop(Guid id, CreateCropDto dto, CancellationToken ct)
    {
        var crop = await db.Crops.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (crop is null) return NotFound();
        crop.Name = dto.Name.Trim(); crop.DefaultUnit = dto.DefaultUnit; crop.Perishable = dto.Perishable;
        crop.DefaultShelfLifeDays = dto.DefaultShelfLifeDays; crop.Active = dto.Active;
        if (!string.IsNullOrWhiteSpace(dto.Slug)) crop.Slug = Slugify(dto.Slug);
        await db.SaveChangesAsync(ct);
        return Ok(Mapper.Crop(crop));
    }

    [HttpGet("regions")]
    public async Task<IActionResult> AllRegions(CancellationToken ct) =>
        Ok((await db.Regions.OrderBy(r => r.Name).ToListAsync(ct)).Select(Mapper.Region));

    [HttpPost("regions")]
    public async Task<IActionResult> CreateRegion(CreateRegionDto dto, CancellationToken ct)
    {
        var region = new Region { Name = dto.Name.Trim(), District = dto.District?.Trim(), Latitude = dto.Latitude, Longitude = dto.Longitude, Active = dto.Active };
        db.Regions.Add(region);
        await db.SaveChangesAsync(ct);
        await AuditAsync("create_region", "region", region.Id, region.Name, ct);
        return Ok(Mapper.Region(region));
    }

    [HttpPut("regions/{id:guid}")]
    public async Task<IActionResult> UpdateRegion(Guid id, CreateRegionDto dto, CancellationToken ct)
    {
        var region = await db.Regions.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (region is null) return NotFound();
        region.Name = dto.Name.Trim(); region.District = dto.District?.Trim();
        region.Latitude = dto.Latitude; region.Longitude = dto.Longitude; region.Active = dto.Active;
        await db.SaveChangesAsync(ct);
        return Ok(Mapper.Region(region));
    }

    // -- helpers ---------------------------------------------------------
    private async Task<IActionResult> Transition(Guid id, VerificationStatus status, string? reason, string action, CancellationToken ct)
    {
        if (status == VerificationStatus.Rejected && string.IsNullOrWhiteSpace(reason))
            return BadRequest(new { error = "A reason is required when rejecting." });
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (u is null) return NotFound();
        if (u.Role == UserRole.Admin) return BadRequest(new { error = "Cannot change an admin account." });
        u.VerificationStatus = status;
        u.RejectionReason = status == VerificationStatus.Rejected ? reason : null;
        await db.SaveChangesAsync(ct);
        await AuditAsync(action, "user", id, reason, ct);
        return Ok(new { id, status = status.ToString(), reason });
    }

    private async Task AuditAsync(string action, string targetType, Guid targetId, string? details, CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLog { AdminId = current.Id, Action = action, TargetType = targetType, TargetId = targetId, Details = details, CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(ct);
    }

    private static string Slugify(string value)
    {
        var slug = new string(value.Trim().ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return slug.Trim('-');
    }
}
