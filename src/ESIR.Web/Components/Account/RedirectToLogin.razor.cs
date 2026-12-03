using Microsoft.AspNetCore.Components;

namespace ESIR.Web.Components.Account;

/// <summary>Sends a visitor who is not logged in to the login page, and back again afterwards.</summary>
public partial class RedirectToLogin
{
	protected override void OnInitialized()
	{
		var returnUrl = "/" + Navigation.ToBaseRelativePath(Navigation.Uri);
		Navigation.NavigateTo($"account/login?returnUrl={Uri.EscapeDataString(returnUrl)}", forceLoad: true);
	}
}
