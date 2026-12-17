using System.Security.Claims;

namespace LibraryCatalog.Services;

public static class ClaimsPrincipalExtensions
{
    // Ідентифікатор поточного користувача Identity (claim NameIdentifier)
    public static string? GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier);
}
