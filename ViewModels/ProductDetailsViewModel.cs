namespace StrideLabShop.ViewModels;

public class ProductDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Specifications { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal EffectivePrice { get; set; }
    public bool HasActiveDiscount { get; set; }
    public DateTime? DiscountEndDate { get; set; }
    public int StockQuantity { get; set; }
    public int TotalSold { get; set; }
}
