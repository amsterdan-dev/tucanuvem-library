using System.Security.Claims;

namespace Shop.Api.Ordering;

internal static class ShoppingSession
{
    private const string GuestCookie = "shop.guest";

    public static Guid? Buyer(HttpContext context) =>
        Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string Owner(HttpContext context, bool create = false)
    {
        if (Buyer(context) is { } id) return Account(id);
        if (Guest(context) is { } existing) return existing;
        if (!create) return "";
        var key = Guid.NewGuid();
        context.Response.Cookies.Append(GuestCookie, key.ToString("N"), CookieOptions(context));
        return $"guest:{key:N}";
    }

    public static string Account(Guid id) => $"buyer:{id:N}";

    public static string? Guest(HttpContext context) =>
        Guid.TryParseExact(context.Request.Cookies[GuestCookie], "N", out var key) ? $"guest:{key:N}" : null;

    public static void ClearGuest(HttpContext context) => context.Response.Cookies.Delete(GuestCookie, CookieOptions(context));

    private static bool RequireSecure(HttpContext context)
    {
        var environment = context.RequestServices.GetRequiredService<IHostEnvironment>();
        var local = environment.IsDevelopment() || environment.IsEnvironment("Testing");
        return !local || context.Request.IsHttps;
    }

    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        Secure = RequireSecure(context),
        SameSite = SameSiteMode.Lax,
        Path = "/",
        MaxAge = TimeSpan.FromDays(14)
    };
}
