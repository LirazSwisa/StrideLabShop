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
}
