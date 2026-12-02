using ESIR.Web.Data.Entities;
using ESIR.Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;

namespace ESIR.Web.Components.Account.Pages;

public partial class Login
{
	[Inject] private SignInManager<ApplicationUser> SignInManager { get; set; } = default!;
	[Inject] private NavigationManager Navigation { get; set; } = default!;

	[CascadingParameter] private HttpContext HttpContext { get; set; } = default!;

	[SupplyParameterFromForm] private LoginModel Input { get; set; } = default!;
	[SupplyParameterFromQuery] private string? ReturnUrl { get; set; }

	private string? error;

	protected override void OnInitialized()
	{
		Input ??= new();

		// Someone who is already logged in has no use for this page.
		if (HttpContext.User.Identity?.IsAuthenticated == true)
			Navigation.NavigateTo(ReturnUrls.Safe(ReturnUrl, "/"));
	}

	private async Task LogInAsync()
	{
		// The email is also the user name. lockoutOnFailure: five wrong passwords lock the account for a while (see Program.cs).
		var result = await SignInManager.PasswordSignInAsync(Input.Email.Trim(), Input.Password, isPersistent: false, lockoutOnFailure: true);

		if (result.Succeeded)
		{
			Navigation.NavigateTo(ReturnUrls.Safe(ReturnUrl, "/"), forceLoad: true);
			return;
		}

		// The same message for an unknown email and a wrong password, so nobody can find out who has an account.
		error = result.IsLockedOut
			? "Too many wrong tries. Please wait a few minutes and try again."
			: "Wrong email or password.";
	}
}
