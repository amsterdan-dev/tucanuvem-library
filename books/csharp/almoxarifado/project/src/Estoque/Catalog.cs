using Microsoft.EntityFrameworkCore;
using Npgsql;

record NewPart(string? Code, int? Balance);
record PartView(int Id, string Code, int Balance);

static class Catalog
{
    public static void MapCatalog(this WebApplication app)
    {
        app.MapPost("/pecas", Create);
        app.MapGet("/pecas/{id:int}", Read);
    }

    private static async Task<IResult> Create(NewPart input, Inventory db, CancellationToken ct)
    {
        var code = input.Code?.Trim();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40 || code.Contains('\0') ||
            input.Balance is null or < 0)
            return Results.BadRequest();

        var part = new Part { Code = code, Balance = input.Balance.Value };
        db.Parts.Add(part);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_parts_code" })
        {
            return Results.Conflict(new { erro = "codigo_duplicado" });
        }
        return Results.Created($"/pecas/{part.Id}", new PartView(part.Id, part.Code, part.Balance));
    }

    private static async Task<IResult> Read(int id, Inventory db, CancellationToken ct)
    {
        var row = await db.Parts.Where(p => p.Id == id)
            .Select(p => new PartView(p.Id, p.Code, p.Balance))
            .SingleOrDefaultAsync(ct);
        return row is null ? Results.NotFound() : Results.Ok(row);
    }
}
