using System.ComponentModel.DataAnnotations;

namespace StrideLabShop.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    // The page the visitor wanted before being sent to Login (optional).
    public string? ReturnUrl { get; set; }
}
