using Dwaba.Api.Auth;
using Dwaba.Api.Data;
using Dwaba.Api.Domain;
using Dwaba.Api.Dtos;
using Dwaba.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwaba.Api.Controllers;

/// <summary>Account self-service: edit profile, request verification (farmers/drivers), delete account.</summary>
[ApiController]
[Route("api/me")]
[Authorize]
public class MeController(AppDbContext db, CurrentUser current, IFileStorage storage, IClock clock) : ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> Update(UpdateMeDto dto, CancellationToken ct)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == current.Id, ct);
        if (u is null) return Unauthorized();
        if (dto.RegionId is { } rid && !await db.Regions.AnyAsync(r => r.Id == rid, ct))
            return BadRequest(new { error = "Invalid region." });

        if (dto.FullName is not null) u.FullName = dto.FullName.Trim();
        if (dto.BusinessName is not null) u.BusinessName = dto.BusinessName.Trim();
        if (dto.RegionId is { } r2) u.RegionId = r2;
        if (dto.Latitude is { } la) u.Latitude = la;
        if (dto.Longitude is { } lo) u.Longitude = lo;
        await db.SaveChangesAsync(ct);
        return Ok(new MeDto(u.Id, u.Role, u.Phone, u.FullName, u.BusinessName, u.RegionId, u.Latitude, u.Longitude,
            u.VerificationStatus, Math.Round(u.AverageRating, 2), u.RatingCount));
    }

    /// <summary>Farmers and drivers ask an admin to verify them. Moves the account into the Pending queue.</summary>
    [HttpPost("request-verification")]
    [Authorize(Roles = "Farmer,Driver")]
    public async Task<IActionResult> RequestVerification(CancellationToken ct)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == current.Id, ct);
        if (u is null) return Unauthorized();
        if (u.VerificationStatus == VerificationStatus.Approved) return Ok(new { status = u.VerificationStatus.ToString() });
        if (u.VerificationStatus is VerificationStatus.Unverified or VerificationStatus.Rejected)
        {
            u.VerificationStatus = VerificationStatus.Pending;
            u.RejectionReason = null;
            await db.SaveChangesAsync(ct);
        }
        return Ok(new { status = u.VerificationStatus.ToString() });
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken ct)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == current.Id, ct);
        if (u is null) return Unauthorized();

        var listings = await db.Listings.Include(l => l.Photos).Where(l => l.FarmerId == u.Id).ToListAsync(ct);
        foreach (var l in listings)
            foreach (var p in l.Photos) { storage.Delete(p.FileKey); storage.Delete(p.PreviewKey); }
        db.Listings.RemoveRange(listings);

        u.FullName = null; u.BusinessName = null; u.IsDeleted = true; u.DeletedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Your account and personal data have been removed." });
    }
}
