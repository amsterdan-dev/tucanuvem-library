using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Estoque");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure ConnectionStrings:Estoque.");

builder.Services.AddDbContext<Inventory>(o => o.UseNpgsql(connection));
builder.Services.AddScoped<StockLedger>();
var app = builder.Build();

app.MapGet("/pronto", async (Inventory db, CancellationToken ct) =>
{
    var name = await db.Database.SqlQuery<string>(
        $"""SELECT current_database()::text AS "Value" """).SingleAsync(ct);
    return Results.Ok(new { banco = name });
});

app.MapCatalog();
app.MapPost("/pecas/{id:int}/retiradas", Debits.Take);
app.MapPost("/pecas/{id:int}/baixas", StockLedger.Take);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "disputa")
{
    await Race.Run(app.Services, direct: false);
    await Race.Run(app.Services, direct: true);
    return;
}
app.MapGet("/pecas", Report.List);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "consultas")
{
    await Measure.Run(connection);
    return;
}
app.MapGet("/pecas/{id:int}/historico", History.Read);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "relacoes")
{
    await Loading.Run(connection);
    return;
}
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "isolamento")
{
    await Isolation.Run(connection);
    return;
}
app.MapPost("/pecas/{id:int}/pedidos", Receipts.Submit);
app.MapLocation();
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "preencher")
{
    await Backfill.Run(connection);
    return;
}
app.Run();
