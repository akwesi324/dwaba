namespace Dwaba.Api.Services;

/// <summary>Delivery channel for one-time codes. Production implements this against an SMS gateway
/// (Hubtel, mNotify, Twilio); development logs the code via <see cref="ConsoleOtpSender"/>.</summary>
public interface IOtpSender
{
    Task SendAsync(string phone, string code, CancellationToken ct = default);
}

public sealed class ConsoleOtpSender(ILogger<ConsoleOtpSender> logger) : IOtpSender
{
    public Task SendAsync(string phone, string code, CancellationToken ct = default)
    {
        logger.LogInformation("Dwaba OTP for {Phone}: {Code}", phone, code);
        return Task.CompletedTask;
    }
}
