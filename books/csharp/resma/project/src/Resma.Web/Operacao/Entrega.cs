using Microsoft.AspNetCore.DataProtection;
using Npgsql;

public static class Entrega
{
    public static bool Final => File.Exists("/app/entrega");
    public static string Conexao(WebApplicationBuilder b, string[] argumentos)
    {
        if (!Final) return b.Configuration.GetConnectionString("Banco") ??
            "Host=db;Database=resma;Username=mesa;Password=estudo-mesa";
        if (!b.Environment.IsProduction()) throw new InvalidOperationException("Ambiente inválido.");
        b.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("/chaves"))
            .SetApplicationName("Resma");
        b.Services.ConfigureApplicationCookie(o => o.Cookie.SecurePolicy = CookieSecurePolicy.Always);
        var papel = argumentos.Contains("migrar") ? "migrador" : "mesa";
        return new NpgsqlConnectionStringBuilder {
            Host = "db", Database = "resma", Username = papel,
            Password = File.ReadAllText("/run/secrets/" + papel).Trim()
        }.ConnectionString;
    }

    public static void Saude(WebApplication app)
    {
        app.MapGet("/saude/vida", () => Results.Ok("vivo"));
        app.MapGet("/saude/pronta", async (ResmaDb db, CancellationToken ct) =>
        {
            try
            {
                await db.Fichas.AsNoTracking().Take(1).ToListAsync(ct);
                await db.Set<Recibo>().AnyAsync(ct);
                return Results.Ok("pronta");
            }
            catch (NpgsqlException) { return Results.StatusCode(503); }
            catch (InvalidOperationException e) when (e.InnerException is NpgsqlException)
            { return Results.StatusCode(503); }
        });
    }
}
