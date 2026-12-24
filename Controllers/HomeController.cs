using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Models;
using StrideLabShop.ViewModels;

namespace StrideLabShop.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    // ASP.NET Core passes in the AppDbContext registered in Program.cs.
    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    // The parameters are filled from the URL, e.g. /?searchQuery=garmin&sortBy=price_asc
    public async Task<IActionResult> Index(
        string? searchQuery,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        bool inStockOnly = false,
        bool onSaleOnly = false,
        string? sortBy = "default")
    {
        // Step 1: load every visible product from the database.
        var activeProducts = await _context.Products
            .AsNoTracking() // read-only, so EF doesn't need to track changes
            .Include(p => p.Category)
            .Where(p => !p.IsHidden && !p.IsDeleted)
            .OrderBy(p => p.Id)
            .ToListAsync();

        // Step 2: units sold per product, counting paid orders only (any delivery status).
        var soldByProductId = await _context.OrderItems
            .Where(oi => oi.Order!.PaymentStatus == "Paid")
            .GroupBy(oi => oi.ProductId)
            .Select(g => new { ProductId = g.Key, TotalSold = g.Sum(oi => oi.Quantity) })
            .ToDictionaryAsync(x => x.ProductId, x => x.TotalSold);

        // Step 3: filter in C#. EffectivePrice and HasActiveDiscount are calculated
        // properties, not database columns, so SQLite cannot filter by them.
        IEnumerable<Product> filtered = activeProducts;

        searchQuery = searchQuery?.Trim();
        if (!string.IsNullOrEmpty(searchQuery))
        {
            filtered = filtered.Where(p =>
                ContainsText(p.Name, searchQuery) ||
                ContainsText(p.Category!.Name, searchQuery) ||
                ContainsText(p.Description, searchQuery) ||
                ContainsText(p.Specifications, searchQuery));
        }

        if (categoryId.HasValue)
        {
            filtered = filtered.Where(p => p.CategoryId == categoryId);
        }

        if (minPrice.HasValue)
        {
            filtered = filtered.Where(p => p.EffectivePrice >= minPrice);
        }

        if (maxPrice.HasValue)
        {
            filtered = filtered.Where(p => p.EffectivePrice <= maxPrice);
        }

        if (inStockOnly)
        {
            filtered = filtered.Where(p => p.StockQuantity > 0);
        }

        if (onSaleOnly)
        {
            filtered = filtered.Where(p => p.HasActiveDiscount);
        }

        // Step 4: convert each Product to the ViewModel the card displays.
        var cards = filtered.Select(p => new ProductCardViewModel
        {
            Id = p.Id,
            Name = p.Name,
            ImageUrl = p.ImageUrl,
            CategoryName = p.Category!.Name,
            Price = p.Price,
            EffectivePrice = p.EffectivePrice,
            HasActiveDiscount = p.HasActiveDiscount,
            DiscountEndDate = p.DiscountEndDate,
            StockQuantity = p.StockQuantity,
            TotalSold = soldByProductId.GetValueOrDefault(p.Id) // 0 if never sold
        });

        // Step 5: sort. Ties keep the original order.
        switch (sortBy)
        {
            case "price_asc":
                cards = cards.OrderBy(c => c.EffectivePrice);
                break;
            case "price_desc":
                cards = cards.OrderByDescending(c => c.EffectivePrice);
                break;
            case "popularity":
                cards = cards.OrderByDescending(c => c.TotalSold);
                break;
            default:
                sortBy = "default"; // also covers unknown values typed into the URL
                break;
        }

        var model = new CatalogViewModel
        {
            Products = cards.ToList(),
            Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync(),
            TotalActiveProductsCount = activeProducts.Count,
            SearchQuery = searchQuery,
            CategoryId = categoryId,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            InStockOnly = inStockOnly,
            OnSaleOnly = onSaleOnly,
            SortBy = sortBy
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private static bool ContainsText(string text, string search)
    {
        return text.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
