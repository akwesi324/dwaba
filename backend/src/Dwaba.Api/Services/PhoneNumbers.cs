using System.Text.RegularExpressions;

namespace Dwaba.Api.Services;

/// <summary>Light E.164 normalisation so there is one row per person's phone number.</summary>
public static partial class PhoneNumbers
{
    [GeneratedRegex(@"^\+[1-9]\d{6,14}$")]
    private static partial Regex E164();

    public static string? TryNormalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var cleaned = new string(raw.Trim().Where(c => char.IsDigit(c) || c == '+').ToArray());
        if (cleaned.StartsWith("00")) cleaned = "+" + cleaned[2..];
        if (!cleaned.StartsWith('+')) cleaned = "+" + cleaned;
        return E164().IsMatch(cleaned) ? cleaned : null;
    }

    public static bool IsValid(string? raw) => TryNormalize(raw) is not null;
}
