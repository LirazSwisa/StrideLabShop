using System.Security.Claims;

namespace StrideLabShop.Services;

public static class ClaimsPrincipalExtensions
{
    // The logged-in user's id, read from the login cookie. Null for guests.
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        return int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }
}
