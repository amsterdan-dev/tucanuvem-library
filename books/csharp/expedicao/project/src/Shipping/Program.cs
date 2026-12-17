using Shipping;

var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration.GetConnectionString("Depot") is { } dsn)
{
    builder.Services.AddSingleton(_ => Npgsql.NpgsqlDataSource.Create(dsn));
    builder.Services.AddSingleton<ICarrier, PgCarrier>();
}
else builder.Services.AddSingleton<ICarrier, Depot>();
builder.Services.AddScoped<Desk>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Quotes>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddAuthentication("DeskCookie").AddCookie("DeskCookie", o =>
{
    o.Cookie.Name = "exp.operator";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();
builder.Services.AddSingleton<ChecksLog>();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.MapReviews();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapPost("/etiquetas", (Parcel parcel, Desk desk) =>
{
    if (parcel.Shipment == Guid.Empty || !Postage.Accepts(parcel.Grams))
        return Results.Problem(statusCode: 400, title: "Remessa inválida");
    try
    {
        return Results.Ok(desk.Send(parcel));
    }
    catch (KeyConflict)
    {
        return Results.Problem(statusCode: 409, title: "Remessa já usada com outro peso");
    }
}).Produces<Label>().ProducesProblem(400).ProducesProblem(409);

if (builder.Configuration["Partner"] is { } partner)
    app.MapPartner(new Uri(partner));
app.MapGet("/balcao", () => Results.Content(Counter.Html, "text/html"));
app.MapQuoteRoutes();
app.MapGet("/pronto", () => Results.Ok(new { service = "expedicao" }));
app.Run();
