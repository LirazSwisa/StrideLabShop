using StrideLabShop.Models;

namespace StrideLabShop.ViewModels;

// Everything the home page needs: the products to show, plus the current filter
// values so the filter form can be redrawn exactly as the visitor left it.
public class CatalogViewModel
{
    public List<ProductCardViewModel> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();

    // All visible products in the shop, regardless of the filters below.
    public int TotalActiveProductsCount { get; set; }

    public string? SearchQuery { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool InStockOnly { get; set; }
    public bool OnSaleOnly { get; set; }
    public string SortBy { get; set; } = "default";
}
