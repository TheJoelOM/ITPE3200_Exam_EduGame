using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.ViewModels;

/// <summary>
/// Form data for the registration page. Password must be at least 10 characters.
/// </summary>
public class RegisterViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 10)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password))]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
