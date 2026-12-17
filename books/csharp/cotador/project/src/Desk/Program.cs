using Freight;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<Ledger>((services, options) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    var file = config["LedgerPath"] ?? Path.Combine(Path.GetTempPath(), "cotador.db");
    var connection = new SqliteConnectionStringBuilder { DataSource = file, Pooling = false };
    options.UseSqlite(connection.ToString());
});
builder.Services.AddScoped<IQuotes, Quotes>();
builder.Services.AddScoped<Booking>();
builder.Services.AddSingleton(Freight.Route.Extended());
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<Ledger>().Database.EnsureCreated();

app.MapGet("/pronto", () => new { service = "cotador" });
app.MapPost("/cotacoes", (Order order, Freight.Route plan, IQuotes store, Ledger db) =>
{
    Zone? zone = order.Zone switch
    {
        "cidade" => Zone.City,
        "serra" => Zone.Hills,
        _ => null
    };
    if (zone is null) return Results.BadRequest();
    Parcel parcel;
    try { parcel = new Parcel(order.Grams, zone.Value); }
    catch (ArgumentOutOfRangeException) { return Results.BadRequest(); }

    if (plan.Find(parcel) is not Offer offer) return Results.UnprocessableEntity();
    var quote = new Quote(offer);
    store.Add(quote);
    db.SaveChanges();
    return Results.Created($"/cotacoes/{quote.Id}", View(quote));
});
app.MapGet("/cotacoes/{id:guid}", (Guid id, Ledger db) =>
    db.Quotes.AsNoTracking().SingleOrDefault(q => q.Id == id) is Quote quote
        ? Results.Ok(View(quote)) : Results.NotFound());
app.MapPost("/cotacoes/{id:guid}/{action}", (Guid id, string action, Booking booking) =>
{
    if (action is not ("aceitar" or "recusar")) return Results.NotFound();
    try
    {
        var status = booking.Decide(id, action == "aceitar");
        return Results.Ok(new { status = status.ToString() });
    }
    catch (KeyNotFoundException) { return Results.NotFound(); }
    catch (DecisionConflict) { return Results.Conflict(); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
});
app.Run();

static object View(Quote q) => new { q.Id, q.Carrier, q.Cents, status = q.Status.ToString() };
public record Order(int Grams, string? Zone);
public partial class Program;
