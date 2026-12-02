namespace Dwaba.Api.Domain;

/// <summary>
/// A person with exactly one role. Authentication is by phone + one-time code, so the phone number
/// is the stable identity. Farmers and drivers carry a verification status; buyers are auto-approved.
/// </summary>
public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Phone { get; set; } = default!;
    public UserRole Role { get; set; }

    public string? FullName { get; set; }
    /// <summary>Farm or trading name shown on listings/orders.</summary>
    public string? BusinessName { get; set; }

    public Guid? RegionId { get; set; }
    public Region? Region { get; set; }

    /// <summary>Default pickup point for a farmer, or operating base for a driver.</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Unverified;
    public string? RejectionReason { get; set; }

    // Rating cache (farmers/drivers rated after completed orders).
    public double AverageRating { get; set; }
    public int RatingCount { get; set; }

    public DateTimeOffset ConsentAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>Buyers need no verification; everyone else starts Unverified.</summary>
    public bool CanTransact => Role == UserRole.Buyer || VerificationStatus == VerificationStatus.Approved;
}
