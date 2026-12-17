using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public record Factor(string Code);
public record Login(string User, string Password);

public static class Accounts
{
    public static void AddAccounts(this IServiceCollection services)
    {
        services.AddDbContext<Registry>((sp, options) =>
        {
            var dir = sp.GetRequiredService<IConfiguration>()["DataDir"] ?? "/state/student/data";
            Directory.CreateDirectory(dir);
            options.UseSqlite(new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(dir, "registry.db"), Pooling = false
            }.ToString());
        });
        services.AddIdentity<Member, IdentityRole>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.SignIn.RequireConfirmedEmail = true;
            o.Password.RequiredLength = 15;
            o.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<Registry>().AddDefaultTokenProviders();
        services.Configure<SecurityStampValidatorOptions>(o =>
            o.ValidationInterval = TimeSpan.Zero);
        services.AddSingleton<Mailbox>();
        services.AddAntiforgery(o =>
        {
            o.HeaderName = "X-CSRF";
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
    }

    public static async ValueTask<object?> Check(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var csrf = http.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await csrf.IsRequestValidAsync(http)) return Results.BadRequest();
        return await next(context);
    }

    public static void MapAccounts(this WebApplication app)
    {
        app.MapGet("/csrf", (HttpContext http, IAntiforgery csrf) =>
            Results.Ok(new { token = csrf.GetAndStoreTokens(http).RequestToken })).AllowAnonymous();

        var account = app.MapGroup("/conta")
            .AddEndpointFilter(Check);
        account.MapPost("/entrar", async Task<IResult> (Login login, SignInManager<Member> sign) =>
        {
            var result = await sign.PasswordSignInAsync(login.User, login.Password,
                isPersistent: false, lockoutOnFailure: true);
            if (result.RequiresTwoFactor) return Results.Accepted();
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
        account.MapPost("/fator", async (Factor input, SignInManager<Member> sign) =>
        {
            var result = await sign.TwoFactorAuthenticatorSignInAsync(input.Code,
                isPersistent: false, rememberClient: false);
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
        account.MapRecovery();
        account.MapPost("/sair", async (SignInManager<Member> sign) =>
        {
            await sign.SignOutAsync();
            return Results.NoContent();
        });
    }
}
