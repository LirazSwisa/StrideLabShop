using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Models;
using StrideLabShop.ViewModels;

namespace StrideLabShop.Services;

// What we remember about each product in a cart. Prices are never stored: they always come from the database.
public record CartLine(int ProductId, int Quantity);

// All cart logic in one place. A guest's cart is JSON in the session; a logged-in user's cart is in the
// CartItems table. Only LoadLinesAsync and SaveQuantityAsync (at the bottom) know the difference.
public class CartService
{
    private const string SessionKey = "Cart";

    private readonly AppDbContext _context;
    private readonly HttpContext _httpContext;

    public CartService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContext = httpContextAccessor.HttpContext!;
    }

    private int? CurrentUserId => _httpContext.User.GetUserId();

    // The cart with live prices and stock. Items that can no longer be bought are removed,
    // quantities above the stock are lowered, and Notices explains each change.
    public async Task<CartViewModel> GetCartAsync()
    {
        var lines = await LoadLinesAsync(CurrentUserId);
        var products = await LoadProductsAsync(lines);
        var cart = new CartViewModel();

        foreach (var line in lines)
        {
            var product = products.GetValueOrDefault(line.ProductId);

            if (product == null || !CanBeBought(product))
            {
                await SaveQuantityAsync(CurrentUserId, line.ProductId, 0);
                cart.Notices.Add($"{product?.Name ?? "A product"} is no longer available and was removed from your cart.");
                continue;
            }

            var quantity = line.Quantity;
            if (quantity > product.StockQuantity)
            {
                quantity = product.StockQuantity;
                await SaveQuantityAsync(CurrentUserId, product.Id, quantity);
                cart.Notices.Add($"Only {quantity} of {product.Name} left in stock, so the quantity was lowered.");
            }

            cart.Items.Add(new CartItemViewModel
            {
                ProductId = product.Id,
                Name = product.Name,
                ImageUrl = product.ImageUrl,
                Price = product.Price,
                UnitPrice = product.EffectivePrice,
                HasActiveDiscount = product.HasActiveDiscount,
                StockQuantity = product.StockQuantity,
                Quantity = quantity
            });
        }

        return cart;
    }

    // Total number of units, for the badge in the navbar. Only reads, never changes the cart.
    public async Task<int> GetItemCountAsync()
    {
        var lines = await LoadLinesAsync(CurrentUserId);
        var products = await LoadProductsAsync(lines);

        return lines
            .Where(l => products.TryGetValue(l.ProductId, out var product) && CanBeBought(product))
            .Sum(l => Math.Min(l.Quantity, products[l.ProductId].StockQuantity));
    }

    // Adds to whatever is already in the cart.
    public async Task<(bool Success, string Message)> AddAsync(int productId, int quantity)
    {
        var product = await FindProductAsync(productId);
        if (product == null || !CanBeBought(product))
        {
            return (false, "Sorry, this product is not available right now.");
        }

        if (quantity < 1)
        {
            return (false, "Quantity must be at least 1.");
        }

        var inCart = await GetQuantityAsync(CurrentUserId, productId);
        if (quantity > product.StockQuantity - inCart)
        {
            var alreadyInCart = inCart > 0 ? $" and you already have {inCart} in your cart" : "";
            return (false, $"Only {product.StockQuantity} of {product.Name} in stock{alreadyInCart}.");
        }

        await SaveQuantityAsync(CurrentUserId, productId, inCart + quantity);
        return (true, $"{product.Name} was added to your cart.");
    }

    // Replaces the quantity of a product that is already in the cart.
    public async Task<(bool Success, string Message)> UpdateQuantityAsync(int productId, int quantity)
    {
        var product = await FindProductAsync(productId);
        if (product == null || !CanBeBought(product) || await GetQuantityAsync(CurrentUserId, productId) == 0)
        {
            return (false, "This product is not in your cart anymore.");
        }

        if (quantity < 1 || quantity > product.StockQuantity)
        {
            return (false, $"Quantity of {product.Name} must be between 1 and {product.StockQuantity}.");
        }

        await SaveQuantityAsync(CurrentUserId, productId, quantity);
        return (true, "Your cart was updated.");
    }

    public Task RemoveAsync(int productId)
    {
        return SaveQuantityAsync(CurrentUserId, productId, 0);
    }

    // Moves a guest's cart into the user's cart after login or registration.
    // The user id is a parameter because HttpContext.User is still the guest until the next request.
    // Returns false if some items could not be moved in full because of stock.
    public async Task<bool> MergeSessionCartToUserAsync(int userId)
    {
        var guestLines = await LoadLinesAsync(null);
        var products = await LoadProductsAsync(guestLines);
        var movedEverything = true;

        foreach (var line in guestLines)
        {
            var product = products.GetValueOrDefault(line.ProductId);
            if (product == null || !CanBeBought(product))
            {
                movedEverything = false;
                continue;
            }

            var wanted = await GetQuantityAsync(userId, product.Id) + line.Quantity;
            if (wanted > product.StockQuantity)
            {
                wanted = product.StockQuantity;
                movedEverything = false;
            }

            await SaveQuantityAsync(userId, product.Id, wanted);
        }

        _httpContext.Session.Remove(SessionKey);
        return movedEverything;
    }

    // ---------- Products ----------

    private static bool CanBeBought(Product product)
    {
        return !product.IsHidden && !product.IsDeleted && product.StockQuantity > 0;
    }

    private Task<Product?> FindProductAsync(int productId)
    {
        return _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
    }

    private Task<Dictionary<int, Product>> LoadProductsAsync(List<CartLine> lines)
    {
        var ids = lines.Select(l => l.ProductId).ToList();
        return _context.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
    }

    // ---------- Storage: session for guests (userId is null), database for users ----------

    private async Task<int> GetQuantityAsync(int? userId, int productId)
    {
        var lines = await LoadLinesAsync(userId);
        return lines.FirstOrDefault(l => l.ProductId == productId)?.Quantity ?? 0;
    }

    private async Task<List<CartLine>> LoadLinesAsync(int? userId)
    {
        if (userId == null)
        {
            var json = _httpContext.Session.GetString(SessionKey);
            return json == null ? [] : JsonSerializer.Deserialize<List<CartLine>>(json)!;
        }

        var items = await _context.CartItems.AsNoTracking()
            .Where(ci => ci.UserId == userId)
            .OrderBy(ci => ci.Id)
            .ToListAsync();

        // Normally one row per product; two simultaneous clicks could create two, so they are added together.
        return items
            .GroupBy(ci => ci.ProductId)
            .Select(g => new CartLine(g.Key, g.Sum(ci => ci.Quantity)))
            .ToList();
    }

    // Quantity 0 removes the product from the cart.
    private async Task SaveQuantityAsync(int? userId, int productId, int quantity)
    {
        if (userId == null)
        {
            var lines = await LoadLinesAsync(null);
            var index = lines.FindIndex(l => l.ProductId == productId);

            if (index >= 0 && quantity > 0)
            {
                lines[index] = new CartLine(productId, quantity);
            }
            else if (index >= 0)
            {
                lines.RemoveAt(index);
            }
            else if (quantity > 0)
            {
                lines.Add(new CartLine(productId, quantity));
            }

            _httpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(lines));
            return;
        }

        var rows = await _context.CartItems
            .Where(ci => ci.UserId == userId && ci.ProductId == productId)
            .ToListAsync();

        if (quantity == 0)
        {
            _context.CartItems.RemoveRange(rows);
        }
        else if (rows.Count == 0)
        {
            _context.CartItems.Add(new CartItem { UserId = userId.Value, ProductId = productId, Quantity = quantity });
        }
        else
        {
            rows[0].Quantity = quantity;
            _context.CartItems.RemoveRange(rows.Skip(1));
        }

        await _context.SaveChangesAsync();
    }
}
