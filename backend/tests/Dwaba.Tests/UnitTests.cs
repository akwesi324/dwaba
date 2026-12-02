using Dwaba.Api.Configuration;
using Dwaba.Api.Domain;
using Dwaba.Api.Services;
using Dwaba.Tests.Support;
using Microsoft.Extensions.Options;
using Xunit;

namespace Dwaba.Tests;

public class GeoDistanceTests
{
    [Fact] public void SamePoint_IsZero() => Assert.Equal(0, GeoDistance.Km(6.69, -1.62, 6.69, -1.62), 3);

    [Fact]
    public void KumasiToAccra_IsAboutRight()
    {
        // Kumasi (6.6906,-1.6244) to Accra (5.6037,-0.1870): ~200 km.
        Assert.InRange(GeoDistance.Km(6.6906, -1.6244, 5.6037, -0.1870), 190, 215);
    }
}

public class PhoneNumbersTests
{
    [Theory]
    [InlineData("+233200000000", "+233200000000")]
    [InlineData("+233 20 000 0000", "+233200000000")]
    [InlineData("00233200000000", "+233200000000")]
    public void Normalizes(string input, string expected) => Assert.Equal(expected, PhoneNumbers.TryNormalize(input));

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("123")]
    public void Rejects(string input) => Assert.Null(PhoneNumbers.TryNormalize(input));
}

public class MoneyTests
{
    [Fact] public void FormatsPesewas() => Assert.Equal("GHS 120.00", Money.Format(12000));
}

public class OtpServiceTests
{
    private static OtpService Build(TestDb db, CapturingOtpSender s, FakeClock c, OtpOptions? o = null) =>
        new(db.Context, s, c, Options.Create(o ?? new OtpOptions { Length = 6, TtlMinutes = 10, MaxAttempts = 5, RequestCooldownSeconds = 30, DevEchoCode = true }));

    [Fact]
    public async Task Farmer_SignUp_StartsUnverified()
    {
        using var db = new TestDb();
        var s = new CapturingOtpSender(); var c = new FakeClock();
        var otp = Build(db, s, c);
        await otp.RequestAsync("+233200000001", UserRole.Farmer);
        var r = await otp.VerifyAsync("+233200000001", s.LastCode!);
        Assert.Equal(OtpVerifyOutcome.Ok, r.Outcome);
        Assert.Equal(UserRole.Farmer, r.User!.Role);
        Assert.Equal(VerificationStatus.Unverified, r.User.VerificationStatus);
    }

    [Fact]
    public async Task Buyer_SignUp_IsApproved()
    {
        using var db = new TestDb();
        var s = new CapturingOtpSender(); var c = new FakeClock();
        var otp = Build(db, s, c);
        await otp.RequestAsync("+233200000002", UserRole.Buyer);
        var r = await otp.VerifyAsync("+233200000002", s.LastCode!);
        Assert.Equal(VerificationStatus.Approved, r.User!.VerificationStatus);
    }

    [Fact]
    public async Task ExhaustingAttempts_Locks()
    {
        using var db = new TestDb();
        var s = new CapturingOtpSender(); var c = new FakeClock();
        var otp = Build(db, s, c, new OtpOptions { MaxAttempts = 2, TtlMinutes = 10, Length = 6, DevEchoCode = true });
        await otp.RequestAsync("+233200000003", UserRole.Buyer);
        Assert.Equal(OtpVerifyOutcome.WrongCode, (await otp.VerifyAsync("+233200000003", "000000")).Outcome);
        Assert.Equal(OtpVerifyOutcome.TooManyAttempts, (await otp.VerifyAsync("+233200000003", "111111")).Outcome);
        Assert.Equal(OtpVerifyOutcome.NoChallenge, (await otp.VerifyAsync("+233200000003", s.LastCode!)).Outcome);
    }

    [Fact]
    public async Task Expiry_Fails()
    {
        using var db = new TestDb();
        var s = new CapturingOtpSender(); var c = new FakeClock();
        var otp = Build(db, s, c);
        await otp.RequestAsync("+233200000004", UserRole.Buyer);
        c.Advance(TimeSpan.FromMinutes(11));
        Assert.Equal(OtpVerifyOutcome.Expired, (await otp.VerifyAsync("+233200000004", s.LastCode!)).Outcome);
    }
}
