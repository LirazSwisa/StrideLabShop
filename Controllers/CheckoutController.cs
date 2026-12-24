using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Models;
using StrideLabShop.Services;
using StrideLabShop.ViewModels;

namespace StrideLabShop.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly AppDbContext _context;
    private readonly CartService _cartService;

    public CheckoutController(AppDbContext context, CartService cartService)
    {
        _context = context;
        _cartService = cartService;
    }

    private int UserId => User.GetUserId()!.Value; // never null here because of [Authorize]

    // GET /Checkout
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cartService.GetCartAsync();
        if (CartNeedsAttention(cart))
        {
            return RedirectToAction("Index", "Cart");
        }

        return await CheckoutPageAsync(new CheckoutViewModel { CheckoutToken = Guid.NewGuid().ToString() }, cart);
    }

    // POST /Checkout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model)
    {
        // 1. Idempotency: this checkout was already completed (double click, refresh, back button).
        var existingOrderId = await FindOrderIdAsync(model.CheckoutToken);
        if (existingOrderId != null)
        {
            return RedirectToConfirmation(existingOrderId.Value);
        }

        // 2. The cart, with prices from the database. Nothing about prices is taken from the form.
        var cart = await _cartService.GetCartAsync();
        if (CartNeedsAttention(cart))
        {
            return RedirectToAction("Index", "Cart");
        }

        if (!ModelState.IsValid)
        {
            return await CheckoutPageAsync(model, cart);
        }

        // A discount may have ended, or the cart changed in another tab. Never charge an amount the customer didn't see.
        if (model.DisplayedTotal != cart.Total)
        {
            ModelState.AddModelError(string.Empty, "Your order total has changed. Please review it and pay again.");
            return await CheckoutPageAsync(model, cart);
        }

        // 3. Payment comes first, so a declined card never touches the stock or the cart.
        if (!SimulatePayment(model.CardNumber))
        {
            // Clear the card fields so the customer can try another card.
            ModelState.Remove(nameof(model.CardNumber));
            ModelState.Remove(nameof(model.Cvv));
            model.CardNumber = model.Cvv = string.Empty;

            ModelState.AddModelError(string.Empty, "Your payment was declined. You were not charged. Please try another card.");
            return await CheckoutPageAsync(model, cart);
        }

        return await PlaceOrderAsync(model);
    }

    // Everything here is saved together or not at all.
    private async Task<IActionResult> PlaceOrderAsync(CheckoutViewModel model)
    {
        // SQLite allows one write transaction at a time, so a second checkout waits here until the first
        // one is finished, and then sees the updated stock. Leaving this method without Commit = rollback.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Check again: an identical request may have finished while this one was waiting.
        var existingOrderId = await FindOrderIdAsync(model.CheckoutToken);
        if (existingOrderId != null)
        {
            return RedirectToConfirmation(existingOrderId.Value);
        }

        var cartItems = await _context.CartItems
            .Include(ci => ci.Product)
            .Where(ci => ci.UserId == UserId)
            .ToListAsync();

        if (cartItems.Count == 0)
        {
            TempData["Info"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        var order = new Order
        {
            UserId = UserId,
            OrderDate = DateTime.UtcNow,
            Status = "Pending",
            PaymentStatus = "Paid",
            CheckoutToken = model.CheckoutToken
        };

        foreach (var item in cartItems)
        {
            var product = item.Product!;

            if (product.IsHidden || product.IsDeleted || product.StockQuantity < item.Quantity)
            {
                TempData["ErrorMessage"] = $"{product.Name} is no longer available in the quantity you chose. Your order was not placed.";
                return RedirectToAction("Index", "Cart");
            }

            product.StockQuantity -= item.Quantity;

            order.OrderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                UnitPriceAtPurchase = product.EffectivePrice // a copy, so later price changes don't affect this order
            });
        }

        order.TotalAmount = order.OrderItems.Sum(oi => oi.UnitPriceAtPurchase * oi.Quantity);

        _context.Orders.Add(order);
        _context.CartItems.RemoveRange(cartItems);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        // Shown once on the confirmation page. The Orders table has no address column.
        TempData["ShippingAddress"] = model.ShippingAddress;

        // Post/Redirect/Get: refreshing the confirmation page doesn't submit the form again.
        return RedirectToConfirmation(order.Id);
    }

    // ---------- Helpers ----------

    // Pretends to be a payment provider: every card is accepted, except numbers ending in 0000.
    private static bool SimulatePayment(string cardNumber)
    {
        return !cardNumber.EndsWith("0000");
    }

    // Only this user's orders, so a token can never lead to somebody else's order.
    private async Task<int?> FindOrderIdAsync(string? checkoutToken)
    {
        return await _context.Orders
            .Where(o => o.CheckoutToken == checkoutToken && o.UserId == UserId)
            .Select(o => (int?)o.Id)
            .FirstOrDefaultAsync();
    }

    // True if the customer must look at the cart before paying: it is empty, or items were just removed or lowered.
    private bool CartNeedsAttention(CartViewModel cart)
    {
        if (cart.Notices.Count > 0)
        {
            TempData["ErrorMessage"] = string.Join(" ", cart.Notices);
            return true;
        }

        if (cart.Items.Count == 0)
        {
            TempData["Info"] = "Your cart is empty.";
            return true;
        }

        return false;
    }

    // Fills in everything the page displays, then shows it.
    private async Task<IActionResult> CheckoutPageAsync(CheckoutViewModel model, CartViewModel cart)
    {
        var user = await _context.Users.AsNoTracking().FirstAsync(u => u.Id == UserId);

        model.Cart = cart;
        model.CustomerName = user.FullName;
        model.CustomerEmail = user.Email;
        model.CustomerPhone = user.Phone;

        // Without Remove, the hidden field would keep the old submitted value.
        ModelState.Remove(nameof(model.DisplayedTotal));
        model.DisplayedTotal = cart.Total;

        return View("Index", model);
    }

    private IActionResult RedirectToConfirmation(int orderId)
    {
        return RedirectToAction("Confirmation", "Orders", new { id = orderId });
    }
}
