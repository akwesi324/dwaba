namespace Dwaba.Api.Services;

/// <summary>Helpers for GHS money stored as integer pesewas (minor units).</summary>
public static class Money
{
    /// <summary>Format pesewas as "GHS 120.00".</summary>
    public static string Format(long minor) => $"GHS {minor / 100m:0.00}";
}
