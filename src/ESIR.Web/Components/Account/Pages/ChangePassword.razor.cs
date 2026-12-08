using ESIR.Web.Data.Entities;
using ESIR.Web.Models;
using ESIR.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;

namespace ESIR.Web.Components.Account.Pages;

public partial class ChangePassword
{
	[Inject] private UserManager<ApplicationUser> UserManager { get; set; } = default!;
	[Inject] private SignInManager<ApplicationUser> SignInManager { get; set; } = default!;
	[Inject] private RobotControlService RobotControl { get; set; } = default!;

	[CascadingParameter] private HttpContext HttpContext { get; set; } = default!;

	[SupplyParameterFromForm] private ChangePasswordModel Input { get; set; } = default!;

	private List<string> errors = [];
	private bool done;

	protected override void OnInitialized() => Input ??= new();

	private async Task ChangeAsync()
	{
		var user = await UserManager.GetUserAsync(HttpContext.User);
		if (user is null)
		{
			errors = ["Please log in again."];
			return;
		}

		var result = await UserManager.ChangePasswordAsync(user, Input.CurrentPassword, Input.NewPassword);
		if (!result.Succeeded)
		{
			// A wrong current password and a new password that breaks the rules both come back here as plain messages.
			errors = result.Errors.Select(e => e.Description).ToList();
			return;
		}

		// A new password ends the robot control unlock in every session of this person.
		RobotControl.LockAll(HttpContext.User);

		// Identity renews the security stamp, which would end every login. This renews the cookie of this browser only.
		await SignInManager.RefreshSignInAsync(user);
		errors = [];
		done = true;
		Input = new();
	}
}
