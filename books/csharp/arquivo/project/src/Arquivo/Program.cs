using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Logging.AddFilter("Trail", LogLevel.Information);
builder.Services.AddAccounts();
builder.Services.AddAccessTokens();
builder.Services.AddCors(options => options.AddPolicy("panel", policy =>
    policy.WithOrigins("https://painel.arquivo.test")
        .WithMethods("GET", "POST")
        .WithHeaders("Content-Type", "X-CSRF")
        .AllowCredentials()));
var protection = builder.Services.AddDataProtection().SetApplicationName("Arquivo.v1");
if (builder.Configuration["KeyDir"] is { } path)
    protection.PersistKeysToFileSystem(new DirectoryInfo(path));
builder.Services.AddSingleton<IAuthorizationHandler, PaperHandler>();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "__Host-Arquivo";
    o.Cookie.Path = "/";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    o.SlidingExpiration = false;
    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = 403;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser().Build());

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Registry>();
    db.Database.EnsureCreated();
    if (!db.Papers.Any()) Cabinet.Seed(db);
}
if (args is ["invite-demo"] && app.Environment.IsEnvironment("Lab"))
{
    using var scope = app.Services.CreateScope();
    var manager = scope.ServiceProvider.GetRequiredService<UserManager<Member>>();
    var member = new Member
    {
        Id = "ana", UserName = "ana", Email = "ana@example.invalid", EmailConfirmed = true
    };
    var password = File.ReadAllText("/exchange/login").Trim();
    if (!(await manager.CreateAsync(member, password)).Succeeded)
        throw new InvalidOperationException("Falha ao preparar convite de laboratório");
    return;
}
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    if (!ctx.Request.IsHttps && (ctx.Request.Path.StartsWithSegments("/conta") ||
        ctx.Request.Path.StartsWithSegments("/api") ||
        ctx.Request.Path == "/csrf" || ctx.Request.Path.StartsWithSegments("/documentos")))
    {
        ctx.Response.StatusCode = 400;
        return;
    }
    await next();
});
app.UseRouting();
app.UseMiddleware<Trail>();
app.UseCors("panel");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/pronto", () => Results.Ok(new { service = "arquivo" })).AllowAnonymous();
app.MapGet("/eu", () => Results.Ok(new { authenticated = true }));
app.MapAccounts();
app.MapGroup("/documentos").MapPapers();
app.MapGroup("/api/documentos").RequireAuthorization("reader").MapPapers(bearer: true);
app.Run();

public partial class Program;
