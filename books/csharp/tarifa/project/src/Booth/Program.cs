using Tarifa;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<Desk>();
var app = builder.Build();
app.MapGet("/pronto", () => new { service = "tarifa" });
app.MapPost("/saidas", (Ticket ticket, Desk desk) =>
{
    if (ticket.Entry is not { } entry) return Invalid();
    try
    {
        var amount = desk.Now(entry);
        if (ticket.Voucher) amount = amount.WithVoucher();
        return Results.Ok(Receipt.From(amount));
    }
    catch (ArgumentOutOfRangeException)
    {
        return Invalid();
    }
});
app.Run();

static IResult Invalid() =>
    Results.Problem(statusCode: 400, title: "Informe uma entrada nas últimas 744 horas.");

public record Ticket(DateTimeOffset? Entry, bool Voucher = false);
public record Receipt(int Cents, string Line)
{
    public static Receipt From(Amount amount) =>
        new(amount.Cents, LegacyPrinter.Line(amount.Cents));
}

public partial class Program;
