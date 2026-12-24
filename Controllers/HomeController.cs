using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Models;

namespace StrideLabShop.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    // ASP.NET Core passes in the AppDbContext registered in Program.cs.
    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Temporary (Phase 1): proves that the database connection and seeding work.
        ViewBag.ProductCount = await _context.Products.CountAsync(p => !p.IsHidden && !p.IsDeleted);
        return View();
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
}
