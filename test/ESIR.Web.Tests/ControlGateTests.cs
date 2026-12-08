using ESIR.Web.Services;

namespace ESIR.Web.Tests;

public class ControlGateTests
{
    private static (FakeClock clock, ControlGate gate) Create(string? password = Make.Password)
    {
        var clock = new FakeClock();
        return (clock, new ControlGate(Make.Config(password), clock));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_missing_or_empty_password_setting_keeps_the_controls_locked(string? configured)
    {
        var (_, gate) = Create(configured);

        Assert.False(gate.IsConfigured);
        Assert.Equal(UnlockResult.NotConfigured, gate.TryUnlock("u1", Make.Session, "anything"));
        Assert.Equal(UnlockResult.NotConfigured, gate.TryUnlock("u1", Make.Session, ""));
        Assert.False(gate.IsUnlocked("u1", Make.Session));
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("TEAM-SECRET-FOR-TESTS")] // case matters
    public void A_wrong_password_does_not_unlock(string attempt)
    {
        var (_, gate) = Create();

        Assert.Equal(UnlockResult.WrongPassword, gate.TryUnlock("u1", Make.Session, attempt));
        Assert.False(gate.IsUnlocked("u1", Make.Session));
    }

    [Fact]
    public void The_right_password_unlocks_for_ten_minutes_and_then_expires()
    {
        var (clock, gate) = Create();

        Assert.Equal(UnlockResult.Unlocked, gate.TryUnlock("u1", Make.Session, Make.Password));
        clock.Advance(TimeSpan.FromMinutes(9));
        Assert.True(gate.IsUnlocked("u1", Make.Session));

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.False(gate.IsUnlocked("u1", Make.Session));
    }

    [Fact]
    public void The_same_user_in_two_sessions_does_not_share_an_unlock()
    {
        var (_, gate) = Create();
        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();

        gate.TryUnlock("alice", sessionA, Make.Password);
        Assert.True(gate.IsUnlocked("alice", sessionA));
        Assert.False(gate.IsUnlocked("alice", sessionB));

        gate.TryUnlock("alice", sessionB, Make.Password);
        gate.Lock("alice", sessionA); // Lock Controls in one session leaves the other alone
        Assert.False(gate.IsUnlocked("alice", sessionA));
        Assert.True(gate.IsUnlocked("alice", sessionB));
    }

    [Fact]
    public void LockAll_revokes_every_session_of_that_user_and_nobody_else()
    {
        var (_, gate) = Create();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        gate.TryUnlock("alice", a, Make.Password);
        gate.TryUnlock("alice", b, Make.Password);
        gate.TryUnlock("bob", a, Make.Password);

        gate.LockAll("alice");

        Assert.False(gate.IsUnlocked("alice", a));
        Assert.False(gate.IsUnlocked("alice", b));
        Assert.True(gate.IsUnlocked("bob", a));
    }

    [Fact]
    public void Five_wrong_tries_lock_that_user_in_every_session_for_five_minutes_but_nobody_else()
    {
        var (clock, gate) = Create();
        for (var i = 0; i < 5; i++) gate.TryUnlock("alice", Guid.NewGuid(), "nope");

        Assert.Equal(UnlockResult.TooManyTries, gate.TryUnlock("alice", Guid.NewGuid(), Make.Password));
        Assert.Equal(UnlockResult.Unlocked, gate.TryUnlock("bob", Guid.NewGuid(), Make.Password));

        clock.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));
        Assert.Equal(UnlockResult.Unlocked, gate.TryUnlock("alice", Guid.NewGuid(), Make.Password));
    }
}
