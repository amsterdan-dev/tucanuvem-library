using Tarifa;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<Desk>();
var app = builder.Build();
app.MapGet("/pronto", () => new { service = "tarifa" });
app.MapPost("/saidas", (Ticket ticket, Desk desk) =>
{
    if (!ticket.TryGetEntry(out var entry)) return Invalid();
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
    Results.Problem(statusCode: 400, title: "Informe data, hora e deslocamento nas últimas 744 horas.");

public partial record Ticket(string? Entry, bool Voucher = false)
{
    [System.Text.RegularExpressions.GeneratedRegex(
        @"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}" +
        @"(?:\.[0-9]{1,7})?(?:Z|[+-][0-9]{2}:[0-9]{2})\z")]
    private static partial System.Text.RegularExpressions.Regex EntryShape();

    public bool TryGetEntry(out DateTimeOffset instant)
    {
        instant = default;
        var text = Entry;
        if (text is null || !EntryShape().IsMatch(text)) return false;
        if (text?.EndsWith('Z') == true) text = text[..^1] + "+00:00";
        return DateTimeOffset.TryParseExact(text,
            ["yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"],
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out instant);
    }
}
public record Receipt(int Cents, string Line)
{
    public static Receipt From(Amount amount) =>
        new(amount.Cents, LegacyPrinter.Line(amount.Cents));
}

public partial class Program;
