using ESIR.Web.Services;

namespace ESIR.Web.Tests;

/// <summary>The server-side rule: no sign-in, no unlock in this session, no command.</summary>
public class RobotControlServiceTests
{
    [Fact]
    public void An_anonymous_visitor_cannot_unlock_or_send()
    {
        var s = Make.Everything();

        Assert.Equal(UnlockResult.NotSignedIn, s.Service.Unlock(Make.Anonymous(), Make.Session, Make.Password));
        Assert.Equal(ControlOutcome.NotSignedIn, s.Service.Send(Make.Anonymous(), Make.Session, ControlAction.Stop).Outcome);
        Assert.Equal(ControlOutcome.NotSignedIn, s.Service.Send(null, Make.Session, ControlAction.Resume).Outcome);
        Assert.Null(s.Store.GetSnapshot().LastControl);
    }

    [Fact]
    public void A_signed_in_user_cannot_send_before_unlocking_or_after_a_wrong_password()
    {
        var s = Make.Everything();
        var user = Make.SignedIn();

        Assert.Equal(ControlOutcome.Locked, s.Service.Send(user, Make.Session, ControlAction.Stop).Outcome);

        Assert.Equal(UnlockResult.WrongPassword, s.Service.Unlock(user, Make.Session, "nope"));
        Assert.Equal(ControlOutcome.Locked, s.Service.Send(user, Make.Session, ControlAction.Stop).Outcome);
        Assert.Null(s.Store.GetSnapshot().LastControl);
    }

    [Fact]
    public void Without_a_configured_password_nothing_can_be_sent()
    {
        var s = Make.Everything(controlPassword: null);
        var user = Make.SignedIn();

        Assert.Equal(UnlockResult.NotConfigured, s.Service.Unlock(user, Make.Session, ""));
        Assert.Equal(ControlOutcome.Locked, s.Service.Send(user, Make.Session, ControlAction.Stop).Outcome);
        Assert.Null(s.Store.GetSnapshot().LastControl);
    }

    [Fact]
    public void An_unlocked_user_can_send_resume_and_stop()
    {
        var s = Make.Everything();
        var user = Make.SignedIn();
        s.Service.Unlock(user, Make.Session, Make.Password);

        Assert.Equal(ControlOutcome.Queued, s.Service.Send(user, Make.Session, ControlAction.Resume).Outcome);
        Assert.Equal(ControlOutcome.Queued, s.Service.Send(user, Make.Session, ControlAction.Stop).Outcome);
        Assert.Equal(ControlAction.Stop, s.Store.GetSnapshot().LastControl!.Action);
    }

    [Fact]
    public void The_unlock_is_refused_after_it_expires_after_Lock_Controls_and_after_LockAll()
    {
        var s = Make.Everything();
        var expiring = Make.SignedIn("expiring");
        var locking = Make.SignedIn("locking");
        var loggedOut = Make.SignedIn("logged-out");
        foreach (var user in new[] { expiring, locking, loggedOut })
            s.Service.Unlock(user, Make.Session, Make.Password);

        s.Service.Lock(locking, Make.Session);
        s.Service.LockAll(loggedOut);
        s.Clock.Advance(ControlGate.UnlockDuration + TimeSpan.FromSeconds(1));

        foreach (var user in new[] { expiring, locking, loggedOut })
            Assert.Equal(ControlOutcome.Locked, s.Service.Send(user, Make.Session, ControlAction.Stop).Outcome);
        Assert.Null(s.Store.GetSnapshot().LastControl);
    }

    [Fact]
    public void The_same_account_in_a_second_session_cannot_use_the_first_sessions_unlock()
    {
        var s = Make.Everything();
        var user = Make.SignedIn("alice");
        s.Service.Unlock(user, Make.Session, Make.Password);

        Assert.Equal(ControlOutcome.Locked, s.Service.Send(user, Guid.NewGuid(), ControlAction.Stop).Outcome);
        Assert.Null(s.Store.GetSnapshot().LastControl);
        Assert.Equal(ControlOutcome.Queued, s.Service.Send(user, Make.Session, ControlAction.Stop).Outcome);
    }
}
