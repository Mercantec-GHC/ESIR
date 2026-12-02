using ESIR.Web.Data.Entities;
using ESIR.Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ESIR.Web.Components.Account.Pages;

public partial class Register
{
	private const string EmailTaken = "This email cannot be used. If you already have an account, please log in.";

	[Inject] private UserManager<ApplicationUser> UserManager { get; set; } = default!;
	[Inject] private SignInManager<ApplicationUser> SignInManager { get; set; } = default!;
	[Inject] private NavigationManager Navigation { get; set; } = default!;
	[Inject] private ILogger<Register> Logger { get; set; } = default!;

	[CascadingParameter] private HttpContext HttpContext { get; set; } = default!;

	[SupplyParameterFromForm] private RegisterModel Input { get; set; } = default!;

	private List<string> errors = [];

	protected override void OnInitialized()
	{
		Input ??= new();

		if (HttpContext.User.Identity?.IsAuthenticated == true)
			Navigation.NavigateTo("/");
	}

	private async Task RegisterAsync()
	{
		// The email is also the user name. Identity hashes the password and never keeps the real one.
		// There is no email confirmation step (the site cannot send email yet): a new account is logged in at once.
		var email = Input.Email.Trim();
		var user = new ApplicationUser { UserName = email, Email = email, DisplayName = Input.DisplayName.Trim() };

		IdentityResult result;
		try
		{
			result = await UserManager.CreateAsync(user, Input.Password);
		}
		catch (DbUpdateException ex)
		{
			// Two registrations with the same email at the same moment: the unique database index (EmailIndex) refuses the second.
			// Nothing from the exception (and never the password) is shown or logged.
			Logger.LogWarning("Registration was refused by the database ({ExceptionType}).", ex.GetType().Name);
			errors = [EmailTaken];
			return;
		}

		if (!result.Succeeded)
		{
			errors = result.Errors
				.Select(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)
					? EmailTaken
					: e.Description)
				.Distinct()
				.ToList();
			return;
		}

		await SignInManager.SignInAsync(user, isPersistent: false);
		Navigation.NavigateTo("/", forceLoad: true);
	}
}
