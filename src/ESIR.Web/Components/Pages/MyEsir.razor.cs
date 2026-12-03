using ESIR.Web.Data.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;

namespace ESIR.Web.Components.Pages;

public partial class MyEsir
{
	[Inject] private UserManager<ApplicationUser> UserManager { get; set; } = default!;

	[CascadingParameter] private HttpContext HttpContext { get; set; } = default!;

	private string email = "";
	private string displayName = "";

	protected override async Task OnInitializedAsync()
	{
		// Only the person who is logged in: the account comes from their own login cookie, never from the address or a form.
		var user = await UserManager.GetUserAsync(HttpContext.User);
		email = user?.Email ?? "Not available";
		// Accounts made before display names existed have none yet.
		displayName = string.IsNullOrWhiteSpace(user?.DisplayName) ? "Not set yet" : user.DisplayName;
	}
}
