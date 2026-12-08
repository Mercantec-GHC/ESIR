using System.Security.Claims;
using ESIR.Web.Services;
using Microsoft.Extensions.Configuration;

namespace ESIR.Web.Tests;

/// <summary>A clock the tests move by hand, so expiry and lockouts need no waiting.</summary>
public sealed class FakeClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

public static class Make
{
    public const string Password = "team-secret-for-tests";
    public static readonly Guid Session = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static IConfiguration Config(string? controlPassword = Password) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Site:ControlPassword"] = controlPassword })
            .Build();

    public static ClaimsPrincipal SignedIn(string userId = "user-1") =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], authenticationType: "TestCookie"));

    public static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

    public sealed record Setup(FakeClock Clock, RobotStore Store, ControlGate Gate, RobotControlService Service);

    public static Setup Everything(string? controlPassword = Password)
    {
        var clock = new FakeClock();
        var store = new RobotStore(clock);
        var gate = new ControlGate(Config(controlPassword), clock);
        return new Setup(clock, store, gate, new RobotControlService(store, gate));
    }
}
