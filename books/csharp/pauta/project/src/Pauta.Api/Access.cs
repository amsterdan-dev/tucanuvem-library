using System.Net;
using System.Security.Claims;

static class Access
{
    public static void AddAccess(this IServiceCollection services)
    {
        services.AddAuthentication("Pauta").AddBearerToken("Pauta");
        services.AddAuthorizationBuilder().AddPolicy("encerrar", policy =>
            policy.RequireAuthenticatedUser().RequireRole("supervisor"));
    }

    public static void MapLab(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        app.MapPost("/laboratorio/sessoes/{perfil}", IResult (string perfil, HttpContext ctx) =>
        {
            var ip = ctx.Connection.RemoteIpAddress;
            if (ip is null || !IPAddress.IsLoopback(ip)
                || perfil is not ("leitor" or "supervisor"))
                return Results.NotFound();

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, perfil)], "Pauta");
            return Results.SignIn(new ClaimsPrincipal(identity), authenticationScheme: "Pauta");
        });
    }
}
