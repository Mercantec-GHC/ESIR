using System.Security.Claims;
using ESIR.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace ESIR.Web.Components.Shared;

/// <summary>
/// Resume and Stop for the shared ESIR robot, on the Relax page. The page itself is public.
/// What can be shown here is only a convenience: every send goes through RobotControlService,
/// which checks on the server that the person is signed in and has unlocked the controls.
/// </summary>
public partial class RobotControl : IDisposable
{
    private const string LoginHref = "account/login?returnUrl=%2Frelax";

    [Inject] private RobotStore Store { get; set; } = default!;
    [Inject] private RobotControlService ControlService { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState>? AuthState { get; set; }

    private ClaimsPrincipal? user;
    private RobotSnapshot snapshot = new(false, null, null);
    // Makes this component instance its own session: another browser or tab has a different id and its own unlock.
    private readonly Guid sessionId = Guid.NewGuid();
    private string password = "";
    private string? message;
    private Timer? refresh;

    private bool SignedIn => RobotControlService.UserId(user) is not null;
    private bool Unlocked => ControlService.IsUnlocked(user, sessionId);

    /// <summary>Connected robot without control support: sending would only expire, so the buttons stay off.</summary>
    private bool ControlsAvailable => !(snapshot.Connected && !snapshot.SupportsControl);

    private string UnlockedUntilText =>
        ControlService.UnlockedUntil(user, sessionId) is { } until ? until.ToString("HH:mm") + " UTC" : "";

    protected override async Task OnInitializedAsync()
    {
        user = AuthState is null ? null : (await AuthState).User;
        snapshot = Store.GetSnapshot();
        Store.Changed += OnStoreChanged;
        // Check again every 5 seconds, so an expired unlock and "offline" show up without a click.
        refresh = new Timer(_ => OnStoreChanged(), null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
    }

    private void Unlock()
    {
        var result = ControlService.Unlock(user, sessionId, password);
        password = ""; // never keep the typed password around

        message = result switch
        {
            UnlockResult.Unlocked => null,
            UnlockResult.WrongPassword => "That password is not correct. Try again.",
            UnlockResult.TooManyTries => "Too many tries. Please wait a few minutes and try again.",
            UnlockResult.NotConfigured => "The robot controls are switched off, because no control password is set on this server.",
            _ => "Please sign in first.",
        };
    }

    private void Send(ControlAction action)
    {
        var result = ControlService.Send(user, sessionId, action);

        message = result.Outcome switch
        {
            ControlOutcome.Queued => null,
            ControlOutcome.AlreadyQueued => $"{action} is already waiting for the robot.",
            ControlOutcome.BlockedByStop => "A Stop is waiting for the robot, so Resume is not available yet.",
            ControlOutcome.Locked => "The controls are locked. Enter the control password again.",
            _ => "Please sign in first.",
        };
        snapshot = Store.GetSnapshot();
    }

    private void LockControls()
    {
        ControlService.Lock(user, sessionId);
        message = null;
    }

    // Only what the server knows. "Robot reports it is done" appears only after the robot itself said so.
    private static string StatusText(CommandStatus status) => status switch
    {
        CommandStatus.Pending => "Command queued",
        CommandStatus.Accepted => "Command received by robot (not yet reported as done)",
        CommandStatus.Running => "Command received by robot, now running",
        CommandStatus.Completed => "Robot reports command completed",
        CommandStatus.Expired => "Command expired",
        CommandStatus.Superseded => "Command replaced by a newer one",
        _ => status.ToString(),
    };

    private void OnStoreChanged() => _ = InvokeAsync(() =>
    {
        snapshot = Store.GetSnapshot();
        StateHasChanged();
    });

    public void Dispose()
    {
        Store.Changed -= OnStoreChanged;
        refresh?.Dispose();
        ControlService.Lock(user, sessionId); // closing or reloading the page ends this unlock
    }
}
