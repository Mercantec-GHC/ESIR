using System.ComponentModel.DataAnnotations;

namespace ESIR.Web.Models;

/// <summary>
/// A display name is 2 to 50 characters after the spaces at both ends are removed, with no control characters
/// (such as line breaks or tabs). It does not have to be unique.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class DisplayNameRuleAttribute : ValidationAttribute
{
	public const int MinLength = 2;
	public const int MaxLength = 50;

	public DisplayNameRuleAttribute() : base("Please use 2 to 50 characters for your display name, without line breaks or special control characters.") { }

	public override bool IsValid(object? value)
	{
		// An empty value is left to [Required], which gives its own message.
		if (value is not string text || string.IsNullOrWhiteSpace(text))
			return true;

		var trimmed = text.Trim();
		return trimmed.Length is >= MinLength and <= MaxLength && !trimmed.Any(char.IsControl);
	}
}
