namespace StrideLabShop.ViewModels;

// The reply sent to the browser as JSON.
public class AssistantViewModel
{
    public string Answer { get; set; } = string.Empty;

    // "Live AI" or "Catalog Smart Mode": tells the visitor who wrote the answer.
    public string Mode { get; set; } = string.Empty;

    public List<AssistantProductViewModel> Products { get; set; } = new();
}

// One product card inside the chat. Always filled from the database, never from the AI's text.
public class AssistantProductViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal EffectivePrice { get; set; }
    public decimal Price { get; set; }
    public bool HasActiveDiscount { get; set; }
    public int StockQuantity { get; set; }
    public string DetailsUrl { get; set; } = string.Empty;
}
