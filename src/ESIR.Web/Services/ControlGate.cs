using System.Security.Cryptography;
using System.Text;

namespace ESIR.Web.Services;

public enum UnlockResult { Unlocked, WrongPassword, TooManyTries, NotConfigured, NotSignedIn }

/// <summary>
/// The second lock in front of Resume and Stop. It checks the control password from configuration
/// ("Site": { "ControlPassword": "..." }, or the environment variable Site__ControlPassword) and remembers,
/// on the server, which signed-in people have unlocked the controls and until when.
///
/// - No password set: nobody can unlock.
/// - Unlocking lasts 10 minutes and belongs to one session (one open RobotControl component). It ends early when the
///   person locks the controls, the component is closed, they log out or change their password, and when the app restarts.
/// - Wrong passwords: 5 wrong tries lock that person out for 5 minutes. There is no shared lockout,
///   so one person's mistakes can never block everyone else.
/// The password is never logged, stored or sent to the browser.
/// </summary>
public sealed class ControlGate(IConfiguration configuration, TimeProvider clock)
{
    public static readonly TimeSpan UnlockDuration = TimeSpan.FromMinutes(10);
    public const int MaxWrongTriesPerUser = 5;
    public static readonly TimeSpan UserLockout = TimeSpan.FromMinutes(5);

    // Failed tries are counted per person, whichever browser they use.
    private sealed class UserState
    {
        public int WrongTries;
        public DateTimeOffset? LockedUntil;
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, UserState> _users = new();

    // An unlock belongs to one person in one session (one open RobotControl component), so the same account
    // in a second browser or tab does not share it.
    private readonly Dictionary<(string User, Guid Session), DateTimeOffset> _unlocks = new();

    private string? Expected => configuration["Site:ControlPassword"];

    /// <summary>False when no password is set. Then the controls cannot be unlocked at all.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Expected);

    public UnlockResult TryUnlock(string userId, Guid sessionId, string? attempt)
    {
        var expected = Expected;
        if (string.IsNullOrWhiteSpace(expected)) return UnlockResult.NotConfigured;

        lock (_gate)
        {
            var now = clock.GetUtcNow();

            var user = GetUser(userId);
            if (user.LockedUntil is { } until)
            {
                if (now < until) return UnlockResult.TooManyTries;
                user.LockedUntil = null;
                user.WrongTries = 0;
            }

            if (Matches(attempt ?? "", expected))
            {
                user.WrongTries = 0;
                _unlocks[(userId, sessionId)] = now + UnlockDuration;
                return UnlockResult.Unlocked;
            }

            if (++user.WrongTries >= MaxWrongTriesPerUser) user.LockedUntil = now + UserLockout;
            return UnlockResult.WrongPassword;
        }
    }

    /// <summary>True while this person's unlock in this session has not expired. A password that was removed from configuration locks everyone at once.</summary>
    public bool IsUnlocked(string userId, Guid sessionId) => UnlockedUntil(userId, sessionId) is not null;

    public DateTimeOffset? UnlockedUntil(string userId, Guid sessionId)
    {
        if (!IsConfigured) return null;

        lock (_gate)
        {
            if (!_unlocks.TryGetValue((userId, sessionId), out var until)) return null;
            if (clock.GetUtcNow() >= until)
            {
                _unlocks.Remove((userId, sessionId));
                return null;
            }
            return until;
        }
    }

    /// <summary>Ends the unlock of one session (Lock Controls, or the component being closed).</summary>
    public void Lock(string userId, Guid sessionId)
    {
        lock (_gate) _unlocks.Remove((userId, sessionId));
    }

    /// <summary>Ends every unlock of this person, in all sessions (logout, password change).</summary>
    public void LockAll(string userId)
    {
        lock (_gate)
        {
            foreach (var key in _unlocks.Keys.Where(k => k.User == userId).ToList()) _unlocks.Remove(key);
        }
    }

    private UserState GetUser(string userId)
    {
        if (!_users.TryGetValue(userId, out var user)) _users[userId] = user = new UserState();
        return user;
    }

    // Both texts are hashed first, so the comparison takes the same time whatever the length or content is.
    private static bool Matches(string attempt, string expected) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(attempt)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}
