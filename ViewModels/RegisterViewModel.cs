using System.ComponentModel.DataAnnotations;

namespace StrideLabShop.ViewModels;

// There is deliberately no Role property here: otherwise a visitor could add
// "Role=Admin" to the submitted form and register as an administrator.
public class RegisterViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(256, ErrorMessage = "Email cannot be longer than 256 characters.")]
    public string Email { get; set; } = string.Empty;

    // Israeli mobile or landline, dashes optional: 052-555-0111, 0525550111, 03-555-0111, +972-52-555-0111
    [Required(ErrorMessage = "Please enter your phone number.")]
    [RegularExpression(@"^(0|\+972-?)([23489]|5[0-9]|7[0-9])-?[0-9]{3}-?[0-9]{4}$",
        ErrorMessage = "Please enter a valid phone number, e.g. 052-555-0111.")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a password.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 100 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare("Password", ErrorMessage = "The passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
