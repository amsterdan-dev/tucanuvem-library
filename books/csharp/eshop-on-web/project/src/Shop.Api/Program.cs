using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Shop.Api;
using Shop.Api.Accounts;
using Shop.Api.Catalog;
using Shop.Api.Ordering;
using Shop.Api.Persistence;
using Shop.Api.Notifications;
using Shop.Api.Telemetry;
using Shop.Application.Checkout;
using Shop.Application.Ordering;

var task = args.FirstOrDefault() is "migrate" or "seed-demo" or "bootstrap-admin" ? args[0] : null;
var builder = WebApplication.CreateBuilder(task is null ? args : args[1..]);
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 32 * 1024);
builder.Services.AddDbContext<ShopDb>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var connection = new NpgsqlConnectionStringBuilder(configuration.GetConnectionString("Shop")
        ?? throw new InvalidOperationException("Configure ConnectionStrings__Shop."));
    if (SecretFile.Read(configuration["Shop:DatabasePasswordFile"]) is { } password)
        connection.Password = password;
    options.UseNpgsql(connection.ConnectionString);
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<Shopping>();
builder.Services.AddScoped<ICheckoutStore, CheckoutStore>();
builder.Services.AddScoped<PlaceOrder>();
builder.Services.AddScoped<IOrderStore, OrderStore>();
builder.Services.AddScoped<OrderLifecycle>();
builder.Services.AddScoped<CatalogStock>();
builder.Services.AddScoped<AccountMailer>();
builder.Services.AddScoped<IShopMailer, ShopMailer>();
builder.Services.AddScoped<OrderNoticeDispatcher>();
builder.Services.AddHostedService<OrderNoticeWorker>();
builder.Services.AddHostedService<ReservationExpiry>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict);
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "eShop API";
        document.Servers = [new OpenApiServer { Url = "/" }];
        return Task.CompletedTask;
    });
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("account", context => RateLimitPartition.GetFixedWindowLimiter(
        TrustedClientAddress.Partition(context),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Shop:AccountRequestsPerMinute", 60), Window = TimeSpan.FromMinutes(1) }));
});

var local = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing");
var secureCookies = local ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
var keys = builder.Services.AddDataProtection().SetApplicationName("modern-eshop");
if (builder.Configuration["Shop:DataProtectionPath"] is { Length: > 0 } path)
    keys.PersistKeysToFileSystem(new DirectoryInfo(path));
builder.Services.AddIdentityCore<IdentityUser<Guid>>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;
    options.Lockout.MaxFailedAccessAttempts = 5;
}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<ShopDb>().AddSignInManager().AddDefaultTokenProviders();
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
}).AddIdentityCookies(options =>
{
    options.ApplicationCookie!.Configure(cookie =>
    {
        cookie.Cookie.Name = "shop.session";
        cookie.Cookie.HttpOnly = true;
        cookie.Cookie.SameSite = SameSiteMode.Lax;
        cookie.Cookie.SecurePolicy = secureCookies;
        cookie.ExpireTimeSpan = TimeSpan.FromHours(8);
        cookie.SlidingExpiration = true;
    });
    options.TwoFactorUserIdCookie!.Configure(cookie =>
    {
        cookie.Cookie.Name = "shop.mfa";
        cookie.Cookie.SecurePolicy = secureCookies;
    });
});
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = local && builder.Environment.IsEnvironment("Testing")
        ? TimeSpan.Zero : TimeSpan.FromMinutes(5);
    options.OnRefreshingPrincipal = context =>
    {
        if (context.CurrentPrincipal?.HasClaim("amr", "mfa") == true &&
            context.NewPrincipal?.Identity is ClaimsIdentity identity)
            identity.AddClaim(new Claim("amr", "mfa"));
        return Task.CompletedTask;
    };
});
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(2));
builder.Services.AddAuthorization(options => options.AddPolicy("ManageCatalog",
    policy => policy.RequireRole("CatalogAdmin").RequireClaim("amr", "mfa")));
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF";
    options.Cookie.Name = "shop.csrf";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = secureCookies;
});
builder.Services.AddHealthChecks().AddCheck<DatabaseHealth>("postgres", tags: ["ready"]);
var telemetry = builder.Services.AddOpenTelemetry().ConfigureResource(resource => resource.AddService("eshop-api"));
telemetry.WithTracing(traces =>
{
    traces.AddAspNetCoreInstrumentation().AddSource(ShopTelemetry.SourceName);
    if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is { Length: > 0 }) traces.AddOtlpExporter();
});
telemetry.WithMetrics(metrics =>
{
    metrics.AddAspNetCoreInstrumentation().AddRuntimeInstrumentation().AddMeter(ShopTelemetry.MeterName);
    if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is { Length: > 0 }) metrics.AddOtlpExporter();
});

if (!local && builder.Configuration.GetValue<bool>("Shop:SandboxPayments"))
    throw new InvalidOperationException("Sandbox payments require Development or Testing.");

var app = builder.Build();
if (task is not null)
{
    await DatabaseTasks.Run(app, task);
    return;
}

// The gateway is the sole public ingress when this option is enabled.
if (app.Configuration.GetValue<bool>("Shop:HttpsTerminatedAtGateway"))
{
    if (!Uri.TryCreate(app.Configuration["Shop:PublicOrigin"], UriKind.Absolute, out var origin)
        || origin.Scheme != Uri.UriSchemeHttps)
        throw new InvalidOperationException("TLS termination requires an HTTPS public origin.");
    app.Use((context, next) =>
    {
        context.Request.Scheme = Uri.UriSchemeHttps;
        return next(context);
    });
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<TrustedClientAddress>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
if (local) app.MapOpenApi();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = x => x.Tags.Contains("ready") });

var api = app.MapGroup("/api").AddEndpointFilter(async (invocation, next) =>
{
    var ctx = invocation.HttpContext;
    ctx.Response.Headers.CacheControl = "no-store";
    try
    {
        if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method))
            await ctx.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(ctx);
        return await next(invocation);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.Problem("A sessão do formulário expirou. Recarregue e tente de novo.", statusCode: 400);
    }
    catch (ShopException error)
    {
        return Results.Problem(error.Message, statusCode: error.Status);
    }
    catch (DbUpdateConcurrencyException)
    {
        return Results.Problem("Os dados mudaram durante a operação. Recarregue e tente de novo.", statusCode: 409);
    }
});
api.MapAccounts();
api.MapCatalog();
api.MapOrdering();
app.Run();

public partial class Program;
