using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StrideLabShop.ViewModels;

public class CheckoutViewModel : IValidatableObject
{
    // ---------- Shown on the page. [BindNever] = never read from the submitted form ----------

    [BindNever]
    public CartViewModel Cart { get; set; } = new();

    [BindNever]
    public string CustomerName { get; set; } = string.Empty;

    [BindNever]
    public string CustomerEmail { get; set; } = string.Empty;

    [BindNever]
    public string CustomerPhone { get; set; } = string.Empty;

    // ---------- Hidden fields ----------

    // Identifies this checkout attempt, so submitting it twice creates only one order.
    [Required(ErrorMessage = "Your checkout page has expired. Please open checkout again from your cart.")]
    [StringLength(64)]
    public string CheckoutToken { get; set; } = string.Empty;

    // The total the customer saw. Never used as the price, only to detect that the real total has changed.
    public decimal DisplayedTotal { get; set; }

    // ---------- Filled in by the customer. The card details are never saved ----------

    [Required(ErrorMessage = "Please enter a shipping address.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Shipping address must be between 5 and 200 characters.")]
    [Display(Name = "Shipping address")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the name on the card.")]
    [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters.")]
    [Display(Name = "Name on card")]
    public string CardholderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the card number.")]
    [RegularExpression(@"^([0-9]{4} ?){3}[0-9]{4}$", ErrorMessage = "Card number must have 16 digits.")]
    [Display(Name = "Card number")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the expiry date.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])/[0-9]{2}$", ErrorMessage = "Use the format MM/YY.")]
    [Display(Name = "Expiry (MM/YY)")]
    public string Expiry { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the CVV.")]
    [RegularExpression(@"^[0-9]{3,4}$", ErrorMessage = "CVV must have 3 or 4 digits.")]
    [DataType(DataType.Password)]
    [Display(Name = "CVV")]
    public string Cvv { get; set; } = string.Empty;

    // Runs after the attributes above have passed, so Expiry is known to look like MM/YY.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var month = int.Parse(Expiry[..2]);
        var year = 2000 + int.Parse(Expiry[3..]);

        // A card is valid until the end of its expiry month.
        if (new DateTime(year, month, 1).AddMonths(1) <= DateTime.UtcNow)
        {
            yield return new ValidationResult("This card has expired.", [nameof(Expiry)]);
        }
    }
}
