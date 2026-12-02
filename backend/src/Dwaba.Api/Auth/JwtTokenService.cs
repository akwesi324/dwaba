using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dwaba.Api.Configuration;
using Dwaba.Api.Domain;
using Dwaba.Api.Services;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Dwaba.Api.Auth;

public class JwtTokenService(IOptions<JwtOptions> options, IClock clock)
{
    private readonly JwtOptions _opt = options.Value;

    public (string Token, DateTimeOffset ExpiresAt) Issue(User user)
    {
        var expires = clock.UtcNow.AddHours(_opt.AccessTokenHours);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            string.IsNullOrWhiteSpace(_opt.Key) ? "dev-only-insecure-signing-key-change-me-0123456789abcdef" : _opt.Key));
        var token = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("phone", user.Phone),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            notBefore: clock.UtcNow.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
