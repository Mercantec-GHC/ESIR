namespace ESIR.Web.Components.Pages;

public partial class Progress
{
    private sealed record PlanStep(string Title, string Text);
    private sealed record Part(string Title, string Detail, string Status);
    private sealed record LayerRow(string Name, string Needs);
    private sealed record Reaction(string Trigger, string What, string Sensor, string Mood);
    private sealed record FeelingRow(string Feeling, string Robot, string Website);

    private readonly PlanStep[] _plan =
    [
        new("Agree.", "Decide the controls, the states and the body, and print a fit test."),
        new("Put it together.", "Join the firmware, the body and the public website."),
        new("Finish.", "In the last two or three days we test, write things down and rehearse."),
    ];

    // Update a status here only when it is true. "Implemented" means built, part of ESIR and tested by the team.
    private readonly Part[] _must =
    [
        new("Six feelings and robot reactions", "Happy, sad, stressed, angry, tired and bored. Each one gives a matching reaction on the robot, and the team has tested them.", "Implemented"),
        new("Faces, lights and blinking", "An animated face on the round display, RGB lights and blinking while ESIR is idle.", "Implemented"),
        new("Touch pads and Stop", "Touch pads for Pet, Breathe and Cheer me up, and a Stop pad that cancels what ESIR is doing.", "Implemented"),
        new("Website to robot over Wi-Fi", "A feeling picked on the website reaches the robot over Wi-Fi, and the robot answers. The team has tested this.", "Implemented"),
        new("Robot status feedback", "The robot is built to report \"running\" and \"completed\" back to the website. We still have to check this on the prototype before we call it working.", "In progress"),
        new("Password-protected Resume and Stop on the website", "A section on the Relax page where a logged-in person who knows the control password can queue Resume and Stop for the shared robot. Making the robot act on them is not part of V1: the Stop pad on the robot is enough for our demo.", "Implemented"),
        new("The website", "Pages about ESIR, the team and our progress, the feelings, and the Relax exercises.", "Implemented"),
        new("Accounts and My ESIR", "Create an account, log in, change your password and see your profile.", "Implemented"),
        new("The prototype and its shell", "An Arduino board with a touch and display carrier, inside a printed shell. It has no moving parts. We still have to check the fit and finish.", "In progress"),
    ];

    private readonly LayerRow[] _layers =
    [
        new("Hardware", "An Arduino MKR WiFi 1010 on an Arduino Opla IoT Carrier, which brings the touch pads, a motion sensor, a round display and RGB lights. The prototype sits in an enclosure and has no moving parts."),
        new("Firmware and states", "Arduino C++ with a loop that never waits, in parts for input, behaviour, drawing the face and the network. The robot is idle, showing a reaction, doing a breathing exercise or counting down."),
        new("Input and output", "Touch pads with debouncing (tap and hold), a face on the display and RGB lights. The motion sensor is not used yet."),
        new("Safety and power", "A Stop pad that always wins, soft lights, and no lights on after a restart."),
        new("Connection", "HTTP and JSON over Wi-Fi: the robot asks for commands and can post its status. Short timeouts, and command IDs so repeats are skipped."),
        new("Website", "Blazor Server on ASP.NET Core, with one shared command service. Accounts use ASP.NET Core Identity and a PostgreSQL database."),
        new("Body and tools", "A 3D-printed shell designed in CAD. PlatformIO for the firmware and a shared task board for planning."),
    ];

    private readonly string[] _doneWhen =
    [
        "Every touch pad gives the agreed response.",
        "All six feelings give matching feedback on the robot and on the website.",
        "The website shows confirmed progress and the offline state.",
        "The offline controls work, and old commands are ignored.",
        "The case fits, the power is steady, and repeated tests need no reset.",
    ];

    private readonly Reaction[] _reactions =
    [
        new("Touch or hold", "Pet it for a happy face or hearts, start a breathing exercise, or get a kind message.", "Built: the touch pads on the carrier", "happy"),
        new("Stop", "Cancels the activity and returns to quiet rest.", "Built: the Stop touch pad, which is the Stop we use in V1", "calm"),
        new("Pick it up", "Surprised eyes, then an attentive look.", "Planned for V2: the accelerometer", "surprised"),
        new("Shake it gently", "A dizzy animation and an LED pattern.", "Planned for V2: the accelerometer, with a limit and a cooldown", "confused"),
        new("Tilt left or right", "The eyes look in the direction of the tilt.", "Planned for V2: the accelerometer and the gyroscope", "neutral"),
        new("Leave it alone", "Slow blinking, then sleepy eyes.", "Planned for V2: a timer for how long nothing happens", "sleepy"),
    ];

    private readonly FeelingRow[] _feelings =
    [
        new("Happy", "A happy face with a caption and a rainbow of lights", "A happy face and \"I'm happy to see you!\""),
        new("Sad", "A sad face, then a kind message", "A sad face and \"I'm here with you.\""),
        new("Stressed", "A guided breathing exercise with a countdown and lights", "A face and \"Let's breathe together. In... and out.\""),
        new("Angry", "A countdown from 10 while the lights cool from red to blue, then a calm face", "A face and \"It's okay to feel this. Want to take a pause?\""),
        new("Tired", "A sleepy face with amber lights that dim, then a message to take a break", "A face and \"A short break might help. I'll wait with you.\""),
        new("Bored", "A silly face and sparkling lights", "A face and \"Let's find something fun to do!\""),
    ];

    private readonly string[] _v2 =
    [
        "Tilt, shake and pick-up detection",
        "Sleep and wake behaviour",
        "Finer gestures and smoother changes between faces",
        "Eye colour and brightness you can choose",
        "Recovery when something goes wrong, and clearer feedback",
        "Testing both versions of the Opla carrier",
        "A simple activity with a sequence of touches",
        "Extra feelings, if there is time",
    ];

    private readonly string[] _v3 =
    [
        "A second body with one moving head axis",
        "A microphone, only after privacy checks",
        "Voice replies through a laptop",
        "More sensors, gestures and games",
        "ESIRs you can customise",
    ];

    private int _total => _must.Length;
    private int _done => Count("Implemented");
    private int _inProgress => Count("In progress");
    private int _planned => Count("Planned");

    private static string BadgeClass(string status) => status switch
    {
        "Implemented" => "badge--done",
        "In progress" => "badge--inprogress",
        _ => ""
    };

    private int Count(string status) => _must.Count(p => p.Status == status);
}
