using System.Security.Claims;
using ESIR.Web.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ESIR.Web.Components.Account;

/// <summary>
/// Builds the login cookie's claims as Identity normally does, and adds the person's display name as a
/// "display_name" claim. The header reads it from there, so showing the name costs no database query.
/// Accounts without a display name get no claim, and the header falls back to the email.
/// </summary>
public class DisplayNameClaimsFactory(UserManager<ApplicationUser> userManager, IOptions<IdentityOptions> options)
	: UserClaimsPrincipalFactory<ApplicationUser>(userManager, options)
{
	public const string ClaimType = "display_name";

	protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
	{
		var identity = await base.GenerateClaimsAsync(user);
		if (!string.IsNullOrWhiteSpace(user.DisplayName))
			identity.AddClaim(new Claim(ClaimType, user.DisplayName));
		return identity;
	}
}
