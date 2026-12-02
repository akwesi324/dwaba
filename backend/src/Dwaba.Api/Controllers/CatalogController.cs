using Dwaba.Api.Data;
using Dwaba.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwaba.Api.Controllers;

/// <summary>Public read-only crop and region catalogues for the app pickers.</summary>
[ApiController]
[Route("api")]
public class CatalogController(AppDbContext db) : ControllerBase
{
    [HttpGet("crops")]
    public async Task<IActionResult> Crops(CancellationToken ct) =>
        Ok((await db.Crops.Where(c => c.Active).OrderBy(c => c.Name).ToListAsync(ct)).Select(Mapper.Crop));

    [HttpGet("regions")]
    public async Task<IActionResult> Regions(CancellationToken ct) =>
        Ok((await db.Regions.Where(r => r.Active).OrderBy(r => r.Name).ToListAsync(ct)).Select(Mapper.Region));
}
