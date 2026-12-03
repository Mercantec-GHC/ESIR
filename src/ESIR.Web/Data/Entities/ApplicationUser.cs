using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ESIR.Web.Data.Entities;

public class ApplicationUser : IdentityUser
{
	/// <summary>
	/// The name ESIR shows for this person. It is only a label: the email stays the login.
	/// Empty for accounts made before display names existed.
	/// </summary>
	[MaxLength(50)]
	public string? DisplayName { get; set; }
}
