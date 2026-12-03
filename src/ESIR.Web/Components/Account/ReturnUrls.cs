namespace ESIR.Web.Components.Account;

public static class ReturnUrls
{
	/// <summary>
	/// Only addresses on this website are allowed after login or logout.
	/// This stops a link like /account/login?returnUrl=https://evil.example from sending people away.
	/// </summary>
	public static string Safe(string? url, string fallback) =>
		!string.IsNullOrEmpty(url) && url[0] == '/' && !url.StartsWith("//") && !url.StartsWith("/\\") && !url.Any(char.IsControl)
			? url
			: fallback;
}
