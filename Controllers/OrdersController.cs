using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Models;
using StrideLabShop.Services;

namespace StrideLabShop.Controllers;

// The customer's own orders. (Admins manage everyone's orders in AdminController.)
[Authorize]
public class OrdersController : Controller
{
    private readonly AppDbContext _context;

    public OrdersController(AppDbContext context)
    {
        _context = context;
    }

    // GET /Orders
    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();

        var orders = await _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return View(orders);
    }

    // GET /Orders/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var order = await FindOwnOrderAsync(id);
        return order == null ? NotFound() : View(order);
    }

    // GET /Orders/Confirmation/5
    public async Task<IActionResult> Confirmation(int id)
    {
        var order = await FindOwnOrderAsync(id);
        return order == null ? NotFound() : View(order);
    }

    // Changing the id in the URL to someone else's order gives 404, exactly like an order that doesn't exist.
    private Task<Order?> FindOwnOrderAsync(int id)
    {
        var userId = User.GetUserId();

        return _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);
    }
}
