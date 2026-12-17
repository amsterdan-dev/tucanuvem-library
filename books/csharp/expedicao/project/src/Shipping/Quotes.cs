using System.Collections.Concurrent;

namespace Shipping;

public record Quote(Guid Id, int Grams, int Cents, DateTimeOffset ExpiresAt);

public sealed class Quotes(TimeProvider clock)
{
    private readonly ConcurrentDictionary<Guid, Quote> entries = new();

    public Quote Create(int grams)
    {
        var quote = new Quote(Guid.NewGuid(), grams, Postage.Cents(grams),
            clock.GetUtcNow().AddMinutes(10));
        entries[quote.Id] = quote;
        return quote;
    }

    public Quote? Current(Guid id)
    {
        if (!entries.TryGetValue(id, out var quote)) return null;
        return clock.GetUtcNow() < quote.ExpiresAt ? quote : null;
    }
}

public static class QuoteRoutes
{
    public static void MapQuoteRoutes(this WebApplication app)
    {
        app.MapPost("/cotacoes/{grams:int}", (int grams, Quotes quotes) =>
        {
            if (!Postage.Accepts(grams)) return Results.BadRequest();
            var quote = quotes.Create(grams);
            return Results.Created($"/cotacoes/{quote.Id}", quote);
        });

        app.MapGet("/cotacoes/{id:guid}", (Guid id, Quotes quotes) =>
            quotes.Current(id) is { } quote ? Results.Ok(quote) : Results.NotFound());
    }
}
