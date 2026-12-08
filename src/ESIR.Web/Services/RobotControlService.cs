using System.Security.Claims;

namespace ESIR.Web.Services;

public enum ControlOutcome { Queued, AlreadyQueued, BlockedByStop, NotSignedIn, Locked }

public sealed record ControlSendResult(ControlOutcome Outcome, ControlCommand? Command = null);

/// <summary>
/// The only way to send Resume or Stop to the shared ESIR robot from the website. Every call checks on the server that
/// 1) the person is signed in with ASP.NET Core Identity, and 2) they have an unexpired unlock from ControlGate.
/// Hiding the buttons in the page is only a convenience: without both, nothing reaches RobotStore.
/// </summary>
public sealed class RobotControlService(RobotStore store, ControlGate gate)
{
    /// <summary>The Identity user id of a signed-in person, or null for anyone else.</summary>
    public static string? UserId(ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    public bool IsConfigured => gate.IsConfigured;

    // The session id is made by each RobotControl component. The same person in two sessions has two separate unlocks.
    public bool IsUnlocked(ClaimsPrincipal? user, Guid sessionId) => UserId(user) is { } id && gate.IsUnlocked(id, sessionId);

    public DateTimeOffset? UnlockedUntil(ClaimsPrincipal? user, Guid sessionId) =>
        UserId(user) is { } id ? gate.UnlockedUntil(id, sessionId) : null;

    public UnlockResult Unlock(ClaimsPrincipal? user, Guid sessionId, string? password) =>
        UserId(user) is { } id ? gate.TryUnlock(id, sessionId, password) : UnlockResult.NotSignedIn;

    public void Lock(ClaimsPrincipal? user, Guid sessionId)
    {
        if (UserId(user) is { } id) gate.Lock(id, sessionId);
    }

    /// <summary>Logout and password change: ends this person's unlocks in every session.</summary>
    public void LockAll(ClaimsPrincipal? user)
    {
        if (UserId(user) is { } id) gate.LockAll(id);
    }

    public ControlSendResult Send(ClaimsPrincipal? user, Guid sessionId, ControlAction action)
    {
        if (UserId(user) is not { } id) return new ControlSendResult(ControlOutcome.NotSignedIn);
        if (!gate.IsUnlocked(id, sessionId)) return new ControlSendResult(ControlOutcome.Locked);

        var result = store.EnqueueControl(action);
        return new ControlSendResult(result.Kind switch
        {
            ControlEnqueueKind.Queued => ControlOutcome.Queued,
            ControlEnqueueKind.AlreadyQueued => ControlOutcome.AlreadyQueued,
            _ => ControlOutcome.BlockedByStop,
        }, result.Command);
    }
}
