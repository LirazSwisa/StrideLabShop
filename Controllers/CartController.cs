using Microsoft.AspNetCore.Mvc;
using StrideLabShop.Services;

namespace StrideLabShop.Controllers;

// Open to guests as well. The rules (stock limits, availability, storage) are in CartService.
public class CartController : Controller
{
    private readonly CartService _cartService;

    public CartController(CartService cartService)
    {
        _cartService = cartService;
    }

    // GET /Cart
    public async Task<IActionResult> Index()
    {
        return View(await _cartService.GetCartAsync());
    }

    // POST /Cart/Add
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        SetMessage(await _cartService.AddAsync(productId, quantity));

        // Only redirect inside our own site, never to an outside address.
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/Cart");
    }

    // POST /Cart/BuyNow
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyNow(int productId, int quantity = 1)
    {
        var result = await _cartService.AddAsync(productId, quantity);
        if (!result.Success)
        {
            SetMessage(result);
            return RedirectToAction(nameof(Index));
        }

        // Guests are sent to Login first, and come back to checkout with their cart.
        return RedirectToAction("Index", "Checkout");
    }

    // POST /Cart/UpdateQuantity
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
    {
        SetMessage(await _cartService.UpdateQuantityAsync(productId, quantity));
        return RedirectToAction(nameof(Index));
    }

    // POST /Cart/Remove
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        await _cartService.RemoveAsync(productId);

        TempData["SuccessMessage"] = "The product was removed from your cart.";
        return RedirectToAction(nameof(Index));
    }

    private void SetMessage((bool Success, string Message) result)
    {
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
    }
}
