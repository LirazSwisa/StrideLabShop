namespace StrideLabShop.ViewModels;

public class CartViewModel
{
    public List<CartItemViewModel> Items { get; set; } = new();

    // Explains items that were removed or lowered because of availability.
    public List<string> Notices { get; set; } = new();

    public decimal Total => Items.Sum(i => i.LineTotal);
}

public class CartItemViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }     // regular price
    public decimal UnitPrice { get; set; } // what the customer pays now
    public bool HasActiveDiscount { get; set; }
    public int StockQuantity { get; set; }
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}
