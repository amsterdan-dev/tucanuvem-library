using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using System.Security.Cryptography;

// Visitante sintético. Não autentica contas reais.
static class Sessoes
{
    public static void Mapear(WebApplication app)
    {
        var selo = app.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("visita-v1");
        app.MapPost("/api/sessao", async (HttpContext ctx, IDistributedCache cache) =>
        {
            var id=Guid.NewGuid().ToString("N");
            await cache.SetStringAsync(id, "Bia", new DistributedCacheEntryOptions {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });
            ctx.Response.Cookies.Append("oficina", selo.Protect(id), new CookieOptions {
                Secure=true, HttpOnly=true, SameSite=SameSiteMode.Strict, Path="/api", MaxAge=TimeSpan.FromMinutes(5)
            });
            return Results.NoContent();
        });
        app.MapGet("/api/sessao", async (HttpContext ctx, IDistributedCache cache) =>
        {
            string id;
            try { id=selo.Unprotect(ctx.Request.Cookies["oficina"]??""); }
            catch(Exception e) when(e is CryptographicException or FormatException)
            { return Results.Text("selo", statusCode:401); }
            return await cache.GetStringAsync(id) is string nome ? Results.Text(nome) :
                Results.Text("registro", statusCode:401);
        });
    }
}
