namespace ESIR.Web.Services;

/// <summary>
/// Where a command stands. The robot reports Accepted, Running and Completed. The server sets Pending, Expired and Superseded.
/// </summary>
public enum CommandStatus { Pending, Accepted, Running, Completed, Expired, Superseded }

/// <summary>The two remote controls for the shared ESIR robot. There is no Pause.</summary>
public enum ControlAction { Resume, Stop }

/// <summary>A feeling picked on the website. Anyone may send one.</summary>
public sealed record RobotCommand(
    Guid Id,
    string Emotion,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    CommandStatus Status);

/// <summary>Resume or Stop. Only a signed-in person with the control password may queue one (see RobotControlService).</summary>
public sealed record ControlCommand(
    Guid Id,
    ControlAction Action,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    CommandStatus Status);

/// <summary>
/// What the robot receives from GET commands/next. One shape for both kinds, so the robot reads "type" first:
/// "emotion" fills "emotion" and leaves "action" null; "control" fills "action" ("resume" or "stop") and leaves "emotion" empty.
/// </summary>
public sealed record DeviceCommand(
    Guid Id,
    string Type,
    string Emotion,
    string? Action,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    CommandStatus Status);

/// <param name="SupportsControl">True when the robot's latest poll said it understands control commands.</param>
public sealed record RobotSnapshot(
    bool Connected,
    DateTimeOffset? LastSeen,
    RobotCommand? LastCommand,
    ControlCommand? LastControl = null,
    bool SupportsControl = false,
    bool Stopped = false);

public enum ControlEnqueueKind { Queued, AlreadyQueued, BlockedByStop }

public sealed record ControlEnqueueResult(ControlEnqueueKind Kind, ControlCommand Command);

public enum ReportResult { Ok, UnknownCommand, InvalidStatus, NotActive }

/// <summary>
/// In-memory state shared by the website and the Arduino endpoints.
/// Nothing is stored on disk. Restarting the app clears everything.
///
/// There are two separate slots: the last feeling and the last control command. Rules for control commands:
/// - Stop wins. A new Stop replaces a waiting Resume, and a Resume is refused while a Stop is still waiting.
/// - Asking again for the command that is already waiting returns that command, so nothing is queued twice.
/// - A waiting control command is delivered before a waiting feeling, and only to a robot that says it supports control.
/// - A command the robot has not accepted in time expires.
///
/// Stop and feelings: when the robot reports that it accepted a Stop, the store remembers "stopped" and does not
/// hand out feelings until the robot accepts a Resume. A feeling that was waiting when the Stop was queued or accepted
/// is dropped (Superseded), so it cannot run later. Without a Stop, feelings behave exactly as before.
/// "Stopped" is only the server's memory of what the robot reported. It is lost when the app restarts and can differ
/// from the real robot after a restart of the app or of the robot. Accepted does not mean the robot has finished.
/// </summary>
public sealed class RobotStore(TimeProvider clock)
{
    public static readonly string[] Emotions =
        ["happy", "sad", "stressed", "angry", "tired", "bored"];

    private static readonly TimeSpan OfflineAfter = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan CommandLifetime = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan ControlLifetime = TimeSpan.FromSeconds(30);

    private readonly object _gate = new();
    private RobotCommand? _last;
    private ControlCommand? _control;
    private DateTimeOffset? _lastSeen;
    private bool _supportsControl;
    private bool _stopped;

    /// <summary>Raised after any change so the UI can refresh.</summary>
    public event Action? Changed;

    public RobotSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            ExpireIfNeeded();
            return new RobotSnapshot(IsConnected(), _lastSeen, _last, _control, _supportsControl, _stopped);
        }
    }

    /// <summary>Queues a command. The newest command replaces an older one that is still pending.</summary>
    public RobotCommand? Enqueue(string emotion)
    {
        var id = emotion.Trim().ToLowerInvariant();
        if (!Emotions.Contains(id)) return null;

        RobotCommand cmd;
        lock (_gate)
        {
            var now = clock.GetUtcNow();
            cmd = new RobotCommand(Guid.NewGuid(), id, now, now + CommandLifetime, CommandStatus.Pending);
            _last = cmd;
        }
        Changed?.Invoke();
        return cmd;
    }

    /// <summary>
    /// Queues Resume or Stop. This method does not check who is asking: callers must go through RobotControlService,
    /// which requires a signed-in person with an unlocked control gate.
    /// </summary>
    public ControlEnqueueResult EnqueueControl(ControlAction action)
    {
        ControlEnqueueResult result;
        lock (_gate)
        {
            ExpireIfNeeded();

            if (_control is { Status: CommandStatus.Pending } waiting)
            {
                if (waiting.Action == action)
                    return new ControlEnqueueResult(ControlEnqueueKind.AlreadyQueued, waiting);

                // Resume never overrides a Stop that the robot has not received yet.
                if (waiting.Action == ControlAction.Stop)
                    return new ControlEnqueueResult(ControlEnqueueKind.BlockedByStop, waiting);

                // A waiting Resume is replaced by the new Stop.
            }

            var now = clock.GetUtcNow();
            var cmd = new ControlCommand(Guid.NewGuid(), action, now, now + ControlLifetime, CommandStatus.Pending);
            _control = cmd;
            if (action == ControlAction.Stop) DropWaitingEmotion();
            result = new ControlEnqueueResult(ControlEnqueueKind.Queued, cmd);
        }
        Changed?.Invoke();
        return result;
    }

    /// <summary>
    /// Called by the Arduino. Counts as a heartbeat. Returns null when nothing is waiting.
    /// A control command is only handed to a robot that says it supports control, because the current firmware
    /// reports every command it receives as completed, even one it cannot carry out.
    /// </summary>
    public DeviceCommand? NextForDevice(bool supportsControl = false)
    {
        DeviceCommand? result = null;
        lock (_gate)
        {
            _lastSeen = clock.GetUtcNow();
            _supportsControl = supportsControl;
            ExpireIfNeeded();

            if (supportsControl && _control is { Status: CommandStatus.Pending } control)
                result = new DeviceCommand(control.Id, "control", "", control.Action.ToString().ToLowerInvariant(),
                    control.CreatedAt, control.ExpiresAt, control.Status);
            else if (!_stopped && _last is { Status: CommandStatus.Pending } emotion)
                result = new DeviceCommand(emotion.Id, "emotion", emotion.Emotion, null,
                    emotion.CreatedAt, emotion.ExpiresAt, emotion.Status);
        }
        Changed?.Invoke();
        return result;
    }

    /// <summary>
    /// Called by the Arduino to confirm a step. Feelings accept any status, as before.
    /// For Resume and Stop the robot may only report accepted, running or completed, never go backwards,
    /// and cannot revive a command that already expired or was replaced.
    /// </summary>
    public ReportResult Report(Guid id, CommandStatus status)
    {
        ReportResult result;
        lock (_gate)
        {
            _lastSeen = clock.GetUtcNow();
            ExpireIfNeeded();

            if (_control is not null && _control.Id == id)
            {
                if (status is not (CommandStatus.Accepted or CommandStatus.Running or CommandStatus.Completed))
                    result = ReportResult.InvalidStatus;
                else if (_control.Status is CommandStatus.Expired or CommandStatus.Superseded)
                    result = ReportResult.NotActive;
                else if (status < _control.Status)
                    result = ReportResult.InvalidStatus;
                else
                {
                    _control = _control with { Status = status };
                    // The robot has taken the command: hold feelings after a Stop, release them after a Resume.
                    _stopped = _control.Action == ControlAction.Stop;
                    if (_stopped) DropWaitingEmotion();
                    result = ReportResult.Ok;
                }
            }
            else if (_last is not null && _last.Id == id)
            {
                _last = _last with { Status = status };
                result = ReportResult.Ok;
            }
            else
            {
                result = ReportResult.UnknownCommand;
            }
        }
        Changed?.Invoke();
        return result;
    }

    // Call inside the lock. A feeling that was waiting before a Stop must not run after it.
    private void DropWaitingEmotion()
    {
        if (_last is { Status: CommandStatus.Pending } waiting)
            _last = waiting with { Status = CommandStatus.Superseded };
    }

    private bool IsConnected() => _lastSeen is { } seen && clock.GetUtcNow() - seen < OfflineAfter;

    private void ExpireIfNeeded()
    {
        var now = clock.GetUtcNow();
        if (_last is { Status: CommandStatus.Pending } c && now > c.ExpiresAt)
            _last = c with { Status = CommandStatus.Expired };
        if (_control is { Status: CommandStatus.Pending } k && now > k.ExpiresAt)
            _control = k with { Status = CommandStatus.Expired };
    }
}
