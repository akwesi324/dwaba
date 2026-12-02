using System.ComponentModel.DataAnnotations;
using Dwaba.Api.Domain;

namespace Dwaba.Api.Dtos;

public record RequestOtpDto
{
    [Required] public string Phone { get; init; } = default!;
    /// <summary>"buyer", "farmer" or "driver"; defaults to buyer. Ignored for existing accounts.</summary>
    public string? Role { get; init; }
    public bool AcceptPrivacyPolicy { get; init; }
}

public record VerifyOtpDto
{
    [Required] public string Phone { get; init; } = default!;
    [Required] public string Code { get; init; } = default!;
}

public record AuthResultDto(
    string Token, DateTimeOffset ExpiresAt, Guid UserId, UserRole Role, string Phone,
    string? FullName, VerificationStatus VerificationStatus, bool IsNewUser);

public record MeDto(
    Guid UserId, UserRole Role, string Phone, string? FullName, string? BusinessName,
    Guid? RegionId, double? Latitude, double? Longitude, VerificationStatus VerificationStatus,
    double AverageRating, int RatingCount);

public record UpdateMeDto
{
    [MaxLength(120)] public string? FullName { get; init; }
    [MaxLength(120)] public string? BusinessName { get; init; }
    public Guid? RegionId { get; init; }
    [Range(-90, 90)] public double? Latitude { get; init; }
    [Range(-180, 180)] public double? Longitude { get; init; }
}
