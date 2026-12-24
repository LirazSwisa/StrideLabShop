using System.ComponentModel.DataAnnotations;

namespace StrideLabShop.Models;

public class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User? User { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    [Range(0, 1000000)]
    public decimal TotalAmount { get; set; }

    [Required]
    [StringLength(20)]
    [RegularExpression("^(Pending|Processing|Shipped|Delivered)$")]
    public string Status { get; set; } = "Pending";

    // No default "Paid": the checkout code must set the result explicitly.
    [Required]
    [StringLength(20)]
    [RegularExpression("^(Paid|Failed)$")]
    public string PaymentStatus { get; set; } = string.Empty;

    // Unique per checkout attempt, so submitting the same checkout twice cannot create two orders.
    [Required]
    [StringLength(64)]
    public string CheckoutToken { get; set; } = string.Empty;

    // Navigation: one order has many order items.
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
