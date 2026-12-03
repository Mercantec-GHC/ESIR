using System.ComponentModel.DataAnnotations;

namespace ESIR.Web.Models;

public class RegisterModel
{
	[Required(ErrorMessage = "Please enter a display name."), DisplayNameRule]
	public string DisplayName { get; set; } = "";

	[Required(ErrorMessage = "Please enter your email."), EmailAddress(ErrorMessage = "Please enter a valid email address.")]
	public string Email { get; set; } = "";

	[Required(ErrorMessage = "Please choose a password."), DataType(DataType.Password)]
	public string Password { get; set; } = "";

	[Required(ErrorMessage = "Please repeat the password."), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The two passwords are not the same.")]
	public string ConfirmPassword { get; set; } = "";
}
