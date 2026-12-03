using System.ComponentModel.DataAnnotations;

namespace ESIR.Web.Models;

public class ChangePasswordModel
{
	[Required(ErrorMessage = "Please enter your current password."), DataType(DataType.Password)]
	public string CurrentPassword { get; set; } = "";

	[Required(ErrorMessage = "Please choose a new password."), DataType(DataType.Password)]
	public string NewPassword { get; set; } = "";

	[Required(ErrorMessage = "Please repeat the new password."), DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "The two passwords are not the same.")]
	public string ConfirmNewPassword { get; set; } = "";
}
