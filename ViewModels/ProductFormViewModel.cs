using System.ComponentModel.DataAnnotations;

namespace StrideLabShop.ViewModels;

// Used by both the Create and the Edit product forms.
// Numbers are nullable so that an empty field gives our "Please enter..." message instead of becoming 0.
public class ProductFormViewModel : IValidatableObject
{
    public const int MaxDiscountDays = 7;

    private const int MaxImageBytes = 2 * 1024 * 1024; // 2 MB

    // SVG uploads are not allowed because an SVG file can contain JavaScript.
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    [Required(ErrorMessage = "Please enter a product name.")]
    [StringLength(120, ErrorMessage = "Name cannot be longer than 120 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Please enter a price.")]
    [Range(0.01, 100000, ErrorMessage = "Price must be between ₪0.01 and ₪100,000.")]
    [Display(Name = "Price (₪)")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Please enter the stock quantity.")]
    [Range(0, 100000, ErrorMessage = "Stock must be between 0 and 100,000.")]
    [Display(Name = "Stock quantity")]
    public int? StockQuantity { get; set; }

    [Required(ErrorMessage = "Please enter a description.")]
    [StringLength(2000, ErrorMessage = "Description cannot be longer than 2,000 characters.")]
    public string Description { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "Specifications cannot be longer than 4,000 characters.")]
    public string? Specifications { get; set; }

    [StringLength(300, ErrorMessage = "Image path cannot be longer than 300 characters.")]
    [RegularExpression(@"^/images/[A-Za-z0-9/_\-]+\.(svg|png|jpg|jpeg|webp)$",
        ErrorMessage = "Use a path inside this site, e.g. /images/products/my-shoe.png")]
    [Display(Name = "Image path")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Upload image")]
    public IFormFile? ImageFile { get; set; }

    [Range(0.01, 100000, ErrorMessage = "Discount price must be greater than 0.")]
    [Display(Name = "Discount price (₪)")]
    public decimal? DiscountPrice { get; set; }

    [Display(Name = "Starts (UTC)")]
    public DateTime? DiscountStartDate { get; set; }

    [Display(Name = "Ends (UTC)")]
    public DateTime? DiscountEndDate { get; set; }

    [Display(Name = "Hide from the shop")]
    public bool IsHidden { get; set; }

    // Rules that involve more than one field, or the uploaded file.
    // ASP.NET Core calls this automatically once all the attributes above have passed.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DiscountPrice.HasValue)
        {
            if (DiscountPrice >= Price)
            {
                yield return new ValidationResult("Discount price must be lower than the regular price.", [nameof(DiscountPrice)]);
            }

            if (DiscountStartDate == null)
            {
                yield return new ValidationResult("Please choose when the discount starts.", [nameof(DiscountStartDate)]);
            }

            if (DiscountEndDate == null)
            {
                yield return new ValidationResult("Please choose when the discount ends.", [nameof(DiscountEndDate)]);
            }

            if (DiscountEndDate <= DiscountStartDate)
            {
                yield return new ValidationResult("The end date must be after the start date.", [nameof(DiscountEndDate)]);
            }
            else if (DiscountEndDate - DiscountStartDate > TimeSpan.FromDays(MaxDiscountDays))
            {
                yield return new ValidationResult($"A discount can last {MaxDiscountDays} days at most.", [nameof(DiscountEndDate)]);
            }
        }

        if (ImageFile != null)
        {
            var extension = Path.GetExtension(ImageFile.FileName).ToLowerInvariant();

            if (!AllowedImageExtensions.Contains(extension))
            {
                yield return new ValidationResult("Only JPG, PNG and WebP images are allowed.", [nameof(ImageFile)]);
            }
            else if (ImageFile.Length == 0 || ImageFile.Length > MaxImageBytes)
            {
                yield return new ValidationResult("The image must not be empty or larger than 2 MB.", [nameof(ImageFile)]);
            }
        }
    }
}
