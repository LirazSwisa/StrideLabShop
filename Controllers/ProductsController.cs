using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.ViewModels;

namespace StrideLabShop.Controllers;

public class ProductsController : Controller
{
    private readonly AppDbContext _context;

    public ProductsController(AppDbContext context)
    {
        _context = context;
    }

    // GET /Products/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsHidden && !p.IsDeleted);

        if (product == null)
        {
            return NotFound();
        }

        var totalSold = await _context.OrderItems
            .Where(oi => oi.ProductId == id && oi.Order!.PaymentStatus == "Paid")
            .SumAsync(oi => oi.Quantity);

        var model = new ProductDetailsViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Specifications = product.Specifications,
            ImageUrl = product.ImageUrl,
            CategoryName = product.Category!.Name,
            Price = product.Price,
            EffectivePrice = product.EffectivePrice,
            HasActiveDiscount = product.HasActiveDiscount,
            DiscountEndDate = product.DiscountEndDate,
            StockQuantity = product.StockQuantity,
            TotalSold = totalSold
        };

        return View(model);
    }

    // Temporary (Phase 2): "Add to Cart" and "Buy Now" both post here until the real cart exists.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult PurchaseComingSoon(string? returnUrl)
    {
        // TempData survives exactly one redirect, so the banner shows once.
        TempData["Info"] = "Shopping cart and checkout will be enabled next.";

        // Only redirect inside our own site, never to an outside address.
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
