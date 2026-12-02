namespace Dwaba.Api.Configuration;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "dwaba";
    public string Audience { get; set; } = "dwaba";
    public string Key { get; set; } = "";
    public int AccessTokenHours { get; set; } = 720;
}

public class OtpOptions
{
    public const string Section = "Otp";
    public int Length { get; set; } = 6;
    public int TtlMinutes { get; set; } = 10;
    public int MaxAttempts { get; set; } = 5;
    public int RequestCooldownSeconds { get; set; } = 30;
    public bool DevEchoCode { get; set; }
}

public class UploadOptions
{
    public const string Section = "Uploads";
    public string RootPath { get; set; } = "App_Data";
    public long MaxImageBytes { get; set; } = 5 * 1024 * 1024;
    public int ImageMaxEdge { get; set; } = 1280;
    public int PreviewMaxEdge { get; set; } = 320;
    public int JpegQuality { get; set; } = 72;
}

public class AdminSeedOptions
{
    public const string Section = "Admin";
    public string SeedPhone { get; set; } = "+233200000000";
    public string SeedName { get; set; } = "Dwaba Admin";
}
