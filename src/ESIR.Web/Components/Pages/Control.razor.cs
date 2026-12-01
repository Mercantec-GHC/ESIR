using ESIR.Web.Services;
using Microsoft.AspNetCore.Components;

namespace ESIR.Web.Components.Pages;

public partial class Control
{
    [Inject] private ControlPasswordService PasswordService { get; set; } = default!;

    private string password = string.Empty;
    private string? message;
    private bool unlocked;

    private void Unlock()
    {
        var result = PasswordService.Check(password);

        message = result switch
        {
            UnlockResult.Unlocked => null,
            UnlockResult.WrongPassword => "That password is not correct. Try again.",
            UnlockResult.TooManyTries => "Too many tries. Wait a minute and try again.",
            _ => null
        };

        if (result == UnlockResult.Unlocked)
        {
            unlocked = true;
        }

        password = string.Empty;
    }

    private void Send(string action)
    {
        message = null;
    }

    private void Lock()
    {
        unlocked = false;
        message = null;
    }
}
