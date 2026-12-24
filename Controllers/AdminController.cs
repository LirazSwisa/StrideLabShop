using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Models;
using StrideLabShop.ViewModels;

namespace StrideLabShop.Controllers;

// [Authorize] on the class protects every action in it, on the server.
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const string PlaceholderImage = "/images/products/placeholder.svg";

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public AdminController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment; // gives us the location of the wwwroot folder
    }

    // ---------- Dashboard ----------

    // GET /Admin
    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            ActiveProducts = await _context.Products.CountAsync(p => !p.IsHidden && !p.IsDeleted),
            OutOfStockProducts = await _context.Products.CountAsync(p => p.StockQuantity == 0 && !p.IsDeleted),
            TotalOrders = await _context.Orders.CountAsync(),
            RegisteredCustomers = await _context.Users.CountAsync(u => u.Role == "Customer")
        };

        return View(model);
    }

    // ---------- Products ----------

    // GET /Admin/Products
    public async Task<IActionResult> Products()
    {
        var products = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.Id)
            .ToListAsync();

        return View(products);
    }

    // GET /Admin/CreateProduct
    [HttpGet]
    public async Task<IActionResult> CreateProduct()
    {
        await LoadCategoriesAsync();
        return View(new ProductFormViewModel());
    }

    // POST /Admin/CreateProduct
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(ProductFormViewModel model)
    {
        await CheckCategoryExistsAsync(model);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View(model);
        }

        var product = new Product();
        await CopyFormToProductAsync(model, product);

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"\"{product.Name}\" was created.";
        return RedirectToAction(nameof(Products));
    }

    // GET /Admin/EditProduct/5
    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await FindProductAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        await LoadCategoriesAsync();
        return View(new ProductFormViewModel
        {
            Name = product.Name,
            CategoryId = product.CategoryId,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            Description = product.Description,
            Specifications = product.Specifications,
            ImageUrl = product.ImageUrl,
            DiscountPrice = product.DiscountPrice,
            DiscountStartDate = product.DiscountStartDate,
            DiscountEndDate = product.DiscountEndDate,
            IsHidden = product.IsHidden
        });
    }

    // POST /Admin/EditProduct/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(int id, ProductFormViewModel model)
    {
        var product = await FindProductAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        await CheckCategoryExistsAsync(model);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View(model);
        }

        await CopyFormToProductAsync(model, product);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"\"{product.Name}\" was updated.";
        return RedirectToAction(nameof(Products));
    }

    // POST /Admin/ToggleHideProduct/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHideProduct(int id)
    {
        var product = await FindProductAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        product.IsHidden = !product.IsHidden;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = product.IsHidden
            ? $"\"{product.Name}\" is now hidden from the shop."
            : $"\"{product.Name}\" is now visible in the shop.";
        return RedirectToAction(nameof(Products));
    }

    // POST /Admin/DeleteProduct/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await FindProductAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        // Soft delete: the row stays in the database, so old orders can still show this product.
        product.IsDeleted = true;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"\"{product.Name}\" was deleted.";
        return RedirectToAction(nameof(Products));
    }

    // ---------- Orders ----------

    // GET /Admin/Orders
    public async Task<IActionResult> Orders()
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return View(orders);
    }

    // GET /Admin/OrderDetails/5
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    // POST /Admin/UpdateOrderStatus
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int id, string? status)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        // The dropdown only offers valid values, but a request can be edited, so the server checks too.
        if (!Order.AllowedStatuses.Contains(status))
        {
            TempData["ErrorMessage"] = "Please choose a valid order status.";
            return RedirectToAction(nameof(OrderDetails), new { id });
        }

        order.Status = status!;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Order #{order.Id} is now {order.Status}.";
        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    // ---------- Helpers ----------

    // Deleted products can't be edited, hidden or deleted again.
    private Task<Product?> FindProductAsync(int id)
    {
        return _context.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
    }

    // Fills the category dropdown.
    private async Task LoadCategoriesAsync()
    {
        var categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
        ViewBag.Categories = new SelectList(categories, nameof(Category.Id), nameof(Category.Name));
    }

    private async Task CheckCategoryExistsAsync(ProductFormViewModel model)
    {
        if (model.CategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.Id == model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Please choose a category from the list.");
        }
    }

    // Shared by Create and Edit. Only called after validation, so the required values are not null.
    private async Task CopyFormToProductAsync(ProductFormViewModel model, Product product)
    {
        product.Name = model.Name.Trim();
        product.CategoryId = model.CategoryId!.Value;
        product.Price = model.Price!.Value;
        product.StockQuantity = model.StockQuantity!.Value;
        product.Description = model.Description.Trim();
        product.Specifications = model.Specifications?.Trim() ?? string.Empty;
        product.IsHidden = model.IsHidden;

        // An empty discount price means "no discount", so the dates are cleared as well.
        product.DiscountPrice = model.DiscountPrice;
        product.DiscountStartDate = model.DiscountPrice.HasValue ? model.DiscountStartDate : null;
        product.DiscountEndDate = model.DiscountPrice.HasValue ? model.DiscountEndDate : null;

        // An uploaded file wins over the path field; with neither, use the placeholder.
        product.ImageUrl = model.ImageFile != null
            ? await SaveImageAsync(model.ImageFile)
            : model.ImageUrl ?? PlaceholderImage;
    }

    private async Task<string> SaveImageAsync(IFormFile file)
    {
        // A random name: never trust the file name sent by the browser, and never overwrite an existing image.
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var path = Path.Combine(_environment.WebRootPath, "images", "products", fileName);

        await using var stream = System.IO.File.Create(path);
        await file.CopyToAsync(stream);

        return $"/images/products/{fileName}";
    }
}
