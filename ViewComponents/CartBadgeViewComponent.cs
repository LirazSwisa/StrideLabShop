using Microsoft.AspNetCore.Mvc;
using StrideLabShop.Services;

namespace StrideLabShop.ViewComponents;

// A small piece of page with its own logic: the layout uses it on every page,
// so the controllers don't each have to load the cart count.
public class CartBadgeViewComponent : ViewComponent
{
    private readonly CartService _cartService;

    public CartBadgeViewComponent(CartService cartService)
    {
        _cartService = cartService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        return View(await _cartService.GetItemCountAsync());
    }
}
