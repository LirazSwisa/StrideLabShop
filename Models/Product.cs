using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StrideLabShop.Models;

public class Product
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(300)]
    public string ImageUrl { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    // Navigation properties are nullable because EF only fills them when asked to (e.g. with Include).
    public Category? Category { get; set; }

    [Range(0.01, 100000)]
    public decimal Price { get; set; }

    [Range(0.01, 100000)]
    public decimal? DiscountPrice { get; set; }

    // Discount dates are stored in UTC.
    public DateTime? DiscountStartDate { get; set; }

    public DateTime? DiscountEndDate { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    // Plain text, one "Label: value" pair per line.
    [StringLength(4000)]
    public string Specifications { get; set; } = string.Empty;

    // Hidden: temporarily not shown in the shop.
    public bool IsHidden { get; set; }

    // Soft delete: the row stays in the database so old orders can still point to it.
    public bool IsDeleted { get; set; }

    // [NotMapped] = calculated in C#, not a database column (so it can't be used inside a LINQ-to-SQL query).
    [NotMapped]
    public bool HasActiveDiscount
    {
        get
        {
            var now = DateTime.UtcNow;
            return DiscountPrice.HasValue
                && DiscountStartDate <= now
                && DiscountEndDate >= now;
        }
    }

    // The price the customer actually pays right now.
    [NotMapped]
    public decimal EffectivePrice => HasActiveDiscount ? DiscountPrice!.Value : Price;
}
