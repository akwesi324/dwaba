using Dwaba.Api.Auth;
using Dwaba.Api.Data;
using Dwaba.Api.Domain;
using Dwaba.Api.Dtos;
using Dwaba.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwaba.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, OtpService otp, JwtTokenService jwt, CurrentUser current) : ControllerBase
{
    [HttpPost("request-otp")]
    public async Task<IActionResult> RequestOtp(RequestOtpDto dto, CancellationToken ct)
    {
        if (!dto.AcceptPrivacyPolicy)
            return BadRequest(new { error = "You must accept the privacy notice to continue." });

        var role = dto.Role?.ToLowerInvariant() switch
        {
            "farmer" => UserRole.Farmer,
            "driver" => UserRole.Driver,
            _ => UserRole.Buyer
        };
        var r = await otp.RequestAsync(dto.Phone, role, ct);
        return r.Outcome switch
        {
            OtpRequestOutcome.Sent => Ok(new { message = "Code sent.", devCode = r.DevCode }),
            OtpRequestOutcome.TooSoon => StatusCode(429, new { error = "Please wait before requesting another code." }),
            _ => BadRequest(new { error = "Enter a valid phone number, e.g. +233200000000." })
        };
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp(VerifyOtpDto dto, CancellationToken ct)
    {
        var r = await otp.VerifyAsync(dto.Phone, dto.Code, ct);
        if (r.Outcome != OtpVerifyOutcome.Ok || r.User is null)
        {
            var msg = r.Outcome switch
            {
                OtpVerifyOutcome.Expired => "That code has expired. Request a new one.",
                OtpVerifyOutcome.TooManyAttempts => "Too many attempts. Request a new code.",
                OtpVerifyOutcome.WrongCode => "That code is not correct.",
                _ => "No code was requested for this number."
            };
            return Unauthorized(new { error = msg });
        }
        var u = r.User;
        var (token, expires) = jwt.Issue(u);
        return Ok(new AuthResultDto(token, expires, u.Id, u.Role, u.Phone, u.FullName, u.VerificationStatus, r.IsNewUser));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == current.Id, ct);
        if (u is null) return Unauthorized();
        return Ok(new MeDto(u.Id, u.Role, u.Phone, u.FullName, u.BusinessName, u.RegionId, u.Latitude, u.Longitude,
            u.VerificationStatus, Math.Round(u.AverageRating, 2), u.RatingCount));
    }
}
