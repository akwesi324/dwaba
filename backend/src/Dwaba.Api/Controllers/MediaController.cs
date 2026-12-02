using Dwaba.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Dwaba.Api.Controllers;

/// <summary>Serves public produce-photo images.</summary>
[ApiController]
[Route("media")]
public class MediaController(IFileStorage storage) : ControllerBase
{
    [HttpGet("{**key}")]
    public IActionResult Get(string key)
    {
        var stream = storage.Open(key);
        if (stream is null) return NotFound();
        Response.Headers.CacheControl = "public, max-age=604800";
        return File(stream, "image/jpeg");
    }
}
