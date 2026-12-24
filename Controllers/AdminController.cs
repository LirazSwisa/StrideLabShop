using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace StrideLabShop.Controllers;

// Temporary (Phase 3): one page that proves the role check works. The real admin area comes in Phase 4.
// [Authorize] on the class protects every action in it, on the server.
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
