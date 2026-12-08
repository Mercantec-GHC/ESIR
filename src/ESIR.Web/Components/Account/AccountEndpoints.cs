using System.Security.Claims;
using ESIR.Web.Data.Entities;
using ESIR.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ESIR.Web.Components.Account;

public static class AccountEndpoints
{
	public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
	{
		// Signing out must happen in a normal HTTP request (it changes a cookie), and only as a POST.
		// Reading the form makes ASP.NET Core check the anti-forgery token, so another website cannot log you out.
		app.MapPost("/account/logout", async (SignInManager<ApplicationUser> signInManager, RobotControlService robotControl, ClaimsPrincipal user, [FromForm] string? returnUrl) =>
		{
			robotControl.LockAll(user); // logging out ends the robot control unlock in every session
			await signInManager.SignOutAsync();
			return TypedResults.LocalRedirect(ReturnUrls.Safe(returnUrl, "/"));
		});

		return app;
	}
}
