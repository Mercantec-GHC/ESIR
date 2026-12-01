using System.Security.Cryptography;
using System.Text;

namespace ESIR.Web.Services;

public enum UnlockResult { Unlocked, WrongPassword, TooManyTries, NotConfigured }

/// <summary>
/// Checks the team password for the Control page. The password comes from configuration:
/// "Site": { "ControlPassword": "..." }, or the environment variable Site__ControlPassword.
/// An empty password means the controls stay locked for everyone.
/// After too many wrong tries, every try is refused for a short time, so the password cannot be guessed quickly.
/// The count is shared by all visitors on purpose.
/// </summary>
public sealed class ControlPasswordService(IConfiguration configuration, TimeProvider clock)
{
    private const int MaxWrongTries = 5;
    private static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(1);

    private readonly object _gate = new();
    private int _wrongTries;
    private DateTimeOffset? _lockedUntil;

    private string? Expected => configuration["Site:ControlPassword"];

    /// <summary>False when no password is set. Then the controls cannot be unlocked at all.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Expected);

    public UnlockResult Check(string? attempt)
    {
        var expected = Expected;
        if (string.IsNullOrWhiteSpace(expected)) return UnlockResult.NotConfigured;

        lock (_gate)
        {
            var now = clock.GetUtcNow();

            if (_lockedUntil is { } until)
            {
                if (now < until) return UnlockResult.TooManyTries;
                _lockedUntil = null;
                _wrongTries = 0;
            }

            if (Matches(attempt ?? "", expected))
            {
                _wrongTries = 0;
                return UnlockResult.Unlocked;
            }

            if (++_wrongTries >= MaxWrongTries) _lockedUntil = now + LockoutTime;
            return UnlockResult.WrongPassword;
        }
    }

    // Both texts are hashed first, so the comparison takes the same time whatever the length or content is.
    private static bool Matches(string attempt, string expected) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(attempt)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}
