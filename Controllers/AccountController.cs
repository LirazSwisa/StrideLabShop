using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Models;
using StrideLabShop.Services;
using StrideLabShop.ViewModels;

namespace StrideLabShop.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;
    private readonly CartService _cartService;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AccountController(AppDbContext context, CartService cartService)
    {
        _context = context;
        _cartService = cartService;
    }

    // GET /Account/Register
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    // POST /Account/Register
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Emails are always stored in lowercase, so "Noa@x.com" and "noa@x.com" are the same account.
        var email = NormalizeEmail(model.Email);

        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email))
        {
            return EmailAlreadyExists(model);
        }

        var user = new User
        {
            FullName = model.FullName.Trim(),
            Email = email,
            Phone = model.Phone,
            Role = "Customer" // set by the server, never by the form
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

        _context.Users.Add(user);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException) when (_context.Users.Any(u => u.Email == email))
        {
            // Two requests registered the same email at the same moment: the unique index blocked the second.
            return EmailAlreadyExists(model);
        }

        await SignInUserAsync(user);

        TempData["SuccessMessage"] = $"Welcome to StrideLab, {user.FullName}! Your account was created.";
        return RedirectToAction("Index", "Home");
    }

    // GET /Account/Login?ReturnUrl=/Admin
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // POST /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        // Same message for an unknown email and a wrong password, so it doesn't reveal which one failed.
        if (user == null ||
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Incorrect email or password.");
            return View(model);
        }

        await SignInUserAsync(user);

        TempData["SuccessMessage"] = $"Welcome back, {user.FullName}!";

        // Only redirect inside our own site, so a crafted login link can't send users to an outside address.
        if (Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // POST only: a plain link or image on another site must not be able to log the user out.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();

        TempData["SuccessMessage"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }

    // Logged-in users without the required role are redirected here.
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // Used by both Login and Register: creates the login cookie, stores basic info in the session,
    // and moves the guest's cart into the user's cart.
    private async Task SignInUserAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role) // read by [Authorize(Roles = ...)] and User.IsInRole(...)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        HttpContext.Session.SetString("UserName", user.FullName);
        HttpContext.Session.SetString("LoginTime", DateTime.UtcNow.ToString("O")); // ISO 8601, UTC

        var movedEverything = await _cartService.MergeSessionCartToUserAsync(user.Id);
        if (!movedEverything)
        {
            TempData["Info"] = "Some cart quantities were lowered or removed because of limited stock.";
        }
    }

    private ViewResult EmailAlreadyExists(RegisterViewModel model)
    {
        ModelState.AddModelError(nameof(model.Email), "An account with this email already exists. Try logging in instead.");
        return View("Register", model);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
