using ESIR.Web.Services;

namespace ESIR.Web.Tests;

public class RobotStoreTests
{
    private static (FakeClock clock, RobotStore store) Create()
    {
        var clock = new FakeClock();
        return (clock, new RobotStore(clock));
    }

    [Fact]
    public void The_six_emotions_are_still_delivered_as_emotion_commands_when_the_robot_is_not_stopped()
    {
        var (_, store) = Create();

        foreach (var emotion in new[] { "happy", "sad", "stressed", "angry", "tired", "bored" })
        {
            store.Enqueue(emotion);
            var command = store.NextForDevice(supportsControl: true)!;

            Assert.Equal("emotion", command.Type);
            Assert.Equal(emotion, command.Emotion);
            Assert.Null(command.Action);
        }
        Assert.Null(store.Enqueue("pause")); // only the six emotions are accepted
    }

    [Theory]
    [InlineData(ControlAction.Stop, "stop")]
    [InlineData(ControlAction.Resume, "resume")]
    public void A_control_command_is_repeated_until_the_robot_accepts_it_and_then_not_again(ControlAction action, string expected)
    {
        var (_, store) = Create();
        var queued = store.EnqueueControl(action).Command;

        var first = store.NextForDevice(supportsControl: true)!;
        Assert.Equal("control", first.Type);
        Assert.Equal(expected, first.Action);
        Assert.Equal(queued.Id, store.NextForDevice(true)!.Id); // at least once, so the robot must dedupe by id

        store.Report(queued.Id, CommandStatus.Accepted);
        Assert.Null(store.NextForDevice(true));
    }

    [Fact]
    public void Stop_has_priority_and_resume_is_refused_while_a_stop_is_waiting()
    {
        var (_, store) = Create();
        store.Enqueue("happy");
        store.EnqueueControl(ControlAction.Resume);

        var stop = store.EnqueueControl(ControlAction.Stop); // replaces the waiting Resume
        var resume = store.EnqueueControl(ControlAction.Resume); // refused while Stop waits

        Assert.Equal(ControlEnqueueKind.Queued, stop.Kind);
        Assert.Equal(ControlEnqueueKind.BlockedByStop, resume.Kind);
        Assert.Equal(stop.Command.Id, store.NextForDevice(true)!.Id);
    }

    [Fact]
    public void Emotions_are_held_after_the_robot_accepts_a_stop_and_released_after_it_accepts_a_resume()
    {
        var (_, store) = Create();
        var stop = store.EnqueueControl(ControlAction.Stop).Command;
        store.Report(stop.Id, CommandStatus.Accepted);

        store.Enqueue("happy");
        Assert.True(store.GetSnapshot().Stopped);
        Assert.Null(store.NextForDevice(true));

        var resume = store.EnqueueControl(ControlAction.Resume).Command;
        store.Report(resume.Id, CommandStatus.Accepted);
        store.Enqueue("sad");

        Assert.False(store.GetSnapshot().Stopped);
        Assert.Equal("sad", store.NextForDevice(true)!.Emotion);
    }

    [Fact]
    public void An_emotion_queued_before_a_stop_never_runs_afterwards()
    {
        var (_, store) = Create();
        store.Enqueue("happy");
        var stop = store.EnqueueControl(ControlAction.Stop).Command;
        Assert.Equal(CommandStatus.Superseded, store.GetSnapshot().LastCommand!.Status);

        store.Report(stop.Id, CommandStatus.Accepted);
        var resume = store.EnqueueControl(ControlAction.Resume).Command;
        store.Report(resume.Id, CommandStatus.Accepted);

        Assert.Null(store.NextForDevice(true));
    }

    [Fact]
    public void An_unaccepted_stop_expires_after_30_seconds_holds_nothing_and_cannot_be_revived()
    {
        var (clock, store) = Create();
        var stop = store.EnqueueControl(ControlAction.Stop).Command;

        clock.Advance(RobotStore.ControlLifetime + TimeSpan.FromSeconds(1));
        store.Enqueue("bored");

        Assert.Equal(CommandStatus.Expired, store.GetSnapshot().LastControl!.Status);
        Assert.Equal(ReportResult.NotActive, store.Report(stop.Id, CommandStatus.Accepted));
        Assert.False(store.GetSnapshot().Stopped);
        Assert.Equal("bored", store.NextForDevice(true)!.Emotion);
    }

    [Fact]
    public void A_control_command_only_becomes_completed_when_the_robot_reports_it_in_order()
    {
        var (_, store) = Create();
        var stop = store.EnqueueControl(ControlAction.Stop).Command;
        Assert.Equal(CommandStatus.Pending, store.GetSnapshot().LastControl!.Status); // nothing is "done" by itself

        Assert.Equal(ReportResult.InvalidStatus, store.Report(stop.Id, CommandStatus.Expired)); // server-only statuses
        Assert.Equal(ReportResult.InvalidStatus, store.Report(stop.Id, CommandStatus.Superseded));
        Assert.Equal(ReportResult.Ok, store.Report(stop.Id, CommandStatus.Accepted));
        Assert.Equal(ReportResult.Ok, store.Report(stop.Id, CommandStatus.Running));
        Assert.Equal(CommandStatus.Running, store.GetSnapshot().LastControl!.Status);
        Assert.Equal(ReportResult.Ok, store.Report(stop.Id, CommandStatus.Completed));
        Assert.Equal(ReportResult.InvalidStatus, store.Report(stop.Id, CommandStatus.Running)); // no going back
        Assert.Equal(CommandStatus.Completed, store.GetSnapshot().LastControl!.Status);
    }
}
