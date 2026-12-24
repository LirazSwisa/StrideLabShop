using System.ComponentModel.DataAnnotations;

namespace StrideLabShop.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    // Copied from the product at checkout, so later price changes don't alter old orders.
    [Range(0, 100000)]
    public decimal UnitPriceAtPurchase { get; set; }
}
