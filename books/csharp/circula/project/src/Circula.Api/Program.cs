using Circula.Api;
using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Infrastructure;
using Circula.Infrastructure.Catalog;
using Circula.Infrastructure.Circulation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var development = builder.Environment.IsDevelopment();
var connection = builder.Configuration.GetConnectionString("Circula")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Circula.");

var authority = builder.Configuration["Auth:Authority"];
var audience = builder.Configuration["Auth:Audience"];
if (!development && (!Uri.TryCreate(authority, UriKind.Absolute, out var issuer) ||
    issuer.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(audience)))
{
    throw new InvalidOperationException("Configure Auth:Authority HTTPS e Auth:Audience.");
}

builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.AllowDuplicateProperties = false);
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<CirculaDb>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<IBookStore, PostgresBookStore>();
builder.Services.AddScoped<ILoanStore, PostgresLoanStore>();
builder.Services.AddScoped<CatalogUseCases>();
builder.Services.AddScoped<CirculationUseCases>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        if (!development)
        {
            options.Authority = authority;
            options.Audience = audience;
            options.MapInboundClaims = false;
            options.TokenValidationParameters.RoleClaimType = builder.Configuration["Auth:RoleClaim"] ?? "role";
        }
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("circulation-write", policy => policy.RequireRole("librarian"));

if (development)
{
    builder.Services.AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            };
            return Task.CompletedTask;
        });
        options.AddOperationTransformer((operation, context, _) =>
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IAllowAnonymous>().Any() ||
                !metadata.OfType<IAuthorizeData>().Any())
            {
                return Task.CompletedTask;
            }

            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });

            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Credencial ausente ou inválida." });
            if (metadata.OfType<IAuthorizeData>().Any(item => item.Policy == "circulation-write"))
            {
                operation.Responses.TryAdd("403", new OpenApiResponse { Description = "A role librarian é necessária." });
            }

            return Task.CompletedTask;
        });
    });
}

builder.Services.AddHealthChecks().AddCheck<DatabaseReadiness>(
    "database", timeout: TimeSpan.FromSeconds(3));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
if (development)
    app.MapOpenApi().RequireAuthorization();
app.MapCatalog(secure: true);
app.MapGet("/health/live", () => TypedResults.Ok(new { status = "alive" })).AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.Run();
